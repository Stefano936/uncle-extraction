using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace UncleExtraction.Tests
{
    /// Sesion 25: la calle de noche tiene autos que pasan (sube y baja) y empalma sin bajon; el motor de la camioneta es un
    /// ralenti de 26 explosiones por segundo, se oye tambien en los medios y su bucle de 2 s no salta.
    public class StreetSoundTests
    {
        static float[] Data(string id) { var c = SfxSynth.Get(id); var d = new float[c.samples]; c.GetData(d, 0); return d; }

        static float Rms(float[] d, int a, int n) { double e = 0; for (int i = a; i < a + n; i++) e += d[i] * d[i]; return Mathf.Sqrt((float)(e / n)); }

        [Test]
        public void StreetNight_HasCarsPassing_AndLoopsWithoutADip()
        {
            var d = Data("street_night"); int r = SfxSynth.Rate;
            Assert.AreEqual(24f, d.Length / (float)r, 0.01f);
            Assert.IsFalse(d.Any(float.IsNaN)); Assert.LessOrEqual(d.Max(Mathf.Abs), 0.81f);
            int w = r / 2; var env = Enumerable.Range(0, d.Length / w).Select(k => Rms(d, k * w, w)).ToArray();
            Assert.Greater(env.Average(), 0.05f, "se oye");
            Assert.Greater(env.Max() / env.Min(), 2.5f, "los autos pasan: sube y baja");
            // costura: los 20 ms de cada lado tienen energia normal (sin bajon) y el salto es como el de cualquier muestra
            int s = r / 50; float mean = Rms(d, 0, d.Length);
            Assert.Greater(Rms(d, d.Length - s, s), 0.3f * mean); Assert.Greater(Rms(d, 0, s), 0.3f * mean);
            var diffs = Enumerable.Range(1, d.Length - 1).Select(i => Mathf.Abs(d[i] - d[i - 1])).OrderBy(x => x).ToArray();
            Assert.LessOrEqual(Mathf.Abs(d[0] - d[d.Length - 1]), diffs[(int)(diffs.Length * 0.999f)], "sin clic en la vuelta");
        }

        [Test]
        public void VanIdle_IsA26HzDieselIdle_AudibleInTheMids_AndLoopsCleanly()
        {
            var d = Data("van_idle"); int r = SfxSynth.Rate, n = d.Length;
            Assert.AreEqual(2f * r, n, "bucle de 2 s exacto");
            Assert.IsFalse(d.Any(float.IsNaN)); Assert.LessOrEqual(d.Max(Mathf.Abs), 0.86f);
            // periodicidad: se parece a si mismo una explosion despues (1/26 s), no media explosion despues
            double Ac(int lag) { double a = 0, b = 0; for (int i = 0; i < n; i++) { a += d[i] * d[(i + lag) % n]; b += d[i] * d[i]; } return a / b; }
            Assert.Greater(Ac(r / 26), 0.3, "26 explosiones por segundo");
            Assert.Greater(Ac(r / 26), Ac(r / 52) + 0.15, "el pulso del motor se distingue");
            // medios: un pasa-altos de primer orden en ~250 Hz conserva mas del 10 % de la energia (se oye en parlantes chicos)
            double tot = 0, hi = 0; float lp = 0f, a = 1f - Mathf.Exp(-2f * Mathf.PI * 250f / r);
            for (int i = 0; i < n; i++) { lp += a * (d[i] - lp); float h = d[i] - lp; tot += d[i] * d[i]; hi += h * h; }
            Assert.Greater(hi / tot, 0.1, "golpeteo en los medios");
            var diffs = Enumerable.Range(1, n - 1).Select(i => Mathf.Abs(d[i] - d[i - 1])).OrderBy(x => x).ToArray();
            Assert.LessOrEqual(Mathf.Abs(d[0] - d[n - 1]), diffs[(int)(diffs.Length * 0.999f)], "sin clic en la vuelta");
        }
    }
}
