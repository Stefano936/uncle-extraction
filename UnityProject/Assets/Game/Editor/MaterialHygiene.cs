using UnityEditor;
using UnityEngine;

namespace UncleExtraction.EditorTools
{
    /// Sesion 25: deja los materiales del juego como URP los quiere, para que dibujarlos en el editor no los reescriba.
    ///
    /// Causa de la «contaminacion» de PlayMode (54 .mat reescritos en cada corrida que cargaba el bar): URP 17 valida los
    /// materiales Lit/Unlit (BaseShaderGUI.SetMaterialKeywords) y deja `_EMISSION` solo si las banderas de iluminacion global
    /// incluyen RealtimeEmissive o BakedEmissive. Los generadores ponian `None` (para que nada se hornee), asi que cada
    /// validacion le quitaba la emision a carteles, neones, ventanas y botellas, y ademas canonizaba el resto (etiqueta
    /// RenderType, mezcla premultiplicada y pases de sombra apagados en los transparentes, `_MainTex` = `_BaseMap`).
    /// Arreglo: emisivos con RealtimeEmissive (las escenas no tienen GI en tiempo real ni mapas horneados: no cambia la luz)
    /// y una pasada de la validacion de URP al generar, asi el archivo ya queda como lo dejaria el editor.
    public static class MaterialHygiene
    {
        const MaterialGlobalIlluminationFlags AnyEmissive = MaterialGlobalIlluminationFlags.AnyEmissive;

        /// Normaliza todos los materiales de URP bajo `root`. Devuelve cuantos cambiaron.
        public static int Normalize(string root)
        {
            int changed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { root }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m || !m.shader || !m.shader.name.StartsWith("Universal Render Pipeline/")) continue;
                string before = Signature(m);
                // el editor valida el material al cargarlo: en memoria la emision ya puede faltar. La intencion se lee tambien del
                // archivo guardado (si emitia y su color de emision no es negro); un generador que la apaga pone el color en negro.
                bool emits = m.IsKeywordEnabled("_EMISSION") || (SavedWithEmission(path) && m.HasProperty(EmissionColor) && m.GetColor(EmissionColor).maxColorComponent > 0f);
                if (emits)
                {
                    if ((m.globalIlluminationFlags & AnyEmissive) == 0) m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    m.EnableKeyword("_EMISSION");
                }
                Validate(m);
                if (Signature(m) != before) { EditorUtility.SetDirty(m); changed++; }
            }
            return changed;
        }

        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly System.Text.RegularExpressions.Regex SavedEmission = new System.Text.RegularExpressions.Regex(@"m_ValidKeywords:(\r?\n  - \S+)*?\r?\n  - _EMISSION\r?\n");

        static bool SavedWithEmission(string path)
        {
            try { return SavedEmission.IsMatch(System.IO.File.ReadAllText(path)); } catch (System.IO.IOException) { return false; }
        }

        /// La misma validacion que corre URP cuando el editor dibuja o inspecciona el material.
        public static void Validate(Material m)
        {
            var ed = (MaterialEditor)UnityEditor.Editor.CreateEditor(m);
            try { if (ed.customShaderGUI != null) ed.customShaderGUI.ValidateMaterial(m); }
            finally { Object.DestroyImmediate(ed); }
        }

        static string Signature(Material m)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var k in m.shaderKeywords) sb.Append(k).Append(',');
            sb.Append('|').Append((int)m.globalIlluminationFlags).Append('|').Append(m.GetTag("RenderType", false)).Append('|').Append(m.renderQueue);
            for (int i = 0; i < m.passCount; i++) sb.Append(m.GetShaderPassEnabled(m.GetPassName(i)) ? '1' : '0');
            foreach (var p in new[] { "_SrcBlend", "_DstBlend", "_SrcBlendAlpha", "_DstBlendAlpha", "_ZWrite" }) if (m.HasProperty(p)) sb.Append('|').Append(m.GetFloat(p));
            if (m.HasProperty("_MainTex")) sb.Append('|').Append(m.GetTexture("_MainTex") ? m.GetTexture("_MainTex").name : "-");
            return sb.ToString();
        }

        [MenuItem("Uncle Extraction/Materiales/Normalizar para URP")]
        public static void Menu() { int n = Normalize("Assets/Game"); AssetDatabase.SaveAssets(); Debug.Log($"[Materials] normalizados: {n}"); }

        public static void NormalizeFromCommandLine()
        {
            int code = 1;
            try { int n = Normalize("Assets/Game"); AssetDatabase.SaveAssets(); Debug.Log($"[Materials] normalizados: {n}"); code = 0; }
            catch (System.Exception e) { Debug.LogException(e); }
            if (Application.isBatchMode) EditorApplication.Exit(code);
        }
    }
}
