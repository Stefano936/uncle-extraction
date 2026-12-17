using UnityEngine;

namespace UncleExtraction
{
    /// Karaoke (sesion 17, 4.2): condicion inicial distinta. El tio arranca en la tarima del karaoke, aferrado a su baranda,
    /// al otro lado del salon; su «casa» (adonde vuelve si se escapa) pasa a ser la tarima. Mismo tio, misma masa.
    public enum ChallengeMode : byte { Standard = 0, NoCart = 1, Narrow = 2, Karaoke = 3 }

    /// Desafios opcionales en el mismo bar (sesion 15). La ronda estandar sigue siendo la principal.
    /// - Sin carrito: el carrito queda guardado fuera de juego (cinemático, lejos); hay que arrastrarlo.
    /// - Ruta estrecha: una barricada de cajones de cerveza cruza el salon (z = 4) y deja un unico paso de 1,2 m (el carrito
    ///   mide 0,95 m): con carrito hay que apuntar bien; arrastrando, el desvio cambia el plan. Es estatica y se arma igual en
    ///   todos los pares a partir del modo replicado, asi que no necesita objetos de red.
    /// El autopiloto (pruebas) usa la ruta alternativa por el paso.
    public class Challenges : MonoBehaviour, IResettable
    {
        public static Challenges Instance { get; private set; }
        ChallengeMode applied = (ChallengeMode)255; GameObject barricade; Vector3[] stdDragPath, stdCartPath;

        public static readonly Vector3[] NarrowDragPath = { new Vector3(3.6f, 0, 6.2f), new Vector3(0.8f, 0, 5.6f), new Vector3(-2.6f, 0, 5.3f), new Vector3(-2.6f, 0, 2.6f), new Vector3(-1.2f, 0, 1.4f), new Vector3(0, 0, -1.0f), new Vector3(0, 0, -3.5f), new Vector3(0, 0, -6.5f), new Vector3(0, 0, -8.3f), new Vector3(0, 0, -10.6f) };
        // segmentos [xMin, xMax] de la barricada en z = 4; paso libre entre -3,2 y -2,0
        static readonly Vector2[] Segments = { new Vector2(-9f, -7.5f), new Vector2(-6.0f, -3.2f), new Vector2(-2.0f, 9f) };
        public const float BarricadeZ = 4.0f;

        void Awake() { Instance = this; }
        Venue venue;
        void OnDestroy() { venue?.Dispose(); if (Instance == this) Instance = null; }
        public void ResetState() { applied = (ChallengeMode)255; }

        int appliedRound = -1;
        public static readonly Vector3 CartStorage = new Vector3(16f, 0f, 16f);
        void Update()
        {
            var r = RoundDirector.Instance; if (!r) return;
            var mode = r.CurrentChallenge;
            // sesion 17: se vuelve a aplicar en CADA ronda (numero de ronda replicado) y en todos los pares, sin estado guardado
            // que pueda quedar viejo (antes «cartStored» impedia volver a guardar el carrito tras un reinicio en Sin carrito)
            if (mode != applied || r.Restarts != appliedRound) { Apply(mode); applied = mode; appliedRound = r.Restarts; }
            else if (mode == ChallengeMode.NoCart || r.Tour?.SkipCart == true) KeepStored();
            if (r.Tour != null && r.State == RoundState.Running && NpcBrain.Instance)
            {
                r.Tour.Tick(NpcBrain.Instance.transform.position, r.Elapsed);
                venue?.Tick(r.Elapsed);
            }
        }

        /// Sin carrito: en todos los pares el carrito no se ve, no choca y no se puede agarrar; el anfitrion lo deja guardado.
        static void SetCartPresent(TransportCart cart, bool present)
        {
            // con el modelo propio (Cart_Visual) las primitivas funcionales estan ocultas a proposito: solo se tocan las del modelo
            // sesion 21: con el entorno de la ruta, el modelo visible es Route_route_cart (RouteDressing)
            var visual = cart.transform.Find("Route_route_cart"); if (!visual) visual = cart.transform.Find("Cart_Visual");
            foreach (var r in cart.GetComponentsInChildren<Renderer>(true))
            {
                bool isVisual = visual ? r.transform.IsChildOf(visual) : r.gameObject.name != "Cart_Bed";
                if (isVisual) r.enabled = present;
            }
            foreach (var c in cart.GetComponentsInChildren<Collider>(true)) c.enabled = present;
            foreach (var s in cart.GetComponentsInChildren<GrabSocket>(true)) s.enabled = present;
        }
        void KeepStored()
        {
            var cart = TransportCart.Instance; if (!cart || !NetAuth.IsServer) return;
            if ((cart.transform.position - CartStorage).sqrMagnitude > 0.25f) Store(cart); // un reinicio lo devolvio al bar
        }
        static void Store(TransportCart cart)
        {
            var rb = cart.GetComponent<Rigidbody>();
            if (rb)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                    rb.isKinematic = true;
                }
                rb.position = CartStorage;
            }
            cart.transform.position = CartStorage; TransportCart.Teleport(cart, CartStorage, cart.transform.rotation);
        }

        public const int ModeCount = 4;
        public static readonly Vector3 KaraokeHome = new Vector3(-7.3f, 0f, 6.25f), KaraokeRailCenter = new Vector3(-7.3f, 0.95f, 7.38f);
        public static readonly Vector3[] KaraokeDragPath = { new Vector3(-6.6f, 0, 6.0f), new Vector3(-5.4f, 0, 5.2f), new Vector3(-2.9f, 0, 4.0f), new Vector3(-2.6f, 0, 2.6f), new Vector3(-1.2f, 0, 1.4f), new Vector3(0, 0, -1.0f), new Vector3(0, 0, -3.5f), new Vector3(0, 0, -6.5f), new Vector3(0, 0, -8.3f), new Vector3(0, 0, -10.6f) };
        GameObject karaoke; Transform karaokeHome; Collider stdRail; Transform stdHome; bool stdSaved;
        void ApplyStart(ChallengeMode mode, bool bar)
        {
            var npc = NpcBrain.Instance; var nb = npc ? npc.GetComponent<NpcBody>() : null; if (!npc || !nb) return;
            if (!stdSaved) { stdRail = npc.anchorRail; stdHome = npc.home; stdSaved = true; }
            bool kar = mode == ChallengeMode.Karaoke && bar;
            if (kar && !karaoke) BuildKaraoke();
            if (karaoke) karaoke.SetActive(kar);
            npc.anchorRail = kar ? karaoke.GetComponentInChildren<Collider>() : stdRail;
            npc.home = kar ? karaokeHome : stdHome;
            bool changed = nb.SetSpawnOverride(kar ? KaraokeHome : (Vector3?)null);
            if (changed && NetAuth.IsServer)
            {   // solo al cambiar de condicion: el reinicio ya lo deja en el inicio vigente
                npc.ReleaseAnchor("cambio de condicion inicial"); nb.ReleaseAllGrabs(ReleaseReason.Reset); nb.TeleportTo(nb.SpawnPosition, nb.SpawnRotation);
                Debug.Log($"[Challenge] tio al inicio {(kar ? "del karaoke" : "de la barra")} {nb.SpawnPosition}");
            }
        }
        void BuildKaraoke()
        {
            karaoke = new GameObject("Challenge_Karaoke");
            var brass = MatColor("Karaoke_Rail", new Color(0.8f, 0.62f, 0.3f), 0.8f);
            var rail = GameObject.CreatePrimitive(PrimitiveType.Cylinder); rail.name = "Karaoke_Rail"; rail.transform.SetParent(karaoke.transform, false);
            rail.transform.position = KaraokeRailCenter; rail.transform.rotation = Quaternion.Euler(0, 0, 90); rail.transform.localScale = new Vector3(0.06f, 1.1f, 0.06f);
            rail.GetComponent<Renderer>().sharedMaterial = brass;
            foreach (float dx in new[] { -1.0f, 1.0f })
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder); post.name = "Karaoke_Post"; post.transform.SetParent(karaoke.transform, false);
                post.transform.position = KaraokeRailCenter + new Vector3(dx, -0.475f, 0f); post.transform.localScale = new Vector3(0.05f, 0.475f, 0.05f);
                Destroy(post.GetComponent<Collider>()); post.GetComponent<Renderer>().sharedMaterial = brass;
            }
            var h = new GameObject("Karaoke_Home"); h.transform.SetParent(karaoke.transform, false); h.transform.position = KaraokeHome; karaokeHome = h.transform;
        }

        void Apply(ChallengeMode mode)
        {
            var L = LevelLayout.Current; bool bar = L && L.displayName == "The Last Round";
            if (L && stdDragPath == null) { stdDragPath = L.uncleDragPath; stdCartPath = L.cartPullPath; }
            ApplyStart(mode, bar);
            // barricada
            var tour = RoundDirector.Instance.Tour;
            if (decor) { decor.SetActive(false); Destroy(decor); }
            if (tour != null && bar)
            {
                if (tour.Index > 0 && venue?.Index != tour.Index)
                {
                    venue?.Dispose();
                    venue = new Venue(transform, tour.Index);
                }
                venue?.Reset();
                Dress(tour);
            }
            if (barricade) { barricade.SetActive(false); Destroy(barricade); barricade = null; }
            if ((mode == ChallengeMode.Narrow || tour?.Crates == true) && bar) barricade = BuildBarricade(tour != null);
            if (L) L.uncleDragPath = mode == ChallengeMode.Narrow && bar ? NarrowDragPath : mode == ChallengeMode.Karaoke && bar ? KaraokeDragPath : stdDragPath;
            // carrito: presente o guardado segun el modo de ESTA ronda
            var cart = TransportCart.Instance;
            if (cart)
            {
                bool stored = mode == ChallengeMode.NoCart || tour?.SkipCart == true;
                SetCartPresent(cart, !stored);
                if (NetAuth.IsServer)
                {
                    var rb = cart.GetComponent<Rigidbody>();
                    if (stored) Store(cart);
                    else if (rb)
                    {   // vuelve de Sin carrito (o el reinicio ya lo trajo): a su lugar de inicio si seguia guardado, y siempre con fisica
                        if ((cart.transform.position - CartStorage).sqrMagnitude < 1f) { rb.position = cart.SpawnPos; rb.rotation = cart.SpawnRot; cart.transform.SetPositionAndRotation(cart.SpawnPos, cart.SpawnRot); TransportCart.Teleport(cart, cart.SpawnPos, cart.SpawnRot); }
                        if (rb.isKinematic) { rb.isKinematic = false; rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                    }
                }
            }
            Debug.Log($"[Challenge] modo {mode}{((mode == ChallengeMode.Narrow || mode == ChallengeMode.Karaoke) && !bar ? " (solo existe en The Last Round)" : "")}");
        }

        GameObject decor;
        void Dress(NightRun tour)
        {
            decor = new GameObject("Night_" + (tour.Index + 1));
            decor.transform.SetParent(transform, false);
            var neon = MatColor("Route_" + tour.Index, tour.Current.neon, .35f);
            neon.EnableKeyword("_EMISSION");
            neon.SetColor("_EmissionColor", tour.Current.neon * 2.2f);
            for (int i = 0; i < 2; i++)
            {
                var p = i == 0 ? tour.Current.first : tour.Current.second;
                var ring = new GameObject("Bonus_" + i).transform;
                ring.SetParent(decor.transform, false);
                ring.position = new Vector3(p.x, .034f, p.y);
                bool narrow = tour.Crates && i == 0;
                if (narrow) ring.localScale = Vector3.one * .57f;
                tour.Place(i, ring);
                for (int arc = 0; arc < 5; arc++)
                {
                    var line = new GameObject("Inlay").AddComponent<LineRenderer>();
                    line.transform.SetParent(ring, false);
                    line.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    line.alignment = LineAlignment.TransformZ;
                    line.useWorldSpace = false;
                    line.generateLightingData = true;
                    line.sharedMaterial = neon;
                    line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    line.widthMultiplier = arc == 4 ? .022f : .073f;
                    int n = arc == 4 ? 64 : 16;
                    line.positionCount = n + 1;
                    float radius = arc == 4 ? .81f : .95f;
                    for (int j = 0; j <= n; j++)
                    {
                        float angle = (arc * 90 + (arc == 4 ? 360f : 78f) * j / n) * Mathf.Deg2Rad;
                        line.SetPosition(j, radius * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0));
                    }
                }
                var glow = ring.gameObject.AddComponent<Light>();
                glow.type = LightType.Point;
                glow.range = 1.8f; glow.color = tour.Current.neon; glow.intensity = .23f;
            }
            if (tour.Index == 4)
            {
                Gate(4.4f, 3.4f, neon);
                Gate(1.04f, -2.2f, neon);
            }

        }

        // Two padded partitions with an open 2.4 m lane between them.
        void Gate(float z, float gap, Material trim)
        {
            var velvet = MatColor("Velvet", new Color(.36f,.035f,.095f), .23f);
            var brass = MatColor("Vip_Brass", new Color(.76f,.48f,.2f), .68f);
            foreach (int side in new[] { -1, 1 })
            {
                float edge = z < 2 && side > 0 ? 1f : gap + side * 1.2f;
                float end = side * (side < 0 && z > 4 ? 5.95f : 6.45f);
                float width = Mathf.Abs(end - edge);
                float x = (edge + end) / 2;
                void Part(string label, float cx, float y, float w, float h, float depth, Material mat, bool solid = false)
                {
                    var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    part.name = label;
                    part.transform.SetParent(decor.transform, false);
                    part.transform.position = new Vector3(cx, y, z);
                    part.transform.localScale = new Vector3(w, h, depth);
                    part.GetComponent<Renderer>().sharedMaterial = mat;
                    if (!solid) { var c = part.GetComponent<Collider>(); c.enabled = false; Destroy(c); }
                }
                Part("Divider", x, .52f, width, 1.04f, .28f, velvet, true);
                Part("Plinth", x, .09f, width, .12f, .31f, brass);
                Part("Cap", x, 1.03f, width, .06f, .31f, brass);
                Part("Trim", x, .94f, width, .026f, .29f, trim);
                int bays = Mathf.CeilToInt(width / 1.25f);
                for (int k = 0; k <= bays; k++)
                    Part("Rib", Mathf.Lerp(edge, end, (float)k / bays), .54f, .045f, 1, .305f, brass);
            }
        }

        static GameObject BuildBarricade(bool campaign)
        {
            var root = new GameObject("Challenge_Narrow");
            var crate = MatColor("Crate", new Color(0.62f, 0.14f, 0.12f), 0.25f);
            var crate2 = MatColor("Crate_Alt", new Color(0.86f, 0.62f, 0.12f), 0.25f);
            var bottle = MatColor("Bottles", new Color(0.18f, 0.32f, 0.16f), 0.75f);
            var lip = MatColor("Crate_Rim", new Color(.92f,.5f,.13f), .37f);
            var slot = MatColor("Crate_Slot", new Color(.09f,.035f,.016f), .15f);
            int k = 0;
            foreach (var seg in Segments)
            {
                float len = seg.y - seg.x, cx = (seg.x + seg.y) * 0.5f;
                var col = new GameObject("Wall"); col.transform.SetParent(root.transform, false);
                col.transform.position = new Vector3(cx, 0.55f, BarricadeZ);
                var bc = col.AddComponent<BoxCollider>(); bc.size = new Vector3(len, 1.1f, 0.5f); // colision simple = lo que se ve
                // cajones apilados (0,45 x 0,3 x 0,5) con botellas arriba: visual sin colision propia
                for (float x = seg.x + 0.25f; x < seg.y - 0.2f; x += 0.48f)
                    for (int lvl = 0; lvl < 3; lvl++)
                    {
                        var c = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(c.GetComponent<Collider>());
                        c.transform.SetParent(root.transform, false);
                        c.transform.position = new Vector3(x, 0.17f + lvl * 0.36f, BarricadeZ + ((k + lvl) % 2 == 0 ? 0.03f : -0.03f));
                        c.transform.rotation = Quaternion.Euler(0, ((k * 7 + lvl * 13) % 9) - 4, 0); c.transform.localScale = new Vector3(0.44f, 0.34f, 0.48f);
                        c.GetComponent<Renderer>().sharedMaterial = (k + lvl) % 3 == 0 ? crate2 : crate; k++;
                        // A projecting lip and recessed grip on both long faces.
                        void Detail(string name, Vector3 scale, Vector3 offset, Material mat)
                        {
                            var d = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            d.name = name;
                            var hit = d.GetComponent<Collider>(); hit.enabled = false; Destroy(hit);
                            d.transform.SetParent(c.transform, false);
                            d.transform.localScale = scale; d.transform.localPosition = offset;
                            var mesh = d.GetComponent<Renderer>();
                            mesh.sharedMaterial = mat;
                            mesh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        }
                        Detail("Rim", new Vector3(1.04f,.085f,1.045f), Vector3.up * .44f, lip);
                        Detail("Handslot", new Vector3(.47f,.14f,1.018f), Vector3.up * .21f, slot);
                        if (lvl == 2) for (int b = 0; b < 3; b++)
                        {
                            var bt = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(bt.GetComponent<Collider>());
                            bt.transform.SetParent(root.transform, false); bt.transform.position = new Vector3(x - 0.13f + b * 0.13f, 1.0f + 0.09f, BarricadeZ);
                            bt.transform.localScale = new Vector3(0.055f, 0.09f, 0.055f); bt.GetComponent<Renderer>().sharedMaterial = bottle;
                        }
                    }
            }
            if (campaign) return root; // the ring identifies the gap
            // flecha pintada en el piso hacia el paso (orienta sin HUD)
            var arrow = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(arrow.GetComponent<Collider>()); arrow.name = "Gap_Marker";
            arrow.transform.SetParent(root.transform, false); arrow.transform.position = new Vector3(-2.6f, 0.012f, BarricadeZ - 0.9f);
            arrow.transform.rotation = Quaternion.Euler(90, 0, 0); arrow.transform.localScale = new Vector3(1.0f, 1.2f, 1f);
            arrow.GetComponent<Renderer>().sharedMaterial = MatColor("Gap_Paint", new Color(0.95f, 0.8f, 0.2f), 0.1f);
            return root;
        }

        // sesion 17 (perfil): un material por nombre para toda la sesion (antes se creaba uno nuevo en cada reconstruccion
        // por ronda y los viejos quedaban vivos).
        static readonly System.Collections.Generic.Dictionary<string, Material> matCache = new();
        public static int MaterialsCreated => matCache.Count;
        static Material MatColor(string n, Color c, float smooth)
        {
            if (matCache.TryGetValue(n, out var cached) && cached) return cached;
            var made = MatColorNew(n, c, smooth); matCache[n] = made; return made;
        }
        static Material MatColorNew(string n, Color c, float smooth)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit"); var m = new Material(sh ? sh : Shader.Find("Standard")) { name = n, color = c };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth); return m;
        }
    }
}
