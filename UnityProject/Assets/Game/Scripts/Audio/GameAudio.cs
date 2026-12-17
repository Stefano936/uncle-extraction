using System.Collections.Generic;
using UnityEngine;

namespace UncleExtraction
{
    /// Sonido de la partida a partir del estado replicado (todos los pares; solo presentacion, no decide nada):
    /// senal de preparacion distinta por ataque y golpe lanzado en el tio (3D), impactos al caer un jugador, agarrar y
    /// soltar del jugador local (2D), cierre de la camioneta y fin de ronda. Las senales (Cues) no se atenuan por la voz
    /// ni por la musica (biblia 03, seccion 08). Volumen: GameSettings (general).
    public class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }
        /// Cuantos sonidos se pidieron por id (pruebas).
        public readonly Dictionary<string, int> Played = new Dictionary<string, int>();
        RoundDirector round; NpcBrain npc; NpcBody body; AudioSource ui; readonly List<AudioSource> pool = new List<AudioSource>();
        NpcState lastNpc; RoundState lastRound; VanDoors.Phase lastVan; int lastAttacks;
        readonly Dictionary<PlayerMotor, int> falls = new Dictionary<PlayerMotor, int>();
        readonly string[] previousGuestGrab = { "", "" };
        PlayerHands previousGuest;
        int previousGrabRound = -1;
        public const float StingDelay = 0.25f;
        float blockedAt = -1f, stingAt = -1f, vanAskedAt = -9f; int closingRound = -1;
        float nextStrain; AudioSource amb, roll; AudioLowPassFilter ambLp; Vector3 lastCartVel; float lastBump;

        /// El que escucha (camara del jugador local) esta afuera del bar: vereda o camioneta.
        static bool ListenerOutside
        {
            get
            {
                var layout = LevelLayout.Current; var cam = Camera.main;
                return layout && cam && cam.transform.position.z < layout.doorZ;
            }
        }

        // ---- rocola (sesion 25): musica propia (JukeboxSynth) que sale del aparato; se calcula en otro hilo al cargar el bar
        AudioSource juke; AudioLowPassFilter jukeLp; System.Threading.Tasks.Task<float[]> jukeTask; Transform jukeBox;
        static System.Threading.Tasks.Task<float[]> jukeRender; // una sola vez por proceso: el bar se recarga en cada ronda nueva
        public bool JukeboxPlaying => juke && juke.isPlaying;
        public AudioSource JukeboxSource => juke;
        void Jukebox()
        {
            if (!jukeBox)
            {
                var go = GameObject.Find("Jukebox"); if (!go) return; jukeBox = go.transform;
                if (!go.GetComponent<JukeboxDisplay>()) go.AddComponent<JukeboxDisplay>();
                if (QaArgs.Has("-ueNoJukebox")) return;
                if (jukeRender == null || jukeRender.IsFaulted) jukeRender = System.Threading.Tasks.Task.Run(() => JukeboxSynth.Render());
                jukeTask = jukeRender;
            }
            if (!juke && jukeTask != null && jukeTask.IsCompleted)
            {
                if (jukeTask.IsFaulted) { Debug.LogWarning("[Audio] rocola: " + jukeTask.Exception?.GetBaseException().Message); jukeTask = null; jukeRender = null; return; }
                var d = jukeTask.Result; jukeTask = null;
                var clip = AudioClip.Create("jukebox", d.Length, 1, JukeboxSynth.Rate, false); clip.SetData(d, 0);
                // el grupo esta en el origen y las piezas en su lugar: el parlante va al centro de lo que se ve
                var rs = jukeBox.GetComponentsInChildren<Renderer>(); Vector3 at = jukeBox.position;
                if (rs.Length > 0) { var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); at = bb.center; }
                var sp = new GameObject("Jukebox_Speaker"); sp.transform.SetParent(jukeBox, false); sp.transform.position = at;
                juke = sp.AddComponent<AudioSource>(); juke.clip = clip; juke.loop = true; juke.playOnAwake = false;
                juke.spatialBlend = 0.8f; juke.rolloffMode = AudioRolloffMode.Logarithmic; juke.minDistance = 3.5f; juke.maxDistance = 30f; juke.dopplerLevel = 0f;
                jukeLp = sp.AddComponent<AudioLowPassFilter>(); jukeLp.cutoffFrequency = 22000f;
                juke.Play(); Debug.Log($"[Audio] rocola: {clip.length:0.0} s en {at}");
            }
            if (!juke) return;
            bool outside = ListenerOutside;
            jukeLp.cutoffFrequency = Mathf.Lerp(jukeLp.cutoffFrequency, outside ? 700f : 22000f, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            juke.volume = (outside ? 0.22f : 0.3f) * GameSettings.EffectsVolume;
        }

        // ---- calle de noche y motor de la camioneta (sesion 25) ----
        // Afuera solo se oia el bar apagado. Ahora la vereda tiene su propio fondo (ciudad lejana, viento, autos que pasan) y la
        // camioneta espera con el motor en ralenti: se oye desde el frente y orienta hacia donde ir. Al cerrar con el tio
        // adentro, el chofer acelera un momento. Solo presentacion, en todos los pares. -ueNoStreet: sin esto (comparar).
        AudioSource street, idle; AudioLowPassFilter streetLp; VanDoors.Phase idlePhase; float revAt = -10f;
        public AudioSource StreetSource => street;
        public AudioSource VanIdleSource => idle;
        public float StreetCutoff => streetLp ? streetLp.cutoffFrequency : 0f;
        void StreetAndVan(bool live)
        {
            if (QaArgs.Has("-ueNoStreet")) return;
            if (!street)
            {
                var sg = new GameObject("Street"); sg.transform.SetParent(transform, false);
                street = sg.AddComponent<AudioSource>(); street.clip = SfxSynth.Get("street_night"); street.loop = true; street.spatialBlend = 0f; street.playOnAwake = false;
                streetLp = sg.AddComponent<AudioLowPassFilter>(); streetLp.cutoffFrequency = 1100f;
            }
            bool outside = ListenerOutside;
            // adentro la calle queda del otro lado de la pared: baja y apagada (como el bar visto desde afuera)
            streetLp.cutoffFrequency = Mathf.Lerp(streetLp.cutoffFrequency, outside ? 22000f : 1100f, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            street.volume = (outside ? 0.26f : 0.06f) * GameSettings.EffectsVolume;
            if (live && !street.isPlaying) street.Play();

            var van = VanDoors.Instance; var layout = LevelLayout.Current; if (!van || !layout) return;
            if (!idle)
            {   // el motor va bajo el capot, delante de la mampara de la cabina
                var ig = new GameObject("Van_Engine"); ig.transform.position = new Vector3(layout.vanAxisX, 0.7f, layout.vanCabZ - 1f);
                ig.transform.SetParent(van.transform, true);
                idle = ig.AddComponent<AudioSource>(); idle.clip = SfxSynth.Get("van_idle"); idle.loop = true; idle.playOnAwake = false;
                idle.spatialBlend = 1f; idle.rolloffMode = AudioRolloffMode.Logarithmic; idle.minDistance = 2f; idle.maxDistance = 26f; idle.dopplerLevel = 0f;
                idlePhase = van.CurrentPhase;
            }
            var ph = van.CurrentPhase; if (ph != idlePhase && ph == VanDoors.Phase.Closed) revAt = Time.time; idlePhase = ph;
            float s = Time.time - revAt, rev = s < 0f || s > 2.4f ? 0f : Mathf.Clamp01(s / 0.25f) * Mathf.Clamp01((2.4f - s) / 2.1f);
            idle.pitch = 1f + 0.55f * rev; idle.volume = (0.34f + 0.3f * rev) * GameSettings.EffectsVolume;
            if (live && !idle.isPlaying) idle.Play();
        }
        public float VanRev => Mathf.Clamp01(idle ? (idle.pitch - 1f) / 0.55f : 0f);

        /// Ambiente del bar (bucle, efectos) y ruedas del carrito (bucle 3D que sigue al carrito; volumen y tono por velocidad;
        /// golpe suave cuando frena de golpe contra algo). Solo presentacion, en todos los pares.
        void LoopSources()
        {
            if (!amb)
            {   // en un hijo propio: el filtro de "pared" solo apaga el murmullo, no los efectos de este objeto
                var ag = new GameObject("Ambience"); ag.transform.SetParent(transform, false);
                amb = ag.AddComponent<AudioSource>(); amb.clip = SfxSynth.Get("ambience"); amb.loop = true; amb.spatialBlend = 0f; amb.playOnAwake = false;
                ambLp = ag.AddComponent<AudioLowPassFilter>(); ambLp.cutoffFrequency = 22000f;
            }
            bool live = round && round.State == RoundState.Running;
            // sesion 25: en la vereda o en la camioneta el bar queda del otro lado de la pared (apagado y mas bajo)
            float wall = Mathf.Lerp(ambLp.cutoffFrequency, ListenerOutside ? 900f : 22000f, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            ambLp.cutoffFrequency = wall;
            amb.volume = (ListenerOutside ? 0.13f : 0.22f) * GameSettings.EffectsVolume; if (live && !amb.isPlaying) amb.Play();
            if (Venue.Away) amb.volume = 0f; else Jukebox();
            StreetAndVan(live);
            var cart = TransportCart.Instance; if (!cart) return;
            if (!roll)
            {
                var go = new GameObject("CartRoll"); go.transform.SetParent(cart.transform, false);
                roll = go.AddComponent<AudioSource>(); roll.clip = SfxSynth.Get("cart_roll"); roll.loop = true; roll.spatialBlend = 1f; roll.minDistance = 2f; roll.maxDistance = 25f; roll.rolloffMode = AudioRolloffMode.Linear; roll.volume = 0f; roll.Play();
            }
            var rb = cart.GetComponent<Rigidbody>();
            Vector3 v = rb ? rb.linearVelocity : Vector3.zero; if (rb && rb.isKinematic) v = (cart.transform.position - lastCartPos) / Mathf.Max(1e-4f, Time.deltaTime);
            lastCartPos = cart.transform.position;
            float sp = new Vector3(v.x, 0, v.z).magnitude;
            roll.volume = Mathf.Clamp01(sp / 2.5f) * 0.6f * GameSettings.EffectsVolume; roll.pitch = 0.8f + Mathf.Clamp01(sp / 3f) * 0.5f;
            if ((lastCartVel - v).magnitude > 1.3f && lastCartVel.magnitude > 1f && Time.time - lastBump > 0.35f) { Play3D("cart_bump", cart.transform.position + Vector3.up * 0.5f, 0.8f); lastBump = Time.time; }
            lastCartVel = v;
        }
        Vector3 lastCartPos;

        void Awake() { Instance = this; }
        void OnEnable()
        {
            GrabRegistry.OnCreated += OnGrabCreated;
            GrabRegistry.OnReleased += OnGrabReleased;
        }

        void OnDisable()
        {
            GrabRegistry.OnCreated -= OnGrabCreated;
            GrabRegistry.OnReleased -= OnGrabReleased;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        static PlayerHands LocalHands => PlayerControls.Local && PlayerControls.Local.IsLocal
            ? PlayerControls.Local.GetComponent<PlayerHands>() : null;
        static bool GrabAudioEnabled => LabInput.Focused && !GameFlowUI.BlockingInput;

        void OnGrabCreated(GrabLink link)
        {
            if (link.owner is PlayerHands hands && hands == LocalHands && GrabAudioEnabled) PlayGrip("grab", 0.7f);
        }

        void OnGrabReleased(GrabLink link, ReleaseReason reason)
        {
            if (!(link.owner is PlayerHands hands) || hands != LocalHands || !GrabAudioEnabled) return;
            switch (reason)
            {
                case ReleaseReason.Released:
                case ReleaseReason.ReleaseAll:
                    PlayGrip("release", 0.6f);
                    break;
                case ReleaseReason.Fell:
                case ReleaseReason.Distance:
                case ReleaseReason.TargetGone:
                case ReleaseReason.Attack:
                    PlayGrip("slip", 0.75f);
                    break;
            }
        }

        void LateUpdate()
        {
            var local = LocalHands;
            if (!local || !local.IsSpawned || local.IsServer)
            {
                previousGuest = null;
                return;
            }

            int restarts = round ? round.Restarts : -1;
            bool reset = local != previousGuest || restarts != previousGrabRound;
            previousGuest = local;
            previousGrabRound = restarts;
            bool audible = !reset && GrabAudioEnabled;
            var state = local.GetComponent<PlayerMotor>().State;
            bool fell = state == PlayerState.Fallen || state == PlayerState.GettingUp;
            for (int h = 0; h < 2; h++)
            {
                string current = local.HeldSocketId(h);
                string previous = previousGuestGrab[h];
                previousGuestGrab[h] = current;
                if (current == previous && !reset) continue;
                bool askedToRelease = GrabIntent.ConsumeReleaseRequest(h);
                if (!audible) continue;
                if (previous != "")
                {
                    if (fell) PlayGrip("slip", 0.75f);
                    else if (askedToRelease) PlayGrip("release", 0.6f);
                    else PlayGrip("release_neutral", 0.5f);
                }
                if (current != "") PlayGrip("grab", 0.7f);
            }
        }

        void Start()
        {
            round = FindAnyObjectByType<RoundDirector>(); npc = FindAnyObjectByType<NpcBrain>(); body = npc ? npc.GetComponent<NpcBody>() : null;
            ui = gameObject.AddComponent<AudioSource>(); ui.spatialBlend = 0f; ui.playOnAwake = false;
            for (int i = 0; i < 8; i++)
            {
                var go = new GameObject("Sfx3D_" + i); go.transform.SetParent(transform, false);
                var s = go.AddComponent<AudioSource>(); s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 2f; s.maxDistance = 30f; s.playOnAwake = false;
                pool.Add(s);
            }
            if (npc) { lastNpc = npc.State; lastAttacks = npc.AttacksStarted; }
            if (round) lastRound = round.State;
            if (VanDoors.Instance) lastVan = VanDoors.Instance.CurrentPhase;
        }

        /// Categoria de cada sonido: avisos (deben oirse siempre que el jugador no los baje a proposito) o efectos.
        public static bool IsAlert(string id) => id.StartsWith("cue_") || id == "ping" || id == "success" || id == "win_sting" || id == "timeout" || id == "ui";
        public static float CategoryVolume(string id) => IsAlert(id) ? GameSettings.AlertsVolume : GameSettings.EffectsVolume;
        public void Play2D(string id, float vol = 1f) { Count(id); if (ui) ui.PlayOneShot(SfxSynth.Get(id), vol * CategoryVolume(id)); }
        /// Sonidos del agarre: con las dos manos en el mismo instante no se suman a volumen completo (el segundo va a la mitad).
        public void PlayGrip(string id, float vol)
        {
            bool doubled = id == lastGrip && Time.unscaledTime - lastGripAt < 0.05f;
            lastGrip = id; lastGripAt = Time.unscaledTime; LastGripGain = doubled ? vol * 0.5f : vol;
            Play2D(id, LastGripGain);
        }
        string lastGrip = ""; float lastGripAt = -9f;
        public float LastGripGain { get; private set; } // pruebas
        public void Play3D(string id, Vector3 at, float vol = 1f, bool cue = false)
        {
            Count(id);
            AudioSource s = null; foreach (var p in pool) if (!p.isPlaying) { s = p; break; }
            if (!s) s = pool[0];
            s.transform.position = at; s.clip = SfxSynth.Get(id); s.volume = vol * CategoryVolume(id);
            s.spatialBlend = cue ? 0.6f : 1f; // las senales criticas se oyen aunque se mire al otro lado
            s.Play();
        }
        void Count(string id) { Played.TryGetValue(id, out int n); Played[id] = n + 1; }

        /// Sesion 25: pasos de cada jugador (el propio mas bajo y cerca) y del tio (pesado; raspa si lo arrastran).
        float nextStepsScan;
        void WireFootsteps()
        {
            if (Time.unscaledTime < nextStepsScan) return;
            nextStepsScan = Time.unscaledTime + 0.5f;
            // el tio balbucea cuando dice algo (sus lineas no tienen voz grabada)
            if (body && UncleBabble.Enabled && !body.GetComponent<UncleBabble>()) body.gameObject.AddComponent<UncleBabble>();
            if (!Footsteps.Enabled) return;
            foreach (var pm in PlayerMotor.All)
            {
                if (!pm || pm.GetComponent<Footsteps>()) continue;
                var m = pm; var f = Footsteps.Attach(m.gameObject, 1f, m.IsOwner);
                f.walking = () => m && m.State != PlayerState.Fallen; f.gain = () => m && m.Crouching ? 0.45f : 1f;
            }
            if (body && body.pelvis && !body.GetComponent<Footsteps>())
            {
                var nb = body; var f = Footsteps.Attach(nb.gameObject, 1.6f, false, nb.pelvis);
                f.walking = () => nb && nb.Posture == NpcPosture.Upright; f.dragged = () => nb && nb.Posture == NpcPosture.Fallen;
            }
        }

        void Update()
        {
            LoopSources();
            WireFootsteps();
            if (npc && body)
            {
                var st = npc.State;
                if (st != lastNpc)
                {
                    Vector3 at = body.ChestPosition;
                    if (st == NpcState.Windup)
                    {
                        var id = npc.CurrentAttack.id;
                        Play3D(id == AttackId.Slap ? "cue_slap" : id == AttackId.Push ? "cue_push" : id == AttackId.Kick ? "cue_kick" : "cue_shake", at, 1f, true);
                    }
                    else if (st == NpcState.Attack) Play3D("whoosh", at, 0.8f);
                    lastNpc = st;
                }
            }
            foreach (var pm in PlayerMotor.All)
            {
                if (!pm) continue;
                int f = pm.FallCount;
                if (falls.TryGetValue(pm, out int prev) && f > prev) Play3D("impact", pm.transform.position + Vector3.up, 1f);
                falls[pm] = f;
            }
            var local = LocalHands;
            if (local && GrabAudioEnabled && local.CanGrab)
            {
                var a = local.HeldSocketId(0);
                var b = local.HeldSocketId(1);
                // tension alta: la tela cruje cada tanto (cuanto mas tension, mas seguido)
                float tn = Mathf.Max(a != "" ? local.Tension01(0) : 0f, b != "" ? local.Tension01(1) : 0f);
                if (tn > 0.65f && Time.time >= nextStrain) { Play2D("strain", 0.25f + 0.35f * tn); nextStrain = Time.time + Mathf.Lerp(1.1f, 0.45f, tn); }
            }
            var van = VanDoors.Instance;
            if (van)
            {
                var ph = van.CurrentPhase;
                if (ph != lastVan)
                {
                    if (ph == VanDoors.Phase.Closing) { Play3D("door_creak", van.closePoint, 0.8f); closingRound = round ? round.Restarts : -1; }
                    // las hojas se reabrieron. Puede ser un corte del cierre, un reinicio o el fin del tiempo, y en un invitado esos
                    // datos llegan con algun cuadro de diferencia: se espera un instante antes de decidir si suena.
                    blockedAt = lastVan == VanDoors.Phase.Closing && ph == VanDoors.Phase.Open ? Time.time + 0.12f : -1f;
                    if (ph == VanDoors.Phase.Closed)
                    {
                        Play3D("van_close", van.closePoint, 1f);
                        Play3D("latch", van.closePoint, 0.9f);
                    }
                }
                lastVan = ph;
                if (blockedAt > 0f && Time.time >= blockedAt)
                {
                    blockedAt = -1f;
                    if (round && round.State == RoundState.Running && !round.InLobby && round.Restarts == closingRound) Play3D("van_blocked", van.closePoint, 0.9f);
                }
                // apretar E con algo en el medio: respuesta corta para quien lo intento (el motivo ya esta en pantalla)
                // el motivo lo calcula el anfitrion: puede llegar un momento despues de la pulsacion
                bool canAsk = local && GrabAudioEnabled && local.CanGrab && local.Controls;
                if (canAsk && local.Controls.Pressed(Act.Interact)) vanAskedAt = Time.time;
                if (!canAsk || !local.Controls.Held(Act.Interact) || Time.time - vanAskedAt > 0.35f) vanAskedAt = -9f;
                else if (VanDoors.IsObstacle(local.InteractLabel)) { vanAskedAt = -9f; Play2D("van_blocked", 0.4f); }
            }
            if (round)
            {
                var rs = round.State;
                // el remate suena despues del portazo y el pestillo, una vez por victoria; si se reinicia antes, no suena
                if (rs != lastRound) stingAt = rs == RoundState.Success ? Time.unscaledTime + StingDelay : -1f;
                if (stingAt > 0f && Time.unscaledTime >= stingAt) { stingAt = -1f; Play2D("win_sting", 0.8f); }
                if (rs != lastRound && rs == RoundState.Timeout) Play2D("timeout", 0.8f);
                lastRound = rs;
            }
        }
    }
}
