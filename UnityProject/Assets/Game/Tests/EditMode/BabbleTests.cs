using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace UncleExtraction.Tests
{
    /// Sesion 25: el balbuceo del tio es voz (tono de garganta, silabas separadas), dura segun la linea y es determinista.
    public class BabbleTests
    {
        [Test]
        public void SpeechPose_FollowsTheClipAndReturnsToRest()
        {
            var clip = UncleBabble.Clip("DLG_017", 35);
            Assert.AreEqual(Vector2.zero, UncleBabble.MouthAt(clip, 0));
            Assert.AreEqual(Vector2.zero, UncleBabble.MouthAt(clip, clip.samples));
            float widest = 0f;
            for (int i = 0; i < clip.samples; i += 441)
                widest = Mathf.Max(widest, UncleBabble.MouthAt(clip, i).x);
            Assert.Greater(widest, 0.2f);
            Assert.Less(UncleBabble.MouthAt(clip, clip.samples - 1).x, 0.01f);
        }

        [Test]
        public void Babble_IsSyllabicVoice_ScalesWithTheLine_AndRepeatsPerLine()
        {
            Assert.AreEqual(3, UncleBabble.Syllables(4), "linea corta: minimo 3 silabas");
            Assert.AreEqual(12, UncleBabble.Syllables(200), "linea larga: maximo 12");
            foreach (var (id, syl) in new[] { ("DLG_001", 3), ("DLG_017", 7), ("DLG_040", 12) })
            {
                var o = UncleBabble.Render(id, syl);
                Assert.IsFalse(o.Any(float.IsNaN), id);
                float peak = o.Max(Mathf.Abs); Assert.That(peak, Is.InRange(0.5f, 0.9001f), $"{id} pico");
                CollectionAssert.AreEqual(o, UncleBabble.Render(id, syl), $"{id} determinista");
                // tono de voz: cruces por cero de una voz grave con formantes (no zumbido ni siseo)
                int zc = 0; for (int i = 1; i < o.Length; i++) if ((o[i] >= 0f) != (o[i - 1] >= 0f)) zc++;
                float zcr = zc / 2f / (o.Length / (float)UncleBabble.Rate);
                Assert.That(zcr, Is.InRange(200f, 2500f), $"{id} cruces por segundo");
                // silabas: dentro de la frase la energia cae entre silabas (no es un zumbido continuo)
                int w = UncleBabble.Rate / 50; var rms = new float[o.Length / w];
                for (int k = 0; k < rms.Length; k++) { double e = 0; for (int i = k * w; i < (k + 1) * w; i++) e += o[i] * o[i]; rms[k] = Mathf.Sqrt((float)(e / w)); }
                float max = rms.Max(); int first = System.Array.FindIndex(rms, r => r > 0.1f * max), last = System.Array.FindLastIndex(rms, r => r > 0.1f * max);
                int dips = 0; for (int k = first + 1; k < last; k++) if (rms[k] < 0.35f * max && rms[k] <= rms[k - 1] && rms[k] <= rms[k + 1]) dips++;
                Assert.GreaterOrEqual(dips, Mathf.Max(1, syl / 3), $"{id} cortes entre silabas");
            }
            Assert.Greater(UncleBabble.Render("DLG_002", 10).Length, UncleBabble.Render("DLG_002", 3).Length * 2, "mas texto, mas balbuceo");
            Assert.IsFalse(UncleBabble.Render("DLG_002", 6).SequenceEqual(UncleBabble.Render("DLG_003", 6)), "cada linea suena distinta");
        }
    }
}
