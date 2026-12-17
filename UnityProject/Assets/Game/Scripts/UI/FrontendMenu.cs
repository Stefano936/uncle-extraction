using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace UncleExtraction
{
    /// Menu principal con el kit de UI (UI_SPEC 3): jugar solo (dificultad y escenario), jugar con amigos (LAN directa por
    /// IP mientras Relay espera el vinculo de Unity Cloud), como jugar, opciones y salir. Con argumentos de prueba
    /// (-ueHost, -ueClient, -ueAutopilot) entra directo a la escena pedida.
    public class FrontendMenu : MonoBehaviour
    {
        public const string GameScene = "Bar_LastRound";   // escenario principal
        public const string LabScene = "PhysicsLab";       // laboratorio de diagnostico
        public const string LabArticulatedScene = "PhysicsLab_Articulated"; // laboratorio con el tio articulado (ragdoll reducido)
        public static string SelectedScene = GameScene;
        static bool argsForwarded;
        public enum Page { Main, Solo, Friends, Lan, HowTo, Options, Tour }
        /// Ancho de las tarjetas de «Como jugar»; el panel de controles va a su derecha.
        public const float CardWidth = 900f;
        /// Ancho de la columna de botones, notas y campos. Sesion 25: crece con el texto como la pagina (K(620)); con 560 fijos,
        /// al 150 % los rotulos largos se achicaban solos o se partian («CREAR PARTIDA EN LA RED / LOCAL»).
        public static float ColumnWidth => Ui.K(560);
        public Page Current { get; private set; } = Page.Main;
        Canvas canvas; RectTransform pageRoot; Text status; OptionsView options;
        RectTransform errorBox; Text errorTitle, errorDetail; string shownError = ""; float shownUntil;
        /// Error de red que se esta mostrando en el dialogo (clave), o "" si no hay.
        public string ErrorShown => errorBox && errorBox.gameObject.activeSelf ? shownError : "";
        InputField ipField, portField, codeField;
        RectTransform codeKeyboard;
        string codeDraft;
        Text codePreview, codeError;
        Button editCode, joinOnline;

        void Start()
        {
            GameSettings.Load();
            Debug.Log("[Menu] en el menu");
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            NetAuth.Frozen = false;
            var a = Environment.GetCommandLineArgs();
            if (!argsForwarded)
            {   // argumentos de prueba: entrar directo una sola vez por proceso (al volver al menu, quedarse en el menu)
                argsForwarded = true;
                string scene = GameScene;
#if UE_PLAYER_BUILD
                // build de jugadores (sesion 17): sin escenas ni autopiloto por argumento; solo entrar a una partida por IP o codigo
                foreach (var s in a) if (s == "-ueHost" || s == "-ueClient" || s == "-ueJoinCode") { SceneManager.LoadScene(scene); return; }
#else
                for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-ueScene") scene = a[i + 1];
                foreach (var s in a) if (s == "-ueHost" || s == "-ueClient" || s == "-ueJoinCode" || s == "-ueAutopilot") { SceneManager.LoadScene(scene); return; }
#endif
            }
            canvas = Ui.Canvas("Menu", 0);
            var skin = UiSkin.Load();
            var bg = Ui.Image(canvas.transform, "Background", skin ? skin.background : null, skin && skin.background ? Color.white : Ui.Ink, false);
            bg.preserveAspect = false;
            if (bg.sprite)
            {   // recortar en lugar de estirar: en 21:9, 16:10 o 4:3 el fondo cubre la pantalla sin deformar al tio (sesion 21)
                var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = bg.sprite.rect.width / bg.sprite.rect.height;
            }
            var shade = Ui.Image(canvas.transform, "Shade", ShadeSprite(), new Color(0.06f, 0.09f, 0.11f, 1f), false); // velo: oscuro detras de los botones, liviano sobre el tio
            var title = Ui.Label(canvas.transform, "Title", "UNCLE EXTRACTION", 112, Ui.Text, TextAnchor.UpperLeft, true);
            title.fontSize = title.resizeTextMaxSize = 112; title.resizeTextMinSize = 72; // logo: no crece con el tamaño de texto
            title.rectTransform.offsetMin = new Vector2(Ui.Margin, 0); title.rectTransform.offsetMax = new Vector2(-Ui.Margin, -Ui.Margin);
            // sesion 23: logo con eco ambar desplazado (estilo cartel de bar) y sombra profunda; el texto y su caja no cambian
            foreach (var fx in title.GetComponents<Shadow>()) Destroy(fx);
            var echo = title.gameObject.AddComponent<Shadow>(); echo.effectColor = new Color(Ui.Focus.r, Ui.Focus.g, Ui.Focus.b, 0.95f); echo.effectDistance = new Vector2(5f, -5f);
            var depth = title.gameObject.AddComponent<Shadow>(); depth.effectColor = new Color(0.02f, 0.03f, 0.04f, 0.85f); depth.effectDistance = new Vector2(10f, -10f);
            var tag = Ui.Label(canvas.transform, "Tagline", "", Ui.FontSection, Ui.Focus, TextAnchor.UpperLeft);
            var ver = Ui.Label(canvas.transform, "Version", $"v{GameVersion.Number} · protocolo {GameVersion.Protocol}", Ui.FontHud - 4, Ui.Muted, TextAnchor.LowerRight); // diagnostico (sesion 17)
            ver.rectTransform.offsetMin = new Vector2(0, 12); ver.rectTransform.offsetMax = new Vector2(-16, 0);
            tag.rectTransform.offsetMin = new Vector2(Ui.Margin + 6, 0); tag.rectTransform.offsetMax = new Vector2(-Ui.Margin, -Ui.Margin - 140);
            tag.gameObject.AddComponent<LocText>().key = "lobby.tagline";
            status = Ui.Label(canvas.transform, "Status", "", Ui.FontHud + 4, Ui.Danger, TextAnchor.LowerCenter);
            status.rectTransform.offsetMin = new Vector2(Ui.Margin, Ui.Margin); status.rectTransform.offsetMax = new Vector2(-Ui.Margin, 0);
            // dialogo de error (UI_SPEC 3/7: error.* con detalle y salida clara); la linea de estado queda para avisos breves
            errorBox = Ui.PanelBox("Error", canvas.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 360), true);
            errorTitle = Ui.Label(errorBox, "Title", "", Ui.FontSection + 4, Ui.Text, TextAnchor.UpperCenter, true); errorTitle.rectTransform.offsetMin = new Vector2(40, 0); errorTitle.rectTransform.offsetMax = new Vector2(-40, -34);
            errorDetail = Ui.Label(errorBox, "Detail", "", Ui.FontHud + 4, Ui.Text, TextAnchor.UpperCenter); errorDetail.rectTransform.offsetMin = new Vector2(40, 120); errorDetail.rectTransform.offsetMax = new Vector2(-40, -150);
            var ok = Ui.Button(errorBox, "Ok", "", new Vector2(0.5f, 0f), new Vector2(0, 34), new Vector2(420, Ui.ButtonH), CloseError);
            ok.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f); ok.gameObject.AddComponent<LocText>().key = "button.back";
            errorBox.gameObject.SetActive(false);
            Show(Page.Main);
        }

        static Sprite shadeSprite;
        /// Degradado horizontal del velo (sesion 21): alfa 0,7 a la izquierda (titulo y botones) a 0,15 a la derecha (el tio).
        static Sprite ShadeSprite()
        {
            if (shadeSprite) return shadeSprite;
            var tex = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int x = 0; x < 64; x++)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(14f, 44f, x));
                tex.SetPixel(x, 0, new Color(1f, 1f, 1f, Mathf.Lerp(0.7f, 0.15f, t)));
            }
            tex.Apply(false, false); // legible: la prueba del menu comprueba el degradado
            return shadeSprite = Sprite.Create(tex, new Rect(0, 0, 64, 1), new Vector2(0.5f, 0.5f));
        }

        void CloseError()
        {
            errorBox.gameObject.SetActive(false); NetSession.StatusUntil = 0f;
            Show(Current == Page.Options ? Page.Main : Current);
        }

        /// Clave base de un mensaje codificado ("error.full|x=y" -> "error.full").
        static string KeyOf(string coded) { int i = coded.IndexOf('|'); return i < 0 ? coded : coded.Substring(0, i); }

        Image backdrop; float backdropA;
        /// Sesion 24: con Opciones, un error o el teclado del codigo abiertos, el menu de fondo se oscurece y el titulo deja de
        /// competir con la ventana. El velo va justo debajo de la ventana activa (no del lienzo: el fondo del menu tambien es UI).
        void UpdateBackdrop()
        {
            Transform modal = codeKeyboard ? codeKeyboard : errorBox && errorBox.gameObject.activeSelf ? errorBox : options?.Root;
            if (!backdrop && modal) backdrop = Ui.Backdrop(canvas.transform);
            if (!backdrop) return;
            if (modal)
            {   // quitar el velo de su lugar corre a la ventana un puesto si el velo estaba antes que ella
                int m = modal.GetSiblingIndex(), b = backdrop.transform.GetSiblingIndex();
                if (b != m - 1) backdrop.transform.SetSiblingIndex(b < m ? m - 1 : m);
            }
            backdropA = Mathf.MoveTowards(backdropA, modal ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            if (backdrop.enabled != backdropA > 0f) backdrop.enabled = backdropA > 0f;
            backdrop.canvasRenderer.SetAlpha(backdropA);
        }

        void Update()
        {
            UpdateBackdrop();
            if (codeKeyboard)
            {
                if (LabInput.Pressed(Act.Pause) || GamepadBack()) CloseCodeKeyboard(editCode);
                return;
            }
            bool live = Time.unscaledTime < NetSession.StatusUntil && NetSession.StatusMessage != "";
            bool isError = live && KeyOf(NetSession.StatusMessage).StartsWith("error.");
            if (isError && errorBox && (NetSession.StatusMessage != shownError || NetSession.StatusUntil != shownUntil))
            {   // los errores (anfitrion perdido, sala llena, codigo invalido, servicio) se muestran en un dialogo hasta cerrarlo
                shownError = NetSession.StatusMessage; shownUntil = NetSession.StatusUntil;
                string key = KeyOf(shownError);
                errorTitle.text = Loc.Coded(shownError);
                errorDetail.text = Loc.Has(key + "_detail") ? Loc.T(key + "_detail") : Loc.T("error.retry_hint");
                errorBox.gameObject.SetActive(true); errorBox.SetAsLastSibling();
                EventSystem.current?.SetSelectedGameObject(errorBox.Find("Ok").gameObject);
            }
            if (status) status.text = live && !isError ? Loc.Coded(NetSession.StatusMessage) : "";
            if (errorBox && errorBox.gameObject.activeSelf)
            {
                if (LabInput.Pressed(Act.Pause) || GamepadBack()) CloseError();
                return;
            }
            if ((LabInput.Pressed(Act.Pause) || GamepadBack()) && Current != Page.Main && options == null && !InputBindings.Listening && !Typing())
                Show(Current == Page.Tour ? Page.Solo : Current == Page.Lan ? Page.Friends : Page.Main);
        }

        public void Show(Page p)
        {
            string previousCode = p == Page.Friends && Current == p && codeField ? codeField.text : "";
            if (codeKeyboard) CloseCodeKeyboard(editCode);
            Current = p;
            if (pageRoot)
            {
                pageRoot.gameObject.SetActive(false);
                Destroy(pageRoot.gameObject);
            }
            var openOptions = options; options = null; openOptions?.Close(); // sin volver a entrar en Show desde el cierre
            // con texto grande la pagina empieza mas arriba (debajo del lema) y llega mas abajo: ~720 de alto en vez de 600
            bool big = Ui.TextScale > 1.01f;
            pageRoot = Ui.Rect("Page", canvas.transform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(Ui.Margin, big ? -90 : -70), new Vector2(Ui.K(620), big ? -360 : -480));
            GameObject first = null;
            float y = 0;
            Button B(string key, Action a, float h = Ui.ButtonH)
            {
                var b = Ui.Button(pageRoot, key, "", new Vector2(0, 1), new Vector2(0, y), new Vector2(ColumnWidth, h), a);
                b.GetComponent<RectTransform>().pivot = new Vector2(0, 1);
                if (Loc.Has(key)) b.gameObject.AddComponent<LocText>().key = key;
                if (!first) first = b.gameObject;
                y -= h + 16; return b;
            }
            // Panel de controles: titulo y una fila por accion con sus teclas (tinta oscura sobre la tecla clara del kit) y la
            // accion alineada en una columna comun. Ancho de las teclas medido con el texto real (traducciones y remapeo).
            // Va arriba, en x desde el borde de la pagina, y no corre y: la altura de la pagina la ponen las tarjetas. El ancho es
            // lo que queda del lienzo a la derecha (4:3 es el caso justo); si no alcanza, la accion se achica con el ajuste del texto.
            void Controls((string[] keys, string action)[] rows, float x0)
            {
                float canvasW = ((RectTransform)canvas.transform).rect.width; if (canvasW < 100f) canvasW = 1920f;
                float rowH = Ui.K(40), pad = 16f, head = Ui.K(34), w = Mathf.Clamp(canvasW - 2f * Ui.Margin - x0, 420f, 640f + 160f * (Ui.TextScale - 1f));
                float h = pad + head + rows.Length * rowH + pad;
                var box = Ui.PanelBox("Controls", pageRoot, new Vector2(0, 1), new Vector2(x0, 0f), new Vector2(w, h)); box.pivot = new Vector2(0, 1);
                var title = Ui.Label(Ui.Rect("Title", box, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(30, -pad), new Vector2(-54, head)), "T",
                                     Loc.T("settings.controls"), Ui.FontHud, Ui.Focus, TextAnchor.MiddleLeft, true);
                var keycap = UiSkin.Load() ? UiSkin.Load().keycap : null;
                var chips = new System.Collections.Generic.List<(RectTransform rt, float width)>[rows.Length];
                float column = 0f;
                for (int i = 0; i < rows.Length; i++)
                {
                    chips[i] = new System.Collections.Generic.List<(RectTransform, float)>();
                    float top = pad + head + i * rowH, x = 30f;
                    for (int k = 0; k < rows[i].keys.Length; k++)
                    {
                        if (k > 0)
                        {
                            var or = Ui.Rect("Or", box, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -top), new Vector2(22, rowH));
                            Ui.Label(or, "T", "/", Ui.FontHud, Ui.Muted, TextAnchor.MiddleCenter); x += 22f;
                        }
                        var chip = Ui.Rect("Key", box, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -(top + 4f)), new Vector2(rowH, rowH - 8f));
                        var img = chip.gameObject.AddComponent<Image>(); img.sprite = keycap; img.type = Image.Type.Sliced; img.color = keycap ? Color.white : Ui.Panel; img.raycastTarget = false;
                        var kt = Ui.Label(chip, "T", rows[i].keys[k], Ui.FontHud, Ui.FieldInk(img), TextAnchor.MiddleCenter, true);
                        float cw = Mathf.Max(rowH - 8f, kt.preferredWidth + 22f); chip.sizeDelta = new Vector2(cw, rowH - 8f); x += cw;
                    }
                    column = Mathf.Max(column, x);
                }
                // la accion empieza en la misma columna para todas las filas, siempre despues de las teclas mas anchas (antes se
                // limitaba al 55 % del panel y en 4:3 al 150 % «Clic der.» tapaba la accion); si queda angosta, el texto se achica
                column += 20f;
                for (int i = 0; i < rows.Length; i++)
                {
                    float top = pad + head + i * rowH;
                    var at = Ui.Rect("Action", box, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(column, -top), new Vector2(w - column - 24f, rowH));
                    Ui.Label(at, "T", rows[i].action, Ui.FontHud + 2, Ui.Text, TextAnchor.MiddleLeft);
                }
            }
            Text Note(string text, float h = 70)
            {
                h = Ui.K(h);
                var rt = Ui.Rect("Note", pageRoot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(ColumnWidth, h));
                var t = Ui.Label(rt, "T", text, Ui.FontHud + 2, Ui.Muted, TextAnchor.UpperLeft); y -= h + 8; return t;
            }
            switch (p)
            {
                case Page.Main:
                    B("button.play_solo", () => Show(Page.Solo));
                    B("button.play_friends", () => Show(Page.Friends));
                    B("button.how_to", () => Show(Page.HowTo));
                    B("button.settings", () => Show(Page.Options));
                    B("button.quit", Application.Quit);
                    break;
                case Page.Tour:
                    Note(NightRun.T("SEIS NOCHES   /   Una estrella por salir, otra por los dos aros y otra por batir el tiempo indicado.",
                        "SIX NIGHTS   /   One star for escaping, one for both rings and one for beating the target time."), 88);
                    for (int i = 0; i < NightRun.Tour.Length; i++)
                    {
                        int index = i;
                        var night = B("Night_" + i, () => { SelectedScene = GameScene; Play(NetMode.Solo, night: index); }, 60);
                        night.interactable = NightRun.Open(i);
                        int best = NightRun.Best(i);
                        string score = best > 0 ? $"   {NightRun.Stars(i)}/3   " + NightRun.T("Récord ", "Best ") + NightRun.Clock(best) : "";
                        var stripe = Ui.Rect("Neon", night.transform, new Vector2(0, .22f), new Vector2(0, .78f),
                            new Vector2(0, .5f), new Vector2(13, 0), new Vector2(5, 0)).gameObject.AddComponent<Image>();
                        stripe.raycastTarget = false;
                        stripe.color = night.interactable ? NightRun.Tour[i].neon : Ui.Muted;
                        night.GetComponentInChildren<Text>().text = NightRun.Name(i) + "   /   " +
                            (night.interactable ? NightRun.Clock(NightRun.Tour[i].par) + score : NightRun.T("Bloqueada", "Locked"));
                    }
                    B("button.back", () => Show(Page.Solo));
                    break;
                case Page.Solo:
                case Page.Friends:
                case Page.Lan:
                    var diff = B("lobby.difficulty", null, 60);
                    diff.onClick.AddListener(() => { GameSettings.SoloDifficulty = (Difficulty)(((int)GameSettings.SoloDifficulty + 1) % 3); GameSettings.Save(); Relabel(diff); });
                    Relabel(diff);
                    var ch = B("challenge.title", null, 60); // desafio opcional: la ronda estandar es la entrada principal
                    ch.onClick.AddListener(() => { GameSettings.Challenge = (ChallengeMode)(((int)GameSettings.Challenge + 1) % Challenges.ModeCount); RelabelChallenge(ch); });
                    RelabelChallenge(ch);
                    if (p == Page.Solo)
                    {
                        B("button.start", () => { SelectedScene = GameScene; Play(NetMode.Solo); });
                        B("Tour", () => Show(Page.Tour)).GetComponentInChildren<Text>().text =
                            NightRun.T("Campaña   /   Seis noches", "Campaign   /   Six nights");
                        float labH = Ui.TextScale > 1.01f ? Ui.ButtonH : 56; // con texto grande, el alto de un boton comun
                        if (RoundDirector.DiagnosticKeys)
                        {   // laboratorios: herramientas de desarrollo (editor, build de desarrollo o -ueDebug), no del menu normal
                            B("menu.lab", () => { SelectedScene = LabScene; Play(NetMode.Solo); }, labH);
                            B("menu.lab_articulated", () => { SelectedScene = LabArticulatedScene; Play(NetMode.Solo); }, labH);
                        }
                    }
                    else if (p == Page.Friends)
                    {   // internet (Relay): sala con codigo; la red local por IP queda en su propia pagina
                        if (!RelayConnector.ProjectLinked) Note(Loc.T("menu.online_pending"), 64);
                        B("menu.host_online", () => { SelectedScene = GameScene; Play(NetMode.Host, true); });
                        editCode = B("menu.edit_code", OpenCodeKeyboard, 60);
                        codeField = Field("Code", Loc.T("lobby.code"), previousCode, ref y); codeField.characterLimit = 12;
                        joinOnline = B("button.join", () => Play(NetMode.Client, true));
                        B("menu.lan", () => Show(Page.Lan), 60);
                    }
                    else
                    {
                        portField = Field("Port", Loc.T("menu.port"), NetSession.Port.ToString(), ref y);
                        B("menu.host_lan", () => { SelectedScene = GameScene; Play(NetMode.Host); });
                        ipField = Field("Ip", Loc.T("menu.ip"), NetSession.Address, ref y);
                        B("menu.join_lan", () => Play(NetMode.Client));
                    }
                    B("button.back", () => Show(p == Page.Lan ? Page.Friends : Page.Main));
                    break;
                case Page.HowTo:
                    // sesion 25: los controles en filas, cada tecla en su tecla clara (antes una linea gris de 560 px que cortaba
                    // «Mantené / para agarrar» y mezclaba seis acciones separadas por puntos). Van a la derecha de las tarjetas:
                    // debajo no entraban sin achicar toda la pagina (600 px de alto al 100 %, 720 al 150 %)
                    Controls(new[]
                    {
                        (new[] { InputBindings.MoveDisplay(), Loc.T("howto.arrows") }, Loc.T("howto.move")),
                        (new[] { InputBindings.Display(Act.GrabLeft), InputBindings.Display(Act.GrabRight) }, Loc.T(GrabIntent.Toggle ? "hud.tap_grab" : "hud.hold_grab")),
                        (new[] { InputBindings.Display(Act.ReleaseAll) }, Loc.T("action.ReleaseAll")),
                        (new[] { InputBindings.Display(Act.Effort) }, Loc.T("hud.effort")),
                        (new[] { InputBindings.Display(Act.Interact) }, Loc.T("action.Interact")),
                        (new[] { InputBindings.Display(Act.Mark) }, Loc.T("howto.mark")),
                    }, CardWidth + 24f);
                    foreach (var (t, d) in new[] { ("tutorial.grab", "tutorial.grab_detail"), ("tutorial.watch", "tutorial.watch_detail"), ("tutorial.move", "tutorial.move_detail") })
                    {
                        var card = Ui.PanelBox(t, pageRoot, new Vector2(0, 1), new Vector2(0, y), new Vector2(CardWidth, 72 + 60 * Ui.TextScale)); card.pivot = new Vector2(0, 1);
                        var tt = Ui.Label(card, "T", Loc.T(t), Ui.FontSection, Ui.Focus, TextAnchor.UpperLeft, true); tt.rectTransform.offsetMin = new Vector2(24, 72 + 60 * Ui.TextScale - 12 - Ui.K(44)); tt.rectTransform.offsetMax = new Vector2(-24, -12);
                        var dd = Ui.Label(card, "D", Loc.T(d), Ui.FontHud + 2, Ui.Text, TextAnchor.UpperLeft); dd.rectTransform.offsetMin = new Vector2(24, 12); dd.rectTransform.offsetMax = new Vector2(-24, -(12 + Ui.K(44)));
                        // sesion 24: el texto va pegado a su titulo (antes quedaba abajo de la tarjeta, lejos) y una franja ambar a la
                        // izquierda une las tres tarjetas como pasos
                        var stripe = Ui.Image(card, "Stripe", null, Ui.Focus, false); stripe.rectTransform.anchorMax = new Vector2(0f, 1f); stripe.rectTransform.offsetMin = new Vector2(6, 10); stripe.rectTransform.offsetMax = new Vector2(10, -10);
                        tt.rectTransform.offsetMin += new Vector2(6, 0); dd.rectTransform.offsetMin += new Vector2(6, 0);
                        y -= 72 + 60 * Ui.TextScale + 10;
                    }
                    B("button.back", () => Show(Page.Main));
                    break;
                case Page.Options:
                    options = new OptionsView(canvas.transform, () => { if (options == null) return; options = null; Show(Page.Main); });
                    break;
            }
            // si el contenido no entra (21:9 con texto al 150 %), la pagina se reduce lo justo; el pivote arriba la mantiene en su lugar
            if (p != Page.Options) { Vector2 omin = pageRoot.offsetMin, omax = pageRoot.offsetMax; pageRoot.pivot = new Vector2(0f, 1f); pageRoot.offsetMin = omin; pageRoot.offsetMax = omax; pageRoot.gameObject.AddComponent<FitContent>().contentHeight = -y; }
            if (first) EventSystem.current?.SetSelectedGameObject(first);
        }

        void OpenCodeKeyboard()
        {
            codeDraft = codeField.text;
            pageRoot.gameObject.SetActive(false);
            codeKeyboard = Ui.PanelBox("CodeKeyboard", canvas.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780, 700));
            Ui.FitInCanvas(codeKeyboard);
            var top = new Vector2(0.5f, 1);
            var header = Ui.Rect("Preview", codeKeyboard, top, top, new Vector2(0.5f, 0.5f), new Vector2(0, -55), new Vector2(720, 64));
            codePreview = Ui.Label(header, "Draft", "", Ui.FontSection, Ui.Text, TextAnchor.MiddleCenter);
            codePreview.supportRichText = false;
            var message = Ui.Rect("Message", codeKeyboard, top, top, new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(720, 44));
            codeError = Ui.Label(message, "Error", "", Ui.FontHud, Ui.Danger, TextAnchor.MiddleCenter);
            RefreshCodePreview();

            const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            Button first = null;
            for (int i = 0; i < alphabet.Length; i++)
            {
                char letter = alphabet[i];
                var key = Ui.Button(codeKeyboard, "CodeKey_" + letter, letter.ToString(), top,
                    new Vector2((i % 6 - 2.5f) * 116, -170 - i / 6 * 72), new Vector2(102, 60), () =>
                    {
                        if (codeDraft.Length < codeField.characterLimit) codeDraft += letter;
                        RefreshCodePreview();
                    });
                if (i == 0) first = key;
            }
            ActionButton("menu.code_delete", -244, () =>
            {
                if (codeDraft.Length > 0) codeDraft = codeDraft.Substring(0, codeDraft.Length - 1);
                RefreshCodePreview();
            });
            ActionButton("menu.code_confirm", 0, ConfirmCode);
            ActionButton("button.cancel", 244, () => CloseCodeKeyboard(editCode));
            EventSystem.current?.SetSelectedGameObject(first.gameObject);

            void ActionButton(string key, float x, Action action)
            {
                var button = Ui.Button(codeKeyboard, key, "", top, new Vector2(x, -618), new Vector2(228, 64), action);
                button.gameObject.AddComponent<LocText>().key = key;
            }
        }

        void RefreshCodePreview()
        {
            codePreview.text = Loc.T("lobby.code") + "  " + codeDraft;
            codeError.text = "";
        }

        void ConfirmCode()
        {
            string code = RelayConnector.NormalizeCode(codeDraft);
            if (code == "")
            {
                codeError.text = Loc.T("error.invalid");
                return;
            }
            codeField.text = code;
            CloseCodeKeyboard(joinOnline);
        }

        void CloseCodeKeyboard(Button focus)
        {
            codeKeyboard.gameObject.SetActive(false);
            Destroy(codeKeyboard.gameObject);
            codeKeyboard = null;
            pageRoot.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(focus.gameObject);
        }

        /// Boton B / circulo del mando: volver (navegacion de UI; con teclado es Esc).
        static bool GamepadBack()
        {
#if UE_INPUT_SYSTEM
            var g = UnityEngine.InputSystem.Gamepad.current;
            return g != null && g.buttonEast.wasPressedThisFrame;
#else
            return false;
#endif
        }
        static bool Typing() { var s = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null; var f = s ? s.GetComponent<InputField>() : null; return f && f.isFocused; }

        static void RelabelChallenge(Button b) => b.GetComponentInChildren<Text>().text = $"{Loc.T("challenge.title")}: {Loc.T("challenge." + GameSettings.Challenge.ToString().ToLowerInvariant())}";
        void Relabel(Button diff)
        {
            var d = GameSettings.SoloDifficulty;
            diff.GetComponentInChildren<Text>().text = $"{Loc.T("lobby.difficulty")}: {Loc.T(d == Difficulty.Relaxed ? "lobby.relaxed" : d == Difficulty.Hard ? "lobby.hard" : "lobby.normal")}";
        }

        InputField Field(string name, string label, string value, ref float y)
        {
            var rt = Ui.Rect(name, pageRoot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, y), new Vector2(ColumnWidth, 56));
            var lab = Ui.Label(rt, "Label", label, Ui.FontHud + 2, Ui.Muted, TextAnchor.MiddleLeft); lab.rectTransform.offsetMax = new Vector2(-Ui.K(330), 0);
            var box = Ui.Rect("Box", rt, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), Vector2.zero, new Vector2(Ui.K(320), 0));
            var img = box.gameObject.AddComponent<Image>(); img.sprite = UiSkin.Load()?.keycap; img.type = Image.Type.Sliced; img.color = img.sprite ? Color.white : Ui.Panel;
            // sesion 25: la tecla clara del kit tiene la cara del mismo crema que Ui.Text: el texto escrito no se veia (1:1)
            var txt = Ui.Label(box, "Text", "", Ui.FontBody, Ui.FieldInk(img), TextAnchor.MiddleCenter); txt.supportRichText = false; txt.raycastTarget = false;
            var f = box.gameObject.AddComponent<InputField>(); f.textComponent = txt; f.targetGraphic = img; f.text = value; f.characterLimit = 40;
            y -= 72; return f;
        }

        void Play(NetMode mode, bool online = false, int night = -1)
        {
            if (online && mode == NetMode.Client && RelayConnector.NormalizeCode(codeField ? codeField.text : "") == "")
            { NetSession.Say("error.invalid"); return; } // sin red: el codigo no tiene forma de codigo
            NightRun.Pending = night;
            NetSession.Mode = mode; NetSession.Online = online;
            if (online && mode == NetMode.Client) NetSession.JoinCode = RelayConnector.NormalizeCode(codeField.text);
            if (mode == NetMode.Client && ipField) NetSession.Address = ipField.text.Trim();
            if (portField && ushort.TryParse(portField.text, out var p)) NetSession.Port = p;
            RoundDirector.RequestedDifficulty = GameSettings.SoloDifficulty;
            RoundDirector.RequestedChallenge = GameSettings.Challenge;
            GameSettings.Save();
            SceneManager.LoadScene(SelectedScene);
        }

        void OnDestroy() { var o = options; options = null; o?.Close(); if (canvas) Destroy(canvas.gameObject); }
    }
}
