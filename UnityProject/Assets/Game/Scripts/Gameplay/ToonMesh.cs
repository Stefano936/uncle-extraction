using System.Collections.Generic;
using UnityEngine;

namespace UncleExtraction
{
    /// Mallas suaves generadas por codigo para los personajes (sesion 25). Con UV y tangentes (la trama de la tela se ve) y la
    /// costura de cada superficie de revolucion soldada (sin la linea vertical que deja RecalculateNormals).
    public static class ToonMesh
    {
        /// Superficie por anillos, de abajo hacia arriba: (y, radio x, radio z, corrimiento z). 'square': 2 = elipse, mas = cuadrado.
        public static Mesh Loft(string name, Vector4[] rings, int seg = 24, int sub = 4, float square = 2f)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); int rows = 0, n = rings.Length; float e = 2f / square;
            void Row(Vector4 r, float w)
            {
                for (int i = 0; i <= seg; i++)
                {
                    float q = 2f * Mathf.PI * (i % seg) / seg, s = Mathf.Sin(q), c = Mathf.Cos(q);
                    v.Add(new Vector3(Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e) * r.y, r.x, Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * r.z + r.w)); uv.Add(new Vector2(i / (float)seg, w));
                }
                rows++;
            }
            for (int k = 0; k < n - 1; k++)
            {
                Vector4 p0 = rings[Mathf.Max(0, k - 1)], p1 = rings[k], p2 = rings[k + 1], p3 = rings[Mathf.Min(n - 1, k + 2)];
                for (int j = 0; j < sub; j++)
                {
                    float u = j / (float)sub, u2 = u * u, u3 = u2 * u;
                    var r = 0.5f * ((2f * p1) + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (3f * p1 - p0 - 3f * p2 + p3) * u3);
                    r.y = Mathf.Max(0.0005f, r.y); r.z = Mathf.Max(0.0005f, r.z); Row(r, (k + u) / (n - 1));
                }
            }
            Row(rings[n - 1], 1f);
            return Done(name, v, uv, Quads(seg, rows, false), seg, rows);
        }

        public static Mesh Ellipsoid(string name, Vector3 r, int seg = 20, int rings = 14, System.Func<Vector3, float> shape = null)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>();
            for (int j = 0; j <= rings; j++)
            {
                float p = Mathf.PI * (1f - j / (float)rings); // de abajo hacia arriba, como Loft
                for (int i = 0; i <= seg; i++)
                {
                    float q = 2f * Mathf.PI * (i % seg) / seg;
                    var d = new Vector3(Mathf.Sin(p) * Mathf.Sin(q), Mathf.Cos(p), Mathf.Sin(p) * Mathf.Cos(q));
                    v.Add(Vector3.Scale(d, r) * (shape != null ? shape(d) : 1f)); uv.Add(new Vector2(i / (float)seg, j / (float)rings));
                }
            }
            return Done(name, v, uv, Quads(seg, rings + 1, false), seg, rings + 1);
        }

        /// Segmento de miembro a lo largo de +z, de 0 a 1 (se escala al largo real), con puntas redondeadas y radio r0 -> r1.
        public static Mesh Limb(string name, float r0, float r1, float length, int seg = 16)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); const int cap = 5; int rows = 0;
            void Row(float z, float r) { for (int i = 0; i <= seg; i++) { float q = 2f * Mathf.PI * (i % seg) / seg; v.Add(new Vector3(Mathf.Sin(q) * r, Mathf.Cos(q) * r, z / length)); uv.Add(new Vector2(i / (float)seg, z / length)); } rows++; }
            for (int j = 0; j <= cap; j++) { float a = Mathf.PI * 0.5f * j / cap; Row(-Mathf.Cos(a) * r0, Mathf.Max(0.0005f, Mathf.Sin(a) * r0)); }
            for (int j = 1; j < 4; j++) { float u = j / 4f; Row(u * length, Mathf.Lerp(r0, r1, u)); }
            for (int j = cap; j >= 0; j--) { float a = Mathf.PI * 0.5f * j / cap; Row(length + Mathf.Cos(a) * r1, Mathf.Max(0.0005f, Mathf.Sin(a) * r1)); }
            return Done(name, v, uv, Quads(seg, rows, true), seg, rows);
        }

        /// Cordon por puntos (cejas, boca, marcos de anteojos, cordones). 'taper': radio relativo en las puntas.
        public static Mesh Tube(string name, Vector3[] path, float r, int sides = 8, bool closed = false, float taper = 1f)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); int n = path.Length, rows = closed ? n + 1 : n;
            for (int i = 0; i < rows; i++)
            {
                Vector3 p = path[i % n], a = closed ? path[(i + n - 1) % n] : path[Mathf.Max(0, i - 1)], b = closed ? path[(i + 1) % n] : path[Mathf.Min(n - 1, i + 1)];
                // curva plana en xy (marcos): referencia +z para que la seccion no gire al pasar por la vertical
                var f = (b - a).normalized; var x = Vector3.Cross(closed ? Vector3.forward : Vector3.up, f); if (x.sqrMagnitude < 1e-3f) x = Vector3.Cross(Vector3.forward, f); x.Normalize(); var y = Vector3.Cross(f, x);
                float u = i / (float)(rows - 1), rr = closed ? r : r * Mathf.Lerp(taper, 1f, Mathf.Sin(Mathf.PI * u));
                for (int k = 0; k <= sides; k++) { float q = 2f * Mathf.PI * (k % sides) / sides; v.Add(p + (x * Mathf.Sin(q) + y * Mathf.Cos(q)) * rr); uv.Add(new Vector2(k / (float)sides, u)); }
            }
            var t = Quads(sides, rows, true);
            if (!closed)
            {
                int s0 = v.Count; v.Add(path[0]); uv.Add(Vector2.zero); int s1 = v.Count; v.Add(path[n - 1]); uv.Add(Vector2.one);
                int last = (rows - 1) * (sides + 1);
                for (int k = 0; k < sides; k++) { t.Add(s0); t.Add(k); t.Add(k + 1); t.Add(s1); t.Add(last + k + 1); t.Add(last + k); }
            }
            return Done(name, v, uv, t, sides, rows);
        }

        /// Grilla de caras entre filas. 'flip': filas que avanzan hacia +z (miembros y cordones) en vez de hacia +y; la cara siempre
        /// mira hacia afuera (cross(b-a, c-a), convencion de Unity).
        static List<int> Quads(int seg, int rows, bool flip)
        {
            var t = new List<int>(seg * rows * 6);
            for (int j = 0; j < rows - 1; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = j * (seg + 1) + i, b = a + seg + 1;
                    if (flip) { t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1); }
                    else { t.Add(a); t.Add(a + 1); t.Add(b); t.Add(a + 1); t.Add(b + 1); t.Add(b); }
                }
            return t;
        }

        static Mesh Done(string name, List<Vector3> v, List<Vector2> uv, List<int> t, int seg, int rows)
        {
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals();
            var nr = m.normals;
            for (int j = 0; j < rows; j++) { int a = j * (seg + 1), b = a + seg; nr[a] = nr[b] = (nr[a] + nr[b]).normalized; }
            m.normals = nr; m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }
    }
}
