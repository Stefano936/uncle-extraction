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
    [RequireComponent(typeof(Light))]
    public class CharacterFill : MonoBehaviour
    {
        public const float Fade = 0.25f;
        /// Capa de render del tio, definida en ProjectSettings/TagManager (la 0, «Default», la tienen todos y la alumbran las
        /// demas luces). URP descarta las capas sin definir: sin esta, la luz no alumbraria nada y queda como antes.
        public const string UncleLayerName = "Tio";
        public static uint UncleLayer { get { int i = RenderingLayerMask.NameToRenderingLayer(UncleLayerName); return i > 0 ? 1u << i : 0u; } }
        const float RescanEvery = 0.5f; // las piezas de la cabeza, el gorro y lo que tenga en la mano aparecen despues
        static readonly RaycastHit[] hits = new RaycastHit[16];
        NpcBody body; Light lamp; float full = -1f, vis = 1f, nextScan;
        readonly List<Renderer> scan = new List<Renderer>();

        /// Hay una pared o una puerta de la camioneta entre el tio y la luz (pruebas).
        public bool Blocked { get; private set; }
        public float Visibility => vis;
        /// La luz alumbra solo lo que tiene la capa del tio (pruebas).
        public bool UncleOnly { get; private set; }

        void LateUpdate()
        {
            if (!body) body = FindAnyObjectByType<NpcBody>();
            if (!lamp) { lamp = GetComponent<Light>(); full = lamp.intensity; UncleOnly = !QaArgs.Has("-ueOldFillLayers") && OnlyUncle(lamp); }
            var cam = Camera.main;
            if (!body || !cam) return;
            if (UncleOnly && Time.unscaledTime >= nextScan) { nextScan = Time.unscaledTime + RescanEvery; MarkUncle(body, scan); }
            Vector3 chest = body.ChestPosition;
            Vector3 toCam = cam.transform.position - chest; toCam.y = 0f;
            Vector3 dir = toCam.sqrMagnitude > 0.01f ? toCam.normalized : Vector3.back;
            transform.position = chest + dir * 1.1f + Vector3.up * 0.45f;
            if (QaArgs.Has("-ueOldFill")) return;
            Blocked = WallBetween(chest, transform.position);
            vis = Mathf.MoveTowards(vis, Blocked ? 0f : 1f, Time.unscaledDeltaTime / Fade);
            lamp.intensity = full * vis; lamp.enabled = vis > 0.001f;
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
