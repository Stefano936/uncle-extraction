using NUnit.Framework;

namespace UncleExtraction.Tests
{
    /// Sesion 25: en el parte final, el titulo va solo en su renglon (en negrita) y el tiempo y las caidas en el siguiente;
    /// antes el renglon entero se cortaba donde caia. La hora de cada momento sigue en ambar y el texto no cambia.
    public class ReportStyleTests
    {
        [TestCase("es_UY", "PARTE DE EXTRACCIÓN", "Tiempo 1:15")]
        [TestCase("en", "EXTRACTION REPORT", "Time 1:15")]
        public void Summary_TitleOnItsOwnLine_StatsBelow(string lang, string title, string time)
        {
            var r = new RoundStats.Report { round = 1, win = true, time = 75f, left = 60f, falls = 2, challenge = "Standard" };
            r.moments.Add(new RoundStats.Moment { t = 5f, key = "first_grab", name = "Ana", who = 0 });
            string before = Loc.Language; Loc.SetLanguage(lang == "en" ? Loc.En : Loc.EsUY);
            try
            {
                string raw = RoundStats.Render(r), styled = GameFlowUI.StyleReport(raw);
                var lines = styled.Split('\n');
                Assert.AreEqual($"<b>{title}</b>", lines[0]);
                StringAssert.StartsWith(time, lines[1].Replace('\u00A0', ' '), "los textos usan espacios de no separacion"); StringAssert.Contains("2", lines[1]); StringAssert.DoesNotContain("<b>", lines[1]);
                StringAssert.Contains("0:05</color>", styled, "la hora del momento sigue en ambar");
                Assert.AreEqual(raw.Split('\n').Length + 1, lines.Length, "solo se agrega el corte del titulo");
                string plain = System.Text.RegularExpressions.Regex.Replace(styled, "<[^>]+>", "");
                Assert.AreEqual(raw.Replace(title + "  ·  ", title + "\n"), plain, "mismo texto, sin perder nada");
            }
            finally { Loc.SetLanguage(before); }
        }

        /// El nombre por defecto se guarda como "Jugador N" y se traduce al mostrarlo; un nombre elegido no se toca.
        [Test] public void DefaultPlayerName_IsShownInEachLanguage()
        {
            string before = Loc.Language;
            try
            {
                Loc.SetLanguage(Loc.En);
                Assert.AreEqual("Player 2", PlayerMotor.DisplayName("Jugador 2"));
                foreach (var n in new[] { "Ana", "Jugador", "Jugador ", "Jugador 2b", "jugador 2", "Jugador Uno", "", null }) Assert.AreEqual(n, PlayerMotor.DisplayName(n), n ?? "null");
                var r = new RoundStats.Report { round = 1, win = true, time = 40f, left = 90f, challenge = "Standard", featured = "close_call", featuredName = "Jugador 1", featuredValue = 9 };
                r.moments.Add(new RoundStats.Moment { t = 2f, key = "first_grab", name = "Jugador 1", who = 0 });
                r.best.Add(new RoundStats.Best { key = "hold", name = "Jugador 3", v = 12, seconds = true });
                string en = RoundStats.Render(r);
                StringAssert.Contains("Player 1", en); StringAssert.Contains("Player 3", en); StringAssert.DoesNotContain("Jugador", en);
                Loc.SetLanguage(Loc.EsUY);
                Assert.AreEqual("Jugador 2", PlayerMotor.DisplayName("Jugador 2"));
                StringAssert.Contains("Jugador 1", RoundStats.Render(r));
            }
            finally { Loc.SetLanguage(before); }
        }

        /// Sesion 25: el parte decia «1 ataques (0 frenados) y 0 golpes» (y «1 attacks» en ingles). Cada cantidad concuerda
        /// con su sustantivo y los frenados solo aparecen si hubo alguno.
        [TestCase("es_UY", 1, 0, 1, "El tío: 1 ataque y 1 golpe.")]
        [TestCase("es_UY", 3, 1, 0, "El tío: 3 ataques (1 frenado) y 0 golpes.")]
        [TestCase("es_UY", 4, 2, 2, "El tío: 4 ataques (2 frenados) y 2 golpes.")]
        [TestCase("en", 1, 0, 1, "The uncle: 1 attack, 1 hit.")]
        [TestCase("en", 3, 1, 0, "The uncle: 3 attacks (1 stopped), 0 hits.")]
        [TestCase("en", 0, 0, 0, "The uncle: 0 attacks, 0 hits.")]
        public void UncleLine_CountsAgree(string lang, int attacks, int cut, int hits, string expected)
        {
            var r = new RoundStats.Report { round = 1, win = false, time = 30f, challenge = "Standard", attacks = attacks, cut = cut, hits = hits };
            string before = Loc.Language; Loc.SetLanguage(lang);
            try { CollectionAssert.Contains(RoundStats.Render(r).Split('\n'), expected); }
            finally { Loc.SetLanguage(before); }
        }

        [Test] public void BestLines_CountsAgree_SecondsUnchanged()
        {
            var r = new RoundStats.Report { round = 1, win = true, time = 40f, left = 90f, challenge = "Standard" };
            r.best.Add(new RoundStats.Best { key = "help", name = "Ana", v = 1 });
            r.best.Add(new RoundStats.Best { key = "cut", name = "Leo", v = 2 });
            r.best.Add(new RoundStats.Best { key = "hold", name = "Sol", v = 12, seconds = true });
            string before = Loc.Language;
            try
            {
                Loc.SetLanguage(Loc.EsUY); var es = RoundStats.Render(r).Split('\n');
                CollectionAssert.Contains(es, "Ángel de la guarda: Ana (1 levantada)");
                CollectionAssert.Contains(es, "Domador: Leo (2 golpes frenados)");
                CollectionAssert.Contains(es, "Mano firme: Sol (12 s)");
                Loc.SetLanguage(Loc.En); var en = RoundStats.Render(r).Split('\n');
                CollectionAssert.Contains(en, "Guardian angel: Ana (1 lift)");
                CollectionAssert.Contains(en, "Tamer: Leo (2 hits stopped)");
            }
            finally { Loc.SetLanguage(before); }
        }

        /// Sesion 25: los reconocimientos llevan el titulo en negrita y turquesa; el resto del parte y el texto no cambian.
        [Test] public void Awards_TitleHighlighted_TextUnchanged()
        {
            var r = new RoundStats.Report { round = 1, win = true, time = 40f, left = 90f, challenge = "Standard", attacks = 2, hits = 1 };
            r.moments.Add(new RoundStats.Moment { t = 5f, key = "first_grab", name = "Ana", who = 0 });
            r.best.Add(new RoundStats.Best { key = "hold", name = "Ana", v = 12, seconds = true });
            r.best.Add(new RoundStats.Best { key = "close", name = "Leo", v = 1 });
            string before = Loc.Language;
            try
            {
                Loc.SetLanguage(Loc.EsUY);
                string raw = RoundStats.Render(r), styled = GameFlowUI.StyleReport(raw, r.best.Count);
                var lines = styled.Split('\n'); string accent = "#" + ColorUtilityHex(Ui.Accent);
                Assert.AreEqual($"<color={accent}><b>Mano firme:</b></color> Ana (12 s)", lines[lines.Length - 2]);
                Assert.AreEqual($"<color={accent}><b>Cerrajero:</b></color> Leo", lines[lines.Length - 1]);
                StringAssert.DoesNotContain(accent, string.Join("\n", lines, 0, lines.Length - 2), "solo los reconocimientos");
                string plain = System.Text.RegularExpressions.Regex.Replace(styled, "<[^>]+>", "");
                int k = raw.IndexOf("  ·  ", System.StringComparison.Ordinal);
                Assert.AreEqual(raw.Substring(0, k) + "\n" + raw.Substring(k + 5), plain, "mismo texto (el titulo del resumen va en su renglon)");
                Assert.AreEqual(GameFlowUI.StyleReport(raw), GameFlowUI.StyleReport(raw, 0), "sin reconocimientos, como antes");
            }
            finally { Loc.SetLanguage(before); }
        }
        static string ColorUtilityHex(UnityEngine.Color c) => UnityEngine.ColorUtility.ToHtmlStringRGB(c);

        /// Sesion 25: el desenganchador mostraba un numero pelado («Desenganchador: Jugador 1 (1)»).
        [Test] public void Unhooker_SaysHowManyTimes()
        {
            string before = Loc.Language;
            try
            {
                foreach (var (n, es, en) in new[] { (1, "Desenganchador: Ana (1 vez)", "Unhooker: Ana (1 time)"), (3, "Desenganchador: Ana (3 veces)", "Unhooker: Ana (3 times)") })
                {
                    var r = new RoundStats.Report { round = 1, win = true, time = 40f, left = 90f, challenge = "Standard" };
                    r.best.Add(new RoundStats.Best { key = "unanchor", name = "Ana", v = n });
                    Loc.SetLanguage(Loc.EsUY); CollectionAssert.Contains(RoundStats.Render(r).Split('\n'), es);
                    Loc.SetLanguage(Loc.En); CollectionAssert.Contains(RoundStats.Render(r).Split('\n'), en);
                }
            }
            finally { Loc.SetLanguage(before); }
        }
    }
}
