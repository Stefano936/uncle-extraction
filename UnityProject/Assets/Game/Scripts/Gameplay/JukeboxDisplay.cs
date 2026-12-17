using UnityEngine;
using UnityEngine.Rendering;

namespace UncleExtraction
{
    /// Disco, etiqueta y dos bancos de luces en el cristal de la rockola.
    public sealed class JukeboxDisplay : MonoBehaviour
    {
        readonly Transform[] meters = new Transform[10];
        Transform spindle;
        Mesh arch;

        void OnDestroy()
        {
            if (arch) Destroy(arch);
        }

        float rotation, speed;

        void Start()
        {
            var record = transform.Find("Record");
            var window = transform.Find("Window");
            var amber = transform.Find("Tube_Low");
            var pink = transform.Find("Tube_High");
            var metal = transform.Find("Selector");
            if (!record || !window || !amber || !pink || !metal) { enabled = false; return; }

            spindle = new GameObject("Turntable").transform;
            spindle.SetParent(transform, false);
            spindle.position = record.position + Vector3.back * 0.006f;
            var disc = record.GetComponent<MeshFilter>().sharedMesh;
            var block = window.GetComponent<MeshFilter>().sharedMesh;
            var gold = amber.GetComponent<Renderer>().sharedMaterial;
            var rose = pink.GetComponent<Renderer>().sharedMaterial;
            var chrome = metal.GetComponent<Renderer>().sharedMaterial;
            var dark = record.GetComponent<Renderer>().sharedMaterial;
            // El arco sigue la curva de la caja y une los dos tubos verticales.
            var arc = new Vector3[41];
            for (int i = 0; i < arc.Length; i++)
            {
                float angle = Mathf.PI * i / (arc.Length - 1);
                arc[i] = new Vector3(0.4f * Mathf.Cos(angle), 0.4f * Mathf.Sin(angle), 0f);
            }
            arch = ToonMesh.Tube("JukeboxArch", arc, 0.014f, 10);
            var crown = Detail("Crown", transform, arch, rose, Vector3.one);
            crown.position = window.position + new Vector3(0f, -0.028f, -0.02f);
            for (int side = -1; side <= 1; side += 2)
            {
                var rail = Detail("Bezel", transform, block, chrome, new Vector3(0.59f, 0.015f, 0.022f));
                rail.position = window.position + new Vector3(0f, side * 0.156f, -0.014f);
                var rim = Detail("Trim", transform, block, chrome, new Vector3(0.015f, 0.3f, 0.022f));
                rim.position = window.position + new Vector3(side * 0.287f, 0f, -0.014f);
            }
            var face = Quaternion.Euler(90f, 0f, 0f);
            void Disc(string name, float diameter, float depth, Material material)
            {
                var part = Detail(name, spindle, disc, material, new Vector3(diameter, 0.0006f, diameter));
                part.localRotation = face;
                part.localPosition = Vector3.back * depth;
            }
            Disc("LabelRim", 0.086f, 0f, gold);
            Disc("Label", 0.079f, 0.0015f, rose);
            Disc("Hub", 0.021f, 0.003f, chrome);
            Disc("Pin", 0.008f, 0.0045f, dark);
            var mark = Detail("LabelStripe", spindle, block, dark, new Vector3(0.035f, 0.006f, 0.001f));
            mark.localPosition = new Vector3(0f, 0.024f, -0.003f);

            for (int i = 0; i < meters.Length; i++)
            {
                float side = i < 5 ? -1f : 1f;
                float x = side * (0.139f + 0.027f * (i % 5));
                var bar = Detail("Level", transform, block, i % 5 < 3 ? gold : rose, new Vector3(0.014f, 0.02f, 0.004f));
                bar.position = window.position + new Vector3(x, -0.085f, -0.013f);
                meters[i] = bar;
            }
        }

        static Transform Detail(string name, Transform parent, Mesh mesh, Material material, Vector3 scale)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localScale = scale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return part.transform;
        }

        void Update()
        {
            var audio = GameAudio.Instance;
            bool playing = audio && audio.JukeboxPlaying && audio.JukeboxSource.clip && !GameSettings.ReduceMotion;
            float beat = playing ? audio.JukeboxSource.time / JukeboxSynth.Beat : 0f;
            speed = Mathf.MoveTowards(speed, playing ? 200f : 0f, 360f * Time.deltaTime);
            rotation = (rotation + speed * Time.deltaTime) % 360f;
            spindle.localRotation = Quaternion.Euler(0f, 0f, rotation);
            for (int i = 0; i < meters.Length; i++)
            {
                int band = i % 5;
                float phase = Mathf.Repeat(beat * (band < 2 ? 1f : 2f) - band * 0.075f, 1f);
                float peak = 0.16f - band * 0.023f;
                float target = 0.022f + peak * (playing ? Mathf.Exp(-4f * phase) : 0.42f);
                var bar = meters[i];
                Vector3 scale = bar.localScale;
                float height = Mathf.Lerp(scale.y, target, 1f - Mathf.Exp(-25f * Time.deltaTime));
                bar.localPosition += Vector3.up * (0.5f * (height - scale.y));
                scale.y = height;
                bar.localScale = scale;
            }
        }
    }
}
