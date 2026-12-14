using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 25: el piso del salon tiene desgaste (paso gastado, marcas de taco, cerveza seca, vasos volcados) en un lote de
    /// quads transparentes. Son solo presentacion: dentro del salon, apenas sobre la baldosa y bajo el papel picado, sin
    /// colision ni sombra, y el atlas no se repite (si se repitiera, cada celda sangraria en la de al lado).
    public class FloorWearTests
    {
        [UnityTest]
        public IEnumerator FloorWear_IsFlatDecals_InsideTheRoom_BetweenTileAndConfetti()
        {
            SceneManager.LoadScene("Bar_LastRound");
            yield return null; // LoadScene surte efecto en el cuadro siguiente
            var r = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).SingleOrDefault(m => m.name == "shell_floor_wear");
            Assert.IsNotNull(r, "desgaste del piso");
            Assert.IsNull(r.GetComponent<Collider>(), "no se pisa: no hay colision");
            Assert.AreEqual(ShadowCastingMode.Off, r.shadowCastingMode, "sin sombra");
            var mat = r.sharedMaterial;
            Assert.GreaterOrEqual(mat.renderQueue, (int)RenderQueue.Transparent, "transparente: la baldosa se ve debajo");
            Assert.AreEqual(TextureWrapMode.Clamp, mat.mainTexture.wrapMode, "atlas sin repetir");

            var floor = GameObject.Find("Floor_Interior").GetComponent<Renderer>().bounds;
            float confetti = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(m => m.name == "Confetti").Min(m => m.bounds.min.y);
            var v = r.GetComponent<MeshFilter>().sharedMesh.vertices.Select(r.transform.TransformPoint).ToArray();
            Assert.AreEqual(0, v.Length % 4, "un quad por marca");
            Assert.GreaterOrEqual(v.Length / 4, 25, "paso, marcas y manchas");
            foreach (var p in v)
            {
                Assert.Greater(p.y, floor.max.y, $"{p} sobre la baldosa");
                Assert.Less(p.y, confetti, $"{p} bajo el papel picado");
                Assert.That(p.x, Is.InRange(floor.min.x, floor.max.x), $"{p} dentro del salon");
                Assert.That(p.z, Is.InRange(floor.min.z, floor.max.z), $"{p} dentro del salon");
            }
        }
    }
}
