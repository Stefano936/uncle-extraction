using UnityEngine;

namespace UncleExtraction
{
    /// Sesion 22: por donde vuelve caminando a su lugar cuando esta suelto dentro del bar. Antes iba en linea recta y quedaba
    /// caminando contra mesas, banquetas, el carrito o la barricada de Ruta estrecha.
    /// Grilla de 0,2 m con lo que no se mueve (se arma una vez por ronda) mas el carrito donde este; se busca el camino desde su
    /// lugar y apunta al punto mas lejano del camino que ve libre. Con la linea libre va derecho, como siempre. Si el carrito
    /// tapa el unico paso, o no avanza en 1,5 s, va igual y lo empuja. Los jugadores no cuentan: ponerse adelante sigue sirviendo para frenarlo.
    /// Solo anfitrion y solo caminando: la fuerza con la que tira al agarrarlo no cambia. -ueOldHomeRoute: como antes (comparar).
    public class UncleRoute
    {
        public static bool Enabled = !QaArgs.Has("-ueOldHomeRoute");
        const float Cell = 0.2f, Radius = 0.34f, CartRadius = 0.45f; const int W = 120, H = 72, Far = int.MaxValue;
        readonly bool[] solid = new bool[W * H], block = new bool[W * H]; readonly int[] dist = new int[W * H], queue = new int[W * H];
        readonly Collider[] hits = new Collider[24];
        float x0, z0, changedAt, nextAt, calledAt = -9f, markTime, pushUntil; Vector3 markAt; int seenRound = -1, builtRound = -2; ChallengeMode seenMode; Vector3 target; bool ready;
        static readonly int[] Dx = { 1, -1, 0, 0, 1, 1, -1, -1 }, Dz = { 0, 0, 1, -1, 1, -1, 1, -1 };
        /// Milisegundos del ultimo armado de la grilla y de la ultima busqueda (registro de pruebas).
        public float BuildMs { get; private set; }
        public float SearchMs { get; private set; }
        public Vector3 Target => target;

        /// Cada cuadro en el anfitrion: rearma la grilla poco despues de cada reinicio (la barricada se monta en ese momento).
        public void Tick(LevelLayout L)
        {
            var r = RoundDirector.Instance; if (!Enabled || !L || !r) return;
            if (r.Restarts != seenRound || r.CurrentChallenge != seenMode) { seenRound = r.Restarts; seenMode = r.CurrentChallenge; changedAt = Time.time; ready = false; builtRound = -2; }
            if (builtRound == seenRound || Time.time - changedAt < 0.3f) return;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            x0 = L.doorX - W * Cell * 0.5f; z0 = L.doorZ + 0.2f;
            for (int i = 0; i < W * H; i++) solid[i] = Touches(i, null, Radius);
            builtRound = seenRound; ready = true; nextAt = pushUntil = 0f; BuildMs = (float)sw.Elapsed.TotalMilliseconds;
        }

        /// Punto hacia el que caminar desde 'p' para llegar a 'home'.
        public Vector3 Toward(Vector3 p, Vector3 home)
        {
            if (!Enabled || !ready) return home;
            if (Time.time < nextAt) return target;
            nextAt = Time.time + 0.2f; var sw = System.Diagnostics.Stopwatch.StartNew();
            // no avanza (rozo el carrito y el camino se abre y se cierra): por 3 s no lo esquiva, va y lo empuja
            if (Time.time - calledAt > 0.5f) pushUntil = 0f; // empieza a caminar de nuevo
            if (Time.time - calledAt > 0.5f || Flat(p - markAt).magnitude > 0.3f) { markAt = p; markTime = Time.time; }
            else if (Time.time - markTime > 1.5f) { pushUntil = Time.time + 3f; markTime = Time.time; }
            calledAt = Time.time;
            System.Array.Copy(solid, block, block.Length); if (Time.time >= pushUntil) StampCart();
            if (!Search(p, home, out target)) { System.Array.Copy(solid, block, block.Length); if (!Search(p, home, out target)) target = home; }
            SearchMs = (float)sw.Elapsed.TotalMilliseconds; return target;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        Vector3 At(int i) => new Vector3(x0 + (i % W + 0.5f) * Cell, 0f, z0 + (i / W + 0.5f) * Cell);
        int Index(Vector3 p) { int x = Mathf.FloorToInt((p.x - x0) / Cell), z = Mathf.FloorToInt((p.z - z0) / Cell); return x < 0 || z < 0 || x >= W || z >= H ? -1 : z * W + x; }

        /// 'cart' null: algo fijo (sin cuerpo fisico); si no, el carrito.
        bool Touches(int i, Rigidbody cart, float radius)
        {
            Vector3 c = At(i); int n = Physics.OverlapCapsuleNonAlloc(c + Vector3.up * (0.1f + radius), c + Vector3.up * 1.3f, radius, hits, ~0, QueryTriggerInteraction.Ignore);
            for (int k = 0; k < n; k++) if (hits[k].attachedRigidbody == cart) return true;
            return false;
        }
        void StampCart()
        {
            var cart = TransportCart.Instance; var rb = cart ? cart.GetComponent<Rigidbody>() : null; if (!rb) return;
            for (float x = -1.8f; x <= 1.8f; x += Cell) for (float z = -1.8f; z <= 1.8f; z += Cell)
            { int i = Index(rb.position + new Vector3(x, 0f, z)); if (i >= 0 && !block[i] && Touches(i, rb, CartRadius)) block[i] = true; }
        }

        /// La celda libre mas cercana (pegado a un mueble, la propia queda ocupada). 'reach': solo las que llegan a su lugar.
        int Nearest(Vector3 p, bool reach)
        {
            int best = -1; float bd = 1.2f;
            for (float x = -1.2f; x <= 1.2f; x += Cell) for (float z = -1.2f; z <= 1.2f; z += Cell)
            {
                int i = Index(p + new Vector3(x, 0f, z)); if (i < 0 || block[i] || reach && dist[i] == Far) continue;
                Vector3 d = At(i) - p; d.y = 0f; if (d.magnitude < bd) { bd = d.magnitude; best = i; }
            }
            return best;
        }

        bool Search(Vector3 p, Vector3 home, out Vector3 to)
        {
            to = home; p.y = home.y = 0f; int goal = Nearest(home, false); if (goal < 0) return false;
            for (int i = 0; i < dist.Length; i++) dist[i] = Far;
            int head = 0, tail = 0; dist[goal] = 0; queue[tail++] = goal;
            while (head < tail) { int c = queue[head++]; for (int k = 0; k < 8; k++) { int n = Step(c, k); if (n >= 0 && dist[n] == Far) { dist[n] = dist[c] + 1; queue[tail++] = n; } } }
            int s = Nearest(p, true); if (s < 0) return false;
            Vector3 from = At(s); if (Vector3.Distance(from, p) > 0.25f) { to = from; return true; } // primero despegarse del mueble
            if (Clear(from, home)) return true;
            int at = s, seen = s;
            while (at != goal)
            {
                int next = -1; float nd = float.MaxValue;
                for (int k = 0; k < 8; k++) { int n = Step(at, k); if (n < 0 || dist[n] >= dist[at]) continue; float d = (At(n) - home).sqrMagnitude; if (d < nd) { nd = d; next = n; } }
                if (next < 0) break;
                at = next; if (Clear(from, At(at))) seen = at;
            }
            to = At(seen); return true;
        }
        /// Vecina libre en la direccion k, sin cortar esquinas en diagonal; -1 si no hay.
        int Step(int c, int k)
        {
            int x = c % W + Dx[k], z = c / W + Dz[k]; if (x < 0 || z < 0 || x >= W || z >= H) return -1;
            int n = z * W + x; return block[n] || k > 3 && (block[c / W * W + x] || block[z * W + c % W]) ? -1 : n;
        }
        bool Clear(Vector3 a, Vector3 b)
        {
            int n = Mathf.CeilToInt(Vector3.Distance(a, b) / (Cell * 0.5f));
            for (int k = 1; k < n; k++) { int i = Index(Vector3.Lerp(a, b, k / (float)n)); if (i < 0 || block[i]) return false; }
            return true;
        }
    }
}
