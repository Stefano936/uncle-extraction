using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 25: la vista del jugador local responde a los golpes y vuelve sola; con Reducir movimiento no se sacude.
    public class CameraFeelTests
    {
        [UnityTest]
        public IEnumerator Hit_ShakesTheView_ThenSettles_AndReduceMotionKeepsItStill()
        {
            SceneManager.LoadScene("Bar_LastRound");
            float t = Time.realtimeSinceStartup; CameraFeel feel = null;
            while (Time.realtimeSinceStartup - t < 10f && !feel) { yield return null; feel = Object.FindAnyObjectByType<CameraFeel>(); }
            Assert.IsNotNull(feel, "el jugador local lleva CameraFeel");
            var cam = feel.GetComponentInChildren<Camera>(); Assert.IsNotNull(cam);
            bool reduce = GameSettings.ReduceMotion;
            try
            {
                GameSettings.ReduceMotion = false;
                feel.Hit(0.85f, cam.transform.position + cam.transform.right * 2f);
                yield return null; yield return null;
                Assert.Greater(feel.Offset, 0.5f, "el golpe se siente en la vista");
                Assert.Greater(feel.Flash, 0.3f, "velo rojizo");
                t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < 2.0f) yield return null;
                Assert.Less(feel.Offset, 0.05f, "vuelve sola");
                Assert.Less(Quaternion.Angle(cam.transform.localRotation, Quaternion.identity), 0.1f);
                Assert.AreEqual(0f, feel.Flash, 1e-3f);

                GameSettings.ReduceMotion = true;
                feel.Hit(0.85f, cam.transform.position + cam.transform.right * 2f);
                yield return null; yield return null;
                Assert.AreEqual(0f, feel.Offset, 1e-3f, "con Reducir movimiento la vista no se mueve");
                Assert.Greater(feel.Flash, 0.3f, "el velo sigue avisando el golpe");
            }
            finally { GameSettings.ReduceMotion = reduce; }
        }
    }
}
