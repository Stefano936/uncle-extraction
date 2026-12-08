using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 22: suelto y lejos de su banco, el tio volvia en linea recta: en Ruta estrecha quedaba caminando contra la
    /// barricada (mas de 4 min en las tandas del bot) y en Karaoke contra las mesas.
    public class UncleGoesHomeTests
    {
        RoundDirector round; NpcBrain npc; NpcBody body; PlayerMotor me;

        [UnitySetUp]
        public IEnumerator Load()
        {
            GrabRegistry.Verbose = false; LabInput.ClearSimulated();
            SceneManager.LoadScene("Bar_LastRound");
            yield return null; yield return new WaitForFixedUpdate();
            for (float t = 0; t < 5f && PlayerControls.Local == null; t += Time.unscaledDeltaTime) yield return null;
            Assert.IsNotNull(PlayerControls.Local);
            round = Object.FindAnyObjectByType<RoundDirector>(); npc = Object.FindAnyObjectByType<NpcBrain>(); body = npc.GetComponent<NpcBody>();
            me = PlayerControls.Local.GetComponent<PlayerMotor>();
        }
        [UnityTearDown]
        public IEnumerator TearDown() { Time.captureDeltaTime = 0f; if (round) round.challenge = ChallengeMode.Standard; yield return null; }

        static bool Fits(Vector3 at) => !Physics.CheckCapsule(at + Vector3.up * 0.5f, at + Vector3.up * 1.4f, 0.4f, ~0, QueryTriggerInteraction.Ignore);

        [UnityTest, Timeout(900000)]
        public IEnumerator FromAnywhere_HeGetsBackToHisSpot([Values(ChallengeMode.Standard, ChallengeMode.NoCart, ChallengeMode.Narrow, ChallengeMode.Karaoke)] ChallengeMode mode)
        {
            Time.captureDeltaTime = Time.fixedDeltaTime; round.challenge = mode; round.Restart(); yield return null; yield return null; yield return new WaitForFixedUpdate();
            me.ResetState(); me.Body.isKinematic = true; me.Body.position = me.transform.position = new Vector3(0f, 0f, -18f); // sin nadie cerca
            body.TeleportTo(new Vector3(0f, 0f, -14f), Quaternion.identity); yield return new WaitForFixedUpdate();
            var from = new List<Vector3>();
            for (float x = -8f; x <= 8f; x += 2f) for (float z = -0.8f; z <= 9f; z += 1.4f) { var p = new Vector3(x, 0f, z); if (Fits(p)) from.Add(p); }
            from.Add(new Vector3(0f, 0f, -5f)); from.Add(new Vector3(4f, 0f, -4f)); from.Add(new Vector3(-4f, 0f, -4f));
            var bad = new List<string>(); float worst = 0f;
            foreach (var p in from)
            {
                body.ResetState(); npc.ResetState(); body.TeleportTo(p, Quaternion.identity);
                float t = 0f; bool home = false; Vector3 H = npc.home.position; H.y = 0f;
                for (; t < 25f && !home; t += Time.fixedDeltaTime)
                {
                    yield return new WaitForFixedUpdate();
                    Vector3 q = npc.transform.position; q.y = 0f; home = Vector3.Distance(q, H) <= 1.0f;
                }
                worst = Mathf.Max(worst, t);
                if (!home) bad.Add($"desde {p}: a los 25 s en {npc.transform.position}, {npc.State}, {body.Posture}");
            }
            Debug.Log($"[Home] {mode}: {from.Count - bad.Count}/{from.Count} llegan; el mas lento {worst:0.0} s; grilla {npc.Route.BuildMs:0.0} ms, busqueda {npc.Route.SearchMs:0.00} ms; jugador en {me.transform.position}\n" + string.Join("\n", bad));
            Assert.Greater(from.Count, 40); Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        /// Con el carrito en el medio: lo rodea; si tapa el unico paso de Ruta estrecha, va igual y lo empuja.
        [UnityTest, Timeout(900000)]
        public IEnumerator CartInTheWay_HeStillGetsBack([Values(30, 60, 120)] int fps)
        {
            Time.captureDeltaTime = 1f / fps; var bad = new List<string>(); var cart = TransportCart.Instance; var rb = cart.GetComponent<Rigidbody>(); int n = 0;
            foreach (var mode in new[] { ChallengeMode.Standard, ChallengeMode.Narrow })
            {
                round.challenge = mode; round.Restart(); yield return new WaitForSeconds(0.5f);
                me.ResetState(); me.Body.isKinematic = true; me.Body.position = me.transform.position = new Vector3(0f, 0f, -18f);
                var spots = mode == ChallengeMode.Standard
                    ? new[] { new Vector3(1.5f, 0f, 2.4f), new Vector3(2.6f, 0f, 4.2f), new Vector3(3.6f, 0f, 5.6f) }
                    : new[] { new Vector3(-1.6f, 0f, 2.2f), new Vector3(-2.6f, 0f, 6.2f), new Vector3(-2.6f, 0f, 4f) };
                foreach (var at in spots) foreach (int yaw in new[] { 0, 45, 90, 135 })
                {
                    if (mode == ChallengeMode.Narrow && at.z == 4f && yaw != 0) continue; // atravesado no entra en el paso
                    cart.ResetState(); body.ResetState(); npc.ResetState(); var r = Quaternion.Euler(0, yaw, 0);
                    rb.linearVelocity = rb.angularVelocity = Vector3.zero; rb.position = at; rb.rotation = r; rb.transform.SetPositionAndRotation(at, r);
                    body.TeleportTo(new Vector3(0f, 0f, -0.6f), Quaternion.identity); float t = 0f; bool home = false; Vector3 H = npc.home.position; H.y = 0f; n++;
                    for (; t < 40f && !home; t += Time.fixedDeltaTime) { yield return new WaitForFixedUpdate(); Vector3 q = npc.transform.position; q.y = 0f; home = Vector3.Distance(q, H) <= 1.0f; }
                    string res = $"{mode} carrito {at} yaw {yaw}: {(home ? $"llega en {t:0.0} s" : $"a los 40 s en {npc.transform.position}")}, carrito corrido {Vector3.Distance(rb.position, at):0.0} m";
                    Debug.Log($"[HomeCart] {fps} fps {res}"); if (!home) bad.Add(res);
                }
            }
            Assert.AreEqual(21, n); Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
