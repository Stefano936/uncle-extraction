using UnityEngine;

namespace UncleExtraction
{
    // Local solo campaign. RoundDirector owns the run, including retries.
    public sealed class NightRun
    {
        public sealed class Night
        {
            public readonly string es, en, hintEs, hintEn;
            public readonly ChallengeMode mode;
            public readonly Difficulty difficulty;
            public readonly int seconds, par;
            public readonly Vector2 first, second;
            public readonly Color neon;
            public Night(string es, string en, string hintEs, string hintEn, ChallengeMode mode, Difficulty difficulty,
                         int seconds, int par, Vector2 first, Vector2 second, Color neon)
            {
                this.es = es; this.en = en; this.hintEs = hintEs; this.hintEn = hintEn;
                this.mode = mode; this.difficulty = difficulty; this.seconds = seconds; this.par = par;
                this.first = first; this.second = second; this.neon = neon;
            }
        }

        public static readonly Night[] Tour = {
            new("La última ronda", "Last round", "Tocá la campana de la barra para distraerlo.", "Ring the bar bell to distract Uncle.",
                ChallengeMode.Standard, Difficulty.Relaxed, 600, 180, new(3.2f,4.6f), new(.3f,1), new(.1f,1,.76f)),
            new("Muelle del faro", "Lighthouse pier", "Sin carrito. Agachate para resistir el viento.", "No cart. Crouch against the wind.",
                ChallengeMode.NoCart, Difficulty.Normal, 480, 150, new(4.4f,3.7f), new(1,1), new(1,.52f,.09f)),
            new("Teatro Luna", "Moon Theatre", "A la izquierda. El foco distrae al tío.", "Look left. The spotlight distracts Uncle.",
                ChallengeMode.Karaoke, Difficulty.Normal, 420, 150, new(-5.5f,5.1f), new(-2.5f,2.5f), new(1,.19f,.62f)),
            new("Fábrica Sur", "South Works", "La cinta te lleva al paso izquierdo.", "Ride the belt to the left gap.",
                ChallengeMode.Narrow, Difficulty.Normal, 390, 140, new(-2.6f,4), new(-1.1f,1.5f), new(.18f,.68f,1)),
            new("Gran Casino", "Grand Casino", "Pisá la ficha dorada para abrir el atajo.", "Step on the gold chip to open a shortcut.",
                ChallengeMode.Standard, Difficulty.Hard, 330, 120, new(3.4f,4.4f), new(-2.2f,1.04f), new(1,.77f,.15f)),
            new("Orbital 06", "Orbital 06", "Buscalo a la izquierda. Los discos azules te aceleran.", "Look left. Blue pads boost your speed.",
                ChallengeMode.Karaoke, Difficulty.Hard, 270, 100, new(-2.6f,4), new(1.65f,1.5f), new(.67f,.32f,1))
        };

        public static string T(string es, string en) => Loc.Language == Loc.En ? en : es;
        public static string Name(int i) => $"{i+1:00}   {T(Tour[i].es, Tour[i].en)}";
        const string Prefix = "ue.tour.v1.";
        public static int Stars(int i) => Mathf.Clamp(PlayerPrefs.GetInt(Prefix + i), 0, 3);
        public static int Best(int i) => PlayerPrefs.GetInt(Prefix + "time." + i);
        public static bool Open(int i) => i == 0 || Stars(i-1) > 0;
        public static int Score(bool both, float elapsed, int par) => 1 + (both ? 1 : 0) + (elapsed <= par ? 1 : 0);
        public static string Clock(int t) => $"{t/60}:{t%60:00}";
        public static int Pending = -1;
        public int Index { get; private set; }
        public Night Current => Tour[Index];
        public int Seals { get; private set; }
        public int Earned { get; private set; }
        public bool HasNext => Index + 1 < Tour.Length;
        public bool SkipCart => Current.mode == ChallengeMode.NoCart || Index == 5;
        public bool Crates => Current.mode == ChallengeMode.Narrow;
        public float Limit => Current.seconds + Seals * 15;
        public string Hint => $"{Name(Index)}  ·  {Seals}/2\n{T(Current.hintEs,Current.hintEn)} " +
            (Seals < 2 ? T("Pasá al tío por los aros (+15 s).", "Pull Uncle through rings (+15 s).")
                       : T("¡Ambos aros! +30 s. A la camioneta.", "Both rings! +30 s. Head to the van."));
        public NightRun(int index) { Index = index; }
        public void Configure(RoundDirector r)
        {
            r.challenge = Current.mode;
            r.difficulty = Current.difficulty;
            Seals = Earned = 0;
        }

        public void Advance(RoundDirector r)
        {
            if (!HasNext || r.State != RoundState.Success) return;
            Index++;
            r.Restart();
        }

        public void Finish(float seconds)
        {
            Earned = Score(Seals == 2, seconds, Current.par);
            int t = Mathf.Max(1, Mathf.CeilToInt(seconds));
            if (Best(Index) <= 0 || t < Best(Index)) PlayerPrefs.SetInt(Prefix + "time." + Index, t);
            PlayerPrefs.SetInt(Prefix + Index, Mathf.Max(Stars(Index), Earned));
            PlayerPrefs.Save();
        }

        readonly Transform[] rings = new Transform[2];
        public void Place(int slot, Transform ring) => rings[slot] = ring;
        public void Tick(Vector3 position, float elapsed)
        {
            for (int i = 0; i < rings.Length; i++)
            {
                var ring = rings[i];
                if (!ring || !ring.gameObject.activeSelf) continue;
                if (!GameSettings.ReduceMotion) ring.rotation = Quaternion.Euler(0, elapsed * 24, 0);
                var d = position - ring.position;
                float radius = ring.localScale.x * 1.05f;
                if (d.x*d.x + d.z*d.z > radius * radius || Mathf.Abs(d.y) > 2.3f) continue;
                Seals++;
                if (GameAudio.Instance) GameAudio.Instance.Play2D("ping", .65f);
                ring.gameObject.SetActive(false);
            }
        }
    }
}
