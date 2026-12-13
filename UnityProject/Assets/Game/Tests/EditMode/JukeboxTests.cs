using NUnit.Framework;
using UnityEngine;

namespace UncleExtraction.Tests
{
    /// Sesion 25: musica de la rocola y ambiente del bar (sintesis propia).
    public class JukeboxTests
    {
        [Test]
        public void Jukebox_IsALoopOfSixteenBars_WithinRange_AndDeterministic()
        {
            var a = JukeboxSynth.Render();
            Assert.AreEqual((int)(JukeboxSynth.Length * JukeboxSynth.Rate), a.Length, "16 compases exactos (el bucle cae en el tiempo)");
            double sum = 0; float peak = 0f;
            foreach (var v in a) { Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v)); peak = Mathf.Max(peak, Mathf.Abs(v)); sum += v * v; }
            float rms = Mathf.Sqrt((float)(sum / a.Length));
            Assert.LessOrEqual(peak, 0.9001f, "sin saturar");
            Assert.Greater(rms, 0.08f, "se oye (no es silencio)");
            Assert.Less(Mathf.Abs(a[0] - a[a.Length - 1]), 0.25f, "el final empalma con el principio");
            var b = JukeboxSynth.Render();
            for (int i = 0; i < a.Length; i += 997) Assert.AreEqual(a[i], b[i], 1e-6f, "misma semilla, misma musica");
        }

        [Test]
        public void Ambience_LoopsWithoutADip()
        {
            var clip = SfxSynth.Get("ambience");
            var d = new float[clip.samples]; clip.GetData(d, 0);
            Assert.AreEqual(16f, clip.length, 0.01f);
            double all = 0; for (int i = 0; i < d.Length; i++) all += d[i] * d[i]; double mean = all / d.Length;
            // la vuelta del bucle no se apaga: antes cada punta se fundia a cero (bajon audible cada 8 s, ~0,002 de la media en
            // los 20 ms del empalme). El murmullo sube y baja solo con las silabas, asi que el umbral es bajo pero bien lejos de cero.
            int h = SfxSynth.Rate / 100; double seam = 0;
            for (int i = 0; i < h; i++) seam += d[i] * d[i] + d[d.Length - 1 - i] * d[d.Length - 1 - i];
            Assert.Greater(seam / (2 * h), 0.03 * mean, "sin silencio en la vuelta del bucle");
            Assert.Less(Mathf.Abs(d[0] - d[d.Length - 1]), 0.1f, "sin chasquido en el empalme");
            // el tramo fundido (los primeros 2 s) no pierde potencia: un fundido lineal de dos tramos distintos bajaba a ~2/3
            double head = 0; for (int i = 0; i < 2 * SfxSynth.Rate; i++) head += d[i] * d[i];
            Assert.Greater(head / (2 * SfxSynth.Rate), 0.8 * mean, "el empalme no baja de volumen");
        }
    }
}
