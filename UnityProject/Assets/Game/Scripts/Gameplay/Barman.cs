using UnityEngine;

namespace UncleExtraction
{
    /// El barman (sesion 25). La campana hacia que el tio "mire al barman" y la torre de vasos decia "reacciona el barman", pero
    /// detras de la barra no habia nadie. Ahora hay un cantinero que repasa un vaso, mira de reojo al tio (y niega con la cabeza
    /// si lo ve aferrado a la barra), se acerca y levanta el dedo con la campana (ultima ronda) y se agarra la cabeza cuando se
    /// vienen abajo los vasos. Y el remate escrito que nunca sonaba: cuando el tio dice "No me voy. Yo trabajo aca." (DLG_011),
    /// el cantinero le contesta "Vos nunca trabajaste aca." (DLG_012), senalandolo, con un murmullo mas grave que el del tio.
    ///
    /// Solo presentacion: sin colliders, cuerpos ni estado de red. Lee lo que ya llega a todos los pares (BarProps.BellRings y
    /// Falls, la ronda) y la posicion del tio. Trabaja a un costado de la linea del tio (x 4,5) para no taparle las poses de
    /// ataque, en el pasillo entre la barra (z 9,3) y el estante (z 9,7). -ueNoBarman: sin el (comparar).
    [DefaultExecutionOrder(210)] // despues de CrewAvatar (200): el vaso sigue a la mano ya puesta en este cuadro
    public class Barman : MonoBehaviour
    {
        public static Barman Instance { get; private set; }
        public enum Mood { Polish, Glance, LastCall, Shock, Reply }
        public const string ProtestLine = "DLG_011", ReplyEvent = "bartender_reply";
        public int Replies { get; private set; }
        public AudioSource Voice => voice;
        public Mood State { get; private set; }
        public CrewAvatar Avatar => av;
        public Transform Glass => glass;
        /// Donde trabaja y adonde se acerca con la campana (sin pasar al frente del tio).
        /// x 3,6: libre de la caja registradora (x ~3) y bajo la luz del cartel; el vaso queda entre servilletero y cenicero.
        public static readonly Vector3 Home = new Vector3(3.6f, 0f, 9.5f);
        public const float CallX = 4.1f, WalkSpeed = 1.1f;

        CrewAvatar av; Transform glass, rag; Material glassM, ragM;
        int bells, falls, said, round = int.MinValue; float until, nextGlance = 4f, replyAt = -1f, replyGiveUp; AudioSource voice;
        readonly Vector3[] hand = new Vector3[2]; readonly Quaternion[] handRot = { Quaternion.identity, Quaternion.identity };

        public static void Ensure(Transform parent)
        {
            if (Instance || QaArgs.Has("-ueNoBarman")) return;
            var go = new GameObject("Barman"); go.transform.SetParent(parent, false); go.AddComponent<Barman>();
        }
        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; if (glassM) Destroy(glassM); if (ragM) Destroy(ragM); }

        void Start()
        {
            av = CrewAvatar.Showcase(CrewAvatar.Barkeep, transform, Home, Quaternion.Euler(0f, 180f, 0f), 0.4f);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            glassM = new Material(lit) { name = "Barman_Glass" }; glassM.SetColor("_BaseColor", new Color(0.72f, 0.86f, 0.9f)); glassM.SetFloat("_Smoothness", 0.92f);
            ragM = new Material(lit) { name = "Barman_Rag" }; ragM.SetColor("_BaseColor", new Color(0.86f, 0.84f, 0.76f)); ragM.SetFloat("_Smoothness", 0.08f);
            // La malla del vaso del bar tiene el origen en el pie. La mano lo sostiene por el centro.
            var pint = GameObject.Find("Glass_Upside");
            if (pint && pint.TryGetComponent<MeshFilter>(out var original) && original.sharedMesh)
            {
                glass = new GameObject("Barman_Glass").transform;
                glass.SetParent(transform, false);
                var cup = new GameObject("Crystal");
                cup.transform.SetParent(glass, false);
                cup.AddComponent<MeshFilter>().sharedMesh = original.sharedMesh;
                cup.AddComponent<MeshRenderer>().sharedMaterial = original.GetComponent<MeshRenderer>().sharedMaterial;
                var bounds = original.sharedMesh.bounds;
                float scale = 0.13f / bounds.size.y;
                cup.transform.localScale = Vector3.one * scale;
                cup.transform.localPosition = -bounds.center * scale;
            }
            else glass = Prop(PrimitiveType.Cylinder, "Barman_Glass", transform, new Vector3(0.075f, 0.065f, 0.075f), glassM);
            rag = Prop(PrimitiveType.Sphere, "Barman_Rag", av.ShowHand(1), new Vector3(0.085f, 0.03f, 0.075f), ragM);
            rag.localPosition = new Vector3(0f, -0.032f, 0.03f); rag.localRotation = Quaternion.Euler(0f, 25f, 10f);
            for (int s = 0; s < 2; s++) { Pose(s, State, 0f, out hand[s], out handRot[s]); av.PoseWeight[s] = 1f; }
            if (UncleBabble.Enabled)
            {   // su voz sale de su cabeza, como la del tio
                var vg = new GameObject("Barman_Voice"); vg.transform.SetParent(av.Head, false); vg.transform.localPosition = new Vector3(0f, -0.08f, 0.12f);
                voice = vg.AddComponent<AudioSource>(); voice.playOnAwake = false; voice.spatialBlend = 1f; voice.rolloffMode = AudioRolloffMode.Logarithmic;
                voice.minDistance = 2.5f; voice.maxDistance = 28f; voice.dopplerLevel = 0f;
            }
            if (UncleDialogue.Instance) said = UncleDialogue.Instance.Said;
            Debug.Log($"[Barman] detras de la barra en ({Home.x:0.0}, {Home.z:0.0}); piezas={av.Root.GetComponentsInChildren<Renderer>().Length}");
        }

        static Transform Prop(PrimitiveType t, string n, Transform parent, Vector3 scale, Material m)
        {
            var g = GameObject.CreatePrimitive(t); g.name = n; DestroyImmediate(g.GetComponent<Collider>()); // solo se ve
            g.transform.SetParent(parent, false); g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return g.transform;
        }

        void Update()
        {
            if (!av || !av.Built) return;
            float now = Time.time, dt = Time.deltaTime;
            var rd = RoundDirector.Instance; var bp = BarProps.Instance;
            int r = rd ? rd.Restarts : 0;
            if (r != round)
            {   // ronda nueva: vuelve a su lugar sin reaccionar a lo de la ronda anterior
                round = r; State = Mood.Polish; av.transform.position = Home; nextGlance = now + 4f;
                if (bp) { bells = bp.BellRings; falls = bp.Falls; }
            }
            if (bp && bp.BellRings != bells) { bells = bp.BellRings; Set(Mood.LastCall, BarProps.BellSeconds + 2.4f); }
            if (bp && bp.Falls != falls) { falls = bp.Falls; Set(Mood.Shock, 2.4f); }
            Listen(now);
            if (State != Mood.Polish && now > until) State = Mood.Polish;
            if (State == Mood.Polish && now > nextGlance && UncleHead(out _)) Set(Mood.Glance, 2.6f);

            // se acerca con la campana (camina de costado: la pose de piernas sale de su propia velocidad)
            var p = av.transform.position; p.x = Mathf.MoveTowards(p.x, State == Mood.LastCall ? CallX : Home.x, WalkSpeed * dt); av.transform.position = p;

            // manos: cada estado tiene su pose; se pasa de una a otra suave
            float k = 1f - Mathf.Exp(-9f * dt);
            for (int s = 0; s < 2; s++)
            {
                Pose(s, State, now, out var want, out var wantRot);
                hand[s] = Vector3.Lerp(hand[s], want, k); handRot[s] = Quaternion.Slerp(handRot[s], wantRot, k);
                av.PoseHand[s] = hand[s]; av.PoseRot[s] = handRot[s];
            }

            // mirada: el vaso mientras lo repasa; el tio de reojo y con la campana; los vasos cuando caen
            av.GazeYaw = 0f;
            switch (State)
            {
                // repasa el vaso de memoria: mira la barra hacia adelante (mirando el vaso agachaba la cabeza y se le veia la coronilla)
                case Mood.Polish: av.GazeAt = av.Root.TransformPoint(new Vector3(0.15f, 1.05f, 1.7f)); break;
                case Mood.Glance:
                case Mood.LastCall:
                    av.GazeAt = UncleHead(out bool anchored) ? UncleAt : (Vector3?)null;
                    if (State == Mood.Glance && anchored && until - now > 1.2f) av.GazeYaw = Mathf.Sin(now * 8f) * 11f; // niega con la cabeza
                    break;
                case Mood.Shock: av.GazeAt = BarProps.TowerPos + Vector3.up; break;
                case Mood.Reply: av.GazeAt = UncleHead(out _) ? UncleAt : (Vector3?)null; av.GazeYaw = Mathf.Sin(now * 5f) * 6f; break;
            }
            // boca: habla mientras dura su linea
            float speech = voice && voice.clip && voice.isPlaying ? UncleBabble.MouthAt(voice.clip, voice.timeSamples).x : 0f;
            if (!voice && State == Mood.Reply) speech = 0.18f + 0.32f * Mathf.Abs(Mathf.Sin(now * 11f));
            av.Talk = Mathf.Lerp(av.Talk, speech, 1f - Mathf.Exp(-32f * dt));
        }

        void LateUpdate()
        {   // el vaso va en la mano izquierda (palma hacia adentro), siempre derecho; con las manos en la cabeza, adelante de la mano
            if (!av || !glass) return;
            var h = av.ShowHand(0); if (!h) return;
            glassOff = Vector3.Lerp(glassOff, State == Mood.Shock ? new Vector3(0.012f, 0.05f, 0.085f) : new Vector3(0.062f, 0.02f, 0.004f), 1f - Mathf.Exp(-12f * Time.deltaTime));
            glass.position = h.position + av.Root.TransformDirection(glassOff); glass.rotation = av.Root.rotation;
        }
        Vector3 glassOff = new Vector3(0.062f, 0.02f, 0.004f);

        /// El tio dijo "Yo trabajo aca": el cantinero contesta cuando termina su linea (si otra mas importante ocupa el
        /// subtitulo, reintenta un momento y si no, lo deja pasar).
        void Listen(float now)
        {
            var d = UncleDialogue.Instance; if (!d) return;
            if (d.Said != said)
            {
                said = d.Said;
                if (d.CurrentId == ProtestLine && d.CurrentSpeaker == "uncle") { replyAt = now + Mathf.Clamp(1.5f + d.Current.Length * 0.05f, 2.2f, 5f) + 0.25f; replyGiveUp = replyAt + 1.5f; }
            }
            if (replyAt < 0f || now < replyAt) return;
            if (now > replyGiveUp) { replyAt = -1f; return; }
            if (!d.Say(ReplyEvent)) return;
            said = d.Said; replyAt = -1f; Replies++;
            Set(Mood.Reply, Mathf.Clamp(1.5f + d.Current.Length * 0.05f, 2.2f, 5f));
            if (voice) { voice.Stop(); voice.clip = UncleBabble.Clip(d.CurrentId, d.Current.Length); voice.pitch = 0.8f; voice.volume = 0.55f * GameSettings.EffectsVolume; voice.Play(); }
        }

        void Set(Mood m, float secs)
        {
            State = m; until = Time.time + secs;
            nextGlance = Mathf.Max(nextGlance, until + (m == Mood.Glance ? 6f + 5f * Mathf.Repeat(Time.time * 0.618f, 1f) : 3f));
            Debug.Log($"[Barman] {m}");
        }

        Vector3 UncleAt;
        bool UncleHead(out bool anchored)
        {
            anchored = false; var nb = NpcBrain.Instance; if (!nb) return false;
            var body = nb.GetComponent<NpcBody>(); UncleAt = body && body.head ? body.head.position : nb.transform.position + Vector3.up * 1.4f;
            var L = LevelLayout.Current; if (L && UncleAt.z < L.doorZ) return false; // ya esta afuera
            anchored = nb.IsAnchored; return true;
        }

        /// Poses en el espacio del personaje (x a su derecha, z hacia el salon, y desde el piso).
        static void Pose(int s, Mood m, float t, out Vector3 at, out Quaternion rot)
        {
            float sx = s == 0 ? -1f : 1f;
            if (m == Mood.Shock)
            {   // las dos manos a la cabeza (el vaso sube con la izquierda)
                at = new Vector3(sx * 0.155f, 1.63f, 0.05f); rot = Quaternion.LookRotation(new Vector3(0f, 1f, -0.12f), new Vector3(sx, 0f, 0f)); return;
            }
            if (s == 1 && m == Mood.Reply)
            {   // lo señala con el dedo, a la altura del pecho y hacia el salon
                at = new Vector3(0.12f, 1.36f, 0.5f); rot = Quaternion.LookRotation(new Vector3(-0.1f, 0.05f, 1f), Vector3.up); return;
            }
            if (s == 1 && m == Mood.LastCall)
            {   // dedo arriba: "ultima ronda"
                at = new Vector3(0.17f, 1.83f, 0.13f); rot = Quaternion.LookRotation(new Vector3(0f, 1f, 0.15f), new Vector3(0f, 0.15f, -1f)); return;
            }
            if (s == 0)
            {   // sostiene el vaso frente al pecho, palma hacia adentro
                float low = m == Mood.LastCall || m == Mood.Reply ? 0.06f : 0f;
                at = new Vector3(-0.06f, 1.16f - low, 0.25f); rot = Quaternion.LookRotation(new Vector3(0.35f, 0.15f, 1f), new Vector3(-1f, 0.2f, 0f)); return;
            }
            // repasa el vaso con el trapo: la mano derecha gira sobre la boca del vaso
            float a = t * 7.5f;
            at = new Vector3(0.015f + Mathf.Cos(a) * 0.022f, 1.275f + Mathf.Sin(a * 2f) * 0.006f, 0.25f + Mathf.Sin(a) * 0.022f);
            rot = Quaternion.LookRotation(new Vector3(-0.25f, -0.85f, 0.45f), new Vector3(0f, 0.45f, 0.85f));
        }
    }
}
