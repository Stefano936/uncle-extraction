using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 21 (UE-15): el tio se levanta con una secuencia (piso -> agachado -> de pie) en lugar de aparecer de pie.
    /// Comprueba el recorrido de la cadera, que ninguna parte se hunda en el piso, que termine de pie y con fisica, y que
    /// agarrarlo a mitad de camino corte la secuencia (sigue en el piso).
    [Timeout(120000)]
    public class UncleGetUpTests
    {
        NpcBrain npc; NpcBody body; PlayerMotor player; PlayerHands hands;

        [UnitySetUp]
        public IEnumerator Load()
        {
            LabInput.ClearSimulated();
            SceneManager.LoadScene("Bar_LastRound");
            yield return null; yield return new WaitForFixedUpdate();
            for (float t = 0; t < 5f && PlayerControls.Local == null; t += Time.unscaledDeltaTime) yield return null;
            Assert.IsNotNull(PlayerControls.Local);
            npc = Object.FindAnyObjectByType<NpcBrain>(); body = npc.GetComponent<NpcBody>();
            player = Object.FindAnyObjectByType<PlayerMotor>(); hands = player.GetComponent<PlayerHands>();
            npc.brainEnabled = false;
            yield return new WaitForFixedUpdate();
        }

        void PlacePlayer(Vector3 pos) { player.Body.position = pos; player.transform.position = pos; player.Body.linearVelocity = Vector3.zero; }

        IEnumerator LayDown()
        {
            Vector3 c = body.Body.position + body.Forward * 1.2f; c.y = 0f;
            Quaternion lying = Quaternion.LookRotation(Vector3.up, -body.Forward);
            body.TeleportTo(c + Vector3.up * 0.25f, lying); body.SetFallen("prueba");
            yield return new WaitForSeconds(body.standUpDelay + 0.6f);
        }

        [UnityTest]
        public IEnumerator GetsUp_ThroughACrouch_WithoutSinking_AndEndsUprightWithPhysics()
        {
            Assert.IsTrue(UncleGetUp.Enabled);
            PlacePlayer(new Vector3(-5f, 0f, 6f));
            yield return LayDown();
            float floor = 0f, lyingY = body.pelvis.position.y;
            Assert.IsTrue(body.TryStandUp(), "hay lugar para pararse");
            Assert.IsTrue(body.GettingUp, "empieza la secuencia");
            Assert.AreEqual(NpcPosture.Fallen, body.Posture, "hasta terminar sigue en el piso");
            float minPart = 99f, crouchY = float.NaN, t0 = Time.time;
            while (body.GettingUp && Time.time - t0 < 3f)
            {
                yield return new WaitForFixedUpdate();
                foreach (var c in body.Colliders) minPart = Mathf.Min(minPart, c.bounds.min.y - floor); // piezas visibles (la raiz tiene su origen a la altura de los pies)
                if (float.IsNaN(crouchY) && Time.time - t0 >= UncleGetUp.ToCrouch) crouchY = body.pelvis.position.y;
            }
            float took = Time.time - t0;
            yield return new WaitForFixedUpdate();
            float standY = body.pelvis.position.y;
            Debug.Log($"[GetUp] cadera acostado {lyingY:0.00} -> agachado {crouchY:0.00} -> de pie {standY:0.00} en {took:0.00} s; parte mas baja {minPart:0.00}");
            Assert.AreEqual(NpcPosture.Upright, body.Posture, "termina de pie");
            Assert.IsFalse(body.GettingUp);
            Assert.That(took, Is.InRange(UncleGetUp.ToCrouch + UncleGetUp.ToStand - 0.1f, UncleGetUp.ToCrouch + UncleGetUp.ToStand + 0.3f), "dura la secuencia, no aparece de pie");
            Assert.IsTrue(body.AllBodies.All(b => !b.isKinematic), "vuelve a la fisica");
            Assert.Less(crouchY, standY - 0.25f, "pasa por agachado (cadera baja)");
            Assert.Greater(crouchY, lyingY - 0.05f, "y sube desde el piso");
            Assert.Greater(minPart, -0.08f, "ninguna parte se hunde en el piso");
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(NpcPosture.Upright, body.Posture, "se mantiene de pie");
        }

        [UnityTest]
        public IEnumerator GrabbingHimWhileHeGetsUp_StopsIt_AndHeStaysDown()
        {
            yield return LayDown();
            Vector3 mid = Vector3.zero; foreach (var c in body.Colliders) mid += c.bounds.center; mid /= body.Colliders.Count;
            Vector3 near = mid + Vector3.Cross(Vector3.up, body.Forward).normalized * 0.5f; near.y = 0f; PlacePlayer(near);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(body.TryStandUp()); Assert.IsTrue(body.GettingUp);
            yield return new WaitForSeconds(0.35f);
            var s = GrabSocket.All.Where(x => body.Owns(x.body) && x.socketId.StartsWith("ankle")).First();
            Vector3 mid2 = Vector3.zero; foreach (var c in body.Colliders) mid2 += c.bounds.center; mid2 /= body.Colliders.Count;
            Vector3 away = s.Position - mid2; away.y = 0f; Vector3 stand = s.Position + away.normalized * 0.55f; stand.y = 0f;
            PlacePlayer(stand); player.SetYawPitch(Quaternion.LookRotation(-away).eulerAngles.y, 60f);
            yield return new WaitForFixedUpdate();
            hands.DebugHoldLeft = true;
            var res = hands.ForceGrab(0, s);
            Assert.AreEqual(GrabResult.Ok, res, $"lo agarra a mitad de camino ({s.socketId} a {Vector3.Distance(s.Position, hands.cam.transform.position):0.00} m)");
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            Assert.IsFalse(body.GettingUp, "agarrarlo corta la secuencia");
            Assert.AreEqual(NpcPosture.Fallen, body.Posture, "sigue en el piso");
            Assert.IsTrue(body.AllBodies.All(b => !b.isKinematic), "vuelve a la fisica: el agarre lo mueve");
            Assert.IsFalse(body.CanTryStandUp, "espera de nuevo antes de intentarlo");
            hands.DebugHoldLeft = false;
        }
    }
}
