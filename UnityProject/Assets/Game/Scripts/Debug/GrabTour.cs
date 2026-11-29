using System.Collections;
using System.IO;
using UnityEngine;

namespace UncleExtraction
{
    /// Capturas de la mano agarrando cada tipo de superficie (sesion 21, UE-15). Solo con -ueGrabTour carpeta (sin el
    /// argumento no hace nada): en Bar_LastRound apaga el cerebro del tio, pone al jugador junto a cada punto (cinturon,
    /// hombro, antebrazo, tobillo, asa del carrito, manija, silla, vaso), lo agarra con la mano derecha por el registro
    /// normal (mismo alcance y reglas), captura la vista del jugador, suelta y sigue. Registra "[GrabTour] punto resultado".
    /// Con -ueOldHands compara contra la mano unica de antes.
    public class GrabTour : MonoBehaviour
    {
        string dir;
        static readonly string[] Ids = { "belt", "shoulder_r", "forearm_r", "ankle_l", "cart_handle", "door_handle", "chair", "glass" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            var a = QaArgs.All;
            for (int i = 0; i < a.Length - 1; i++)
                if (a[i] == "-ueGrabTour")
                {
                    var go = new GameObject("GrabTour"); DontDestroyOnLoad(go);
                    go.AddComponent<GrabTour>().dir = Path.GetFullPath(a[i + 1]);
                    if (FindAnyObjectByType<FrontendMenu>()) UnityEngine.SceneManagement.SceneManager.LoadScene(FrontendMenu.GameScene);
                    return;
                }
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            while (LevelLayout.Current == null || PlayerControls.Local == null) yield return null;
            float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 2.5f) yield return null;
            var npc = FindAnyObjectByType<NpcBrain>(); if (npc) npc.brainEnabled = false;
            var hands = PlayerControls.Local.GetComponent<PlayerHands>(); var motor = hands.GetComponent<PlayerMotor>();
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            var hud = FindAnyObjectByType<LabDebugHud>(); if (hud) hud.enabled = false;
            foreach (var id in Ids)
            {
                var s = GrabSocket.ById(id);
                if (!s) { Debug.Log($"[GrabTour] {id} no existe"); continue; }
                hands.DebugHoldRight = false; hands.DebugHoldLeft = false; hands.ReleaseAll(ReleaseReason.Debug);
                // de pie a 0,6 m del punto, del lado de afuera del objeto que lo lleva, mirandolo
                Vector3 owner = s.body ? s.body.worldCenterOfMass : s.Position - Vector3.forward;
                Vector3 away = s.Position - owner; away.y = 0f; if (away.sqrMagnitude < 1e-4f) away = Vector3.back;
                Vector3 stand = s.Position + away.normalized * 0.6f; stand.y = 0f;
                motor.Body.position = stand; motor.transform.position = stand; motor.Body.linearVelocity = Vector3.zero;
                Vector3 eye = stand + Vector3.up * 1.6f, look = s.Position - eye;
                float yaw = Quaternion.LookRotation(new Vector3(look.x, 0f, look.z)).eulerAngles.y;
                float pitch = -Mathf.Atan2(look.y, new Vector2(look.x, look.z).magnitude) * Mathf.Rad2Deg + 8f;
                for (int f = 0; f < 10; f++) { motor.SetYawPitch(yaw, pitch); motor.Body.linearVelocity = Vector3.zero; yield return new WaitForFixedUpdate(); }
                var res = hands.ForceGrab(1, s); hands.DebugHoldRight = true; // despues: si no, la mano agarra sola lo que tiene enfrente
                float t1 = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - t1 < 0.9f) { motor.SetYawPitch(yaw, pitch); yield return null; }
                yield return new WaitForEndOfFrame();
                string file = Path.Combine(dir, id + ".png");
                ScreenCapture.CaptureScreenshot(file);
                var rig = hands.Rig(1);
                if (rig) Zoom(rig.transform.position, Path.Combine(dir, id + "_cerca.png")); // la mano de cerca, desde el mismo ojo

                Debug.Log($"[GrabTour] {id} {res} mano={(rig ? rig.Grip.ToString() : "-")} {file}");
                yield return null; yield return null;
            }
            hands.ReleaseAll(ReleaseReason.Debug);
            yield return null;
            Application.Quit();
        }

        static void Zoom(Vector3 at, string file)
        {
            var main = Camera.main; if (!main) return;
            var go = new GameObject("GrabTourZoom"); var c = go.AddComponent<Camera>(); c.CopyFrom(main);
            go.transform.position = main.transform.position; go.transform.rotation = Quaternion.LookRotation(at - main.transform.position);
            c.fieldOfView = 16f; c.nearClipPlane = 0.02f;
            var rt = new RenderTexture(800, 600, 24); c.targetTexture = rt; c.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(800, 600, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 800, 600), 0, 0); tex.Apply();
            RenderTexture.active = prev; c.targetTexture = null;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Destroy(tex); rt.Release(); Destroy(rt); Destroy(go);
        }
    }
}
