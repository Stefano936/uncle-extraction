using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 21 (UE-15): movimiento propio del tio (UncleMotion). Comprueba que la capa responde a la accion real: da pasos
    /// cuando el cuerpo se desplaza y no cuando esta quieto, mira hacia el jugador, se apaga durante un ataque y no le impide
    /// volver caminando a su banco ni lo hace girar sobre si mismo. No juzga si se ve bien: eso queda para las capturas.
    [Timeout(120000)]
    public class UncleMotionTests
    {
        NpcBrain npc; NpcBody body; PlayerMotor player; UncleMotion motion; LevelLayout L;

        [UnitySetUp]
        public IEnumerator Load()
        {
            LabInput.ClearSimulated();
            SceneManager.LoadScene("Bar_LastRound");
            yield return null; yield return new WaitForFixedUpdate();
            for (float t = 0; t < 5f && PlayerControls.Local == null; t += Time.unscaledDeltaTime) yield return null;
            Assert.IsNotNull(PlayerControls.Local);
            npc = Object.FindAnyObjectByType<NpcBrain>(); body = npc.GetComponent<NpcBody>();
            player = Object.FindAnyObjectByType<PlayerMotor>(); L = LevelLayout.Current;
            yield return new WaitForFixedUpdate();
            motion = npc.GetComponent<UncleMotion>();
        }

        void PlacePlayer(Vector3 pos, float yaw) { player.Body.position = pos; player.transform.position = pos; player.Body.linearVelocity = Vector3.zero; player.SetYawPitch(yaw, 15f); }

        [UnityTest]
        public IEnumerator Idle_NoSteps_AndTheHeadTurnsTowardsThePlayer()
        {
            Assert.IsTrue(body.Articulated, "el bar usa el tio articulado");
            Assert.IsNotNull(motion, "UncleAttackPose agrega la capa de movimiento"); Assert.IsTrue(motion.Ready);
            npc.brainEnabled = false;
            Vector3 head = body.head.position, fwd = body.Forward, right = Vector3.Cross(Vector3.up, fwd);
            foreach (float side in new[] { 1f, -1f })
            {
                Vector3 at = head + (fwd * 1.6f + right * 1.6f * side); at.y = 0f;
                PlacePlayer(at, 0f);
                for (float t = 0; t < 2.5f; t += Time.deltaTime) { player.Body.linearVelocity = Vector3.zero; yield return null; }
                Debug.Log($"[Motion] jugador a la {(side > 0 ? "derecha" : "izquierda")}: mirada {motion.HeadLook}, paso {motion.GaitAmplitude:0.00}");
                Assert.Less(motion.GaitAmplitude, 0.1f, "quieto no da pasos");
                Assert.Greater(motion.HeadLook.x * side, 20f, "gira la cabeza hacia el lado del jugador");
            }
        }

        [UnityTest]
        public IEnumerator Walking_StepsWithTheRealDisplacement_AndStillGetsHome_WithoutSpinning()
        {
            npc.brainEnabled = true;
            PlacePlayer(new Vector3(-5f, 0f, 6f), 0f); // lejos: sin agarres ni ataques
            Vector3 start = new Vector3(L.doorX + 0.2f, 0f, L.doorZ + 2.5f);
            body.TeleportTo(start, Quaternion.LookRotation(Vector3.back * body.FaceSign, Vector3.up)); // de espaldas a su banco
            float maxAmp = 0f, t0 = Time.time, travelled = 0f, maxYawRate = 0f, tiltSum = 0f, maxTilt = 0f; int tiltN = 0; Vector3 last = body.Body.position; int fast = 0, frames = 0;
            while (Time.time - t0 < 12f)
            {
                yield return new WaitForFixedUpdate();
                Vector3 p = body.Body.position; Vector3 d = p - last; d.y = 0f; travelled += d.magnitude; last = p;
                float sp = d.magnitude / Time.fixedDeltaTime;
                if (sp > 0.4f) { maxAmp = Mathf.Max(maxAmp, motion.GaitAmplitude); if (body.Posture == NpcPosture.Upright && npc.State == NpcState.Escape) { tiltSum += body.TiltDeg; tiltN++; maxTilt = Mathf.Max(maxTilt, body.TiltDeg); } }
                float yawRate = Mathf.Abs(body.Body.angularVelocity.y) * Mathf.Rad2Deg; frames++;
                if (body.Posture == NpcPosture.Upright) { maxYawRate = Mathf.Max(maxYawRate, yawRate); if (yawRate > 200f) fast++; }
                if (npc.State == NpcState.Loiter && Vector3.Distance(p, body.SpawnPosition) < 1.2f && Time.time - t0 > 2f) break;
            }
            float meanTilt = tiltN > 0 ? tiltSum / tiltN : 0f;
            Debug.Log($"[Motion] caminata: {travelled:0.0} m en {Time.time - t0:0.0} s, paso max {maxAmp:0.00}, inclinacion media {meanTilt:0.0} max {maxTilt:0.0} grados, giro max {maxYawRate:0} grados/s ({fast} cuadros > 200), postura {body.Posture}, estado {npc.State}");
            Assert.Greater(travelled, 2f, "camina");
            Assert.Greater(maxAmp, 0.4f, "al desplazarse da pasos");
            Assert.Less(Vector3.Distance(body.Body.position, body.SpawnPosition), 1.5f, "llega a su banco caminando");
            Assert.Less(fast, frames / 10, "no gira sobre si mismo");
            Assert.Less(meanTilt, 15f, "camina erguido, no volcado hacia adelante (UE-15)");
        }

        [UnityTest]
        public IEnumerator Attack_TakesOverTheLimbs()
        {
            npc.brainEnabled = true;
            Vector3 at = body.Body.position + body.Forward * 1.0f; at.y = 0f; PlacePlayer(at, 0f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(npc.ForceAttack(AttackId.Slap));
            float maxAmp = 0f;
            for (float t = 0; t < 1.5f; t += Time.deltaTime)
            {
                if (npc.State == NpcState.Windup || npc.State == NpcState.Attack) maxAmp = Mathf.Max(maxAmp, motion.GaitAmplitude);
                yield return null;
            }
            Assert.Less(maxAmp, 0.15f, "durante el ataque mandan las poses del ataque, no el paso");
        }
    }
}
