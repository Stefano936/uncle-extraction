using System.IO;
using UnityEditor;
using UnityEngine;

namespace UncleExtraction.EditorTools
{
    /// Sesion 25: exporta a WAV la musica de la rocola y el ambiente del bar, para escucharlos sin abrir el juego.
    /// Menu Uncle Extraction > Audio > Exportar WAV, o en batch:
    /// -executeMethod UncleExtraction.EditorTools.AudioPreview.ExportFromCommandLine [-ueOut carpeta]
    /// Por defecto escribe en .local-setup/audio (no versionado).
    public static class AudioPreview
    {
        [MenuItem("Uncle Extraction/Audio/Exportar WAV")]
        public static void Export() => Export(Path.GetFullPath(Path.Combine(Application.dataPath, "../../.local-setup/audio")));

        public static void ExportFromCommandLine()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-ueOut");
            Export(i >= 0 && i + 1 < a.Length ? Path.GetFullPath(a[i + 1]) : Path.GetFullPath(Path.Combine(Application.dataPath, "../../.local-setup/audio")));
        }

        static void Export(string dir)
        {
            Directory.CreateDirectory(dir);
            Write(Path.Combine(dir, "rocola.wav"), JukeboxSynth.Render(), JukeboxSynth.Rate);
            var amb = SfxSynth.Get("ambience"); var d = new float[amb.samples]; amb.GetData(d, 0);
            Write(Path.Combine(dir, "ambiente_bar.wav"), d, SfxSynth.Rate);
            // pasos (baldosa, vereda, camioneta; tres variantes cada uno) separados por silencio, y el raspado del arrastre
            var steps = new System.Collections.Generic.List<float>();
            foreach (var f in new[] { "tile", "street", "van" })
                for (int v = 0; v < 3; v++) { var c = SfxSynth.Get($"step_{f}_{v}"); var x = new float[c.samples]; c.GetData(x, 0); steps.AddRange(x); steps.AddRange(new float[SfxSynth.Rate / 3]); }
            var sc = SfxSynth.Get("drag_scrape"); var y = new float[sc.samples]; sc.GetData(y, 0); steps.AddRange(y); steps.AddRange(y);
            Write(Path.Combine(dir, "pasos_y_arrastre.wav"), steps.ToArray(), SfxSynth.Rate);
            // balbuceo del tio: cinco lineas del catalogo, con el largo de su texto en castellano
            var bab = new System.Collections.Generic.List<float>();
            foreach (var l in UncleDialogue.Load().FindAll(x => x.speaker == "uncle").GetRange(0, 5)) { bab.AddRange(UncleBabble.Render(l.id, UncleBabble.Syllables(l.es.Length))); bab.AddRange(new float[UncleBabble.Rate / 2]); }
            Write(Path.Combine(dir, "balbuceo_tio.wav"), bab.ToArray(), UncleBabble.Rate);
            // calle de noche (24 s) y motor de la camioneta (2 s, cuatro vueltas)
            var st = SfxSynth.Get("street_night"); var sd = new float[st.samples]; st.GetData(sd, 0); Write(Path.Combine(dir, "calle_noche.wav"), sd, SfxSynth.Rate);
            var vi = SfxSynth.Get("van_idle"); var vd = new float[vi.samples]; vi.GetData(vd, 0);
            var v4 = new float[vd.Length * 4]; for (int k = 0; k < 4; k++) System.Array.Copy(vd, 0, v4, k * vd.Length, vd.Length);
            Write(Path.Combine(dir, "motor_camioneta.wav"), v4, SfxSynth.Rate);
            Debug.Log($"[AudioPreview] WAV en {dir}");
        }

        static void Write(string path, float[] d, int rate)
        {
            using var w = new BinaryWriter(File.Create(path));
            int bytes = d.Length * 2;
            w.Write("RIFF".ToCharArray()); w.Write(36 + bytes); w.Write("WAVE".ToCharArray());
            w.Write("fmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(bytes);
            foreach (var v in d) w.Write((short)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 32767f));
        }
    }
}
