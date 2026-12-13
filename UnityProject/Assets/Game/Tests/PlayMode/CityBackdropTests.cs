using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 25: la ciudad sigue mas alla de la cuadra del bar (antes el mundo terminaba en x = +-17,6). Es solo fondo: sin
    /// colisiones ni sombras, nada dentro de la calle jugable, y el piso, la vereda y la pintura quedan planos.
    public class CityBackdropTests
    {
        static readonly string[] Ground = { "shell_city_asphalt", "shell_city_concrete", "shell_city_curb", "shell_city_paint" };

        [UnityTest]
        public IEnumerator City_IsBackdropOnly_OutsideTheStreet()
        {
            SceneManager.LoadScene("Bar_LastRound");
            yield return null; // LoadScene surte efecto en el cuadro siguiente
            var parts = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("shell_city_")).ToArray();
            Assert.GreaterOrEqual(parts.Length, 15, "edificios, ventanas, siluetas, balizas, faroles y piso");
            int buildingVerts = 0;
            foreach (var r in parts)
            {
                Assert.IsNull(r.GetComponent<Collider>(), r.name + " sin colision");
                Assert.AreEqual(ShadowCastingMode.Off, r.shadowCastingMode, r.name + " sin sombra");
                var mesh = r.GetComponent<MeshFilter>().sharedMesh; Assert.IsNotNull(mesh, r.name);
                var v = mesh.vertices; Assert.Greater(v.Length, 0, r.name);
                bool ground = Ground.Contains(r.name);
                foreach (var lp in v)
                {
                    var p = r.transform.TransformPoint(lp);
                    if (ground) { Assert.LessOrEqual(p.y, 0.04f, $"{r.name} plano"); continue; }
                    bool inStreet = Mathf.Abs(p.x) < 17.5f && p.z > -20.1f && p.z < -2.4f;
                    Assert.IsFalse(inStreet, $"{r.name}: {p} cae dentro de la calle jugable");
                    buildingVerts++;
                }
            }
            Assert.Greater(buildingVerts, 1000, "hay edificios");
            var lamp = parts.FirstOrDefault(r => r.name == "shell_city_lamp"); Assert.IsNotNull(lamp, "faroles");
            foreach (var lp in lamp.GetComponent<MeshFilter>().sharedMesh.vertices) Assert.GreaterOrEqual(Mathf.Abs(lamp.transform.TransformPoint(lp).x), 18f, "los faroles nuevos estan fuera de la cuadra del bar");
        }

        /// Sesion 25: cada farol de la ciudad alumbra la vereda con un foco hacia abajo, igual que el farol de la vereda del bar
        /// (mismo color, intensidad y apertura) pero sin sombra, sobre el cordon y fuera de la calle jugable.
        [UnityTest]
        public IEnumerator CityLamps_LightTheSidewalk_LikeTheBarLamp_WithoutShadows()
        {
            SceneManager.LoadScene("Bar_LastRound");
            yield return null;
            var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var bar = lights.FirstOrDefault(l => l.name == "Street_Light"); Assert.IsNotNull(bar, "farol de la vereda del bar");
            var lamps = lights.Where(l => l.name == "City_Lamp_Light").OrderBy(l => l.transform.position.x).ToArray();
            Assert.AreEqual(6, lamps.Length, "uno por farol");
            CollectionAssert.AreEqual(new[] { -47f, -33f, -19f, 19f, 33f, 47f }, lamps.Select(l => Mathf.Round(l.transform.position.x)).ToArray());
            foreach (var l in lamps)
            {
                Vector3 p = l.transform.position;
                Assert.AreEqual(LightType.Spot, l.type, "foco");
                Assert.AreEqual(LightShadows.None, l.shadows, "sin sombra: seis luces mas no deben pesar");
                Assert.Less(l.transform.forward.y, -0.99f, "apunta hacia abajo");
                Assert.That(p.y, Is.InRange(3.8f, 4.4f), "a la altura de la luminaria");
                Assert.That(p.z, Is.InRange(-10f, -9f), "sobre el borde de la calle");
                Assert.AreEqual(bar.color, l.color, "mismo sodio que el farol del bar");
                Assert.AreEqual(bar.intensity, l.intensity, 0.01f, "misma intensidad");
                Assert.LessOrEqual(l.range, bar.range, "no llega mas lejos que el del bar");
                Assert.IsTrue(l.enabled && l.gameObject.activeInHierarchy, "encendido");
            }
        }
    }
}
