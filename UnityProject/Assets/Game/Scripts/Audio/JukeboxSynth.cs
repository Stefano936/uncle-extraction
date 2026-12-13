using System;
using UnityEngine;

namespace UncleExtraction
{
    /// Musica de la rocola del bar (sesion 25): un tema propio, compuesto y sintetizado por el juego (sin grabaciones ni
    /// recursos de terceros), al estilo de una cumbia lenta que suena por un parlante viejo. 16 compases en la menor a
    /// 92 negras por minuto (~42 s), en bucle sin costura: bajo de cumbia (fundamental y quinta), acordes cortos a
    /// contratiempo y un colchon suave de piano electrico, guiro, bombo y aro, y una melodia de acordeon en la segunda
    /// mitad. Al final pasa por un "parlante": filtro de paso alto y bajo, saturacion suave y un poco de pua de disco.
    /// Determinista (semilla fija) y sin API de Unity en Render: se calcula en un hilo aparte y no frena la carga.
    public static class JukeboxSynth
    {
        public const int Rate = 44100;
        public const float Bpm = 92f;
        public const int Bars = 16;
        public static float Beat => 60f / Bpm;
        public static float Length => Bars * 4 * Beat;

        // acordes por compas (notas MIDI) y fundamental del bajo
        static readonly int[][] Chords =
        {
            new[] { 57, 60, 64 }, new[] { 57, 60, 64 }, new[] { 57, 62, 65 }, new[] { 57, 62, 65 },     // Am Am Dm Dm
            new[] { 55, 59, 62 }, new[] { 55, 59, 62 }, new[] { 55, 60, 64 }, new[] { 56, 59, 62, 64 }, // G G C E7
            new[] { 57, 60, 64 }, new[] { 57, 60, 64 }, new[] { 57, 60, 65 }, new[] { 57, 60, 65 },     // Am Am F F
            new[] { 57, 62, 65 }, new[] { 56, 59, 62, 64 }, new[] { 57, 60, 64 }, new[] { 56, 59, 62, 64 }, // Dm E7 Am E7
        };
        static readonly int[] Roots = { 45, 45, 38, 38, 43, 43, 36, 40, 45, 45, 41, 41, 38, 40, 45, 40 };
        // melodia (segunda mitad): pares (corchea de inicio dentro del compas, duracion en corcheas, nota MIDI); -1 = silencio
        static readonly int[][] Melody =
        {
            new[] { 0, 3, 76, 3, 1, 74, 4, 2, 72, 6, 2, 74 },            // compas 9  (Am)
            new[] { 0, 4, 76, 4, 2, 79, 6, 2, 76 },                      // compas 10 (Am)
            new[] { 0, 3, 77, 3, 1, 76, 4, 2, 74, 6, 2, 72 },            // compas 11 (F)
            new[] { 0, 6, 72, 6, 2, 69 },                                // compas 12 (F)
            new[] { 0, 3, 74, 3, 1, 72, 4, 2, 69, 6, 2, 72 },            // compas 13 (Dm)
            new[] { 0, 4, 71, 4, 2, 68, 6, 2, 71 },                      // compas 14 (E7)
            new[] { 0, 6, 69, 6, 2, 72 },                                // compas 15 (Am)
            new[] { 0, 3, 71, 3, 1, 74, 4, 4, 76 },                      // compas 16 (E7, vuelve)
        };

        static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        /// Muestras mono en [-0,9; 0,9], largo exacto de 16 compases; el final empalma con el principio.
        public static float[] Render()
        {
            float beat = Beat; int n = (int)(Length * Rate), tail = (int)(2.5f * Rate);
            var b = new float[n + tail];
            var rng = new System.Random(1985);
            float R() => (float)(rng.NextDouble() * 2.0 - 1.0);

            for (int bar = 0; bar < Bars; bar++)
            {
                float t0 = bar * 4 * beat; var ch = Chords[bar];
                // bajo: fundamental en 1, quinta en 3, y el "and" del 4 de pasada (cumbia)
                Bass(b, t0, Roots[bar], 0.95f * beat, 0.27f);
                Bass(b, t0 + 2 * beat, Roots[bar] + 7, 0.95f * beat, 0.23f);
                Bass(b, t0 + 3.5f * beat, Roots[bar] + 12, 0.45f * beat, 0.15f);
                // acordes cortos a contratiempo (cada "y"), y colchon suave a todo el compas
                for (int k = 0; k < 4; k++) foreach (int m in ch) EPiano(b, t0 + (k + 0.5f) * beat, Hz(m + 12), 0.22f * beat, 0.1f, 1.8f);
                foreach (int m in ch) EPiano(b, t0, Hz(m), 4f * beat, 0.05f, 0.7f);
                // percusion: guiro largo-corto-corto en cada tiempo, bombo en 1 y 3, aro en 2 y 4
                for (int k = 0; k < 4; k++)
                {
                    float t = t0 + k * beat;
                    Guiro(b, t, 0.5f * beat, 0.09f, R); Guiro(b, t + 0.5f * beat, 0.2f * beat, 0.065f, R); Guiro(b, t + 0.75f * beat, 0.2f * beat, 0.065f, R);
                    if (k % 2 == 0) Kick(b, t, 0.34f); else Rim(b, t, 0.2f, R);
                }
                // melodia de acordeon en la segunda mitad
                if (bar >= 8)
                {
                    var mel = Melody[bar - 8];
                    for (int i = 0; i + 2 < mel.Length; i += 3) if (mel[i + 2] > 0) Accordion(b, t0 + mel[i] * 0.5f * beat, Hz(mel[i + 2]), mel[i + 1] * 0.5f * beat * 0.95f, 0.15f);
                }
            }
            // costura: la cola que pasa del final suena al principio
            for (int i = 0; i < tail; i++) b[i] += b[n + i];
            var o = new float[n]; Array.Copy(b, o, n);
            Speaker(o, rng);
            float peak = 0f; foreach (var v in o) peak = Mathf.Max(peak, Mathf.Abs(v));
            if (peak > 0f) { float g = 0.9f / peak; for (int i = 0; i < o.Length; i++) o[i] *= g; }
            return o;
        }

        static void Add(float[] b, float t, float dur, Func<float, float> f)
        {
            int s = (int)(t * Rate), len = (int)(dur * Rate);
            for (int i = 0; i < len && s + i < b.Length; i++) if (s + i >= 0) b[s + i] += f(i / (float)Rate);
        }
        static float Pluck(float t, float dur, float attack = 0.004f) => (t < attack ? t / attack : Mathf.Exp(-4f * (t - attack) / dur)) * Mathf.Clamp01((dur - t) / 0.02f);

        static void Bass(float[] b, float t, int midi, float dur, float vol)
        {
            float f = Hz(midi); const float tau = 2f * Mathf.PI;
            // armonicos fuertes: en un parlante chico (o el de una notebook) la fundamental casi no sale y el bajo se oye por ellos
            Add(b, t, dur, x => (Mathf.Sin(tau * f * x) + 0.7f * Mathf.Sin(2 * tau * f * x) + 0.35f * Mathf.Sin(3 * tau * f * x) + 0.15f * Mathf.Sin(4 * tau * f * x)) * Pluck(x, dur * 1.3f, 0.006f) * vol);
        }
        /// Piano electrico por FM (portadora y moduladora 1:1, indice que se apaga): campana suave al principio.
        static void EPiano(float[] b, float t, float f, float dur, float vol, float index)
        {
            const float tau = 2f * Mathf.PI;
            Add(b, t, dur + 0.05f, x => { float env = Pluck(x, dur + 0.05f, 0.003f), idx = index * Mathf.Exp(-6f * x); return Mathf.Sin(tau * f * x + idx * Mathf.Sin(tau * f * x)) * env * vol; });
        }
        static void Accordion(float[] b, float t, float f, float dur, float vol)
        {
            const float tau = 2f * Mathf.PI;
            Add(b, t, dur, x =>
            {
                float vib = 1f + 0.004f * Mathf.Sin(tau * 5.5f * x) * Mathf.Clamp01(x / 0.25f);
                float p = tau * f * vib * x, p2 = tau * f * 1.004f * vib * x; // dos lenguetas apenas desafinadas
                float s = Mathf.Sin(p) + 0.5f * Mathf.Sin(2 * p) + 0.33f * Mathf.Sin(3 * p) + 0.2f * Mathf.Sin(4 * p) + 0.12f * Mathf.Sin(5 * p);
                s += 0.8f * (Mathf.Sin(p2) + 0.5f * Mathf.Sin(2 * p2) + 0.33f * Mathf.Sin(3 * p2));
                float env = Mathf.Clamp01(x / 0.04f) * Mathf.Clamp01((dur - x) / 0.05f) * (0.85f + 0.15f * Mathf.Exp(-3f * x));
                return s * env * vol * 0.4f;
            });
        }
        static void Guiro(float[] b, float t, float dur, float vol, Func<float> r)
        {   // raspado: ruido pasa-banda con dientes rapidos
            float hp = 0f, lp = 0f, last = 0f;
            Add(b, t, dur, x =>
            {
                float n = r(); lp += 0.45f * (n - lp); hp = lp - last; last = lp;
                float teeth = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 95f * x);
                return hp * teeth * Mathf.Clamp01(x / 0.01f) * Mathf.Clamp01((dur - x) / 0.015f) * vol * 3f;
            });
        }
        static void Kick(float[] b, float t, float vol)
        {
            float ph = 0f;
            Add(b, t, 0.28f, x => { float f = 45f + 55f * Mathf.Exp(-30f * x); ph += 2f * Mathf.PI * f / Rate; return Mathf.Sin(ph) * Mathf.Exp(-9f * x) * vol; });
        }
        static void Rim(float[] b, float t, float vol, Func<float> r)
        {
            Add(b, t, 0.12f, x => (Mathf.Sin(2f * Mathf.PI * 410f * x) * 0.6f + r() * 0.5f) * Mathf.Exp(-38f * x) * vol);
        }

        /// Parlante de rocola: sin graves profundos ni agudos brillantes, un poco saturado, con pua de disco muy baja.
        static void Speaker(float[] o, System.Random rng)
        {
            float hpIn = 0f, hpOut = 0f, lp1 = 0f, lp2 = 0f;
            const float aHp = 0.979f;   // ~150 Hz
            const float aLp = 0.47f;    // ~4,5 kHz por polo (dos polos): deja pasar el guiro
            // calentar los filtros con el final del tema: el bucle empieza con el mismo estado con que termina
            for (int pass = 0; pass < 2; pass++)
            {
                int from = pass == 0 ? Math.Max(0, o.Length - Rate) : 0;
                for (int i = from; i < o.Length; i++)
                {
                    float x = o[i];
                    hpOut = aHp * (hpOut + x - hpIn); hpIn = x;
                    lp1 += aLp * (hpOut - lp1); lp2 += aLp * (lp1 - lp2);
                    if (pass == 1)
                    {
                        float y = (float)Math.Tanh(lp2 * 1.6f) / 1.6f;
                        if (rng.NextDouble() < 0.0004) y += (float)(rng.NextDouble() - 0.5) * 0.05f; // pua
                        o[i] = y;
                    }
                }
            }
        }
    }
}
