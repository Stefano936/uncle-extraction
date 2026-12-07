using UnityEngine;

namespace UncleExtraction
{
    /// Levantarse animado del tio articulado (sesion 21, UE-15). Antes, pasado el tiempo en el piso, aparecia de pie de
    /// golpe (TeleportTo). Ahora pasa por dos tramos: del piso a agachado (rodillas dobladas, torso adelante, manos hacia
    /// las rodillas) y de agachado a de pie, ~1,3 s en total. Las partes se mueven de forma cinematica en el anfitrion (como
    /// al subir al carrito) y los clientes lo ven por las partes replicadas. Se interpolan los ANGULOS de cada articulacion y
    /// se reconstruye la cadena desde la cadera (las piezas no se separan a mitad de camino).
    /// Si un jugador lo agarra mientras se levanta, se corta: vuelve a la fisica y sigue en el piso. -ueInstantGetUp vuelve
    /// al levantarse instantaneo para comparar.
    /// Sesion 22: moverse sin colisiones podia dejarle un brazo del otro lado de una pared; si lo agarraban ahi, la fisica
    /// volvia con el hueso atravesado y no salia ni con dos jugadores tirando (visto junto a la puerta del bar). Ahora el
    /// lugar y el giro se eligen con el cuerpo entero (Fits) y, si se corta con algo atravesado, vuelve a la ultima pose
    /// limpia. -ueOldGetUpSpace: solo la capsula de antes (comparar).
    /// Sesion 22, carrito: al soltarse se paraba ENCIMA del carrito; sus piezas cinematicas lo despedian a ~32 m/s y el
    /// carrito lanzaba a los jugadores de al lado (hasta fuera del bar). Ahora baja a pararse al costado y, mientras se
    /// levanta, no choca con el carrito ni con los jugadores (sus brazos los empujaban a 4-8 m/s, tambien contra una pared).
    /// Al terminar o cortarse vuelven los choques normales; si le corrieron el carrito encima, los del carrito recien cuando
    /// se separan (con las piernas adentro se lo llevaba puesto). -ueOldCartGetUp: como antes (comparar).
    public class UncleGetUp : MonoBehaviour
    {
        public static bool Enabled => !QaArgs.Has("-ueInstantGetUp");
        public static bool CheckSpace = !QaArgs.Has("-ueOldGetUpSpace");
        public static bool OffCart = !QaArgs.Has("-ueOldCartGetUp");
        public const float ToCrouch = 0.7f, ToStand = 0.6f;

        NpcBody body; Rigidbody root; RagdollPart[] parts; int n;
        int[] parent, order; Vector3[] offP, offC; Quaternion[] standLocal, crouchLocal; // locales respecto del padre (raiz = -1)
        Quaternion[] from; Quaternion fromRootRot, toRootRot; Vector3 fromRootPos, toRootPos;
        float t0; bool active;
        Collider[][] cols; Collider[] rootCols; // forma de cada parte
        Vector3[] wp, cleanP; Quaternion[] wr, cleanR; Vector3 cleanRootP; Quaternion cleanRootR; bool crossedNow;
        /// Veces que un corte tuvo que volver a la ultima pose limpia (pruebas).
        public int Restored { get; private set; }
        Vector3[][] lowPts; Vector3[] rootLowPts; // esquinas de los colliders, en el marco de cada parte (piso: nada por debajo)
        public bool Active => active;
        /// Progreso 0..1 (pruebas y diagnostico).
        public float Progress01 => active ? Mathf.Clamp01((Time.time - t0) / (ToCrouch + ToStand)) : 0f;
        public const float CrouchDrop = 0.42f; // la cadera baja al agacharse

        /// Con el cuerpo en la pose de reposo (Awake de NpcBody).
        public void Init(NpcBody b, Rigidbody rootBody, RagdollPart[] ps)
        {
            body = b; root = rootBody; parts = ps; n = ps.Length; var t = b.transform;
            parent = new int[n]; offP = new Vector3[n]; offC = new Vector3[n]; standLocal = new Quaternion[n]; crouchLocal = new Quaternion[n]; from = new Quaternion[n];
            var restRot = new Quaternion[n]; var restPos = new Vector3[n];
            for (int i = 0; i < n; i++) { restRot[i] = ps[i] ? ps[i].restLocalRot : Quaternion.identity; restPos[i] = ps[i] ? ps[i].restLocalPos : Vector3.zero; }
            for (int i = 0; i < n; i++)
            {
                var p = ps[i]; var cb = p && p.joint ? p.joint.connectedBody : null;
                parent[i] = cb ? System.Array.FindIndex(ps, q => q && q.GetComponent<Rigidbody>() == cb) : -1;
                Vector3 pivot = p && p.joint ? t.InverseTransformPoint(p.transform.TransformPoint(p.joint.anchor)) : restPos[i];
                Quaternion pr = parent[i] >= 0 ? restRot[parent[i]] : Quaternion.identity; Vector3 pp = parent[i] >= 0 ? restPos[parent[i]] : Vector3.zero;
                offP[i] = Quaternion.Inverse(pr) * (pivot - pp);
                offC[i] = Quaternion.Inverse(restRot[i]) * (pivot - restPos[i]);
                standLocal[i] = Quaternion.Inverse(pr) * restRot[i];
            }
            // puntos bajos de cada pieza: las 8 esquinas de la caja de cada collider, en el marco local de la parte
            Vector3[] Corners(Transform tr, Rigidbody rbody)
            {
                var list = new System.Collections.Generic.List<Vector3>();
                foreach (var c in rbody.GetComponents<Collider>())
                {
                    if (c.isTrigger) continue; var bb = c.bounds;
                    for (int k2 = 0; k2 < 8; k2++)
                    {
                        var w = new Vector3((k2 & 1) == 0 ? bb.min.x : bb.max.x, (k2 & 2) == 0 ? bb.min.y : bb.max.y, (k2 & 4) == 0 ? bb.min.z : bb.max.z);
                        list.Add(Quaternion.Inverse(tr.rotation) * (w - tr.position));
                    }
                }
                return list.ToArray();
            }
            wp = new Vector3[n]; wr = new Quaternion[n]; cleanP = new Vector3[n]; cleanR = new Quaternion[n];
            cols = new Collider[n][]; rootCols = System.Array.FindAll(rootBody.GetComponents<Collider>(), c => !c.isTrigger);
            for (int i = 0; i < n; i++) cols[i] = ps[i] ? System.Array.FindAll(ps[i].GetComponents<Collider>(), c => !c.isTrigger) : new Collider[0];
            lowPts = new Vector3[n][];
            for (int i = 0; i < n; i++) lowPts[i] = ps[i] ? Corners(ps[i].transform, ps[i].GetComponent<Rigidbody>()) : new Vector3[0];
            rootLowPts = Corners(rootBody.transform, rootBody);
            // orden: padres antes que hijos
            order = new int[n]; var done = new bool[n]; int k = 0;
            for (int pass = 0; pass < n && k < n; pass++)
                for (int i = 0; i < n; i++) if (!done[i] && (parent[i] < 0 || done[parent[i]])) { done[i] = true; order[k++] = i; }
            // pose agachada: deltas en el marco de la raiz, llevados al marco del padre en reposo
            Vector3 up = Vector3.up, fwd = (Quaternion.Inverse(t.rotation) * b.Forward).normalized, right = Vector3.Cross(up, fwd).normalized, down = -up;
            Quaternion Swing(Vector3 a, Vector3 toward, float deg) { float r = deg * Mathf.Deg2Rad; return Quaternion.FromToRotation(a, a * Mathf.Cos(r) + toward * Mathf.Sin(r)); }
            int Idx(string role) => System.Array.FindIndex(ps, q => q && q.role == role);
            for (int i = 0; i < n; i++) crouchLocal[i] = standLocal[i];
            void Bend(int i, Quaternion rootRot)
            {
                if (i < 0) return; Quaternion pr = parent[i] >= 0 ? restRot[parent[i]] : Quaternion.identity;
                crouchLocal[i] = (Quaternion.Inverse(pr) * rootRot * pr) * crouchLocal[i];
            }
            foreach (var s in new[] { ".L", ".R" })
            {
                Bend(Idx("thigh" + s), Swing(down, fwd, 72f));      // muslos adelante
                Bend(Idx("calf" + s), Swing(down, -fwd, 118f));     // rodillas dobladas (los pies quedan bajo la cadera)
                Bend(Idx("upper_arm" + s), Swing(down, fwd, 50f));  // manos hacia las rodillas
                Bend(Idx("forearm" + s), Swing(down, fwd, 25f));
            }
            Bend(Idx("chest"), Swing(up, fwd, 38f));                // torso adelante (contrapeso)
            Bend(Idx("head"), Swing(fwd, up, 25f));                 // mira al frente
        }

        /// Empieza a levantarse hacia la pose de pie en (pos, rot). El cuerpo queda cinematico hasta terminar o cortarse.
        public void Begin(Vector3 pos, Quaternion rot)
        {
            body.SetKinematic(true); Ghost(true);
            fromRootPos = root.position; fromRootRot = root.rotation;
            for (int i = 0; i < n; i++)
            {
                if (!parts[i]) { from[i] = Quaternion.identity; continue; }
                Quaternion pw = parent[i] >= 0 && parts[parent[i]] ? parts[parent[i]].transform.rotation : root.rotation;
                from[i] = Quaternion.Inverse(pw) * parts[i].transform.rotation;
            }
            toRootPos = pos; toRootRot = rot; t0 = Time.time; active = true; crossedNow = false;
            cleanRootP = fromRootPos; cleanRootR = fromRootRot;
            for (int i = 0; i < n; i++) if (parts[i]) { cleanP[i] = parts[i].transform.position; cleanR[i] = parts[i].transform.rotation; }
            Debug.Log($"[Npc] se levanta (animado) hacia {pos}");
        }

        readonly System.Collections.Generic.List<Collider> passing = new System.Collections.Generic.List<Collider>();
        /// Cinematico, cualquier cosa que toque recibe un empujon sin limite: no choca con el carrito ni con los jugadores.
        void Ghost(bool on)
        {
            if (!OffCart) return;
            inCart = !on && TouchesCart();
            if (TransportCart.Instance && !inCart) TransportCart.Instance.IgnoreWhileGettingUp(on);
            if (on) { passing.Clear(); foreach (var pm in PlayerMotor.All) if (pm) passing.AddRange(pm.GetComponentsInChildren<Collider>()); }
            foreach (var a in passing) foreach (var b in body.Colliders) if (a && b) Physics.IgnoreCollision(a, b, on);
            if (!on) passing.Clear();
        }

        bool inCart; // termino con el carrito metido en el cuerpo: sin choque entre los dos hasta que se separen
        bool TouchesCart()
        {
            var cart = TransportCart.Instance; if (!cart || cart.IsLoading || cart.IsStrapped) return false; // ahi manda la carga
            foreach (var a in cart.GetComponentsInChildren<Collider>())
            {
                if (a.isTrigger) continue;
                foreach (var b in body.Colliders)
                    if (b && Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out _, out _)) return true;
            }
            return false;
        }

        /// Corta la secuencia: vuelve a la fisica en la pose actual (sigue en el piso).
        public void Abort(string why, bool keepPose = false)
        {
            if (!active) return; active = false;
            bool back = CheckSpace && crossedNow && !keepPose;
            if (back)
            {   // algo quedo a traves de un solido: la ultima pose de la secuencia sin nada atravesado (la primera es la del piso)
                Restored++;
                root.position = cleanRootP; root.rotation = cleanRootR; root.transform.SetPositionAndRotation(cleanRootP, cleanRootR);
                foreach (int i in order) if (parts[i]) { var b = parts[i].Body ? parts[i].Body : parts[i].GetComponent<Rigidbody>(); b.position = cleanP[i]; b.rotation = cleanR[i]; parts[i].transform.SetPositionAndRotation(cleanP[i], cleanR[i]); }
            }
            body.SetKinematic(false); Ghost(false);
            foreach (var b in body.AllBodies) { b.linearVelocity = Vector3.zero; b.angularVelocity = Vector3.zero; }
            Debug.Log($"[Npc] deja de levantarse ({why}){(back ? ": vuelve a la ultima pose sin nada atravesado" : "")}");
        }

        /// Capturas: -ueUncleFall s acuesta al tio (anfitrion) a los s segundos, boca arriba hacia el salon; el cerebro lo
        /// levanta solo pasado standUpDelay.
        System.Collections.IEnumerator Start()
        {
            var a = QaArgs.All;
            for (int i = 0; i < a.Length - 1; i++)
                if (a[i] == "-ueUncleFall")
                {
                    float at = float.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture);
                    float t1 = Time.time; while (Time.time - t1 < at) yield return null;
                    if (!NetAuth.IsServer || !body) yield break;
                    Vector3 c = body.SpawnPosition + body.Forward * 0.2f; c.y = body.SpawnPosition.y + 0.25f;
                    body.TeleportTo(c, Quaternion.LookRotation(Vector3.up, -body.Forward)); body.SetFallen("captura");
                    Debug.Log("[Npc] acostado para la captura");
                }
        }

        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void FixedUpdate()
        {
            if (!NetAuth.IsServer) return;
            if (!active)
            {
                if (inCart && !TouchesCart()) { inCart = false; if (TransportCart.Instance) TransportCart.Instance.IgnoreWhileGettingUp(false); }
                return;
            }
            if (body.GrabCount() > 0) { Abort("lo agarraron"); body.OnGetUpAborted(); return; }
            if (body.Posture != NpcPosture.Fallen) { Abort($"postura {body.Posture}"); return; }
            float e = Time.time - t0;
            Vector3 crouchPos = toRootPos + Vector3.down * CrouchDrop;
            Vector3 rp; Quaternion rr; System.Func<int, Quaternion> local;
            if (e < ToCrouch)
            {
                float k = Ease(e / ToCrouch);
                rp = Vector3.Lerp(fromRootPos, crouchPos, k); rr = Quaternion.Slerp(fromRootRot, toRootRot, k);
                local = i => Quaternion.Slerp(from[i], crouchLocal[i], k);
            }
            else if (e < ToCrouch + ToStand)
            {
                float k = Ease((e - ToCrouch) / ToStand);
                rp = Vector3.Lerp(crouchPos, toRootPos, k); rr = toRootRot;
                local = i => Quaternion.Slerp(crouchLocal[i], standLocal[i], k);
            }
            else
            {
                active = false; body.OnGetUpFinished(toRootPos, toRootRot); Ghost(false); return;
            }
            Pose(rp, rr, local);
        }

        void Pose(Vector3 rp, Quaternion rr, System.Func<int, Quaternion> local)
        {
            Solve(ref rp, rr, local, toRootPos.y);
            root.MovePosition(rp); root.MoveRotation(rr);
            for (int i = 0; i < n; i++) if (parts[i]) { var b = parts[i].Body ? parts[i].Body : parts[i].GetComponent<Rigidbody>(); b.MovePosition(wp[i]); b.MoveRotation(wr[i]); }
            if (!CheckSpace) return;
            crossedNow = Inside(rp, rr, Nearby(rp, rr), null, float.NegativeInfinity);
            if (crossedNow) return;
            cleanRootP = rp; cleanRootR = rr; System.Array.Copy(wp, cleanP, n); System.Array.Copy(wr, cleanR, n);
        }

        /// Reconstruye la cadena desde la cadera en wp/wr, sin que nada quede debajo del piso (floorY): si hace falta sube todo.
        void Solve(ref Vector3 rp, Quaternion rr, System.Func<int, Quaternion> local, float floorY)
        {
            foreach (int i in order)
            {
                Vector3 pp = parent[i] >= 0 ? wp[parent[i]] : rp; Quaternion pr = parent[i] >= 0 ? wr[parent[i]] : rr;
                wr[i] = pr * local(i);
                Vector3 pivot = pp + pr * offP[i];
                wp[i] = pivot - wr[i] * offC[i];
            }
            float low = float.MaxValue;
            foreach (var c in rootLowPts) low = Mathf.Min(low, (rp + rr * c).y);
            for (int i = 0; i < n; i++) foreach (var c in lowPts[i]) low = Mathf.Min(low, (wp[i] + wr[i] * c).y);
            float lift = low < floorY + 0.01f ? floorY + 0.01f - low : 0f;
            if (lift > 0f) { rp.y += lift; for (int i = 0; i < n; i++) wp[i].y += lift; }
        }

        static readonly RaycastHit[] hits = new RaycastHit[16];
        static readonly Collider[] near = new Collider[128];

        /// Lo que no cede: escenario y muebles fijos, y la hoja de la puerta (fina: un brazo la cruza entera).
        bool Solid(Collider c)
        {
            if (!c || c.isTrigger) return false;
            var r = c.attachedRigidbody;
            return !r || r.GetComponent<ExitDoor>();
        }
        /// El carrito no puede quedar metido en el cuerpo: ni de pie, ni al cortar la secuencia.
        public static bool OnCart(Collider c) => OffCart && c && !c.isTrigger && c.attachedRigidbody && TransportCart.Instance && c.attachedRigidbody.gameObject == TransportCart.Instance.gameObject;
        public bool Crosses(Vector3 a, Vector3 b)
        {   // en los dos sentidos: un rayo no ve el solido en el que empieza
            for (int way = 0; way < 2; way++)
            {
                Vector3 o = way == 0 ? a : b, d = (way == 0 ? b : a) - o; float len = d.magnitude; if (len < 1e-3f) return false;
                int m = Physics.RaycastNonAlloc(o, d / len, hits, len, ~0, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < m; k++) if (Solid(hits[k].collider)) return true;
            }
            return false;
        }
        /// Colliders alrededor de la cadera (la raiz esta a la altura de los pies: acostado queda a 0,9 m de ella).
        int Nearby(Vector3 rp, Quaternion rr) => Physics.OverlapBoxNonAlloc(rp + rr * root.centerOfMass, Vector3.one * 1.3f, near, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        /// Alguna pieza de la pose (raiz rp/rr, partes en wp/wr) esta metida mas de 3 cm en un solido de 'near'. Se mide cada
        /// pieza entera: un rayo por el hueso no ve un brazo que quedo completo adentro de la pared.
        bool Inside(Vector3 rp, Quaternion rr, int count, Collider ground, float lowTop)
        {
            for (int k = 0; k < count; k++)
            {
                var c = near[k];
                if (c == ground || !(Solid(c) || OnCart(c)) || c.bounds.max.y < lowTop) continue;
                foreach (var own in rootCols) if (Deep(own, rp, rr, c)) return true;
                for (int i = 0; i < n; i++) foreach (var own in cols[i]) if (Deep(own, wp[i], wr[i], c)) return true;
            }
            return false;
        }

        /// El cuerpo entero entra en (pos, rot), agachado y de pie, sin meterse en un solido. 'ground' es donde apoya.
        public bool Fits(Vector3 pos, Quaternion rot, Collider ground)
        {
            int m = Nearby(pos, rot);
            for (int step = 0; step < 2; step++)
            {
                Vector3 rp = step == 0 ? pos + Vector3.down * CrouchDrop : pos;
                var pose = step == 0 ? crouchLocal : standLocal;
                Solve(ref rp, rot, i => pose[i], pos.y);
                if (Inside(rp, rot, m, ground, pos.y + 0.1f)) return false; // piso, vereda y cordones no estorban
            }
            return true;
        }
        static bool Deep(Collider own, Vector3 p, Quaternion r, Collider c) =>
            Physics.ComputePenetration(own, p, r, c, c.transform.position, c.transform.rotation, out _, out float d) && d > 0.03f;
    }
}
