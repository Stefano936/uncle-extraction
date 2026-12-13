using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 25: la camioneta espera con el motor en marcha (sonido 3D en el frente) y afuera se oye la calle de noche,
    /// que adentro del bar queda apagada detras de la pared.
    public class StreetPlayTests
    {
        [UnityTest]
        public IEnumerator Van_Idles_AtItsEngine_AndTheStreetIsLouderOutside()
        {
            SceneManager.LoadScene("Bar_LastRound");
            yield return null; // LoadScene surte efecto en el cuadro siguiente
            float t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < 10f && !(GameAudio.Instance && GameAudio.Instance.VanIdleSource && GameAudio.Instance.StreetSource && GameAudio.Instance.StreetSource.isPlaying)) yield return null;
            var ga = GameAudio.Instance; Assert.IsNotNull(ga);
            var idle = ga.VanIdleSource; Assert.IsNotNull(idle, "motor de la camioneta"); Assert.IsTrue(idle.isPlaying, "en marcha");
            Assert.AreEqual(1f, idle.spatialBlend, 1e-3f, "sale de la camioneta");
            var layout = LevelLayout.Current; Assert.IsNotNull(layout);
            Assert.Less(Mathf.Abs(idle.transform.position.z - layout.vanCabZ), 1.5f, "en el frente (cabina)");
            Assert.Less(Mathf.Abs(idle.transform.position.x - layout.vanAxisX), 1.0f);
            var street = ga.StreetSource; Assert.IsTrue(street.isPlaying, "la calle suena");

            // escuchar desde adentro y desde la vereda: una camara de prueba toma el lugar de la del jugador (si la hay; en la tanda
            // completa puede no haber ninguna o aparecer durante la espera, asi que se le saca la etiqueta a toda otra principal)
            var retagged = new System.Collections.Generic.List<GameObject>();
            var probe = new GameObject("ListenerProbe").AddComponent<Camera>(); probe.enabled = true;
            void Claim()
            {
                foreach (var g in GameObject.FindGameObjectsWithTag("MainCamera")) if (g != probe.gameObject) { g.tag = "Untagged"; retagged.Add(g); }
                probe.tag = "MainCamera";
            }
            IEnumerator Listen(float z)
            {
                probe.transform.position = new Vector3(0f, 1.6f, z);
                float w = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - w < 1.5f) { Claim(); yield return null; } // el filtro se acomoda en ~0,5 s
                Assert.AreEqual(probe, Camera.main, "escucha la camara de prueba");
            }
            try
            {
                yield return Listen(layout.doorZ + 4f);
                float inside = street.volume, insideCut = ga.StreetCutoff;
                yield return Listen(layout.doorZ - 3f);
                float outside = street.volume, outsideCut = ga.StreetCutoff;
                Assert.Greater(outside, inside * 2.5f, $"afuera mas fuerte ({outside:F3} contra {inside:F3})");
                Assert.Greater(outsideCut, insideCut * 4f, "adentro queda apagada (filtro de pared)");
            }
            finally { Object.Destroy(probe.gameObject); foreach (var g in retagged) if (g) g.tag = "MainCamera"; }
        }
    }
}
