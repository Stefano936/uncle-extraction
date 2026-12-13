using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 25: detras de la barra hay un barman. Solo se ve (sin colliders ni cuerpos), trabaja a un costado de la linea del
    /// tio, en el pasillo entre la barra y el estante; con la campana se acerca y levanta la mano, y con los vasos se agarra la cabeza.
    public class BarmanTests
    {
        static IEnumerator Wait(float s) { float t = Time.time; while (Time.time - t < s) yield return null; }

        [UnityTest]
        public IEnumerator Barman_StandsBehindTheBar_AndReactsToBellAndGlasses()
        {
            SceneManager.LoadScene("Bar_LastRound");
            yield return null; // LoadScene surte efecto en el cuadro siguiente
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 10f && !(Barman.Instance && Barman.Instance.Avatar && Barman.Instance.Avatar.Built && BarProps.Instance)) yield return null;
            var b = Barman.Instance; Assert.IsNotNull(b, "hay barman"); Assert.AreEqual(SceneManager.GetActiveScene(), b.gameObject.scene);
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                yield return Wait(0.5f);
                var av = b.Avatar; var root = av.transform;
                Assert.IsEmpty(b.GetComponentsInChildren<Collider>(true), "solo se ve: sin colliders");
                Assert.IsEmpty(b.GetComponentsInChildren<Rigidbody>(true), "sin cuerpos");
                Assert.Greater(b.GetComponentsInChildren<Renderer>().Length, 30, "es un personaje armado");
                Vector3 p = root.position;
                Assert.That(p.z, Is.InRange(9.35f, 9.65f), "entre la barra (9,3) y el estante (9,7)");
                Assert.Less(p.x, 4.5f - 0.4f, "a un costado de la linea del tio");
                Assert.AreEqual(0f, p.y, 0.01f);
                Assert.Greater(Vector3.Dot(root.forward, Vector3.back), 0.95f, "mira al salon");
                Assert.AreEqual(Barman.Mood.Polish, b.State);
                float restX = p.x;

                // campana (llega a todos los pares por RPC): se acerca y levanta la mano derecha
                BarProps.Instance.BellFx(-1);
                yield return Wait(1.5f);
                Assert.AreEqual(Barman.Mood.LastCall, b.State);
                Assert.Greater(root.position.x, restX + 0.35f, "se acerca");
                Assert.Less(root.position.x, 4.5f - 0.3f, "sin pasar al frente del tio");
                Assert.Greater(av.ShowHand(1).position.y, 1.7f, "dedo arriba");
                Assert.Less(Vector3.Distance(b.Glass.position, av.ShowHand(0).position), 0.12f, "el vaso sigue en la mano");

                // vasos al piso: se agarra la cabeza
                BarProps.Instance.Fall(Vector3.left);
                yield return Wait(0.8f);
                Assert.AreEqual(Barman.Mood.Shock, b.State);
                for (int s = 0; s < 2; s++) Assert.Greater(av.ShowHand(s).position.y, 1.5f, "manos a la cabeza");

                // pasa el susto: vuelve a su lugar y a repasar el vaso
                yield return Wait(BarProps.BellSeconds + 4f);
                Assert.That(b.State, Is.EqualTo(Barman.Mood.Polish).Or.EqualTo(Barman.Mood.Glance), "vuelve a trabajar");
                Assert.AreEqual(restX, root.position.x, 0.02f, "vuelve a su lugar");
            }
            finally { Time.captureDeltaTime = 0f; }
        }

        /// El remate del guion: "No me voy. Yo trabajo aca." (tio) -> "Vos nunca trabajaste aca." (cantinero, que lo señala).
        [UnityTest]
        public IEnumerator Bartender_AnswersTheUncle_WhenHeSaysHeWorksHere()
        {
            SceneManager.LoadScene("Bar_LastRound");
            yield return null;
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 10f && !(Barman.Instance && Barman.Instance.Avatar && Barman.Instance.Avatar.Built && UncleDialogue.Instance)) yield return null;
            var b = Barman.Instance; var d = UncleDialogue.Instance; Assert.IsNotNull(b); Assert.IsNotNull(d);
            Assert.AreEqual(SceneManager.GetActiveScene(), d.gameObject.scene);
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                yield return Wait(6f); // que pase la linea de arranque de la ronda
                for (int i = 0; i < 12 && d.CurrentId != Barman.ProtestLine; i++) d.Say("protest"); // cuatro protestas posibles; una es la del trabajo
                Assert.AreEqual(Barman.ProtestLine, d.CurrentId, "el tio dijo que trabaja aca");
                int before = b.Replies; float waited = 0f;
                while (waited < 6f && b.Replies == before) { yield return null; waited += Time.deltaTime; }
                Assert.AreEqual(before + 1, b.Replies, "el cantinero contesta");
                Assert.AreEqual("bartender", d.CurrentSpeaker); Assert.AreEqual("DLG_012", d.CurrentId);
                Assert.Greater(waited, 2f, "despues de que el tio termina su linea");
                yield return Wait(0.6f);
                Assert.AreEqual(Barman.Mood.Reply, b.State);
                if (UncleBabble.Enabled) { Assert.IsNotNull(b.Voice); Assert.IsTrue(b.Voice.isPlaying, "murmura"); Assert.Less(b.Voice.pitch, 0.9f, "mas grave que el tio"); }
                var hand = b.Avatar.ShowHand(1).position; var sh = b.Avatar.transform.position + Vector3.up * 1.3f;
                Assert.Greater(Vector3.Dot((hand - sh).normalized, Vector3.back), 0.6f, "lo señala, hacia el salon");
            }
            finally { Time.captureDeltaTime = 0f; }
        }
    }
}
