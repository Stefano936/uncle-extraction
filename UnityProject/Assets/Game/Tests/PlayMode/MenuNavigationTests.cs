using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace UncleExtraction.Tests
{
    /// Menu con mando virtual (Input System) y dialogos de error. Comprueba navegacion y salidas; no la comodidad.
    [Timeout(90000)]
    public class MenuNavigationTests
    {
        Gamepad pad;
        [SetUp] public void AddPad() { pad = InputSystem.AddDevice<Gamepad>(); NetSession.StatusUntil = 0f; }
        [TearDown] public void RemovePad() { if (pad != null) InputSystem.RemoveDevice(pad); NetSession.StatusUntil = 0f; }

        IEnumerator Tap(GamepadButton b)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(b)); yield return null; yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState()); yield return null; yield return null;
        }

        static string Selected() { var s = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null; return s ? s.name : "(nada)"; }

        IEnumerator OpenMenu()
        {
            SceneManager.LoadScene("Frontend");
            yield return null; yield return null; yield return null;
        }

        static readonly Color KeycapFace = new Color(243f / 255f, 231f / 255f, 207f / 255f); // centro de Art/UI/Sprites/keycap.png
        /// Contraste WCAG entre dos colores opacos (1 a 21).
        static float Contrast(Color x, Color y)
        {
            static float Lum(Color c) { float L(float v) => v <= 0.03928f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f); return 0.2126f * L(c.r) + 0.7152f * L(c.g) + 0.0722f * L(c.b); }
            float a = Lum(x), b = Lum(y); return (Mathf.Max(a, b) + 0.05f) / (Mathf.Min(a, b) + 0.05f);
        }

        /// Sesion 25: «Como jugar» mostraba los controles en una linea gris que cortaba «Mantené / para agarrar». Ahora es un
        /// panel con una fila por accion: cada tecla en su tecla clara, legible, dentro del panel y sin pisar la accion.
        [UnityTest]
        public IEnumerator HowTo_ListsEachControlWithItsKeys()
        {
            yield return OpenMenu();
            var menu = Object.FindAnyObjectByType<FrontendMenu>();
            float s0 = Ui.TextScale, g0 = GameSettings.TextScale; string l0 = Loc.Language;
            // lienzo del ancho de 4:3 (1663 unidades con la referencia 1920x1080 y mezcla 0,5): el caso justo de ancho; la
            // pantalla de las pruebas es mas ancha y ahi el panel siempre tiene lugar
            var scaler = Object.FindObjectsByType<CanvasScaler>(FindObjectsSortMode.None).Single(c => c.name == "Menu");
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = Screen.width / 1663f;
            yield return null; yield return null;
            Debug.Log($"[HowTo] pantalla {Screen.width}x{Screen.height}, lienzo {((RectTransform)scaler.transform).rect.width:0}");
            try
            {
                // al 150 % y en español («Clic izq.» / «Clic der.») las teclas se ensanchan: es donde la columna de acciones
                // quedaba encima de «Clic der.»
                foreach (string lang in new[] { "es_UY", "en" })
                    foreach (float scale in new[] { 1f, 1.5f })
                    {
                        Loc.SetLanguage(lang); Ui.TextScale = scale; GameSettings.TextScale = scale;
                        menu.Show(FrontendMenu.Page.HowTo); yield return null; yield return null;
                        CheckControls($"{lang} {scale}");
                    }
            }
            finally { Ui.TextScale = s0; GameSettings.TextScale = g0; Loc.SetLanguage(l0); }
        }

        static void CheckControls(string scale)
        {
            var panel = GameObject.Find("Controls"); Assert.IsNotNull(panel, "panel de controles");
            var box = (RectTransform)panel.transform;
            var actions = box.Cast<Transform>().Where(t => t.name == "Action").Select(t => (RectTransform)t).ToList();
            var keys = box.Cast<Transform>().Where(t => t.name == "Key").Select(t => (RectTransform)t).ToList();
            Assert.AreEqual(6, actions.Count, "mover, agarrar, soltar, esfuerzo, interactuar, marcar");
            Assert.AreEqual(8, keys.Count, "mover y agarrar llevan dos teclas cada una");
            Assert.AreEqual(Loc.T("action.ReleaseAll"), actions[2].GetComponentInChildren<Text>().text);
            static Rect Local(RectTransform r) => new Rect((Vector2)r.localPosition + r.rect.position, r.rect.size);
            Debug.Log($"[HowTo] texto {scale}: panel {box.rect.width:0}, teclas hasta {keys.Max(k => Local(k).xMax - box.rect.xMin):0}, acciones desde {actions.Min(a => Local(a).xMin - box.rect.xMin):0}; "
                      + string.Join(", ", keys.Select(k => $"{k.GetComponentInChildren<Text>().text}={k.rect.width:0} ({k.GetComponentInChildren<Text>().font.name} {k.GetComponentInChildren<Text>().fontSize})")));
            foreach (var k in keys)
            {
                var kr = Local(k); var t = k.GetComponentInChildren<Text>(); var img = k.GetComponent<Image>();
                Assert.IsNotEmpty(t.text);
                Assert.IsTrue(box.rect.Contains(kr.min) && box.rect.Contains(kr.max), $"la tecla «{t.text}» {kr} queda dentro del panel {box.rect}");
                foreach (var a in actions)
                {
                    var ar = Local(a);
                    Assert.IsFalse(kr.Overlaps(ar), $"texto {scale}: la tecla «{t.text}» {kr} no pisa la accion {ar}");
                    // en su fila, la accion empieza despues de la tecla con aire (el diseño deja 20)
                    if (kr.yMin < ar.yMax && kr.yMax > ar.yMin)
                        Assert.GreaterOrEqual(ar.xMin - kr.xMax, 8f, $"texto {scale}: entre «{t.text}» y su accion queda aire");
                }
                Assert.LessOrEqual(t.preferredWidth, k.rect.width, $"el nombre «{t.text}» entra en su tecla");
                Assert.GreaterOrEqual(Contrast(img.sprite ? KeycapFace * img.color : img.color, t.color), 4.5f, $"«{t.text}» se lee sobre su tecla");
            }
            // a la derecha de las tarjetas (debajo achicaba toda la pagina) y dentro de la pantalla
            static Rect World(RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y); }
            var pr = World(box);
            foreach (var key in new[] { "tutorial.grab", "tutorial.watch", "tutorial.move" })
            {
                var card = World((RectTransform)GameObject.Find(key).transform);
                Assert.Greater(pr.xMin, card.xMax, $"el panel queda a la derecha de la tarjeta {key}");
            }
            var screen = World((RectTransform)box.GetComponentInParent<Canvas>().transform);
            Assert.LessOrEqual(pr.xMax, screen.xMax + 0.5f, $"el panel {pr} entra en la pantalla {screen}");
        }

        /// Sesion 25: los campos de texto (IP, puerto, codigo de sala, nombre) escribian en crema sobre la tecla clara del kit,
        /// cuya cara es del mismo crema: el texto no se veia. Cada campo de cada pagina contrasta al menos 4,5:1 con su fondo.
        /// Sesion 25: la columna de botones de cada pagina del menu, en una linea y con un solo tamaño. Los botones median 560 fijos
        /// en una pagina que crece con el texto: al 150 % «CREAR PARTIDA EN LA RED LOCAL» se partia en dos lineas chicas y
        /// «CREAR SALA POR INTERNET» salia mas chico que «UNIRSE CON CÓDIGO».
        [UnityTest]
        public IEnumerator MenuColumns_ReadOnOneLine_AtOneSize()
        {
            yield return OpenMenu();
            var menu = Object.FindAnyObjectByType<FrontendMenu>(); Assert.IsNotNull(menu);
            var scaler = GameObject.Find("Menu").GetComponent<CanvasScaler>();
            var mode0 = scaler.uiScaleMode; float factor0 = scaler.scaleFactor, ts0 = Ui.TextScale, gs0 = GameSettings.TextScale; string l0 = Loc.Language;
            // medidas en unidades del lienzo: con la pantalla chica de las pruebas el redondeo en pixeles taparia diferencias
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 1f;
            try
            {
                foreach (var (lang, ts) in new[] { ("es_UY", 1f), ("en", 1f), ("es_UY", 1.5f), ("en", 1.5f) })
                    foreach (var page in new[] { FrontendMenu.Page.Main, FrontendMenu.Page.Solo, FrontendMenu.Page.Friends, FrontendMenu.Page.Lan })
                    {
                        Loc.SetLanguage(lang); Ui.TextScale = ts; GameSettings.TextScale = ts;
                        menu.Show(page); yield return null; yield return null;
                        Canvas.ForceUpdateCanvases();
                        var root = GameObject.Find("Page"); Assert.IsNotNull(root, $"{lang} {ts} {page}: pagina");
                        var labels = root.GetComponentsInChildren<Button>().Where(b => b.transform.parent == root.transform)
                            .Select(b => b.transform.Find("Text").GetComponent<Text>()).ToArray();
                        Assert.GreaterOrEqual(labels.Length, 2, $"{lang} {ts} {page}: botones");
                        string sizes = string.Join(", ", labels.Select(l => $"{l.text}={l.cachedTextGenerator.fontSizeUsedForBestFit}"));
                        foreach (var l in labels) Assert.AreEqual(1, l.cachedTextGenerator.lineCount, $"{lang} {ts} {page}: «{l.text}» en una linea");
                        int min = labels.Min(l => l.cachedTextGenerator.fontSizeUsedForBestFit), max = labels.Max(l => l.cachedTextGenerator.fontSizeUsedForBestFit);
                        Assert.LessOrEqual(max - min, 1, $"{lang} {ts} {page}: un solo tamaño en la columna ({sizes})");
                    }
            }
            finally
            {
                scaler.uiScaleMode = mode0; scaler.scaleFactor = factor0;
                Ui.TextScale = ts0; GameSettings.TextScale = gs0; Loc.SetLanguage(l0);
                menu.Show(FrontendMenu.Page.Main);
            }
        }

        /// Sesion 25: la lista de teclas de Opciones con un solo tamaño de letra, en una linea. Al 150 % el ajuste automatico
        /// achicaba solo las filas largas («Agarrar izquierda: [Clic izq.]») y la lista quedaba con varios tamaños.
        [UnityTest]
        public IEnumerator Options_KeyList_SharesOneTextSize()
        {
            yield return OpenMenu();
            var menu = Object.FindAnyObjectByType<FrontendMenu>(); Assert.IsNotNull(menu);
            var scaler = GameObject.Find("Menu").GetComponent<CanvasScaler>();
            var mode0 = scaler.uiScaleMode; float factor0 = scaler.scaleFactor, ts0 = Ui.TextScale, gs0 = GameSettings.TextScale; string l0 = Loc.Language;
            // medidas en unidades del lienzo: con la pantalla chica de las pruebas el redondeo en pixeles taparia diferencias
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 1f;
            try
            {
                foreach (var (lang, ts) in new[] { ("es_UY", 1f), ("en", 1f), ("es_UY", 1.5f), ("en", 1.5f) })
                {
                    Loc.SetLanguage(lang); Ui.TextScale = ts; GameSettings.TextScale = ts;
                    menu.Show(FrontendMenu.Page.Main); yield return null;
                    menu.Show(FrontendMenu.Page.Options); yield return null; yield return null;
                    Canvas.ForceUpdateCanvases();
                    var rows = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b => b.name.StartsWith("Bind_") && b.gameObject.activeInHierarchy)
                        .Select(b => b.transform.Find("Text").GetComponent<Text>()).ToArray();
                    Assert.AreEqual(InputBindings.RemappableIds.Count(), rows.Length, $"{lang} {ts}: una fila por accion");
                    string sizes = string.Join(", ", rows.Select(r => $"{r.text}={r.cachedTextGenerator.fontSizeUsedForBestFit}"));
                    foreach (var r in rows) Assert.AreEqual(1, r.cachedTextGenerator.lineCount, $"{lang} {ts}: «{r.text}» en una linea");
                    int min = rows.Min(r => r.cachedTextGenerator.fontSizeUsedForBestFit), max = rows.Max(r => r.cachedTextGenerator.fontSizeUsedForBestFit);
                    Assert.LessOrEqual(max - min, 1, $"{lang} {ts}: un solo tamaño en la lista ({sizes})");
                    Assert.GreaterOrEqual(min, Mathf.RoundToInt(Ui.FontButton * ts) * 2 / 3, $"{lang} {ts}: no baja de 2/3 ({sizes})");
                    Assert.LessOrEqual(max, Mathf.RoundToInt(Ui.FontButton * ts), $"{lang} {ts}: no pasa del tamaño de boton ({sizes})");
                }
            }
            finally
            {
                scaler.uiScaleMode = mode0; scaler.scaleFactor = factor0;
                Ui.TextScale = ts0; GameSettings.TextScale = gs0; Loc.SetLanguage(l0);
                menu.Show(FrontendMenu.Page.Main);
            }
        }

        [UnityTest]
        public IEnumerator TextFields_AreReadableOnTheirBackground()
        {
            yield return OpenMenu();
            var menu = Object.FindAnyObjectByType<FrontendMenu>(); Assert.IsNotNull(menu);
            var keycapFace = KeycapFace;
            int seen = 0;
            foreach (var page in new[] { FrontendMenu.Page.Friends, FrontendMenu.Page.Lan, FrontendMenu.Page.Options })
            {
                menu.Show(page); yield return null; yield return null;
                var fields = Object.FindObjectsByType<InputField>(FindObjectsSortMode.None).Where(f => f.gameObject.activeInHierarchy).ToList();
                Assert.IsNotEmpty(fields, $"{page}: tiene campos de texto");
                foreach (var f in fields)
                {
                    var box = (Image)f.targetGraphic;
                    Color bg = box.sprite ? keycapFace * box.color : box.color, ink = f.textComponent.color;
                    float ratio = Contrast(bg, ink);
                    Assert.GreaterOrEqual(ratio, 4.5f, $"{page}/{f.transform.parent.name}: texto {ink} sobre {bg} contrasta {ratio:0.0}:1");
                    seen++;
                }
            }
            Assert.GreaterOrEqual(seen, 4, "codigo, IP, puerto y nombre");
        }

        [UnityTest]
        public IEnumerator Gamepad_NavigatesPages_AndGoesBack()
        {
            yield return OpenMenu();
            var menu = Object.FindAnyObjectByType<FrontendMenu>(); Assert.IsNotNull(menu);
            Assert.AreEqual("button.play_solo", Selected(), "el primer boton queda seleccionado para el mando");
            yield return Tap(GamepadButton.DpadDown);
            Assert.AreEqual("button.play_friends", Selected(), "la cruceta mueve el foco");
            yield return Tap(GamepadButton.South);
            Assert.AreEqual(FrontendMenu.Page.Friends, menu.Current, "A/cruz acepta");
            Assert.AreEqual("lobby.difficulty", Selected(), "al cambiar de pagina el foco va al primer control");
            yield return Tap(GamepadButton.East);
            Assert.AreEqual(FrontendMenu.Page.Main, menu.Current, "B/circulo vuelve");
            // opciones: entrar y salir sin teclado
            menu.Show(FrontendMenu.Page.Options); yield return null; yield return null;
            Assert.AreNotEqual("(nada)", Selected(), "opciones tiene foco inicial para el mando");
        }

        [UnityTest]
        public IEnumerator Gamepad_EntersRelayCode_AndCancelsWithoutLeavingFriends()
        {
            yield return OpenMenu();
            var menu = Object.FindAnyObjectByType<FrontendMenu>();
            menu.Show(FrontendMenu.Page.Friends);
            for (int i = 0; i < 3; i++) yield return Tap(GamepadButton.DpadDown);
            Assert.AreEqual("menu.edit_code", Selected());
            yield return Tap(GamepadButton.South);
            Assert.AreEqual("CodeKey_A", Selected());

            EventSystem.current.SetSelectedGameObject(GameObject.Find("menu.code_confirm"));
            yield return Tap(GamepadButton.South);
            Assert.AreEqual(Loc.T("error.invalid"), GameObject.Find("CodeKeyboard/Message/Error").GetComponent<Text>().text);
            Assert.AreEqual("", menu.ErrorShown);

            EventSystem.current.SetSelectedGameObject(GameObject.Find("CodeKey_A"));
            for (int i = 0; i < 6; i++) yield return Tap(GamepadButton.South);
            EventSystem.current.SetSelectedGameObject(GameObject.Find("menu.code_confirm"));
            yield return Tap(GamepadButton.South);
            Assert.AreEqual("button.join", Selected());
            var input = GameObject.Find("Code/Box").GetComponent<InputField>();
            Assert.AreEqual("AAAAAA", input.text);

            EventSystem.current.SetSelectedGameObject(GameObject.Find("menu.edit_code"));
            yield return Tap(GamepadButton.South);
            EventSystem.current.SetSelectedGameObject(GameObject.Find("menu.code_delete"));
            yield return Tap(GamepadButton.South);
            yield return Tap(GamepadButton.East);
            Assert.AreEqual(FrontendMenu.Page.Friends, menu.Current);
            Assert.AreEqual("menu.edit_code", Selected());
            Assert.AreEqual("AAAAAA", input.text);
        }

        [UnityTest]
        public IEnumerator Gamepad_TogglesCaptureView_AndRestoresResultsFocus()
        {
            yield return OpenMenu();
            var menu = Object.FindAnyObjectByType<FrontendMenu>();
            menu.Show(FrontendMenu.Page.Solo);
            GameObject.Find("button.start").GetComponent<Button>().onClick.Invoke();
            for (float t = 0; t < 5f && PlayerControls.Local == null; t += Time.unscaledDeltaTime) yield return null;
            Assert.IsNotNull(PlayerControls.Local);
            var round = Object.FindAnyObjectByType<RoundDirector>();
            var flow = Object.FindAnyObjectByType<GameFlowUI>();
            yield return TimeOutAndWaitForResults(round, flow);
            EventSystem.current.SetSelectedGameObject(GameObject.Find("Snapshot"));
            foreach (var dismiss in new[] { GamepadButton.East, GamepadButton.South })
            {
                yield return Tap(GamepadButton.South);
                Assert.IsTrue(flow.CleanViewOn);
                Assert.AreEqual("(nada)", Selected());
                yield return Tap(dismiss);
                Assert.IsFalse(flow.CleanViewOn);
                Assert.AreEqual("Snapshot", Selected());
            }
            NetSession.LeaveToMenu();
            for (float t = 0; t < 5f && SceneManager.GetActiveScene().name != "Frontend"; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual("Frontend", SceneManager.GetActiveScene().name);
        }

        /// Sesion 25: adelanta el reloj de la ronda y espera el parte en dos tramos, cada uno con su margen: que la ronda termine
        /// por tiempo y despues que aparezca el parte (0,4 s reales mas tarde). Con un solo tramo de 3 s, los cuadros lentos
        /// despues de cargar la escena se comian el margen: una vez se agoto con el TIMEOUT ya registrado y el parte por salir.
        static IEnumerator TimeOutAndWaitForResults(RoundDirector round, GameFlowUI flow)
        {
            typeof(RoundDirector).GetField("elapsed", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(round, round.TimeLimit - 0.2f);
            float t0 = Time.realtimeSinceStartup;
            for (float t = 0; t < 5f && round.State == RoundState.Running; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual(RoundState.Timeout, round.State, "la ronda termina por tiempo");
            float t1 = Time.realtimeSinceStartup;
            for (float t = 0; t < 3f && !flow.ResultsVisible; t += Time.unscaledDeltaTime) yield return null;
            Debug.Log($"[Test] fin por tiempo a {t1 - t0:0.00} s; parte {Time.realtimeSinceStartup - t1:0.00} s despues");
            Assert.IsTrue(flow.ResultsVisible, "el parte aparece despues del fin por tiempo");
        }

        static Rect ScreenRect(Transform t)
        {
            var c = new Vector3[4]; ((RectTransform)t).GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
        }

        /// Sesion 22 (vista en las capturas de UE-13): al 100 % «Vista para captura» pisaba la esquina de «Volver al menu», y en
        /// espanol el parte cortaba la linea entre «Caidas» y su numero.
        [UnityTest]
        public IEnumerator Results_ButtonsDoNotOverlap_AndNumbersStayWithTheirLabels()
        {
            string l0 = Loc.Language;
            Loc.SetLanguage("es_UY");
            try
            {
                yield return OpenMenu();
                var menu = Object.FindAnyObjectByType<FrontendMenu>();
                menu.Show(FrontendMenu.Page.Solo);
                GameObject.Find("button.start").GetComponent<Button>().onClick.Invoke();
                for (float t = 0; t < 5f && PlayerControls.Local == null; t += Time.unscaledDeltaTime) yield return null;
                Assert.IsNotNull(PlayerControls.Local);
                var round = Object.FindAnyObjectByType<RoundDirector>();
                var flow = Object.FindAnyObjectByType<GameFlowUI>();
                yield return TimeOutAndWaitForResults(round, flow);
                yield return null; yield return null; Canvas.ForceUpdateCanvases();

                var panel = GameObject.Find("Results"); Assert.IsNotNull(panel, "panel del parte");
                Rect box = ScreenRect(panel.transform);
                var names = new[] { "Retry", "Menu", "Snapshot" };
                var rects = names.Select(n => { var t = panel.transform.Find(n); Assert.IsNotNull(t, n); return ScreenRect(t); }).ToArray();
                for (int i = 0; i < rects.Length; i++)
                {
                    Assert.IsTrue(box.Contains(rects[i].min) && box.Contains(rects[i].max), $"{names[i]} queda dentro del panel ({rects[i]} en {box})");
                    for (int j = i + 1; j < rects.Length; j++)
                        Assert.IsFalse(rects[i].Overlaps(rects[j]), $"{names[i]} {rects[i]} pisa a {names[j]} {rects[j]}");
                }

                var stats = panel.transform.Find("Stats").GetComponent<Text>();
                var gen = stats.cachedTextGenerator; Assert.Greater(gen.lineCount, 1, "el parte tiene varias lineas");
                for (int i = 0; i < gen.lineCount; i++)
                {
                    int a = gen.lines[i].startCharIdx, b = i + 1 < gen.lineCount ? gen.lines[i + 1].startCharIdx : stats.text.Length;
                    string line = System.Text.RegularExpressions.Regex.Replace(stats.text.Substring(a, Mathf.Max(0, Mathf.Min(b, stats.text.Length) - a)), "<[^>]+>", "").Trim();
                    Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(line, @"^[\d:]+$"), $"la linea {i} es solo un numero, separado de su etiqueta: '{line}' en:\n{stats.text}");
                }
                Assert.IsTrue(stats.text.Contains("Caídas "), "el numero va pegado a «Caídas» con un espacio que no corta");

                // sesion 25: el boton de captura en una sola linea, entero dentro del boton y del panel, en los dos idiomas y tras
                // cambiar el tamaño de texto con el parte a la vista, que rehace el panel. Antes partia «VISTA PARA / CAPTURA» en dos
                // lineas chicas; el primer arreglo no volvia a medir el boton nuevo si el idioma seguia igual y el texto se salia.
                float ts0 = Ui.TextScale, gs0 = GameSettings.TextScale;
                try
                {
                    foreach (var (lang, ts) in new[] { ("es_UY", 1f), ("es_UY", 1.5f), ("es_UY", 1f), ("en", 1f), ("en", 1.5f) })
                    {
                        Loc.SetLanguage(lang); Ui.TextScale = ts; GameSettings.TextScale = ts;
                        for (int f = 0; f < 4; f++) yield return null;
                        Canvas.ForceUpdateCanvases();
                        panel = GameObject.Find("Results"); Assert.IsNotNull(panel, $"{lang} {ts}: panel del parte");
                        var snap = (RectTransform)panel.transform.Find("Snapshot"); var label = snap.GetComponentInChildren<Text>();
                        Assert.AreEqual(1, label.cachedTextGenerator.lineCount, $"{lang} {ts}: «{label.text}» en una linea");
                        Assert.LessOrEqual(label.preferredWidth, ((RectTransform)label.transform).rect.width, $"{lang} {ts}: «{label.text}» entra en el boton ({label.preferredWidth:0} en {((RectTransform)label.transform).rect.width:0})");
                        Rect sr = ScreenRect(snap), pr = ScreenRect(panel.transform), mr = ScreenRect(panel.transform.Find("Menu"));
                        Assert.IsTrue(pr.Contains(sr.min) && pr.Contains(sr.max), $"{lang} {ts}: el boton de captura queda dentro del panel ({sr} en {pr})");
                        Assert.IsFalse(sr.Overlaps(mr), $"{lang} {ts}: no pisa «Volver al menu»");
                    }
                }
                finally { Ui.TextScale = ts0; GameSettings.TextScale = gs0; }
            }
            finally { Loc.SetLanguage(l0); }
            NetSession.LeaveToMenu();
            for (float t = 0; t < 5f && SceneManager.GetActiveScene().name != "Frontend"; t += Time.unscaledDeltaTime) yield return null;
        }

        [UnityTest]
        public IEnumerator FriendsPage_OnlineAndLan_AreSeparate_AndBadCodeExplains()
        {
            yield return OpenMenu();
            var menu = Object.FindAnyObjectByType<FrontendMenu>();
            menu.Show(FrontendMenu.Page.Friends); yield return null;
            Assert.IsNotNull(GameObject.Find("menu.host_online"), "crear sala por internet");
            Assert.IsNotNull(GameObject.Find("button.join"), "unirse con codigo");
            Assert.IsNull(GameObject.Find("menu.host_lan"), "la red local va en su propia pagina");
            if (!RelayConnector.ProjectLinked)
                Assert.IsTrue(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t => t.text == Loc.T("menu.online_pending")), "sin vinculo, el menu lo dice antes de intentar");
            GameObject.Find("button.join").GetComponent<Button>().onClick.Invoke(); yield return null; yield return null;
            Assert.AreEqual("error.invalid", menu.ErrorShown, "codigo vacio: dialogo con motivo, sin cambiar de escena");
            Assert.AreEqual("Frontend", SceneManager.GetActiveScene().name);
            yield return Tap(GamepadButton.East);
            Assert.AreEqual("", menu.ErrorShown, "el dialogo se cierra con B");
            Assert.AreEqual(FrontendMenu.Page.Friends, menu.Current, "y se vuelve a donde estaba");
            menu.Show(FrontendMenu.Page.Lan); yield return null;
            Assert.IsNotNull(GameObject.Find("menu.host_lan")); Assert.IsNotNull(GameObject.Find("menu.join_lan"));
            yield return Tap(GamepadButton.East);
            Assert.AreEqual(FrontendMenu.Page.Friends, menu.Current, "desde la red local se vuelve a amigos");
        }

        [UnityTest]
        public IEnumerator HostLost_ShowsKitDialogWithDetail()
        {
            yield return OpenMenu();
            var menu = Object.FindAnyObjectByType<FrontendMenu>();
            NetSession.Say("error.host_left", 10f); yield return null; yield return null;
            Assert.AreEqual("error.host_left", menu.ErrorShown);
            var texts = Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Select(t => t.text).ToList();
            CollectionAssert.Contains(texts, Loc.T("error.host_left"));
            CollectionAssert.Contains(texts, Loc.T("error.host_left_detail"));
            Assert.AreEqual("Ok", Selected(), "el boton de salida tiene el foco");
            GameObject.Find("Ok").GetComponent<Button>().onClick.Invoke(); yield return null;
            Assert.AreEqual("", menu.ErrorShown);
        }
    }
}
