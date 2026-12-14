using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UncleExtraction.EditorTools
{
    /// Arquitectura y luz del salon (sesion 25). El bar era un cuarto grande y liso con el techo negro: faltaban las capas que
    /// hacen creible un interior (estructura, instalaciones a la vista, desgaste) y el rebote de la luz.
    /// - Techo de chapa estampada con vigas y mensulas; friso de tablas verdes gastadas con montantes, zocalo y guardasillas;
    ///   pilastras que ritman las paredes; conducto, caños, cajas y cables a la vista; apliques; banco corrido; canillas.
    /// - Luz: rebote calido desde el piso y las paredes, apliques tenues y una correccion de color menos dura. Sigue siendo de noche.
    /// Todo es visual y sin sombras nuevas; va en pocas mallas (una por material). Solo el banco corrido lleva una colision
    /// estatica: es un mueble grande contra la pared. Rutas, sockets, cuerpos, puertas, rampa y zona no cambian.
    /// Se aplica al regenerar la escena o sobre la ya guardada (menu), sin tocar el orden de los cuerpos fisicos.
    public static class BarShell
    {
        const string TexDir = "Assets/Game/Art/Materials/Textures/S25";
        const string MeshDir = "Assets/Game/Art/GeneratedMeshes/Shell";

        static Transform root;

        public static void Apply(Transform env, float hx, float backZ, float doorZ, float doorX)
        {
            Directory.CreateDirectory(MeshDir);
            var old = env.Find("Shell"); if (old) Object.DestroyImmediate(old.gameObject);
            root = new GameObject("Shell").transform; root.SetParent(env, false);
            ReplaceOld(env);
            float front = doorZ + 0.1f;
            Ceiling(hx, backZ, doorZ);
            Walls(hx, backZ, front, doorX);
            Services(hx, backZ, front);
            Banquette(hx);
            Taps();
            VanCargo(env);
            VanBody(env);
            StreetBlock();
            City(hx);
            NightSky();
            Puddles();
            Stains(hx, backZ, front);
            FloorWear();
            Lights(hx);
            Grade();
            Shadows(env);
            Reflections(env, hx, backZ, doorZ);
            foreach (var b in batches.Values) b.Build(root);
            Debug.Log($"[BarShell] techo, friso, pilastras, instalaciones, banco y luz: {batches.Count} mallas, {root.GetComponentsInChildren<Light>(true).Length} luces");
            batches.Clear();
        }

        [MenuItem("Uncle Extraction/Actualizar arquitectura y luz del bar")]
        public static void UpdateScene()
        {
            if (!Application.isBatchMode && !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(PhysicsLabBuilder.BarScenePath);
            var env = System.Array.Find(scene.GetRootGameObjects(), g => g.name == "Environment").transform;
            var floor = env.Find("Floor_Interior"); var c = floor.position; var s = floor.lossyScale; // mismas medidas con que se construyo
            float hx = s.x * 0.5f, backZ = c.z + s.z * 0.5f, doorZ = c.z - s.z * 0.5f, doorX = Object.FindAnyObjectByType<LevelLayout>().doorX;
            // la ambientacion se rearma tambien (globos y botella movidos en esta sesion), en el mismo lugar de la jerarquia:
            // asi sus colisiones estaticas se crean en el mismo orden que al regenerar
            var amb = env.Find("Ambience"); int at = amb ? amb.GetSiblingIndex() : -1;
            BarAmbience.Apply(env, hx, backZ, doorZ, doorX);
            if (at >= 0) env.Find("Ambience").SetSiblingIndex(at);
            Apply(env, hx, backZ, doorZ, doorX);
            MaterialHygiene.Normalize("Assets/Game"); // sesion 25: como los dejaria URP (PlayMode ya no los reescribe)
            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("No se pudo guardar Bar_LastRound.");
        }

        /// Las piezas lisas que esto reemplaza (techo, vigas, friso). El marco de la puerta queda.
        static void ReplaceOld(Transform env)
        {
            var a = env.Find("Dressing/Architecture"); if (!a) return;
            for (int i = a.childCount - 1; i >= 0; i--)
            {
                string n = a.GetChild(i).name;
                if (n == "Ceiling" || n == "Beam" || n.EndsWith("_Panel") || n.EndsWith("_Rail") || n.EndsWith("_Base") || n.EndsWith("_Crown")) Object.DestroyImmediate(a.GetChild(i).gameObject);
            }
        }

        // ------------------------------------------------------------------ mallas por material
        sealed class Batch
        {
            public Material mat; public string name; public bool shadows; public float uv = 1f;
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> t = new List<Vector2>(); readonly List<int> tri = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nrm, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {   // a-b-c-d en ronda; se orienta sola segun la normal
                int k = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); for (int i = 0; i < 4; i++) n.Add(nrm); t.Add(ua); t.Add(ub); t.Add(uc); t.Add(ud);
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), nrm) > 0f) tri.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                else tri.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }
            /// Caja con chaflan: el canto biselado toma la luz y evita el aspecto de bloque. UV en metros a lo largo del eje largo.
            public void Box(Vector3 c, Vector3 size, Quaternion? rot = null, float bevel = 0.006f)
            {
                var q = rot ?? Quaternion.identity; Vector3 h = size * 0.5f; float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.6f);
                int lng = h.x >= h.y && h.x >= h.z ? 0 : h.y >= h.z ? 1 : 2; float off = (c.x * 0.37f + c.y * 0.61f + c.z * 0.83f) * uv; // cada tabla, otra veta
                Vector3 E(int ax) => ax == 0 ? Vector3.right : ax == 1 ? Vector3.up : Vector3.forward;
                for (int ax = 0; ax < 3; ax++)
                {
                    int u = (ax + 1) % 3, w = (ax + 2) % 3; if (w == lng) (u, w) = (w, u); // u = direccion de la veta
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Vector3 P(float a, float d) => c + q * (E(ax) * (s * h[ax]) + E(u) * (a * (h[u] - b)) + E(w) * (d * (h[w] - b)));
                        Vector2 T(float a, float d) => new Vector2(a * h[u] * uv + off, d * h[w] * uv + off);
                        Quad(P(-1, -1), P(1, -1), P(1, 1), P(-1, 1), q * E(ax) * s, T(-1, -1), T(1, -1), T(1, 1), T(-1, 1));
                    }
                }
                for (int ax = 0; ax < 3; ax++)
                {   // biseles: una franja por arista
                    int u = (ax + 1) % 3, w = (ax + 2) % 3;
                    foreach (float su in new[] { -1f, 1f }) foreach (float sw in new[] { -1f, 1f })
                    {
                        Vector3 P(float a, bool onU) => c + q * (E(ax) * (a * (h[ax] - b)) + E(u) * (su * (onU ? h[u] : h[u] - b)) + E(w) * (sw * (onU ? h[w] - b : h[w])));
                        Vector2 T(float a, float d) => new Vector2(a * h[ax] * uv + off, d * b * uv + off);
                        Quad(P(-1, true), P(1, true), P(1, false), P(-1, false), q * (E(u) * su + E(w) * sw).normalized, T(-1, 0), T(1, 0), T(1, 1), T(-1, 1));
                    }
                }
            }
            /// Panel plano contra una pared, con UV en metros (la textura corre de corrido por todo el muro).
            public void Panel(Vector3 a, Vector3 b, float y0, float y1, Vector3 nrm, float perU, float perV)
            {
                float l = Vector3.Distance(a, b); float u0 = Vector3.Dot(a, (b - a).normalized);
                Quad(a + Vector3.up * y0, b + Vector3.up * y0, b + Vector3.up * y1, a + Vector3.up * y1, nrm,
                    new Vector2(u0 / perU, y0 / perV), new Vector2((u0 + l) / perU, y0 / perV), new Vector2((u0 + l) / perU, y1 / perV), new Vector2(u0 / perU, y1 / perV));
            }
            public void Cyl(Vector3 a, Vector3 b, float r, int seg = 12, bool caps = true, float r2 = -1f)
            {
                if (r2 < 0f) r2 = r; Vector3 d = (b - a).normalized, x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(d, x); float l = Vector3.Distance(a, b);
                int k = v.Count;
                for (int i = 0; i <= seg; i++)
                {
                    float q = 2f * Mathf.PI * i / seg; var o = x * Mathf.Cos(q) + y * Mathf.Sin(q);
                    v.Add(a + o * r); v.Add(b + o * r2); n.Add(o); n.Add(o); t.Add(new Vector2(0f, i / (float)seg)); t.Add(new Vector2(l * uv, i / (float)seg));
                }
                for (int i = 0; i < seg; i++) { int p = k + i * 2; tri.AddRange(new[] { p, p + 2, p + 1, p + 1, p + 2, p + 3 }); }
                // orientacion: cross(p2-p0, p1-p0) debe mirar hacia afuera
                if (Vector3.Dot(Vector3.Cross(v[k + 2] - v[k], v[k + 1] - v[k]), n[k]) < 0f) for (int i = tri.Count - seg * 6; i < tri.Count; i += 3) (tri[i + 1], tri[i + 2]) = (tri[i + 2], tri[i + 1]);
                if (!caps) return;
                foreach (var (c, rr, nn) in new[] { (a, r, -d), (b, r2, d) })
                    for (int i = 0; i < seg; i++)
                    {
                        float q0 = 2f * Mathf.PI * i / seg, q1 = 2f * Mathf.PI * (i + 1) / seg; Vector3 p0 = c + (x * Mathf.Cos(q0) + y * Mathf.Sin(q0)) * rr, p1 = c + (x * Mathf.Cos(q1) + y * Mathf.Sin(q1)) * rr;
                        int m = v.Count; v.Add(c); v.Add(p0); v.Add(p1); for (int j = 0; j < 3; j++) { n.Add(nn); t.Add(Vector2.zero); }
                        if (Vector3.Dot(Vector3.Cross(p0 - c, p1 - c), nn) > 0f) tri.AddRange(new[] { m, m + 1, m + 2 }); else tri.AddRange(new[] { m, m + 2, m + 1 });
                    }
            }
            /// Codo: cuarto de vuelta entre dos tramos.
            public void Pipe(float r, params Vector3[] pts)
            {
                for (int i = 0; i < pts.Length - 1; i++) Cyl(pts[i], pts[i + 1], r, 10, true);
                for (int i = 1; i < pts.Length - 1; i++) { var d = (pts[i] - pts[i - 1]).normalized; var e = (pts[i + 1] - pts[i]).normalized; Cyl(pts[i] - d * r * 1.6f, pts[i] + d * r * 1.2f, r * 1.25f); Cyl(pts[i] - e * r * 1.2f, pts[i] + e * r * 1.6f, r * 1.25f); }
            }
            public void Build(Transform parent)
            {
                if (v.Count == 0) return;
                var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, t); m.SetTriangles(tri, 0); m.RecalculateTangents(); m.RecalculateBounds();
                string p = $"{MeshDir}/{name}.asset"; var e = AssetDatabase.LoadAssetAtPath<Mesh>(p);
                if (e) { EditorUtility.CopySerialized(m, e); EditorUtility.SetDirty(e); Object.DestroyImmediate(m); m = e; } else AssetDatabase.CreateAsset(m, p);
                var g = new GameObject(name); g.transform.SetParent(parent, false);
                g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
                r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }
        static readonly Dictionary<string, Batch> batches = new Dictionary<string, Batch>();
        static Batch On(string name, System.Func<Material> mat, float uv = 1f, bool shadows = false)
        {
            if (!batches.TryGetValue(name, out var b)) batches[name] = b = new Batch { name = "shell_" + name, mat = mat(), uv = uv, shadows = shadows };
            return b;
        }

        // ------------------------------------------------------------------ materiales
        static Texture2D Tex(string file, bool normal = false, bool alpha = false)
        {
            string p = $"{TexDir}/{file}.png"; var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (!ti) { AssetDatabase.ImportAsset(p); ti = AssetImporter.GetAtPath(p) as TextureImporter; }
            if (!ti) throw new System.InvalidOperationException($"Falta {p} (tools/art/make_shell_textures_s25.py)");
            var kind = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            var wrap = file == "s25_damp" || file.StartsWith("s25_puddles") || file == "s25_floorwear" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            if (ti.textureType != kind || ti.wrapMode != wrap || ti.anisoLevel != 8 || ti.alphaIsTransparency != alpha)
            { ti.textureType = kind; ti.wrapMode = wrap; ti.anisoLevel = 8; ti.alphaIsTransparency = alpha; ti.mipmapEnabled = true; ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        static Texture2D Kit(string p) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/Materials/Textures/" + p);
        static Material M(string n, Color c, float smooth, float metal = 0f, Texture2D tex = null, Texture2D nrm = null, float bump = 1f) => Finishing.Lit("Shell_" + n, c, smooth, metal, tex, nrm, bump);
        static Material Decal(string n, Texture2D tex, float alpha)
        {
            var m = M(n, new Color(1f, 1f, 1f, alpha), 0.05f, 0f, tex);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetOverrideTag("RenderType", "Transparent");
            // sesion 25: mezcla alfa comun. Con «conservar especular» URP premultiplica y suma los reflejos en todo el quad,
            // tambien donde la mancha es transparente (las manchas no brillan; el vidrio si conserva su reflejo)
            m.SetFloat("_BlendModePreserveSpecular", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent; EditorUtility.SetDirty(m); return m;
        }
        static Batch Wood => On("wood", () => M("Wood", new Color(0.46f, 0.36f, 0.32f), 0.32f, 0f, Kit("01_wood_basecolor.png"), Kit("Generated/01_wood_basecolor_normal.png"), 0.5f), 0.8f);
        static Batch Green => On("green_trim", () => M("Green_Trim", new Color(0.105f, 0.19f, 0.155f), 0.34f, 0f, Kit("Generated/paint_worn.png"), Kit("Generated/paint_worn_normal.png"), 0.4f), 1f);
        static Batch Steel => On("galvanized", () => M("Galvanized", new Color(0.50f, 0.51f, 0.50f), 0.42f, 0.75f), 1f);
        static Batch Copper => On("copper", () => M("Copper", new Color(0.60f, 0.33f, 0.19f), 0.5f, 0.8f), 1f);
        static Batch Iron => On("iron", () => M("Iron", new Color(0.085f, 0.085f, 0.09f), 0.38f, 0.5f), 1f);
        static Batch Brass => On("brass", () => M("Brass", new Color(0.72f, 0.53f, 0.24f), 0.62f, 0.85f), 1f);

        // ------------------------------------------------------------------ techo
        static void Ceiling(float hx, float backZ, float doorZ)
        {
            float mid = (backZ + doorZ) * 0.5f, depth = backZ - doorZ;
            // la losa de arriba sigue cerrando el cuarto (vista de afuera y sombra de la luna)
            On("roof", () => M("Roof", new Color(0.14f, 0.12f, 0.11f), 0.1f), 1f, true).Box(new Vector3(0f, 3.075f, mid), new Vector3(hx * 2f + 0.4f, 0.12f, depth + 0.4f), null, 0f);
            var tin = On("tin", () => M("Tin", new Color(0.93f, 0.90f, 0.86f), 0.30f, 0.05f, Tex("s25_tin"), Tex("s25_tin_normal", true), 1f));
            const float Y = 3.0f, T = 0.6f;
            tin.Quad(new Vector3(-hx, Y, doorZ), new Vector3(hx, Y, doorZ), new Vector3(hx, Y, backZ), new Vector3(-hx, Y, backZ), Vector3.down,
                new Vector2(-hx / T, doorZ / T), new Vector2(hx / T, doorZ / T), new Vector2(hx / T, backZ / T), new Vector2(-hx / T, backZ / T));
            for (float z = doorZ + 2f; z < backZ - 0.5f; z += 3f)
            {
                Wood.Box(new Vector3(0f, 2.9f, z), new Vector3(hx * 2f, 0.2f, 0.22f), null, 0.012f);
                const float s = -1f;
                {   // mensula: la viga apoya en la pilastra (a la derecha pasa el conducto, que ocupa ese lugar)
                    Wood.Box(new Vector3(s * (hx - 0.11f), 2.74f, z), new Vector3(0.22f, 0.13f, 0.18f), null, 0.02f);
                    Wood.Box(new Vector3(s * (hx - 0.06f), 2.62f, z), new Vector3(0.12f, 0.13f, 0.15f), null, 0.02f);
                }
            }
        }

        // ------------------------------------------------------------------ paredes
        static void Walls(float hx, float backZ, float front, float doorX)
        {
            var bead = On("beadboard", () => M("Beadboard", new Color(1.05f, 1.05f, 1.05f), 0.26f, 0f, Tex("s25_beadboard"), Tex("s25_beadboard_normal", true), 0.8f));
            void Run(Vector3 a, Vector3 b, Vector3 nrm)
            {
                Vector3 dir = (b - a).normalized, mid = (a + b) * 0.5f; float len = Vector3.Distance(a, b); bool alongX = Mathf.Abs(dir.x) > 0.5f;
                Vector3 S(float l, float h, float th) => alongX ? new Vector3(l, h, th) : new Vector3(th, h, l);
                bead.Panel(a + nrm * 0.012f, b + nrm * 0.012f, 0.1f, 1.0f, nrm, 0.5f, 0.5f);
                Green.Box(mid + nrm * 0.02f + Vector3.up * 0.085f, S(len, 0.17f, 0.04f));                           // zocalo
                Green.Box(mid + nrm * 0.014f + Vector3.up * 0.93f, S(len, 0.11f, 0.028f));                          // travesaño
                Wood.Box(mid + nrm * 0.032f + Vector3.up * 1.01f, S(len, 0.045f, 0.064f), null, 0.012f);            // guardasillas
                Wood.Box(mid + nrm * 0.014f + Vector3.up * 1.052f, S(len, 0.04f, 0.028f), null, 0.008f);
                Wood.Box(mid + nrm * 0.03f + Vector3.up * 2.95f, S(len, 0.1f, 0.06f), null, 0.02f);                 // cornisa
                Wood.Box(mid + nrm * 0.015f + Vector3.up * 2.87f, S(len, 0.05f, 0.03f), null, 0.01f);
                int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.2f));
                for (int i = 0; i <= n; i++)
                {   // montantes del friso
                    float t = Mathf.Clamp(i * len / n, 0.04f, len - 0.04f);
                    Green.Box(a + dir * t + nrm * 0.014f + Vector3.up * 0.52f, S(0.08f, 0.72f, 0.028f));
                }
            }
            Run(new Vector3(-hx, 0f, backZ), new Vector3(hx, 0f, backZ), Vector3.back);
            Run(new Vector3(-hx, 0f, front), new Vector3(-hx, 0f, backZ), Vector3.right);
            Run(new Vector3(hx, 0f, front), new Vector3(hx, 0f, backZ), Vector3.left);
            Run(new Vector3(-hx, 0f, front), new Vector3(doorX - 0.9f, 0f, front), Vector3.forward);
            Run(new Vector3(doorX + 0.9f, 0f, front), new Vector3(hx, 0f, front), Vector3.forward);

            // pilastras: base, fuste con panel hundido y capitel; 5 cm de relieve (no estrechan el paso)
            void Pilaster(Vector3 p, Vector3 nrm)
            {
                bool x = Mathf.Abs(nrm.z) > 0.5f; Vector3 S(float w, float h, float th) => x ? new Vector3(w, h, th) : new Vector3(th, h, w);
                Vector3 side = x ? Vector3.right : Vector3.forward;
                Wood.Box(p + nrm * 0.018f + Vector3.up * 1.96f, S(0.2f, 1.78f, 0.036f));
                foreach (float s in new[] { -1f, 1f }) Wood.Box(p + side * s * 0.08f + nrm * 0.03f + Vector3.up * 1.92f, S(0.04f, 1.5f, 0.03f), null, 0.008f);
                foreach (float y in new[] { 1.19f, 2.65f }) Wood.Box(p + nrm * 0.03f + Vector3.up * y, S(0.2f, 0.05f, 0.03f), null, 0.008f);
                Wood.Box(p + nrm * 0.035f + Vector3.up * 2.8f, S(0.26f, 0.06f, 0.07f), null, 0.014f);
                Wood.Box(p + nrm * 0.03f + Vector3.up * 0.56f, S(0.2f, 0.9f, 0.05f), null, 0.01f);
            }
            foreach (float z in new[] { 0f, 3f, 6f }) { Pilaster(new Vector3(-hx, 0f, z), Vector3.right); Pilaster(new Vector3(hx, 0f, z), Vector3.left); }
            foreach (float x in new[] { -4.45f, 1.45f, 7.45f }) Pilaster(new Vector3(x, 0f, backZ), Vector3.back);
            foreach (float x in new[] { -6.5f, -3.65f, 3.65f, 6.5f }) Pilaster(new Vector3(doorX + x, 0f, front), Vector3.forward);
        }

        // ------------------------------------------------------------------ instalaciones a la vista
        static void Services(float hx, float backZ, float front)
        {
            // conducto de ventilacion a lo largo de la pared derecha, por debajo de las vigas
            float x = hx - 0.24f, y = 2.6f, z0 = front + 0.12f, z1 = 8.35f; const float R = 0.15f;
            Steel.Cyl(new Vector3(x, y, z0), new Vector3(x, y, z1), R, 20);
            for (float z = z0 + 0.4f; z < z1; z += 1.1f) { Steel.Cyl(new Vector3(x, y, z - 0.02f), new Vector3(x, y, z + 0.02f), R + 0.012f, 20); Iron.Box(new Vector3(x, 2.86f, z + 0.3f), new Vector3(0.012f, 0.25f, 0.025f)); }
            foreach (float z in new[] { 1.55f, 5.1f })
            {   // bocas de salida con rejilla hacia el salon
                Steel.Box(new Vector3(x - 0.16f, y - 0.03f, z), new Vector3(0.08f, 0.17f, 0.36f));
                for (int i = 0; i < 4; i++) Iron.Box(new Vector3(x - 0.203f, y - 0.085f + i * 0.037f, z), new Vector3(0.006f, 0.016f, 0.31f), null, 0.002f);
            }
            // caños de cobre: salen de la barra, suben por la esquina y cruzan sobre la cornisa del fondo
            float bz = backZ - 0.055f;
            Copper.Pipe(0.016f, new Vector3(7.05f, 1.06f, bz), new Vector3(7.05f, 2.72f, bz), new Vector3(1.15f, 2.72f, bz));
            Copper.Pipe(0.011f, new Vector3(7.14f, 1.06f, bz), new Vector3(7.14f, 2.79f, bz), new Vector3(-0.1f, 2.79f, bz));
            foreach (float cx in new[] { 6.4f, 5.1f, 3.8f, 2.5f }) Iron.Box(new Vector3(cx, 2.755f, bz + 0.02f), new Vector3(0.03f, 0.13f, 0.06f));
            foreach (float cy in new[] { 1.5f, 2.2f }) Iron.Box(new Vector3(7.095f, cy, bz + 0.02f), new Vector3(0.15f, 0.025f, 0.06f));
            Iron.Cyl(new Vector3(7.05f, 1.62f, bz - 0.02f), new Vector3(7.05f, 1.62f, bz - 0.07f), 0.008f, 8);
            On("valve", () => M("Valve_Red", new Color(0.55f, 0.09f, 0.07f), 0.4f)).Cyl(new Vector3(7.05f, 1.62f, bz - 0.07f), new Vector3(7.05f, 1.62f, bz - 0.085f), 0.042f, 14);
            // canaleta electrica: cajas, interruptores junto a la puerta y tablero
            float f = front + 0.02f;
            Steel.Pipe(0.009f, new Vector3(1.22f, 1.28f, f), new Vector3(1.22f, 2.83f, f), new Vector3(3.5f, 2.83f, f));
            var cream = On("bakelite", () => M("Bakelite", new Color(0.78f, 0.72f, 0.58f), 0.45f));
            cream.Box(new Vector3(1.22f, 1.24f, f), new Vector3(0.12f, 0.12f, 0.03f), null, 0.008f);
            foreach (float s in new[] { -0.025f, 0.025f }) Iron.Box(new Vector3(1.22f + s, 1.24f, f + 0.02f), new Vector3(0.016f, 0.035f, 0.016f), Quaternion.Euler(18f, 0f, 0f));
            Steel.Box(new Vector3(1.85f, 1.62f, f + 0.03f), new Vector3(0.38f, 0.5f, 0.09f), null, 0.01f);                       // tablero
            Iron.Box(new Vector3(2.0f, 1.62f, f + 0.08f), new Vector3(0.02f, 0.07f, 0.02f));
            Steel.Pipe(0.009f, new Vector3(1.85f, 1.87f, f), new Vector3(1.85f, 2.83f, f));
            // cable de la izquierda: del aplique al techo y a la tarima
            Steel.Pipe(0.009f, new Vector3(-hx + 0.02f, 2.2f, 6.2f), new Vector3(-hx + 0.02f, 2.83f, 6.2f), new Vector3(-hx + 0.02f, 2.83f, 9.2f));
            foreach (float z in new[] { 6.9f, 7.8f, 8.7f }) Iron.Box(new Vector3(-hx + 0.015f, 2.83f, z), new Vector3(0.03f, 0.035f, 0.02f));
            cream.Box(new Vector3(-hx + 0.02f, 2.2f, 6.2f), new Vector3(0.03f, 0.1f, 0.1f), null, 0.008f);
            foreach (var (px, pz, nx) in new[] { (-hx, 2.2f, 1f), (hx, 4.6f, -1f), (hx, 8.0f, -1f) })
            {   // enchufes
                cream.Box(new Vector3(px + nx * 0.02f, 0.42f, pz), new Vector3(0.03f, 0.11f, 0.075f), null, 0.006f);
                foreach (float s in new[] { -0.022f, 0.022f }) Iron.Cyl(new Vector3(px + nx * 0.034f, 0.42f + s, pz), new Vector3(px + nx * 0.037f, 0.42f + s, pz), 0.013f, 8);
            }
        }

        // ------------------------------------------------------------------ banco corrido tapizado contra la pared izquierda
        static void Banquette(float hx)
        {
            const float z0 = 0.35f, z1 = 5.75f; float w = -hx + 0.045f;
            var leather = On("leather", () => M("Leather", new Color(0.36f, 0.075f, 0.06f), 0.42f, 0f, Kit("Generated/rubber_grain.png"), Kit("Generated/rubber_grain_normal.png"), 0.35f), 2f, true);
            float len = z1 - z0, mid = (z0 + z1) * 0.5f; int n = 6; float u = len / n;
            Wood.Box(new Vector3(w + 0.21f, 0.2f, mid), new Vector3(0.40f, 0.30f, len), null, 0.01f);
            Iron.Box(new Vector3(w + 0.18f, 0.03f, mid), new Vector3(0.34f, 0.06f, len - 0.06f));
            Wood.Box(new Vector3(w + 0.05f, 0.99f, mid), new Vector3(0.11f, 0.05f, len + 0.04f), null, 0.015f);
            for (int i = 0; i < n; i++)
            {
                float z = z0 + (i + 0.5f) * u;
                leather.Box(new Vector3(w + 0.235f, 0.405f, z), new Vector3(0.46f, 0.13f, u - 0.012f), null, 0.04f);
                leather.Box(new Vector3(w + 0.065f, 0.715f, z), new Vector3(0.12f, 0.5f, u - 0.012f), Quaternion.Euler(0f, 0f, 6f), 0.04f);
                for (int k = 0; k < 3; k++) Brass.Cyl(new Vector3(w + 0.125f, 0.73f, z + (k - 1) * u * 0.29f), new Vector3(w + 0.133f, 0.731f, z + (k - 1) * u * 0.29f), 0.013f, 10);
            }
            foreach (float z in new[] { z0 - 0.03f, z1 + 0.03f })
            { Wood.Box(new Vector3(w + 0.235f, 0.32f, z), new Vector3(0.47f, 0.64f, 0.06f), null, 0.02f); Wood.Box(new Vector3(w + 0.07f, 0.8f, z), new Vector3(0.14f, 0.42f, 0.06f), null, 0.02f); }
            var c = new GameObject("Banquette_Collision"); c.transform.SetParent(root, false); c.transform.position = new Vector3(w + 0.21f, 0.5f, mid);
            c.AddComponent<BoxCollider>().size = new Vector3(0.48f, 1f, len + 0.1f);
        }

        // ------------------------------------------------------------------ caja de carga de la camioneta (sesion 25)
        /// Era una caja de madera lisa, justo donde termina cada ronda. Ahora es una camioneta de fletes usada: forro de terciado
        /// abajo, rieles de amarre, arcos en el techo, mantas de mudanza colgadas, cinchas, matafuego, planilla en el tabique y
        /// burletes en la boca. Todo pegado a paredes y techo (a menos de 9 cm), sin colisiones ni sombras: el piso, la zona,
        /// la rampa y las hojas no cambian. Medidas de BarDressing.Van: caja x ±1,16, z -12,35 (cara del tabique; aca se usa -12,33) a -9,25, piso 0,30, techo 2,255.
        static void VanCargo(Transform env)
        {
            if (!env.Find("Passenger_Van")) return;
            const float wx = 1.16f, zf = -12.33f, zr = -9.27f, fy = 0.30f, ry = 2.255f; float zm = (zf + zr) * 0.5f, zl = zr - zf;
            var ply = On("ply", () => M("Ply", new Color(1.15f, 0.98f, 0.74f), 0.28f, 0f, Kit("01_wood_basecolor.png"), Kit("Generated/01_wood_basecolor_normal.png"), 0.35f), 1.4f);
            var rubber = On("rubber", () => M("Rubber", new Color(0.035f, 0.035f, 0.04f), 0.25f));
            var strap = On("strap", () => M("Strap", new Color(0.86f, 0.38f, 0.08f), 0.3f, 0f, Kit("Generated/rubber_grain.png"), Kit("Generated/rubber_grain_normal.png"), 0.3f), 4f);
            var quiltA = On("quilt_a", () => M("Quilt_Blue", new Color(0.16f, 0.24f, 0.46f), 0.12f, 0f, Kit("Generated/rubber_grain.png"), Kit("Generated/rubber_grain_normal.png"), 0.6f), 3f);
            var quiltB = On("quilt_b", () => M("Quilt_Green", new Color(0.20f, 0.33f, 0.24f), 0.12f, 0f, Kit("Generated/rubber_grain.png"), Kit("Generated/rubber_grain_normal.png"), 0.6f), 3f);
            var red = On("extinguisher", () => M("Extinguisher", new Color(0.62f, 0.06f, 0.05f), 0.55f));
            var paper = On("paper", () => M("Paper", new Color(0.86f, 0.84f, 0.76f), 0.15f));

            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * wx;
                // forro de terciado (tres paneles con junta) y riel de amarre con ranuras, dos alturas
                for (int i = 0; i < 3; i++)
                {
                    float a = zf + zl * i / 3f, b = zf + zl * (i + 1) / 3f;
                    ply.Box(new Vector3(x - s * 0.007f, (fy + 1.22f) * 0.5f, (a + b) * 0.5f), new Vector3(0.014f, 1.22f - fy - 0.02f, b - a - 0.008f), null, 0.004f);
                    for (int k = 0; k < 3; k++) Iron.Cyl(new Vector3(x - s * 0.014f, 0.45f + k * 0.33f, a + 0.05f), new Vector3(x - s * 0.017f, 0.45f + k * 0.33f, a + 0.05f), 0.007f, 8);
                }
                foreach (float y in new[] { 1.30f, 1.92f })
                {
                    Steel.Box(new Vector3(x - s * 0.009f, y, zm), new Vector3(0.018f, 0.11f, zl - 0.04f), null, 0.004f);
                    for (float z = zf + 0.08f; z < zr - 0.05f; z += 0.1f) Iron.Box(new Vector3(x - s * 0.0185f, y, z), new Vector3(0.003f, 0.055f, 0.022f), null, 0.001f);
                }
                // arco del techo bajando por la pared hasta el riel alto
                for (int i = 0; i < 4; i++)
                {
                    float z = zf + 0.45f + i * (zl - 0.9f) / 3f;
                    Steel.Box(new Vector3(x - s * 0.02f, (1.99f + ry) * 0.5f, z), new Vector3(0.04f, ry - 1.99f, 0.05f), null, 0.004f);
                }
                // burlete de goma en la boca trasera
                rubber.Box(new Vector3(x - s * 0.02f, (fy + ry) * 0.5f, zr + 0.005f), new Vector3(0.04f, ry - fy, 0.03f), null, 0.008f);
            }
            for (int i = 0; i < 4; i++)
            {
                float z = zf + 0.45f + i * (zl - 0.9f) / 3f;
                Steel.Box(new Vector3(0f, ry - 0.018f, z), new Vector3(wx * 2f - 0.02f, 0.036f, 0.05f), null, 0.004f);
            }
            rubber.Box(new Vector3(0f, ry - 0.02f, zr + 0.005f), new Vector3(wx * 2f, 0.04f, 0.03f), null, 0.008f);

            // tabique: terciado abajo, planilla con broche y matafuego en su soporte
            ply.Box(new Vector3(0f, (fy + 1.22f) * 0.5f, zf + 0.007f), new Vector3(wx * 2f - 0.03f, 1.22f - fy - 0.02f, 0.014f), null, 0.004f);
            Wood.Box(new Vector3(-0.62f, 1.55f, zf + 0.008f), new Vector3(0.24f, 0.33f, 0.008f), null, 0.003f);
            paper.Box(new Vector3(-0.62f, 1.535f, zf + 0.0135f), new Vector3(0.21f, 0.28f, 0.003f), Quaternion.Euler(0f, 0f, 1.5f), 0.0005f);
            for (int i = 0; i < 9; i++) Iron.Box(new Vector3(-0.64f + (i % 3 == 0 ? 0f : 0.015f), 1.635f - i * 0.026f, zf + 0.0158f), new Vector3(i % 3 == 0 ? 0.15f : 0.12f - (i * 7 % 5) * 0.012f, 0.005f, 0.0008f), null, 0.0002f);
            Steel.Box(new Vector3(-0.62f, 1.705f, zf + 0.016f), new Vector3(0.09f, 0.035f, 0.014f), null, 0.004f);
            var e = new Vector3(0.9f, 1.13f, zf + 0.085f);
            red.Cyl(e, e + Vector3.up * 0.4f, 0.065f, 18); red.Cyl(e + Vector3.up * 0.4f, e + Vector3.up * 0.45f, 0.065f, 18, true, 0.03f);
            Iron.Cyl(e + Vector3.up * 0.45f, e + Vector3.up * 0.5f, 0.018f, 10);
            Iron.Box(e + new Vector3(0f, 0.53f, 0.0f), new Vector3(0.11f, 0.018f, 0.03f), Quaternion.Euler(0f, 0f, -12f), 0.004f);
            rubber.Pipe(0.009f, e + new Vector3(0.03f, 0.5f, 0.02f), e + new Vector3(0.085f, 0.47f, 0.03f), e + new Vector3(0.085f, 0.12f, 0.03f));
            foreach (float y in new[] { 0.16f, 0.33f }) Iron.Box(e + new Vector3(0f, y, -0.06f), new Vector3(0.15f, 0.025f, 0.03f), null, 0.004f);

            // mantas de mudanza colgadas del riel alto: franjas alternadas hacen los pliegues; costuras horizontales
            void Blanket(Batch q, float s, float z0, float z1, float drop)
            {
                float x = s * (wx - 0.035f); int n = 7; float w = (z1 - z0) / n;
                for (int i = 0; i < n; i++)
                {
                    float off = (i % 2 == 0 ? 0f : 0.014f) + 0.004f * Mathf.Sin(i * 2.3f), z = z0 + (i + 0.5f) * w, d = drop - 0.03f * Mathf.Abs(Mathf.Sin(i * 1.7f));
                    q.Box(new Vector3(x - s * off, 1.97f - d * 0.5f, z), new Vector3(0.022f, d, w + 0.012f), Quaternion.Euler(0f, 0f, s * (i % 2 == 0 ? 1.5f : -1.5f)), 0.009f);
                }
                q.Box(new Vector3(x + s * 0.012f, 1.95f, (z0 + z1) * 0.5f), new Vector3(0.05f, 0.06f, z1 - z0), null, 0.02f); // pliegue sobre el riel
                for (int k = 1; k < 4; k++) Iron.Box(new Vector3(x - s * 0.03f, 1.97f - drop * k / 4f, (z0 + z1) * 0.5f), new Vector3(0.002f, 0.004f, z1 - z0 - 0.02f), null, 0.0005f);
            }
            Blanket(quiltA, -1f, -11.75f, -10.85f, 0.78f);
            Blanket(quiltB, 1f, -10.55f, -9.95f, 0.62f);

            // cinchas naranjas con criquet, colgando del riel alto
            foreach (var (s, z) in new[] { (-1f, -10.2f), (1f, -11.85f), (1f, -11.6f) })
            {
                float x = s * (wx - 0.03f);
                Iron.Box(new Vector3(x, 1.9f, z), new Vector3(0.02f, 0.05f, 0.03f), null, 0.004f);
                strap.Box(new Vector3(x - s * 0.004f, 1.42f, z), new Vector3(0.004f, 0.92f, 0.045f), Quaternion.Euler(0f, 0f, s * 1.2f), 0.001f);
                Iron.Box(new Vector3(x - s * 0.02f, 1.18f, z), new Vector3(0.05f, 0.11f, 0.07f), null, 0.006f);
                Steel.Cyl(new Vector3(x - s * 0.02f, 1.18f, z - 0.04f), new Vector3(x - s * 0.02f, 1.18f, z + 0.04f), 0.018f, 10);
            }
        }

        // ------------------------------------------------------------------ carroceria de la camioneta por fuera (sesion 25)
        /// Desde la vereda era una caja crema con una franja. Ahora es la camioneta de fletes de un amigo, con su historia:
        /// rotulado pintado a mano, juntas y manija de la puerta de la cabina, espejos, luces de galibo, guardabarros, patentes
        /// y tierra en la parte baja. Todo por fuera de la caja (|x| >= 1,26), lejos de la boca trasera y de las hojas, sin
        /// colisiones ni sombras. Medidas de BarDressing.Van: x ±1,25, cabina z -14,65 a -12,4, carga hasta -9,25, techo 2,3.
        static void VanBody(Transform env)
        {
            if (!env.Find("Passenger_Van")) return;
            const float side = 1.26f, rearZ = -9.25f, frontZ = -14.65f;
            var rubber = On("rubber", () => M("Rubber", new Color(0.035f, 0.035f, 0.04f), 0.25f));
            var plate = On("plate", () => M("Plate", new Color(0.88f, 0.87f, 0.82f), 0.35f));
            var amber = On("marker_amber", () => { var m = M("Marker_Amber", new Color(0.9f, 0.5f, 0.08f), 0.5f); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(1f, 0.45f, 0.05f) * 1.6f); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; EditorUtility.SetDirty(m); return m; });
            var redLamp = On("marker_red", () => { var m = M("Marker_Red", new Color(0.7f, 0.06f, 0.04f), 0.5f); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(1f, 0.08f, 0.04f) * 1.8f); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; EditorUtility.SetDirty(m); return m; });
            var dirt = On("van_dirt", () => Decal("Van_Dirt", Tex("s25_grime", false, true), 0.7f));
            var ink = BarAmbience.PaintedText("Van_Lettering", BarAmbience.FontBold(), 0.8f);
            var cream = BarAmbience.PaintedText("Van_Lettering_Small", BarAmbience.FontBold(), 0.75f);
            // sesion 25: juntas, manija y espejo de la puerta de la cabina en lotes propios (shell_van_cab_*). Son para la
            // carroceria de BarDressing, de frente recto. La camioneta modelada de la ruta (RouteDressing, route_van) trae las suyas
            // y tiene el parabrisas inclinado: ahi estas juntas quedaban en el aire sobre el capot, con un segundo espejo y una
            // segunda manija. RouteDressing oculta estos lotes cuando monta route_van.
            var cabRubber = On("van_cab_rubber", () => M("Rubber", new Color(0.035f, 0.035f, 0.04f), 0.25f));
            var cabIron = On("van_cab_iron", () => M("Iron", new Color(0.085f, 0.085f, 0.09f), 0.38f, 0.5f));
            var cabMirror = On("van_cab_mirror", () => M("Mirror", new Color(0.55f, 0.6f, 0.66f), 0.92f, 1f));

            foreach (float s in new[] { -1f, 1f })
            {
                float x = s * side; var face = Quaternion.Euler(0f, s > 0f ? -90f : 90f, 0f); // legible desde afuera de cada lado
                // rotulado: el nombre grande bajo la franja y el rubro arriba, entre la franja y la ventanilla de carga
                BarAmbience.Text("Van_Name", root, "FLETES", new Vector3(x + s * 0.004f, 0.86f, -11.55f), face, new Color(0.52f, 0.14f, 0.08f), 0.027f, ink);
                BarAmbience.Text("Van_Trade", root, "MUDANZAS · ACARREOS", new Vector3(x + s * 0.004f, 1.355f, -11.55f), face, new Color(0.36f, 0.12f, 0.07f), 0.0105f, cream);
                // puerta de la cabina: juntas alrededor, manija y espejo
                foreach (float z in new[] { -12.55f, -14.42f }) cabRubber.Box(new Vector3(x + s * 0.003f, 1.3f, z), new Vector3(0.006f, 1.5f, 0.012f), null, 0.001f);
                cabRubber.Box(new Vector3(x + s * 0.003f, 2.05f, -13.485f), new Vector3(0.006f, 0.012f, 1.87f), null, 0.001f);
                cabIron.Box(new Vector3(x + s * 0.012f, 1.04f, -12.78f), new Vector3(0.024f, 0.035f, 0.13f), null, 0.006f);
                cabIron.Box(new Vector3(x + s * 0.07f, 1.62f, -14.38f), new Vector3(0.14f, 0.03f, 0.03f), null, 0.004f);
                cabIron.Box(new Vector3(x + s * 0.16f, 1.62f, -14.36f), new Vector3(0.05f, 0.26f, 0.15f), null, 0.012f);
                cabMirror.Box(new Vector3(x + s * 0.16f, 1.62f, -14.28f), new Vector3(0.038f, 0.22f, 0.004f), null, 0.001f);
                // luces de galibo ambar al costado, abajo
                foreach (float z in new[] { -12.25f, -10.95f }) amber.Box(new Vector3(x + s * 0.01f, 0.56f, z), new Vector3(0.02f, 0.045f, 0.09f), null, 0.006f);
                // guardabarros de goma detras de la rueda trasera
                rubber.Box(new Vector3(s * 1.12f, 0.29f, -9.79f), new Vector3(0.28f, 0.34f, 0.012f), null, 0.003f);
                // tierra que sube desde las ruedas (la textura de mugre, invertida)
                float len = (rearZ - 0.12f) - (frontZ + 0.1f), u = len / 1.4f;
                Vector3 a = new Vector3(x + s * 0.006f, 0f, frontZ + 0.1f), b = new Vector3(x + s * 0.006f, 0f, rearZ - 0.12f), n = new Vector3(s, 0f, 0f);
                dirt.Quad(a + Vector3.up * 0.3f, b + Vector3.up * 0.3f, b + Vector3.up * 0.98f, a + Vector3.up * 0.98f, n, new Vector2(0f, 0.98f), new Vector2(u, 0.98f), new Vector2(u, 0.02f), new Vector2(0f, 0.02f));
            }
            // patentes: atras sobre el paragolpes izquierdo (el centro es la rampa), adelante sobre el paragolpes
            plate.Box(new Vector3(-1.07f, 0.2f, rearZ + 0.105f), new Vector3(0.27f, 0.095f, 0.008f), null, 0.004f);
            BarAmbience.Text("Van_Plate", root, "TIO 0405", new Vector3(-1.07f, 0.198f, rearZ + 0.111f), Quaternion.Euler(0f, 180f, 0f), new Color(0.08f, 0.08f, 0.1f), 0.0062f, null);
            plate.Box(new Vector3(0f, 0.3f, frontZ - 0.125f), new Vector3(0.36f, 0.11f, 0.008f), null, 0.004f);
            BarAmbience.Text("Van_Plate", root, "TIO 0405", new Vector3(0f, 0.298f, frontZ - 0.131f), Quaternion.identity, new Color(0.08f, 0.08f, 0.1f), 0.0078f, null);
            // galibo trasero: tres rojas en el dintel, por encima de las hojas
            for (int i = -1; i <= 1; i++) redLamp.Box(new Vector3(i * 0.16f, 2.27f, rearZ + 0.1f), new Vector3(0.07f, 0.035f, 0.02f), null, 0.005f);
        }

        // ------------------------------------------------------------------ cuadra de enfrente (sesion 25)
        /// La cuadra de enfrente es el modelo route_street (sesion 21, tools/art/blender/build_route_s21.py: x = -14 + 7i,
        /// alto 6 + (37i mod 5), frente en z = -20,2, cartel en y = 3,05; locales con persiana en i par y vidriera en i impar).
        /// Le faltaba vida de noche: nombres pintados en los carteles, la cruz verde encendida de la farmacia de turno, la luz
        /// del kiosco sobre la vereda, tanques de agua y antenas en las azoteas y cables que cruzan la calle desde la cornisa
        /// del bar. Fuera del area jugable: sin colisiones ni sombras.
        static void StreetBlock()
        {
            const float face = -20.2f;
            Batch GlowB(string n, Color c, float e) => On(n, () => { var m = M("Block_" + n, c, 0.5f); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * e); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; EditorUtility.SetDirty(m); return m; });
            var cross = GlowB("pharmacy_cross", new Color(0.04f, 1f, 0.16f), 2.6f);
            var tank = On("roof_tank", () => M("Roof_Tank", new Color(0.16f, 0.18f, 0.2f), 0.35f));
            var signInk = BarAmbience.PaintedText("Block_Sign", BarAmbience.FontBold(), 1.2f);
            var face180 = Quaternion.Euler(0f, 180f, 0f); // se lee desde la vereda del bar (mirando hacia -z)
            string[] shops = { "FERRETERÍA", "KIOSCO", "LAVADERO", "FARMACIA", "PIZZERÍA" };
            for (int i = 0; i < 5; i++)
            {
                float x = -14f + i * 7f, h = 6f + (i * 37 % 5); bool open = i % 2 == 1;
                BarAmbience.Text("Shop_Sign", root, shops[i], new Vector3(x, 3.05f, face + 0.065f), face180, open ? new Color(1f, 0.93f, 0.78f) : new Color(0.78f, 0.74f, 0.66f), 0.025f, signInk);
                if (i % 2 == 0)
                {   // tanque de agua sobre patas, detras del parapeto
                    var p = new Vector3(x + 1.6f, h + 0.6f, face - 1.1f);
                    foreach (float a in new[] { -0.42f, 0.42f }) foreach (float b in new[] { -0.42f, 0.42f }) Iron.Box(p + new Vector3(a, 0.3f, b), new Vector3(0.06f, 0.6f, 0.06f), null, 0.004f);
                    tank.Cyl(p + Vector3.up * 0.6f, p + Vector3.up * 1.6f, 0.6f, 20, true);
                    tank.Cyl(p + Vector3.up * 1.6f, p + Vector3.up * 1.7f, 0.64f, 20, true);
                }
                else
                {   // antena de television con sus varillas
                    var p = new Vector3(x - 1.8f, h + 0.6f, face - 1.0f);
                    Iron.Cyl(p, p + Vector3.up * 2.2f, 0.025f, 6);
                    for (int k = 0; k < 4; k++) Iron.Cyl(p + new Vector3(-0.5f + k * 0.05f, 1.4f + k * 0.22f, 0f), p + new Vector3(0.5f - k * 0.05f, 1.4f + k * 0.22f, 0f), 0.01f, 5);
                }
            }
            // farmacia de turno (i = 3): cruz verde encendida en una mensula sobre la vereda de enfrente
            {
                var p = new Vector3(7f + 2.95f, 3.75f, face + 0.55f);
                Iron.Box(p + new Vector3(0f, 0.38f, -0.28f), new Vector3(0.04f, 0.04f, 0.6f), null, 0.004f);
                Iron.Box(p + new Vector3(0f, 0.36f, 0f), new Vector3(0.03f, 0.08f, 0.03f), null, 0.003f);
                cross.Box(p, new Vector3(0.08f, 0.62f, 0.2f), null, 0.01f);
                cross.Box(p, new Vector3(0.08f, 0.2f, 0.62f), null, 0.01f);
                var go = new GameObject("Pharmacy_Glow"); go.transform.SetParent(root, false); go.transform.position = p + new Vector3(0f, -0.4f, 0.6f);
                var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.2f, 1f, 0.45f); l.intensity = 1.3f; l.range = 4.5f; l.shadows = LightShadows.None;
                // la vidriera encendida del kiosco (i = 1) derrama luz calida sobre su vereda
                var go2 = new GameObject("Kiosk_Spill"); go2.transform.SetParent(root, false); go2.transform.position = new Vector3(-7f, 1.6f, face + 1.3f);
                var l2 = go2.AddComponent<Light>(); l2.type = LightType.Point; l2.color = new Color(1f, 0.78f, 0.5f); l2.intensity = 1.1f; l2.range = 4.5f; l2.shadows = LightShadows.None;
            }
            // cables que cruzan la calle (cuelgan con flecha) desde la cornisa del bar hasta la cuadra de enfrente
            var cable = On("cable", () => M("Cable", new Color(0.02f, 0.02f, 0.025f), 0.3f));
            void Wire(Vector3 a, Vector3 b, float sag)
            {
                const int n = 16; var pts = new Vector3[n + 1];
                for (int k = 0; k <= n; k++) { float t = k / (float)n; pts[k] = Vector3.Lerp(a, b, t) + Vector3.down * sag * 4f * t * (1f - t); }
                for (int k = 0; k < n; k++) cable.Cyl(pts[k], pts[k + 1], 0.011f, 5, false);
            }
            Wire(new Vector3(-6.5f, 3.25f, -3.1f), new Vector3(-10.6f, 6.0f, face + 0.1f), 0.9f);
            Wire(new Vector3(-6.2f, 3.25f, -3.1f), new Vector3(-10.4f, 5.7f, face + 0.1f), 1.15f);
            Wire(new Vector3(6.8f, 3.25f, -3.1f), new Vector3(10.4f, 6.1f, face + 0.1f), 0.8f);
            Wire(new Vector3(-17f, 5.6f, face + 0.12f), new Vector3(17.4f, 5.5f, face + 0.12f), 0.05f);
        }

        // ------------------------------------------------------------------ la ciudad sigue (sesion 25)
        /// Desde la vereda y la camioneta, el mundo terminaba en x = +-17,6. Despues del ultimo local se veia la parte de abajo del
        /// cielo, sin piso ni edificios. Ahora las dos cuadras siguen hasta x = +-57, la calle termina contra una cuadra de frente
        /// en cada punta y detras asoma una silueta de edificios altos con algunas ventanas encendidas y balizas rojas.
        /// Todo esta lejos del area jugable: sin colisiones, sin sombras ni luces, en pocas mallas (una por material). La niebla
        /// lo apaga con la distancia.
        /// Igual que el farol de la vereda del bar (BarDressing: Street_Light, sodio, 13, 12 m, 105°), pero sin sombra.
        /// Sesion 25: cielo propio (UncleExtraction/NightSky) en lugar del procedural de Unity, que con poca exposicion daba un
        /// azul plano: degrade de anil a azul, resplandor calido de ciudad en el horizonte, estrellas escasas y la luna con halo
        /// en la direccion de la luz de luna. Material nuevo: el de antes (Sky_Night, procedural) queda para comparar.
        public const string NightSkyPath = "Assets/Game/Art/Materials/Bar/Sky_Night_S25.mat";
        static void NightSky()
        {
            var sh = Shader.Find("UncleExtraction/NightSky"); if (!sh) { Debug.LogError("[BarShell] falta el shader UncleExtraction/NightSky"); return; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(NightSkyPath);
            if (!mat) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, NightSkyPath); }
            mat.shader = sh;
            Light moon = null;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) moon = l;
            if (moon) mat.SetVector("_MoonDir", -moon.transform.forward); // la luna esta de donde viene su luz
            // los valores los fija el constructor (no los de por defecto del shader, que el material guarda al crearse)
            mat.SetColor("_ZenithColor", new Color(0.035f, 0.045f, 0.1f)); mat.SetColor("_MidColor", new Color(0.085f, 0.1f, 0.19f));
            mat.SetColor("_GlowColor", new Color(0.48f, 0.29f, 0.11f)); mat.SetFloat("_GlowHeight", 0.18f);  // sodio de la ciudad en la bruma
            mat.SetColor("_GroundColor", new Color(0.03f, 0.03f, 0.045f));
            mat.SetFloat("_StarDensity", 0.0035f); mat.SetFloat("_StarBrightness", 1.1f);
            mat.SetColor("_MoonColor", new Color(0.93f, 0.9f, 0.8f)); mat.SetFloat("_MoonSize", 1.5f); mat.SetColor("_HaloColor", new Color(0.25f, 0.3f, 0.45f));
            EditorUtility.SetDirty(mat);
            RenderSettings.skybox = mat;
        }

        public const float CityLampIntensity = 13f, CityLampRange = 11f;

        static void City(float hx)
        {
            var rnd = new System.Random(25);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            Material Asset(string n) => AssetDatabase.LoadAssetAtPath<Material>($"Assets/Game/Art/Materials/Bar/{n}.mat");
            Batch Glow(string n, Color c, float e) => On("city_" + n, () => { var m = M("City_" + n, c * 0.35f, 0.5f); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * e); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; EditorUtility.SetDirty(m); return m; });
            var brick = On("city_brick", () => M("City_Brick", new Color(0.2f, 0.115f, 0.09f), 0.12f));
            var stucco = On("city_stucco", () => M("City_Stucco", new Color(0.16f, 0.165f, 0.18f), 0.12f));
            var ochre = On("city_ochre", () => M("City_Ochre", new Color(0.24f, 0.19f, 0.12f), 0.12f));
            var far = On("city_far", () => M("City_Far", new Color(0.045f, 0.05f, 0.07f), 0.1f));
            var warm = Glow("win_warm", new Color(1f, 0.72f, 0.42f), 1.5f);
            var cold = Glow("win_cold", new Color(0.55f, 0.72f, 1f), 1.1f);
            var tv = Glow("win_tv", new Color(0.4f, 0.55f, 1f), 0.8f);
            var farLit = Glow("win_far", new Color(1f, 0.76f, 0.48f), 2.4f);
            var beacon = Glow("beacon", new Color(1f, 0.08f, 0.05f), 3.5f);
            var dark = On("city_win_dark", () => M("City_Win_Dark", new Color(0.03f, 0.035f, 0.05f), 0.85f));
            var shutter = On("city_shutter", () => M("City_Shutter", new Color(0.19f, 0.19f, 0.2f), 0.3f, 0.6f));
            var asphalt = On("city_asphalt", () => Asset("Asphalt") ?? M("City_Asphalt", new Color(0.12f, 0.12f, 0.13f), 0.32f));
            var concrete = On("city_concrete", () => Asset("Concrete_Slabs") ?? M("City_Concrete", new Color(0.45f, 0.44f, 0.42f), 0.12f));
            var curb = On("city_curb", () => Asset("Curb") ?? M("City_Curb", new Color(0.62f, 0.6f, 0.56f), 0.1f));
            var paint = On("city_paint", () => Asset("Road_Paint") ?? M("City_Paint", new Color(0.85f, 0.72f, 0.25f), 0.3f));

            // piso: un marco alrededor del suelo general (x +-15, z +-22), con la misma densidad de textura (asfalto cada 2 m)
            void Ground(Batch b, float x0, float x1, float z0, float z1, float y, float sx, float sz)
                => b.Quad(new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), Vector3.up,
                          new Vector2(x0 / sx, z0 / sz), new Vector2(x1 / sx, z0 / sz), new Vector2(x1 / sx, z1 / sz), new Vector2(x0 / sx, z1 / sz));
            Ground(asphalt, -64f, -15f, -64f, 54f, -0.001f, 30f, 44f); Ground(asphalt, 15f, 64f, -64f, 54f, -0.001f, 30f, 44f);
            Ground(asphalt, -15f, 15f, -64f, -22f, -0.001f, 30f, 44f); Ground(asphalt, -15f, 15f, 22f, 54f, -0.001f, 30f, 44f);
            // la vereda del bar y su cordon siguen a los dos lados (la del frente del bar mide x +-7)
            foreach (float s in new[] { -1f, 1f })
            {
                Ground(concrete, s > 0 ? 7f : -58f, s > 0 ? 58f : -7f, -8.5f, -2.5f, 0.02f, 14f, 6f);
                curb.Box(new Vector3(s * 32.5f, 0.012f, -8.62f), new Vector3(51f, 0.026f, 0.25f), null, 0.004f);
            }
            for (float x = 16f; x < 58f; x += 3f) foreach (float s in new[] { -1f, 1f }) paint.Box(new Vector3(s > 0 ? x : -x - 1f, 0.006f, -16.8f), new Vector3(1.6f, 0.012f, 0.14f), null, 0.002f);
            // faroles sobre el cordon, cada 14 m, para que la calle tenga ritmo. Sesion 25: cada uno con un foco real hacia
            // abajo (sin sombra: en Forward+ seis luces sin sombra cuestan poco) que deja su charco calido en la vereda y la calle;
            // antes solo brillaba la luminaria y la calle seguia oscura debajo.
            var lamp = Glow("lamp", new Color(1f, 0.62f, 0.3f), 4f);
            foreach (float s in new[] { -1f, 1f })
                foreach (float x in new[] { 19f, 33f, 47f })
                {
                    var p = new Vector3(s * x, 0f, -8.25f);
                    Iron.Cyl(p, p + Vector3.up * 4.4f, 0.06f, 8);
                    Iron.Box(p + new Vector3(0f, 4.35f, -0.7f), new Vector3(0.07f, 0.07f, 1.5f), null, 0.004f);
                    Iron.Box(p + new Vector3(0f, 4.31f, -1.35f), new Vector3(0.32f, 0.12f, 0.6f), null, 0.02f);
                    lamp.Box(p + new Vector3(0f, 4.245f, -1.35f), new Vector3(0.2f, 0.02f, 0.42f), null, 0.004f);
                    var go = new GameObject("City_Lamp_Light"); go.transform.SetParent(root, false);
                    go.transform.SetPositionAndRotation(p + new Vector3(0f, 4.15f, -1.35f), Quaternion.LookRotation(Vector3.down, Vector3.forward));
                    var l = go.AddComponent<Light>(); l.type = LightType.Spot; l.color = new Color(1f, 0.62f, 0.28f);
                    l.intensity = CityLampIntensity; l.range = CityLampRange; l.spotAngle = 105f; l.innerSpotAngle = 55f; l.shadows = LightShadows.None;
                }

            // un edificio: pie del frente en 'foot', frente hacia 'n'; ventanas por piso, y abajo persiana o vidriera si da a la calle
            void Building(Vector3 foot, Vector3 n, float w, float h, float d, Batch wall, bool near)
            {
                var rot = Quaternion.LookRotation(n); Vector3 right = Vector3.Cross(Vector3.up, n), up = Vector3.up;
                wall.Box(foot - n * d * 0.5f + up * h * 0.5f, new Vector3(w, h, d), rot, near ? 0.03f : 0f);
                if (near)
                {
                    wall.Box(foot - n * 0.15f + up * (h + 0.3f), new Vector3(w + 0.08f, 0.6f, 0.3f), rot, 0.02f); // parapeto
                    wall.Box(foot + n * 0.07f + up * 3.05f, new Vector3(w, 0.14f, 0.16f), rot, 0.02f);         // cornisa sobre los locales
                }
                void Win(Batch b, float x, float y, float ww, float wh)
                {
                    var o = foot + n * 0.03f + right * x + up * y; var hw = right * ww * 0.5f;
                    b.Quad(o - hw, o + hw, o + hw + up * wh, o - hw + up * wh, n, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                }
                float fh = near ? 2.7f : 3.2f; int cols = Mathf.Max(1, Mathf.FloorToInt(w / (near ? 2.3f : 2.9f)));
                for (int fl = 1; fl * fh + 1.9f < h; fl++)
                    for (int c = 0; c < cols; c++)
                    {
                        int k = rnd.Next(100); float x = (c + 0.5f) / cols * w - w * 0.5f, y = fl * fh + 0.45f;
                        if (near) Win(k < 15 ? warm : k < 20 ? cold : k < 23 ? tv : dark, x, y, 1.05f, 1.25f);
                        else if (k < 12) Win(farLit, x, y, 1.2f, 1.4f);
                    }
                if (!near) { if (h > 27f) beacon.Box(foot - n * d * 0.5f + up * (h + 0.25f), new Vector3(0.5f, 0.5f, 0.5f), rot, 0f); return; }
                int g = rnd.Next(100); // planta baja: persiana baja (local cerrado), vidriera encendida o puerta oscura
                if (g < 62) Win(shutter, 0f, 0.05f, w - 1.4f, 2.45f);
                else if (g < 80) Win(warm, 0f, 0.4f, w - 1.8f, 1.9f);
                else Win(dark, 0f, 0.05f, w - 1.6f, 2.4f);
            }
            Batch Wall() { int k = rnd.Next(3); return k == 0 ? brick : k == 1 ? stucco : ochre; }
            foreach (float s in new[] { -1f, 1f })
            {
                // vereda de enfrente: siguen los locales despues de la ferreteria y la pizzeria
                for (float x = 17.6f; x < 55f;) { float w = Mathf.Min(R(6f, 9f), 58f - x); Building(new Vector3(s * (x + w * 0.5f), 0f, -20.2f), Vector3.forward, w, R(5.5f, 11.5f), 8f, Wall(), true); x += w; }
                // vereda del bar: siguen los vecinos
                float bx = hx + 8.6f;
                for (float x = bx; x < 55f;) { float w = Mathf.Min(R(7f, 10f), 58f - x); Building(new Vector3(s * (x + w * 0.5f), 0f, -2.3f), Vector3.back, w, R(5.5f, 12.5f), 12f, Wall(), true); x += w; }
                // la calle termina contra una cuadra de frente
                for (float z = -27f; z < 5f;) { float w = R(9f, 13f); Building(new Vector3(s * 58f, 0f, z + w * 0.5f), new Vector3(-s, 0f, 0f), w, R(8f, 15f), 10f, Wall(), true); z += w; }
                // silueta de los costados
                for (float z = -60f; z < 46f; z += R(11f, 16f)) Building(new Vector3(s * R(74f, 92f), 0f, z), new Vector3(-s, 0f, 0f), R(9f, 15f), R(12f, 30f), 10f, far, false);
            }
            // silueta detras de la cuadra de enfrente y detras del bar: asoma sobre los techos
            for (float x = -96f; x < 96f; x += R(10f, 16f)) Building(new Vector3(x, 0f, -R(42f, 72f)), Vector3.forward, R(9f, 16f), R(14f, 38f), 10f, far, false);
            for (float x = -84f; x < 84f; x += R(11f, 17f)) Building(new Vector3(x, 0f, R(30f, 56f)), Vector3.back, R(9f, 15f), R(12f, 30f), 10f, far, false);
        }

        // ------------------------------------------------------------------ canillas de cerveza sobre la barra (lado del cantinero)
        static void Taps()
        {
            var b = new Vector3(5.05f, BarProps.CounterTopY, 9.08f);
            Brass.Cyl(b, b + Vector3.up * 0.02f, 0.075f, 20); Brass.Cyl(b + Vector3.up * 0.02f, b + Vector3.up * 0.27f, 0.036f, 18);
            Brass.Cyl(b + new Vector3(-0.24f, 0.29f, 0f), b + new Vector3(0.24f, 0.29f, 0f), 0.04f, 18);
            foreach (float s in new[] { -1f, 1f }) Brass.Cyl(b + new Vector3(s * 0.24f, 0.29f, 0f), b + new Vector3(s * 0.262f, 0.29f, 0f), 0.047f, 18);
            var cols = new[] { new Color(0.62f, 0.12f, 0.08f), new Color(0.83f, 0.60f, 0.15f), new Color(0.11f, 0.30f, 0.20f) };
            for (int i = 0; i < 3; i++)
            {   // pico hacia el cantinero y manija de color
                var p = b + new Vector3((i - 1) * 0.16f, 0.29f, 0f); int k = i;
                Steel.Cyl(p, p + new Vector3(0f, 0f, 0.1f), 0.013f, 10); Steel.Cyl(p + new Vector3(0f, 0.012f, 0.09f), p + new Vector3(0f, -0.075f, 0.1f), 0.012f, 10);
                On("tap_" + i, () => M("Tap_" + k, cols[k], 0.5f)).Cyl(p + Vector3.up * 0.045f, p + new Vector3(0f, 0.2f, -0.02f), 0.014f, 12, true, 0.024f);
            }
            Steel.Box(b + new Vector3(0f, 0.008f, 0.1f), new Vector3(0.5f, 0.016f, 0.14f));
        }

        // ------------------------------------------------------------------ desgaste
        static void Stains(float hx, float backZ, float front)
        {
            var g = On("grime", () => Decal("Grime", Tex("s25_grime", false, true), 0.55f));
            void Wall(Vector3 a, Vector3 b, Vector3 n)
            {   // humo y polvo que bajan de la cornisa
                const float y0 = 2.0f, y1 = 2.9f; float l = Vector3.Distance(a, b) / 1.6f; a += n * 0.006f; b += n * 0.006f;
                g.Quad(a + Vector3.up * y0, b + Vector3.up * y0, b + Vector3.up * y1, a + Vector3.up * y1, n, new Vector2(0f, 0.02f), new Vector2(l, 0.02f), new Vector2(l, 0.98f), new Vector2(0f, 0.98f));
            }
            Wall(new Vector3(-hx, 0f, backZ), new Vector3(hx, 0f, backZ), Vector3.back);
            Wall(new Vector3(-hx, 0f, front), new Vector3(-hx, 0f, backZ), Vector3.right);
            Wall(new Vector3(hx, 0f, front), new Vector3(hx, 0f, backZ), Vector3.left);
            Wall(new Vector3(-hx, 0f, front), new Vector3(hx, 0f, front), Vector3.forward);
            var d = On("damp", () => Decal("Damp", Tex("s25_damp", false, true), 0.6f));
            foreach (var (x, z, r, a) in new[] { (-1.3f, 7.6f, 0.95f, 20f), (2.4f, 1.6f, 0.7f, 110f), (-6.2f, 1.2f, 0.8f, 200f), (7.2f, 7.4f, 0.75f, 70f) })
            {
                Vector3 c = new Vector3(x, 2.994f, z); var q = Quaternion.Euler(0f, a, 0f); Vector3 P(float i, float j) => c + q * new Vector3(i * r, 0f, j * r);
                d.Quad(P(-1, -1), P(1, -1), P(1, 1), P(-1, 1), Vector3.down, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            }
        }

        // ------------------------------------------------------------------ desgaste del piso del salon (sesion 25)
        /// El piso era parejo de punta a punta. Ahora tiene la historia del bar: el paso gastado en la entrada, en el camino de
        /// la puerta a la barra (por donde se saca al tio) y frente a la barra; marcas de taco y de patas arrastradas bajo sillas
        /// y banquetas; cerveza seca bajo las banquetas y las mesas, y un vaso volcado junto a la banqueta del tio. Atlas
        /// s25_floorwear (2x2) en un solo lote: los quads van en orden (paso, marcas, manchas) y cada capa queda sobre la
        /// anterior. Apenas sobre la baldosa (tope 0,004) y bajo el papel picado (0,012). Solo presentacion: sin colision ni sombra.
        /// (x, z, medio ancho, medio largo, giro, tipo); el largo va en el sentido de la marcha. Todo dentro del salon (x +-9, z -2 a 10).
        public enum Wear { Path, Scuff, Beer, Tipped }
        public static readonly (float x, float z, float hw, float hl, float yaw, Wear kind)[] FloorWearSpots =
        {
            // paso: entrada, camino a la barra, frente a la barra, alrededor de tres mesas y frente a la rockola
            (0f, -0.5f, 1.5f, 1.45f, 0f, Wear.Path), (0.9f, 2.1f, 1.1f, 2.3f, 28f, Wear.Path), (2.9f, 5.4f, 1.2f, 2.2f, 34f, Wear.Path),
            (4.5f, 7.45f, 0.85f, 2.8f, 90f, Wear.Path), (-4.5f, 2.6f, 1.15f, 1.15f, 15f, Wear.Path), (7.6f, 4.2f, 0.95f, 1f, 0f, Wear.Path),
            (-4.2f, 6.2f, 1f, 1.1f, 120f, Wear.Path), (-2.6f, 8.75f, 0.6f, 0.75f, 90f, Wear.Path),
            // marcas: bajo las sillas y las banquetas de la barra, y de tacos en el camino de la puerta a la barra
            (-3.55f, 2.6f, 0.42f, 0.42f, 20f, Wear.Scuff), (-5.45f, 2.6f, 0.42f, 0.42f, 200f, Wear.Scuff), (-5.85f, 4.4f, 0.42f, 0.42f, 75f, Wear.Scuff),
            (-7.75f, 4.4f, 0.42f, 0.42f, 250f, Wear.Scuff), (-5.15f, 6.2f, 0.42f, 0.42f, 140f, Wear.Scuff), (6.65f, 4.2f, 0.42f, 0.42f, 300f, Wear.Scuff),
            (8.45f, 4.2f, 0.4f, 0.4f, 0f, Wear.Scuff), (2.8f, 7.75f, 0.4f, 0.4f, 45f, Wear.Scuff), (4.5f, 7.75f, 0.4f, 0.4f, 160f, Wear.Scuff),
            (6.3f, 7.75f, 0.4f, 0.4f, 280f, Wear.Scuff), (0.5f, 1f, 0.45f, 0.6f, 28f, Wear.Scuff), (1.7f, 3.2f, 0.45f, 0.6f, 208f, Wear.Scuff),
            (3f, 5.5f, 0.4f, 0.55f, 34f, Wear.Scuff), (0.2f, -1.3f, 0.45f, 0.5f, 0f, Wear.Scuff),
            // cerveza seca bajo las banquetas, las mesas, la rockola y el banco; vasos volcados junto al tio y en una mesa
            (3.55f, 7.3f, 0.3f, 0.28f, 40f, Wear.Beer), (6.05f, 8.05f, 0.27f, 0.25f, 120f, Wear.Beer), (-4f, 3.3f, 0.38f, 0.34f, 70f, Wear.Beer),
            (7.1f, 4.85f, 0.34f, 0.3f, 160f, Wear.Beer), (-6.3f, 5.05f, 0.32f, 0.3f, 10f, Wear.Beer), (-2.15f, 8.45f, 0.28f, 0.26f, 200f, Wear.Beer),
            (-8.2f, 2.2f, 0.3f, 0.28f, 300f, Wear.Beer), (4.95f, 7f, 0.55f, 0.42f, 200f, Wear.Tipped), (-3.7f, 6.85f, 0.45f, 0.34f, 300f, Wear.Tipped),
        };
        public const float FloorWearY = 0.0065f;
        static void FloorWear()
        {
            var w = On("floor_wear", () => Decal("Floor_Wear", Tex("s25_floorwear", false, true), 1f));
            foreach (var layer in new[] { Wear.Path, Wear.Scuff, Wear.Beer, Wear.Tipped })
                foreach (var (x, z, hw, hl, yaw, kind) in FloorWearSpots)
                {
                    if (kind != layer) continue;
                    var c = new Vector3(x, FloorWearY, z); var q = Quaternion.Euler(0f, yaw, 0f);
                    Vector3 P(float i, float j) => c + q * new Vector3(i * hw, 0f, j * hl);
                    // celdas del atlas (v = 0 abajo de la imagen): paso arriba a la izquierda, cerveza arriba a la derecha,
                    // marcas abajo a la izquierda, vaso volcado abajo a la derecha
                    float u0 = kind == Wear.Beer || kind == Wear.Tipped ? 0.5f : 0f, v0 = kind == Wear.Path || kind == Wear.Beer ? 0.5f : 0f;
                    w.Quad(P(-1, -1), P(1, -1), P(1, 1), P(-1, 1), Vector3.up, new Vector2(u0, v0), new Vector2(u0 + 0.5f, v0), new Vector2(u0 + 0.5f, v0 + 0.5f), new Vector2(u0, v0 + 0.5f));
                }
        }

        // ------------------------------------------------------------------ charcos (sesion 25)
        /// Llovio hace un rato: charcos en el cordon, en la calle y algunos en la vereda. Antes habia tres discos opacos de
        /// borde duro (BarAmbience); ahora cada charco es un quad transparente con forma irregular (atlas s25_puddles) y una
        /// aureola de asfalto mojado. El agua es casi negra y muy lisa: lo que se ve es el reflejo de la sonda de la calle y el
        /// brillo de faroles, neon y luces de la camioneta. Solo presentacion: sin colisiones, sin sombras, no se resbala.
        /// (x, z, medio ancho, medio largo, giro, celda del atlas); los del cordon y la calle van a ras del asfalto y los de
        /// la vereda sobre la losa (y = 0,02). Lejos de la camioneta (x +-1,25, z -9,25..-14,65) y de los autos de enfrente.
        public static readonly (float x, float z, float hx, float hz, float yaw, int cell)[] PuddleSpots =
        {
            (3.7f, -9.3f, 1.45f, 0.55f, 0f, 0), (-4.9f, -9.35f, 1.75f, 0.55f, 0f, 2), (-11.6f, -9.3f, 1.35f, 0.5f, 180f, 1), (11.2f, -9.3f, 1.5f, 0.5f, 0f, 3),
            (19.8f, -9.3f, 1.4f, 0.5f, 180f, 2), (-26f, -9.3f, 1.6f, 0.5f, 0f, 0), (-33.6f, -9.35f, 1.4f, 0.5f, 180f, 3), (34.2f, -9.3f, 1.3f, 0.5f, 0f, 1),
            (-5.3f, -12.9f, 1.7f, 1.1f, 25f, 1), (5.6f, -13.4f, 1.5f, 1f, -15f, 2), (-2.6f, -14.6f, 1.6f, 0.9f, 80f, 0), (10.5f, -15f, 1.6f, 1f, 10f, 0),
            (-13f, -14.8f, 1.5f, 0.9f, -30f, 3), (17.5f, -12.2f, 1.6f, 1f, 40f, 1), (-21.5f, -13.8f, 1.8f, 1.1f, 5f, 2), (27.5f, -14.5f, 1.7f, 1f, -20f, 3),
            (-36f, -12.5f, 1.6f, 1f, 15f, 0), (41f, -13.5f, 1.5f, 0.9f, 60f, 2), (0.5f, -18.5f, 1.4f, 0.8f, 0f, 1),
            (2.6f, -6.4f, 1.1f, 0.7f, 10f, 3), (12.5f, -6.2f, 1f, 0.6f, 0f, 0), (-16.5f, -7.6f, 1.1f, 0.6f, 0f, 2),
        };
        public const float PuddleRoadY = 0.004f, PuddleWalkY = 0.023f;
        static void Puddles()
        {
            var w = On("puddles", () => PuddleMat("Puddle", Tex("s25_puddles", false, true), Tex("s25_puddles_spec")));
            foreach (var (x, z, phx, phz, yaw, cell) in PuddleSpots)
            {
                bool walk = z > -8.5f; // la vereda va de z -8,5 a -2,5
                var c = new Vector3(x, walk ? PuddleWalkY : PuddleRoadY, z); var q = Quaternion.Euler(0f, yaw, 0f);
                Vector3 P(float i, float j) => c + q * new Vector3(i * phx, 0f, j * phz);
                float u0 = cell % 2 * 0.5f, v0 = cell / 2 * 0.5f;
                w.Quad(P(-1, -1), P(1, -1), P(1, 1), P(-1, 1), Vector3.up, new Vector2(u0, v0), new Vector2(u0 + 0.5f, v0), new Vector2(u0 + 0.5f, v0 + 0.5f), new Vector2(u0, v0 + 0.5f));
            }
        }
        static Material PuddleMat(string n, Texture2D tex, Texture2D spec)
        {   // agua sobre asfalto: el alfa solo oscurece lo de abajo (que se sigue viendo, mojado) y el reflejo se suma entero
            // (mezcla premultiplicada, «conservar especular»). Flujo especular con mapa: reflectancia y lisura salen de la
            // textura y valen cero fuera de la forma, asi el quad no brilla donde no hay agua.
            var m = M(n, new Color(0.02f, 0.022f, 0.026f, 1f), 1f, 0f, tex);
            m.SetFloat("_WorkflowMode", 0f); m.SetTexture("_SpecGlossMap", spec); m.SetColor("_SpecColor", Color.white); m.SetFloat("_SmoothnessTextureChannel", 0f);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_BlendModePreserveSpecular", 1f); m.SetFloat("_ZWrite", 0f);
            // sin brillos directos: donde la lisura pasa del agua a la aureola (y el filtrado deja valores intermedios) la luna
            // dibujaba un contorno brillante. Lo que se ve en el agua es el reflejo de las sondas: farol, neon, luces de la
            // camioneta, vidrieras y la luna del cielo, en su lugar.
            m.SetFloat("_SpecularHighlights", 0f); m.SetFloat("_EnvironmentReflections", 1f);
            MaterialHygiene.Validate(m); // claves y factores de mezcla como los deja URP (si no, el editor reescribe el .mat)
            m.renderQueue = (int)RenderQueue.Transparent; EditorUtility.SetDirty(m); return m;
        }

        // ------------------------------------------------------------------ luz
        static readonly Color Warm = new Color(1f, 0.70f, 0.40f);
        static void Lights(float hx)
        {
            // rebote: la chapa clara del techo y el piso devuelven la luz calida (antes el techo recibia casi nada)
            RenderSettings.ambientSkyColor = new Color(0.17f, 0.17f, 0.24f);
            RenderSettings.ambientEquatorColor = new Color(0.25f, 0.20f, 0.175f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.145f, 0.105f);
            RenderSettings.fogDensity = 0.014f;

            var glow = On("sconce_glass", () => { var m = M("Sconce_Glass", new Color(0.9f, 0.62f, 0.36f), 0.5f); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Warm * 2.1f); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; EditorUtility.SetDirty(m); return m; });
            foreach (var (s, z) in new[] { (-1f, 0f), (-1f, 3f), (-1f, 6f), (1f, 0f), (1f, 3f), (1f, 6f) })
            {   // aplique de bronce con tulipa, sobre cada pilastra
                var p = new Vector3(s * (hx - 0.05f), 1.86f, z); var o = new Vector3(-s, 0f, 0f);
                Brass.Box(p + o * 0.008f, new Vector3(0.018f, 0.2f, 0.085f), null, 0.006f);
                Brass.Cyl(p + o * 0.01f, p + o * 0.11f, 0.009f, 8); Brass.Cyl(p + o * 0.11f - Vector3.up * 0.012f, p + o * 0.11f + Vector3.up * 0.035f, 0.022f, 12, true, 0.034f);
                glow.Cyl(p + o * 0.11f + Vector3.up * 0.035f, p + o * 0.11f + Vector3.up * 0.085f, 0.034f, 16, true, 0.06f); glow.Cyl(p + o * 0.11f + Vector3.up * 0.085f, p + o * 0.11f + Vector3.up * 0.15f, 0.06f, 16, true, 0.05f);
                var go = new GameObject("Sconce_Light"); go.transform.SetParent(root, false); go.transform.position = p + o * 0.24f + Vector3.up * 0.14f;
                var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = Warm; l.intensity = 0.85f; l.range = 2.9f; l.shadows = LightShadows.None;
            }
        }

        /// Sesion 25: en el salon solo daban sombra los focos de la barra; la gente y el tio flotaban sobre el piso. Ahora dan
        /// sombra suave la luz de presentacion del tio, el relleno del salon, las cuatro colgantes de las mesas, el otro foco de
        /// la barra, el cenital del karaoke y la luz de la caja de la camioneta. En calidad Baja siguen apagadas
        /// (GraphicsQuality). Una puntual con sombra son 6 caras del atlas (medido: ~1 ms en la RTX con siete), asi que las
        /// colgantes pasan a focos hacia abajo (una cara; con pantalla, la luz ya no subia). Quedan puntuales el relleno del salon
        /// y la luz de la caja de la camioneta (como foco no llegaba a las paredes; es el momento del cierre).
        static void Shadows(Transform env)
        {
            void Cast(string name, float strength, int tier, float downCone = 0f)
            {
                foreach (var l in env.GetComponentsInChildren<Light>(true))
                {
                    if (l.name != name) continue;
                    if (downCone < 0f) l.type = LightType.Point;
                    else if (downCone > 0f)
                    {   // lampara con pantalla: alumbra hacia abajo; como foco da sombra con una cara del atlas en vez de seis
                        l.type = LightType.Spot; l.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                        l.spotAngle = downCone; l.innerSpotAngle = downCone * 0.6f;
                    }
                    l.shadows = LightShadows.Soft; l.shadowStrength = strength;
                    var d = l.GetUniversalAdditionalLightData(); var so = new SerializedObject(d); so.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = tier; so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(l); EditorUtility.SetDirty(d);
                }
            }
            Cast("Uncle_Key", 0.8f, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh);
            Cast("Bar_B_Light", 0.85f, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
            Cast("Karaoke_Spot", 0.8f, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
            Cast("Fill_Hall", 0.7f, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium);
            foreach (var l in env.GetComponentsInChildren<Light>(true)) if (l.name == "Fill_Door" || l.name == "Fill_Cart") { l.shadows = LightShadows.None; EditorUtility.SetDirty(l); } // rellenos sin sombra
            Cast("Table_Light", 0.75f, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium, 150f);
            Cast("Van_DomeLight", 0.7f, UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium, -1f); // puntual: como foco no llegaba a las paredes de la caja
        }

        /// Sesion 25: no habia sondas de reflexion y todo lo brillante (botellas, vasos, barra, piso, chapa de la camioneta)
        /// reflejaba el cielo de la noche. Tres sondas en tiempo real que se dibujan una sola vez al cargar: el salon (con
        /// proyeccion de caja, para que el reflejo calce con las paredes), la vereda y la caja de la camioneta.
        static void Reflections(Transform env, float hx, float backZ, float doorZ)
        {
            var g = new GameObject("Reflections").transform; g.SetParent(root, false);
            void Probe(string n, Vector3 c, Vector3 size, int res, bool box, int importance, float intensity, Vector3? boxCenter = null)
            {
                var go = new GameObject(n); go.transform.SetParent(g, false); go.transform.position = c;
                var p = go.AddComponent<ReflectionProbe>();
                p.mode = ReflectionProbeMode.Realtime; p.refreshMode = ReflectionProbeRefreshMode.OnAwake; p.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
                p.size = size; p.center = (boxCenter ?? c) - c; p.boxProjection = box; p.importance = importance; p.intensity = intensity;
                p.resolution = res; p.hdr = true; p.blendDistance = 0.5f; p.nearClipPlane = 0.05f; p.farClipPlane = 60f; p.shadowDistance = 25f;
                p.clearFlags = ReflectionProbeClearFlags.Skybox;
            }
            Probe("Probe_Bar", new Vector3(0f, 1.5f, (backZ + doorZ) * 0.5f), new Vector3(hx * 2f, 3.1f, backZ - doorZ), 256, true, 1, 0.8f);
            // la calle como dos cajas (de la fachada del bar a la cuadra de enfrente, z -20,2), una a cada lado del eje de la
            // camioneta, capturadas en el carril a la altura de los ojos. Antes era una sola sonda sin proyeccion 0,7 m arriba del
            // techo de la camioneta: media esfera veia chapa y los charcos y la chapa reflejaban cielo o techo. Con la caja, el
            // neon, el farol y las vidrieras de enfrente caen donde corresponde.
            foreach (float s in new[] { -1f, 1f })
                Probe(s < 0f ? "Probe_Street_W" : "Probe_Street_E", new Vector3(s * 5f, 1.9f, doorZ - 9.5f), new Vector3(25f, 10.5f, doorZ + 20.2f), 256, true, 0, 0.7f,
                      new Vector3(s * 12.5f, 4.75f, (doorZ - 20.2f) * 0.5f));
            if (env.Find("Passenger_Van")) Probe("Probe_VanCargo", new Vector3(0f, 1.28f, -10.8f), new Vector3(2.32f, 1.96f, 3.1f), 128, true, 2, 0.8f);
        }

        static void Grade()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Game/Settings/PostFX_Bar.asset"); if (!profile) return;
            if (profile.TryGet<ColorAdjustments>(out var ca)) { ca.postExposure.Override(0.5f); ca.contrast.Override(12f); ca.saturation.Override(6f); }
            if (!profile.TryGet<ShadowsMidtonesHighlights>(out var smh)) { smh = profile.Add<ShadowsMidtonesHighlights>(true); AssetDatabase.AddObjectToAsset(smh, profile); }
            smh.active = true; // sombras apenas frias y altas luces calidas: separa planos sin lavar
            smh.shadows.Override(new Vector4(0.95f, 1.0f, 1.06f, 0.02f)); smh.midtones.Override(new Vector4(1f, 1f, 1f, 0f)); smh.highlights.Override(new Vector4(1.03f, 1.0f, 0.96f, 0f));
            if (profile.TryGet<Bloom>(out var bloom)) bloom.highQualityFiltering.Override(true); // sin parpadeo en los neones al moverse
            EditorUtility.SetDirty(profile);
        }
    }
}
