using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 25: la camara que se ve mientras se conecta encuadra la calle (la camioneta abierta y la puerta del bar; antes,
    /// el techo desde arriba con el horizonte negro) y se apaga cuando aparece la camara del jugador: antes seguia dibujando
    /// la escena entera por debajo, cada cuadro.
    public class OverviewCameraTests
    {
        [UnityTest]
        public IEnumerator Overview_FramesVanAndDoor_AndTurnsOffWithThePlayerCamera()
        {
            SceneManager.LoadScene("Bar_LastRound");
            yield return null; // LoadScene surte efecto en el cuadro siguiente
            var ov = GameObject.Find("Overview_Camera"); Assert.IsNotNull(ov); Assert.AreEqual(SceneManager.GetActiveScene(), ov.scene);
            var cam = ov.GetComponent<Camera>(); var L = LevelLayout.Current; Assert.IsNotNull(L);
            var door = new Vector3(L.doorX, 1.2f, L.doorZ); var van = new Vector3(L.vanAxisX, 1.2f, L.vanRearZ); // la caja abierta
            foreach (var p in new[] { door, van })
            {
                var v = cam.WorldToViewportPoint(p);
                Assert.Greater(v.z, 0f, $"{p} delante"); Assert.That(v.x, Is.InRange(0.08f, 0.92f), $"{p} en cuadro"); Assert.That(v.y, Is.InRange(0.08f, 0.92f), $"{p} en cuadro");
            }
            Assert.Less(cam.transform.position.y, 4f, "a la altura de la calle, no desde arriba");

            float t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < 10f && !(PlayerControls.Local && Camera.main)) yield return null;
            Assert.IsNotNull(PlayerControls.Local, "aparece el jugador local"); yield return null;
            Assert.IsFalse(cam.enabled, "no dibuja por debajo de la camara del jugador");
            Assert.AreNotEqual(cam, Camera.main);
        }
    }
}
