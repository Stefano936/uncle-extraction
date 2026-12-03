using System.Collections;
using System.IO;
using UnityEngine;

namespace UncleExtraction
{
    /// Capturas de la silueta de cada ataque (sesion 21, UE-15). Solo con -ueAttackTour carpeta (sin el argumento no hace
    /// nada): en Bar_LastRound pone al jugador frente al tio (a su derecha o a su izquierda, para elegir el lado), fuerza
    /// cada ataque con las reglas normales de ForceAttack y guarda, desde una camara fija a tres cuartos, la preparacion
    /// (al 85 %) y el golpe. Registra "[AttackTour] ataque lado pose capa". Con -ueOldAttackPoses compara contra antes.
    public class AttackTour : MonoBehaviour
    {
        string dir;
        static readonly (AttackId id, bool right)[] Steps =
        {
            (AttackId.Slap, true), (AttackId.Slap, false), (AttackId.Push, true), (AttackId.Kick, true), (AttackId.Kick, false), (AttackId.Shake, true),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            var a = QaArgs.All;
            for (int i = 0; i < a.Length - 1; i++)
                if (a[i] == "-ueAttackTour")
                {
                    var go = new GameObject("AttackTour"); DontDestroyOnLoad(go);
                    go.AddComponent<AttackTour>().dir = Path.GetFullPath(a[i + 1]);
                    if (FindAnyObjectByType<FrontendMenu>()) UnityEngine.SceneManagement.SceneManager.LoadScene(FrontendMenu.GameScene);
                    return;
                }
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            while (LevelLayout.Current == null || PlayerControls.Local == null) yield return null;
            float t0 = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t0 < 2.5f) yield return null;
            var npc = NpcBrain.Instance; var body = npc ? npc.GetComponent<NpcBody>() : null; var pose = npc ? npc.GetComponent<UncleAttackPose>() : null;
            if (!npc || !body) { Debug.Log("[AttackTour] sin tio"); Application.Quit(); yield break; }
            npc.brainEnabled = false;
            // el tio suele estar junto a la barra (la camara quedaria tapada): se lo lleva al punto del salon con mas espacio
            // libre alrededor (rayos a 3,3 m en 16 direcciones), mirando hacia donde hay mas lugar
            Vector3 home = body.Body.position, bestP = home; int bestScore = -1;
            for (int gx = -8; gx <= 8; gx++)
                for (int gz = -8; gz <= 8; gz++)
                {
                    Vector3 q = new Vector3(home.x + gx * 0.75f, 0f, home.z + gz * 0.75f);
                    if (Physics.CheckCapsule(q + Vector3.up * 0.75f, q + Vector3.up * 1.8f, 0.55f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (!Physics.Raycast(q + Vector3.up * 0.5f, Vector3.down, 1f, ~0, QueryTriggerInteraction.Ignore)) continue; // hay piso
                    int score = 0;
                    for (int k = 0; k < 16; k++) { Vector3 d = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward; if (!Physics.Raycast(q + Vector3.up * 1.2f, d, 3.3f, ~0, QueryTriggerInteraction.Ignore)) score++; }
                    if (score > bestScore) { bestScore = score; bestP = q; }
                }
            Vector3 openDir = Vector3.forward; float openLen = -1f;
            for (int k = 0; k < 16; k++)
            {
                Vector3 d = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward;
                float len = Physics.Raycast(bestP + Vector3.up * 1.2f, d, out var hit, 8f, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : 8f;
                if (len > openLen) { openLen = len; openDir = d; }
            }
            float sign = Vector3.Dot(body.Forward, npc.transform.forward) < 0f ? -1f : 1f; // la cara del kit mira hacia -z de la raiz
            body.TeleportTo(new Vector3(bestP.x, home.y, bestP.z), Quaternion.LookRotation(openDir * sign));
            Debug.Log($"[AttackTour] tio llevado a {bestP} (despejado {bestScore}/16), cara hacia {openDir}");
            float tt = Time.time; while (Time.time - tt < 2f) yield return null;
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
            var hud = FindAnyObjectByType<LabDebugHud>(); if (hud) hud.enabled = false;
            var motor = PlayerControls.Local.GetComponent<PlayerMotor>();
            foreach (var (id, right) in Steps)
            {
                // de pie a 1,1 m, 35° hacia el lado buscado de la cara del tio (eleccion de lado normal)
                Vector3 face = body.Forward, side = Vector3.Cross(Vector3.up, face);
                Vector3 dirP = (face + side * (right ? 0.7f : -0.7f)).normalized;
                Vector3 c0 = body.Body.position; c0.y = 0f; Vector3 p = c0 + dirP * 1.1f;
                for (int f = 0; f < 15; f++)
                {
                    motor.Body.position = p; motor.transform.position = p; motor.Body.linearVelocity = Vector3.zero;
                    var to = c0 - p; motor.SetYawPitch(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 10f);
                    yield return new WaitForFixedUpdate();
                }
                if (!npc.ForceAttack(id)) { Debug.Log($"[AttackTour] {id} no arranco"); continue; }
                float windup = LabBalance.Windup(id, RoundDirector.Instance ? RoundDirector.Instance.difficulty : Difficulty.Normal);
                string tag = $"{id.ToString().ToLowerInvariant()}_{(npc.Side == AttackSide.Left ? "izq" : npc.Side == AttackSide.Right ? "der" : "ambos")}";
                float ts = Time.time; while (Time.time - ts < windup * 0.85f && npc.State == NpcState.Windup) yield return null;
                // camara fija a tres cuartos (50° de la cara, del lado que ataca: el brazo o la pierna no quedan tapados por el
                // cuerpo), a 3 m, con la cara ya girada hacia el jugador
                Vector3 nowFace = body.Forward; nowFace.y = 0f; nowFace.Normalize();
                Vector3 camDir = Quaternion.Euler(0f, right ? 50f : -50f, 0f) * nowFace;
                Vector3 cc = body.Body.position; cc.y = 0f;
                Vector3 camPos = cc + camDir * 3.0f + Vector3.up * 1.35f, look = cc + Vector3.up * 0.95f;
                yield return new WaitForEndOfFrame();
                Render(camPos, look, Path.Combine(dir, tag + "_1prep.png"));
                Debug.Log($"[AttackTour] {tag} preparacion pose={(pose ? pose.ActivePose : "-")} capa={(pose ? pose.ActiveAccent : "-")}");
                Debug.Log($"[AttackTour] {tag} piernas prep: {LegReport(body)}");
                if (pose) { var sb = new System.Text.StringBuilder(); for (int i = 0; i < body.parts.Length; i++) if (pose.AccentDrives(i)) sb.Append(body.parts[i].role).Append(' '); var h = npc.HeldLimbs(); Debug.Log($"[AttackTour] {tag} capa mueve: {sb}; sujetos brazoD={h.rightArm} brazoI={h.leftArm} piernaD={h.rightLeg} piernaI={h.leftLeg}; brazos {string.Join("/", System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(body.parts, q => q.role.StartsWith("upper_arm")), q => Vector3.Angle(q.transform.up, Vector3.down).ToString("0")))}°"); }
                while (npc.State == NpcState.Windup) yield return null;
                float ta = Time.time; while (Time.time - ta < Mathf.Min(0.12f, LabBalance.Attack(id).active * 0.7f)) yield return null;
                yield return new WaitForEndOfFrame();
                Render(camPos, look, Path.Combine(dir, tag + "_2golpe.png"));
                if (id == AttackId.Kick)
                {   // de costado (90°, lado que patea): la patada va hacia adelante y de frente se acorta
                    Vector3 sideDir = Quaternion.Euler(0f, right ? 90f : -90f, 0f) * nowFace;
                    Render(cc + sideDir * 3.0f + Vector3.up * 1.0f, cc + Vector3.up * 0.8f, Path.Combine(dir, tag + "_3costado.png"));
                }
                Debug.Log($"[AttackTour] {tag} golpe pose={(pose ? pose.ActivePose : "-")} capa={(pose ? pose.ActiveAccent : "-")}");
                Debug.Log($"[AttackTour] {tag} piernas: {LegReport(body)}");
                if (id == AttackId.Kick)
                {   // muestreo del golpe completo (la captura es un instante)
                    float tk = Time.time;
                    while (Time.time - tk < 0.6f) { Debug.Log($"[AttackTour] {tag} t+{Time.time - tk:0.00} {npc.State} {LegReport(body)}"); float tw2 = Time.time; while (Time.time - tw2 < 0.06f) yield return null; }
                }
                float tr = Time.time; while (Time.time - tr < 4f && (npc.State == NpcState.Attack || npc.State == NpcState.Recover)) yield return null;
                float tw = Time.time; while (Time.time - tw < 2.5f) yield return null; // el jugador se levanta si lo tiraron
            }
            Debug.Log("[AttackTour] fin");
            Application.Quit();
        }

        /// Por pierna: giro real desde el reposo (relativo a la raiz) frente al giro que se le pide a la articulacion, y
        /// altura del pie sobre el piso.
        static string LegReport(NpcBody body)
        {
            var sb = new System.Text.StringBuilder(); var root = body.transform;
            foreach (var p in body.parts)
            {
                if (!p || !(p.role.StartsWith("thigh") || p.role.StartsWith("calf"))) continue;
                float real = Quaternion.Angle(p.transform.rotation, root.rotation * p.restLocalRot);
                float asked = p.joint ? Quaternion.Angle(Quaternion.identity, p.joint.targetRotation) : -1f;
                sb.Append($"{p.role} real={real:0}° pedido={asked:0}°");
                // direccion del segmento (eje local y, hacia abajo de pie) en el marco de la cara: x derecha, y arriba, z adelante
                Vector3 seg = p.transform.up; if (Vector3.Dot(root.rotation * (p.restLocalRot * Vector3.up), Vector3.down) < 0f) seg = -seg;
                Vector3 fwd = body.Forward; fwd.y = 0f; fwd.Normalize(); Vector3 right = Vector3.Cross(Vector3.up, fwd);
                sb.Append($" dir=({Vector3.Dot(seg, right):0.00},{seg.y:0.00},{Vector3.Dot(seg, fwd):0.00})");
                if (p.role.StartsWith("calf")) { var c = p.GetComponent<Collider>(); if (c) sb.Append($" pie_y={c.bounds.min.y:0.00}"); }
                sb.Append("; ");
            }
            Vector3 f0 = body.Forward; f0.y = 0f; f0.Normalize();
            sb.Append($"pelvis_inclinada={Vector3.SignedAngle(Vector3.up, root.up, Vector3.Cross(Vector3.up, f0)):0}° (+ = adelante)");
            return sb.ToString();
        }

        static void Render(Vector3 pos, Vector3 look, string file)
        {
            var main = Camera.main;
            var go = new GameObject("AttackTourCam"); var c = go.AddComponent<Camera>(); if (main) c.CopyFrom(main);
            go.transform.position = pos; go.transform.rotation = Quaternion.LookRotation(look - pos);
            c.fieldOfView = 52f; c.nearClipPlane = 0.05f;
            var rt = new RenderTexture(960, 720, 24); c.targetTexture = rt; c.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(960, 720, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 960, 720), 0, 0); tex.Apply();
            RenderTexture.active = prev; c.targetTexture = null;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Destroy(tex); rt.Release(); Destroy(rt); Destroy(go);
        }
    }
}
