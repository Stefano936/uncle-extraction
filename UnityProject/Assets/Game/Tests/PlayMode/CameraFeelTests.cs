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
                // paso fijo de 1/60 s: el tiron y el velo decaen segun el tiempo de cada cuadro, y justo despues de cargar la
                // escena un cuadro del editor puede durar 0,33 s (en el segundo cuadro ya casi no quedaba nada que medir)
                Time.captureDeltaTime = 1f / 60f;
                GameSettings.ReduceMotion = false;
                feel.Hit(0.85f, cam.transform.position + cam.transform.right * 2f);
                float peak = 0f, peakFlash = 0f;
                for (int k = 0; k < 3; k++) { yield return null; peak = Mathf.Max(peak, feel.Offset); peakFlash = Mathf.Max(peakFlash, feel.Flash); }
                Assert.Greater(peak, 0.5f, "el golpe se siente en la vista");
                Assert.Greater(peakFlash, 0.3f, "velo rojizo");
                t = Time.time; while (Time.time - t < 2.0f) yield return null;
                Assert.Less(feel.Offset, 0.05f, "vuelve sola");
                Assert.Less(Quaternion.Angle(cam.transform.localRotation, Quaternion.identity), 0.1f);
                Assert.AreEqual(0f, feel.Flash, 1e-3f);

                GameSettings.ReduceMotion = true;
                feel.Hit(0.85f, cam.transform.position + cam.transform.right * 2f);
                peak = 0f; peakFlash = 0f;
                for (int k = 0; k < 3; k++) { yield return null; peak = Mathf.Max(peak, feel.Offset); peakFlash = Mathf.Max(peakFlash, feel.Flash); }
                Assert.AreEqual(0f, peak, 1e-3f, "con Reducir movimiento la vista no se mueve");
                Assert.Greater(peakFlash, 0.3f, "el velo sigue avisando el golpe");
            }
            finally { GameSettings.ReduceMotion = reduce; Time.captureDeltaTime = 0f; }
        }

        /// Las herramientas de vistas fijas (recorrido de capturas, banco) sueltan la camara con FreeCamera: la vista pedida se
        /// mantiene, tambien mirando hacia la calle. Antes la sacudida le reescribia la rotacion y salian giradas.
        [UnityTest]
        public IEnumerator FreeCamera_KeepsTheRequestedView()
        {
            SceneManager.LoadScene("Bar_LastRound");
            float t = Time.realtimeSinceStartup; CameraFeel feel = null;
            while (Time.realtimeSinceStartup - t < 10f && !feel) { yield return null; feel = Object.FindAnyObjectByType<CameraFeel>(); }
            Assert.IsNotNull(feel);
            var cam = feel.GetComponentInChildren<Camera>(); var motor = feel.GetComponent<PlayerMotor>(); motor.enabled = false;
            var tr = CameraFeel.FreeCamera(cam);
            Assert.IsNull(tr.parent); Assert.IsFalse(feel.enabled);
            foreach (var look in new[] { new Vector3(0f, 0.6f, -12f), new Vector3(-6f, 1f, 2f), new Vector3(4f, 1f, 9f) })
            {
                var pos = new Vector3(0.5f, 1.6f, -6f); var want = Quaternion.LookRotation(look - pos);
                tr.SetPositionAndRotation(pos, want);
                for (int f = 0; f < 5; f++) yield return null;
                Assert.Less(Quaternion.Angle(want, tr.rotation), 0.5f, $"vista hacia {look}");
                Assert.Less(Vector3.Distance(pos, tr.position), 0.01f);
            }
        }
    }
}
