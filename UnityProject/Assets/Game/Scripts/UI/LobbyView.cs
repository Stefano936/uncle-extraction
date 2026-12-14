using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UncleExtraction
{
    /// Sala previa con el kit de UI (UI_SPEC 3; ui_bindings lobby.*): solo miembros presentes (1 a 4) con anfitrion, «vos»
    /// y su confirmacion; dificultad editable por el anfitrion y de solo lectura para invitados; LISTO / SIN CONFIRMAR;
    /// INICIAR EXTRACCION solo para el anfitrion, habilitado con todos listos y con el motivo visible si no; salir de la sala.
    /// Presenta estado replicado y emite pedidos (listo, iniciar, dificultad); decide el anfitrion.
    public class LobbyView
    {
        public RectTransform Root { get; private set; }
        readonly RoundDirector round;
        readonly Text title, members, difficulty, reason, mode, codeLabel, codeText;
        readonly Button copyBtn;
        float copiedUntil;
        public string CodeText => codeText && codeText.gameObject.activeInHierarchy ? codeText.text : "";
        readonly Button readyBtn, startBtn, diffBtn, leaveBtn; Button chBtn; Text chLabel;
        bool wasVisible;

        public string MembersText => members ? members.text : "";
        public string ReasonText => reason ? reason.text : "";
        public bool StartInteractable => startBtn && startBtn.interactable;

        public LobbyView(Transform parent, RoundDirector round)
        {
            this.round = round;
            // con texto grande todo baja lo que crecen el titulo y el modo, y la lista crece (UI_SPEC: el layout crece)
            // sesion 25: con texto grande el panel tambien se ensancha (todo lo extra va a la lista de jugadores), y si el modo no
            // entra en una linea va en dos (variante / consigna) con lugar reservado para que la segunda no pise la lista
            float modeTop = 26 + Ui.K(74), crewH = Ui.K(380), dW = Ui.K(100) - 100f, modeLineH = Ui.K(Ui.FontHud + 2) * 1.2f;
            float d = dW + Mathf.Max(0f, Mathf.Ceil(modeTop + 2f * modeLineH + 8f - (160f + dW)));
            Root = Ui.PanelBox("Lobby", parent, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100 + 2f * dW, 160 + d + crewH + 220 + Ui.K(60) - 60));
            Ui.FitInCanvas(Root);
            title = Ui.Label(Root, "Title", "", Ui.FontTitle, Ui.Text, TextAnchor.UpperCenter, true);
            { var t = title.rectTransform; t.anchorMin = new Vector2(0, 1); t.anchorMax = new Vector2(1, 1); t.pivot = new Vector2(0.5f, 1); t.offsetMin = new Vector2(20, -(modeTop - 4)); t.offsetMax = new Vector2(-20, -26); } // una linea: se ajusta en vez de pisar el modo
            mode = Ui.Label(Root, "Mode", "", Ui.FontHud + 2, Ui.Muted, TextAnchor.UpperCenter); Inset(mode, 40, modeTop, 40, 0);
            var crew = Ui.PanelBox("Crew", Root, new Vector2(0f, 1f), new Vector2(48, -160 - d), new Vector2(560 + 2f * dW, crewH)); crew.pivot = new Vector2(0, 1);
            members = Ui.Label(crew, "Members", "", Ui.FontBody, Ui.Text, TextAnchor.UpperLeft); Inset(members, 24, 20, 24, 20);
            // sesion 25: columna derecha apilada de arriba abajo con alturas que crecen con el texto. Antes el desafio iba dentro de
            // su boton («Desafío: Ronda estándar ▸», partido en dos lineas chicas) y el codigo de sala (solo por internet) empezaba
            // a 16 unidades del borde superior de ese boton y lo tapaba. Ahora el desafio tiene su rotulo, como la dificultad.
            float y = -170 - d, row = Ui.K(56), head = Ui.K(40);
            difficulty = Header("Difficulty", ref y, head);
            diffBtn = Ui.Button(Root, "DiffBtn", "", new Vector2(1, 1), new Vector2(-48, y), new Vector2(400, row), () => { var d = round.CurrentDifficulty; round.SetDifficulty((Difficulty)(((int)d + 1) % 3)); });
            y -= row + 12;
            chLabel = Header("ChallengeLabel", ref y, head);
            chBtn = Ui.Button(Root, "ChallengeBtn", "", new Vector2(1, 1), new Vector2(-48, y), new Vector2(400, row), () => round.SetChallenge((ChallengeMode)(((int)round.CurrentChallenge + 1) % Challenges.ModeCount)));
            y -= row + 14;
            // codigo de sala (internet): visible para todos, con copiar (UI_SPEC 3: lobby.code, button.copy_code)
            codeLabel = Ui.Label(Root, "CodeLabel", "", Ui.FontHud + 2, Ui.Muted, TextAnchor.UpperLeft);
            var crt = codeLabel.rectTransform; crt.anchorMin = crt.anchorMax = new Vector2(1, 1); crt.pivot = new Vector2(1, 1); crt.anchoredPosition = new Vector2(-48, y); crt.sizeDelta = new Vector2(400, Ui.K(32));
            y -= Ui.K(32) + 4; // aire entre rotulo y codigo: pegados, el redondeo los superponia por centesimas
            codeText = Ui.Label(Root, "Code", "", Ui.FontTitle, Ui.Focus, TextAnchor.UpperLeft); codeText.supportRichText = false;
            var ctr = codeText.rectTransform; ctr.anchorMin = ctr.anchorMax = new Vector2(1, 1); ctr.pivot = new Vector2(1, 1); ctr.anchoredPosition = new Vector2(-48, y); ctr.sizeDelta = new Vector2(400, Ui.K(60));
            y -= Ui.K(60) + 6;
            copyBtn = Ui.Button(Root, "Copy", "", new Vector2(1, 1), new Vector2(-48, y), new Vector2(400, row), () =>
            {
                try { GUIUtility.systemCopyBuffer = NetSession.JoinCode; copiedUntil = Time.unscaledTime + 3f; }
                catch { NetSession.Say("error.copy_failed"); }
            });
            copyBtn.GetComponent<RectTransform>().pivot = new Vector2(1, 1);
            reason = Ui.Label(Root, "Reason", "", Ui.FontHud + 2, Ui.Focus, TextAnchor.MiddleCenter); Inset(reason, 40, 0, 430, 150); reason.rectTransform.offsetMax = new Vector2(-430, -(Root.sizeDelta.y - 150 - Ui.K(60)));
            readyBtn = Ui.Button(Root, "Ready", "", new Vector2(0.5f, 0f), new Vector2(-270, 50), new Vector2(500, Ui.ButtonH), () => { var pc = PlayerControls.Local; if (pc) pc.SetReady(!pc.Ready); });
            startBtn = Ui.Button(Root, "Start", "", new Vector2(0.5f, 0f), new Vector2(270, 50), new Vector2(500, Ui.ButtonH), () => round.StartFromLobby());
            leaveBtn = Ui.Button(Root, "Leave", "", new Vector2(1f, 0f), new Vector2(-48, 140), new Vector2(360, 56), NetSession.LeaveToMenu);
            readyBtn.GetComponent<RectTransform>().pivot = startBtn.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            leaveBtn.GetComponent<RectTransform>().pivot = new Vector2(1f, 0f);
            Root.gameObject.SetActive(false);
        }

        string diffFitFor, chFitFor, modeFitFor, membersFitFor, modeShown = "";
        /// Lo que puede achicarse el modo o la lista con texto grande antes de buscar otra forma de que entren (sesion 25).
        public const float MinShare = 0.85f;
        /// Texto de un selector en una linea; se vuelve a medir solo cuando cambia (idioma, valor o rol).
        static void OneLine(Button b, string text, ref string fitFor)
        {
            var t = b.GetComponentInChildren<Text>(); t.text = text;
            if (text == fitFor) return;
            fitFor = text; Ui.OneLine(t, Mathf.RoundToInt(Ui.FontButton * Ui.TextScale));
        }

        /// Rotulo de la columna derecha (DIFICULTAD, DESAFÍO) en y, y baja y hasta debajo del rotulo.
        Text Header(string name, ref float y, float h)
        {
            var t = Ui.Label(Root, name, "", Ui.FontBody, Ui.Text, TextAnchor.LowerLeft, true);
            var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(1, 1); rt.anchoredPosition = new Vector2(-48, y); rt.sizeDelta = new Vector2(400, h);
            y -= h + 4;
            return t;
        }

        static void Inset(Text t, float l, float top, float r, float b) { t.rectTransform.offsetMin = new Vector2(l, b); t.rectTransform.offsetMax = new Vector2(-r, -top); }

        public void Update()
        {
            bool show = round && round.InLobby;
            if (Root.gameObject.activeSelf != show) Root.gameObject.SetActive(show);
            if (!show) { wasVisible = false; return; }
            if (!wasVisible) { wasVisible = true; EventSystem.current?.SetSelectedGameObject(readyBtn.gameObject); }
            bool host = NetAuth.IsServer;
            title.text = Loc.T("lobby.crew");
            // sesion 25: con texto grande el modo se partia en cualquier palabra («sacarlo.» suelto) y la segunda linea pisaba el borde
            // de la lista. Va en una linea si entra sin achicarse mas del 15 %; si no, en dos lineas con sentido (variante / consigna),
            // en el lugar reservado al armar el panel. Achicarlo hasta que entre dejaba el texto grande casi del tamaño normal.
            string variant = Loc.T("lobby.variant"), hint = Loc.T("lobby.mode_hint");
            string mkey = variant + "|" + hint + "|" + (mode.canvas ? mode.canvas.scaleFactor : 1f);
            if (mkey != modeFitFor)
            {
                modeFitFor = mkey; int full = Mathf.RoundToInt((Ui.FontHud + 2) * Ui.TextScale);
                mode.text = variant + "  ·  " + hint; int one = Ui.FitOneLineSize(mode, full);
                if (one >= Mathf.CeilToInt(full * MinShare)) { modeShown = mode.text; Ui.SetSize(mode, one); }
                else { modeShown = variant + "\n" + hint; Ui.SetSize(mode, Ui.FitLinesSize(mode, modeShown, full)); }
            }
            mode.text = modeShown;
            var lines = new List<string>();
            var local = PlayerControls.Local;
            foreach (var pm in PlayerMotor.All)
            {
                if (!pm) continue; var pc = pm.Controls;
                string name = Sanitize(pm.ShownName);
                string role = pc && pc.IsHostPlayer ? Loc.T("lobby.host") : Loc.T("lobby.joined");
                string you = pc && pc == local ? $"  ({Loc.T("lobby.you")})" : "";
                string ready = pc && pc.Ready ? "✓ " + Loc.T("button.ready") : "· " + Loc.T("button.not_ready"); // forma y texto, no solo color
                // sesion 24: nombre destacado, rol atenuado y estado en color (verde listo, ambar pendiente); simbolo y texto dicen
                // lo mismo sin color. El nombre ya viene sin < ni >, asi que no puede inyectar etiquetas.
                // sesion 25: el rol pasa a la linea del estado; «Jugador 1 (VOS) — Anfitrión» no entraba en la lista con texto grande
                lines.Add($"<b>{name}</b>{you}\n   <color=#{MutedHex}>{role}</color>  <color=#{(pc && pc.Ready ? ReadyHex : PendingHex)}>{ready}</color>");
            }
            string mtx = Loc.T(lines.Count == 1 ? "lobby.players_one" : "lobby.players_other", ("count", lines.Count.ToString())) + "\n\n" + string.Join("\n", lines);
            members.text = mtx;
            // ninguna fila se parte: con texto grande la lista es mas ancha y la letra baja lo justo (los glifos se miden en pixeles
            // redondeados, por eso la escala del lienzo entra en la clave)
            string lkey = mtx + "|" + (members.canvas ? members.canvas.scaleFactor : 1f);
            if (lkey != membersFitFor) { membersFitFor = lkey; Ui.SetSize(members, Ui.FitLinesSize(members, mtx, Mathf.RoundToInt(Ui.FontBody * Ui.TextScale))); }
            var d = round.CurrentDifficulty;
            string dn = Loc.T(d == Difficulty.Relaxed ? "lobby.relaxed" : d == Difficulty.Hard ? "lobby.hard" : "lobby.normal");
            difficulty.text = Loc.T("lobby.difficulty");
            OneLine(diffBtn, dn + (host ? "  ▸" : ""), ref diffFitFor);
            diffBtn.interactable = host; // invitados: solo lectura
            // desafio (sesion 15): visible para todos antes de empezar; lo cambia el anfitrion con el mismo boton + Mayus/clic der.
            string chn = Loc.T("challenge." + round.CurrentChallenge.ToString().ToLowerInvariant());
            if (chLabel) chLabel.text = Loc.T("challenge.title").ToUpperInvariant();
            if (chBtn) OneLine(chBtn, chn + (host ? "  ▸" : ""), ref chFitFor);
            if (chBtn) chBtn.interactable = host;
            // accion clara: «LISTO» para confirmar; ya confirmado se marca con ✓ (pulsar de nuevo lo deshace)
            readyBtn.GetComponentInChildren<Text>().text = local && local.Ready ? "✓ " + Loc.T("button.ready") : Loc.T("button.ready");
            bool all = RoundDirector.AllReady(out string waiting);
            startBtn.interactable = host && all;
            startBtn.GetComponentInChildren<Text>().text = Loc.T(host ? "button.start" : "button.wait_host");
            reason.text = all ? (host ? "" : Loc.T("button.wait_host")) : Loc.T("lobby.waiting_player", ("player", Sanitize(PlayerMotor.DisplayName(waiting))));
            leaveBtn.GetComponentInChildren<Text>().text = Loc.T("button.leave_lobby");
            bool code = NetSession.Online && !string.IsNullOrEmpty(NetSession.JoinCode);
            codeLabel.gameObject.SetActive(code); codeText.gameObject.SetActive(code); copyBtn.gameObject.SetActive(code);
            if (code)
            {
                codeLabel.text = Loc.T("lobby.code") + (NetSession.RelayRegion != "" ? "  ·  " + NetSession.RelayRegion : "");
                codeText.text = NetSession.JoinCode;
                copyBtn.GetComponentInChildren<Text>().text = Time.unscaledTime < copiedUntil ? "✓ " + Loc.T("lobby.copied") : Loc.T("button.copy_code");
            }
        }

        /// Nombres como datos de presentacion: largo limitado y sin etiquetas de texto enriquecido (UI_SPEC 7).
        static readonly string MutedHex = ColorUtility.ToHtmlStringRGB(Ui.Muted), ReadyHex = ColorUtility.ToHtmlStringRGB(Color.Lerp(Ui.Accent, Color.white, 0.25f)), PendingHex = ColorUtility.ToHtmlStringRGB(Ui.Focus);
        static string Sanitize(string n)
        {
            if (string.IsNullOrEmpty(n)) return "?";
            n = n.Replace("<", "").Replace(">", "");
            return n.Length > 20 ? n.Substring(0, 19) + "…" : n;
        }
    }
}
