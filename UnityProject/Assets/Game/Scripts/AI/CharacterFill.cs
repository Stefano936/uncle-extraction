using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace UncleExtraction
{
    /// Luz de relleno del lado de la camara local sobre el tio (solo en el bar): en la penumbra del salon la cara, las manos
    /// y los puntos de agarre se leen sin subir la exposicion de toda la escena. No proyecta sombras y no cambia nada de juego.
    /// Sesion 22: si entre el tio y ese lugar hay una pared o las puertas de la camioneta, se apaga con un fundido corto. Con
    /// el tio adentro y las puertas cerradas quedaba afuera y dejaba una mancha blanca en las hojas, justo en el remate del
    /// cierre (y un reflejo en la rampa). -ueOldFill: sin ese control (comparar).
    /// Sesion 25: la luz alumbra solo al tio (capa de render propia). A 1,1 m de el hacia la camara, con el jugador cerca o la
    /// mano estirada, caia al lado de los brazos propios: con la caida por el cuadrado de la distancia, la manga, el puño y
    /// el antebrazo recibian varias veces la luz del pecho del tio y salian blancos quemados. Correrla de costado o hacia
    /// arriba los alejaba pero le apagaba la cara al tio (los brazos van justo entre la camara y el). -ueOldFillLayers:
    /// alumbra todo, como antes (comparar).
    /// Sesion 25: con el tio en el piso y las piernas hacia la camara (arrastrado de los tobillos), la luz quedaba encima de
    /// las rodillas y los muslos salian blancos. Si alguna parte del tio queda cerca, la luz sube (y sube la intensidad lo
    /// justo para que el pecho reciba lo mismo: solo alumbra al tio, asi que no quema nada mas); si arriba hay techo, se
    /// atenua. -ueOldFillNear: sin ese control (comparar).
    [RequireComponent(typeof(Light))]
    public class CharacterFill : MonoBehaviour
    {
        public const float Fade = 0.25f;
        /// Donde va la luz: a esta distancia del pecho del tio, hacia la camara, y esta altura por encima.
        public const float Out = 1.1f, Up = 0.45f;
        /// Ninguna parte del tio recibe mas luz que la que recibiria a esta distancia con la intensidad de la escena. De pie,
        /// con la luz en su lugar, la cara queda a unos 0,8 m: es lo que se diseño.
        public const float MinDist = 0.75f;
        /// La malla visible sobresale un poco de los colliders del cuerpo.
        public const float SkinMargin = 0.06f;
        const float LiftStep = 0.15f, MaxLift = 1.5f, LiftSpeed = 3f; // m, m, m/s: sube sin saltar
        /// Capa de render del tio, definida en ProjectSettings/TagManager (la 0, «Default», la tienen todos y la alumbran las
        /// demas luces). URP descarta las capas sin definir: sin esta, la luz no alumbraria nada y queda como antes.
        public const string UncleLayerName = "Tio";
        public static uint UncleLayer { get { int i = RenderingLayerMask.NameToRenderingLayer(UncleLayerName); return i > 0 ? 1u << i : 0u; } }
        const float RescanEvery = 0.5f; // las piezas de la cabeza, el gorro y lo que tenga en la mano aparecen despues
        static readonly RaycastHit[] hits = new RaycastHit[16];
        NpcBody body; Light lamp; float full = -1f, fullRange, vis = 1f, nextScan, lift;
        readonly List<Renderer> scan = new List<Renderer>();
        readonly List<Collider> parts = new List<Collider>();

        /// Hay una pared o una puerta de la camioneta entre el tio y la luz (pruebas).
        public bool Blocked { get; private set; }
        public float Visibility => vis;
        /// La luz alumbra solo lo que tiene la capa del tio (pruebas).
        public bool UncleOnly { get; private set; }
        /// Cuanto subio la luz por una parte del tio cercana, y cuanto se atenuo si no alcanzo (pruebas).
        public float Lift => lift;
        public float NearDim { get; private set; } = 1f;
        /// Intensidad con que la luz fue armada en la escena (pruebas).
        public float FullIntensity => full;

        void LateUpdate()
        {
            if (!body) body = FindAnyObjectByType<NpcBody>();
            if (!lamp) { lamp = GetComponent<Light>(); full = lamp.intensity; fullRange = lamp.range; UncleOnly = !QaArgs.Has("-ueOldFillLayers") && OnlyUncle(lamp); }
            var cam = Camera.main;
            if (!body || !cam) return;
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + RescanEvery;
                if (UncleOnly) MarkUncle(body, scan);
                body.GetComponentsInChildren(false, parts);
            }
            Vector3 chest = body.ChestPosition;
            Vector3 toCam = cam.transform.position - chest; toCam.y = 0f;
            Vector3 dir = toCam.sqrMagnitude > 0.01f ? toCam.normalized : Vector3.back;
            Vector3 at = chest + dir * Out + Vector3.up * Up;
            transform.position = at;
            if (QaArgs.Has("-ueOldFill")) return;
            bool near = !QaArgs.Has("-ueOldFillNear");
            float target = near && !WallBetween(chest, at) ? PickLift(chest, at) : 0f;
            lift = near ? Mathf.MoveTowards(lift, target, LiftSpeed * Time.unscaledDeltaTime) : 0f;
            transform.position = at + Vector3.up * lift;
            Blocked = WallBetween(chest, transform.position);
            vis = Mathf.MoveTowards(vis, Blocked ? 0f : 1f, Time.unscaledDeltaTime / Fade);
            // mas lejos, mas intensa: el pecho recibe lo mismo. Lo que quede cerca (mientras sube, o con techo) se compensa
            // bajandola: el tope se cumple en cada cuadro
            float d = (transform.position - chest).sqrMagnitude, comp = d / (Out * Out + Up * Up);
            NearDim = near ? Mathf.Min(1f, NearScore(transform.position, chest)) : 1f;
            lamp.intensity = full * vis * comp * NearDim; lamp.range = fullRange * Mathf.Sqrt(comp);
            lamp.enabled = vis > 0.001f;
        }

        /// Subida mas chica con la que ninguna parte del tio queda cerca y la luz le llega. Sin lugar libre (techo), la que mas
        /// las aleja.
        float PickLift(Vector3 chest, Vector3 at)
        {
            float best = 0f, bestScore = -1f;
            for (float l = 0f; l <= MaxLift + 1e-3f; l += LiftStep)
            {
                Vector3 p = at + Vector3.up * l;
                float score = NearScore(p, chest);
                if (score <= bestScore) continue;
                if (l > 0f && WallBetween(chest, p)) continue;
                if (score >= 1f) return l;
                best = l; bestScore = score;
            }
            return best;
        }

        /// 1 o mas: la parte mas cercana del tio no recibe mas que a MinDist con la intensidad de la escena. Cuenta que, mas
        /// lejos del pecho, la luz se sube en proporcion.
        float NearScore(Vector3 p, Vector3 chest) => NearestPartSq(p) * (Out * Out + Up * Up) / (MinDist * MinDist * (p - chest).sqrMagnitude);

        /// Distancia (al cuadrado) de la luz a la superficie mas cercana del cuerpo del tio, por sus colliders menos lo que
        /// sobresale la malla.
        float NearestPartSq(Vector3 p)
        {
            float best = float.MaxValue;
            foreach (var c in parts)
            {
                if (!c || !c.enabled || c.isTrigger) continue;
                Vector3 q = c is MeshCollider mc && !mc.convex ? c.bounds.ClosestPoint(p) : c.ClosestPoint(p);
                float dist = Mathf.Max(0.02f, Vector3.Distance(p, q) - SkinMargin);
                best = Mathf.Min(best, dist * dist);
            }
            return best;
        }

        static bool OnlyUncle(Light l)
        {
            uint layer = UncleLayer;
            if (layer == 0u) { Debug.LogWarning($"[Fill] sin la capa de render '{UncleLayerName}': la luz de relleno alumbra todo"); return false; }
            var data = l.GetUniversalAdditionalLightData();
            if (!data) return false;
            data.renderingLayers = layer;
            return true;
        }

        /// Suma la capa del tio a todo lo que cuelga de su cuerpo; la de siempre queda, asi que las demas luces lo alumbran igual.
        public static void MarkUncle(NpcBody body, List<Renderer> buffer)
        {
            uint layer = UncleLayer;
            body.GetComponentsInChildren(true, buffer);
            foreach (var r in buffer)
                if ((r.renderingLayerMask & layer) == 0) r.renderingLayerMask |= layer;
        }

        /// Solo cuenta lo fijo (sin cuerpo fisico) y las hojas de la camioneta: el tio, los jugadores, el carrito y los objetos
        /// sueltos no apagan la luz. Asi el resultado es el mismo en el anfitrion y en los invitados.
        static bool WallBetween(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from; float len = d.magnitude;
            if (len < 0.01f) return false;
            int n = Physics.RaycastNonAlloc(from, d / len, hits, len, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (!c.attachedRigidbody || c.GetComponentInParent<VanDoors>()) return true;
            }
            return false;
        }
    }
}
