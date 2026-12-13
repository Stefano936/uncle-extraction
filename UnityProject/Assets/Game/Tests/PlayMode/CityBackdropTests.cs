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
    }
}
