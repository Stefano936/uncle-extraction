using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace UncleExtraction.EditorTools
{
    /// Ambientacion de Bar_LastRound (sesion 23): el bar cuenta que hubo un cumpleanos y que ya son las cuatro de la manana.
    /// - Salon: ventanas con persianas, rockola, ventiladores de techo, tele con futbol, pizarra con la carta, reloj, perchero,
    ///   planta, sillas junto a las mesas, carteles con imagen, restos de la fiesta (guirnaldas, cartel FELIZ CUMPLE, globos,
    ///   torta, gorritos, serpentinas y papel picado) y cosas sobre la barra.
    /// - Afuera: ventanas iluminadas, toldos, neon ABIERTO que falla, afiches pegados, canio de desague, aire acondicionado,
    ///   banco, arbol de vereda, bolsas de basura, autos estacionados enfrente y tanque de agua en la azotea.
    /// - Aire: haces de luz bajo focos y colgantes, y polvo en suspension cerca de la barra (shader aditivo Haze).
    /// Reglas: nada sobre las rutas de arrastre, carrito, puerta ni camioneta; solo los muebles grandes apoyados contra muros
    /// (rockola, planta, perchero, banco) y lo que queda fuera del area de juego llevan colision estatica, para que el tio
    /// y los jugadores no los atraviesen. Sockets, cuerpos, puertas, rampa y zona no cambian.
    public static class BarAmbience
    {
        const string MatDir = "Assets/Game/Art/Materials/Bar";
        const string TexDir = "Assets/Game/Art/Materials/Textures/Generated";
        const string MeshDir = "Assets/Game/Art/GeneratedMeshes/Ambience";

        static Transform root;

        public static void Apply(Transform env, float hx, float backZ, float doorZ, float doorX)
        {
            Directory.CreateDirectory(MatDir); Directory.CreateDirectory(TexDir); Directory.CreateDirectory(MeshDir);
            var old = env.Find("Ambience"); if (old) Object.DestroyImmediate(old.gameObject);
            root = new GameObject("Ambience").transform; root.SetParent(env, false);
            Windows(hx, doorZ, doorX);
            Furniture(hx, backZ, doorZ);
            WallDecor(hx, backZ, doorZ);
            PartyAftermath(hx, backZ, doorZ);
            CounterClutter();
            Exterior(hx, doorZ, doorX);
            Haze();
            Debug.Log($"[BarAmbience] ventanas, muebles, decoracion, restos de la fiesta, vereda y bruma: {root.GetComponentsInChildren<Renderer>(true).Length} piezas, {root.GetComponentsInChildren<Collider>(true).Length} colisiones, {root.GetComponentsInChildren<Light>(true).Length} luces");
        }

        // =====================================================================================================  materiales
        static Material Mat(string name, Color c, float smooth = 0.3f, float metal = 0f, Texture2D tex = null, Vector2? tiling = null)
        {
            string p = $"{MatDir}/Amb_{name}.mat";
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
            m.shader = sh; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(m); return m;
        }
        static Material Glow(string name, Color c, float intensity, Texture2D tex = null)
        {
            var m = Mat(name, c * 0.5f, 0.4f, 0f, tex);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * intensity); m.SetTexture("_EmissionMap", tex);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m); return m;
        }
        static Material HazeMat(string name, Color c, float intensity, Texture2D mask = null, float edge = 2f)
        {
            string p = $"{MatDir}/Amb_{name}.mat";
            var sh = Shader.Find("UncleExtraction/Haze");
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
            m.shader = sh; m.SetColor("_Color", c); m.SetFloat("_Intensity", intensity); m.SetFloat("_EdgePower", edge);
            m.SetTexture("_MainTex", mask); m.SetFloat("_UseMask", mask ? 1f : 0f);
            EditorUtility.SetDirty(m); return m;
        }
        /// Texto pintado (pizarra, cartel de papel): el mismo shader del texto 3D con brillo bajo, para que no parezca neon.
        internal static Material PaintedText(string name, Font f, float intensity)
        {
            string p = $"{MatDir}/Amb_{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (!m) { m = new Material(f.material); AssetDatabase.CreateAsset(m, p); }
            var sh = Shader.Find("UncleExtraction/WorldText");
            m.shader = sh ? sh : f.material.shader; m.mainTexture = f.material.mainTexture; m.SetFloat("_Intensity", intensity);
            EditorUtility.SetDirty(m); return m;
        }

        // =====================================================================================================  texturas
        delegate Color PixelFn(float u, float v, System.Random r);
        static Texture2D Gen(string file, int w, int h, PixelFn f, int seed, bool repeat = false, bool alpha = false)
        {
            string path = $"{TexDir}/{file}.png";
            var t = new Texture2D(w, h, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, true);
            var rnd = new System.Random(seed);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, y, f((x + 0.5f) / w, (y + 0.5f) / h, rnd));
            t.Apply(); var bytes = t.EncodeToPNG(); Object.DestroyImmediate(t);
            if (!File.Exists(path) || !System.Linq.Enumerable.SequenceEqual(File.ReadAllBytes(path), bytes)) File.WriteAllBytes(path, bytes);
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; ti.filterMode = FilterMode.Trilinear; ti.anisoLevel = 4;
            ti.alphaIsTransparency = alpha; ti.sRGBTexture = true; ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static float P(float x, float y) => Mathf.PerlinNoise(x, y);
        /// Papel viejo: amarillea y oscurece hacia los bordes, con manchas y un pliegue en el medio.
        static Color Aged(Color c, float u, float v, System.Random r)
        {
            float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            // sesion 25: con Mathf.SmoothStep(0, 0.12, edge) el factor quedaba en 0,78-0,79 en todo el papel (interpola entre 0 y
            // 0,12): oscurecia parejo y no habia borde gastado. Ss es el smoothstep de los shaders.
            float k = 0.78f + 0.22f * Ss(0f, 0.12f, edge);
            k *= 0.9f + 0.1f * P(u * 9f + 3f, v * 9f) - 0.04f * (float)r.NextDouble();
            if (Mathf.Abs(v - 0.5f) < 0.006f) k *= 0.82f;                                        // pliegue
            var yellow = Color.Lerp(c, new Color(0.85f, 0.75f, 0.5f), 0.12f + 0.15f * P(u * 4f, v * 4f + 7f));
            return yellow * k;
        }
        static bool In(float u, float v, float x0, float y0, float x1, float y1) => u >= x0 && u <= x1 && v >= y0 && v <= y1;

        static Texture2D PosterBeer() => Gen("amb_poster_beer", 128, 192, (u, v, r) =>
        {   // cerveceria: rayos de sol naranjas y amarillos desde abajo, botella oscura al centro
            float a = Mathf.Atan2(v - 0.12f, u - 0.5f); bool ray = Mathf.Repeat(a * 7f / Mathf.PI, 1f) < 0.5f;
            Color c = ray ? new Color(0.95f, 0.62f, 0.15f) : new Color(0.98f, 0.82f, 0.36f);
            if (In(u, v, 0.4f, 0.12f, 0.6f, 0.55f) || In(u, v, 0.46f, 0.55f, 0.54f, 0.72f)) c = new Color(0.22f, 0.1f, 0.04f);
            if (In(u, v, 0.4f, 0.28f, 0.6f, 0.4f)) c = new Color(0.9f, 0.88f, 0.8f);               // etiqueta
            if (v > 0.8f) c = new Color(0.55f, 0.12f, 0.08f);                                       // franja del titulo
            return Aged(c, u, v, r);
        }, 101);
        static Texture2D PosterFootball() => Gen("amb_poster_football", 128, 192, (u, v, r) =>
        {   // camiseta a bastones celestes y blancos sobre azul noche (generica, sin escudos reales)
            Color c = new Color(0.07f, 0.1f, 0.22f);
            bool shirt = In(u, v, 0.25f, 0.18f, 0.75f, 0.62f) || In(u, v, 0.1f, 0.48f, 0.9f, 0.62f);
            if (shirt) c = Mathf.Repeat(u * 7f, 1f) < 0.5f ? new Color(0.45f, 0.72f, 0.92f) : new Color(0.95f, 0.95f, 0.93f);
            if (In(u, v, 0.42f, 0.58f, 0.58f, 0.62f)) c = new Color(0.07f, 0.1f, 0.22f);           // cuello
            float sx = u - 0.5f, sy = v - 0.78f; if (sx * sx + sy * sy < 0.006f) c = new Color(0.95f, 0.8f, 0.2f); // estrella/sol
            if (v < 0.1f) c = new Color(0.95f, 0.8f, 0.2f);
            return Aged(c, u, v, r);
        }, 102);
        static Texture2D PosterTango() => Gen("amb_poster_tango", 128, 192, (u, v, r) =>
        {   // bordo con disco de vinilo y rayas de luz
            Color c = new Color(0.42f, 0.05f, 0.08f);
            float dx = u - 0.5f, dy = v - 0.45f, d = Mathf.Sqrt(dx * dx + dy * dy);
            if (d < 0.32f) c = Mathf.Repeat(d * 60f, 1f) < 0.2f ? new Color(0.12f, 0.1f, 0.1f) : new Color(0.04f, 0.04f, 0.05f);
            if (d < 0.09f) c = new Color(0.95f, 0.85f, 0.55f);
            if (d < 0.015f) c = new Color(0.04f, 0.04f, 0.05f);
            if (v > 0.82f || v < 0.08f) c = new Color(0.08f, 0.05f, 0.05f);
            return Aged(c, u, v, r);
        }, 103);
        static Texture2D PosterCarnival() => Gen("amb_poster_carnival", 128, 192, (u, v, r) =>
        {   // carnaval: rombos violeta y amarillo, mascara blanca al centro
            bool diamond = (Mathf.Repeat(u * 4f + v * 6f, 1f) < 0.5f) ^ (Mathf.Repeat(u * 4f - v * 6f, 1f) < 0.5f);
            Color c = diamond ? new Color(0.38f, 0.12f, 0.5f) : new Color(0.95f, 0.72f, 0.15f);
            float dx = (u - 0.5f) * 1.3f, dy = v - 0.5f; if (dx * dx + dy * dy < 0.05f) c = new Color(0.95f, 0.93f, 0.88f);
            if (In(u, v, 0.36f, 0.5f, 0.46f, 0.55f) || In(u, v, 0.54f, 0.5f, 0.64f, 0.55f)) c = new Color(0.1f, 0.05f, 0.12f);
            if (v > 0.84f) c = new Color(0.1f, 0.05f, 0.12f);
            return Aged(c, u, v, r);
        }, 104);
        static Texture2D TvScreen() => Gen("amb_tv_football", 160, 96, (u, v, r) =>
        {   // repeticion del partido: cancha con lineas, jugadores y marcador
            Color c = Mathf.Repeat(u * 8f, 1f) < 0.5f ? new Color(0.16f, 0.5f, 0.18f) : new Color(0.2f, 0.58f, 0.22f);
            float lx = Mathf.Abs(u - 0.5f), cy = v - 0.45f;
            if (lx < 0.006f || Mathf.Abs(Mathf.Sqrt(lx * lx * 2.8f + cy * cy) - 0.16f) < 0.008f) c = new Color(0.9f, 0.95f, 0.9f);
            if (v < 0.08f || u < 0.03f || u > 0.97f) c = new Color(0.9f, 0.95f, 0.9f) * (v < 0.08f ? 0.0f : 1f) + (v < 0.08f ? new Color(0.12f, 0.4f, 0.15f) : Color.clear);
            var rp = new System.Random(5);
            for (int i = 0; i < 14; i++)
            {
                float px = (float)rp.NextDouble() * 0.9f + 0.05f, py = (float)rp.NextDouble() * 0.6f + 0.12f;
                if (Mathf.Abs(u - px) < 0.012f && Mathf.Abs(v - py) < 0.03f) c = i % 2 == 0 ? new Color(0.5f, 0.78f, 1f) : new Color(0.95f, 0.2f, 0.18f);
            }
            if (In(u, v, 0.04f, 0.84f, 0.36f, 0.94f)) c = new Color(0.05f, 0.06f, 0.1f);
            if (In(u, v, 0.05f, 0.86f, 0.12f, 0.92f)) c = new Color(0.5f, 0.78f, 1f);
            if (In(u, v, 0.27f, 0.86f, 0.34f, 0.92f)) c = new Color(0.95f, 0.2f, 0.18f);
            float scan = 0.92f + 0.08f * Mathf.Sin(v * 300f);
            return c * scan;
        }, 105);
        static Texture2D Stripes(string file, Color a, Color b, int n) => Gen(file, 64, 16, (u, v, r) =>
            (Mathf.Repeat(u * n, 1f) < 0.5f ? a : b) * (0.92f + 0.08f * P(u * 30f, v * 3f)), 106, true);
        static Texture2D Chalkboard() => Gen("amb_chalkboard", 128, 128, (u, v, r) =>
        {   // pizarra con restos de tiza borrada
            float smear = P(u * 5f + 2f, v * 3f) * 0.6f + P(u * 18f, v * 18f) * 0.4f;
            float g = 0.06f + 0.05f * smear * smear;
            return new Color(g * 0.9f, g * 1.15f, g);
        }, 107);
        static Texture2D Foliage() => Gen("amb_foliage", 64, 64, (u, v, r) =>
        {
            float n = P(u * 12f, v * 12f) * 0.7f + 0.3f * (float)r.NextDouble();
            return Color.Lerp(new Color(0.06f, 0.16f, 0.06f), new Color(0.2f, 0.36f, 0.12f), n);
        }, 108, true);
        // ---- sesion 25: fotos viejas del tio para la pared del fondo
        static bool Ell(float u, float v, float cx, float cy, float rx, float ry) { float a = (u - cx) / rx, b = (v - cy) / ry; return a * a + b * b <= 1f; }
        /// Copia fotografica vieja: tono sepia, color lavado, vinieta, grano y el borde blanco del papel.
        static Color OldPrint(Color c, float u, float v, System.Random r, float sepia, float fade)
        {
            float g = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            c = Color.Lerp(c, new Color(g * 1.07f, g * 0.9f, g * 0.68f), sepia);
            c = Color.Lerp(c, new Color(0.82f, 0.78f, 0.7f), fade);
            float d2 = (u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f); c *= 1f - 0.9f * d2;
            c *= 0.93f + 0.14f * (float)r.NextDouble();
            if (u < 0.035f || u > 0.965f || v < 0.03f || v > 0.97f) c = new Color(0.9f, 0.87f, 0.8f);
            c.a = 1f; return c;
        }
        static readonly Color Skin = new Color(0.86f, 0.64f, 0.5f), HairDark = new Color(0.12f, 0.09f, 0.07f);
        /// Retrato de estudio del tio de joven: pelo oscuro, bigote de manubrio, nariz colorada, saco y corbata.
        static Texture2D PhotoPortrait() => Gen("amb_photo_portrait", 192, 256, (u, v, r) =>
        {
            Color c = Color.Lerp(new Color(0.58f, 0.55f, 0.5f), new Color(0.3f, 0.28f, 0.26f), v);
            if (Ell(u, v, 0.5f, 0.02f, 0.44f, 0.32f)) c = new Color(0.17f, 0.16f, 0.19f);                              // saco
            if (Ell(u, v, 0.5f, 0.2f, 0.08f, 0.17f) && v < 0.33f) c = new Color(0.9f, 0.9f, 0.88f);                     // camisa
            if (In(u, v, 0.48f, 0.1f, 0.52f, 0.3f)) c = new Color(0.5f, 0.1f, 0.1f);                                    // corbata
            if (Ell(u, v, 0.5f, 0.35f, 0.07f, 0.07f)) c = Skin * 0.9f;                                                 // cuello
            if (Ell(u, v, 0.3f, 0.56f, 0.035f, 0.06f) || Ell(u, v, 0.7f, 0.56f, 0.035f, 0.06f)) c = Skin * 0.88f;       // orejas
            if (Ell(u, v, 0.5f, 0.56f, 0.2f, 0.23f)) c = Skin;                                                         // cara
            if ((Ell(u, v, 0.5f, 0.7f, 0.215f, 0.12f) && v > 0.66f) || In(u, v, 0.3f, 0.52f, 0.335f, 0.68f) || In(u, v, 0.665f, 0.52f, 0.7f, 0.68f))
                c = Ell(u, v, 0.5f, 0.7f, 0.215f, 0.12f) && Mathf.Abs(u - 0.41f) < 0.008f && v > 0.72f ? Skin * 0.7f : HairDark; // pelo con raya y patillas
            if (In(u, v, 0.38f, 0.635f, 0.47f, 0.65f) || In(u, v, 0.53f, 0.635f, 0.62f, 0.65f)) c = HairDark;           // cejas
            if (Ell(u, v, 0.43f, 0.6f, 0.022f, 0.015f) || Ell(u, v, 0.57f, 0.6f, 0.022f, 0.015f)) c = HairDark;         // ojos
            if (Ell(u, v, 0.5f, 0.53f, 0.045f, 0.042f)) c = new Color(0.86f, 0.42f, 0.38f);                             // nariz
            if ((Ell(u, v, 0.5f, 0.465f, 0.13f, 0.035f) && !(v > 0.475f && Mathf.Abs(u - 0.5f) < 0.03f))
                || Ell(u, v, 0.365f, 0.485f, 0.028f, 0.02f) || Ell(u, v, 0.635f, 0.485f, 0.028f, 0.02f)) c = HairDark;  // bigote de manubrio
            return OldPrint(c, u, v, r, 0.85f, 0.06f);
        }, 141);
        /// Equipo de futbol del barrio: seis de pie y cinco agachados con camiseta celeste; el tio, al medio, con la copa.
        static Texture2D PhotoTeam() => Gen("amb_photo_team", 320, 224, (u, v, r) =>
        {
            Color c = v > 0.5f ? Color.Lerp(new Color(0.6f, 0.64f, 0.66f), new Color(0.78f, 0.8f, 0.8f), (v - 0.5f) * 2f) : new Color(0.3f, 0.44f, 0.24f);
            if (v > 0.5f && v < 0.6f && Mathf.Repeat(u * 40f, 1f) < 0.5f) c *= 0.85f;                                  // tribuna
            var shirt = new Color(0.47f, 0.7f, 0.88f);
            for (int i = 0; i < 6; i++)
            {
                float cx = 0.18f + i * 0.128f;
                if (In(u, v, cx - 0.03f, 0.14f, cx + 0.03f, 0.26f)) c = new Color(0.92f, 0.92f, 0.9f);                  // medias
                if (In(u, v, cx - 0.045f, 0.26f, cx + 0.045f, 0.34f)) c = new Color(0.08f, 0.08f, 0.1f);                // pantalon
                if (In(u, v, cx - 0.048f, 0.34f, cx + 0.048f, 0.6f)) c = shirt;
                if (Ell(u, v, cx, 0.65f, 0.032f, 0.048f)) c = Skin;
                if (Ell(u, v, cx, 0.69f, 0.035f, 0.025f) && v > 0.675f) c = HairDark;
            }
            for (int i = 0; i < 5; i++)
            {
                float cx = 0.24f + i * 0.13f;
                if (In(u, v, cx - 0.055f, 0.08f, cx + 0.055f, 0.33f)) c = shirt;
                if (Ell(u, v, cx, 0.39f, 0.034f, 0.05f)) c = Skin;
                if (Ell(u, v, cx, 0.43f, 0.037f, 0.025f) && v > 0.415f) c = HairDark;
                if (i == 2 && Ell(u, v, cx, 0.37f, 0.032f, 0.012f)) c = HairDark;                                     // bigote
                if (i == 2 && (Ell(u, v, cx, 0.22f, 0.035f, 0.05f) || In(u, v, cx - 0.008f, 0.1f, cx + 0.008f, 0.18f))) c = new Color(0.85f, 0.65f, 0.2f); // copa
            }
            if (Ell(u, v, 0.5f, 0.06f, 0.028f, 0.04f)) c = (Mathf.Repeat(u * 60f, 1f) < 0.3f) ? new Color(0.1f, 0.1f, 0.1f) : new Color(0.95f, 0.95f, 0.95f);
            return OldPrint(c, u, v, r, 0.3f, 0.16f);
        }, 142);
        /// De pesca: el tio con gorro en el bote, sosteniendo un pescado casi tan grande como el.
        static Texture2D PhotoFishing() => Gen("amb_photo_fishing", 256, 192, (u, v, r) =>
        {
            Color c = v > 0.5f ? Color.Lerp(new Color(0.62f, 0.72f, 0.8f), new Color(0.82f, 0.86f, 0.88f), (v - 0.5f) * 2f)
                : new Color(0.25f, 0.4f, 0.45f) * (0.9f + 0.15f * Mathf.Sin(u * 50f + v * 140f));
            if (v < 0.14f) c = new Color(0.45f, 0.3f, 0.18f) * (Mathf.Repeat(v * 40f, 1f) < 0.15f ? 0.7f : 1f);         // borda del bote
            if (In(u, v, 0.27f, 0.1f, 0.43f, 0.48f)) c = new Color(0.55f, 0.5f, 0.3f);                                  // chaleco
            if (Ell(u, v, 0.35f, 0.57f, 0.065f, 0.09f)) c = Skin;
            if (Ell(u, v, 0.35f, 0.645f, 0.085f, 0.035f)) c = new Color(0.6f, 0.55f, 0.35f);                            // gorro
            if (Ell(u, v, 0.35f, 0.545f, 0.045f, 0.014f)) c = HairDark;                                                // bigote
            if (Ell(u, v, 0.62f, 0.36f, 0.21f, 0.075f)) c = Color.Lerp(new Color(0.7f, 0.72f, 0.72f), new Color(0.45f, 0.5f, 0.5f), (v - 0.29f) / 0.15f); // pescado
            if (u > 0.82f && u < 0.9f && Mathf.Abs(v - 0.36f) < (u - 0.82f) * 1.2f) c = new Color(0.5f, 0.52f, 0.52f);   // cola
            if (Ell(u, v, 0.48f, 0.38f, 0.035f, 0.04f) || Ell(u, v, 0.72f, 0.33f, 0.035f, 0.04f)) c = Skin;             // manos
            if (Ell(u, v, 0.46f, 0.38f, 0.012f, 0.012f)) c = HairDark;                                                 // ojo del pescado
            return OldPrint(c, u, v, r, 0.25f, 0.2f);
        }, 143);
        /// El tio en el karaoke, con flash: camisa roja, gorrito de cumpleanos, ojos cerrados y el microfono.
        static Texture2D PhotoKaraoke() => Gen("amb_photo_karaoke", 192, 256, (u, v, r) =>
        {
            Color c = new Color(0.06f, 0.04f, 0.08f);
            if (Ell(u, v, 0.5f, 0.6f, 0.45f, 0.55f)) c = Color.Lerp(c, new Color(0.45f, 0.15f, 0.5f), 0.5f);
            if (Ell(u, v, 0.5f, 0.15f, 0.34f, 0.3f)) c = new Color(0.82f, 0.14f, 0.12f);                                // camisa
            if (Ell(u, v, 0.5f, 0.2f, 0.1f, 0.13f)) c = new Color(0.95f, 0.93f, 0.88f);                                 // pechera
            if (Ell(u, v, 0.32f, 0.56f, 0.045f, 0.07f) || Ell(u, v, 0.68f, 0.56f, 0.045f, 0.07f)) c = new Color(0.8f, 0.8f, 0.8f); // pelo canoso
            if (Ell(u, v, 0.5f, 0.55f, 0.18f, 0.19f)) c = Skin;
            if (v > 0.7f && v < 0.95f && Mathf.Abs(u - 0.5f) < (0.95f - v) * 0.5f) c = Mathf.Repeat(v * 20f, 1f) < 0.5f ? new Color(0.95f, 0.35f, 0.6f) : new Color(1f, 0.85f, 0.3f); // gorrito
            if (In(u, v, 0.4f, 0.6f, 0.46f, 0.61f) || In(u, v, 0.54f, 0.6f, 0.6f, 0.61f)) c = HairDark;                  // ojos cerrados
            if (Ell(u, v, 0.5f, 0.56f, 0.04f, 0.035f)) c = new Color(0.88f, 0.3f, 0.28f);                               // nariz
            if (Ell(u, v, 0.5f, 0.5f, 0.12f, 0.03f)) c = new Color(0.55f, 0.55f, 0.55f);                                // bigote
            if (Ell(u, v, 0.5f, 0.45f, 0.04f, 0.03f)) c = new Color(0.35f, 0.05f, 0.05f);                               // boca cantando
            if (In(u, v, 0.63f, 0.3f, 0.67f, 0.44f)) c = new Color(0.08f, 0.08f, 0.08f);                                // microfono
            if (Ell(u, v, 0.65f, 0.46f, 0.035f, 0.035f)) c = new Color(0.5f, 0.5f, 0.52f);
            if (Ell(u, v, 0.65f, 0.32f, 0.05f, 0.045f)) c = Skin;                                                      // mano
            return OldPrint(c, u, v, r, 0.08f, 0.08f);
        }, 144);
        /// Recorte de diario: titular, foto en trama y columnas de texto, amarillento.
        /// Sesion 25: la calle de noche vista desde adentro por las ventanas del frente, desenfocada por el vidrio. Cielo anil
        /// con el resplandor calido de la ciudad abajo; la cuadra de enfrente con alturas distintas, ventanas encendidas (calidas,
        /// alguna de tele azulada) y persianas de local con un cartel verde; la vereda de enfrente, el cordon y la calle con el
        /// charco de luz de sodio. Ancha: cada ventana muestra su mitad.
        /// smoothstep de shader: 0 antes de a, 1 despues de b (con a > b, al reves). Mathf.SmoothStep es otra cosa: interpola
        /// entre sus dos primeros argumentos.
        static float Ss(float a, float b, float x) { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        static float Hash(int a, int b) { unchecked { uint h = (uint)(a * 374761393 + b * 668265263 + 1013904223); h = (h ^ (h >> 13)) * 1274126177u; return (h ^ (h >> 16)) / 4294967295f; } }
        static Texture2D WindowStreet() => Gen("amb_window_street", 512, 192, (u, v, r) =>
        {
            const float curb = 0.2f, ground = 0.27f;
            var c = Color.Lerp(new Color(0.2f, 0.11f, 0.08f), new Color(0.035f, 0.045f, 0.11f), Ss(0.5f, 1f, v));
            float bx = u * 8f + 0.37f; int bi = Mathf.FloorToInt(bx); float fb = bx - bi;
            float top = 0.66f + 0.28f * Hash(bi, 7);
            if (v >= ground && v < top)
            {
                var wall = Color.Lerp(new Color(0.05f, 0.04f, 0.035f), new Color(0.1f, 0.065f, 0.05f), Hash(bi, 3));
                c = wall * (0.85f + 0.2f * P(u * 30f, v * 24f));
                if (fb < 0.015f || fb > 0.985f) c *= 0.6f;                                        // junta entre edificios
                if (v > top - 0.025f) c *= 1.35f;                                                  // cornisa
                float wx = fb * 3f; int wi = Mathf.FloorToInt(wx); float fx = wx - wi;
                float wy = (v - ground - 0.12f) / 0.12f; int wj = Mathf.FloorToInt(wy); float fy = wy - wj;
                if (wj >= 0 && v < top - 0.05f)
                {
                    float k = Ss(0.14f, 0.26f, fx) * Ss(0.86f, 0.74f, fx) * Ss(0.12f, 0.26f, fy) * Ss(0.88f, 0.74f, fy);
                    float h = Hash(bi * 5 + wi, wj + 11);
                    var lit = h > 0.6f ? new Color(1f, 0.7f, 0.38f) * (0.55f + 0.45f * Hash(wi + 3, bi)) : h > 0.52f ? new Color(0.35f, 0.5f, 0.85f) * 0.55f : new Color(0.025f, 0.03f, 0.045f);
                    if (h > 0.6f && fy > 0.5f && Hash(bi, wj) > 0.5f) lit *= 0.55f;                // cortina a medio correr
                    c = Color.Lerp(c, lit, k);
                }
                if (v < ground + 0.1f)
                {   // planta baja: persiana de local bajada y, en uno de cada tres, cartel verde encendido
                    float sk = Ss(0.06f, 0.1f, fb) * Ss(0.94f, 0.9f, fb);
                    var shutter = new Color(0.12f, 0.12f, 0.12f) * (0.8f + 0.2f * Mathf.Abs(Mathf.Sin(v * 260f)));
                    c = Color.Lerp(c, shutter, sk * Ss(ground + 0.075f, ground + 0.065f, v));
                    if (bi % 3 == 1 && v > ground + 0.075f) c = Color.Lerp(c, new Color(0.15f, 0.75f, 0.55f) * 0.8f, sk);
                }
            }
            else if (v < ground)
            {   // vereda de enfrente, cordon y calle
                c = v > curb ? new Color(0.09f, 0.08f, 0.075f) : new Color(0.035f, 0.032f, 0.032f);
                if (Mathf.Abs(v - curb) < 0.008f) c = new Color(0.16f, 0.14f, 0.12f);
                if (v < curb && Mathf.Abs(v - 0.09f) < 0.006f && (u * 9f) % 1f < 0.5f) c = new Color(0.25f, 0.2f, 0.08f);   // linea amarilla
                float du = u - 0.62f, dv = v - 0.08f;
                c += new Color(0.6f, 0.32f, 0.1f) * (0.5f * Mathf.Exp(-(du * du / 0.03f + dv * dv / 0.012f)));            // charco de sodio
            }
            float hu = u - 0.62f, hv = v - 0.55f;
            c += new Color(0.25f, 0.13f, 0.04f) * (0.35f * Mathf.Exp(-(hu * hu / 0.02f + hv * hv / 0.08f)));             // halo del farol
            c *= 0.95f + 0.1f * (float)r.NextDouble();
            return c;
        }, 161);
        static Texture2D PhotoClipping() => Gen("amb_photo_clipping", 192, 256, (u, v, r) =>
        {
            Color c = new Color(0.88f, 0.85f, 0.76f), ink = new Color(0.2f, 0.19f, 0.18f);
            if (In(u, v, 0.08f, 0.88f, 0.92f, 0.94f)) c = ink;                                                         // nombre del diario
            if (In(u, v, 0.08f, 0.77f, 0.92f, 0.84f) && Mathf.Sin(u * 34f) > -0.75f) c = ink;                           // titular
            if (In(u, v, 0.1f, 0.42f, 0.6f, 0.72f))
            {   // foto en trama: el tio con el microfono
                bool fig = Ell(u, v, 0.35f, 0.62f, 0.07f, 0.07f) || Ell(u, v, 0.35f, 0.47f, 0.14f, 0.1f);
                float dots = Mathf.Sin(u * 160f) * Mathf.Sin(v * 160f);
                c = dots > (fig ? -0.6f : 0.4f) ? new Color(0.35f, 0.34f, 0.33f) : new Color(0.8f, 0.78f, 0.7f);
            }
            bool col = (In(u, v, 0.08f, 0.08f, 0.48f, 0.39f) || In(u, v, 0.52f, 0.08f, 0.92f, 0.39f) || In(u, v, 0.64f, 0.42f, 0.92f, 0.72f));
            if (col && Mathf.Repeat(v * 44f, 1f) < 0.42f && Mathf.Sin(u * 90f + Mathf.Floor(v * 44f)) > -0.9f) c = Color.Lerp(c, ink, 0.6f);
            return Aged(c, u, v, r);
        }, 145);
        /// Sesion 25: espiga de tweed (diagonales que cambian de sentido en cada franja) con motas de lana; se tine con el color.
        static Texture2D Tweed() => Gen("amb_tweed", 64, 64, (u, v, r) =>
        {
            float band = Mathf.Floor(u * 8f), dir = band % 2f == 0f ? 1f : -1f;
            float t = Mathf.Repeat(v * 16f + dir * Mathf.Repeat(u * 8f, 1f) * 2f, 1f);
            float g = (t < 0.5f ? 0.9f : 0.74f) + ((float)r.NextDouble() - 0.5f) * 0.16f + (P(u * 9f, v * 9f) - 0.5f) * 0.12f;
            return new Color(g, g * 0.98f, g * 0.95f);
        }, 131, true);
        /// Bufanda tejida: franjas bordo, crema y mostaza a lo largo, con el punto del tejido marcado.
        static Texture2D ScarfStripes() => Gen("amb_scarf", 32, 64, (u, v, r) =>
        {
            Color c = v < 0.42f ? new Color(0.55f, 0.08f, 0.09f) : v < 0.5f ? new Color(0.9f, 0.84f, 0.7f)
                : v < 0.62f ? new Color(0.85f, 0.6f, 0.15f) : v < 0.7f ? new Color(0.9f, 0.84f, 0.7f) : new Color(0.55f, 0.08f, 0.09f);
            float knit = 0.88f + 0.12f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 8f + Mathf.Floor(v * 32f) * 1.3f)) + ((float)r.NextDouble() - 0.5f) * 0.06f;
            return c * knit;
        }, 132, true);
        static Texture2D Bark() => Gen("amb_bark", 32, 64, (u, v, r) =>
        {   // platano de vereda: corteza moteada clara y oscura
            float n = P(u * 6f, v * 3f); float g = n > 0.55f ? 0.55f : 0.34f;
            return new Color(g, g * 0.95f, g * 0.8f) * (0.85f + 0.15f * (float)r.NextDouble());
        }, 109, true);
        static Texture2D SoftDot() => Gen("amb_soft_dot", 32, 32, (u, v, r) =>
        {
            float dx = u - 0.5f, dy = v - 0.5f, d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
            float a = Mathf.Clamp01(1f - d); a = a * a;
            return new Color(1f, 1f, 1f, a);
        }, 110, false, true);
        static Texture2D Grime() => Gen("amb_grime", 64, 64, (u, v, r) =>
        {   // marcas de agua y mugre para la fachada debajo de las ventanas
            float n = P(u * 6f, v * 2f) * 0.6f + P(u * 25f, v * 25f) * 0.4f;
            float streak = Mathf.Pow(Mathf.Clamp01(1f - v), 2f) * P(u * 14f, 1.3f);
            float g = 0.72f + 0.28f * n - 0.25f * streak;
            return new Color(g, g * 0.97f, g * 0.93f);
        }, 111, true);

        // =====================================================================================================  mallas
        static Mesh SaveMesh(Mesh m, string name)
        {
            string p = $"{MeshDir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(p);
            m.name = name; m.RecalculateBounds();
            if (existing) { EditorUtility.CopySerialized(m, existing); EditorUtility.SetDirty(existing); Object.DestroyImmediate(m); return existing; }
            AssetDatabase.CreateAsset(m, p); return m;
        }
        /// Sesion 25: malla de revolucion. El perfil (radio, altura) va del eje abajo hacia afuera, sube por la pared, pasa el
        /// borde y baja por adentro hasta el eje: asi cada cara mira hacia donde se la ve (afuera la pared, arriba el fondo de
        /// adentro). Un punto repetido en el perfil deja una arista viva (el tramo entre los dos es de area cero y no suaviza).
        internal static Mesh Lathe(string name, Vector2[] prof, int seg = 28)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); int rows = prof.Length;
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg, c = Mathf.Cos(a), sn = Mathf.Sin(a);
                for (int j = 0; j < rows; j++) { v.Add(new Vector3(prof[j].x * c, prof[j].y, prof[j].x * sn)); uv.Add(new Vector2(i / (float)seg, j / (rows - 1f))); }
                if (i < seg) for (int j = 0; j < rows - 1; j++) { int k = i * rows + j, k2 = k + rows; tri.AddRange(new[] { k, k + 1, k2, k + 1, k2 + 1, k2 }); }
            }
            var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateNormals();
            var nr = m.normals; for (int j = 0; j < rows; j++) { int a0 = j, b0 = seg * rows + j; nr[a0] = nr[b0] = (nr[a0] + nr[b0]).normalized; } // costura
            m.normals = nr; return SaveMesh(m, name);
        }
        /// Sesion 25: perfiles de la botella de mesa (0,33 m, con hombro, cuello y pico) y del vaso de plastico rojo de fiesta
        /// (0,11 m, conico, pared fina con labio y fondo), para Lathe.
        static readonly Vector2[] BottleProfile = { new Vector2(0f, 0f), new Vector2(0.034f, 0f), new Vector2(0.034f, 0f), new Vector2(0.036f, 0.006f), new Vector2(0.036f, 0.2f), new Vector2(0.034f, 0.218f), new Vector2(0.024f, 0.245f), new Vector2(0.015f, 0.268f), new Vector2(0.013f, 0.31f), new Vector2(0.0155f, 0.314f), new Vector2(0.0155f, 0.325f), new Vector2(0.0155f, 0.325f), new Vector2(0.011f, 0.328f), new Vector2(0f, 0.328f) };
        static readonly Vector2[] CupProfile = { new Vector2(0f, 0f), new Vector2(0.03f, 0f), new Vector2(0.03f, 0f), new Vector2(0.044f, 0.106f), new Vector2(0.047f, 0.108f), new Vector2(0.046f, 0.112f), new Vector2(0.0425f, 0.11f), new Vector2(0.0285f, 0.006f), new Vector2(0f, 0.006f) };
        /// Sesion 25: malla de revolucion acostada de costado sobre una superficie (altura surface), centrada en x-z donde estaba
        /// el cilindro de antes. El eje va del fondo a la boca o el pico. Si es conica (radio rBase en el fondo y rTop en la
        /// boca) se inclina el medio angulo del cono: apoya a lo largo de una generatriz, sin hundirse ni quedar en el aire.
        static void Lying(string n, Transform parent, Mesh mesh, Material m, Vector3 center, float surface, float yaw, float length, float rBase, float rTop)
        {
            float a = Mathf.Atan2(rTop - rBase, length);
            var q = Quaternion.Euler(0f, yaw, 90f - a * Mathf.Rad2Deg); var axis = q * Vector3.up;
            var at = center - axis * (length * 0.5f); at.y = surface + rBase * Mathf.Cos(a);
            MeshObj(n, parent, mesh, m, at, q, Vector3.one, true);
        }
        /// Sesion 25: un monton de manies pelados dentro del cuenco (elipsoides chicos con giro y tamano al azar). Origen en la
        /// base del cuenco; cada mani queda adentro de la pared interior a su altura.
        static Mesh PeanutHeap(string name, int count, int seed)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>(); var rnd = new System.Random(seed);
            float F() => (float)rnd.NextDouble();
            const int U = 8, W = 5;
            for (int k = 0; k < count; k++)
            {
                float r = Mathf.Sqrt(F()) * 0.064f, a = F() * 6.283f, y = 0.02f + 0.03f * (1f - (r / 0.07f) * (r / 0.07f)) + (F() - 0.5f) * 0.006f;
                r = Mathf.Min(r, 0.03f + (y - 0.012f) * (0.049f / 0.038f) - 0.009f); // pared interior: r 0,03 a y 0,012 hasta 0,079 a y 0,05
                var c = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                var q = Quaternion.Euler((F() - 0.5f) * 50f, F() * 360f, (F() - 0.5f) * 30f);
                var ax = new Vector3(0.0085f, 0.0058f, 0.0062f) * (0.85f + 0.3f * F());
                int b = v.Count;
                for (int i = 0; i <= U; i++)
                    for (int j = 0; j <= W; j++)
                    {
                        float th = i * Mathf.PI * 2f / U, ph = j * Mathf.PI / W - Mathf.PI * 0.5f;
                        var d = new Vector3(Mathf.Cos(ph) * Mathf.Cos(th), Mathf.Sin(ph), Mathf.Cos(ph) * Mathf.Sin(th));
                        v.Add(c + q * Vector3.Scale(d, ax)); n.Add((q * new Vector3(d.x / ax.x, d.y / ax.y, d.z / ax.z)).normalized);
                        if (i < U && j < W) { int p0 = b + i * (W + 1) + j, p1 = p0 + W + 1; tri.AddRange(new[] { p0, p0 + 1, p1, p0 + 1, p1 + 1, p1 }); } // cara hacia afuera
                    }
            }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tri, 0); return SaveMesh(m, name);
        }
        /// Cono abierto con la punta en el origen y la base en y = -1, radio 1; uv.y = 0 en la punta y 1 en la base.
        static Mesh OpenCone(int seg = 24)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var nrm = (d + Vector3.up).normalized;
                v.Add(Vector3.zero); n.Add(nrm); uv.Add(new Vector2(i / (float)seg, 0f));
                v.Add(d + Vector3.down); n.Add(nrm); uv.Add(new Vector2(i / (float)seg, 1f));
                if (i < seg) { int k = i * 2; tri.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
            }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0); return SaveMesh(m, "haze_cone");
        }
        /// Cono cerrado (gorrito de cumpleanos): base en y = 0, punta en y = 1, radio 0,5.
        static Mesh Hat(int seg = 20)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg; var d = new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f);
                var nrm = (new Vector3(d.x, 0.25f, d.z)).normalized;
                v.Add(d); n.Add(nrm); uv.Add(new Vector2(i / (float)seg * 3f, 0f));
                v.Add(Vector3.up); n.Add(nrm); uv.Add(new Vector2(i / (float)seg * 3f, 1f));
                if (i < seg) { int k = i * 2; tri.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); }
            }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0); return SaveMesh(m, "party_hat");
        }
        /// Tubo a lo largo de una polilinea (serpentinas, hilos, cables). Radio constante.
        static Mesh Tube(string name, IList<Vector3> pts, float radius, int sides = 6, float radiusEnd = -1f)
        {
            if (radiusEnd < 0f) radiusEnd = radius;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            Vector3 prevSide = Vector3.right;
            for (int i = 0; i < pts.Count; i++)
            {
                var t = (i < pts.Count - 1 ? pts[i + 1] - pts[i] : pts[i] - pts[i - 1]).normalized;
                var side = Vector3.Cross(t, Vector3.Cross(prevSide, t)).normalized; if (side.sqrMagnitude < 0.5f) side = Vector3.Cross(t, Vector3.up).normalized;
                if (side.sqrMagnitude < 0.5f) side = Vector3.right;
                prevSide = side; var up = Vector3.Cross(t, side);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides; var d = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    v.Add(pts[i] + d * Mathf.Lerp(radius, radiusEnd, i / (float)(pts.Count - 1))); n.Add(d); uv.Add(new Vector2(s / (float)sides, i / (float)(pts.Count - 1)));
                }
                if (i < pts.Count - 1)
                    for (int s = 0; s < sides; s++)
                    {
                        int a0 = i * (sides + 1) + s, b0 = a0 + sides + 1;
                        tri.AddRange(new[] { a0, b0, a0 + 1, a0 + 1, b0, b0 + 1 });
                    }
            }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0); return SaveMesh(m, name);
        }
        /// Sesion 25: prenda colgada de un gancho (sobretodo, piloto, bufanda). Secciones de superelipse que bajan desde el
        /// cuello: origen en el gancho, cuelga hacia -y, ancho en x, espesor en z (+z es el frente). rings: (y, medio ancho,
        /// medio espesor, corrimiento en z; el cuello va hacia atras, contra el gancho). crease hunde la abertura del frente.
        /// caps cierra el ruedo y el cuello. folds: pliegues verticales de la tela que caen desde los hombros y se abren hacia
        /// el ruedo (amplitud relativa al radio en el ruedo); el ruedo ondula con ellos.
        static Mesh Garment(string name, IList<(float y, float hw, float hd, float zc)> rings, float crease = 0f, bool caps = true, int seg = 32, int folds = 0, float foldAmp = 0f)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            float len = 0f;
            for (int i = 0; i < rings.Count; i++)
            {
                var (y, hw, hd, zc) = rings[i]; if (i > 0) len += Mathf.Abs(y - rings[i - 1].y);
                float t = Mathf.InverseLerp(rings[0].y, rings[rings.Count - 1].y, y), amp = foldAmp * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 1f, t));
                for (int k = 0; k <= seg; k++)
                {
                    float a = k * Mathf.PI * 2f / seg, c = Mathf.Cos(a), sn = Mathf.Sin(a);
                    float px = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2f / 2.6f), pz = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 2f / 2.6f);
                    float dip = i > 1 ? crease * Mathf.Exp(-px * px * 60f) * Mathf.Max(0f, pz) : 0f;
                    float fold = 1f + amp * (Mathf.Sin(a * folds + 0.7f) * 0.7f + Mathf.Sin(a * (folds + 3) + 2.1f) * 0.3f);
                    float hem = i == rings.Count - 1 ? amp * 0.25f * Mathf.Sin(a * folds + 0.7f) : 0f;
                    v.Add(new Vector3(px * hw * fold, y + hem, zc + pz * hd * fold - dip)); uv.Add(new Vector2(k / (float)seg * 2f, len * 2f));
                }
            }
            for (int i = 0; i < rings.Count - 1; i++)
                for (int k = 0; k < seg; k++) { int a0 = i * (seg + 1) + k, b0 = a0 + seg + 1; tri.AddRange(new[] { a0, a0 + 1, b0, a0 + 1, b0 + 1, b0 }); }
            // orientacion: la primera cara del costado (+x) debe mirar hacia afuera
            var f = Vector3.Cross(v[1] - v[0], v[seg + 1] - v[0]);
            bool flip = f.x < 0f;
            if (caps)
                foreach (int ring in new[] { 0, rings.Count - 1 })
                {
                    int b = v.Count; var (y, _, _, zc) = rings[ring]; v.Add(new Vector3(0f, y, zc)); uv.Add(new Vector2(0.5f, 0.5f));
                    for (int k = 0; k <= seg; k++) { v.Add(v[ring * (seg + 1) + k]); uv.Add(uv[ring * (seg + 1) + k]); }
                    bool up = ring == 0;
                    for (int k = 0; k < seg; k++) tri.AddRange(up ? new[] { b, b + 1 + k + 1, b + 1 + k } : new[] { b, b + 1 + k, b + 1 + k + 1 });
                }
            if (flip) for (int i = 0; i < tri.Count; i += 3) (tri[i + 1], tri[i + 2]) = (tri[i + 2], tri[i + 1]);
            var m = new Mesh(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateNormals();
            // costura: los dos vertices repetidos de cada anillo comparten normal (sin raya de luz en el costado)
            var n = new List<Vector3>(); m.GetNormals(n);
            for (int i = 0; i < rings.Count; i++) { int a0 = i * (seg + 1), a1 = a0 + seg; var avg = (n[a0] + n[a1]).normalized; n[a0] = avg; n[a1] = avg; }
            m.SetNormals(n); m.RecalculateTangents(); return SaveMesh(m, name);
        }
        /// Muchos cuadraditos planos (papel picado): una malla por color para no multiplicar los dibujos.
        static Mesh Flakes(string name, IList<(Vector3 p, float yaw, float size)> flakes)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>();
            foreach (var f in flakes)
            {
                var q = Quaternion.Euler(0f, f.yaw, 0f); float h = f.size * 0.5f; int b = v.Count;
                v.Add(f.p + q * new Vector3(-h, 0, -h * 0.6f)); v.Add(f.p + q * new Vector3(h, 0, -h * 0.6f));
                v.Add(f.p + q * new Vector3(h, 0, h * 0.6f)); v.Add(f.p + q * new Vector3(-h, 0, h * 0.6f));
                for (int i = 0; i < 4; i++) n.Add(Vector3.up);
                tri.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }
            var m = new Mesh(); m.indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tri, 0); return SaveMesh(m, name);
        }
        /// Banderines triangulares colgados de una curva (doble cara); una malla por color.
        static Mesh Pennants(string name, IList<(Vector3 a, Vector3 b)> spans)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tri = new List<int>();
            foreach (var (a, b) in spans)
            {
                var tip = (a + b) * 0.5f + Vector3.down * Vector3.Distance(a, b) * 1.25f;
                var nrm = Vector3.Cross(b - a, tip - a).normalized; int k = v.Count;
                v.Add(a); v.Add(b); v.Add(tip); n.Add(nrm); n.Add(nrm); n.Add(nrm);
                v.Add(a); v.Add(b); v.Add(tip); n.Add(-nrm); n.Add(-nrm); n.Add(-nrm);
                tri.AddRange(new[] { k, k + 1, k + 2, k + 3, k + 5, k + 4 });
            }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetTriangles(tri, 0); return SaveMesh(m, name);
        }

        // =====================================================================================================  piezas
        static GameObject V(PrimitiveType p, string n, Transform parent, Vector3 pos, Vector3 scale, Material m, Quaternion? rot = null)
        {
            var g = GameObject.CreatePrimitive(p); g.name = n; g.transform.SetParent(parent ? parent : root, true);
            g.transform.position = pos; g.transform.rotation = rot ?? Quaternion.identity; g.transform.localScale = scale;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = m;
            if (m && (m.IsKeywordEnabled("_EMISSION") || scale.x < 0.03f || scale.y < 0.03f || scale.z < 0.03f)) r.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }
        static GameObject B(string n, Transform parent, Vector3 pos, Vector3 size, Material m, Quaternion? rot = null) => V(PrimitiveType.Cube, n, parent, pos, size, m, rot);
        static GameObject Cyl(string n, Transform parent, Vector3 pos, float radius, float height, Material m, Quaternion? rot = null)
            => V(PrimitiveType.Cylinder, n, parent, pos, new Vector3(radius * 2f, height * 0.5f, radius * 2f), m, rot);
        static GameObject Ball(string n, Transform parent, Vector3 pos, Vector3 size, Material m, Quaternion? rot = null) => V(PrimitiveType.Sphere, n, parent, pos, size, m, rot);
        internal static GameObject MeshObj(string n, Transform parent, Mesh mesh, Material m, Vector3 pos, Quaternion rot, Vector3 scale, bool shadows = false)
        {
            var g = new GameObject(n); g.transform.SetParent(parent ? parent : root, false);
            g.transform.SetPositionAndRotation(pos, rot); g.transform.localScale = scale;
            g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return g;
        }
        static Transform Group(string n, Transform parent = null) { var g = new GameObject(n).transform; g.SetParent(parent ? parent : root, false); return g; }
        /// Colision estatica en caja para muebles apoyados contra un muro (no se atraviesan).
        static void Solid(Transform t, Vector3 center, Vector3 size, Quaternion? rot = null)
        {
            var g = new GameObject(t.name + "_Collision"); g.transform.SetParent(t, false); g.transform.SetPositionAndRotation(center, rot ?? Quaternion.identity);
            var bc = g.AddComponent<BoxCollider>(); bc.size = size;
        }
        static Light L(string n, Transform parent, LightType type, Vector3 pos, Color c, float intensity, float range, Vector3? look = null, float angle = 90f)
        {
            var go = new GameObject(n); go.transform.SetParent(parent, false); go.transform.position = pos;
            if (look.HasValue) go.transform.rotation = Quaternion.LookRotation(look.Value - pos);
            var l = go.AddComponent<Light>(); l.type = type; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            if (type == LightType.Spot) { l.spotAngle = angle; l.innerSpotAngle = angle * 0.5f; }
            return l;
        }
        internal static TextMesh Text(string n, Transform parent, string text, Vector3 pos, Quaternion rot, Color c, float size, Material m, bool bold = true, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject(n); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(pos, rot);
            var tm = go.AddComponent<TextMesh>(); tm.text = text; tm.color = c; tm.anchor = anchor;
            tm.alignment = anchor == TextAnchor.MiddleLeft || anchor == TextAnchor.UpperLeft ? TextAlignment.Left : TextAlignment.Center;
            tm.fontSize = 96; tm.characterSize = size; tm.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            var skin = UiSkin.Load(); var font = skin ? (bold ? skin.fontBold : (skin.font ? skin.font : skin.fontBold)) : null;
            if (font) { tm.font = font; go.GetComponent<MeshRenderer>().sharedMaterial = m ? m : PaintedText("Text_" + n, font, 1f); go.AddComponent<WorldTextFont>(); }
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return tm;
        }
        static Vector3 RandomIn(System.Random r)
        {
            Vector3 v; do v = new Vector3((float)r.NextDouble() * 2f - 1f, (float)r.NextDouble() * 2f - 1f, (float)r.NextDouble() * 2f - 1f); while (v.sqrMagnitude > 1f);
            return v;
        }
        internal static Font FontBold() { var s = UiSkin.Load(); return s ? s.fontBold : null; }
        static Font FontRegular() { var s = UiSkin.Load(); return s ? (s.font ? s.font : s.fontBold) : null; }
        static AmbientMotion Motion(GameObject g, AmbientMotion.Kind k, float amount, float speed = 1f, Light l = null, Renderer r = null)
        {
            var a = g.AddComponent<AmbientMotion>(); a.kind = k; a.amount = amount; a.speed = speed; a.linkedLight = l; a.linkedRenderer = r; return a;
        }

        static readonly Color Tungsten = new Color(1f, 0.72f, 0.42f), Sodium = new Color(1f, 0.62f, 0.28f);
        static Material wood, darkWood, chrome, blackPlastic;

        // =====================================================================================================  ventanas
        /// Dos ventanas en el muro del frente, una a cada lado de la puerta. Adentro: vidrio de noche y persianas a medio bajar.
        /// Afuera: vidrio con la luz calida del salon, persianas a contraluz, toldo a rayas y alfeizar. En la izquierda, el neon
        /// ABIERTO que falla. El muro sigue entero (las ventanas son superficies sobre sus caras).
        static void Windows(float hx, float doorZ, float doorX)
        {
            var g = Group("Windows");
            darkWood = Mat("Wood_Dark", new Color(0.17f, 0.09f, 0.05f), 0.35f);
            var frame = Mat("Window_Frame", new Color(0.14f, 0.09f, 0.06f), 0.4f);
            // sesion 25: el vidrio de adentro muestra la calle (antes, un azul liso); cada ventana, su mitad de la vista
            var street = WindowStreet();
            Material NightGlass(string n, float offset)
            {
                var m = Glow(n, Color.white, 0.55f, street); m.SetFloat("_Smoothness", 0.95f);
                m.mainTextureScale = new Vector2(0.5f, 1f); m.mainTextureOffset = new Vector2(offset, 0f); EditorUtility.SetDirty(m); return m;
            }
            var warmGlass = Glow("Window_Warm_Inside", new Color(1f, 0.7f, 0.4f), 1.1f);
            var slat = Mat("Blind_Slat", new Color(0.72f, 0.66f, 0.55f), 0.3f);
            var slatOut = Mat("Blind_Slat_Backlit", new Color(0.09f, 0.06f, 0.05f), 0.2f);
            var awning = Mat("Awning", Color.white, 0.15f, 0f, Stripes("amb_awning", new Color(0.62f, 0.1f, 0.1f), new Color(0.9f, 0.85f, 0.75f), 6), new Vector2(1f, 1f));
            var sill = Mat("Sill_Stone", new Color(0.55f, 0.52f, 0.48f), 0.2f);
            float inner = doorZ + 0.1f, outer = doorZ - 0.1f;
            const float W = 1.5f, H = 1.1f, Y = 1.65f;
            foreach (var x in new[] { doorX - 4.8f, doorX + 4.8f })
            {
                var w = Group(x < doorX ? "Window_L" : "Window_R", g);
                // ---- adentro (mira a +z)
                B("Glass_In", w, new Vector3(x, Y, inner + 0.004f), new Vector3(W, H, 0.006f), x < doorX ? NightGlass("Window_Night_L", 0.5f) : NightGlass("Window_Night_R", 0f));
                foreach (var s in new[] { -1f, 1f })
                {
                    B("Frame_In_Side", w, new Vector3(x + s * (W * 0.5f + 0.04f), Y, inner + 0.025f), new Vector3(0.08f, H + 0.16f, 0.05f), frame);
                    B("Frame_In_Bar", w, new Vector3(x, Y + s * (H * 0.5f + 0.04f), inner + 0.025f), new Vector3(W + 0.16f, 0.08f, 0.05f), frame);
                }
                B("Mullion_In", w, new Vector3(x, Y, inner + 0.015f), new Vector3(0.04f, H, 0.03f), frame);
                B("Sill_In", w, new Vector3(x, Y - H * 0.5f - 0.1f, inner + 0.07f), new Vector3(W + 0.3f, 0.04f, 0.14f), darkWood);
                // persianas: la mitad de arriba bajada, tablillas inclinadas
                B("Blind_Box", w, new Vector3(x, Y + H * 0.5f - 0.03f, inner + 0.08f), new Vector3(W + 0.06f, 0.07f, 0.07f), slat);
                for (int i = 0; i < 9; i++)
                    B("Blind_Slat", w, new Vector3(x, Y + H * 0.5f - 0.09f - i * 0.055f, inner + 0.08f), new Vector3(W, 0.008f, 0.05f), slat, Quaternion.Euler(35f, 0f, 0f));
                B("Blind_Rail", w, new Vector3(x, Y + H * 0.5f - 0.09f - 9 * 0.055f, inner + 0.08f), new Vector3(W + 0.02f, 0.02f, 0.03f), slat);
                // ---- afuera (mira a -z)
                B("Glass_Out", w, new Vector3(x, Y, outer - 0.004f), new Vector3(W, H, 0.006f), warmGlass);
                for (int i = 0; i < 9; i++)
                    B("Blind_Backlit", w, new Vector3(x, Y + H * 0.5f - 0.09f - i * 0.055f, outer - 0.009f), new Vector3(W, 0.022f, 0.004f), slatOut);
                foreach (var s in new[] { -1f, 1f })
                {
                    B("Frame_Out_Side", w, new Vector3(x + s * (W * 0.5f + 0.05f), Y, outer - 0.03f), new Vector3(0.1f, H + 0.2f, 0.06f), frame);
                    B("Frame_Out_Bar", w, new Vector3(x, Y + s * (H * 0.5f + 0.05f), outer - 0.03f), new Vector3(W + 0.2f, 0.1f, 0.06f), frame);
                }
                B("Mullion_Out", w, new Vector3(x, Y, outer - 0.02f), new Vector3(0.05f, H, 0.03f), frame);
                B("Sill_Out", w, new Vector3(x, Y - H * 0.5f - 0.12f, outer - 0.09f), new Vector3(W + 0.34f, 0.06f, 0.18f), sill);
                // toldo a rayas con faldon
                var aw = B("Awning", w, new Vector3(x, Y + H * 0.5f + 0.4f, outer - 0.36f), new Vector3(W + 0.4f, 0.03f, 0.8f), awning, Quaternion.Euler(-28f, 0f, 0f));
                B("Awning_Valance", w, new Vector3(x, Y + H * 0.5f + 0.13f, outer - 0.71f), new Vector3(W + 0.4f, 0.16f, 0.02f), awning);
                foreach (var s in new[] { -1f, 1f })
                    B("Awning_Arm", w, new Vector3(x + s * (W * 0.5f + 0.15f), Y + H * 0.5f + 0.32f, outer - 0.38f), new Vector3(0.02f, 0.02f, 0.78f), Mat("Iron_Dark", new Color(0.08f, 0.08f, 0.09f), 0.4f, 0.6f), Quaternion.Euler(-28f, 0f, 0f));
                // luz que sale por la ventana a la vereda
                L("Window_Spill", w, LightType.Spot, new Vector3(x, Y + 0.2f, outer - 0.15f), new Color(1f, 0.72f, 0.45f), 1.4f, 5f, new Vector3(x, 0f, outer - 2.6f), 95f);
                if (x < doorX)
                {   // neon ABIERTO con una letra que falla (son las cuatro de la manana)
                    var neonRed = Glow("Neon_Red", new Color(1f, 0.15f, 0.12f), 2f); // sesion 25: con 5 salia blanco
                    var box = B("Open_Neon_Frame", w, new Vector3(x, Y + 0.05f, outer - 0.03f), new Vector3(0.95f, 0.3f, 0.01f), Mat("Neon_Backing", new Color(0.03f, 0.02f, 0.02f), 0.5f));
                    var t = Text("Open_Neon", w, "ABIERTO", new Vector3(x, Y + 0.05f, outer - 0.04f), Quaternion.identity, new Color(1f, 0.3f, 0.25f), 0.016f, null);
                    t.GetComponent<MeshRenderer>().sharedMaterial = PaintedText("Neon_Text_Red", FontBold(), 2.6f);
                    var tube = B("Open_Neon_Tube", w, new Vector3(x, Y + 0.18f, outer - 0.04f), new Vector3(0.85f, 0.015f, 0.015f), neonRed);
                    var glow = L("Open_Neon_Glow", w, LightType.Point, new Vector3(x, Y, outer - 0.5f), new Color(1f, 0.2f, 0.15f), 0.9f, 2.6f);
                    Motion(tube, AmbientMotion.Kind.Flicker, 0.08f, 1f, glow, tube.GetComponent<Renderer>());
                    Motion(t.gameObject, AmbientMotion.Kind.Flicker, 0.15f, 1f, null, null);
                }
            }
        }

        // =====================================================================================================  muebles
        static void Furniture(float hx, float backZ, float doorZ)
        {
            var g = Group("Furniture");
            wood = Mat("Wood_Bentwood", new Color(0.3f, 0.16f, 0.08f), 0.45f);
            chrome = Mat("Chrome", new Color(0.8f, 0.8f, 0.82f), 0.85f, 1f);
            blackPlastic = Mat("Black_Plastic", new Color(0.04f, 0.04f, 0.045f), 0.55f);
            // ---- sillas de bar (madera curvada) junto a las cabeceras de las mesas, fuera de los pasos
            void Chair(Vector3 seat, float yaw, bool fallen = false)
            {
                var c = Group("Chair", g); c.position = seat; c.rotation = Quaternion.Euler(0f, yaw, 0f);
                var t = c;
                Vector3 P(float x, float y, float z) => t.TransformPoint(new Vector3(x, y, z));
                var rot = t.rotation;
                B("Seat", t, P(0, 0.45f, 0), new Vector3(0.42f, 0.04f, 0.42f), wood, rot);
                foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                        Cyl("Leg", t, P(sx * 0.18f, 0.225f, sz * 0.18f), 0.018f, 0.45f, wood, rot);
                Cyl("Ring", t, P(0, 0.18f, 0), 0.2f, 0.015f, wood, rot);
                foreach (var sx in new[] { -1f, 1f }) Cyl("Back_Post", t, P(sx * 0.18f, 0.68f, -0.19f), 0.016f, 0.46f, wood, rot * Quaternion.Euler(-6f, 0f, 0f));
                B("Back_Rail", t, P(0, 0.88f, -0.21f), new Vector3(0.42f, 0.07f, 0.03f), wood, rot * Quaternion.Euler(-6f, 0f, 0f));
                B("Back_Mid", t, P(0, 0.7f, -0.2f), new Vector3(0.38f, 0.03f, 0.02f), wood, rot * Quaternion.Euler(-6f, 0f, 0f));
                if (fallen) { c.position = seat + Vector3.up * 0.21f; c.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-90f, 0f, 0f); }
            }
            Chair(new Vector3(-5.45f, 0f, 2.6f), 90f); Chair(new Vector3(-3.55f, 0f, 2.6f), -90f);
            Chair(new Vector3(-7.75f, 0f, 4.4f), 90f); Chair(new Vector3(-5.85f, 0f, 4.4f), -90f);
            Chair(new Vector3(6.65f, 0f, 4.2f), 90f); Chair(new Vector3(8.5f, 0f, 4.2f), -90f);
            Chair(new Vector3(-5.15f, 0f, 6.2f), 90f);
            Chair(new Vector3(-5.3f, 0f, 7.05f), 200f, true); // una tirada frente a la tarima (fin de fiesta)

            // ---- rockola contra el muro del fondo, entre la tarima y la barra
            {
                var j = Group("Jukebox", g); float x = -2.6f, z = backZ - 0.3f, front = backZ - 0.56f;
                var cab = Mat("Jukebox_Wood", new Color(0.28f, 0.1f, 0.05f), 0.65f);
                var glowA = Glow("Jukebox_Amber", new Color(1f, 0.6f, 0.2f), 1.5f); // sesion 25: con 3,2 era un bloque plano
                var glowP = Glow("Jukebox_Pink", new Color(1f, 0.25f, 0.6f), 1.5f);
                var grille = Mat("Jukebox_Grille", new Color(0.06f, 0.04f, 0.03f), 0.3f);
                var window = Glow("Jukebox_Window", new Color(0.25f, 0.45f, 0.6f), 0.22f); window.SetFloat("_Smoothness", 0.95f);
                B("Cabinet", j, new Vector3(x, 0.6f, z), new Vector3(0.9f, 1.2f, 0.52f), cab);
                Cyl("Dome", j, new Vector3(x, 1.2f, z), 0.45f, 0.52f, cab, Quaternion.Euler(90f, 0f, 0f));
                var halo = Cyl("Dome_Glow", j, new Vector3(x, 1.2f, z + 0.02f), 0.475f, 0.44f, glowP, Quaternion.Euler(90f, 0f, 0f));
                foreach (var s in new[] { -1f, 1f })
                {
                    B("Tube_Low", j, new Vector3(x + s * 0.4f, 0.55f, front - 0.01f), new Vector3(0.07f, 0.7f, 0.04f), glowA);
                    B("Tube_High", j, new Vector3(x + s * 0.4f, 1.08f, front - 0.01f), new Vector3(0.07f, 0.36f, 0.04f), glowP);
                }
                B("Window", j, new Vector3(x, 1.28f, front - 0.01f), new Vector3(0.56f, 0.3f, 0.02f), window);
                Cyl("Record", j, new Vector3(x, 1.26f, front - 0.025f), 0.11f, 0.01f, blackPlastic, Quaternion.Euler(90f, 0f, 0f));
                B("Selector", j, new Vector3(x, 0.98f, front - 0.04f), new Vector3(0.62f, 0.1f, 0.08f), chrome);
                for (int i = 0; i < 6; i++)
                    B("Button", j, new Vector3(x - 0.25f + i * 0.1f, 0.98f, front - 0.085f), new Vector3(0.05f, 0.04f, 0.02f), i % 2 == 0 ? glowA : Mat("Button_Cream", new Color(0.9f, 0.85f, 0.7f), 0.6f));
                B("Grille", j, new Vector3(x, 0.48f, front - 0.01f), new Vector3(0.62f, 0.5f, 0.02f), grille);
                for (int i = 0; i < 6; i++) B("Grille_Bar", j, new Vector3(x, 0.28f + i * 0.08f, front - 0.025f), new Vector3(0.62f, 0.015f, 0.015f), chrome);
                B("Plinth", j, new Vector3(x, 0.04f, z), new Vector3(0.94f, 0.08f, 0.56f), chrome);
                var jl = L("Jukebox_Light", j, LightType.Point, new Vector3(x, 1.0f, front - 0.6f), new Color(1f, 0.45f, 0.45f), 0.9f, 2.8f);
                Motion(halo, AmbientMotion.Kind.Breathe, 0.55f, 1.6f, jl, halo.GetComponent<Renderer>());
                Solid(j, new Vector3(x, 0.83f, z), new Vector3(0.95f, 1.66f, 0.56f));
            }

            // ---- perchero con sacos (esquina del frente izquierda) y planta (esquina del frente derecha)
            {   // sesion 25: perchero torneado con patas y ganchos curvos, un sobretodo de tweed, un piloto, una bufanda a rayas,
                // sombrero con cinta y un paraguas cerrado (antes: dos ovalos y cilindros sueltos)
                var c = Group("Coat_Rack", g); var p = new Vector3(-hx + 0.45f, 0f, doorZ + 0.5f);
                var brass = Mat("Brass", new Color(0.65f, 0.48f, 0.2f), 0.7f, 0.9f);
                Cyl("Pole", c, p + Vector3.up * 0.95f, 0.022f, 1.78f, darkWood);
                Cyl("Pole_Base_Turn", c, p + Vector3.up * 0.17f, 0.036f, 0.14f, darkWood);
                Ball("Pole_Base_Bead", c, p + Vector3.up * 0.26f, new Vector3(0.06f, 0.04f, 0.06f), darkWood);
                Cyl("Pole_Collar", c, p + Vector3.up * 1.62f, 0.032f, 0.05f, darkWood);
                Ball("Pole_Knob", c, p + Vector3.up * 1.87f, new Vector3(0.065f, 0.075f, 0.065f), darkWood);
                // tres patas curvas que bajan del pie torneado al piso
                var foot = Tube("coat_rack_foot", new[] { new Vector3(0f, 0.2f, 0.02f), new Vector3(0f, 0.13f, 0.12f), new Vector3(0f, 0.06f, 0.22f), new Vector3(0f, 0.025f, 0.3f), new Vector3(0f, 0.02f, 0.33f) }, 0.02f, 8, 0.014f);
                foreach (var a in new[] { 15f, 135f, 255f }) MeshObj("Foot", c, foot, darkWood, p, Quaternion.Euler(0f, a, 0f), Vector3.one, true);
                // seis ganchos de bronce en J; tres llevan ropa: el sobretodo (30), el piloto (150) y la bufanda (270)
                var hook = Tube("coat_rack_hook", new[] { new Vector3(0f, -0.03f, 0.02f), new Vector3(0f, -0.02f, 0.08f), new Vector3(0f, 0.0f, 0.12f), new Vector3(0f, 0.035f, 0.135f), new Vector3(0f, 0.06f, 0.13f) }, 0.007f, 6);
                for (int i = 0; i < 6; i++) MeshObj("Hook", c, hook, brass, p + Vector3.up * 1.68f, Quaternion.Euler(0f, 30f + i * 60f, 0f), Vector3.one);
                Transform Hang(string n, Mesh mesh, Material m, float yaw, float y, float outward)
                {
                    var q = Quaternion.Euler(0f, yaw, 0f);
                    return MeshObj(n, c, mesh, m, p + Vector3.up * y + q * Vector3.forward * outward, q, Vector3.one, true).transform;
                }
                // sobretodo largo de tweed: cuello hacia atras contra el gancho, mangas caidas al costado, botones y bolsillos
                var coatA = Mat("Coat_Brown", new Color(0.42f, 0.29f, 0.18f), 0.12f, 0f, Tweed(), new Vector2(3f, 3f));
                var lining = Mat("Coat_Collar", new Color(0.16f, 0.1f, 0.07f), 0.25f);
                var overcoat = Hang("Coat", Garment("coat_overcoat", new[] { (0f, 0.045f, 0.03f, -0.065f), (-0.05f, 0.11f, 0.06f, -0.05f), (-0.12f, 0.175f, 0.08f, -0.025f), (-0.2f, 0.2f, 0.092f, -0.005f),
                    (-0.4f, 0.2f, 0.1f, 0.005f), (-0.62f, 0.195f, 0.096f, 0f), (-0.85f, 0.21f, 0.088f, -0.005f), (-1f, 0.222f, 0.078f, -0.01f) }, 0.014f, true, 40, 7, 0.07f), coatA, 30f, 1.72f, 0.21f);
                MeshObj("Coat_Collar", overcoat, Garment("coat_overcoat_collar", new[] { (0.005f, 0.058f, 0.042f, -0.065f), (-0.05f, 0.125f, 0.074f, -0.05f), (-0.1f, 0.17f, 0.09f, -0.03f) }, 0f, false), lining, overcoat.position, overcoat.rotation, Vector3.one, true);
                void Sleeve(Transform coat, string mesh, Material m, float sx, float w, float bottom)
                {   // nace dentro del cuerpo, bajo el hombro, y cae por el costado apenas adelante; el puno va cerrado
                    var pts = new[] { new Vector3(sx * (w - 0.09f), -0.1f, -0.01f), new Vector3(sx * (w - 0.015f), -0.21f, 0.01f), new Vector3(sx * w, -0.42f, 0.035f), new Vector3(sx * (w + 0.008f), bottom, 0.05f) };
                    MeshObj("Coat_Sleeve", coat, Tube(mesh, pts, 0.056f, 12, 0.048f), m, coat.position, coat.rotation, Vector3.one, true);
                    Ball("Coat_Cuff", coat, coat.TransformPoint(pts[3]), new Vector3(0.094f, 0.016f, 0.094f), lining, coat.rotation);
                }
                foreach (var sx in new[] { -1f, 1f })
                {
                    Sleeve(overcoat, sx < 0f ? "coat_overcoat_sleeve_l" : "coat_overcoat_sleeve_r", coatA, sx, 0.195f, -0.64f);
                    B("Coat_Pocket_Flap", overcoat, overcoat.TransformPoint(new Vector3(sx * 0.1f, -0.6f, 0.097f)), new Vector3(0.1f, 0.028f, 0.006f), lining, overcoat.rotation * Quaternion.Euler(0f, 0f, sx * -4f));
                }
                var button = Mat("Coat_Button", new Color(0.12f, 0.07f, 0.04f), 0.6f);
                for (int i = 0; i < 4; i++) Ball("Coat_Button", overcoat, overcoat.TransformPoint(new Vector3(0.035f, -0.3f - i * 0.15f, 0.101f)), new Vector3(0.022f, 0.022f, 0.01f), button, overcoat.rotation);
                // piloto verde encerado, mas corto, con cinturon
                var coatB = Mat("Coat_Green", new Color(0.2f, 0.27f, 0.2f), 0.42f);
                var raincoat = Hang("Coat", Garment("coat_raincoat", new[] { (0f, 0.045f, 0.03f, -0.06f), (-0.05f, 0.105f, 0.055f, -0.045f), (-0.11f, 0.165f, 0.075f, -0.02f),
                    (-0.18f, 0.19f, 0.088f, 0f), (-0.4f, 0.19f, 0.09f, 0.005f), (-0.62f, 0.185f, 0.085f, 0f), (-0.74f, 0.195f, 0.08f, -0.005f) }, 0.01f, true, 40, 6, 0.06f), coatB, 150f, 1.7f, 0.2f);
                foreach (var sx in new[] { -1f, 1f }) Sleeve(raincoat, sx < 0f ? "coat_raincoat_sleeve_l" : "coat_raincoat_sleeve_r", coatB, sx, 0.185f, -0.6f);
                MeshObj("Coat_Belt", raincoat, Garment("coat_raincoat_belt", new[] { (-0.42f, 0.196f, 0.096f, 0.005f), (-0.47f, 0.195f, 0.095f, 0.004f) }, 0f, false), Mat("Coat_Belt", new Color(0.13f, 0.17f, 0.12f), 0.35f), raincoat.position, raincoat.rotation, Vector3.one);
                B("Coat_Buckle", raincoat, raincoat.TransformPoint(new Vector3(0f, -0.445f, 0.097f)), new Vector3(0.05f, 0.045f, 0.008f), brass, raincoat.rotation);
                // bufanda tejida a rayas, doblada sobre el gancho de la pared: dos puntas de largo distinto
                var scarfM = Mat("Scarf", Color.white, 0.08f, 0f, ScarfStripes(), new Vector2(1f, 1.6f));
                var scarf = Hang("Scarf", Garment("scarf_long", new[] { (0f, 0.07f, 0.014f, 0f), (-0.25f, 0.075f, 0.013f, 0.004f), (-0.52f, 0.074f, 0.012f, 0.008f) }), scarfM, 270f, 1.7f, 0.13f);
                MeshObj("Scarf", scarf, Garment("scarf_short", new[] { (0f, 0.07f, 0.014f, 0f), (-0.2f, 0.075f, 0.013f, 0.003f), (-0.4f, 0.073f, 0.012f, 0.006f) }), scarfM, scarf.TransformPoint(new Vector3(0.02f, 0.005f, -0.03f)), scarf.rotation * Quaternion.Euler(0f, 12f, 0f), Vector3.one, true);
                Ball("Scarf_Fold", scarf, scarf.TransformPoint(new Vector3(0f, 0.01f, -0.015f)), new Vector3(0.15f, 0.05f, 0.06f), scarfM, scarf.rotation);
                // sombrero sobre el pomo, apenas ladeado, con cinta
                var felt = Mat("Felt_Grey", new Color(0.2f, 0.2f, 0.21f), 0.1f); var hq = Quaternion.Euler(7f, 20f, -4f); var hc = p + Vector3.up * 1.905f;
                Cyl("Hat_Brim", c, hc, 0.165f, 0.012f, felt, hq);
                Cyl("Hat_Crown", c, hc + hq * new Vector3(0f, 0.055f, 0f), 0.095f, 0.1f, felt, hq);
                Cyl("Hat_Band", c, hc + hq * new Vector3(0f, 0.022f, 0f), 0.097f, 0.024f, Mat("Hat_Band", new Color(0.3f, 0.07f, 0.06f), 0.3f), hq);
                Ball("Hat_Top", c, hc + hq * new Vector3(0f, 0.104f, 0f), new Vector3(0.18f, 0.025f, 0.19f), felt, hq);
                // paraguero de loza con un paraguas cerrado, apenas inclinado hacia la sala (entre los dos ruedos, sin cruzarlos)
                var u0 = p + new Vector3(0.46f, 0f, 0f);
                Cyl("Umbrella_Stand", c, u0 + Vector3.up * 0.24f, 0.11f, 0.48f, Mat("Umbrella_Stand_Glaze", new Color(0.1f, 0.2f, 0.17f), 0.75f));
                Cyl("Umbrella_Stand_Rim", c, u0 + Vector3.up * 0.48f, 0.116f, 0.03f, brass);
                var uq = Quaternion.Euler(0f, 0f, -8f); var black = Mat("Umbrella_Black", new Color(0.03f, 0.03f, 0.04f), 0.4f);
                MeshObj("Umbrella", c, Hat(), black, u0 + uq * new Vector3(0f, 0.86f, 0f), uq * Quaternion.Euler(180f, 0f, 0f), new Vector3(0.1f, 0.5f, 0.1f), true);
                Cyl("Umbrella_Top", c, u0 + uq * new Vector3(0f, 0.86f, 0f), 0.05f, 0.012f, black, uq);
                Cyl("Umbrella_Strap", c, u0 + uq * new Vector3(0f, 0.7f, 0f), 0.037f, 0.025f, black, uq);
                MeshObj("Umbrella_Handle", c, Tube("umbrella_handle", new[] { new Vector3(0f, 0.86f, 0f), new Vector3(0f, 0.97f, 0f), new Vector3(0.015f, 1.02f, 0f), new Vector3(0.045f, 1.03f, 0f), new Vector3(0.065f, 1.0f, 0f), new Vector3(0.065f, 0.97f, 0f) }, 0.011f, 8), darkWood, u0, uq, Vector3.one);
                Solid(c, p + new Vector3(0.19f, 0.9f, 0.05f), new Vector3(0.78f, 1.8f, 0.6f)); // incluye el paraguero

                var pl = Group("Plant", g); var q = new Vector3(hx - 0.45f, 0f, doorZ + 0.5f);
                var pot = Mat("Terracotta", new Color(0.55f, 0.26f, 0.15f), 0.2f);
                Cyl("Pot", pl, q + Vector3.up * 0.22f, 0.22f, 0.44f, pot);
                Cyl("Pot_Rim", pl, q + Vector3.up * 0.45f, 0.245f, 0.05f, pot);
                Cyl("Soil", pl, q + Vector3.up * 0.44f, 0.2f, 0.02f, Mat("Soil", new Color(0.1f, 0.07f, 0.05f), 0.1f));
                var leaf = Mat("Leaf", Color.white, 0.45f, 0f, Foliage(), new Vector2(2f, 2f));
                var rl = new System.Random(4);
                for (int i = 0; i < 11; i++)
                {
                    float a = i * 137.5f, tilt = 25f + (float)rl.NextDouble() * 35f, len = 0.45f + (float)rl.NextDouble() * 0.3f;
                    var dir = Quaternion.Euler(0, a, 0) * Quaternion.Euler(tilt, 0, 0) * Vector3.up;
                    Cyl("Stem", pl, q + Vector3.up * 0.46f + dir * len * 0.45f, 0.008f, len * 0.9f, leaf, Quaternion.FromToRotation(Vector3.up, dir));
                    Ball("Leaf", pl, q + Vector3.up * 0.46f + dir * len, new Vector3(0.3f, 0.025f, 0.5f) * (0.7f + 0.3f * len), leaf, Quaternion.LookRotation(dir) * Quaternion.Euler(70f, 0f, 0f));
                }
                Solid(pl, q + Vector3.up * 0.5f, new Vector3(0.5f, 1.0f, 0.5f));
            }

            // ---- ventiladores de techo (giran; con "reducir movimiento" van lento)
            foreach (var p in new[] { new Vector3(-3.4f, 0f, 4.5f), new Vector3(5.6f, 0f, 4.5f) })
            {
                var f = Group("Ceiling_Fan", g);
                var brass = Mat("Brass", new Color(0.65f, 0.48f, 0.2f), 0.7f, 0.9f);
                Cyl("Rod", f, new Vector3(p.x, 2.84f, p.z), 0.015f, 0.32f, brass);
                Cyl("Canopy", f, new Vector3(p.x, 2.99f, p.z), 0.07f, 0.03f, brass);
                Cyl("Motor", f, new Vector3(p.x, 2.64f, p.z), 0.13f, 0.12f, Mat("Fan_Body", new Color(0.18f, 0.12f, 0.08f), 0.5f, 0.3f));
                var rotor = new GameObject("Fan_Rotor").transform; rotor.SetParent(f, false); rotor.position = new Vector3(p.x, 2.6f, p.z);
                for (int i = 0; i < 4; i++)
                {
                    var rot = Quaternion.Euler(0, i * 90f, 0);
                    var blade = B("Blade", rotor, rotor.position + rot * new Vector3(0.42f, 0f, 0f), new Vector3(0.62f, 0.012f, 0.15f), darkWood, rot * Quaternion.Euler(8f, 0f, 0f));
                    B("Blade_Arm", rotor, rotor.position + rot * new Vector3(0.13f, 0.01f, 0f), new Vector3(0.14f, 0.012f, 0.03f), brass, rot);
                }
                Ball("Light_Bowl", f, new Vector3(p.x, 2.53f, p.z), new Vector3(0.2f, 0.1f, 0.2f), Glow("Fan_Glass", new Color(1f, 0.8f, 0.55f), 0.9f));
                Motion(rotor.gameObject, AmbientMotion.Kind.Spin, 150f);
            }

            // ---- banco de madera en la vereda bajo la ventana izquierda (afuera)
            {
                var b = Group("Street_Bench", g); var p = new Vector3(-4.8f, 0f, doorZ - 0.55f);
                var slatM = Mat("Bench_Wood", new Color(0.36f, 0.22f, 0.12f), 0.3f); var iron = Mat("Iron_Dark", new Color(0.08f, 0.08f, 0.09f), 0.4f, 0.6f);
                for (int i = 0; i < 3; i++) B("Seat_Slat", b, p + new Vector3(0f, 0.45f, -0.12f + i * 0.12f), new Vector3(1.6f, 0.035f, 0.1f), slatM);
                for (int i = 0; i < 2; i++) B("Back_Slat", b, p + new Vector3(0f, 0.65f + i * 0.14f, 0.2f), new Vector3(1.6f, 0.09f, 0.03f), slatM, Quaternion.Euler(-10f, 0f, 0f));
                foreach (var s in new[] { -1f, 1f })
                {
                    B("Leg_Front", b, p + new Vector3(s * 0.7f, 0.22f, -0.15f), new Vector3(0.05f, 0.44f, 0.05f), iron);
                    B("Leg_Back", b, p + new Vector3(s * 0.7f, 0.42f, 0.18f), new Vector3(0.05f, 0.84f, 0.05f), iron, Quaternion.Euler(-10f, 0f, 0f));
                    B("Arm", b, p + new Vector3(s * 0.75f, 0.62f, 0f), new Vector3(0.05f, 0.04f, 0.42f), iron);
                }
                Solid(b, p + new Vector3(0f, 0.45f, 0.02f), new Vector3(1.7f, 0.9f, 0.5f));
            }
        }

        // =====================================================================================================  paredes
        static void WallDecor(float hx, float backZ, float doorZ)
        {
            var g = Group("Wall_Decor");
            var face = Quaternion.Euler(0f, -90f, 0f);   // texto legible sobre el muro izquierdo (mira a +x)
            var faceR = Quaternion.Euler(0f, 90f, 0f);   // texto legible sobre el muro derecho (mira a -x)
            // ---- carteles con imagen sobre los cuadros lisos del muro izquierdo (mismas posiciones que BarDressing)
            var posters = new[] { PosterBeer(), PosterFootball(), PosterTango() };
            var titles = new[] { "CERVECERÍA\nDEL PUERTO", "GRAN FINAL", "TANGO\nEN VIVO" };
            // sesion 25: mismas posiciones que BarDressing (el tercero paso de 5,6 a 5,4, lejos de la pilastra de z = 6)
            float[] pz = { 1.4f, 3.6f, 5.4f };
            var titleM = PaintedText("Poster_Title", FontBold(), 1.1f);
            for (int i = 0; i < pz.Length; i++)
            {
                B("Poster_Print", g, new Vector3(-hx + 0.064f, 1.85f, pz[i]), new Vector3(0.004f, 0.66f, 0.46f), Mat("Poster_" + i, Color.white, 0.15f, 0f, posters[i]), Quaternion.Euler(0f, 0f, 0f));
                // sesion 25: 0,0068 (antes 0,0075): CERVECERIA y GRAN FINAL pasaban un 3 % el ancho de la lamina y montaban el marco
                Text("Poster_Title", g, titles[i], new Vector3(-hx + 0.07f, 2.08f, pz[i]), face, new Color(0.98f, 0.92f, 0.78f), 0.0068f, titleM);
                // luz de cuadro: un brillo calido pequeno encima
                B("Picture_Lamp", g, new Vector3(-hx + 0.09f, 2.3f, pz[i]), new Vector3(0.1f, 0.03f, 0.22f), Mat("Brass", new Color(0.65f, 0.48f, 0.2f), 0.7f, 0.9f));
            }
            L("Poster_Wash", g, LightType.Spot, new Vector3(-hx + 0.6f, 2.6f, 3.5f), Tungsten, 1.2f, 4f, new Vector3(-hx, 1.6f, 3.5f), 100f);

            // ---- pizarra con la carta en el muro derecho, cerca de la entrada
            {
                var pz2 = 1.0f; var x = hx - 0.04f;
                B("Chalkboard_Frame", g, new Vector3(x, 1.75f, pz2), new Vector3(0.05f, 1.32f, 1.02f), darkWood);
                B("Chalkboard", g, new Vector3(x - 0.03f, 1.75f, pz2), new Vector3(0.01f, 1.2f, 0.9f), Mat("Chalkboard", Color.white, 0.1f, 0f, Chalkboard()));
                var chalk = PaintedText("Chalk", FontRegular(), 0.75f);
                var chalkB = PaintedText("Chalk_Bold", FontBold(), 0.8f);
                Text("Menu_Title", g, "HOY", new Vector3(x - 0.04f, 2.2f, pz2), faceR, new Color(0.95f, 0.92f, 0.85f), 0.016f, chalkB);
                Text("Menu_Lines", g, "Chivito al pan\nMedio y medio\nPizza y fainá\nCafé con grapa\n\nÚLTIMA RONDA\n4:00", new Vector3(x - 0.04f, 1.62f, pz2), faceR, new Color(0.92f, 0.9f, 0.82f), 0.0085f, chalk, false);
                B("Chalk_Ledge", g, new Vector3(x - 0.05f, 1.13f, pz2), new Vector3(0.06f, 0.025f, 0.95f), darkWood);
                B("Chalk_Stick", g, new Vector3(x - 0.06f, 1.15f, pz2 + 0.2f), new Vector3(0.015f, 0.015f, 0.07f), Mat("Chalk_White", new Color(0.95f, 0.95f, 0.92f), 0.1f));
            }

            // ---- tele en el rincon del fondo a la derecha, con el partido repetido
            {
                var t = Group("TV", g); var p = new Vector3(hx - 0.5f, 2.38f, backZ - 0.6f);
                var rot = Quaternion.Euler(8f, 225f, 0f);
                B("TV_Case", t, p, new Vector3(0.95f, 0.58f, 0.12f), blackPlastic, rot);
                var screen = B("TV_Screen", t, p + rot * new Vector3(0f, 0f, 0.062f), new Vector3(0.86f, 0.5f, 0.004f), Glow("TV_Screen", Color.white, 1.4f, TvScreen()), rot);
                B("TV_Mount", t, p + new Vector3(0.22f, 0.05f, 0.22f), new Vector3(0.05f, 0.05f, 0.5f), Mat("Iron_Dark", new Color(0.08f, 0.08f, 0.09f), 0.4f, 0.6f), Quaternion.Euler(0f, 45f, 0f));
                var tvl = L("TV_Glow", t, LightType.Point, p + rot * new Vector3(0f, -0.2f, 0.7f), new Color(0.6f, 0.85f, 1f), 0.7f, 3f);
                Motion(screen, AmbientMotion.Kind.Breathe, 0.7f, 3.3f, tvl, null);
            }

            // ---- reloj del fondo: las cuatro y cinco
            {
                var c = Group("Clock", g); var p = new Vector3(-0.6f, 2.4f, backZ - 0.03f); var rot = Quaternion.Euler(90f, 0f, 0f);
                Cyl("Rim", c, p, 0.2f, 0.04f, darkWood, rot);
                Cyl("Face", c, p + Vector3.back * 0.022f, 0.175f, 0.005f, Mat("Clock_Face", new Color(0.92f, 0.88f, 0.78f), 0.4f), rot);
                for (int h = 0; h < 12; h++)
                {
                    var d = Quaternion.Euler(0f, 0f, -h * 30f) * Vector3.up;
                    B("Tick", c, p + d * 0.15f + Vector3.back * 0.028f, new Vector3(0.012f, h % 3 == 0 ? 0.04f : 0.022f, 0.004f), blackPlastic, Quaternion.Euler(0f, 0f, -h * 30f));
                }
                var hourA = -(4f + 5f / 60f) * 30f; var minA = -5f * 6f;
                B("Hour_Hand", c, p + Quaternion.Euler(0, 0, hourA) * Vector3.up * 0.045f + Vector3.back * 0.032f, new Vector3(0.016f, 0.09f, 0.004f), blackPlastic, Quaternion.Euler(0, 0, hourA));
                B("Minute_Hand", c, p + Quaternion.Euler(0, 0, minA) * Vector3.up * 0.065f + Vector3.back * 0.036f, new Vector3(0.01f, 0.13f, 0.004f), blackPlastic, Quaternion.Euler(0, 0, minA));
            }

            // ---- sesion 25: pared de fotos del tio en el fondo, entre la rockola y la pilastra de la barra (estaba lisa):
            // retrato de joven, el equipo del barrio con la copa, de pesca, en el karaoke y un recorte de diario
            {
                var f = Group("Photo_Wall", g);
                var walnut = Mat("Frame_Walnut", new Color(0.2f, 0.11f, 0.06f), 0.5f); var black = Mat("Frame_Black", new Color(0.03f, 0.03f, 0.035f), 0.6f);
                var oak = Mat("Frame_Oak", new Color(0.55f, 0.38f, 0.2f), 0.45f); var lacquer = Mat("Frame_Red", new Color(0.5f, 0.06f, 0.05f), 0.75f);
                var matBoard = Mat("Photo_Mat", new Color(0.88f, 0.85f, 0.76f), 0.1f);
                Transform Photo(string n, Vector2 c, float w, float h, Texture2D tex, Material frame, float b, float m, float tilt)
                {   // marco con canto en relieve, paspartu opcional y la copia hundida; todo sobre el muro del fondo, mirando al salon
                    var t = Group("Photo_" + n, f); t.SetPositionAndRotation(new Vector3(c.x, c.y, backZ), Quaternion.Euler(0f, 0f, tilt));
                    Vector3 P(float x, float y, float z) => t.TransformPoint(new Vector3(x, y, z));
                    float W = w + 2f * m, H = h + 2f * m;
                    B("Photo_Back", t, P(0f, 0f, -0.012f), new Vector3(W + 2f * b, H + 2f * b, 0.02f), frame, t.rotation);
                    B("Photo_Rim", t, P(0f, H * 0.5f + b * 0.5f, -0.028f), new Vector3(W + 2f * b, b, 0.014f), frame, t.rotation);
                    B("Photo_Rim", t, P(0f, -H * 0.5f - b * 0.5f, -0.028f), new Vector3(W + 2f * b, b, 0.014f), frame, t.rotation);
                    B("Photo_Rim", t, P(-W * 0.5f - b * 0.5f, 0f, -0.028f), new Vector3(b, H, 0.014f), frame, t.rotation);
                    B("Photo_Rim", t, P(W * 0.5f + b * 0.5f, 0f, -0.028f), new Vector3(b, H, 0.014f), frame, t.rotation);
                    if (m > 0f) B("Photo_Mat", t, P(0f, 0f, -0.0235f), new Vector3(W, H, 0.003f), matBoard, t.rotation);
                    // la cara -z del cubo muestra la textura girada media vuelta: la copia va girada 180 grados para quedar derecha
                    B("Photo_Print", t, P(0f, 0f, -0.026f), new Vector3(w, h, 0.002f), Mat("Photo_" + n, Color.white, 0.55f, 0f, tex), t.rotation * Quaternion.Euler(0f, 0f, 180f));
                    return t;
                }
                Photo("Portrait", new Vector2(-1.45f, 1.72f), 0.34f, 0.45f, PhotoPortrait(), walnut, 0.04f, 0.04f, 0f);
                var team = Photo("Team", new Vector2(-0.55f, 1.68f), 0.6f, 0.42f, PhotoTeam(), black, 0.035f, 0.05f, 0f);
                Photo("Fishing", new Vector2(0.3f, 1.9f), 0.36f, 0.27f, PhotoFishing(), oak, 0.03f, 0f, 0f);
                Photo("Karaoke", new Vector2(0.32f, 1.42f), 0.24f, 0.32f, PhotoKaraoke(), lacquer, 0.025f, 0f, 3f);
                Photo("Clipping", new Vector2(0.95f, 1.68f), 0.26f, 0.34f, PhotoClipping(), black, 0.018f, 0.03f, -2f);
                // chapa de bronce bajo el equipo y luz de cuadro encima
                // chapa pintada color bronce (la de metal pulido reflejaba el salon oscuro y se veia gris)
                B("Photo_Plaque", team, new Vector3(-0.55f, 1.33f, backZ - 0.006f), new Vector3(0.26f, 0.05f, 0.008f), Mat("Plaque_Brass", new Color(0.72f, 0.55f, 0.26f), 0.45f, 0.3f));
                Text("Photo_Plaque_Text", team, "CAMPEONES 1984", new Vector3(-0.55f, 1.33f, backZ - 0.0115f), Quaternion.identity, new Color(0.12f, 0.08f, 0.04f), 0.0032f, PaintedText("Plaque_Ink", FontBold(), 0.35f));
                // lampara de cuadro: cuerpo de bronce oscuro (el pulido se quemaba bajo el foco) y la boca encendida hacia abajo
                var bronze = Mat("Bronze_Dark", new Color(0.24f, 0.17f, 0.08f), 0.45f, 0.7f);
                B("Picture_Lamp", f, new Vector3(-0.55f, 2.08f, backZ - 0.06f), new Vector3(0.34f, 0.035f, 0.06f), bronze);
                B("Picture_Lamp_Glow", f, new Vector3(-0.55f, 2.061f, backZ - 0.06f), new Vector3(0.3f, 0.004f, 0.03f), Glow("Picture_Lamp_Glow", Tungsten, 2f));
                B("Picture_Lamp_Arm", f, new Vector3(-0.55f, 2.1f, backZ - 0.03f), new Vector3(0.03f, 0.03f, 0.06f), bronze);
                L("Photo_Wash", f, LightType.Spot, new Vector3(-0.45f, 2.25f, backZ - 1.1f), Tungsten, 1.1f, 3.5f, new Vector3(-0.45f, 1.62f, backZ), 75f);
            }

            // ---- estante alto con trofeos y botellas viejas sobre la puerta de entrada (muro del frente, adentro)
            {
                var s = Group("High_Shelf", g); float z = doorZ + 0.25f;
                foreach (var x in new[] { -2.6f, 2.6f })
                {
                    B("Shelf", s, new Vector3(x, 2.3f, z), new Vector3(1.6f, 0.04f, 0.26f), darkWood);
                    foreach (var bx in new[] { -0.6f, 0.6f }) B("Bracket", s, new Vector3(x + bx, 2.22f, z - 0.05f), new Vector3(0.03f, 0.14f, 0.16f), Mat("Iron_Dark", new Color(0.08f, 0.08f, 0.09f), 0.4f, 0.6f));
                    var gold = Mat("Trophy_Gold", new Color(0.85f, 0.65f, 0.2f), 0.85f, 1f);
                    for (int i = 0; i < 4; i++)
                    {
                        float bx = x - 0.55f + i * 0.36f;
                        if ((i + (x > 0 ? 1 : 0)) % 2 == 0)
                        {   // trofeo: base, columna y copa
                            B("Trophy_Base", s, new Vector3(bx, 2.35f, z), new Vector3(0.1f, 0.06f, 0.1f), darkWood);
                            Cyl("Trophy_Stem", s, new Vector3(bx, 2.43f, z), 0.015f, 0.1f, gold);
                            Ball("Trophy_Cup", s, new Vector3(bx, 2.52f, z), new Vector3(0.12f, 0.1f, 0.12f), gold);
                        }
                        else
                        {
                            var bottle = Mat(i == 1 ? "Bottle_Dusty_Green" : "Bottle_Dusty_Brown", i == 1 ? new Color(0.12f, 0.25f, 0.12f) : new Color(0.3f, 0.16f, 0.05f), 0.75f);
                            Cyl("Old_Bottle", s, new Vector3(bx, 2.44f, z), 0.04f, 0.24f, bottle);
                            Cyl("Old_Neck", s, new Vector3(bx, 2.6f, z), 0.014f, 0.09f, bottle);
                        }
                    }
                }
            }
        }

        // =====================================================================================================  la fiesta
        static void PartyAftermath(float hx, float backZ, float doorZ)
        {
            var g = Group("Party");
            var cols = new[] { new Color(0.95f, 0.2f, 0.35f), new Color(1f, 0.78f, 0.15f), new Color(0.25f, 0.65f, 0.95f), new Color(0.35f, 0.8f, 0.35f), new Color(0.85f, 0.35f, 0.95f) };
            var paper = new Material[cols.Length]; for (int i = 0; i < cols.Length; i++) paper[i] = Mat("Paper_" + i, cols[i], 0.2f);
            var stringM = Mat("String", new Color(0.85f, 0.82f, 0.75f), 0.2f);

            // ---- guirnaldas de banderines (catenarias por encima de 2,4 m: no tapan la cabeza de nadie)
            var spans = new List<(Vector3, Vector3)>[cols.Length]; for (int i = 0; i < cols.Length; i++) spans[i] = new List<(Vector3, Vector3)>();
            int garland = 0;
            void Garland(Vector3 a, Vector3 b, float sag)
            {
                var pts = new List<Vector3>(); int n = Mathf.Max(8, Mathf.RoundToInt(Vector3.Distance(a, b) / 0.18f));
                for (int i = 0; i <= n; i++) { float t = i / (float)n; pts.Add(Vector3.Lerp(a, b, t) + Vector3.down * sag * 4f * t * (1f - t)); }
                MeshObj("Garland_String", g, Tube($"garland_string_{garland++}", pts, 0.004f, 4), stringM, Vector3.zero, Quaternion.identity, Vector3.one);
                for (int i = 1; i < pts.Count - 2; i += 2) spans[(i / 2) % cols.Length].Add((pts[i], pts[i + 1]));
            }
            Garland(new Vector3(-hx + 0.05f, 2.78f, 1.3f), new Vector3(hx - 0.05f, 2.78f, 1.3f), 0.32f);
            Garland(new Vector3(-hx + 0.05f, 2.75f, 6.9f), new Vector3(-5.6f, 2.75f, backZ - 0.05f), 0.22f);
            Garland(new Vector3(-hx + 0.05f, 2.78f, 4.9f), new Vector3(-0.8f, 2.78f, backZ - 0.05f), 0.3f);
            for (int i = 0; i < cols.Length; i++) MeshObj("Pennants", g, Pennants($"pennants_{i}", spans[i]), paper[i], Vector3.zero, Quaternion.identity, Vector3.one);

            // ---- cartel FELIZ CUMPLE sobre la rockola (papel con letras pintadas, una punta despegada)
            {
                var p = new Vector3(-2.6f, 2.5f, backZ - 0.02f);
                B("Banner", g, p, new Vector3(2.3f, 0.36f, 0.006f), Mat("Banner_Paper", new Color(0.95f, 0.92f, 0.82f), 0.15f));
                B("Banner_Corner", g, p + new Vector3(1.1f, -0.13f, -0.04f), new Vector3(0.12f, 0.12f, 0.004f), Mat("Banner_Paper", new Color(0.95f, 0.92f, 0.82f), 0.15f), Quaternion.Euler(40f, 0f, 20f));
                Text("Banner_Text", g, "FELIZ CUMPLE, TÍO", p + Vector3.back * 0.008f, Quaternion.identity, new Color(0.8f, 0.12f, 0.15f), 0.014f, PaintedText("Banner_Ink", FontBold(), 0.85f));
                foreach (var s in new[] { -1f, 1f }) B("Tape", g, p + new Vector3(s * 1.1f, 0.15f, -0.006f), new Vector3(0.1f, 0.04f, 0.003f), Mat("Tape", new Color(0.85f, 0.8f, 0.6f), 0.4f), Quaternion.Euler(0, 0, s * 20f));
            }

            // ---- globos atados a la silla de la mesa del rincon derecho (se mecen)
            {
                var anchor = new Vector3(8.5f, 0.88f, 4.0f);
                var balloonCols = new[] { cols[0], cols[2], cols[1] };
                for (int i = 0; i < 3; i++)
                {
                    var top = anchor + new Vector3(-0.2f + i * 0.13f, 0.78f + i * 0.15f, -0.1f + (i % 2) * 0.2f); // sesion 25: bien por debajo del conducto (2,45 m)
                    var bal = new GameObject("Balloon"); bal.transform.SetParent(g, false); bal.transform.position = top;
                    var bm = Mat("Balloon_" + i, balloonCols[i], 0.8f);
                    Ball("Balloon_Skin", bal.transform, top, new Vector3(0.28f, 0.34f, 0.28f), bm);
                    Cyl("Balloon_Knot", bal.transform, top + Vector3.down * 0.18f, 0.02f, 0.04f, bm);
                    var pts = new List<Vector3>(); for (int k = 0; k <= 12; k++) { float t = k / 12f; pts.Add(Vector3.Lerp(top + Vector3.down * 0.2f, anchor, t) + new Vector3(Mathf.Sin(t * 9f + i) * 0.03f, 0f, 0f)); }
                    MeshObj("Balloon_String", g, Tube($"balloon_string_{i}", pts, 0.003f, 4), stringM, Vector3.zero, Quaternion.identity, Vector3.one);
                    Motion(bal, AmbientMotion.Kind.Bob, 0.035f, 0.8f + i * 0.15f);
                }
                // uno desinflado en el piso
                Ball("Balloon_Flat", g, new Vector3(-1.6f, 0.05f, 8.7f), new Vector3(0.22f, 0.08f, 0.3f), Mat("Balloon_3", cols[4], 0.7f), Quaternion.Euler(0f, 30f, 10f));
            }

            // ---- torta de cumpleanos con una porcion menos y velas apagadas, en la mesa del rincon de la tarima
            {
                var t = new Vector3(-6.8f, 0.83f, 4.4f);
                var plate = Mat("Plate", new Color(0.92f, 0.92f, 0.9f), 0.8f);
                Cyl("Cake_Plate", g, t + new Vector3(0.15f, 0.008f, 0f), 0.22f, 0.016f, plate);
                var cream = Mat("Cake_Cream", new Color(0.96f, 0.9f, 0.8f), 0.35f); var choc = Mat("Cake_Chocolate", new Color(0.3f, 0.14f, 0.06f), 0.3f);
                Cyl("Cake_Base", g, t + new Vector3(0.15f, 0.07f, 0f), 0.16f, 0.1f, choc);
                Cyl("Cake_Top", g, t + new Vector3(0.15f, 0.125f, 0f), 0.165f, 0.02f, cream);
                B("Cake_Cut", g, t + new Vector3(0.24f, 0.075f, 0.06f), new Vector3(0.12f, 0.125f, 0.004f), choc, Quaternion.Euler(0, 30, 0));
                for (int i = 0; i < 5; i++)
                {
                    var d = Quaternion.Euler(0, 60f + i * 50f, 0) * Vector3.forward * 0.1f;
                    Cyl("Candle", g, t + new Vector3(0.15f, 0.165f, 0f) + d, 0.007f, 0.06f, paper[i]);
                }
                // la porcion que falta, en un platito con tenedor
                Cyl("Slice_Plate", g, t + new Vector3(-0.35f, 0.006f, 0.18f), 0.1f, 0.012f, plate);
                B("Slice", g, t + new Vector3(-0.35f, 0.05f, 0.18f), new Vector3(0.08f, 0.08f, 0.12f), choc, Quaternion.Euler(0, 20, 0));
                B("Fork", g, t + new Vector3(-0.22f, 0.014f, 0.2f), new Vector3(0.012f, 0.004f, 0.16f), chrome, Quaternion.Euler(0, 70, 0));
            }

            // ---- gorritos de cumpleanos olvidados (mesas, piso y barra)
            var hat = Hat();
            var hatMats = new[] { Mat("Hat_Pink", Color.white, 0.3f, 0f, Stripes("amb_hat_stripes", new Color(0.95f, 0.25f, 0.55f), new Color(1f, 0.82f, 0.2f), 5)),
                                  Mat("Hat_Blue", Color.white, 0.3f, 0f, Stripes("amb_hat_stripes_b", new Color(0.25f, 0.55f, 0.95f), new Color(0.95f, 0.95f, 0.95f), 5)) };
            void HatAt(Vector3 p, Quaternion r, int m) => MeshObj("Party_Hat", g, hat, hatMats[m], p, r, new Vector3(0.14f, 0.2f, 0.14f), true);
            HatAt(new Vector3(-4.75f, 0.83f, 2.45f), Quaternion.identity, 0);
            HatAt(new Vector3(7.85f, 0.83f, 4.35f), Quaternion.Euler(0, 0, 0), 1);
            HatAt(new Vector3(-2.2f, 0.07f, 5.1f), Quaternion.Euler(0, 40, 90), 0);       // tirado en el piso
            HatAt(new Vector3(-7.2f, 0.31f, 7.9f), Quaternion.Euler(0, 0, 0), 1);         // sobre la tarima

            // ---- serpentinas colgando de las vigas (terminan a 2,3 m)
            var rs = new System.Random(12);
            int streamer = 0;
            foreach (var bz in new[] { 0f, 3f, 6f })
                for (int i = 0; i < 5; i++)
                {
                    float x = -8f + (float)rs.NextDouble() * 16f; if (bz > 5f && x > 2f && x < 7f) x -= 6f; // no cuelgan frente a la barra
                    var pts = new List<Vector3>(); float len = 0.35f + (float)rs.NextDouble() * 0.2f;
                    for (int k = 0; k <= 24; k++) { float t = k / 24f, a = t * 14f; pts.Add(new Vector3(x + Mathf.Cos(a) * 0.035f, 2.8f - t * len, bz + 0.12f + Mathf.Sin(a) * 0.035f)); }
                    MeshObj("Streamer", g, Tube($"streamer_{streamer++}", pts, 0.006f, 4), paper[(i + (int)bz) % paper.Length], Vector3.zero, Quaternion.identity, Vector3.one);
                }

            // ---- papel picado en el piso: mas cerca de las mesas y la tarima, menos en el centro (se barre al pasar)
            var flakes = new List<(Vector3, float, float)>[cols.Length]; for (int i = 0; i < cols.Length; i++) flakes[i] = new List<(Vector3, float, float)>();
            var rf = new System.Random(21);
            var hot = new[] { new Vector3(-4.5f, 0, 2.6f), new Vector3(-6.8f, 0, 4.4f), new Vector3(7.6f, 0, 4.2f), new Vector3(-7.4f, 0, 7.6f), new Vector3(-4.2f, 0, 6.2f), new Vector3(-2.6f, 0, 8.8f) };
            for (int i = 0; i < 900; i++)
            {
                Vector3 p;
                if (i % 3 == 0) p = new Vector3(Mathf.Lerp(-hx + 0.2f, hx - 0.2f, (float)rf.NextDouble()), 0f, Mathf.Lerp(doorZ + 0.3f, backZ - 0.2f, (float)rf.NextDouble()));
                else
                {
                    var c = hot[rf.Next(hot.Length)]; float r = Mathf.Sqrt((float)rf.NextDouble()) * 1.8f, a = (float)rf.NextDouble() * 6.283f;
                    p = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                }
                if (Mathf.Abs(p.x) > hx - 0.1f || p.z < doorZ + 0.15f || p.z > backZ - 0.1f) continue;
                // sobre la tarima (x -8,9 a -5,9, z desde 7,4). Sesion 25: decia p.x > -6,0, asi que solo una franja de 10 cm subia
                // y el resto del papel picado de la tarima quedaba enterrado dentro de ella, a la altura del piso
                if (p.x > -8.9f && p.x < -8.9f + 3.0f && p.z > 7.4f) p.y = 0.245f;
                p.y += 0.012f;
                flakes[i % cols.Length].Add((p, (float)rf.NextDouble() * 360f, 0.03f + (float)rf.NextDouble() * 0.025f));
            }
            for (int i = 0; i < cols.Length; i++) MeshObj("Confetti", g, Flakes($"confetti_{i}", flakes[i]), paper[i], Vector3.zero, Quaternion.identity, Vector3.one);

            // ---- botellas y vasos de plastico tirados (lejos de los recorridos)
            var brown = Mat("Bottle_Brown", new Color(0.32f, 0.15f, 0.04f), 0.85f);
            var cup = Mat("Cup_Red", new Color(0.8f, 0.1f, 0.1f), 0.5f);
            // sesion 25: con forma de botella y de vaso (antes cilindros sin cuello ni boca); mismos lugares
            var bottleM = Lathe("amb_bottle", BottleProfile); var cupM = Lathe("amb_party_cup", CupProfile);
            // esta queda sobre la tarima (x -8,9 a -5,9, z 7,4 a 9,8, tapa a 0,245); antes estaba a la altura del piso, enterrada en ella
            Lying("Bottle_Down", g, bottleM, brown, new Vector3(-6.2f, 0f, 8.0f), 0.245f, 30f, 0.328f, 0.036f, 0.036f);
            Lying("Bottle_Down", g, bottleM, brown, new Vector3(-8.1f, 0f, 2.0f), 0f, -60f, 0.328f, 0.036f, 0.036f);
            Lying("Cup_Down", g, cupM, cup, new Vector3(-3.0f, 0f, 7.6f), 0f, 10f, 0.112f, 0.03f, 0.047f);
            Lying("Cup_Down", g, cupM, cup, new Vector3(8.1f, 0f, 2.6f), 0f, 80f, 0.112f, 0.03f, 0.047f);
            MeshObj("Cup_Stand", g, cupM, cup, new Vector3(-6.0f, 0.245f, 8.9f), Quaternion.identity, Vector3.one, true);
        }

        // =====================================================================================================  barra y mesas
        static void CounterClutter()
        {
            var g = Group("Clutter");
            // sesion 25: vidrio transparente que conserva el reflejo (antes opaco: los vasos parecian de plastico); se ve la
            // cerveza a traves de la pared. Solo lo usan los vasos de esta seccion.
            var glass = Mat("Glass_Clear", new Color(0.7f, 0.82f, 0.85f, 0.3f), 0.95f, 0.1f);
            glass.SetFloat("_Surface", 1f); glass.SetFloat("_Blend", 0f); glass.SetFloat("_BlendModePreserveSpecular", 1f); glass.SetFloat("_ZWrite", 0f);
            glass.SetOverrideTag("RenderType", "Transparent"); glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); glass.renderQueue = (int)RenderQueue.Transparent;
            MaterialHygiene.Validate(glass);
            var beer = Glow("Beer", new Color(0.95f, 0.6f, 0.12f), 0.25f);
            var brown = Mat("Bottle_Brown", new Color(0.32f, 0.15f, 0.04f), 0.85f);
            var green = Mat("Bottle_Green", new Color(0.1f, 0.3f, 0.12f), 0.85f);
            var ash = Mat("Ashtray", new Color(0.5f, 0.52f, 0.55f), 0.7f, 0.6f);
            // barra (tapa a 1,08 m, de z 8,4 a 9,3): vasos boca abajo, balde con hielo y botellas, mani, servilletero
            float top = BarProps.CounterTopY, bz = 9.12f; // sesion 25: la tapa de la barra (antes 1,085: todo flotaba medio centimetro)
            // sesion 25: vajilla con forma. Antes eran cilindros y esferas aplastadas (el cuenco de mani parecia un boton de
            // concurso, los vasos tubos macizos, los ceniceros discos y el servilletero un bloque). Mallas de revolucion con
            // borde, pared y fondo; el mani es un monton de granos. Mismos nombres y lugares; solo presentacion, sin colision.
            var pintM = Lathe("amb_pint", new[] { new Vector2(0f, 0f), new Vector2(0.032f, 0f), new Vector2(0.032f, 0f), new Vector2(0.0425f, 0.15f), new Vector2(0.041f, 0.152f), new Vector2(0.0395f, 0.15f), new Vector2(0.0295f, 0.013f), new Vector2(0f, 0.013f) });
            Mesh BeerIn(string n, float yt) { float rt = 0.029f + (yt - 0.013f) * (0.01f / 0.137f); return Lathe(n, new[] { new Vector2(0f, 0.0135f), new Vector2(0.0288f, 0.0135f), new Vector2(0.0288f, 0.0135f), new Vector2(rt, yt), new Vector2(rt, yt), new Vector2(0f, yt) }); }
            var ashM = Lathe("amb_ashtray", new[] { new Vector2(0f, 0f), new Vector2(0.056f, 0f), new Vector2(0.056f, 0f), new Vector2(0.061f, 0.008f), new Vector2(0.061f, 0.021f), new Vector2(0.058f, 0.025f), new Vector2(0.05f, 0.024f), new Vector2(0.046f, 0.012f), new Vector2(0.046f, 0.012f), new Vector2(0f, 0.01f) });
            var butt = Mat("Cigarette", new Color(0.9f, 0.88f, 0.83f), 0.2f); var filter = Mat("Cigarette_Filter", new Color(0.78f, 0.5f, 0.24f), 0.25f);
            void Ashtray(string n, Vector3 p, float yaw, bool withButt)
            {
                MeshObj(n, g, ashM, ash, p, Quaternion.Euler(0f, yaw, 0f), Vector3.one, true);
                if (!withButt) return;
                var q = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, -84f); // el filtro apoyado en el borde (mas alto), la brasa adentro
                Cyl("Cigarette", g, p + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.022f, 0.02f, 0f), 0.0042f, 0.034f, butt, q);
                Cyl("Cigarette_Filter", g, p + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.05f, 0.023f, 0f), 0.0044f, 0.018f, filter, q);
            }
            for (int i = 0; i < 4; i++) MeshObj("Glass_Upside", g, pintM, glass, new Vector3(5.75f + i * 0.13f, top + 0.152f, bz), Quaternion.Euler(180f, 0f, 0f), Vector3.one);
            // sesion 25: balde de hielo de acero cepillado con el borde enrollado, agua del hielo derretido, cubitos de vidrio y
            // dos botellas de verdad metidas en diagonal (antes un cilindro de cromo oscuro con dos tubos encima)
            var bucketAt = new Vector3(6.3f, top, bz - 0.05f);
            var steel = Mat("Ice_Bucket_Steel", new Color(0.74f, 0.75f, 0.77f), 0.55f, 0.85f);
            MeshObj("Ice_Bucket", g, Lathe("amb_ice_bucket", new[] { new Vector2(0f, 0f), new Vector2(0.085f, 0f), new Vector2(0.085f, 0f), new Vector2(0.088f, 0.006f), new Vector2(0.11f, 0.17f), new Vector2(0.116f, 0.174f), new Vector2(0.113f, 0.18f), new Vector2(0.106f, 0.173f), new Vector2(0.085f, 0.014f), new Vector2(0f, 0.014f) }), steel, bucketAt, Quaternion.identity, Vector3.one, true);
            MeshObj("Ice_Water", g, Lathe("amb_ice_water", new[] { new Vector2(0.1f, 0.13f), new Vector2(0f, 0.13f) }), Mat("Ice_Water", new Color(0.05f, 0.07f, 0.08f), 0.95f), bucketAt, Quaternion.identity, Vector3.one);
            var rIce = new System.Random(5);
            for (int i = 0; i < 14; i++)
            {
                float a = (float)rIce.NextDouble() * 6.283f, r = 0.02f + (float)rIce.NextDouble() * 0.07f;
                var q = Quaternion.Euler((float)rIce.NextDouble() * 40f - 20f, (float)rIce.NextDouble() * 360f, (float)rIce.NextDouble() * 40f - 20f);
                B("Ice", g, bucketAt + new Vector3(Mathf.Cos(a) * r, 0.14f + (float)rIce.NextDouble() * 0.025f, Mathf.Sin(a) * r), Vector3.one * 0.028f, glass, q);
            }
            var bucketBottle = Lathe("amb_bottle", BottleProfile);
            MeshObj("Bucket_Bottle", g, bucketBottle, green, bucketAt + new Vector3(-0.035f, 0.016f, -0.02f), Quaternion.Euler(8f, 0f, -6f), Vector3.one, true);
            MeshObj("Bucket_Bottle", g, bucketBottle, brown, bucketAt + new Vector3(0.04f, 0.016f, 0.03f), Quaternion.Euler(-6f, 0f, 8f), Vector3.one, true);
            // sesion 25: 15 cm mas hacia el cliente; la registradora nueva tiene el visor adelante y el cuenco quedaba metido en ella
            var bowlM = Lathe("amb_peanut_bowl", new[] { new Vector2(0f, 0f), new Vector2(0.04f, 0f), new Vector2(0.04f, 0f), new Vector2(0.042f, 0.008f), new Vector2(0.06f, 0.02f), new Vector2(0.078f, 0.038f), new Vector2(0.086f, 0.05f), new Vector2(0.084f, 0.054f), new Vector2(0.079f, 0.05f), new Vector2(0.07f, 0.036f), new Vector2(0.05f, 0.018f), new Vector2(0.03f, 0.012f), new Vector2(0f, 0.011f) });
            var bowlAt = new Vector3(2.95f, top, bz - 0.4f);
            MeshObj("Peanut_Bowl", g, bowlM, Mat("Bowl", new Color(0.6f, 0.15f, 0.1f), 0.72f), bowlAt, Quaternion.identity, Vector3.one, true);
            var nuts = Mat("Peanuts", new Color(0.72f, 0.52f, 0.3f), 0.25f);
            MeshObj("Peanuts", g, PeanutHeap("amb_peanuts", 70, 17), nuts, bowlAt, Quaternion.identity, Vector3.one);
            // cama de mani bajo el monton (si no, entre los granos se veia el fondo del cuenco): domo dentro de la pared interior
            MeshObj("Peanuts", g, Lathe("amb_peanut_bed", new[] { new Vector2(0.054f, 0.032f), new Vector2(0.035f, 0.038f), new Vector2(0.015f, 0.041f), new Vector2(0f, 0.042f) }), nuts, bowlAt, Quaternion.identity, Vector3.one);
            // servilletero de chapa: base, dos placas y las servilletas paradas que asoman arriba y por los costados
            var napkin = Mat("Napkin", new Color(0.95f, 0.95f, 0.92f), 0.1f);
            B("Napkin_Holder", g, new Vector3(3.4f, top + 0.004f, bz), new Vector3(0.15f, 0.008f, 0.07f), chrome);
            foreach (float dz in new[] { -0.031f, 0.031f }) B("Napkin_Holder", g, new Vector3(3.4f, top + 0.056f, bz + dz), new Vector3(0.14f, 0.096f, 0.004f), chrome);
            B("Napkins", g, new Vector3(3.4f, top + 0.068f, bz), new Vector3(0.13f, 0.12f, 0.054f), napkin);
            // sesion 25: hacia el cliente; en (3,75, bz - 0,2) quedaba metido en la base de la torre de canillas (x 3,8, z 8,97)
            Ashtray("Ashtray_Bar", new Vector3(3.6f, top, bz - 0.42f), 30f, true);
            // mesas (tapa a 0,82 m; la del vaso senuelo queda limpia para que el vaso se lea)
            // sesion 25: botella de una pieza con hombro, cuello y pico (antes dos cilindros, uno sobre el otro); mismo alto (0,33 m)
            var bottleM = Lathe("amb_bottle", BottleProfile);
            void Bottle(Vector3 p, Material m) => MeshObj("Bottle", g, bottleM, m, p, Quaternion.identity, Vector3.one, true);
            void Pint(Vector3 p, float fill)
            {
                MeshObj("Pint", g, pintM, glass, p, Quaternion.identity, Vector3.one);
                if (fill > 0f) MeshObj("Pint_Beer", g, BeerIn($"amb_pint_beer_{Mathf.RoundToInt(fill * 100f)}", 0.013f + 0.13f * fill), beer, p, Quaternion.identity, Vector3.one);
            }
            float tt = 0.825f;
            Bottle(new Vector3(-4.3f, tt, 2.45f), brown); Bottle(new Vector3(-4.15f, tt, 2.75f), green); Pint(new Vector3(-4.55f, tt, 2.8f), 0.3f);
            Ashtray("Ashtray", new Vector3(-4.9f, tt, 2.75f), 200f, true);
            Bottle(new Vector3(-7.1f, tt, 4.2f), brown); Pint(new Vector3(-7.25f, tt, 4.6f), 0f);
            Bottle(new Vector3(7.4f, tt, 4.05f), green); Bottle(new Vector3(7.55f, tt, 4.0f), brown); Pint(new Vector3(7.3f, tt, 4.45f), 0.6f);
            Lying("Bottle_Fallen", g, bottleM, brown, new Vector3(7.75f, 0f, 4.35f), tt, 60f, 0.328f, 0.036f, 0.036f);
            Ashtray("Ashtray", new Vector3(7.95f, tt, 4.05f), 110f, false);
        }

        // =====================================================================================================  afuera
        static void Exterior(float hx, float doorZ, float doorX)
        {
            var g = Group("Exterior");
            float outer = doorZ - 0.1f;
            var iron = Mat("Iron_Dark", new Color(0.08f, 0.08f, 0.09f), 0.4f, 0.6f);
            var galv = Mat("Galvanized", new Color(0.45f, 0.47f, 0.48f), 0.45f, 0.8f);
            // ---- mugre bajo las ventanas y en el zocalo (marcas de agua sobre el revoque)
            var grime = Mat("Facade_Grime", new Color(0.55f, 0.5f, 0.45f), 0.08f, 0f, Grime(), new Vector2(4f, 1f));
            foreach (var x in new[] { doorX - 4.8f, doorX + 4.8f })
                B("Stain", g, new Vector3(x, 0.78f, outer - 0.004f), new Vector3(1.6f, 0.55f, 0.002f), grime);
            // ---- canio de desague y aire acondicionado con su goteo
            Cyl("Downpipe", g, new Vector3(hx - 0.15f, 1.55f, outer - 0.1f), 0.05f, 3.1f, galv);
            Cyl("Downpipe_Shoe", g, new Vector3(hx - 0.15f, 0.08f, outer - 0.2f), 0.05f, 0.22f, galv, Quaternion.Euler(-50f, 0f, 0f));
            foreach (var y in new[] { 0.6f, 1.6f, 2.6f }) B("Pipe_Clamp", g, new Vector3(hx - 0.15f, y, outer - 0.06f), new Vector3(0.14f, 0.03f, 0.1f), iron);
            var ac = new Vector3(doorX + 7.0f, 2.55f, outer - 0.25f);
            B("AC_Unit", g, ac, new Vector3(0.8f, 0.5f, 0.4f), Mat("AC_Casing", new Color(0.78f, 0.78f, 0.75f), 0.3f));
            Cyl("AC_Fan_Grille", g, ac + new Vector3(0.12f, 0f, -0.205f), 0.17f, 0.01f, Mat("AC_Grille", new Color(0.2f, 0.2f, 0.21f), 0.3f), Quaternion.Euler(90f, 0f, 0f));
            foreach (var s in new[] { -1f, 1f }) B("AC_Bracket", g, ac + new Vector3(s * 0.3f, -0.28f, 0.05f), new Vector3(0.04f, 0.04f, 0.45f), iron);
            Cyl("AC_Drip", g, ac + new Vector3(-0.3f, -0.4f, 0f), 0.006f, 0.3f, Mat("AC_Drip_Pipe", new Color(0.85f, 0.85f, 0.82f), 0.3f));
            // ---- afiches pegados (uno encima de otro, torcidos) a la izquierda de la puerta
            var posters = new[] { PosterCarnival(), PosterBeer(), PosterTango(), PosterFootball() };
            var rp = new System.Random(31);
            for (int i = 0; i < 4; i++)
            {
                float x = doorX - 7.6f + i * 0.5f, y = 1.35f + (float)rp.NextDouble() * 0.25f, ang = -6f + (float)rp.NextDouble() * 12f;
                B("Street_Poster", g, new Vector3(x, y, outer - 0.004f - i * 0.002f), new Vector3(0.5f, 0.75f, 0.002f), Mat("Street_Poster_" + i, Color.white * 0.85f, 0.1f, 0f, posters[i]), Quaternion.Euler(0f, 0f, ang));
            }
            // ---- arbol de vereda (platano) con su cantero, lejos del recorrido hacia la camioneta
            {
                var t = Group("Street_Tree", g); var p = new Vector3(-5.6f, 0f, doorZ - 5.6f);
                B("Tree_Pit", t, p + Vector3.up * 0.008f, new Vector3(1.1f, 0.016f, 1.1f), Mat("Soil", new Color(0.1f, 0.07f, 0.05f), 0.1f));
                foreach (var s in new[] { -1f, 1f })
                {
                    B("Pit_Edge", t, p + new Vector3(s * 0.55f, 0.03f, 0f), new Vector3(0.08f, 0.06f, 1.18f), Mat("Curb_Stone", new Color(0.5f, 0.48f, 0.45f), 0.15f));
                    B("Pit_Edge", t, p + new Vector3(0f, 0.03f, s * 0.55f), new Vector3(1.18f, 0.06f, 0.08f), Mat("Curb_Stone", new Color(0.5f, 0.48f, 0.45f), 0.15f));
                }
                var bark = Mat("Bark", Color.white, 0.15f, 0f, Bark(), new Vector2(1f, 2f));
                var trunk = Cyl("Trunk", t, p + new Vector3(0.05f, 1.6f, 0f), 0.15f, 3.2f, bark, Quaternion.Euler(0f, 0f, -3f)); trunk.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
                Cyl("Branch", t, p + new Vector3(0.5f, 3.3f, 0.2f), 0.08f, 1.4f, bark, Quaternion.Euler(20f, 0f, -40f));
                Cyl("Branch", t, p + new Vector3(-0.4f, 3.4f, -0.2f), 0.07f, 1.3f, bark, Quaternion.Euler(-25f, 0f, 35f));
                var leaves = Mat("Tree_Leaves", Color.white, 0.25f, 0f, Foliage(), new Vector2(3f, 3f));
                var rt = new System.Random(8);
                var leavesDark = Mat("Tree_Leaves_Dark", new Color(0.7f, 0.75f, 0.7f), 0.2f, 0f, Foliage(), new Vector2(3f, 3f));
                for (int i = 0; i < 22; i++)
                {   // copa irregular: muchos bollos chicos en un elipsoide achatado, mas oscuros abajo
                    var d = RandomIn(rt); d.y *= 0.55f;
                    var c = p + new Vector3(0.1f, 4.4f, 0f) + Vector3.Scale(d, new Vector3(1.7f, 1.3f, 1.6f));
                    float s = 0.7f + (float)rt.NextDouble() * 0.7f;
                    var leafBall = Ball("Canopy", t, c, new Vector3(s, s * 0.8f, s), d.y < 0f ? leavesDark : leaves, Quaternion.Euler(0f, (float)rt.NextDouble() * 360f, 0f));
                    leafBall.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
                }
                var col = new GameObject("Trunk_Collision"); col.transform.SetParent(t, false); col.transform.position = p + Vector3.up * 1f;
                var cc = col.AddComponent<CapsuleCollider>(); cc.radius = 0.18f; cc.height = 2f;
            }
            // ---- bolsas de basura junto al contenedor
            var bag = Mat("Trash_Bag", new Color(0.03f, 0.03f, 0.035f), 0.75f);
            Ball("Trash_Bag", g, new Vector3(-9.2f, 0.25f, -4.9f), new Vector3(0.55f, 0.5f, 0.5f), bag);
            Ball("Trash_Bag", g, new Vector3(-8.8f, 0.22f, -4.4f), new Vector3(0.5f, 0.44f, 0.48f), bag, Quaternion.Euler(0, 30, 10));
            Ball("Trash_Bag", g, new Vector3(-9.0f, 0.6f, -4.7f), new Vector3(0.42f, 0.38f, 0.4f), bag);
            // ---- charcos: sesion 25, los hace BarShell.Puddles (forma irregular, borde mojado, reflejo recortado); antes eran
            //      tres discos opacos de borde duro aca
            // ---- autos estacionados en la vereda de enfrente
            void Car(Vector3 p, float yaw, Color paint)
            {
                var c = Group("Parked_Car", g); c.position = p; c.rotation = Quaternion.Euler(0f, yaw, 0f);
                var body = Mat("Car_Paint_" + ColorUtility.ToHtmlStringRGB(paint), paint, 0.7f, 0.3f);
                var glassC = Mat("Car_Glass", new Color(0.03f, 0.04f, 0.06f), 0.95f, 0.3f);
                var tire = Mat("Tire", new Color(0.04f, 0.04f, 0.045f), 0.15f);
                Vector3 P(float x, float y, float z) => c.TransformPoint(new Vector3(x, y, z));
                var r = c.rotation;
                B("Body", c, P(0f, 0.55f, 0f), new Vector3(4.1f, 0.6f, 1.72f), body, r);
                B("Cabin", c, P(-0.25f, 1.1f, 0f), new Vector3(2.1f, 0.52f, 1.56f), body, r);
                B("Glass_Side", c, P(-0.25f, 1.12f, 0f), new Vector3(1.95f, 0.38f, 1.58f), glassC, r);
                B("Glass_Front", c, P(0.83f, 1.08f, 0f), new Vector3(0.05f, 0.42f, 1.46f), glassC, r * Quaternion.Euler(0f, 0f, 35f));
                B("Bumper_F", c, P(2.08f, 0.38f, 0f), new Vector3(0.1f, 0.16f, 1.76f), iron, r);
                B("Bumper_R", c, P(-2.08f, 0.38f, 0f), new Vector3(0.1f, 0.16f, 1.76f), iron, r);
                foreach (var sx in new[] { -1.35f, 1.35f }) foreach (var sz in new[] { -0.82f, 0.82f })
                        Cyl("Wheel", c, P(sx, 0.32f, sz), 0.32f, 0.2f, tire, r * Quaternion.Euler(90f, 0f, 0f));
                foreach (var sz in new[] { -0.65f, 0.65f })
                {
                    B("Tail", c, P(-2.07f, 0.65f, sz), new Vector3(0.04f, 0.12f, 0.25f), Glow("Car_Tail_Off", new Color(0.6f, 0.05f, 0.04f), 0.5f), r);
                    B("Head", c, P(2.07f, 0.65f, sz), new Vector3(0.04f, 0.12f, 0.28f), Mat("Car_Head_Off", new Color(0.8f, 0.8f, 0.75f), 0.9f), r);
                }
                Solid(c, P(0f, 0.75f, 0f), new Vector3(4.2f, 1.5f, 1.8f), r);
            }
            Car(new Vector3(-7.5f, 0f, -18.9f), 0f, new Color(0.15f, 0.32f, 0.36f));
            Car(new Vector3(7.8f, 0f, -18.9f), 180f, new Color(0.42f, 0.1f, 0.1f));
            Car(new Vector3(14.5f, 0f, -18.9f), 0f, new Color(0.7f, 0.68f, 0.62f));
            // ---- azotea: tanque de agua y respiraderos (se ven desde lejos y en la vista general)
            {
                var roofY = 3.12f; var p = new Vector3(-5.5f, roofY, 6.5f);
                var tank = Mat("Water_Tank", new Color(0.18f, 0.2f, 0.22f), 0.35f);
                foreach (var sx in new[] { -0.5f, 0.5f }) foreach (var sz in new[] { -0.5f, 0.5f }) B("Tank_Leg", g, p + new Vector3(sx, 0.3f, sz), new Vector3(0.06f, 0.6f, 0.06f), iron);
                Cyl("Tank", g, p + Vector3.up * 1.15f, 0.7f, 1.1f, tank);
                Cyl("Tank_Lid", g, p + Vector3.up * 1.74f, 0.72f, 0.08f, tank);
                Cyl("Vent", g, new Vector3(3.5f, roofY + 0.4f, 4.0f), 0.12f, 0.8f, galv);
                Ball("Vent_Cap", g, new Vector3(3.5f, roofY + 0.85f, 4.0f), new Vector3(0.36f, 0.14f, 0.36f), galv);
                B("Roof_Parapet_Front", g, new Vector3(0f, roofY + 0.25f, outer + 0.05f), new Vector3(hx * 2f + 0.4f, 0.5f, 0.2f), Mat("Parapet", new Color(0.2f, 0.17f, 0.15f), 0.15f));
            }
        }

        // =====================================================================================================  bruma
        static void Haze()
        {
            var g = Group("Haze");
            var cone = OpenCone();
            void Shaft(string n, Vector3 apex, Vector3 target, float radius, Material m)
            {
                var dir = target - apex; float len = dir.magnitude;
                MeshObj(n, g, cone, m, apex, Quaternion.FromToRotation(Vector3.down, dir.normalized), new Vector3(radius, len, radius));
            }
            var warm = HazeMat("Haze_Warm", Tungsten, 0.07f);
            var warmSoft = HazeMat("Haze_Warm_Soft", Tungsten, 0.045f);
            var magenta = HazeMat("Haze_Magenta", new Color(0.85f, 0.25f, 1f), 0.08f);
            var sodium = HazeMat("Haze_Sodium", Sodium, 0.05f);
            Shaft("Shaft_Bar_A", new Vector3(3.2f, 2.9f, 8.3f), new Vector3(3.2f, 1.08f, 7.6f), 0.9f, warm);
            Shaft("Shaft_Bar_B", new Vector3(5.8f, 2.9f, 8.3f), new Vector3(5.8f, 1.08f, 7.6f), 0.9f, warm);
            foreach (var p in new[] { new Vector3(-4.2f, 2.0f, 6.2f), new Vector3(-4.5f, 2.0f, 2.6f), new Vector3(-6.8f, 2.0f, 4.4f), new Vector3(7.6f, 2.0f, 4.2f) })
                Shaft("Shaft_Pendant", p + Vector3.down * 0.05f, new Vector3(p.x, 0.82f, p.z), 0.95f, warmSoft);
            Shaft("Shaft_Karaoke", new Vector3(-7f, 2.85f, 6.6f), new Vector3(-7.4f, 0.25f, 8.6f), 1.5f, magenta);
            Shaft("Shaft_Street", new Vector3(3.45f, 4.15f, -8.3f), new Vector3(2.2f, 0f, -9.8f), 3.0f, sodium);
            // polvo en suspension que brilla al cruzar la luz de la barra
            void Dust(string n, Vector3 center, Vector3 size, float rate, Color c)
            {
                var go = new GameObject(n); go.transform.SetParent(g, false); go.transform.position = center;
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main; main.loop = true; main.prewarm = true; main.startLifetime = 9f; main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.005f, 0.011f); main.maxParticles = 400; main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startColor = c; main.playOnAwake = true;
                var em = ps.emission; em.rateOverTime = rate;
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = size;
                var noise = ps.noise; noise.enabled = true; noise.strength = 0.06f; noise.frequency = 0.25f; noise.scrollSpeed = 0.05f;
                var col = ps.colorOverLifetime; col.enabled = true;
                var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
                col.color = gr;
                var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = HazeMat("Dust_Mote", Color.white, 0.9f, SoftDot());
                r.renderMode = ParticleSystemRenderMode.Billboard; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            }
            Dust("Dust_Bar", new Vector3(4.5f, 1.95f, 8.2f), new Vector3(3.8f, 1.5f, 1.0f), 7f, new Color(1f, 0.8f, 0.55f, 0.55f));
                    }
    }
}
