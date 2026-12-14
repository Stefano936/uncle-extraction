using System;
using System.Collections;
using System.Globalization;
using UnityEngine;

namespace UncleExtraction
{
    /// Verificacion visual en la build (solo pruebas; sin argumentos no hace nada):
    /// -ueShot archivo.png@s (repetible): captura a los s segundos de cargada la escena de juego;
    ///   archivo.png@closed+s: s segundos despues de que las puertas de la camioneta quedan cerradas (fase replicada Closed,
    ///   la misma que dispara el remate: sirve en anfitrion e invitado; sesion 22, UE-13);
    /// -ueShotFaceVan: en las capturas @closed gira la camara local hacia la parte de atras de la camioneta. No mueve al
    ///   jugador (en red lo simula el anfitrion) y la ronda ya esta ganada: no cambia el resultado.
    /// -ueShotMenu archivo.png@s: captura del menu (sin escena de juego);
    /// -ueForceAttack slap|push|kick|shake@s (repetible, anfitrion): fuerza ese ataque a los s segundos, para capturar
    ///   la preparacion. No cambia reglas: es lo mismo que el boton «Forzar ataque» del panel de depuracion. El aviso del HUD
    ///   sale solo si el jugador esta al alcance (mas 2 m) o lo agarra: para capturarlo, sumar -ueFaceUncle antes.
    /// -ueFaceUncle s: a los s segundos pone al jugador local de frente al tio, a 1,3 m, mirando su cara (capturas de la
    ///   expresion y de las manos; solo pruebas).
    public class ShotOnArgs : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
#if UE_PLAYER_BUILD
            return; // build de jugadores: sin capturas ni ataques forzados de QA
#endif
            foreach (var a in Environment.GetCommandLineArgs())
                if (a == "-ueShot" || a == "-ueShotMenu" || a == "-ueForceAttack" || a == "-ueFaceUncle" || a == "-ueFrames" || a == "-uePose")
                {
                    var go = new GameObject("ShotOnArgs"); DontDestroyOnLoad(go); go.AddComponent<ShotOnArgs>();
                    return;
                }
        }

        static (string what, float at) Parse(string s, float def)
        {
            var parts = s.Split('@');
            float at = parts.Length > 1 && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def;
            return (parts[0], at);
        }

        IEnumerator Start()
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-ueShotMenu") StartCoroutine(Capture(Parse(a[i + 1], 2f), false));
            for (int i = 0; i < a.Length - 1; i++)
            {
                if (a[i] == "-ueShot" && a[i + 1].Contains("@closed")) StartCoroutine(CaptureClosed(a[i + 1]));
                else if (a[i] == "-ueShot") StartCoroutine(Capture(Parse(a[i + 1], 3f), true));
                if (a[i] == "-ueForceAttack") StartCoroutine(Force(Parse(a[i + 1], 5f)));
                if (a[i] == "-ueFrames") StartCoroutine(Frames(a[i + 1]));
                if (a[i] == "-uePose") StartCoroutine(Pose(a[i + 1]));
                if (a[i] == "-ueFaceUncle") StartCoroutine(FaceUncle(Parse("x@" + a[i + 1], 3f).at));
            }
            yield break;
        }

        static IEnumerator WaitGame(float at)
        {
            while (LevelLayout.Current == null) yield return null; // el menu carga primero la escena de juego
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < at) yield return null;
        }

        IEnumerator Capture((string file, float at) p, bool game)
        {
            if (game) yield return WaitGame(p.at);
            else { float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < p.at) yield return null; }
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(p.file);
            Debug.Log($"[Shot] {p.file} a los {p.at:0.0} s");
        }

        IEnumerator CaptureClosed(string spec)
        {
            int at = spec.LastIndexOf("@closed", StringComparison.Ordinal);
            string file = spec.Substring(0, at), rest = spec.Substring(at + "@closed".Length).TrimStart('+');
            float delay = float.TryParse(rest, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0.25f;
            bool face = QaArgs.Has("-ueShotFaceVan");
            yield return WaitGame(0f);
            VanDoors doors = null;
            while (!doors || doors.CurrentPhase != VanDoors.Phase.Closed) { doors = VanDoors.Instance; yield return null; }
            float t0 = Time.unscaledTime;
            Debug.Log($"[Shot] puertas cerradas: {file} en {delay:0.00} s");
            while (Time.unscaledTime - t0 < delay)
            {
                if (face) FaceVan(doors);
                yield return null;
            }
            if (face) FaceVan(doors);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(file);
            var pc = PlayerControls.Local;
            Debug.Log($"[Shot] {file} a {Time.unscaledTime - t0:0.00} s del cierre; jugador local en {(pc ? pc.transform.position.ToString("F2") : "-")}, remate={VanFinale.Playing}");
        }

        static void FaceVan(VanDoors doors)
        {
            var pc = PlayerControls.Local; var motor = pc ? pc.GetComponent<PlayerMotor>() : null;
            if (!motor) return;
            Vector3 eye = motor.EyePosition, to = doors.closePoint + Vector3.up * 0.3f - eye, f = new Vector3(to.x, 0f, to.z);
            motor.SetYawPitch(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, -Mathf.Atan2(to.y, f.magnitude) * Mathf.Rad2Deg);
        }

        /// -ueFaceAngle grados: desde donde mirar (0 = frente logico del tio, 180 = espalda).
        static float FaceAngle { get { var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-ueFaceAngle" && float.TryParse(a[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) return v; return 0f; } }

        IEnumerator FaceUncle(float at)
        {
            yield return WaitGame(at);
            var npc = NpcBrain.Instance; var pc = PlayerControls.Local; var body = npc ? npc.GetComponent<NpcBody>() : null;
            if (!npc || !pc || !body) { Debug.Log("[Shot] no se pudo poner al jugador frente al tio"); yield break; }
            var motor = pc.GetComponent<PlayerMotor>(); var rb = pc.GetComponent<Rigidbody>();
            for (int k = 0; k < 20; k++) // unos cuadros: el tio puede moverse un poco
            {
                Vector3 head = body.head ? body.head.position : npc.transform.position + Vector3.up * 1.7f;
                // el lugar libre mas de frente posible (el tio suele mirar la barra): circulo de 1,2 m, de 0° a ±100°
                Vector3 at3 = npc.transform.position - body.Forward * 1.3f; Vector3 c0 = npc.transform.position; c0.y = 0f;
                for (int d = 0; d <= 100; d += 10)
                {
                    bool found = false;
                    foreach (int sgn in new[] { 1, -1 })
                    {
                        Vector3 dir = Quaternion.Euler(0, d * sgn + FaceAngle, 0) * body.Forward, p = c0 + dir * 1.2f;
                        if (!Physics.CheckCapsule(p + Vector3.up * 0.4f, p + Vector3.up * 1.7f, 0.3f, ~0, QueryTriggerInteraction.Ignore)) { at3 = p; found = true; break; }
                    }
                    if (found) { if (k == 0) Debug.Log($"[Shot] lugar libre a {d}° de la cara del tio (cara={body.Forward})"); break; }
                }
                if (rb) { rb.position = at3; rb.linearVelocity = Vector3.zero; } pc.transform.position = at3;
                Vector3 to = head - (at3 + Vector3.up * 1.62f), f = new Vector3(to.x, 0, to.z);
                motor.SetYawPitch(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, -Mathf.Atan2(to.y, f.magnitude) * Mathf.Rad2Deg);
                yield return new WaitForFixedUpdate();
            }
            Debug.Log("[Shot] jugador frente al tio");
        }

        /// -ueFrames carpeta@inicio@segundos@fps (sesion 15): secuencia de cuadros de juego REAL para clips (sin ffmpeg).
        /// Fija Time.captureFramerate: el juego avanza exactamente 1/fps por cuadro aunque guardar tarde (clip parejo).
        IEnumerator Frames(string spec)
        {
            var p = spec.Split('@'); if (p.Length < 4) yield break;
            string dir = p[0]; float start = float.Parse(p[1], CultureInfo.InvariantCulture), dur = float.Parse(p[2], CultureInfo.InvariantCulture); int fps = int.Parse(p[3], CultureInfo.InvariantCulture);
            System.IO.Directory.CreateDirectory(dir);
            yield return WaitGame(start);
            Time.captureFramerate = fps; int n = Mathf.CeilToInt(dur * fps);
            for (int i = 0; i < n; i++) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"f{i:0000}.png")); }
            Time.captureFramerate = 0; Debug.Log($"[Shot] {n} cuadros en {dir}");
        }

        /// -uePose x,y,z,yaw,pitch@s (sesion 16): a los s segundos pone al jugador local en (x, z) del piso mirando con yaw/pitch
        /// (primeros planos comparables de barra, puerta, carrito). Solo pruebas.
        IEnumerator Pose(string spec)
        {
            var parts = spec.Split('@'); var v = parts[0].Split(',');
            float at = parts.Length > 1 ? float.Parse(parts[1], CultureInfo.InvariantCulture) : 2f;
            float F(int i) => float.Parse(v[i], CultureInfo.InvariantCulture);
            yield return WaitGame(at);
            var pc = PlayerControls.Local; if (!pc) yield break;
            var rb = pc.GetComponent<Rigidbody>(); var motor = pc.GetComponent<PlayerMotor>();
            for (int k = 0; k < 30; k++)
            {
                var p = new Vector3(F(0), F(1), F(2));
                if (rb) { rb.position = p; rb.linearVelocity = Vector3.zero; } pc.transform.position = p;
                motor.SetYawPitch(F(3), F(4)); yield return new WaitForFixedUpdate();
            }
            Debug.Log($"[Shot] pose {spec}");
        }

        IEnumerator Force((string id, float at) p)
        {
            yield return WaitGame(p.at);
            var npc = NpcBrain.Instance;
            if (!NetAuth.IsServer || !npc || !Enum.TryParse(p.id, true, out AttackId id)) { Debug.Log($"[Shot] no se pudo forzar '{p.id}'"); yield break; }
            Debug.Log($"[Shot] fuerza {id} a los {p.at:0.0} s: {npc.ForceAttack(id)}");
        }
    }
}
