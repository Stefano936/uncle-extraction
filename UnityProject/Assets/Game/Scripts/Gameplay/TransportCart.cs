using Unity.Netcode;
using UnityEngine;

namespace UncleExtraction
{
    /// Carrito de transporte: herramienta principal del modo individual (GDD 05).
    /// Asa agarrable con dos manos; correa de retencion que el tio puede intentar soltar tras una senal.
    [RequireComponent(typeof(Rigidbody))]
    public class TransportCart : NetworkBehaviour, IResettable
    {
        public static TransportCart Instance { get; private set; }
        public BoxCollider bed;              // volumen de carga (trigger o referencia)
        public NpcBody npc;
        public Transform strapPoint;

        readonly NetworkVariable<bool> nStrapped = new NetworkVariable<bool>();
        readonly NetworkVariable<int> nStrapCount = new NetworkVariable<int>();
        bool Mirror => IsSpawned && !IsServer;
        int strapCount;
        public bool IsStrapped => Mirror ? nStrapped.Value : strap != null;
        public int StrapCount { get => Mirror ? nStrapCount.Value : strapCount; private set => strapCount = value; }
        ConfigurableJoint strap; Rigidbody rb; Vector3 spawnPos; Quaternion spawnRot;
        public Vector3 SpawnPos => spawnPos; public Quaternion SpawnRot => spawnRot;

        void Awake() { Instance = this; rb = GetComponent<Rigidbody>(); spawnPos = transform.position; spawnRot = transform.rotation; }
        public override void OnDestroy() { if (Instance == this) Instance = null; base.OnDestroy(); }

        GrabSocket handle;
        /// Freno de estacionamiento: sin nadie en el asa (y sin el tio asegurado), el carrito no rueda. Sin freno, el tio
        /// arrastrado hacia el lo empujaba varios metros hasta encajarlo contra una pared (decision 2026-11-15).
        public bool Braked { get; private set; } = true;
        /// Sesion 22: atado va apoyado en la plataforma. El resorte de la correa no aguantaba sus 110 kg: la atravesaba, iba
        /// arrastrando por el piso y se enganchaba con la rampa y las hojas de la camioneta. -ueOldStrap: como antes (comparar).
        public static bool DeckSupport = !QaArgs.Has("-ueOldStrap");
        /// Cargado y sin nadie en el asa lo frenaba el propio tio contra el piso. Ahora, un freno con tope: no rueda solo ni se va
        /// por la rampa. Empujarlo caminando lo sigue moviendo, igual que antes; tomar el asa lo suelta.
        const float LoadedBrakeForce = 700f;
        ConfigurableJoint parking;
        void Park(bool on)
        {
            if (on == (parking != null)) return;
            if (!on) { Destroy(parking); parking = null; return; }
            parking = gameObject.AddComponent<ConfigurableJoint>(); // contra el mundo; solo amortigua, no devuelve a un punto
            parking.autoConfigureConnectedAnchor = false; parking.anchor = Vector3.zero; parking.connectedAnchor = transform.position;
            parking.configuredInWorldSpace = true;
            parking.xDrive = parking.zDrive = new JointDrive { positionSpring = 0f, positionDamper = 1e5f, maximumForce = LoadedBrakeForce };
        }
        void FixedUpdate()
        {
            if (!NetAuth.IsServer || !rb || rb.isKinematic) return;
            if (!handle) foreach (var s in GetComponentsInChildren<GrabSocket>()) if (s.socketId == "cart_handle") handle = s;
            bool held = handle && GrabRegistry.OccupancyOf(handle) > 0;
            Braked = !held && !IsStrapped && !loading;
            rb.linearDamping = Braked ? 12f : 0.3f;
            bool parked = DeckSupport && strap && !held && !loading;
            Park(parked);
            rb.angularDamping = Braked || parked ? 12f : 3f;
        }

        void Update()
        {
            if (!IsSpawned || !IsServer) return;
            bool st = strap != null; if (nStrapped.Value != st) nStrapped.Value = st;
            if (nStrapCount.Value != strapCount) nStrapCount.Value = strapCount;
        }

        public bool NpcInBed
        {
            get
            {
                if (!bed || !npc) return false;
                Vector3 p = npc.pelvis ? npc.pelvis.position : npc.transform.position;
                Vector3 local = bed.transform.InverseTransformPoint(p) - bed.center;
                Vector3 h = bed.size * 0.5f + new Vector3(0.9f, 0.8f, 0.9f); // "cerca de la caja": la correa lo sube
                return Mathf.Abs(local.x) <= h.x && Mathf.Abs(local.y) <= h.y && Mathf.Abs(local.z) <= h.z;
            }
        }
        public bool CanStrap => !IsStrapped && !loading && NpcInBed && NpcBrain.Instance && NpcBrain.Instance.State != NpcState.Secured;

        public bool Strap()
        {
            if (!NetAuth.IsServer || !CanStrap) return false;
            if (NpcBrain.Instance && NpcBrain.Instance.IsAnchored) { LastFailure = "cart.anchor_first"; return false; }
            if (loading) return false;
            // Carga comprensible (M1/M3): destino acostado a lo largo de la caja (cabeza hacia el frente, boca arriba),
            // validado contra paredes, jugadores y objetos; si no hay espacio, no se carga. Luego una subida corta de 0,45 s
            // (cinematica) y la correa bloquea su rotacion. Antes era una recolocacion instantanea sin validar: con un jugador
            // o una pared en el volumen, la fisica los despedia (incluso a traves de la pared).
            Vector3 bedPt = transform.TransformPoint(new Vector3(0f, 0.72f, 0f));
            Quaternion lying = Quaternion.LookRotation(Vector3.up, transform.forward);
            Vector3 pelvisLocal = npc.pelvis ? npc.transform.InverseTransformPoint(npc.pelvis.position) : new Vector3(0f, 0.95f, 0f);
            Vector3 rootPos = bedPt - lying * pelvisLocal;
            if (!LyingVolumeFree(rootPos, lying, out string blocker)) { LastFailure = Loc.Code("cart.no_room", ("blocker", blocker)); Debug.Log($"[Cart] strap bloqueado por {blocker}"); return false; }
            npc.ReleaseAllGrabs(ReleaseReason.Secured); // nadie lo sostiene mientras sube
            var up = npc.GetComponent<UncleGetUp>(); if (up) up.Abort("lo suben al carrito", true); // las dos secuencias no pueden moverlo a la vez
            StartCoroutine(LoadRoutine(rootPos, lying, bedPt, pelvisLocal));
            LastFailure = "";
            return true;
        }

        public string LastFailure { get; private set; } = "";
        public bool IsLoading => loading;
        bool loading;
        static readonly Collider[] overlap = new Collider[16];

        bool LyingVolumeFree(Vector3 rootPos, Quaternion rot, out string blocker)
        {
            blocker = "";
            var cap = npc.GetComponent<CapsuleCollider>();
            float r = cap ? cap.radius : 0.33f, h = cap ? cap.height : 1.9f;
            Vector3 axis = rot * Vector3.up, c = rootPos + rot * (cap ? cap.center : new Vector3(0, 0.95f, 0));
            Vector3 p0 = c - axis * (h * 0.5f - r), p1 = c + axis * (h * 0.5f - r);
            int n = Physics.OverlapCapsuleNonAlloc(p0, p1, r * 0.95f, overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var col = overlap[i]; var arb = col.attachedRigidbody;
                if (npc.Owns(arb) || arb == rb) continue;
                blocker = arb && arb.GetComponent<PlayerMotor>() ? "blocker.player" : arb ? arb.name : col.name; return false;
            }
            return true;
        }

        System.Collections.IEnumerator LoadRoutine(Vector3 rootPos, Quaternion lying, Vector3 bedPt, Vector3 pelvisLocal)
        {
            loading = true;
            var nb = npc.Body;
            IgnoreUncle(true); // el tio cinematico atravesaria las barandas y despediria al carrito
            IgnorePlayers(true); // ni barre a los jugadores (las extremidades del articulado los lanzaban por el aire)
            Vector3 p0 = nb.position; Quaternion r0 = nb.rotation;
            nb.linearVelocity = Vector3.zero; nb.angularVelocity = Vector3.zero; npc.SetKinematic(true); // todas las partes
            const float dur = 0.45f;
            for (float t = 0; t < dur; t += Time.fixedDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                // el destino sigue al carrito si se mueve durante la subida
                Vector3 bp = transform.TransformPoint(new Vector3(0f, 0.72f, 0f)); Quaternion lr = Quaternion.LookRotation(Vector3.up, transform.forward);
                npc.MoveKinematic(Vector3.Lerp(p0, bp - lr * pelvisLocal, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.25f, Quaternion.Slerp(r0, lr, k));
                yield return new WaitForFixedUpdate();
            }
            bedPt = transform.TransformPoint(new Vector3(0f, 0.72f, 0f)); lying = Quaternion.LookRotation(Vector3.up, transform.forward);
            npc.TeleportTo(bedPt - lying * pelvisLocal, lying);
            npc.SetKinematic(false);
            loading = false; IgnorePlayers(false);
            if (npc == null || (NpcBrain.Instance && NpcBrain.Instance.State == NpcState.Secured)) { IgnoreUncle(false); yield break; }

            strap = gameObject.AddComponent<ConfigurableJoint>();
            strap.connectedBody = nb;
            strap.autoConfigureConnectedAnchor = false;
            strap.anchor = transform.InverseTransformPoint(bedPt);
            strap.connectedAnchor = pelvisLocal;
            strap.xMotion = strap.yMotion = strap.zMotion = ConfigurableJointMotion.Limited;
            strap.angularXMotion = strap.angularYMotion = strap.angularZMotion = ConfigurableJointMotion.Locked;
            strap.linearLimit = new SoftJointLimit { limit = 0.08f };
            strap.linearLimitSpring = new SoftJointLimitSpring { spring = 2500f, damper = 250f };
            strap.enableCollision = false; // el tio acostado se superpone con las barandas del carrito de prototipo
            if (DeckSupport)
            {
                // La pelvis (o el cuerpo central) la sostiene la correa a la altura de la plataforma; el resto del cuerpo
                // articulado se apoya en ella. Las barandas siguen sin chocar con el.
                strap.anchor = new Vector3(0f, npc.parts != null && npc.parts.Length > 0 ? 0.53f : 0.72f, 0f);
                strap.yDrive = new JointDrive { positionSpring = 30000f, positionDamper = 3000f, maximumForce = 6000f };
                strap.xDrive = strap.zDrive = new JointDrive { positionSpring = 6000f, positionDamper = 1200f, maximumForce = 3000f }; // centrado
                foreach (var a in GetComponentsInChildren<Collider>()) if (a.name == "Cart_Base") foreach (var b in npc.Colliders) if (b) Physics.IgnoreCollision(a, b, false);
            }
            StrapCount++;
            Debug.Log("[Cart] strapped");
        }

        readonly System.Collections.Generic.List<Collider> ignoredPlayers = new System.Collections.Generic.List<Collider>();
        /// Colisiones tio-jugadores solo durante la subida cinematica (0,45 s). Se restauran siempre al terminar o cancelar.
        void IgnorePlayers(bool ignore)
        {
            if (!npc) return;
            if (ignore) { ignoredPlayers.Clear(); foreach (var pm in PlayerMotor.All) if (pm) ignoredPlayers.AddRange(pm.GetComponentsInChildren<Collider>()); }
            foreach (var a in ignoredPlayers) foreach (var b in npc.Colliders) if (a && b) Physics.IgnoreCollision(a, b, ignore);
            if (!ignore) ignoredPlayers.Clear();
        }

        /// Colisiones tio-carrito: ignoradas mientras sube y esta asegurado (el prototipo se superpone con las barandas).
        void IgnoreUncle(bool ignore)
        {
            if (separating != null) { StopCoroutine(separating); separating = null; }
            if (!npc) return;
            var mine = GetComponentsInChildren<Collider>(); var his = npc.GetComponentsInChildren<Collider>();
            foreach (var a in mine) foreach (var b in his) if (a && b) Physics.IgnoreCollision(a, b, ignore);
        }

        /// Mientras se levanta (cinematico) no choca con el carrito. Subiendo o asegurado manda la carga.
        public void IgnoreWhileGettingUp(bool on) { if (!loading && !strap) IgnoreUncle(on); }

        /// Sesion 24: atado, el tio va metido en las barandas (esas colisiones se ignoran). Al desatar se reactivaban todas
        /// de golpe y PhysX separaba los cuerpos superpuestos de un empujon: el carrito salia a 0,8-2,1 m/s segun cuanto se
        /// superponian en ese instante. Ahora los pares que se tocan siguen sin chocar hasta separarse; el resto choca ya.
        /// -ueOldUnstrap: como antes (comparar).
        public static bool GentleUnstrap = !QaArgs.Has("-ueOldUnstrap");
        Coroutine separating;
        public int PendingSeparations { get; private set; }

        public void Unstrap(string why)
        {
            if (separating != null) { StopCoroutine(separating); separating = null; }
            if (GentleUnstrap && npc && !loading) separating = StartCoroutine(CollideOnceApart());
            else IgnoreUncle(false);
            if (strap) { Destroy(strap); Debug.Log($"[Cart] unstrapped ({why})"); }
            strap = null;
        }

        System.Collections.IEnumerator CollideOnceApart()
        {
            var pending = new System.Collections.Generic.List<(Collider a, Collider b)>();
            foreach (var a in GetComponentsInChildren<Collider>()) foreach (var b in npc.GetComponentsInChildren<Collider>())
                if (a && b && Physics.GetIgnoreCollision(a, b)) { if (Touching(a, b)) pending.Add((a, b)); else Physics.IgnoreCollision(a, b, false); }
            PendingSeparations = pending.Count;
            if (pending.Count > 0) Debug.Log($"[Cart] desatado: {pending.Count} pares superpuestos chocan al separarse");
            while (pending.Count > 0)
            {
                yield return new WaitForFixedUpdate();
                for (int i = pending.Count - 1; i >= 0; i--)
                {
                    var (a, b) = pending[i];
                    if (a && b && Touching(a, b)) continue;
                    if (a && b) Physics.IgnoreCollision(a, b, false);
                    pending.RemoveAt(i);
                }
                PendingSeparations = pending.Count;
            }
            separating = null;
        }

        static bool Touching(Collider a, Collider b) =>
            a.enabled && b.enabled && !a.isTrigger && !b.isTrigger && a.bounds.Intersects(b.bounds) &&
            Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out _, out _);

        public void ResetState()
        {
            StopAllCoroutines(); loading = false; IgnoreUncle(false); IgnorePlayers(false);
            if (npc) npc.SetKinematic(false);
            if (strap) DestroyImmediate(strap); strap = null; parking = null;
            foreach (var j in GetComponents<ConfigurableJoint>()) DestroyImmediate(j);
            if (!rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            rb.position = spawnPos; rb.rotation = spawnRot; transform.SetPositionAndRotation(spawnPos, spawnRot);
            Teleport(this, spawnPos, spawnRot);
        }
        /// Salto sin interpolacion en los invitados (sesion 17): al reiniciar o guardar el carrito no se lo ve cruzar el bar.
        public static void Teleport(TransportCart c, Vector3 p, Quaternion r)
        {
            var nt = c ? c.GetComponent<Unity.Netcode.Components.NetworkTransform>() : null;
            if (nt && nt.IsSpawned && nt.IsServer) { try { nt.Teleport(p, r, c.transform.localScale); } catch (System.Exception e) { Debug.LogWarning("[Cart] teleport: " + e.Message); } }
        }
    }
}
