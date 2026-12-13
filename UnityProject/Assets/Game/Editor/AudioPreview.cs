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
