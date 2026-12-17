using System.Collections.Generic;
using UnityEngine;

namespace UncleExtraction
{
    /// Balbuceo del tio (sesion 25). Sus lineas eran solo subtitulos: el catalogo no tiene voz grabada (NOT_RECORDED) y la
    /// voz final necesita un actor. Mientras tanto, cuando dice algo, balbucea: un murmullo de borracho que no forma
    /// palabras, sintetizado por formantes (pulsos de la garganta pasados por las resonancias de cinco vocales que se
    /// deslizan entre si), con el tono grave que tambalea, alguna vocal estirada y algun hipo. Dura segun el largo del
    /// texto y cada linea suena siempre igual (la semilla sale del id). Sale de la cabeza del tio, en 3D.
    /// Solo presentacion y local (lee el contador de lineas de UncleDialogue). -ueNoBabble: sin balbuceo (comparar).
    public class UncleBabble : MonoBehaviour
    {
        public const int Rate = 44100;
        public static bool Enabled => !QaArgs.Has("-ueNoBabble");
        public static UncleBabble Instance { get; private set; }
        public AudioSource Source => src;
        public int Spoken { get; private set; }

        AudioSource src; int lastSaid; NpcBody body; NpcBrain brain;
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

        // Apertura y redondeo a 100 Hz, con el mismo reloj y vocales del sintetizador.
        const int SamplesPerPose = Rate / 100;
        static readonly Dictionary<AudioClip, Vector2[]> poses = new Dictionary<AudioClip, Vector2[]>();

        public static Vector2 MouthAt(AudioClip clip, int sample)
        {
            if (!clip || sample < 0 || sample >= clip.samples || !poses.TryGetValue(clip, out var track))
                return Vector2.zero;
            return track[sample / SamplesPerPose];
        }

        public Vector2 Speech => src && src.clip && src.isPlaying ? MouthAt(src.clip, src.timeSamples) : Vector2.zero;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            body = GetComponent<NpcBody>(); brain = GetComponent<NpcBrain>();
            var go = new GameObject("Uncle_Voice"); go.transform.SetParent(body && body.head ? body.head : transform, false);
            src = go.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 1f; src.dopplerLevel = 0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic; src.minDistance = 2.5f; src.maxDistance = 28f;
            var d = UncleDialogue.Instance; lastSaid = d ? d.Said : 0;
        }

        void Update()
        {
            var d = UncleDialogue.Instance; if (!d || !src) return;
            if (d.Said == lastSaid) return;
            lastSaid = d.Said;
            if (d.CurrentSpeaker != "uncle" || d.Current == "") return;
            var clip = Clip(d.CurrentId, d.Current.Length);
            // durante la preparacion de un ataque el aviso manda: el balbuceo baja para no taparlo
            bool windup = brain && brain.AttackPending;
            src.Stop(); src.clip = clip; src.volume = (windup ? 0.4f : 0.6f) * GameSettings.EffectsVolume; src.pitch = windup ? 1.06f : 1f; src.Play();
            Spoken++;
        }

        public static AudioClip Clip(string id, int textLength)
        {
            string key = id + ":" + Syllables(textLength);
            if (cache.TryGetValue(key, out var c) && c) return c;
            var data = Render(id, Syllables(textLength), out var track);
            c = AudioClip.Create("babble_" + id, data.Length, 1, Rate, false); c.SetData(data, 0);
            poses[c] = track;
            cache[key] = c; return c;
        }

        /// Silabas para un texto: ~1 cada 5 letras, entre 3 y 12 (no lee la frase entera; la insinua).
        public static int Syllables(int textLength) => Mathf.Clamp(Mathf.RoundToInt(textLength / 5f), 3, 12);

        // formantes de un hombre (F1, F2, F3 en Hz): a e i o u
        static readonly float[,] Vowels = { { 730f, 1090f, 2440f }, { 530f, 1840f, 2480f }, { 300f, 2200f, 2950f }, { 570f, 840f, 2410f }, { 330f, 870f, 2240f } };

        /// Muestras mono en [-0,9; 0,9]. Determinista: misma linea, mismo balbuceo.
        public static float[] Render(string id, int syllables) => Render(id, syllables, out _);

        static float[] Render(string id, int syllables, out Vector2[] track)
        {
            var rng = new System.Random(Hash(id)); float R() => (float)rng.NextDouble();
            // plan de silabas: duracion, vocal, consonante de entrada, acento, estirada, hipo
            var plan = new List<(float start, float dur, int vowel, int cons, float accent, bool hic)>();
            float t = 0.04f;
            for (int s = 0; s < syllables; s++)
            {
                bool stretch = R() < 0.14f, hic = s > 1 && R() < 0.08f;
                float dur = hic ? 0.16f : stretch ? 0.38f + 0.2f * R() : 0.15f + 0.1f * R();
                plan.Add((t, dur, (int)(R() * 5f) % 5, (int)(R() * 5f) % 5, s == 0 ? 1f : R() < 0.3f ? 0.8f : 0f, hic));
                t += dur + (R() < 0.55f ? 0.01f : 0.04f + 0.08f * R()); // casi todo ligado (arrastra las palabras)
            }
            int n = (int)((t + 0.12f) * Rate); var o = new float[n];
            track = new Vector2[(n + SamplesPerPose - 1) / SamplesPerPose];
            float f1 = 500f, f2 = 1500f, f3 = 2500f, phase = 0f, wob = R() * 6f, amp = 0f;
            float[] y1 = new float[4], y2 = new float[4], fs = new float[4]; float tilt = 0f, last = 0f, nh = 0f, nl = 0f;
            float[] bw = { 90f, 110f, 160f, 250f }; fs[3] = 3400f;
            int k = 0;
            for (int i = 0; i < n; i++)
            {
                float time = i / (float)Rate;
                while (k + 1 < plan.Count && time >= plan[k + 1].start) k++;
                var p = plan[k]; float local = time - p.start; bool inSyl = local >= 0f && local < p.dur;
                // tono: grave, baja a lo largo de la frase, acentos, vibrato y el bamboleo del borracho
                float prog = time / t;
                float f0 = 102f * (1.12f - 0.22f * prog) * (1f + 0.18f * p.accent * Mathf.Exp(-6f * Mathf.Max(0f, local)))
                         * (1f + 0.045f * Mathf.Sin(2f * Mathf.PI * 0.8f * time + wob) + 0.012f * Mathf.Sin(2f * Mathf.PI * 5.3f * time));
                if (p.hic) f0 *= 1.9f;
                // vocal objetivo (la i del hipo) y deslizamiento lento entre vocales
                int v = p.hic ? 2 : p.vowel; float slide = 1f - Mathf.Exp(-2f * Mathf.PI * 9f / Rate);
                f1 += (Vowels[v, 0] - f1) * slide; f2 += (Vowels[v, 1] - f2) * slide; f3 += (Vowels[v, 2] - f3) * slide;
                // envolvente de la silaba (consonante nasal: entra suave y baja)
                float env = inSyl ? Mathf.Clamp01(local / 0.025f) * Mathf.Clamp01((p.dur - local) / 0.05f) : 0f;
                amp += (env - amp) * (1f - Mathf.Exp(-2f * Mathf.PI * 30f / Rate));
                if (i % SamplesPerPose == 0)
                {
                    float opening = Mathf.Lerp(0.22f, 0.68f, Mathf.InverseLerp(300f, 730f, f1));
                    float rounding = v >= 3 ? 0.24f : -0.12f;
                    track[i / SamplesPerPose] = new Vector2(opening, rounding) * amp;
                }
                // fuente: pulso de la garganta (Rosenberg: abre despacio y cierra de golpe) con un poco de aire
                phase += f0 / Rate; if (phase >= 1f) phase -= 1f;
                float pulse = phase < 0.4f ? 0.5f * (1f - Mathf.Cos(Mathf.PI * phase / 0.4f)) : phase < 0.56f ? Mathf.Cos(Mathf.PI * (phase - 0.4f) / 0.32f) : 0f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float x = (pulse - 0.3f) * amp + noise * 0.03f * amp;
                float sum = x - last; last = x; // radiacion de los labios
                // formantes en cascada (Klatt): cada resonador con ganancia 1 en continua; da las amplitudes relativas de la vocal
                fs[0] = f1; fs[1] = f2; fs[2] = f3;
                for (int j = 0; j < 4; j++)
                {
                    float r = Mathf.Exp(-Mathf.PI * bw[j] / Rate), B = 2f * r * Mathf.Cos(2f * Mathf.PI * fs[j] / Rate), C = -r * r, A = 1f - B - C;
                    float yy = A * sum + B * y1[j] + C * y2[j]; y2[j] = y1[j]; y1[j] = yy; sum = yy;
                }
                // consonante de entrada: s arrastrada, golpe (b/d/g) o nada; ruido de ~2,5 a 6 kHz
                nh += 0.55f * (noise - nh); nl += 0.3f * (noise - nl); float cn = nh - nl;
                float cons = 0f;
                if (inSyl && local < 0.06f && !p.hic)
                {
                    if (p.cons == 0) cons = cn * Mathf.Exp(-40f * local) * 0.1f;
                    else if (p.cons == 1) cons = nh * Mathf.Exp(-250f * local) * 0.1f;
                }
                if (p.hic && local < 0.02f) cons += cn * Mathf.Exp(-200f * local) * 0.12f;          // el "h" del hipo
                tilt += 0.8f * (sum - tilt); // apaga el filo de arriba (voz ronca, no metalica)
                o[i] = tilt + cons;
            }
            float peak = 0f; foreach (var s in o) peak = Mathf.Max(peak, Mathf.Abs(s));
            if (peak > 0f) for (int i = 0; i < n; i++) o[i] *= 0.9f / peak;
            return o;
        }

        static int Hash(string s) { unchecked { int h = 23; foreach (char c in s) h = h * 31 + c; return h; } }
    }
}
