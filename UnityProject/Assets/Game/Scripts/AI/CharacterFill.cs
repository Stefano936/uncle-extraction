using UnityEngine;

namespace UncleExtraction
{
    /// Luz de relleno del lado de la camara local sobre el tio (solo en el bar): en la penumbra del salon la cara, las manos
    /// y los puntos de agarre se leen sin subir la exposicion de toda la escena. No proyecta sombras y no cambia nada de juego.
    /// Sesion 22: si entre el tio y ese lugar hay una pared o las puertas de la camioneta, se apaga con un fundido corto. Con
    /// el tio adentro y las puertas cerradas quedaba afuera y dejaba una mancha blanca en las hojas, justo en el remate del
    /// cierre (y un reflejo en la rampa). -ueOldFill: sin ese control (comparar).
    [RequireComponent(typeof(Light))]
    public class CharacterFill : MonoBehaviour
    {
        public const float Fade = 0.25f;
        static readonly RaycastHit[] hits = new RaycastHit[16];
        NpcBody body; Light lamp; float full = -1f, vis = 1f;

        /// Hay una pared o una puerta de la camioneta entre el tio y la luz (pruebas).
        public bool Blocked { get; private set; }
        public float Visibility => vis;

        void LateUpdate()
        {
            if (!body) body = FindAnyObjectByType<NpcBody>();
            if (!lamp) { lamp = GetComponent<Light>(); full = lamp.intensity; }
            var cam = Camera.main;
            if (!body || !cam) return;
            Vector3 chest = body.ChestPosition;
            Vector3 toCam = cam.transform.position - chest; toCam.y = 0f;
            Vector3 dir = toCam.sqrMagnitude > 0.01f ? toCam.normalized : Vector3.back;
            transform.position = chest + dir * 1.1f + Vector3.up * 0.45f;
            if (QaArgs.Has("-ueOldFill")) return;
            Blocked = WallBetween(chest, transform.position);
            vis = Mathf.MoveTowards(vis, Blocked ? 0f : 1f, Time.unscaledDeltaTime / Fade);
            lamp.intensity = full * vis; lamp.enabled = vis > 0.001f;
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
