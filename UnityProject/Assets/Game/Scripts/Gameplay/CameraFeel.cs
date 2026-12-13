using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UncleExtraction
{
    /// Respuesta de la camara del jugador local a los golpes (sesion 25). Antes un cachetazo o una patada del tio no se
    /// sentian en la vista: solo cambiaba el estado. Ahora:
    /// - la vista se sacude con un tiron que la aleja del tio: corto al trastabillar y mas fuerte al caer;
    /// - un velo rojizo en los bordes aparece y se apaga en medio segundo;
    /// - hay sacudidas chicas por un portazo de la camioneta o por el tio cayendo cerca.
    /// Solo presentacion y solo en el propio jugador: rota la camara (hija del pivote) unos pocos grados y vuelve sola en
    /// medio segundo. La fisica y la red no cambian. La mira usa la misma camara: al trastabillar se corre ~3 grados durante
    /// 0,2 s; al caer, hasta ~7, pero caido no se puede agarrar.
    /// Reducir movimiento (Opciones) apaga la sacudida y deja el velo. -ueNoCamFeel: sin nada de esto (comparar).
    public class CameraFeel : MonoBehaviour
    {
        public static bool Enabled = !QaArgs.Has("-ueNoCamFeel");
        PlayerMotor motor; Camera cam; Volume vol; VolumeProfile profile; Vignette vig;
        PlayerState last; float trauma, kickPitch, kickYaw, flash; float seed;
        bool lastUncleDown; VanDoors.Phase lastVan;

        /// Cuanto se corrio la vista en este cuadro (grados; pruebas).
        public float Offset { get; private set; }
        public float Flash => flash;

        public static void Attach(PlayerMotor m)
        {
            if (!Enabled || !m || m.GetComponent<CameraFeel>()) return;
            m.gameObject.AddComponent<CameraFeel>();
        }

        /// Herramientas que ponen la camara del jugador en vistas fijas (recorrido de capturas, banco de rendimiento): la sueltan
        /// del cuerpo y apagan antes la sacudida. La sacudida escribe la rotacion local en cada cuadro; con la camara suelta, esa
        /// rotacion es la del mundo y pisaba la vista pedida (desde la sesion 25 las vistas mirando a la calle salian giradas).
        public static Transform FreeCamera(Camera c)
        {
            foreach (var f in FindObjectsByType<CameraFeel>(FindObjectsSortMode.None))
                if (f.cam == c || f.GetComponentInChildren<Camera>(true) == c) f.enabled = false;
            c.transform.SetParent(null, true);
            return c.transform;
        }

        void Start()
        {
            motor = GetComponent<PlayerMotor>(); cam = GetComponentInChildren<Camera>(true); seed = Random.value * 100f;
            last = motor ? motor.State : PlayerState.Active;
            var go = new GameObject("CameraFeel_Volume"); go.transform.SetParent(transform, false);
            vol = go.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 50f; vol.weight = 0f;
            profile = ScriptableObject.CreateInstance<VolumeProfile>(); vol.sharedProfile = profile;
            vig = profile.Add<Vignette>(true);
            vig.color.Override(new Color(0.55f, 0.04f, 0.02f)); vig.intensity.Override(0.42f); vig.smoothness.Override(0.6f);
        }

        void OnDestroy() { if (profile) Destroy(profile); }

        /// Golpe recibido: fuerza 0..1 y punto de donde vino (para tirar la vista hacia el otro lado).
        public void Hit(float strength, Vector3 from)
        {
            trauma = Mathf.Clamp01(trauma + strength);
            flash = Mathf.Max(flash, strength);
            if (!cam) return;
            Vector3 local = cam.transform.InverseTransformDirection((cam.transform.position - from).normalized);
            kickYaw += Mathf.Clamp(local.x, -1f, 1f) * 6f * strength;
            kickPitch -= 4f * strength;
        }
        public void Bump(float strength) => trauma = Mathf.Clamp01(trauma + strength);

        void LateUpdate()
        {
            if (!motor || !cam) return;
            float dt = Time.deltaTime;
            var st = motor.State;
            if (st != last)
            {
                var body = NpcBodyRef(); Vector3 from = body ? body.ChestPosition : cam.transform.position + cam.transform.forward;
                if (st == PlayerState.Stumble && last == PlayerState.Active) Hit(0.45f, from);
                else if (st == PlayerState.Fallen) Hit(0.85f, from);
                last = st;
            }
            // el tio cae cerca, o se cierra la camioneta cerca: sacudida chica
            var b = NpcBodyRef();
            if (b)
            {
                bool down = b.Posture == NpcPosture.Fallen;
                if (down && !lastUncleDown) { float d = Vector3.Distance(b.ChestPosition, cam.transform.position); if (d < 4f) Bump(0.25f * (1f - d / 4f) + 0.05f); }
                lastUncleDown = down;
            }
            var van = VanDoors.Instance;
            if (van)
            {
                if (van.CurrentPhase != lastVan && van.CurrentPhase == VanDoors.Phase.Closed && Vector3.Distance(van.transform.position, cam.transform.position) < 7f) Bump(0.3f);
                lastVan = van.CurrentPhase;
            }

            float shake = GameSettings.ReduceMotion ? 0f : trauma * trauma;
            float t = Time.time * 22f;
            float yaw = (Mathf.PerlinNoise(seed, t) * 2f - 1f) * 2.4f * shake + kickYaw;
            float pitch = (Mathf.PerlinNoise(seed + 7f, t) * 2f - 1f) * 2.0f * shake + kickPitch;
            float roll = (Mathf.PerlinNoise(seed + 13f, t) * 2f - 1f) * 1.6f * shake;
            if (GameSettings.ReduceMotion) { yaw = pitch = 0f; }
            cam.transform.localRotation = Quaternion.Euler(pitch, yaw, roll);
            Offset = Mathf.Abs(pitch) + Mathf.Abs(yaw) + Mathf.Abs(roll);

            trauma = Mathf.MoveTowards(trauma, 0f, 1.6f * dt);
            float k = 1f - Mathf.Exp(-12f * dt); kickYaw -= kickYaw * k; kickPitch -= kickPitch * k;
            flash = Mathf.MoveTowards(flash, 0f, 1.9f * dt);
            if (vol) vol.weight = Mathf.SmoothStep(0f, 1f, flash);
        }

        static NpcBody cachedBody;
        static NpcBody NpcBodyRef() { if (!cachedBody) cachedBody = Object.FindAnyObjectByType<NpcBody>(); return cachedBody; }
    }
}
