using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 25: cuando el tio dice algo, balbucea desde su cabeza; las lineas de otro (el cantinero) no.
    public class BabblePlayTests
    {
        [UnityTest]
        public IEnumerator Uncle_Babbles_FromHisHead_WhenHeSpeaks()
        {
            SceneManager.LoadScene("Bar_LastRound");
            yield return null; // LoadScene surte efecto en el cuadro siguiente: antes, Instance todavia es el de la escena anterior
            float t = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t < 10f && !(UncleBabble.Instance && UncleBabble.Instance.Source && UncleDialogue.Instance)) yield return null;
            var b = UncleBabble.Instance; var d = UncleDialogue.Instance;
            Assert.IsNotNull(b, "el tio tiene balbuceo"); Assert.IsNotNull(d);
            Assert.AreEqual(SceneManager.GetActiveScene(), b.gameObject.scene, "el tio de esta escena");
            var body = b.GetComponent<NpcBody>(); Assert.IsNotNull(body);
            Assert.IsTrue(b.Source.transform.IsChildOf(body.head), "la voz sale de la cabeza");
            Assert.AreEqual(1f, b.Source.spatialBlend, 1e-3f, "en 3D");

            t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < 8f && d.Current != "") yield return null;
            int before = b.Spoken;
            Assert.IsTrue(d.Say("protest"), "el tio protesta");
            yield return null; yield return null;
            Assert.AreEqual(before + 1, b.Spoken, "balbucea al hablar");
            Assert.IsTrue(b.Source.isPlaying); Assert.Greater(b.Source.clip.length, 0.4f);

            t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < 8f && d.Current != "") yield return null;
            before = b.Spoken;
            Assert.IsTrue(d.Say("bartender_reply"), "habla el cantinero");
            yield return null; yield return null;
            Assert.AreEqual("bartender", d.CurrentSpeaker);
            Assert.AreEqual(before, b.Spoken, "las lineas del cantinero no son del tio");
        }
    }
}
