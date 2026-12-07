using NUnit.Framework;
using UnityEngine;

namespace UncleExtraction.Tests
{
    /// Opciones, idioma y controles se conservan al reiniciar: se guardan, se olvida todo lo cargado (como un proceso nuevo)
    /// y se vuelve a leer. Restaura las preferencias del editor al terminar.
    public class SettingsPersistenceTests
    {
        static readonly string[] Keys = { "ue.mouse", "ue.invertY", "ue.fov", "ue.volume", "ue.difficulty", "ue.attackSubs", "ue.profanity", "ue.name", "ue.textScale", "ue.hudProfile", "ue.quality", "ue.lang", "ue.bind.Interact", "ue.bind.GrabLeft", "ue.bind.Dodge", "ue.bind.MoveForward", "ue.bind.MoveLeft", "ue.bind.ReleaseAll", "ue.grabToggle", "ue.reduceMotion", "ue.vol.sfx", "ue.vol.alerts", "ue.bind.Mark", "ue.bind.GrabRight", "ue.bind.Effort", "ue.bind.Crouch", "ue.bind.MoveBack", "ue.bind.MoveRight" };
        readonly System.Collections.Generic.List<System.Action> restore = new System.Collections.Generic.List<System.Action>();

        [SetUp]
        public void Backup()
        {   // guarda cada preferencia con su tipo para dejar el editor como estaba
            restore.Clear();
            foreach (var k in Keys)
            {
                string key = k;
                if (!PlayerPrefs.HasKey(key)) continue;
                string str = PlayerPrefs.GetString(key, "");
                if (str != "") { restore.Add(() => PlayerPrefs.SetString(key, str)); continue; }
                float f = PlayerPrefs.GetFloat(key, float.NaN);
                if (!float.IsNaN(f)) { restore.Add(() => PlayerPrefs.SetFloat(key, f)); continue; }
                int i = PlayerPrefs.GetInt(key, 0); restore.Add(() => PlayerPrefs.SetInt(key, i));
            }
        }

        [TearDown]
        public void Restore()
        {
            foreach (var k in Keys) PlayerPrefs.DeleteKey(k);
            foreach (var r in restore) r();
            PlayerPrefs.Save();
            GameSettings.ReloadFromDisk(); InputBindings.ReloadFromDisk(); Loc.Reload();
        }

        [Test]
        public void HudProfile_DefaultsToContextual_AndEitherChoiceSurvivesRestart()
        {
            PlayerPrefs.DeleteKey("ue.hudProfile");
            GameSettings.Hud = HudProfile.Detailed;
            GameSettings.ReloadFromDisk();
            Assert.AreEqual(HudProfile.Contextual, GameSettings.Hud);

            foreach (HudProfile profile in new[] { HudProfile.Detailed, HudProfile.Contextual })
            {
                GameSettings.Hud = profile;
                GameSettings.Save();
                GameSettings.Hud = profile == HudProfile.Detailed ? HudProfile.Contextual : HudProfile.Detailed;
                GameSettings.ReloadFromDisk();
                Assert.AreEqual(profile, GameSettings.Hud);
            }
            PlayerPrefs.SetInt("ue.hudProfile", 77);
            GameSettings.ReloadFromDisk();
            Assert.AreEqual(HudProfile.Contextual, GameSettings.Hud);
        }

        [Test]
        public void Options_Language_And_Bindings_SurviveRestart()
        {
            GameSettings.Load();
            GameSettings.MouseSensitivity = 0.31f; GameSettings.InvertY = true; GameSettings.FieldOfView = 95f; GameSettings.MasterVolume = 0.35f; GameSettings.EffectsVolume = 0.4f; GameSettings.AlertsVolume = 0.9f;
            GameSettings.SoloDifficulty = Difficulty.Hard; GameSettings.AttackSubtitles = false; GameSettings.ProfanityFilter = true;
            GameSettings.PlayerName = "Prueba"; GameSettings.TextScale = 1.5f;
            bool detected = GraphicsQuality.DetectLow(); GameSettings.LowQuality = !detected; // eleccion manual opuesta a la deteccion
            GameSettings.Save();
            Loc.SetLanguage("en");
            InputBindings.Set(Act.Interact, "<Keyboard>/f");
            InputBindings.Set(Act.Dodge, "<Keyboard>/c");
            InputBindings.Set(InputBindings.Id(MoveKey.Forward), "<Keyboard>/i");
            InputBindings.SaveAll(); // las asignaciones son borrador hasta Aplicar

            // «reinicio»: se pisan los valores en memoria y se vuelve a leer lo guardado
            GameSettings.MouseSensitivity = 0f; GameSettings.InvertY = false; GameSettings.FieldOfView = 0f; GameSettings.MasterVolume = 1f; GameSettings.EffectsVolume = 1f; GameSettings.AlertsVolume = 1f;
            GameSettings.SoloDifficulty = Difficulty.Relaxed; GameSettings.AttackSubtitles = true; GameSettings.ProfanityFilter = false;
            GameSettings.PlayerName = ""; GameSettings.TextScale = 1f;
            GameSettings.ReloadFromDisk(); InputBindings.ReloadFromDisk(); Loc.Reload();

            Assert.AreEqual(0.31f, GameSettings.MouseSensitivity, 1e-4f);
            Assert.IsTrue(GameSettings.InvertY);
            Assert.AreEqual(95f, GameSettings.FieldOfView, 1e-3f);
            Assert.AreEqual(0.35f, GameSettings.MasterVolume, 1e-4f);
            Assert.AreEqual(0.4f, GameSettings.EffectsVolume, 1e-4f, "volumen de efectos guardado aparte");
            Assert.AreEqual(0.9f, GameSettings.AlertsVolume, 1e-4f, "volumen de avisos guardado aparte");
            Assert.AreEqual(Difficulty.Hard, GameSettings.SoloDifficulty);
            Assert.IsFalse(GameSettings.AttackSubtitles);
            Assert.IsTrue(GameSettings.ProfanityFilter);
            Assert.AreEqual("Prueba", GameSettings.PlayerName);
            Assert.AreEqual(1.5f, GameSettings.TextScale, 1e-4f);
            Assert.AreEqual(!detected, GameSettings.LowQuality, "la calidad elegida a mano manda sobre la deteccion de GPU");
            Assert.AreEqual(1.5f, Ui.TextScale, 1e-4f, "el tamaño de texto se aplica al cargar");
            Assert.AreEqual("en", Loc.Language);
            Assert.AreEqual("<Keyboard>/f", InputBindings.Path(Act.Interact));
            Assert.AreEqual("<Keyboard>/c", InputBindings.Path(Act.Dodge));
            Assert.AreEqual("<Keyboard>/i", InputBindings.Path(MoveKey.Forward), "el movimiento tambien se reasigna y se conserva");
            Assert.AreEqual("<Mouse>/leftButton", InputBindings.Path(Act.GrabLeft), "lo no cambiado conserva el valor por defecto");
        }

        [Test]
        public void CorruptOrOutOfRangeValues_FallBackSafely()
        {
            PlayerPrefs.SetFloat("ue.textScale", 9f); PlayerPrefs.SetString("ue.lang", "klingon"); PlayerPrefs.SetString("ue.bind.Interact", "");
            PlayerPrefs.Save();
            GameSettings.ReloadFromDisk(); InputBindings.ReloadFromDisk(); Loc.Reload();
            Assert.AreEqual(1.5f, GameSettings.TextScale, 1e-4f, "tamaño de texto acotado");
            Assert.That(Loc.Language == "en" || Loc.Language == "es_UY");
            Assert.AreEqual("<Keyboard>/e", InputBindings.Path(Act.Interact), "asignacion vacia vuelve a la de fabrica");
        }

        static void ClearAll() { foreach (var k in Keys) PlayerPrefs.DeleteKey(k); }
        static void AssertNoSharedKey()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var id in InputBindings.RemappableIds) Assert.IsTrue(seen.Add(InputBindings.Path(id)), $"{id} comparte {InputBindings.Path(id)}");
        }

        /// UE-59: lo que dejaba guardado la build de la sesion 12 (sin perfiles de HUD, categorias de volumen, alternar, Reducir
        /// movimiento ni marcador). Se conserva todo y lo nuevo arranca con su valor de fabrica.
        [Test]
        public void PreferencesFromAnOldBuild_AreKept_AndNewOptionsStartAtDefault()
        {
            ClearAll();
            PlayerPrefs.SetFloat("ue.mouse", 0.2f); PlayerPrefs.SetInt("ue.invertY", 1); PlayerPrefs.SetFloat("ue.fov", 92f); PlayerPrefs.SetFloat("ue.volume", 0.45f);
            PlayerPrefs.SetInt("ue.difficulty", (int)Difficulty.Hard); PlayerPrefs.SetInt("ue.attackSubs", 0); PlayerPrefs.SetFloat("ue.textScale", 1.25f);
            PlayerPrefs.SetInt("ue.profanity", 1); PlayerPrefs.SetString("ue.name", "Ana"); PlayerPrefs.SetString("ue.lang", "en");
            PlayerPrefs.SetString("ue.bind.Interact", "<Keyboard>/f"); PlayerPrefs.SetString("ue.bind.Dodge", "<Mouse>/middleButton"); // el boton que despues fue de Marcar
            PlayerPrefs.Save();
            GameSettings.EffectsVolume = GameSettings.AlertsVolume = 1f; // valores de fabrica de un proceso nuevo
            GameSettings.ReloadFromDisk(); InputBindings.ReloadFromDisk(); Loc.Reload();

            Assert.AreEqual(0.2f, GameSettings.MouseSensitivity, 1e-4f); Assert.IsTrue(GameSettings.InvertY);
            Assert.AreEqual(92f, GameSettings.FieldOfView, 1e-3f); Assert.AreEqual(0.45f, GameSettings.MasterVolume, 1e-4f);
            Assert.AreEqual(Difficulty.Hard, GameSettings.SoloDifficulty); Assert.IsFalse(GameSettings.AttackSubtitles);
            Assert.AreEqual(1.25f, GameSettings.TextScale, 1e-4f); Assert.IsTrue(GameSettings.ProfanityFilter);
            Assert.AreEqual("Ana", GameSettings.PlayerName); Assert.AreEqual("en", Loc.Language);
            Assert.AreEqual(HudProfile.Contextual, GameSettings.Hud); Assert.IsFalse(GameSettings.GrabToggle); Assert.IsFalse(GameSettings.ReduceMotion);
            Assert.AreEqual(1f, GameSettings.EffectsVolume); Assert.AreEqual(1f, GameSettings.AlertsVolume);
            Assert.AreEqual("<Keyboard>/f", InputBindings.Path(Act.Interact));
            Assert.AreEqual("<Mouse>/middleButton", InputBindings.Path(Act.Dodge), "lo que eligio el jugador manda");
            Assert.AreNotEqual("<Mouse>/middleButton", InputBindings.Path(Act.Mark), "el control nuevo no pisa el elegido");
            AssertNoSharedKey();
        }

        /// UE-59: cada valor dañado por separado (truncado, de otro tipo, duplicado) se corrige sin perder los sanos.
        [TestCase("ue.bind.Effort", "<Keyboard>/leftSh")]
        [TestCase("ue.bind.Crouch", "<Keyboard>/")]
        [TestCase("ue.bind.GrabRight", "<Mouse>/leftButton")] // el mismo que la otra mano
        [TestCase("ue.bind.MoveBack", "<Keyboard>/k")]        // el mismo que Interactuar
        [TestCase("ue.fov", "texto")]
        [TestCase("ue.hudProfile", "texto")]
        [TestCase("ue.mouse", "")]
        public void OneDamagedValue_IsRepaired_AndTheRestSurvive(string key, string bad)
        {
            ClearAll();
            GameSettings.Load();
            GameSettings.MouseSensitivity = 0.2f; GameSettings.FieldOfView = 92f; GameSettings.Hud = HudProfile.Detailed; GameSettings.TextScale = 1.5f; GameSettings.PlayerName = "Ana";
            GameSettings.Save();
            InputBindings.ResetAll(); InputBindings.Set(Act.Interact, "<Keyboard>/k"); InputBindings.SaveAll();
            PlayerPrefs.DeleteKey(key); PlayerPrefs.SetString(key, bad); PlayerPrefs.Save();
            GameSettings.MouseSensitivity = 0.12f; GameSettings.FieldOfView = 85f; // proceso nuevo
            GameSettings.ReloadFromDisk(); InputBindings.ReloadFromDisk();

            Assert.AreEqual(key == "ue.mouse" ? 0.12f : 0.2f, GameSettings.MouseSensitivity, 1e-4f);
            Assert.AreEqual(key == "ue.fov" ? 85f : 92f, GameSettings.FieldOfView, 1e-3f);
            Assert.AreEqual(key == "ue.hudProfile" ? HudProfile.Contextual : HudProfile.Detailed, GameSettings.Hud);
            Assert.AreEqual(1.5f, GameSettings.TextScale, 1e-4f); Assert.AreEqual("Ana", GameSettings.PlayerName);
            Assert.That(InputBindings.Path(Act.Interact), Is.EqualTo("<Keyboard>/k").Or.EqualTo("<Keyboard>/e"));
            if (key != "ue.bind.MoveBack") Assert.AreEqual("<Keyboard>/k", InputBindings.Path(Act.Interact));
            if (key == "ue.bind.Effort") Assert.AreEqual("<Keyboard>/leftShift", InputBindings.Path(Act.Effort), "truncada: la de fabrica");
            if (key == "ue.bind.GrabRight") { Assert.AreEqual("<Mouse>/leftButton", InputBindings.Path(Act.GrabLeft)); Assert.AreEqual("<Mouse>/rightButton", InputBindings.Path(Act.GrabRight)); }
            AssertNoSharedKey();
        }

        [Test]
        public void DamagedPreferences_AreValidatedBeforeUse()
        {
            PlayerPrefs.SetInt("ue.difficulty", 99); PlayerPrefs.SetFloat("ue.mouse", float.NaN); PlayerPrefs.SetFloat("ue.fov", 500f);
            PlayerPrefs.SetFloat("ue.volume", -3f); PlayerPrefs.SetFloat("ue.textScale", 1.3f); PlayerPrefs.SetString("ue.name", "<b>Tio</b> con un nombre larguisimo de mas");
            PlayerPrefs.SetString("ue.bind.ReleaseAll", "<Keyboard>/escape"); PlayerPrefs.SetString("ue.bind.MoveLeft", "basura sin formato");
            PlayerPrefs.Save();
            GameSettings.ReloadFromDisk(); InputBindings.ReloadFromDisk();
            Assert.AreEqual(Difficulty.Normal, GameSettings.SoloDifficulty, "dificultad fuera del enum");
            Assert.AreEqual(0.12f, GameSettings.MouseSensitivity, 1e-4f, "sensibilidad no finita");
            Assert.AreEqual(100f, GameSettings.FieldOfView, 1e-3f, "FOV acotado");
            Assert.AreEqual(0f, GameSettings.MasterVolume, 1e-4f, "volumen acotado");
            Assert.AreEqual(1.25f, GameSettings.TextScale, 1e-4f, "tamaño de texto a un valor ofrecido");
            Assert.That(GameSettings.PlayerName.Length <= 20 && !GameSettings.PlayerName.Contains("<"), "nombre saneado");
            Assert.AreEqual("<Keyboard>/q", InputBindings.Path(Act.ReleaseAll), "tecla reservada no se acepta");
            Assert.AreEqual("<Keyboard>/a", InputBindings.Path(MoveKey.Left), "ruta sin formato vuelve a la de fabrica");
        }
    }
}
