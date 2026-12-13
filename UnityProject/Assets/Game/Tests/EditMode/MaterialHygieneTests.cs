using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace UncleExtraction.Tests
{
    /// Sesion 25: los materiales del juego ya estan como URP los deja, asi que dibujarlos en el editor (PlayMode) no los
    /// reescribe. Antes, URP 17 les quitaba `_EMISSION` a los que tenian banderas de iluminacion global `None` y el editor
    /// guardaba 54 archivos en cada corrida que cargaba el bar.
    public class MaterialHygieneTests
    {
        static readonly Regex SavedEmission = new Regex(@"m_ValidKeywords:(\r?\n  - \S+)*?\r?\n  - _EMISSION\r?\n");
        static readonly Regex SavedFlags = new Regex(@"m_LightmapFlags: (\d+)");

        [Test]
        public void Materials_KeepTheirEmission_AndUrpValidationChangesNothing()
        {
            int checkedCount = 0, emissive = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Game" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m || !m.shader || !m.shader.name.StartsWith("Universal Render Pipeline/")) continue;
                string text = File.ReadAllText(path);
                bool saved = SavedEmission.IsMatch(text);
                if (saved)
                {
                    emissive++;
                    int flags = int.Parse(SavedFlags.Match(text).Groups[1].Value);
                    Assert.IsTrue((flags & (int)MaterialGlobalIlluminationFlags.AnyEmissive) != 0, $"{path}: emite pero sus banderas de GI son {flags} (URP le quitaria la emision)");
                }
                Assert.AreEqual(saved, m.IsKeywordEnabled("_EMISSION"), $"{path}: la emision cargada difiere de la guardada");
                string before = Sig(m);
                var ed = (MaterialEditor)UnityEditor.Editor.CreateEditor(m);
                try { if (ed.customShaderGUI != null) ed.customShaderGUI.ValidateMaterial(m); } finally { Object.DestroyImmediate(ed); }
                Assert.AreEqual(before, Sig(m), $"{path}: la validacion de URP lo cambiaria");
                checkedCount++;
            }
            Assert.Greater(checkedCount, 50, "materiales revisados");
            Assert.Greater(emissive, 20, "materiales que emiten (carteles, neones, ventanas)");
        }

        static string Sig(Material m)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var k in m.shaderKeywords) sb.Append(k).Append(',');
            sb.Append('|').Append((int)m.globalIlluminationFlags).Append('|').Append(m.renderQueue).Append('|');
            for (int i = 0; i < m.passCount; i++) sb.Append(m.GetShaderPassEnabled(m.GetPassName(i)) ? '1' : '0');
            foreach (var p in new[] { "_SrcBlend", "_DstBlend", "_SrcBlendAlpha", "_DstBlendAlpha", "_ZWrite" }) if (m.HasProperty(p)) sb.Append('|').Append(m.GetFloat(p));
            return sb.ToString();
        }
    }
}
