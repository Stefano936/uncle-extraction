using System.Collections;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace UncleExtraction.Tests
{
    /// Interfaz del kit conectada al estado real (UI_SPEC 4-7; ui_acceptance): manos, aviso de ataque, idioma,
    /// resultados, menu y remapeo. No prueba legibilidad ni comodidad: eso queda para la prueba humana.
    [Timeout(120000)]
    public class UiTests
    {
        string lang0;
        [SetUp] public void Remember() { lang0 = Loc.Language; LabInput.ClearSimulated(); }
        [TearDown] public void Restore() { Loc.SetLanguage(lang0); InputBindings.ResetAll(); LabInput.ClearSimulated(); }

        IEnumerator LoadGame(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null; yield return new WaitForFixedUpdate();
            for (float t = 0; t < 5f && PlayerControls.Local == null; t += Time.unscaledDeltaTime) yield return null;
            Assert.IsNotNull(PlayerControls.Local);
            yield return new WaitForSeconds(0.3f);
        }

        /// Sesion 25: en el HUD contextual (el de fabrica) el reloj va sin caja y en gris; sobre el techo claro no se leia.
        /// Sin caja lleva un borde oscuro; con caja (HUD detallado) no hace falta.
        [UnityTest]
        public IEnumerator Hud_BareTimer_HasADarkEdge()
        {
            var profile0 = GameSettings.Hud;
            try
            {
                yield return LoadGame("Bar_LastRound");
                var rd = RoundDirector.Instance; Assert.Greater(rd.TimeLimit, 60f, "ronda con reloj");
                var timer = Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Single(t => t.name == "Text" && t.transform.parent && t.transform.parent.name == "Timer");
                var panel = timer.transform.parent.GetComponent<Image>(); var edge = timer.GetComponent<Outline>();
                Assert.IsNotNull(edge, "el reloj tiene borde");
                GameSettings.Hud = HudProfile.Contextual; yield return null; yield return null;
                Assert.IsFalse(panel.enabled, "contextual: sin caja"); Assert.IsTrue(edge.enabled, "contextual: con borde oscuro");
                Assert.Greater(edge.effectColor.a, 0.6f); Assert.Less(edge.effectColor.maxColorComponent, 0.2f, "borde oscuro");
                GameSettings.Hud = HudProfile.Detailed; yield return null; yield return null;
                Assert.IsTrue(panel.enabled, "detallado: con caja"); Assert.IsFalse(edge.enabled, "detallado: la caja ya lo separa");
            }
            finally { GameSettings.Hud = profile0; }
        }

        /// Sesion 25: los cuatro iconos del HUD (manos, energia, compostura, ataque) se corrian medio ancho a la derecha y
        /// tapaban el texto de su caja («LIBRE», «ENERGÍA», «Hacete a un lado»). Cada icono queda dentro de su caja y no
        /// pisa ningun texto ni barra hermana. La auditoria de interfaz compara textos entre si, no iconos.
        [UnityTest]
        public IEnumerator Hud_IconsStayClearOfTheirText()
        {
            yield return LoadGame("Bar_LastRound");
            var hud = GameHud.Instance; Assert.IsNotNull(hud);
            static Rect Local(RectTransform r) => new Rect((Vector2)r.localPosition + r.rect.position, r.rect.size);
            var canvas = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(c => c.name == "HUD");
            var icons = canvas.GetComponentsInChildren<Image>(true).Where(i => i.name == "Icon" && i.transform.parent.GetComponent<Image>()).ToList();
            Assert.AreEqual(6, icons.Count, "dos manos, energia, compostura, ataque y aviso al grupo: " + string.Join(", ", icons.Select(i => i.transform.parent.name)));
            foreach (var icon in icons)
            {
                var box = (RectTransform)icon.transform.parent; var ir = Local(icon.rectTransform);
                Assert.IsTrue(box.rect.Contains(ir.min) && box.rect.Contains(ir.max), $"{box.name}: el icono {ir} sale de la caja {box.rect}");
                foreach (RectTransform other in box)
                {
                    if (other == icon.transform || !(other.GetComponent<Text>() || other.GetComponent<Image>())) continue;
                    var or = Local(other);
                    Assert.IsFalse(ir.Overlaps(or), $"{box.name}: el icono {ir} pisa {other.name} {or}");
                }
            }
        }

        [UnityTest]
        public IEnumerator Hud_ShowsRealHandsAttackLanguageAndResults()
        {
            yield return LoadGame("Bar_LastRound");
            var hud = GameHud.Instance; Assert.IsNotNull(hud, "HUD del kit en la escena de juego");
            var rd = RoundDirector.Instance; Assert.IsTrue(hud.Visible, $"HUD oculto: ronda={(rd ? rd.State.ToString() : "-")} sala={(rd && rd.InLobby)} pausa={(GameFlowUI.Instance && GameFlowUI.Instance.Paused)} local={(PlayerControls.Local != null)} modo={NetSession.Mode}");
            var npc = Object.FindAnyObjectByType<NpcBrain>(); npc.brainEnabled = false;
            var body = npc.GetComponent<NpcBody>(); var hands = PlayerControls.Local.GetComponent<PlayerHands>(); var player = hands.GetComponent<PlayerMotor>();
            Assert.AreEqual(GameHud.HandState.Free, hud.StateOf(0));
            // agarrar el cinturon: la mano izquierda pasa a SUJETANDO con el punto
            Vector3 front = body.Body.position + body.Forward * 0.9f; front.y = 0f;
            player.Body.position = front; player.transform.position = front;
            yield return new WaitForFixedUpdate();
            hands.DebugHoldLeft = true;
            Assert.AreEqual(GrabResult.Ok, hands.ForceGrab(0, GrabSocket.ById("belt")));
            yield return null; yield return null;
            Assert.That(hud.StateOf(0), Is.EqualTo(GameHud.HandState.Holding).Or.EqualTo(GameHud.HandState.Strained));
            hands.DebugHoldLeft = false;
            // aviso de ataque localizado; cambia con el idioma sin reiniciar
            Loc.SetLanguage(Loc.EsUY);
            Assert.IsTrue(npc.ForceAttack(AttackId.Kick));
            yield return null; yield return null;
            Assert.AreEqual(Loc.T("hud.kick"), hud.AttackText);
            StringAssert.Contains("PATEAR", hud.AttackText);
            Loc.SetLanguage(Loc.En);
            yield return null;
            Assert.AreEqual("KICK INCOMING", hud.AttackText);
            yield return new WaitForSeconds(3f);
            // resultados con datos reales al asegurar
            Object.FindAnyObjectByType<ExtractionZone>().Secure();
            yield return new WaitForSecondsRealtime(0.8f);
            var flow = GameFlowUI.Instance; Assert.IsNotNull(flow);
            Assert.IsTrue(flow.ResultsVisible, "resultados en pantalla");
            Assert.AreEqual(Loc.T("round.success"), flow.ResultsTitle);
            Assert.IsFalse(hud.Visible, "al terminar se limpian los avisos de juego");
            Assert.IsTrue(GameFlowUI.BlockingInput);
        }

        [UnityTest]
        public IEnumerator Menu_PagesAndLanguage()
        {
            SceneManager.LoadScene("Frontend");
            yield return null; yield return null;
            var menu = Object.FindAnyObjectByType<FrontendMenu>(); Assert.IsNotNull(menu);
            Assert.AreEqual(FrontendMenu.Page.Main, menu.Current);
            Loc.SetLanguage(Loc.EsUY); yield return null;
            var texts = Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Select(t => t.text).ToList();
            CollectionAssert.Contains(texts, "JUGAR SOLO");
            Loc.SetLanguage(Loc.En); yield return null;
            texts = Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Select(t => t.text).ToList();
            CollectionAssert.Contains(texts, "PLAY SOLO");
            menu.Show(FrontendMenu.Page.Options); yield return null;
            Assert.IsNotNull(GameObject.Find("Options"), "panel de opciones");
            menu.Show(FrontendMenu.Page.Friends); yield return null;
            Assert.IsNull(GameObject.Find("Options"), "al cambiar de pagina se cierra");
            menu.Show(FrontendMenu.Page.Main); yield return null;
        }

        /// Fondo del menu (sesion 21): cubre la pantalla recortando (no se deforma en 21:9 ni 4:3) y el velo es mas oscuro
        /// detras de los botones que sobre el tio.
        [UnityTest]
        public IEnumerator Menu_BackgroundCoversWithoutStretching_AndShadeIsDarkerBehindButtons()
        {
            SceneManager.LoadScene("Frontend");
            yield return null; yield return null;
            var bg = GameObject.Find("Background")?.GetComponent<Image>(); Assert.IsNotNull(bg, "fondo del menu");
            Assert.IsNotNull(bg.sprite, "fondo con la captura del bar (UiSkin.background)");
            var fit = bg.GetComponent<AspectRatioFitter>(); Assert.IsNotNull(fit, "el fondo recorta en lugar de estirarse");
            Assert.AreEqual(AspectRatioFitter.AspectMode.EnvelopeParent, fit.aspectMode);
            yield return null;
            var parent = (RectTransform)bg.rectTransform.parent; var r = bg.rectTransform.rect;
            Assert.AreEqual(bg.sprite.rect.width / bg.sprite.rect.height, r.width / r.height, 0.01f, "misma proporcion que la imagen");
            Assert.GreaterOrEqual(r.width + 0.5f, parent.rect.width); Assert.GreaterOrEqual(r.height + 0.5f, parent.rect.height);
            var shade = GameObject.Find("Shade")?.GetComponent<Image>(); Assert.IsNotNull(shade?.sprite, "velo con degradado");
            var tex = shade.sprite.texture;
            Assert.Greater(tex.GetPixel(0, 0).a, tex.GetPixel(tex.width - 1, 0).a + 0.3f, "velo oscuro a la izquierda, liviano a la derecha");
        }

        [Test]
        public void Rebind_SwapsConflicts_AndResets()
        {
            InputBindings.ResetAll();
            Assert.AreEqual("<Keyboard>/e", InputBindings.Path(Act.Interact));
            var swapped = InputBindings.Set(Act.Interact, "<Keyboard>/q"); // Q era «soltar todo»
            Assert.AreEqual(Act.ReleaseAll, swapped);
            Assert.AreEqual("<Keyboard>/q", InputBindings.Path(Act.Interact));
            Assert.AreEqual("<Keyboard>/e", InputBindings.Path(Act.ReleaseAll), "no quedan dos acciones en la misma tecla");
            InputBindings.ResetAll();
            Assert.AreEqual("<Keyboard>/q", InputBindings.Path(Act.ReleaseAll));
        }
    
        /// Sesion 25: la columna de botones de la pausa con un solo tamaño de letra. Los botones median 520 fijos dentro de un panel que
        /// crece con el texto; al 150 % el ajuste automatico achicaba solo los rotulos largos («REPETIR PRIMEROS PASOS»).
        [UnityTest]
        public IEnumerator Pause_ButtonsShareOneTextSize()
        {
            float ts0 = Ui.TextScale, gs0 = GameSettings.TextScale;
            CanvasScaler scaler = null; CanvasScaler.ScaleMode mode0 = default; float factor0 = 1f;
            try
            {
                yield return LoadGame("Bar_LastRound");
                var gf = GameFlowUI.Instance; gf.SetPaused(true); yield return null;
                // medidas en unidades del lienzo: con la pantalla chica de las pruebas el redondeo en pixeles taparia diferencias
                scaler = GameObject.Find("Pause").GetComponentInParent<Canvas>().rootCanvas.GetComponent<CanvasScaler>();
                mode0 = scaler.uiScaleMode; factor0 = scaler.scaleFactor;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 1f;
                foreach (var (lang, ts) in new[] { ("es_UY", 1f), ("en", 1f), ("es_UY", 1.5f), ("en", 1.5f) })
                {
                    Loc.SetLanguage(lang); Ui.TextScale = ts; GameSettings.TextScale = ts;
                    for (int f = 0; f < 4; f++) yield return null;
                    Canvas.ForceUpdateCanvases();
                    var pause = GameObject.Find("Pause"); Assert.IsNotNull(pause, $"{lang} {ts}: pausa abierta");
                    var labels = new[] { "Resume", "Settings", "Retry", "Guide", "Leave" }.Select(n => pause.transform.Find(n))
                        .Where(t => t && t.gameObject.activeInHierarchy).Select(t => t.Find("Text").GetComponent<Text>()).ToArray();
                    Assert.GreaterOrEqual(labels.Length, 4, "botones de la pausa");
                    string sizes = string.Join(", ", labels.Select(l => $"{l.text}={l.cachedTextGenerator.fontSizeUsedForBestFit}"));
                    foreach (var l in labels) Assert.AreEqual(1, l.cachedTextGenerator.lineCount, $"{lang} {ts}: «{l.text}» en una linea");
                    int min = labels.Min(l => l.cachedTextGenerator.fontSizeUsedForBestFit), max = labels.Max(l => l.cachedTextGenerator.fontSizeUsedForBestFit);
                    Assert.LessOrEqual(max - min, 1, $"{lang} {ts}: un solo tamaño de letra en la columna ({sizes})");
                    Assert.GreaterOrEqual(min, Mathf.RoundToInt(Ui.FontButton * ts) - 1, $"{lang} {ts}: los rotulos no se achican ({sizes})");
                }
            }
            finally
            {
                if (scaler) { scaler.uiScaleMode = mode0; scaler.scaleFactor = factor0; }
                Ui.TextScale = ts0; GameSettings.TextScale = gs0;
                if (GameFlowUI.Instance) GameFlowUI.Instance.SetPaused(false);
            }
        }

        /// Sesion 25: la caja de energia del HUD detallado. El rotulo «ENERGÍA» iba en una columna fija y el ajuste automatico lo
        /// dejaba en su minimo mientras la ayuda («Agarrá primero») crecia: al 150 % la ayuda salia la mitad mas grande que su
        /// rotulo. Rotulo y ayuda comparten un tamaño, entran en una linea y no se pisan, en los dos idiomas, al 100 y al 150 %.
        [UnityTest]
        public IEnumerator Hud_EnergyLabelAndHint_ShareOneSize()
        {
            float ts0 = Ui.TextScale, gs0 = GameSettings.TextScale; var profile0 = GameSettings.Hud; string l0 = Loc.Language;
            try
            {
                yield return LoadGame("Bar_LastRound");
                GameSettings.Hud = HudProfile.Detailed;
                foreach (var (lang, ts) in new[] { ("es_UY", 1f), ("en", 1f), ("es_UY", 1.5f), ("en", 1.5f) })
                {
                    Loc.SetLanguage(lang); Ui.TextScale = ts; GameSettings.TextScale = ts;
                    for (int f = 0; f < 4; f++) yield return null;
                    // medidas en unidades del lienzo (el HUD se rehace al cambiar el tamaño de texto: el lienzo es otro)
                    var scaler = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Single(c => c.name == "HUD").GetComponent<CanvasScaler>();
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 1f;
                    yield return null; yield return null; Canvas.ForceUpdateCanvases();
                    var texts = Object.FindObjectsByType<Text>(FindObjectsSortMode.None);
                    var label = texts.Single(t => t.name == "EnergyLabel"); var hint = texts.Single(t => t.name == "EffortHint");
                    Assert.IsTrue(label.gameObject.activeInHierarchy, $"{lang} {ts}: caja de energia visible");
                    Assert.AreEqual(Loc.T("hud.grip_first"), hint.text, $"{lang} {ts}: con las manos libres la ayuda pide agarrar");
                    int sl = label.cachedTextGenerator.fontSizeUsedForBestFit, sh = hint.cachedTextGenerator.fontSizeUsedForBestFit;
                    string what = $"{lang} {ts}: «{label.text}»={sl}, «{hint.text}»={sh}";
                    Assert.AreEqual(1, label.cachedTextGenerator.lineCount, what + ": rotulo en una linea");
                    Assert.AreEqual(1, hint.cachedTextGenerator.lineCount, what + ": ayuda en una linea");
                    Assert.LessOrEqual(Mathf.Abs(sl - sh), 1, what + ": un solo tamaño");
                    int full = Mathf.RoundToInt(Ui.FontHud * ts);
                    Assert.GreaterOrEqual(Mathf.Min(sl, sh), ts > 1.01f ? full * 2 / 3 + 2 : full, what + ": crecen con el texto (al 100 % sin achicar)");
                    Rect a = WorldRect(label.transform), b = WorldRect(hint.transform), box = WorldRect(label.transform.parent);
                    Assert.IsFalse(a.Overlaps(b), $"{what}: el rotulo {a} pisa la ayuda {b}");
                    Assert.LessOrEqual(Ui.WidthAt(hint, hint.text, sh), b.width, what + ": la ayuda entra en su lugar");
                    Assert.IsTrue(box.Contains(a.min) && box.Contains(a.max) && box.Contains(b.min) && box.Contains(b.max), what + ": dentro de la caja");
                }
            }
            finally { Ui.TextScale = ts0; GameSettings.TextScale = gs0; GameSettings.Hud = profile0; Loc.SetLanguage(l0); }
        }

        /// Sesion 25: en el aviso de ataque la linea de abajo («[prepara una patada]») quedaba a 8 unidades del borde inferior y
        /// el titulo a 14 del superior; con texto grande la linea casi tocaba el borde. Margen parejo arriba y abajo, y cada franja
        /// sigue entrando entera (con recorte vertical, una linea que no entra desaparece).
        [UnityTest]
        public IEnumerator Hud_AttackCard_HasEvenPaddingTopAndBottom()
        {
            float ts0 = Ui.TextScale, gs0 = GameSettings.TextScale;
            try
            {
                yield return LoadGame("Bar_LastRound");
                foreach (var ts in new[] { 1f, 1.5f })
                {
                    Ui.TextScale = ts; GameSettings.TextScale = ts;
                    for (int f = 0; f < 4; f++) yield return null;
                    var box = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                        .Single(r => r.name == "Attack" && r.Find("Subtitle"));
                    var title = box.Find("Title").GetComponent<Text>(); var sub = box.Find("Subtitle").GetComponent<Text>(); var hint = box.Find("Hint").GetComponent<Text>();
                    float top = -title.rectTransform.offsetMax.y, bottom = sub.rectTransform.offsetMin.y;
                    Assert.AreEqual(top, bottom, 0.5f, $"{ts}: margen de arriba {top} y de abajo {bottom}");
                    foreach (var t in new[] { title, hint, sub })
                    {
                        sub.text = hint.text = title.text = "Ág [prepara una patada]";
                        Assert.GreaterOrEqual(t.rectTransform.rect.height, t.fontSize * 1.1f, $"{ts}: «{t.name}» entra entera en su franja ({t.rectTransform.rect.height} para letra {t.fontSize})");
                    }
                }
            }
            finally { Ui.TextScale = ts0; GameSettings.TextScale = gs0; }
        }

        /// Sesion 25 (capturas en cooperativo): «El tío está adentro. Cerrá la camioneta desde afuera.» y el desafio del karaoke
        /// se parten en dos lineas en la caja del objetivo, y la primera se montaba sobre el titulo. Mide las lineas que se
        /// dibujan (las del generador de texto, despues de armar el lienzo): entre el titulo y el detalle queda aire, el detalle
        /// termina dentro de la caja y no se achica; en el HUD detallado, el aviso de ataque queda debajo de la caja. En es_UY y
        /// en, con texto al 100 % y al 150 %.
        [UnityTest]
        public IEnumerator Hud_ObjectiveDetail_OnTwoLines_StaysClearOfTheTitle()
        {
            float ts0 = Ui.TextScale, gs0 = GameSettings.TextScale; string l0 = Loc.Language; var hud0 = GameSettings.Hud;
            try
            {
                yield return LoadGame("Bar_LastRound");
                GameSettings.Hud = HudProfile.Detailed; // despues de cargar: la escena vuelve a leer las opciones guardadas
                var hud = Object.FindAnyObjectByType<GameHud>(); Assert.IsNotNull(hud);
                foreach (var (lang, ts) in new[] { ("es_UY", 1f), ("en", 1f), ("es_UY", 1.5f), ("en", 1.5f) })
                {
                    Loc.SetLanguage(lang); Ui.TextScale = ts; GameSettings.TextScale = ts;
                    for (int f = 0; f < 4; f++) yield return null;
                    foreach (var key in new[] { "hud.goal_close", "challenge.hint_karaoke", "hud.objective_detail" })
                    {
                        var box = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                            .Single(r => r.name == "Objective" && r.Find("Detail"));
                        box.gameObject.SetActive(true);
                        var title = box.Find("Title").GetComponent<Text>(); var detail = box.Find("Detail").GetComponent<Text>();
                        hud.ShowObjectiveDetail(Loc.T(key));
                        Canvas.ForceUpdateCanvases();
                        float Y(Text t, float y) => box.InverseTransformPoint(t.rectTransform.TransformPoint(new Vector3(0f, y / t.pixelsPerUnit, 0f))).y;
                        var tl = title.cachedTextGenerator.lines; var dl = detail.cachedTextGenerator.lines;
                        Assert.Greater(tl.Count, 0); Assert.Greater(dl.Count, 0);
                        float titleBottom = Y(title, tl[tl.Count - 1].topY - tl[tl.Count - 1].height), detailTop = Y(detail, dl[0].topY);
                        float detailBottom = Y(detail, dl[dl.Count - 1].topY - dl[dl.Count - 1].height), boxBottom = -box.rect.height;
                        int used = detail.cachedTextGenerator.fontSizeUsedForBestFit, full = Mathf.FloorToInt(detail.resizeTextMaxSize * detail.pixelsPerUnit); // en pixeles de pantalla
                        Debug.Log($"[Objetivo] {lang} {ts}: {key} en {dl.Count} lineas, aire con el titulo {titleBottom - detailTop:0.0}, abajo {detailBottom - boxBottom:0.0}, caja {box.rect.height:0}, letra {used}/{full} px");
                        Assert.GreaterOrEqual(titleBottom - detailTop, 2f, $"{lang} {ts}: «{key}» se monta sobre el titulo ({dl.Count} lineas)");
                        Assert.GreaterOrEqual(detailBottom - boxBottom, 4f, $"{lang} {ts}: «{key}» se sale por abajo de la caja");
                        Assert.GreaterOrEqual(used, Mathf.Min(full, Mathf.FloorToInt(full * 0.95f)), $"{lang} {ts}: «{key}» se achico a {used} px de {full}");
                        var attack = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(r => r.name == "Attack" && r.Find("Subtitle"));
                        float attackTop = -attack.anchoredPosition.y, objectiveBottom = -box.anchoredPosition.y + box.sizeDelta.y;
                        Assert.GreaterOrEqual(attackTop - objectiveBottom, 8f, $"{lang} {ts}: con «{key}» el aviso de ataque (arriba en {attackTop}) toca la caja del objetivo (abajo en {objectiveBottom})");
                    }
                }
            }
            finally { Ui.TextScale = ts0; GameSettings.TextScale = gs0; Loc.SetLanguage(l0); GameSettings.Hud = hud0; }
        }

        /// Sesion 25: el aviso de que se desconecto un compañero (y de los segundos de reloj que se suman) solo llegaba a la linea
        /// de estado, que en partida muestra el HUD de depuracion. Ahora sale en el HUD, arriba a la derecha: entero,
        /// sin achicarse de mas, sin tocar el objetivo, el reloj, el subtitulo ni la guia, en los dos HUD, en es_UY y en, al 100 % y al 150 %. Un ataque
        /// que alcanza al jugador lo tapa y su tiempo no corre mientras tanto; despues vuelve y a los 8 s se va.
        [UnityTest]
        public IEnumerator Hud_TeamNotice_TellsThePlayerSomeoneLeft()
        {
            float ts0 = Ui.TextScale, gs0 = GameSettings.TextScale; string l0 = Loc.Language; var hud0 = GameSettings.Hud;
            try
            {
                yield return LoadGame("Bar_LastRound");
                var hud = Object.FindAnyObjectByType<GameHud>(); Assert.IsNotNull(hud);
                var npc = Object.FindAnyObjectByType<NpcBrain>(); npc.brainEnabled = false;
                bool Overlap(RectTransform a, RectTransform b)
                {
                    var ca = new Vector3[4]; var cb = new Vector3[4]; a.GetWorldCorners(ca); b.GetWorldCorners(cb);
                    return ca[0].x < cb[2].x && cb[0].x < ca[2].x && ca[0].y < cb[2].y && cb[0].y < ca[2].y;
                }
                RectTransform[] all;
                foreach (var profile in new[] { HudProfile.Contextual, HudProfile.Detailed })
                foreach (var (lang, ts) in new[] { ("es_UY", 1f), ("en", 1f), ("es_UY", 1.5f), ("en", 1.5f) })
                foreach (var msg in new[] { "round.player_left|secs=10|time=45", "round.player_left_notime|secs=10", "round.party_adjusted_one", "round.party_adjusted|n=3" })
                {
                    GameSettings.Hud = profile; Loc.SetLanguage(lang); Ui.TextScale = ts; GameSettings.TextScale = ts;
                    for (int f = 0; f < 4; f++) yield return null;
                    hud = Object.FindAnyObjectByType<GameHud>();
                    if (FirstSteps.Instance) { FirstSteps.Instance.ShowForTool(); yield return null; } // la guia a la vista: se comprueba de verdad
                    NetSession.Say(msg, 6f); yield return null; yield return null;
                    Canvas.ForceUpdateCanvases();
                    string want = Loc.Coded(msg);
                    Assert.AreEqual(want, hud.TeamNoticeText, $"{profile} {lang} {ts}: el aviso «{msg}» se ve en el HUD");
                    var box = hud.TeamNoticeBox; var text = box.Find("Text").GetComponent<Text>();
                    var gen = text.cachedTextGenerator;
                    int used = gen.fontSizeUsedForBestFit, full = Mathf.FloorToInt(text.resizeTextMaxSize * text.pixelsPerUnit);
                    Debug.Log($"[Aviso grupo] {profile} {lang} {ts}: {msg} en {gen.lineCount} lineas, caja {box.rect.height:0}, letra {used}/{full} px");
                    Assert.AreEqual(want.Length, gen.characterCountVisible, $"{profile} {lang} {ts}: «{msg}» se corta");
                    Assert.GreaterOrEqual(used, Mathf.FloorToInt(full * 0.9f), $"{profile} {lang} {ts}: «{msg}» se achico a {used} px de {full}");
                    all = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                    foreach (var name in new[] { "Objective", "Timer", "Subtitle", "Guide" })
                        foreach (var other in all.Where(r => r && r != box && r.name == name && r.gameObject.activeInHierarchy && r.GetComponent<Image>()))
                            Assert.IsFalse(Overlap(box, other), $"{profile} {lang} {ts} ({Screen.width}x{Screen.height}): el aviso toca «{name}»");
                    // la caja del objetivo y la guia pueden aparecer en cualquier momento (desafio, «cerrá la camioneta»): aunque
                    // no se vean ahora, el aviso no ocupa su lugar
                    foreach (var r in all.Where(r => r && r != box && (r.name == "Objective" && r.Find("Detail") || r.name == "Guide" || r.name == "Timer")))
                        Assert.IsFalse(Overlap(box, r), $"{profile} {lang} {ts} ({Screen.width}x{Screen.height}): el aviso ocupa el lugar de «{r.name}» (activo={r.gameObject.activeInHierarchy})");
                }

                // un ataque que lo alcanza tapa el aviso y lo deja esperando; despues vuelve y a los 8 s de verse se va
                GameSettings.Hud = HudProfile.Contextual; Loc.SetLanguage("es_UY"); Ui.TextScale = 1f; GameSettings.TextScale = 1f;
                for (int f = 0; f < 4; f++) yield return null;
                hud = Object.FindAnyObjectByType<GameHud>();
                var body = npc.GetComponent<NpcBody>(); var player = PlayerControls.Local.GetComponent<PlayerMotor>();
                Vector3 dir = player.transform.position - body.Body.position; dir.y = 0f; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : body.Forward;
                Vector3 at = body.Body.position + dir * 2.8f; at.y = player.transform.position.y;
                player.Body.position = player.transform.position = at; player.Body.linearVelocity = Vector3.zero;
                yield return new WaitForFixedUpdate(); yield return null;
                NetSession.Say("round.player_left|secs=10|time=45", 6f); yield return null; yield return null;
                Assert.AreNotEqual("", hud.TeamNoticeText);
                Assert.IsTrue(npc.ForceAttack(AttackId.Kick)); yield return null; yield return null;
                Assert.AreEqual(Loc.T("hud.kick"), hud.AttackText);
                Assert.AreEqual("", hud.TeamNoticeText, "el ataque tiene prioridad");
                float since = Time.unscaledTime;
                for (float t = 0; t < 6f && (npc.State == NpcState.Windup || npc.State == NpcState.Attack); t += Time.deltaTime) yield return null;
                yield return null; yield return null;
                float attackSecs = Time.unscaledTime - since;
                Assert.AreNotEqual("", hud.TeamNoticeText, $"despues del ataque ({attackSecs:0.0} s) el aviso vuelve");
                float shown = Time.unscaledTime;
                for (float t = 0; t < 12f && hud.TeamNoticeText != ""; t += Time.unscaledDeltaTime) yield return null;
                float rest = Time.unscaledTime - shown;
                Debug.Log($"[Aviso grupo] ataque {attackSecs:0.0} s; despues el aviso siguio {rest:0.0} s");
                Assert.AreEqual("", hud.TeamNoticeText, "el aviso se va");
                Assert.Greater(rest, GameHud.TeamNoticeSeconds - 1.5f, "el tiempo del aviso no corrio durante el ataque");
            }
            finally { Ui.TextScale = ts0; GameSettings.TextScale = gs0; Loc.SetLanguage(l0); GameSettings.Hud = hud0; NetSession.Say("", 0f); if (FirstSteps.Instance) FirstSteps.Instance.HideForTool(); }
        }

        /// Sesion 25 (capturas en cooperativo): el aviso de ataque salia para todos, tambien para quien estaba lejos y no lo
        /// agarraba; en el HUD contextual le escondia la reticula, el objetivo y la ayuda de interaccion. Ahora avisa a quien el
        /// ataque puede alcanzar: lejos no; a 2,8 m (fuera del golpe, dentro del margen) si, y queda fijado aunque se aleje
        /// en plena preparacion. La sacudida, a quien lo agarra o esta por agarrarlo: lejos no; a 0,9 m si.
        [UnityTest]
        public IEnumerator Hud_AttackWarning_OnlyForPlayersItCanReach()
        {
            yield return LoadGame("Bar_LastRound");
            var hud = Object.FindAnyObjectByType<GameHud>(); var npc = Object.FindAnyObjectByType<NpcBrain>();
            var body = npc.GetComponent<NpcBody>(); var player = PlayerControls.Local.GetComponent<PlayerMotor>();
            Assert.IsNotNull(hud); npc.brainEnabled = false;
            Vector3 dir = player.transform.position - body.Body.position; dir.y = 0f;
            Debug.Log($"[Aviso] jugador a {dir.magnitude:0.00} m del tio al empezar");
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : body.Forward;
            IEnumerator Place(float d)
            {
                Vector3 at = body.Body.position + dir * d; at.y = player.transform.position.y;
                player.Body.position = player.transform.position = at; player.Body.linearVelocity = Vector3.zero;
                yield return new WaitForFixedUpdate(); yield return null;
            }
            IEnumerator Idle()
            {
                for (float t = 0; t < 6f && (npc.State == NpcState.Windup || npc.State == NpcState.Attack); t += Time.deltaTime) yield return null;
                Assert.IsFalse(npc.State == NpcState.Windup || npc.State == NpcState.Attack, "el ataque anterior termino");
                yield return null;
            }
            float Dist() { Vector3 v = player.transform.position - body.Body.position; v.y = 0f; return v.magnitude; }

            // lejos: nada en el HUD, y la reticula y las ayudas siguen
            yield return Place(4.5f);
            Assert.IsTrue(npc.ForceAttack(AttackId.Kick)); yield return null; yield return null;
            Debug.Log($"[Aviso] patada a {Dist():0.00} m: «{hud.AttackText}», atencion {hud.AttentionRequired}");
            Assert.AreEqual("", hud.AttackText, $"a {Dist():0.00} m la patada no lo alcanza: no hay aviso");
            Assert.IsFalse(hud.AttentionRequired, "lejos no se esconden la reticula ni las ayudas");
            yield return Idle();

            // cerca del alcance: aviso, y queda fijado aunque se aleje en plena preparacion
            yield return Place(2.8f);
            Assert.IsTrue(npc.ForceAttack(AttackId.Kick)); yield return null; yield return null;
            Debug.Log($"[Aviso] patada a {Dist():0.00} m: «{hud.AttackText}»");
            Assert.AreEqual(Loc.T("hud.kick"), hud.AttackText, $"a {Dist():0.00} m puede meterse en la patada: hay aviso");
            Assert.IsTrue(hud.AttentionRequired);
            yield return Place(6f);
            Assert.AreEqual(Loc.T("hud.kick"), hud.AttackText, "el aviso no parpadea si se aleja durante la preparacion");
            yield return Idle();

            // sacudida: lejos no; a 0,9 m, sin agarrarlo todavia, si (puede agarrarlo en plena preparacion)
            yield return Place(4.5f);
            Assert.IsTrue(npc.ForceAttack(AttackId.Shake)); yield return null; yield return null;
            Assert.AreEqual("", hud.AttackText, $"a {Dist():0.00} m, sin agarrarlo, la sacudida no lo alcanza");
            yield return Idle();
            yield return Place(0.9f);
            Assert.IsTrue(npc.ForceAttack(AttackId.Shake)); yield return null; yield return null;
            Assert.AreEqual(Loc.T("hud.shake"), hud.AttackText, $"a {Dist():0.00} m esta por agarrarlo: la sacudida avisa");
        }

        /// Sesion 25 (capturas en cooperativo): el invitado que pierde al anfitrion vuelve al menu en 2 s. NGO ya saco al jugador
        /// propio y la ronda dejo de informar el final, asi que esos 2 s se veia la camara general (la camioneta desde afuera)
        /// sin ningun texto. Ahora, con el parte en pantalla, un aviso lo reemplaza («El anfitrion salio · Volviendo al
        /// menu...») con un boton para no esperar; a los 2 s llega solo al menu, que muestra el motivo.
        [UnityTest]
        public IEnumerator GuestLosingTheHost_SeesWhyWhileReturningToTheMenu()
        {
            try
            {
                yield return LoadGame("Bar_LastRound");
                Object.FindAnyObjectByType<ExtractionZone>().Secure();
                yield return new WaitForSecondsRealtime(0.8f);
                var flow = GameFlowUI.Instance; Assert.IsNotNull(flow);
                Assert.IsTrue(flow.ResultsVisible, "el parte en pantalla, como cuando el anfitrion cierra");
                NetSession.Say("error.host_left", 10f);
                NetSession.BeginReturnToMenu();
                yield return null; yield return null;
                Assert.IsTrue(flow.ReturningShown, "aviso de que vuelve al menu");
                Assert.IsFalse(flow.ResultsVisible, "el aviso reemplaza al parte");
                var texts = Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Where(x => x.isActiveAndEnabled).Select(x => x.text).ToList();
                Assert.IsTrue(texts.Any(x => x.Contains(Loc.T("error.host_left")) && x.Contains(Loc.T("net.returning_menu"))), "dice por que y que vuelve: " + string.Join(" | ", texts));
                CollectionAssert.Contains(texts, Loc.T("button.back_menu"), "boton para no esperar");
                Assert.AreEqual(Cursor.lockState, CursorLockMode.None, "con el cursor libre para el boton");
                for (float w = 0; w < 4f && Object.FindAnyObjectByType<FrontendMenu>() == null; w += Time.unscaledDeltaTime) yield return null;
                var menu = Object.FindAnyObjectByType<FrontendMenu>(); Assert.IsNotNull(menu, "a los 2 s vuelve solo al menu");
                Assert.IsFalse(NetSession.ReturningToMenu);
                yield return null; yield return null;
                Assert.AreEqual("error.host_left", menu.ErrorShown, "y el menu muestra el motivo");
            }
            finally { NetSession.Say("", 0f); }
        }

        /// Sesion 25: el anfitrion rechaza al invitado (la partida ya empezo, esta llena, otra version) y el invitado vuelve al
        /// menu por el mismo camino. El aviso de la vuelta dice ese motivo, el mismo que despues muestra el menu, y no «El
        /// anfitrion salio».
        [UnityTest]
        public IEnumerator GuestTurnedAway_SeesTheHostsReasonWhileReturning()
        {
            try
            {
                yield return LoadGame("Bar_LastRound");
                var flow = GameFlowUI.Instance; Assert.IsNotNull(flow);
                // como en el caso real: el rechazo llega mientras el invitado ve «Conectando...» (boton «Cancelar»)
                var conn = Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(r => r.name == "Connecting");
                conn.gameObject.SetActive(true);
                NetSession.Say("error.already_started", 10f);
                NetSession.BeginReturnToMenu();
                yield return null; yield return null;
                Assert.IsTrue(flow.ReturningShown);
                var texts = Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Where(x => x.isActiveAndEnabled).Select(x => x.text).ToList();
                CollectionAssert.Contains(texts, Loc.T("button.back_menu"), "el boton dice que vuelve al menu");
                CollectionAssert.DoesNotContain(texts, Loc.T("button.cancel"), "y ya no «Cancelar»");
                Assert.IsTrue(texts.Any(x => x.Contains(Loc.T("error.already_started")) && x.Contains(Loc.T("net.returning_menu"))), "dice el motivo del anfitrion: " + string.Join(" | ", texts));
                Assert.IsFalse(texts.Any(x => x.Contains(Loc.T("error.host_left"))), "y no que el anfitrion salio");
                for (float w = 0; w < 4f && Object.FindAnyObjectByType<FrontendMenu>() == null; w += Time.unscaledDeltaTime) yield return null;
                var menu = Object.FindAnyObjectByType<FrontendMenu>(); Assert.IsNotNull(menu);
                yield return null; yield return null;
                Assert.AreEqual("error.already_started", menu.ErrorShown, "el menu muestra el mismo motivo");
            }
            finally { NetSession.Say("", 0f); }
        }

        static System.Collections.Generic.List<string> ActiveTexts() =>
            Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Where(x => x.isActiveAndEnabled).Select(x => x.text).ToList();

        /// Sesion 25: unirse por IP a una direccion donde no hay partida dejaba «Conectando...» un minuto (los 60 intentos de
        /// UTP) y despues decia «El anfitrion salio». Ahora a los 15 s vuelve al menu diciendo que no se pudo conectar, con lo
        /// que hay que revisar.
        [UnityTest]
        public IEnumerator Joining_WhereNobodyAnswers_SaysItCouldNotConnect()
        {
            const ushort port = 7812; // nadie escucha: fuera del modo solo (7790-7799), de UiAudit (7807) y de Relay (7811)
            try
            {
                LogAssert.Expect(LogType.Error, new Regex("^Failed to connect to server")); // UTP al agotar los intentos, y ningun otro error
                NetSession.Mode = NetMode.Client; NetSession.Online = false; NetSession.Address = "127.0.0.1"; NetSession.Port = port;
                SceneManager.LoadScene("Bar_LastRound");
                float t0 = Time.realtimeSinceStartup, limit = NetSession.ConnectAttempts + 10f;
                while (!NetSession.ReturningToMenu && Time.realtimeSinceStartup - t0 < limit) yield return null;
                float waited = Time.realtimeSinceStartup - t0;
                Debug.Log($"[Sin anfitrion] volviendo al menu={NetSession.ReturningToMenu} a los {waited:0.0} s");
                Assert.IsTrue(NetSession.ReturningToMenu, $"a los {waited:0} s sigue «Conectando...»");
                Assert.Less(waited, NetSession.ConnectAttempts + 5f, "no un minuto");
                yield return null; yield return null;
                var texts = ActiveTexts();
                Assert.IsTrue(texts.Any(x => x.Contains(Loc.T("error.connect_failed")) && x.Contains(Loc.T("net.returning_menu"))), "dice que no se pudo conectar: " + string.Join(" | ", texts));
                Assert.IsFalse(texts.Any(x => x.Contains(Loc.T("error.host_left"))), "y no que el anfitrion salio");
                for (float w = 0; w < 4f && Object.FindAnyObjectByType<FrontendMenu>() == null; w += Time.unscaledDeltaTime) yield return null;
                var menu = Object.FindAnyObjectByType<FrontendMenu>(); Assert.IsNotNull(menu);
                yield return null; yield return null;
                Assert.AreEqual("error.connect_failed", menu.ErrorShown, "el menu muestra el mismo motivo");
                CollectionAssert.Contains(ActiveTexts(), Loc.T("error.connect_failed_detail"), "con lo que hay que revisar");
            }
            finally { NetSession.Say("", 0f); NetSession.Mode = NetMode.Solo; }
        }

        /// Sesion 25: si el puerto ya estaba en uso (otra partida abierta en la misma PC), el anfitrion pasaba a jugar solo sin
        /// decirlo y sus amigos no podian entrar. Ahora vuelve al menu con el motivo.
        [UnityTest]
        public IEnumerator Hosting_OnAPortInUse_SaysSoInsteadOfPlayingSolo()
        {
            const ushort port = 7813;
            var other = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { ExclusiveAddressUse = true };
            try
            {
                other.Bind(new IPEndPoint(IPAddress.Loopback, port)); // la otra partida
                // los errores que registran UTP y NGO en este caso, y ninguno mas
                LogAssert.Expect(LogType.Error, new Regex("^Failed to bind UDP socket because the address is already in use"));
                LogAssert.Expect(LogType.Error, new Regex("^Server failed to bind"));
                LogAssert.Expect(LogType.Error, new Regex("Host is shutting down due to network transport start failure"));
                NetSession.Mode = NetMode.Host; NetSession.Online = false; NetSession.ListenAddress = "127.0.0.1"; NetSession.Port = port;
                SceneManager.LoadScene("Bar_LastRound");
                FrontendMenu menu = null;
                for (float w = 0; w < 8f && (menu == null || menu.ErrorShown == ""); w += Time.unscaledDeltaTime)
                { menu = Object.FindAnyObjectByType<FrontendMenu>(); yield return null; }
                Assert.IsNotNull(menu, "vuelve al menu en lugar de jugar solo");
                Assert.AreEqual("error.host_port", menu.ErrorShown);
                CollectionAssert.Contains(ActiveTexts(), Loc.T("error.host_port_detail"), "con lo que puede hacer");
                Assert.AreEqual(NetMode.Solo, NetSession.Mode);
            }
            finally { other.Close(); NetSession.Say("", 0f); NetSession.Mode = NetMode.Solo; }
        }

        /// Sesion 25: con texto grande, en la sala el subtitulo del modo se partia en cualquier palabra y la segunda linea
        /// («sacarlo.») quedaba sobre el borde de la lista de jugadores; y la fila de cada jugador («Jugador 1 (VOS) — Anfitrión»)
        /// se partia. Ni el modo ni la lista se parten por donde caiga, ninguno se achica mas del 15 % (achicarlos hasta que
        /// entraran dejaba el texto grande casi del tamaño normal) y el modo termina antes que la lista.
        [UnityTest]
        public IEnumerator Lobby_ModeLineAndCrewRows_DoNotWrap()
        {
            NetSession.Mode = NetMode.Host; NetSession.Port = 7795; NetSession.ListenAddress = "127.0.0.1";
            float ts0 = Ui.TextScale, gs0 = GameSettings.TextScale; string l0 = Loc.Language;
            try
            {
                yield return LoadGame("Bar_LastRound");
                Assert.IsTrue(RoundDirector.Instance.InLobby, "en red la ronda empieza en la sala");
                foreach (var (lang, ts) in new[] { ("es_UY", 1f), ("en", 1f), ("es_UY", 1.5f), ("en", 1.5f) })
                {
                    Loc.SetLanguage(lang); Ui.TextScale = ts; GameSettings.TextScale = ts;
                    for (int f = 0; f < 4; f++) yield return null;
                    var root = GameObject.Find("Lobby"); Assert.IsNotNull(root, $"{lang} {ts}: sala visible");
                    // medidas en unidades del lienzo
                    var scaler = root.GetComponentInParent<Canvas>().rootCanvas.GetComponent<CanvasScaler>();
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 1f;
                    yield return null; yield return null; Canvas.ForceUpdateCanvases();
                    var mode = root.transform.Find("Mode").GetComponent<Text>(); var members = root.transform.Find("Crew/Members").GetComponent<Text>();
                    int modeFull = Mathf.RoundToInt((Ui.FontHud + 2) * ts), bodyFull = Mathf.RoundToInt(Ui.FontBody * ts);
                    Assert.AreEqual(mode.text.Split('\n').Length, mode.cachedTextGenerator.lineCount, $"{lang} {ts}: «{mode.text}» solo se corta entre variante y consigna");
                    Assert.LessOrEqual(mode.cachedTextGenerator.lineCount, 2, $"{lang} {ts}: modo en una o dos lineas");
                    Assert.GreaterOrEqual(mode.cachedTextGenerator.fontSizeUsedForBestFit, Mathf.CeilToInt(modeFull * LobbyView.MinShare), $"{lang} {ts}: el modo no se achica mas del 15 % ({mode.cachedTextGenerator.fontSizeUsedForBestFit} de {modeFull})");
                    var crewRt = (RectTransform)root.transform.Find("Crew");
                    float modeBottom = -mode.rectTransform.offsetMax.y + mode.preferredHeight, crewTop = -crewRt.anchoredPosition.y;
                    Assert.LessOrEqual(modeBottom, crewTop - 2f, $"{lang} {ts}: el modo termina antes que la lista");
                    int players = PlayerMotor.All.Count(p => p);
                    Assert.AreEqual(2 + 2 * players, members.cachedTextGenerator.lineCount, $"{lang} {ts}: cada jugador en dos lineas (nombre; rol y estado): «{members.text}»");
                    Assert.GreaterOrEqual(members.fontSize, Mathf.CeilToInt(bodyFull * LobbyView.MinShare), $"{lang} {ts}: la lista no se achica mas del 15 % ({members.fontSize} de {bodyFull})");
                    Assert.IsTrue(ts > 1.01f || members.fontSize == bodyFull, $"{lang} {ts}: al 100 % la lista no se achica ({members.fontSize})");
                }
            }
            finally
            {
                Ui.TextScale = ts0; GameSettings.TextScale = gs0; Loc.SetLanguage(l0);
                NetSession.Mode = NetMode.Solo; NetSession.Port = 7777; NetSession.ListenAddress = "0.0.0.0";
            }
        }

        static Rect WorldRect(Transform t) { var c = new Vector3[4]; ((RectTransform)t).GetWorldCorners(c); return new Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y); }

        /// Sesion 25: la columna derecha de la sala, con el codigo de sala a la vista (partida por internet). Antes el rotulo del
        /// codigo empezaba 16 unidades por debajo del borde superior del boton de desafio y lo tapaba, y el desafio iba entero
        /// dentro del boton («Desafío: Ronda estándar ▸») partido en dos lineas chicas.
        [UnityTest]
        public IEnumerator Lobby_RightColumn_StacksWithoutOverlap_EvenWithTheRoomCode()
        {
            NetSession.Mode = NetMode.Host; NetSession.Port = 7794; NetSession.ListenAddress = "127.0.0.1";
            float ts0 = Ui.TextScale, gs0 = GameSettings.TextScale;
            try
            {
                yield return LoadGame("Bar_LastRound");
                Assert.IsTrue(RoundDirector.Instance.InLobby, "en red la ronda empieza en la sala");
                NetSession.Online = true; NetSession.JoinCode = "K7M2QX"; // solo para mostrar el codigo: la sesion sigue en loopback
                foreach (var (lang, ts) in new[] { ("es_UY", 1f), ("en", 1f), ("es_UY", 1.5f), ("en", 1.5f) })
                {
                    Loc.SetLanguage(lang); Ui.TextScale = ts; GameSettings.TextScale = ts;
                    for (int f = 0; f < 4; f++) yield return null;
                    Canvas.ForceUpdateCanvases();
                    var root = GameObject.Find("Lobby"); Assert.IsNotNull(root, $"{lang} {ts}: sala visible");
                    Rect box = WorldRect(root.transform);
                    var names = new[] { "DiffBtn", "ChallengeBtn", "CodeLabel", "Code", "Copy", "Leave" };
                    var rects = names.Select(n =>
                    {
                        var t = root.transform.Find(n); Assert.IsNotNull(t, n); Assert.IsTrue(t.gameObject.activeInHierarchy, $"{lang} {ts}: {n} visible");
                        return WorldRect(t);
                    }).ToArray();
                    for (int i = 0; i < rects.Length; i++)
                    {
                        Assert.IsTrue(box.Contains(rects[i].min) && box.Contains(rects[i].max), $"{lang} {ts}: {names[i]} dentro de la sala");
                        for (int j = i + 1; j < rects.Length; j++)
                            Assert.IsFalse(rects[i].Overlaps(rects[j]), $"{lang} {ts}: {names[i]} {rects[i]} pisa a {names[j]} {rects[j]}");
                    }
                    var ch = root.transform.Find("ChallengeBtn").GetComponentInChildren<Text>();
                    Assert.AreEqual(1, ch.cachedTextGenerator.lineCount, $"{lang} {ts}: «{ch.text}» en una linea");
                    Assert.LessOrEqual(ch.preferredWidth, ch.rectTransform.rect.width, $"{lang} {ts}: «{ch.text}» entra en su boton");
                    foreach (var (header, button, key) in new[] { ("Difficulty", "DiffBtn", "lobby.difficulty"), ("ChallengeLabel", "ChallengeBtn", "challenge.title") })
                    {
                        var h = root.transform.Find(header); Assert.IsNotNull(h, $"{lang} {ts}: rotulo {header}");
                        Assert.AreEqual(Loc.T(key).ToUpperInvariant(), h.GetComponent<Text>().text);
                        Rect hr = WorldRect(h), br = WorldRect(root.transform.Find(button));
                        Assert.IsFalse(hr.Overlaps(br), $"{lang} {ts}: el rotulo {header} no pisa su boton");
                        Assert.GreaterOrEqual(hr.yMin, br.yMax, $"{lang} {ts}: {header} va arriba de {button}");
                    }
                }
            }
            finally
            {
                NetSession.Online = false; NetSession.JoinCode = ""; Ui.TextScale = ts0; GameSettings.TextScale = gs0;
                NetSession.Mode = NetMode.Solo; NetSession.Port = 7777; NetSession.ListenAddress = "0.0.0.0";
            }
        }

        [UnityTest]
        public IEnumerator Lobby_HostStartsOnlyWhenReady_AndRetryReturnsToLobby()
        {
            NetSession.Mode = NetMode.Host; NetSession.Port = 7795; NetSession.ListenAddress = "127.0.0.1";
            try
            {
                yield return LoadGame("Bar_LastRound");
                var round = RoundDirector.Instance; var flow = GameFlowUI.Instance;
                Assert.IsTrue(round.InLobby, "en red la ronda empieza en la sala");
                Assert.IsTrue(GameFlowUI.BlockingInput, "en la sala no se controla al personaje");
                float t0 = round.Elapsed; yield return new WaitForSeconds(0.6f);
                Assert.AreEqual(t0, round.Elapsed, 0.01f, "el reloj no corre en la sala");
                Assert.IsTrue(flow.LobbyVisible);
                Assert.IsFalse(round.StartFromLobby(), "sin confirmar no se puede iniciar");
                PlayerControls.Local.SetReady(true); yield return null;
                Assert.IsTrue(round.StartFromLobby());
                yield return null;
                Assert.IsFalse(round.InLobby); Assert.IsFalse(flow.LobbyVisible);
                // reintento en red: vuelve a la sala con la confirmacion limpia
                round.BackToLobby(); yield return null;
                Assert.IsTrue(round.InLobby);
                Assert.IsFalse(PlayerControls.Local.Ready, "la confirmacion se limpia al volver a la sala");
            }
            finally { NetSession.Mode = NetMode.Solo; NetSession.Port = 7777; NetSession.ListenAddress = "0.0.0.0"; }
        }
    }
}
