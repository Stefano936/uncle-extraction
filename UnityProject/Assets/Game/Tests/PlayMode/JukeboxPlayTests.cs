using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 25: la rocola del bar suena (musica propia), en bucle y desde el aparato, no desde el centro de la escena.
    public class JukeboxPlayTests
    {
        [UnityTest]
        public IEnumerator Jukebox_PlaysFromTheMachine_InALoop()
        {
            SceneManager.LoadScene("Bar_LastRound");
            float t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < 15f && !(GameAudio.Instance && GameAudio.Instance.JukeboxPlaying)) yield return null;
            var audio = GameAudio.Instance; Assert.IsNotNull(audio);
            Assert.IsTrue(audio.JukeboxPlaying, "la rocola suena al rato de cargar el bar");
            var src = audio.JukeboxSource;
            Assert.IsTrue(src.loop); Assert.Greater(src.spatialBlend, 0.5f, "se escucha de donde esta");
            Assert.AreEqual(JukeboxSynth.Length, src.clip.length, 0.01f);
            var box = GameObject.Find("Jukebox"); Assert.IsNotNull(box);
            Assert.IsNotNull(box.transform.Find("Turntable/Label"));
            Assert.IsNotNull(box.transform.Find("Level"));
            var rs = box.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            Assert.Less(Vector3.Distance(src.transform.position, b.center), 0.01f, "el parlante esta en el aparato");
            Assert.Greater(b.center.z, 3f, "el aparato esta contra el fondo del salon, no en el origen");
        }
    }
}
