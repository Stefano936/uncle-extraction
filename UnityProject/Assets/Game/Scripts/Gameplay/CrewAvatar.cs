using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UncleExtraction
{
    /// Cuerpo visible de los jugadores (sesion 25). Antes un compañero se veia como dos manos flotando: el prefab solo tiene camara
    /// y manos. Cuatro amigos con silueta, ropa y cara propias, del mismo mundo que el tio (cabeza grande, nariz con color, formas
    /// redondas y tela mate).
    ///
    /// Contrato con el juego: SOLO presentacion. No agrega colliders, cuerpos ni estado de red: lee el estado ya replicado (pose,
    /// caida, agachado, manos, esfuerzo) y corre igual en todas las PC. El jugador local no ve su cuerpo, pero si su sombra.
    /// -ueNoCrew: como antes, solo manos (comparar). -ueCrewLook 0..3: fuerza un aspecto.
    [DefaultExecutionOrder(200)] // despues de PlayerHands (manos) y de los seguidores de camara
    public class CrewAvatar : MonoBehaviour
    {
        public enum Hair { Cap, Bun, Beanie, Curls, Slick }
        public class Look
        {
            public string name; public Hair hair; public Color skin, hairC, top, under, pants, shoes, accent, vest;
            public float width = 1f, height = 1f; public bool glasses, beard, openJacket, headphones, moustache, bowtie, rolledSleeves;
        }
        /// El aspecto lo decide el numero de jugador: cada uno ve al mismo amigo con la misma ropa.
        public static readonly Look[] Looks =
        {
            new Look { name = "Gorra", hair = Hair.Cap, skin = new Color(0.87f, 0.62f, 0.47f), hairC = new Color(0.17f, 0.10f, 0.06f), top = new Color(0.22f, 0.36f, 0.55f), under = new Color(0.88f, 0.84f, 0.74f), pants = new Color(0.30f, 0.28f, 0.25f), shoes = new Color(0.72f, 0.20f, 0.15f), accent = new Color(0.80f, 0.24f, 0.17f), openJacket = true },
            new Look { name = "Rodete", hair = Hair.Bun, skin = new Color(0.94f, 0.73f, 0.60f), hairC = new Color(0.45f, 0.20f, 0.10f), top = new Color(0.84f, 0.58f, 0.16f), under = new Color(0.20f, 0.34f, 0.33f), pants = new Color(0.17f, 0.23f, 0.36f), shoes = new Color(0.86f, 0.82f, 0.74f), accent = new Color(0.14f, 0.38f, 0.37f), width = 0.91f, height = 0.965f, glasses = true, openJacket = true },
            new Look { name = "Barba", hair = Hair.Beanie, skin = new Color(0.78f, 0.52f, 0.38f), hairC = new Color(0.10f, 0.07f, 0.05f), top = new Color(0.46f, 0.17f, 0.15f), under = new Color(0.20f, 0.18f, 0.17f), pants = new Color(0.22f, 0.27f, 0.33f), shoes = new Color(0.34f, 0.21f, 0.12f), accent = new Color(0.86f, 0.64f, 0.24f), width = 1.14f, height = 1.03f, beard = true },
            new Look { name = "Rulos", hair = Hair.Curls, skin = new Color(0.52f, 0.33f, 0.23f), hairC = new Color(0.09f, 0.06f, 0.05f), top = new Color(0.26f, 0.43f, 0.28f), under = new Color(0.93f, 0.78f, 0.36f), pants = new Color(0.21f, 0.22f, 0.26f), shoes = new Color(0.18f, 0.18f, 0.20f), accent = new Color(0.90f, 0.43f, 0.30f), width = 0.95f, height = 0.98f, openJacket = true, headphones = true },
        };

        /// El barman del bar (sesion 25, ver Barman): no es un jugador. Camisa blanca arremangada, chaleco bordo, moño y bigote.
        public static readonly Look Barkeep = new Look
        {
            name = "Barman", hair = Hair.Slick, skin = new Color(0.86f, 0.64f, 0.52f), hairC = new Color(0.17f, 0.16f, 0.16f), top = new Color(0.93f, 0.91f, 0.86f),
            under = new Color(0.93f, 0.91f, 0.86f), vest = new Color(0.36f, 0.07f, 0.09f), pants = new Color(0.11f, 0.10f, 0.11f), shoes = new Color(0.08f, 0.06f, 0.05f),
            accent = new Color(0.07f, 0.06f, 0.07f), width = 1.12f, openJacket = true, moustache = true, bowtie = true, rolledSleeves = true
        };

        /// Vitrina con pose (barman): manos y mirada que maneja otro componente, en el espacio del personaje. Los jugadores no
        /// las usan (peso 0, sin mirada): su pose no cambia.
        public readonly float[] PoseWeight = new float[2];
        public readonly Vector3[] PoseHand = new Vector3[2];
        public readonly Quaternion[] PoseRot = { Quaternion.identity, Quaternion.identity };
        public Vector3? GazeAt; public float GazeYaw, Talk;
        public Transform ShowHand(int s) => showHand[s];
        public Transform Head => head;

        public static bool Enabled => !QaArgs.Has("-ueNoCrew");
        public Look Current { get; private set; }
        public bool Built { get; private set; }
        /// Verdadero si este cuerpo se ve (compañeros); el propio solo proyecta sombra.
        public bool Visible { get; private set; }
        public Transform Root => root;

        const float HipY = 0.86f, ChestY = 1.30f, HeadY = 1.60f, HipX = 0.105f, ShoulderX = 0.215f, Thigh = 0.40f, Shin = 0.40f, Upper = 0.29f, Fore = 0.28f, Ankle = 0.085f;

        PlayerMotor motor; PlayerHands hands; PlayerControls controls;
        Transform root, hips, chest, head;
        readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2], upper = new Transform[2], fore = new Transform[2];
        readonly Transform[] lid = new Transform[2], brow = new Transform[2], pupil = new Transform[2], showHand = new Transform[2]; Transform mouth;
        readonly Vector3[] browAt = new Vector3[2]; readonly float[] handW = new float[2];
        Vector3 lastPos, vel; float phase, crouch, fall, effort, blinkAt, blinkT, headPitch, headYaw, lean, idle;
        bool posed;

        /// Lo agrega PlayerMotor al aparecer (asi el prefab y los identificadores de red no cambian).
        public static void Attach(PlayerMotor m) { if (Enabled && m && !m.GetComponent<CrewAvatar>()) m.gameObject.AddComponent<CrewAvatar>(); }

        void Start()
        {
            if (Built) return; // vitrina
            motor = GetComponent<PlayerMotor>(); hands = GetComponent<PlayerHands>(); controls = GetComponent<PlayerControls>();
            if (!motor) { enabled = false; return; }
            int id = motor.IsSpawned ? (int)(motor.OwnerClientId % (ulong)Looks.Length) : 0;
            var a = QaArgs.All; int fi = System.Array.IndexOf(a, "-ueCrewLook"); if (fi >= 0 && fi + 1 < a.Length && int.TryParse(a[fi + 1], out int f)) id = Mathf.Abs(f) % Looks.Length;
            Build(Looks[id], transform, controls && controls.IsLocal);
        }

        /// Vitrina (menu, capturas): el mismo personaje sin jugador; queda de pie y respira.
        public static CrewAvatar Showcase(int look, Transform parent, Vector3 pos, Quaternion rot) => Showcase(Looks[look], parent, pos, rot, look * 1.7f);
        public static CrewAvatar Showcase(Look look, Transform parent, Vector3 pos, Quaternion rot, float idlePhase)
        {
            var go = new GameObject("Crew_" + look.name); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(pos, rot);
            var av = go.AddComponent<CrewAvatar>(); av.idle = idlePhase; av.Build(look, go.transform, false); return av;
        }

        void OnDestroy() { foreach (var o in owned) if (o) Destroy(o); }

        // ------------------------------------------------------------------ construccion
        readonly List<Object> owned = new List<Object>();
        bool shadowOnly;
        Material Cloth(Color c, float smooth = 0.12f)
        {
            // misma tela con trama y relieve que la manga propia; sin ella, un mate liso
            var src = Resources.Load<Material>("Materials/Player_Sleeve");
            var m = src ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.name = "Crew_Cloth";
            if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", Weave()); m.SetTextureScale("_BaseMap", new Vector2(3f, 3f)); }
            return Tune(m, c, smooth);
        }
        Material Plain(Color c, float smooth, string n) => Tune(new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = n }, c, smooth);
        Material Tune(Material m, Color c, float smooth) { m.SetColor("_BaseColor", c); if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth); owned.Add(m); return m; }

        static Texture2D weave;
        /// Trama neutra (gris claro): deja pasar el color de cada prenda; la del jean es azul y teñia todo.
        static Texture2D Weave()
        {
            if (weave) return weave;
            const int N = 128; weave = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "CrewWeave", wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            var px = new Color32[N * N]; var rnd = new System.Random(5);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float w = ((x + y) % 4 < 2 ? 0.97f : 0.86f) + 0.06f * ((float)rnd.NextDouble() - 0.5f);
                float big = 0.94f + 0.06f * Mathf.Sin(2f * Mathf.PI * x / N * 2f) * Mathf.Sin(2f * Mathf.PI * y / N * 3f);
                byte b = (byte)(255f * Mathf.Clamp01(w * big)); px[y * N + x] = new Color32(b, b, b, 255);
            }
            weave.SetPixels32(px); weave.Apply(true, true); return weave;
        }

        Transform Node(string n, Transform p, Vector3 at = default) { var t = new GameObject(n).transform; t.SetParent(p, false); t.localPosition = at; return t; }
        Transform Part(string n, Mesh mesh, Material m, Transform p, Vector3 at = default, Quaternion? rot = null, bool major = false)
        {
            if (!owned.Contains(mesh)) owned.Add(mesh);
            var t = Node(n, p, at); t.localRotation = rot ?? Quaternion.identity;
            if (shadowOnly && !major) return t; // el cuerpo propio solo necesita los volumenes grandes
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = shadowOnly ? ShadowCastingMode.ShadowsOnly : major ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return t;
        }
        static Vector4 V(float y, float rx, float rz, float z = 0f) => new Vector4(y, rx, rz, z);

        void Build(Look k, Transform parent, bool local)
        {
            Current = k; shadowOnly = local; Visible = !local;
            root = Node("CrewAvatar", parent);
            var skin = Plain(k.skin, 0.32f, "Crew_Skin"); var blush = Plain(Color.Lerp(k.skin, new Color(0.88f, 0.34f, 0.28f), 0.42f), 0.38f, "Crew_Nose");
            var hairM = Plain(k.hairC, k.hair == Hair.Slick ? 0.62f : 0.28f, "Crew_Hair"); var top = Cloth(k.top); var under = Cloth(k.under); var pants = Cloth(k.pants, 0.1f);
            var accent = Cloth(k.accent, 0.15f); var shoe = Plain(k.shoes, 0.3f, "Crew_Shoe"); var sole = Plain(new Color(0.88f, 0.85f, 0.78f), 0.25f, "Crew_Sole");
            var dark = Plain(new Color(0.045f, 0.04f, 0.045f), 0.55f, "Crew_Dark"); var white = Plain(new Color(0.95f, 0.93f, 0.88f), 0.75f, "Crew_Eye"); var brass = Plain(new Color(0.72f, 0.56f, 0.28f), 0.6f, "Crew_Button");
            float w = k.width;

            // ---- cadera, pantalon y piernas
            hips = Node("Hips", root, Vector3.up * HipY);
            Part("Pelvis", ToonMesh.Loft("Pelvis", new[] { V(-0.085f, 0.09f * w, 0.07f), V(-0.06f, 0.158f * w, 0.12f), V(0.02f, 0.178f * w, 0.132f), V(0.11f, 0.168f * w, 0.125f), V(0.13f, 0.13f * w, 0.09f) }, 24, 4, 2.3f), pants, hips, major: true);
            Part("Belt", ToonMesh.Loft("Belt", new[] { V(0.075f, 0.172f * w, 0.129f), V(0.08f, 0.181f * w, 0.137f), V(0.11f, 0.179f * w, 0.135f), V(0.115f, 0.168f * w, 0.126f) }, 24, 2, 2.3f), dark, hips);
            for (int s = 0; s < 2; s++)
            {
                thigh[s] = Part("Thigh", ToonMesh.Limb("Thigh", 0.095f * w, 0.073f * w, Thigh), pants, root, major: true);
                shin[s] = Part("Shin", ToonMesh.Limb("Shin", 0.073f * w, 0.066f * w, Shin), pants, root, major: true);
                foot[s] = Node("Foot", root);
                // zapatilla: puntera redonda, suela clara y cordones; el ruedo del pantalon apoya encima
                Part("Sole", ToonMesh.Loft("Sole", new[] { V(-Ankle, 0.05f, 0.11f, 0.045f), V(-Ankle + 0.006f, 0.063f, 0.142f, 0.045f), V(-Ankle + 0.028f, 0.063f, 0.142f, 0.045f), V(-Ankle + 0.032f, 0.05f, 0.12f, 0.045f) }, 22, 2, 2.6f), sole, foot[s], major: true);
                Part("Shoe", ToonMesh.Loft("Shoe", new[] { V(-Ankle + 0.026f, 0.058f, 0.136f, 0.045f), V(-Ankle + 0.05f, 0.061f, 0.135f, 0.043f), V(-Ankle + 0.085f, 0.054f, 0.098f, 0.014f), V(-Ankle + 0.125f, 0.05f, 0.064f, -0.018f), V(-Ankle + 0.15f, 0.045f, 0.056f, -0.02f) }, 22, 4, 2.3f), shoe, foot[s], major: true);
                for (int i = 0; i < 3; i++) Part("Lace", ToonMesh.Tube("Lace", new[] { new Vector3(-0.026f, 0f, 0f), new Vector3(0f, 0.006f, 0.004f), new Vector3(0.026f, 0f, 0f) }, 0.005f, 6), sole, foot[s], new Vector3(0f, 0.012f - i * 0.013f, 0.055f + i * 0.02f));
                Part("Hem", ToonMesh.Loft("Hem", new[] { V(-0.012f, 0.066f * w, 0.066f * w), V(-0.008f, 0.076f * w, 0.077f * w), V(0.028f, 0.076f * w, 0.077f * w), V(0.034f, 0.066f * w, 0.066f * w) }, 18, 2), pants, foot[s], new Vector3(0f, 0.045f, -0.016f));
            }

            // ---- torso: remera y campera con cuello, ruedo y bolsillos
            chest = Node("Chest", root, Vector3.up * HipY);
            Part("Shirt", ToonMesh.Loft("Shirt", new[] { V(0.06f, 0.158f * w, 0.118f), V(0.16f, 0.162f * w, 0.124f, 0.004f), V(0.30f, 0.182f * w, 0.134f, 0.006f), V(0.42f, 0.18f * w, 0.118f), V(0.49f, 0.115f * w, 0.082f, -0.004f), V(0.525f, 0.066f, 0.062f), V(0.535f, 0.05f, 0.05f) }, 26, 5, 2.25f), k.openJacket ? under : top, chest, major: true);
            if (k.openJacket) Jacket(w, k.vest.a > 0f ? Cloth(k.vest, 0.2f) : top, brass); // chaleco: otra tela que las mangas
            else
            {   // buzo grueso: cuello redondo, elastico y franjas al pecho
                Part("Neck_Band", ToonMesh.Loft("Neck_Band", new[] { V(0.485f, 0.10f, 0.086f), V(0.50f, 0.106f, 0.092f), V(0.52f, 0.088f, 0.078f), V(0.525f, 0.078f, 0.07f) }, 24, 2), accent, chest);
                Part("Waist_Band", ToonMesh.Loft("Waist_Band", new[] { V(0.02f, 0.17f * w, 0.13f), V(0.025f, 0.182f * w, 0.142f), V(0.07f, 0.18f * w, 0.14f), V(0.076f, 0.166f * w, 0.128f) }, 26, 2, 2.3f), top, chest);
                Part("Stripe_A", ToonMesh.Loft("Stripe_A", new[] { V(0.285f, 0.1815f * w, 0.1345f, 0.006f), V(0.29f, 0.1865f * w, 0.1385f, 0.006f), V(0.325f, 0.1885f * w, 0.1385f, 0.005f), V(0.33f, 0.1835f * w, 0.1335f, 0.005f) }, 26, 2, 2.25f), accent, chest);
                Part("Stripe_B", ToonMesh.Loft("Stripe_B", new[] { V(0.238f, 0.172f * w, 0.129f, 0.005f), V(0.242f, 0.178f * w, 0.134f, 0.005f), V(0.262f, 0.181f * w, 0.1355f, 0.006f), V(0.266f, 0.1765f * w, 0.131f, 0.006f) }, 26, 2, 2.25f), under, chest);
            }
            Part("Neck", ToonMesh.Loft("Neck", new[] { V(0.47f, 0.066f, 0.062f), V(0.54f, 0.058f, 0.058f), V(0.64f, 0.062f, 0.062f) }, 16, 2), skin, chest);

            for (int s = 0; s < 2; s++)
            {
                upper[s] = Part("UpperArm", ToonMesh.Limb("UpperArm", 0.073f * Mathf.Lerp(1f, w, 0.6f), 0.057f, Upper), top, root, major: true);
                fore[s] = Part("ForeArm", ToonMesh.Limb("ForeArm", 0.058f, 0.05f, Fore), k.rolledSleeves ? skin : top, root, major: true);
            }

            if (k.bowtie)
            {   // moño: dos lazos y el nudo sobre el cuello de la camisa
                foreach (float s in new[] { -1f, 1f }) Part("Bow", ToonMesh.Ellipsoid("Bow", new Vector3(0.03f, 0.019f, 0.011f), 12, 8), accent, chest, new Vector3(s * 0.029f, 0.497f, 0.08f), Quaternion.Euler(0f, 0f, s * 8f));
                Part("Bow_Knot", ToonMesh.Ellipsoid("Bow_Knot", new Vector3(0.012f, 0.012f, 0.01f), 10, 8), accent, chest, new Vector3(0f, 0.497f, 0.087f));
            }
            BuildHead(k, skin, blush, hairM, accent, dark, white, sole);
            // la cara no recibe sombras: con la sombra suave de la escena la piel lisa se llenaba de motas (acne de sombra)
            if (!local) foreach (var r in head.GetComponentsInChildren<MeshRenderer>(true)) r.receiveShadows = false;
            if (hands) { if (local) DressOwnArms(skin, top); else DressHands(skin); }
            if (!motor) for (int s = 0; s < 2; s++) showHand[s] = SimpleHand(s, skin);
            lastPos = transform.position; Built = true;
            if (motor) Debug.Log($"[Crew] {motor.playerName}: {k.name} ({(local ? "solo sombra" : "visible")}) piezas={root.GetComponentsInChildren<Renderer>().Length}");
        }

        void Jacket(float w, Material top, Material brass)
        {
            var shell = ToonMesh.Loft("Jacket", new[] { V(0.02f, 0.186f * w, 0.146f), V(0.03f, 0.194f * w, 0.153f), V(0.16f, 0.186f * w, 0.146f, 0.002f), V(0.30f, 0.205f * w, 0.152f, 0.002f), V(0.42f, 0.203f * w, 0.134f, -0.004f), V(0.49f, 0.138f * w, 0.096f, -0.01f), V(0.505f, 0.10f * w, 0.08f, -0.014f) }, 44, 5, 2.3f);
            Part("Jacket", OpenFront(shell, 44, 4), top, chest, major: true);
            foreach (float s in new[] { -1f, 1f })
            {   // borde del cierre y bolsillo
                Part("Placket", ToonMesh.Tube("Placket", new[] { new Vector3(s * 0.100f * w, 0.03f, 0.134f), new Vector3(s * 0.097f * w, 0.16f, 0.129f), new Vector3(s * 0.106f * w, 0.30f, 0.135f), new Vector3(s * 0.102f * w, 0.42f, 0.113f), new Vector3(s * 0.076f * w, 0.49f, 0.074f) }, 0.011f, 8), top, chest);
                Part("Pocket", ToonMesh.Loft("Pocket", new[] { V(-0.032f, 0.026f, 0.004f), V(-0.028f, 0.033f, 0.008f), V(0.03f, 0.035f, 0.008f), V(0.034f, 0.03f, 0.004f) }, 16, 2, 4f), top, chest, new Vector3(s * 0.137f * w, 0.33f, 0.128f), Quaternion.Euler(-4f, s * 32f, 0f));
                Part("Button", ToonMesh.Ellipsoid("Button", new Vector3(0.007f, 0.007f, 0.004f), 10, 6), brass, chest, new Vector3(s * 0.141f * w, 0.352f, 0.137f));
            }
            Part("Hem_Band", OpenFront(ToonMesh.Loft("Hem_Band", new[] { V(0.005f, 0.185f * w, 0.145f), V(0.01f, 0.199f * w, 0.158f), V(0.045f, 0.199f * w, 0.158f), V(0.05f, 0.188f * w, 0.148f) }, 44, 2, 2.3f), 44, 4), top, chest);
            Part("Collar", ToonMesh.Tube("Collar", new[] { new Vector3(0.088f * w, 0.47f, 0.085f), new Vector3(0.112f, 0.515f, 0.03f), new Vector3(0.08f, 0.54f, -0.05f), new Vector3(0f, 0.548f, -0.08f), new Vector3(-0.08f, 0.54f, -0.05f), new Vector3(-0.112f, 0.515f, 0.03f), new Vector3(-0.088f * w, 0.47f, 0.085f) }, 0.023f, 10), top, chest);
        }

        /// Abre el frente de una superficie de revolucion (campera): quita las columnas centrales del frente (+z, columna 0) y
        /// agrega la cara de adentro para que el borde no se vea transparente.
        static Mesh OpenFront(Mesh m, int seg, int cols)
        {
            var src = m.triangles; var t = new List<int>();
            for (int i = 0; i < src.Length; i += 6)
            {
                int c = (i / 6) % seg; if (c < cols || c >= seg - cols) continue;
                for (int j = 0; j < 6; j++) t.Add(src[i + j]);
            }
            int n = m.vertexCount; var v = new List<Vector3>(m.vertices); var nr = new List<Vector3>(m.normals); var uv = new List<Vector2>(m.uv);
            for (int i = 0; i < n; i++) { v.Add(v[i] - nr[i] * 0.008f); nr.Add(-nr[i]); uv.Add(uv[i]); }
            int k = t.Count; for (int i = 0; i < k; i += 3) { t.Add(n + t[i]); t.Add(n + t[i + 2]); t.Add(n + t[i + 1]); }
            m.Clear(); m.SetVertices(v); m.SetNormals(nr); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        static float SkullShape(Vector3 d)
        {
            float front = Mathf.Max(0f, d.z), side = Mathf.Abs(d.x);
            float f = 1f;
            f += 0.07f * Mathf.Exp(-((side - 0.55f) * (side - 0.55f) + (d.y + 0.25f) * (d.y + 0.25f)) / 0.05f) * front;  // cachetes
            f += 0.05f * Mathf.Exp(-(d.x * d.x / 0.05f + (d.y + 0.78f) * (d.y + 0.78f) / 0.04f)) * front;                 // menton
            f -= 0.05f * Mathf.Exp(-((side - 0.38f) * (side - 0.38f) + (d.y - 0.08f) * (d.y - 0.08f)) / 0.02f) * front;   // cuencas
            f -= 0.05f * Mathf.Max(0f, -d.y) * side;                                                                      // mandibula mas angosta
            return f;
        }
        static readonly Vector3 Skull = new Vector3(0.152f, 0.178f, 0.158f);
        static Vector3 OnSkull(float x, float y, float z) { var d = new Vector3(x, y, z).normalized; return Vector3.Scale(d, Skull) * SkullShape(d); }
        static Vector3 Face(float x, float y) => OnSkull(x, y, Mathf.Sqrt(Mathf.Max(0.05f, 1f - x * x - y * y)));

        void BuildHead(Look k, Material skin, Material nose, Material hairM, Material accent, Material dark, Material white, Material cream)
        {
            head = Node("Head", root, Vector3.up * HeadY);
            Part("Skull", ToonMesh.Ellipsoid("Skull", Skull, 32, 24, SkullShape), skin, head, major: true);
            Part("Nose", ToonMesh.Ellipsoid("Nose", new Vector3(0.027f, 0.025f, 0.031f), 16, 12), nose, head, Face(0f, -0.14f) + Vector3.forward * 0.013f);
            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? -1f : 1f;
                Part("Ear", ToonMesh.Ellipsoid("Ear", new Vector3(0.015f, 0.036f, 0.026f), 14, 10), skin, head, OnSkull(sx, -0.02f, -0.1f), Quaternion.Euler(0f, sx * -18f, 0f));
                var eye = Node("Eye", head, Face(sx * 0.34f, 0.08f) * 0.93f);
                Part("Ball", ToonMesh.Ellipsoid("Ball", Vector3.one * 0.029f, 18, 14), white, eye);
                pupil[s] = Node("Look", eye);
                Part("Pupil", ToonMesh.Ellipsoid("Pupil", new Vector3(0.0135f, 0.0150f, 0.006f), 14, 10), dark, pupil[s], new Vector3(0f, 0f, 0.0255f));
                Part("Glint", ToonMesh.Ellipsoid("Glint", Vector3.one * 0.0038f, 8, 6), white, pupil[s], new Vector3(0.005f, 0.006f, 0.0312f));
                lid[s] = Node("Lid", eye);
                Part("LidMesh", Lid(0.0315f), skin, lid[s]);
                browAt[s] = Face(sx * 0.36f, 0.36f) + Vector3.forward * 0.006f;
                brow[s] = Part("Brow", ToonMesh.Tube("Brow", new[] { new Vector3(-0.032f, -0.004f, -0.004f), new Vector3(0f, 0.004f, 0.002f), new Vector3(0.032f, -0.004f, -0.004f) }, k.beard ? 0.0105f : 0.0078f, 8, false, 0.6f), hairM, head, browAt[s], Quaternion.Euler(0f, sx * 20f, 0f));
            }
            // boca: media sonrisa; se abre con el esfuerzo y al caer
            mouth = Part("Mouth", ToonMesh.Tube("Mouth", new[] { new Vector3(-0.034f, 0.008f, -0.008f), new Vector3(-0.016f, -0.002f, 0f), new Vector3(0.004f, -0.004f, 0.001f), new Vector3(0.024f, 0.003f, -0.002f), new Vector3(0.037f, 0.013f, -0.009f) }, 0.0055f, 8, false, 0.5f), Plain(new Color(0.34f, 0.10f, 0.10f), 0.3f, "Crew_Mouth"), head, Face(0f, -0.47f) + Vector3.forward * 0.002f);

            switch (k.hair)
            {
                case Hair.Cap:
                    HairCap(hairM, 0.008f, -0.42f, 0.16f, 0f);
                    Part("Cap", ToonMesh.Loft("Cap", new[] { V(0.048f, 0.160f, 0.168f, -0.002f), V(0.052f, 0.168f, 0.176f, -0.002f), V(0.11f, 0.160f, 0.168f, -0.004f), V(0.165f, 0.118f, 0.125f, -0.004f), V(0.192f, 0.05f, 0.053f, -0.004f), V(0.197f, 0.004f, 0.004f, -0.004f) }, 28, 5), accent, head, rot: Quaternion.Euler(-7f, 0f, 0f), major: true);
                    Part("Cap_Button", ToonMesh.Ellipsoid("Cap_Button", new Vector3(0.012f, 0.007f, 0.012f), 12, 8), cream, head, new Vector3(0f, 0.196f, -0.027f));
                    Part("Cap_Visor", ToonMesh.Loft("Cap_Visor", new[] { V(-0.005f, 0.095f, 0.075f), V(-0.003f, 0.108f, 0.088f), V(0.005f, 0.108f, 0.088f), V(0.008f, 0.095f, 0.076f) }, 26, 2, 2.4f), accent, head, new Vector3(0f, 0.066f, 0.175f), Quaternion.Euler(9f, 0f, 0f), true);
                    Part("Cap_Patch", ToonMesh.Ellipsoid("Cap_Patch", new Vector3(0.036f, 0.027f, 0.006f), 18, 10), cream, head, new Vector3(0f, 0.128f, 0.151f), Quaternion.Euler(-24f, 0f, 0f));
                    break;
                case Hair.Bun:
                    HairCap(hairM, 0.020f, -0.52f, 0.46f, 0.12f);
                    Part("Bun", ToonMesh.Ellipsoid("Bun", new Vector3(0.068f, 0.062f, 0.066f), 20, 14, d => 1f + 0.05f * Mathf.Sin(d.y * 18f + Mathf.Atan2(d.x, d.z) * 2f)), hairM, head, new Vector3(0f, 0.205f, -0.055f), major: true);
                    Part("Bun_Tie", ToonMesh.Loft("Bun_Tie", new[] { V(-0.012f, 0.040f, 0.040f), V(0f, 0.047f, 0.047f), V(0.012f, 0.040f, 0.040f) }, 18, 3), accent, head, new Vector3(0f, 0.163f, -0.043f), Quaternion.Euler(-14f, 0f, 0f));
                    foreach (float s in new[] { -1f, 1f }) Part("Lock", ToonMesh.Tube("Lock", new[] { OnSkull(s * 0.82f, 0.42f, 0.5f), OnSkull(s * 0.98f, 0.1f, 0.36f) + Vector3.right * s * 0.008f, OnSkull(s * 0.95f, -0.28f, 0.34f) + Vector3.right * s * 0.012f }, 0.0115f, 8, false, 0.35f), hairM, head);
                    break;
                case Hair.Beanie:
                    HairCap(hairM, 0.008f, -0.5f, 0.2f, 0f);
                    Part("Beanie", ToonMesh.Loft("Beanie", new[] { V(0.07f, 0.158f, 0.166f, -0.006f), V(0.11f, 0.162f, 0.168f, -0.008f), V(0.165f, 0.137f, 0.143f, -0.014f), V(0.213f, 0.078f, 0.082f, -0.022f), V(0.231f, 0.022f, 0.024f, -0.026f), V(0.234f, 0.003f, 0.003f, -0.026f) }, 28, 5), accent, head, rot: Quaternion.Euler(-9f, 0f, 0f), major: true);
                    Part("Beanie_Fold", ToonMesh.Loft("Beanie_Fold", new[] { V(0.042f, 0.158f, 0.165f, -0.004f), V(0.05f, 0.172f, 0.179f, -0.004f), V(0.09f, 0.172f, 0.179f, -0.006f), V(0.098f, 0.158f, 0.165f, -0.006f) }, 28, 3), accent, head, rot: Quaternion.Euler(-9f, 0f, 0f), major: true);
                    break;
                case Hair.Slick:
                    // peinado para atras, a la gomina. Sesion 25: la linea del pelo subio (0,30 -> 0,48: antes tapaba las cejas y parecia
                    // un casco) y la raya al costado se marca mas; el material brilla (ver hairM)
                    HairCap(hairM, 0.009f, -0.40f, 0.48f, 0.1f);
                    break;
                case Hair.Curls:
                    HairCap(hairM, 0.016f, -0.45f, 0.52f, 0.1f);
                    var curl = ToonMesh.Ellipsoid("Curl", Vector3.one, 12, 9, d => 1f + 0.07f * Mathf.Sin(d.x * 9f) * Mathf.Sin(d.y * 8f + 1f));
                    for (int i = 0; i < 46; i++)
                    {   // espiral de Fibonacci: rulos por todo el casquete menos la cara
                        float y = 1f - (i + 0.5f) / 46f * 1.5f, q = i * 2.39996f, c = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)); var d = new Vector3(Mathf.Sin(q) * c, y, Mathf.Cos(q) * c);
                        if (d.z > 0.25f && d.y < 0.5f) continue;
                        var t = Part("Curl", curl, hairM, head, OnSkull(d.x, d.y, d.z) * 1.15f, Quaternion.Euler(i * 47f, i * 71f, 0f), i % 3 == 0); t.localScale = Vector3.one * (0.043f + 0.011f * Mathf.Sin(i * 1.9f));
                    }
                    break;
            }
            if (k.headphones)
            {   // auriculares colgados del cuello
                var band = new Vector3[13]; for (int i = 0; i < band.Length; i++) { float a = Mathf.Lerp(-96f, 96f, i / 12f) * Mathf.Deg2Rad; band[i] = new Vector3(Mathf.Sin(a) * 0.132f, 0f, -Mathf.Cos(a) * 0.118f); }
                Part("Phones_Band", ToonMesh.Tube("Phones_Band", band, 0.011f, 10), dark, chest, new Vector3(0f, 0.545f, 0.0f), Quaternion.Euler(-10f, 0f, 0f));
                foreach (float s in new[] { -1f, 1f }) Part("Phones_Cup", ToonMesh.Ellipsoid("Phones_Cup", new Vector3(0.022f, 0.036f, 0.036f), 16, 10), dark, chest, new Vector3(s * 0.125f, 0.52f, 0.045f));
            }
            if (k.glasses)
                for (int s = 0; s < 2; s++)
                {
                    float sx = s == 0 ? -1f : 1f; var rim = new Vector3[24]; for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12f; rim[i] = new Vector3(Mathf.Cos(a) * 0.041f, Mathf.Sin(a) * 0.037f, 0f); }
                    var c = Face(sx * 0.36f, 0.06f) + Vector3.forward * 0.028f;
                    Part("Rim", ToonMesh.Tube("Rim", rim, 0.0048f, 8, true), dark, head, c, Quaternion.Euler(0f, sx * 12f, 0f));
                    Part("Temple", ToonMesh.Tube("Temple", new[] { c + new Vector3(sx * 0.04f, 0.006f, -0.008f), OnSkull(sx * 0.95f, 0.07f, 0.35f) + Vector3.right * sx * 0.008f, OnSkull(sx, 0.07f, -0.1f) + Vector3.right * sx * 0.006f }, 0.0038f, 6), dark, head);
                    if (s == 0) Part("Bridge", ToonMesh.Tube("Bridge", new[] { c + new Vector3(0.039f, 0.006f, 0.006f), new Vector3(0f, c.y + 0.014f, c.z + 0.014f), new Vector3(-c.x - 0.039f, c.y + 0.006f, c.z + 0.006f) }, 0.004f, 6), dark, head);
                }
            if (k.moustache && !k.beard)
                foreach (float s in new[] { -1f, 1f }) Part("Moustache", ToonMesh.Tube("Moustache", new[] { Face(0f, -0.29f) + Vector3.forward * 0.01f, Face(s * 0.17f, -0.33f) + Vector3.forward * 0.012f, Face(s * 0.34f, -0.36f) + Vector3.forward * 0.006f, Face(s * 0.43f, -0.25f) + Vector3.forward * 0.002f }, 0.0165f, 10, false, 0.35f), hairM, head);
            if (k.beard)
            {
                Part("Beard", Beard(), hairM, head, major: true);
                foreach (float s in new[] { -1f, 1f }) Part("Moustache", ToonMesh.Tube("Moustache", new[] { Face(0f, -0.30f) + Vector3.forward * 0.008f, Face(s * 0.16f, -0.34f) + Vector3.forward * 0.008f, Face(s * 0.33f, -0.45f) + Vector3.forward * 0.003f }, 0.0135f, 10, false, 0.45f), hairM, head);
            }
        }

        /// Parpado: medio casco que cubre la mitad de arriba del ojo; gira en x para cerrar.
        static Mesh Lid(float r) => ToonMesh.Ellipsoid("Lid", Vector3.one * r, 18, 14, d => d.y < 0f ? 0.88f : 1f);

        /// wrap: la malla da la vuelta entera (columna 0 = columna cols); se promedian las normales de la costura.
        static Mesh Shell(string n, List<Vector3> v, int cols, int rows, bool wrap = false)
        {
            var t = new List<int>(); var uv = new List<Vector2>();
            for (int j = 0; j <= rows; j++) for (int i = 0; i <= cols; i++) uv.Add(new Vector2(i / (float)cols * 4f, j / (float)rows));
            for (int j = 0; j < rows; j++) for (int i = 0; i < cols; i++) { int a = j * (cols + 1) + i, b = a + cols + 1; t.Add(a); t.Add(a + 1); t.Add(b); t.Add(a + 1); t.Add(b + 1); t.Add(b); }
            var m = new Mesh { name = n }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            if (wrap)
            {   // sesion 25: sin esto quedaba una raya de luz en la costura (en el pelo, justo en el medio de la frente)
                var nr = m.normals;
                for (int j = 0; j <= rows; j++) { int a = j * (cols + 1), b = a + cols; nr[a] = nr[b] = (nr[a] + nr[b]).normalized; }
                m.normals = nr;
            }
            return m;
        }

        /// Casquete de pelo pegado al craneo. 'low' altura en la nuca, 'front' altura de la linea del pelo en la frente.
        void HairCap(Material m, float thick, float low, float front, float part)
        {
            // sesion 25: 96 x 16 (antes 40 x 12) y el borde apoyado 1,2 mm sobre la piel (antes 4 mm adentro). El borde era el corte
            // del casquete con el craneo facetado y salia dentado sobre la frente.
            const int A = 96, B = 16; var v = new List<Vector3>();
            for (int j = 0; j <= B; j++)
                for (int i = 0; i <= A; i++)
                {
                    float q = 2f * Mathf.PI * i / A, f = Mathf.Cos(q); // 1 = frente, -1 = nuca
                    float line = f > 0.2f ? Mathf.Lerp(0.02f, front + part * Mathf.Sin(q) * 0.6f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.75f, f))) : Mathf.Lerp(low, 0.02f, Mathf.InverseLerp(-0.6f, 0.2f, f));
                    float y = Mathf.Lerp(line, 1f, j / (float)B), c = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)); var d = new Vector3(Mathf.Sin(q) * c, y, Mathf.Cos(q) * c);
                    float edge = Mathf.Clamp01(j / 3f), strand = 0.0016f * Mathf.Sin(q * 22f + y * 7f);
                    v.Add(OnSkull(d.x, d.y, d.z) + d * (Mathf.Lerp(0.0012f, thick, Mathf.Sqrt(edge)) + strand * edge));
                }
            Part("Hair", Shell("HairCap", v, A, B, wrap: true), m, head, major: true);
        }

        /// Barba cerrada: capa sobre la mandibula de patilla a patilla, mas gruesa en el menton.
        static Mesh Beard()
        {
            const int A = 30, B = 10; var v = new List<Vector3>();
            for (int j = 0; j <= B; j++)
                for (int i = 0; i <= A; i++)
                {
                    float u = i / (float)A * 2f - 1f, q = u * 98f * Mathf.Deg2Rad, a = Mathf.Abs(u);
                    float hi = Mathf.Lerp(-0.52f, 0.02f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.22f, 0.9f, a))), w = j / (float)B, y = Mathf.Lerp(-0.96f, hi, w), c = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                    var d = new Vector3(Mathf.Sin(q) * c, y, Mathf.Cos(q) * c);
                    float edge = Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(Mathf.PI * (w * 0.5f + 0.5f)))) * Mathf.Sqrt(Mathf.Max(0f, 1f - a * a * a));
                    v.Add(OnSkull(d.x, d.y, d.z) + d * (-0.003f + edge * (0.016f + 0.018f * (1f - a)) + 0.0015f * Mathf.Sin(q * 26f + y * 11f)));
                }
            return Shell("Beard", v, A, B);
        }

        /// Las manos ya existen (HandRig): toman la piel de este personaje; la manga suelta se oculta porque ahora hay brazo.
        void DressHands(Material skin)
        {
            for (int h = 0; h < 2; h++)
            {
                var rig = hands.Rig(h); if (!rig) continue;
                foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.StartsWith("Sleeve")) r.enabled = false;
                    else if (r != rig.Cuff) r.sharedMaterial = skin;
                }
            }
        }
        /// Primera persona: las mangas y la piel que ve cada uno son las de su personaje (antes, azul marino para todos).
        void DressOwnArms(Material skin, Material sleeve)
        {
            int layer = RenderingLayerMask.NameToRenderingLayer("Manos");
            uint mask = layer > 0 ? 1u << layer : 0u;
            if (mask != 0u && hands.cam)
            {
                // Rebote desde arriba y a la izquierda de la vista, limitado a los brazos propios.
                var fill = new GameObject("Hands_Bounce").AddComponent<Light>();
                fill.transform.SetParent(hands.cam.transform, false);
                fill.transform.localPosition = new Vector3(-0.19f, 0.38f, 0.12f);
                fill.type = LightType.Point;
                fill.color = new Color(1f, 0.89f, 0.76f);
                fill.intensity = 0.16f;
                fill.range = 1.65f;
                fill.shadows = LightShadows.None;
                fill.GetUniversalAdditionalLightData().renderingLayers = mask;
            }
            for (int h = 0; h < 2; h++)
            {
                var rig = hands.Rig(h); if (!rig) continue;
                foreach (var r in rig.GetComponentsInChildren<Renderer>(true))
                {
                    r.renderingLayerMask |= mask;
                    if (r != rig.Cuff) r.sharedMaterial = r.name.StartsWith("Sleeve") ? sleeve : skin;
                }
            }
        }
        /// Mano relajada de la vitrina (sin PlayerHands): palma, dedos juntos a medio cerrar y pulgar.
        Transform SimpleHand(int s, Material skin)
        {
            float inner = s == 0 ? 1f : -1f; var h = Node("Hand", root);
            Part("Palm", ToonMesh.Ellipsoid("Palm", new Vector3(0.044f, 0.022f, 0.05f), 16, 12), skin, h);
            for (int i = 0; i < 4; i++) Part("Finger", ToonMesh.Tube("Finger", new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, -0.008f, 0.032f), new Vector3(0f, -0.032f, 0.052f) }, 0.0105f, 8, false, 0.8f), skin, h, new Vector3((-0.03f + i * 0.02f) * inner, 0f, 0.036f));
            Part("Thumb", ToonMesh.Tube("Thumb", new[] { Vector3.zero, new Vector3(0.014f * inner, -0.006f, 0.026f), new Vector3(0.012f * inner, -0.014f, 0.05f) }, 0.0125f, 8, false, 0.8f), skin, h, new Vector3(0.034f * inner, -0.004f, 0.0f));
            return h;
        }

        // ------------------------------------------------------------------ animacion
        void LateUpdate()
        {
            if (!Built) return;
            float dt = Time.deltaTime; if (dt <= 0f && posed) return;
            var st = motor ? motor.State : PlayerState.Active;
            bool down = st == PlayerState.Fallen;
            // velocidad medida de la pose dibujada: sirve igual en anfitrion e invitados, sin estado nuevo en la red
            Vector3 p = transform.position;
            if (dt > 0f)
            {
                Vector3 v = (p - lastPos) / dt; lastPos = p; v.y = 0f; if (v.magnitude > 12f) v = Vector3.zero; // reubicado
                vel = Vector3.Lerp(vel, v, 1f - Mathf.Exp(-12f * dt));
            }
            crouch = Mathf.MoveTowards(crouch, !down && motor && motor.Crouching ? 1f : 0f, dt * 5f);
            fall = Mathf.MoveTowards(fall, down ? 1f : 0f, dt * (down ? 3.6f : 2.2f)); float f = Mathf.SmoothStep(0f, 1f, fall);
            bool held = hands && hands.AnyHeld;
            effort = Mathf.MoveTowards(effort, held && hands.EffortActive ? 1f : 0f, dt * 5f);
            idle += dt;

            root.localScale = Vector3.one * Current.height;
            // caida: queda boca arriba, centrado en su capsula
            root.localRotation = Quaternion.Euler(-84f * f, 0f, 6f * f); root.localPosition = new Vector3(0f, 0.15f * f, 0.82f * f);

            Vector3 lv = transform.InverseTransformDirection(vel); float speed = lv.magnitude, gait = Mathf.Clamp01(speed / 1.2f) * (1f - f);
            float stride = Mathf.Lerp(0.16f, 0.32f, Mathf.Clamp01(speed / 4f));
            phase = Mathf.Repeat(phase + dt * speed / (stride * 4f) * 2f * Mathf.PI, 2f * Mathf.PI);
            Vector3 dir = speed > 0.05f ? lv / speed : Vector3.forward;
            float breathe = Mathf.Sin(idle * 1.9f) * 0.004f, bob = -Mathf.Abs(Mathf.Sin(phase)) * 0.028f * gait;
            float hipY = Mathf.Lerp(HipY, 0.50f, crouch) + bob, sway = Mathf.Sin(phase) * 0.016f * gait;

            // torso: se inclina al caminar, al agacharse y en contra del tiron cuando hace fuerza
            float pull = held ? Mathf.Clamp01(-lv.z) : 0f;
            float wantLean = lv.z * 2.2f + crouch * 26f + (held ? 5f : 0f) - effort * (8f + 10f * pull);
            lean = Mathf.Lerp(lean, wantLean * (1f - f), 1f - Mathf.Exp(-9f * dt));
            var hipAt = new Vector3(sway, hipY, -crouch * 0.12f);
            hips.localPosition = hipAt; hips.localRotation = Quaternion.Euler(lean * 0.35f, Mathf.Sin(phase) * 7f * gait, 0f);
            var torso = Quaternion.Euler(lean, -Mathf.Sin(phase) * 5f * gait, -sway * 48f);
            chest.localPosition = hipAt; chest.localRotation = torso; chest.localScale = new Vector3(1f, 1f + breathe, 1f + breathe * 3f);

            // cabeza: mira donde mira el jugador (el anfitrion conoce su inclinacion; en otro invitado queda de frente)
            float lookPitch = motor ? Mathf.Clamp(motor.Pitch, -50f, 45f) * 0.75f : Mathf.Sin(idle * 0.6f) * 2f;
            float lookYaw = motor ? Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y, motor.Yaw), -60f, 60f) : Mathf.Sin(idle * 0.37f) * 9f;
            if (!motor && GazeAt.HasValue)
            {   // vitrina con mirada (barman): la cabeza busca un punto del mundo
                Vector3 g = root.InverseTransformPoint(GazeAt.Value) - new Vector3(0f, HeadY, 0f);
                lookYaw = Mathf.Clamp(Mathf.Atan2(g.x, g.z) * Mathf.Rad2Deg, -70f, 70f) + GazeYaw;
                lookPitch = Mathf.Clamp(-Mathf.Atan2(g.y, new Vector2(g.x, g.z).magnitude) * Mathf.Rad2Deg, -40f, 45f);
            }
            float hk = 1f - Mathf.Exp(-14f * dt);
            headPitch = Mathf.Lerp(headPitch, down ? -8f : lookPitch, hk); headYaw = Mathf.Lerp(headYaw, down ? Mathf.Sin(idle * 2.2f) * 14f : lookYaw, hk);
            head.localPosition = hipAt + torso * new Vector3(0f, HeadY - HipY, 0.012f); head.localRotation = Quaternion.Euler(headPitch + lean * 0.25f, headYaw, effort * Mathf.Sin(idle * 31f) * 0.8f);

            for (int s = 0; s < 2; s++) { Leg(s, hipAt, dir, stride, gait, f); Arm(s, hipAt, torso, gait, f, st, dt); }
            Expression(st, dt);
            posed = true;
        }

        void Leg(int s, Vector3 hipAt, Vector3 dir, float stride, float gait, float f)
        {
            float sx = s == 0 ? -1f : 1f, ph = phase + (s == 0 ? 0f : Mathf.PI), sn = Mathf.Sin(ph), cs = Mathf.Max(0f, Mathf.Cos(ph));
            Vector3 hip = hipAt + hips.localRotation * new Vector3(sx * HipX * Current.width, -0.03f, 0f);
            // plantado para tirar: con esfuerzo abre las piernas y adelanta una
            Vector3 ankle = new Vector3(sx * (0.125f + 0.05f * crouch + 0.03f * effort), Ankle, -sx * (0.03f + 0.13f * effort));
            ankle += dir * (sn * stride * gait) + Vector3.up * (cs * 0.115f * gait);
            if (f > 0f) ankle = Vector3.Lerp(ankle, new Vector3(sx * 0.2f, s == 0 ? 0.20f : 0.10f, s == 0 ? 0.10f : 0.02f), f);
            Vector3 knee = Joint(hip, ref ankle, Thigh, Shin, new Vector3(sx * (0.18f + 0.35f * crouch), 0f, 1f));
            Span(thigh[s], hip, knee, Thigh); Span(shin[s], knee, ankle, Shin);
            float roll = gait * Mathf.Lerp(-12f, 26f, (1f - sn) * 0.5f) * Mathf.Clamp01(cs * 2f) * (dir.z < 0f ? -1f : 1f);
            foot[s].localPosition = ankle; foot[s].localRotation = Quaternion.Euler(roll - 25f * f, sx * 9f, 0f);
        }

        void Arm(int s, Vector3 hipAt, Quaternion torso, float gait, float f, PlayerState st, float dt)
        {
            float sx = s == 0 ? -1f : 1f, shX = ShoulderX * Mathf.Lerp(1f, Current.width, 0.9f) - 0.012f;
            Vector3 sh = hipAt + torso * new Vector3(sx * shX, ChestY - HipY - 0.005f, -0.004f);
            var vis = hands ? hands.HandVisual(s) : null; bool holding = hands && hands.HeldSocketId(s) != "";
            handW[s] = Mathf.MoveTowards(handW[s], holding ? 1f : 0f, dt * 7f); float w = Mathf.SmoothStep(0f, 1f, handW[s]);
            // mano suelta: brazo colgando que acompaña el paso; caido: brazos abiertos; trastabillando: al aire
            float swing = -Mathf.Sin(phase + (s == 0 ? 0f : Mathf.PI));
            Vector3 rest = sh + new Vector3(sx * 0.055f, -0.60f + Mathf.Abs(swing) * 0.03f * gait, 0.045f + swing * 0.17f * gait + crouch * 0.16f);
            Quaternion restRot = Quaternion.LookRotation(new Vector3(-sx * 0.10f, -1f, 0.16f + swing * 0.35f * gait), new Vector3(sx, 0f, 0.25f));
            if (st == PlayerState.Stumble) { rest = sh + new Vector3(sx * 0.36f, 0.02f + 0.06f * Mathf.Sin(idle * 17f + s * 2f), 0.2f); restRot = Quaternion.LookRotation(new Vector3(sx * 0.7f, 0.35f, 0.5f), Vector3.up); }
            if (f > 0f) { rest = Vector3.Lerp(rest, sh + new Vector3(sx * 0.42f, s == 0 ? 0.05f : -0.22f, -0.06f), f); restRot = Quaternion.Slerp(restRot, Quaternion.LookRotation(new Vector3(sx, s == 0 ? 0.35f : -0.5f, 0f), Vector3.forward), f); }
            float pw = PoseWeight[s] > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(PoseWeight[s])) : 0f;
            if (pw > 0f) { rest = Vector3.Lerp(rest, PoseHand[s], pw); restRot = Quaternion.Slerp(restRot, PoseRot[s], pw); }
            Vector3 palm = rest; Quaternion rot = restRot;
            if (vis && (Visible || holding))
            {   // la mano la mueve PlayerHands hacia el agarre; suelta, la pone el brazo (antes flotaba a 75 cm de la cara)
                Vector3 g = root.InverseTransformPoint(vis.position); Quaternion gr = Quaternion.Inverse(root.rotation) * vis.rotation;
                palm = Vector3.Lerp(rest, g, w); rot = Quaternion.Slerp(restRot, gr, w);
            }
            Vector3 wrist = palm - rot * Vector3.forward * 0.085f;
            // con pose (barman) el codo va abajo y afuera: con la mano cerca del pecho, el polo de atras lo metia en el torso y el antebrazo salia del menton
            Vector3 free = wrist; Vector3 elbow = Joint(sh, ref free, Upper, Fore, Vector3.Lerp(new Vector3(sx * Mathf.Lerp(0.3f, 0.75f, w), -0.55f * w, -1f + 0.4f * w), new Vector3(sx * 0.7f, -1f, -0.25f), pw));
            // agarre mas lejos que el brazo: el brazo se estira (dibujo animado); la mano no se despega del punto
            if ((wrist - free).sqrMagnitude > 1e-6f) elbow += (wrist - free) * 0.5f;
            Span(upper[s], sh, elbow, Upper); Span(fore[s], elbow, wrist, Fore);
            if (vis && Visible && w < 1f) vis.SetPositionAndRotation(root.TransformPoint(palm), root.rotation * rot);
            if (showHand[s]) { showHand[s].localPosition = palm; showHand[s].localRotation = rot; }
        }

        /// Articulacion del medio de dos segmentos; si el objetivo no se alcanza, lo acerca al maximo del miembro.
        static Vector3 Joint(Vector3 a, ref Vector3 b, float la, float lb, Vector3 pole)
        {
            Vector3 d = b - a; float max = (la + lb) * 0.995f, len = Mathf.Clamp(d.magnitude, Mathf.Abs(la - lb) + 0.02f, max); d = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.down;
            b = a + d * len; float x = (la * la - lb * lb + len * len) / (2f * len), h = Mathf.Sqrt(Mathf.Max(0f, la * la - x * x));
            Vector3 n = Vector3.ProjectOnPlane(pole, d); n = n.sqrMagnitude > 1e-6f ? n.normalized : Vector3.Cross(d, Vector3.right).normalized;
            return a + d * x + n * h;
        }
        static void Span(Transform t, Vector3 a, Vector3 b, float length)
        {
            Vector3 d = b - a; float l = Mathf.Max(0.02f, d.magnitude); t.localPosition = a;
            t.localRotation = Quaternion.LookRotation(d / l, Mathf.Abs(d.y / l) > 0.95f ? Vector3.forward : Vector3.up); t.localScale = new Vector3(1f, 1f, l);
        }

        float eyeClosure, browHeight, browTilt, jawOpen;

        void Expression(PlayerState st, float dt)
        {
            if (!Visible) return;
            if (Time.time >= blinkAt) { blinkT = 0.15f; blinkAt = Time.time + Random.Range(2.2f, 5.2f); }
            float blink = blinkT > 0f ? Mathf.Sin(Mathf.Clamp01(1f - blinkT / 0.15f) * Mathf.PI) : 0f; blinkT -= dt;
            bool down = st == PlayerState.Fallen, shock = st == PlayerState.Stumble;
            float response = 1f - Mathf.Exp(-(shock ? 32f : 14f) * dt);
            eyeClosure = Mathf.Lerp(eyeClosure, down ? 0.75f : shock ? 0f : 0.22f + 0.3f * effort, response);
            browHeight = Mathf.Lerp(browHeight, shock ? 1f : down ? 0.4f : -0.5f * effort, response);
            browTilt = Mathf.Lerp(browTilt, effort * 16f - (down ? 14f : 0f), response);
            float close = Mathf.Max(blink, eyeClosure);
            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? -1f : 1f;
                lid[s].localRotation = Quaternion.Euler(Mathf.Lerp(-78f, 62f, close), 0f, 0f);
                brow[s].localPosition = browAt[s] + Vector3.up * (0.012f * browHeight); brow[s].localRotation = Quaternion.Euler(0f, sx * 20f, sx * browTilt);
                pupil[s].localRotation = down ? Quaternion.Euler(Mathf.Sin(idle * 7f + s) * 16f, Mathf.Cos(idle * 7f + s) * 18f, 0f) : Quaternion.Euler(Mathf.Sin(idle * 0.9f) * 3f, Mathf.Sin(idle * 0.53f) * 7f, 0f);
            }
            jawOpen = Mathf.Lerp(jawOpen, shock ? 1f : down ? 0.5f : effort * 0.6f, response);
            float open = Mathf.Max(jawOpen, Talk); mouth.localScale = new Vector3(1f - 0.25f * open, 1f + 2.2f * open, 1f);
        }
    }
}
