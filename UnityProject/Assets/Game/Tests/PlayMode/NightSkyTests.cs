using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 25: la calle tiene cielo propio (UncleExtraction/NightSky) en lugar del procedural de Unity, que daba un azul
    /// plano. La luna tiene que estar de donde viene la luz de luna de la escena (si no, las sombras la contradicen) y por
    /// encima de los techos; el shader tiene que poder dibujarse en esta maquina.
    public class NightSkyTests
    {
        [UnityTest]
        public IEnumerator Street_UsesTheNightSky_WithTheMoonWhereItsLightComesFrom()
        {
            SceneManager.LoadScene("Bar_LastRound");
            yield return null; // LoadScene surte efecto en el cuadro siguiente
            var sky = RenderSettings.skybox;
            Assert.IsNotNull(sky, "la escena tiene cielo");
            Assert.AreEqual("UncleExtraction/NightSky", sky.shader.name, "cielo propio, no el procedural");
            Assert.IsTrue(sky.shader.isSupported, "el shader del cielo se puede dibujar");
            var moonLight = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            Assert.IsNotNull(moonLight, "luz de luna");
            Vector3 moon = ((Vector3)sky.GetVector("_MoonDir")).normalized;
            Assert.Greater(Vector3.Dot(moon, -moonLight.transform.forward), 0.999f, "la luna esta de donde viene su luz");
            Assert.Greater(moon.y, 0.3f, "la luna queda por encima de los techos");
            Assert.That(sky.GetFloat("_StarDensity"), Is.InRange(0.0005f, 0.01f), "estrellas escasas: es una ciudad");
            Assert.That(sky.GetFloat("_MoonSize"), Is.InRange(0.5f, 3f), "luna de tamaño creible");
        }
    }
}
