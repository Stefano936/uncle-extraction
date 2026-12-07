using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UncleExtraction
{
    /// Remate del cierre (sesion 22, UE-13), una vez por victoria y en todos los pares: con las hojas cerradas la camioneta
    /// cabecea por el portazo y sus balizas guiñan dos veces, como al trabar un auto; recien despues aparece el parte.
    /// Se dispara con la fase replicada Closed, que el anfitrion solo alcanza al asegurar: un cierre cortado, un reinicio o el
    /// fin del tiempo no lo muestran. Con Reducir movimiento no hay cabeceo y la luz queda fija en vez de guiñar.
    /// Solo presentacion: mueve las piezas visuales de la camioneta, nunca sus colisiones. -ueOldFinale: sin remate (comparar).
    [RequireComponent(typeof(VanDoors))]
    public class VanFinale : MonoBehaviour
    {
        public static bool Enabled => !QaArgs.Has("-ueOldFinale");
        public const float Duration = 1.1f, DipDepth = 0.03f;
        static VanFinale current;
        /// El remate esta en pantalla (el parte espera).
        public static bool Playing => current && current.startedAt >= 0f && current.Since < Duration;
        /// Cuantas veces se mostro en esta escena, encendidos de la luz y cabeceo maximo del ultimo (pruebas).
        public int Shown { get; private set; }
        public int Flashes { get; private set; }
        public float MaxDip { get; private set; }

        VanDoors doors; VanDoors.Phase last; float startedAt = -1f; bool lit;
        readonly Renderer[] lens = new Renderer[2]; readonly Light[] glow = new Light[2];
        Material off, on;
        readonly List<Transform> shell = new List<Transform>(); readonly List<Vector3> rest = new List<Vector3>();
        float Since => Time.unscaledTime - startedAt;

        void Start()
        {
            current = this; doors = GetComponent<VanDoors>(); last = doors.CurrentPhase;
            var sh = Shader.Find("Universal Render Pipeline/Lit"); if (!sh) sh = Shader.Find("Standard");
            var amber = new Color(1f, 0.52f, 0.08f);
            off = new Material(sh) { name = "Van_Signal_Off", color = new Color(0.34f, 0.17f, 0.05f) };
            on = new Material(sh) { name = "Van_Signal_On", color = amber };
            on.EnableKeyword("_EMISSION"); on.SetColor("_EmissionColor", amber * 1.7f); on.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            for (int s = 0; s < 2; s++)
            {
                float x = s == 0 ? -1.08f : 1.08f;
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "Van_Signal";
                var c = g.GetComponent<Collider>(); c.enabled = false; Destroy(c);
                g.transform.SetParent(transform, false); g.transform.position = new Vector3(doors.closePoint.x + x, 2.2f, doors.closePoint.z + 0.12f);
                g.transform.localScale = new Vector3(0.26f, 0.12f, 0.05f);
                lens[s] = g.GetComponent<Renderer>(); lens[s].sharedMaterial = off; lens[s].shadowCastingMode = ShadowCastingMode.Off;
                var l = new GameObject("Van_SignalGlow").AddComponent<Light>(); l.transform.SetParent(transform, false);
                l.transform.position = g.transform.position + Vector3.forward * 0.5f; // separada y tenue: se ve la baliza, no un fogonazo sobre la chapa
                l.type = LightType.Point; l.color = amber; l.range = 2.5f; l.intensity = 0.3f; l.shadows = LightShadows.None; l.enabled = false;
                glow[s] = l;
            }
            // piezas visuales montadas por RouteDressing (carroceria y hojas); las colisiones cuelgan de otros objetos
            var van = GameObject.Find("Passenger_Van");
            foreach (var parent in new[] { van ? van.transform : null, doors.leftLeaf, doors.rightLeaf })
                if (parent) foreach (Transform t in parent) if (t.name.StartsWith("Route_")) { shell.Add(t); rest.Add(t.localPosition); }
        }

        void OnDestroy() { if (current == this) current = null; if (off) Destroy(off); if (on) Destroy(on); }

        void Update()
        {
            var phase = doors.CurrentPhase;
            if (phase != last)
            {
                if (phase == VanDoors.Phase.Closed) { startedAt = Time.unscaledTime; Shown++; Flashes = 0; MaxDip = 0f; }
                else if (last == VanDoors.Phase.Closed) Stop(); // otra ronda: todo en su lugar
                last = phase;
            }
            if (startedAt < 0f) return;
            float t = Since;
            if (t >= Duration) { Stop(); return; }
            bool calm = GameSettings.ReduceMotion;
            SetLit(calm ? t > 0.1f : t > 0.1f && t < 0.42f || t > 0.7f && t < 1.02f);
            float dip = calm ? 0f : DipDepth * Mathf.Exp(-5f * t) * Mathf.Sin(t * 17f);
            MaxDip = Mathf.Max(MaxDip, Mathf.Abs(dip));
            Dip(dip);
        }

        void Stop() { startedAt = -1f; SetLit(false); Dip(0f); }

        void SetLit(bool want)
        {
            if (want == lit) return; lit = want; if (want) Flashes++;
            for (int s = 0; s < 2; s++) { if (lens[s]) lens[s].sharedMaterial = want ? on : off; if (glow[s]) glow[s].enabled = want; }
        }

        void Dip(float down)
        {
            for (int i = 0; i < shell.Count; i++)
                if (shell[i]) shell[i].localPosition = rest[i] + shell[i].parent.InverseTransformVector(Vector3.down * down);
        }
    }
}
