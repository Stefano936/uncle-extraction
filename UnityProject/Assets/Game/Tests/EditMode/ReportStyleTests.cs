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
    }
}
