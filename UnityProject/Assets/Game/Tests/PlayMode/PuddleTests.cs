using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 25: charcos en la calle (quads transparentes con forma irregular que oscurecen el asfalto y suman el reflejo de
    /// las sondas) en lugar de tres discos opacos de borde duro. Son solo presentacion: planos, sin colision ni sombra, fuera
    /// de la camioneta y de los autos. Las sondas de la calle se capturan a la altura de los ojos y fuera de la camioneta
    /// (la anterior estaba arriba del techo y media esfera veia chapa) y cubren los charcos de la calzada.
    public class PuddleTests
    {
        // caja de la camioneta (BarDressing.Van): x +-1,25, z -9,25 a -14,65
        static readonly Rect Van = Rect.MinMaxRect(-1.25f, -14.65f, 1.25f, -9.25f);

        [UnityTest]
        public IEnumerator Puddles_AreFlatDecals_AwayFromTheVanAndCars_AndTheStreetProbesSeeThem()
        {
            SceneManager.LoadScene("Bar_LastRound");
            yield return null; // LoadScene surte efecto en el cuadro siguiente
            Assert.IsFalse(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => t.name == "Puddle"), "sin los discos opacos de antes");
            var r = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).SingleOrDefault(m => m.name == "shell_puddles");
            Assert.IsNotNull(r, "charcos");
            Assert.IsNull(r.GetComponent<Collider>(), "no se pisan: no hay colision");
            Assert.AreEqual(ShadowCastingMode.Off, r.shadowCastingMode, "sin sombra");
            var mat = r.sharedMaterial;
            Assert.GreaterOrEqual(mat.renderQueue, (int)RenderQueue.Transparent, "transparente: el asfalto se ve debajo");
            Assert.IsNotNull(mat.GetTexture("_SpecGlossMap"), "reflectancia y lisura por textura: fuera de la forma no brilla");

            var cars = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Parked_Car").ToArray();
            Assert.GreaterOrEqual(cars.Length, 3, "autos de enfrente");
            var carRects = cars.Select(c =>
            {
                var b = c.GetComponentsInChildren<Renderer>().Select(x => x.bounds).Aggregate((a, x) => { a.Encapsulate(x); return a; });
                return Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z);
            }).ToArray();
            var probes = Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None).Where(p => p.name.StartsWith("Probe_Street")).ToArray();
            Assert.AreEqual(2, probes.Length, "una sonda a cada lado de la camioneta");
            foreach (var p in probes)
            {
                Assert.IsTrue(p.boxProjection, p.name + " con proyeccion de caja");
                var c = p.transform.position;
                Assert.Less(c.y, 2.5f, p.name + " a la altura de los ojos");
                Assert.Greater(Mathf.Abs(c.x) - Van.xMax, 2f, p.name + " fuera de la camioneta");
            }

            var v = r.GetComponent<MeshFilter>().sharedMesh.vertices.Select(r.transform.TransformPoint).ToArray();
            Assert.AreEqual(0, v.Length % 4, "un quad por charco");
            Assert.GreaterOrEqual(v.Length / 4, 12, "charcos en el cordon, la calle y la vereda");
            for (int i = 0; i < v.Length; i += 4)
            {
                var q = v.Skip(i).Take(4).ToArray();
                foreach (var p in q) Assert.That(p.y, Is.InRange(0f, 0.03f), "a ras del piso");
                var rect = Rect.MinMaxRect(q.Min(p => p.x), q.Min(p => p.z), q.Max(p => p.x), q.Max(p => p.z));
                var center = (q[0] + q[2]) * 0.5f;
                Assert.IsFalse(rect.Overlaps(Van), $"charco en {center} debajo de la camioneta");
                foreach (var car in carRects) Assert.IsFalse(rect.Overlaps(car), $"charco en {center} debajo de un auto");
                bool road = center.z < -8.5f && Mathf.Abs(center.x) < 24f;
                if (road) Assert.IsTrue(probes.Any(p => p.bounds.Contains(center + Vector3.up * 0.1f)), $"el charco en {center} refleja una sonda de la calle");
            }
        }
    }
}
