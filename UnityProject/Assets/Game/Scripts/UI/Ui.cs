using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UncleExtraction
{
    /// Ayudantes de uGUI con los tokens del kit (design_tokens.json): referencia 1920x1080, margen 64 px, botones de 72 px,
    /// carbon/crema/verde azulado, ambar para foco y esfuerzo, coral para peligro. El color nunca es la unica senal.
    public static class Ui
    {
        public static readonly Color Ink = Hex("#10171D"), Panel = Hex("#19252D"), Primary = Hex("#205F5D"), Accent = Hex("#3CA6A0"),
            Text = Hex("#F3E7CF"), Muted = Hex("#B7C3BE"), Focus = Hex("#E9A84A"), Danger = Hex("#F07861"), Disabled = Hex("#344048");
        public const int Margin = 64, ButtonH = 72, FontButton = 27, FontBody = 27, FontTitle = 54, FontSection = 31, FontHud = 20, FontTimer = 36;
        /// Escala de texto de las opciones (100/125/150 %).
        public static float TextScale = 1f;
        /// Medida que crece con el tamaño de texto (UI_SPEC: «el layout puede crecer»): separaciones y altos de filas de texto.
        public static float K(float v) => v * TextScale;
        /// Hay un campo de texto con foco: las teclas son texto, no acciones de juego (R, E, Espacio...).
        public static bool Typing { get { var es = EventSystem.current; var go = es ? es.currentSelectedGameObject : null; var f = go ? go.GetComponent<InputField>() : null; return f && f.isFocused; } }

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        static UiSkin S => UiSkin.Load();

        public static Canvas Canvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current || UnityEngine.Object.FindAnyObjectByType<EventSystem>()) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if UE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)); var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }
        public static RectTransform Stretch(string name, Transform parent) => Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool sliced = true)
        {
            var rt = Stretch(name, parent); var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = color; img.type = sliced && sprite && sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.raycastTarget = false; return img;
        }

        public static RectTransform PanelBox(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, bool danger = false)
        {
            var rt = Rect(name, parent, anchor, anchor, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>(); img.sprite = danger ? S?.panelDanger : S?.panel; img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = img.sprite ? Color.white : (danger ? new Color(0.27f, 0.16f, 0.15f, 0.92f) : new Color(0.1f, 0.15f, 0.18f, 0.92f));
            rt.gameObject.AddComponent<UiFade>(); // aparicion breve y consistente de todos los paneles
            // sesion 24: sombra suave para despegar el panel de la escena (antes quedaba plano sobre el bar iluminado)
            var sh = rt.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.45f); sh.effectDistance = new Vector2(6f, -9f);
            return rt;
        }

        static Sprite vignette;
        /// Sesion 24: fondo para ventanas modales (pausa, resultados, sala): oscurece la escena, mas en los bordes. Se genera una
        /// vez en memoria; no recibe clics. Va como primer hijo del lienzo para quedar detras de todos los paneles.
        public static Image Backdrop(Transform canvas)
        {
            if (!vignette)
            {
                const int N = 64; var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "UiVignette" };
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f, d = Mathf.Clamp01(Mathf.Sqrt(dx * dx * 0.8f + dy * dy) / 1.25f);
                    px[y * N + x] = new Color32(6, 9, 12, (byte)(255f * Mathf.Lerp(0.42f, 0.86f, d * d)));
                }
                tex.SetPixels32(px); tex.Apply(false, true);
                vignette = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
            }
            var img = Image(canvas, "Backdrop", vignette, Color.white, false); img.transform.SetAsFirstSibling();
            img.canvasRenderer.SetAlpha(0f); img.enabled = false;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            var rt = Stretch(name, parent); var t = rt.gameObject.AddComponent<Text>();
            t.font = (bold ? S?.fontBold : S?.font) ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text; t.fontSize = Mathf.RoundToInt(size * TextScale); t.color = color; t.alignment = align; t.raycastTarget = false;
            // Truncate: con Overflow el ajuste automatico no actua en vertical y el texto se derrama sobre lo de abajo.
            // El minimo nunca baja del tamaño base al 125/150 % (2/3 del escalado), asi que solo se ajusta lo que no entra.
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(10, t.fontSize * 2 / 3); t.resizeTextMaxSize = t.fontSize; // traducciones largas: achicar un poco, no cortar
            // sesion 23: los titulos llevan una sombra corta (profundidad sobre paneles y escena); no cambia medidas ni recorte
            if (bold && size >= FontTitle) { var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0f, 0f, 0f, 0.55f); sh.effectDistance = new Vector2(2f, -3f); }
            return t;
        }

        /// Tamaño mas grande (hasta baseSize, sin bajar de 2/3) con el que el texto entra a lo ancho en una linea. Solo mide.
        /// Medido punto a punto: el ancho de los glifos no escala justo en proporcion y una regla de tres partia la linea igual.
        public static int FitOneLineSize(Text t, int baseSize)
        {
            bool fit = t.resizeTextForBestFit; int size0 = t.fontSize; t.resizeTextForBestFit = false;
            float w = t.rectTransform.rect.width - 2f; int size = baseSize, min = Mathf.Max(10, baseSize * 2 / 3);
            for (t.fontSize = size; w > 1f && size > min && t.preferredWidth > w; t.fontSize = --size) { }
            t.fontSize = size0; t.resizeTextForBestFit = fit;
            return size;
        }

        /// Una sola linea: si el texto no entra a lo ancho, baja el tamaño (sin pasar del minimo de 2/3) en vez de partirlo.
        /// El ajuste automatico de Unity parte la linea primero y solo achica si falta alto, asi que en botones altos partia en dos.
        public static void OneLine(Text t, int baseSize) => SetSize(t, FitOneLineSize(t, baseSize));

        /// Un solo tamaño para un grupo (una lista de botones iguales): el del rotulo mas largo que todavia entra en una linea.
        /// Con el ajuste automatico de cada uno, solo se achicaban los largos y la lista quedaba con letras de varios tamaños.
        public static void SameSize(IList<Text> group, int baseSize)
        {
            int size = baseSize;
            foreach (var t in group) if (t) size = Mathf.Min(size, FitOneLineSize(t, baseSize));
            foreach (var t in group) if (t) SetSize(t, size);
        }

        /// Sesion 25: tamaño para un texto de varias lineas en el que ninguna linea debe partirse (cada linea es un renglon con
        /// sentido propio, como un jugador de la sala). Achica punto a punto sin bajar de 2/3, igual que FitOneLineSize.
        public static int FitLinesSize(Text t, string text, int baseSize)
        {
            float w = t.rectTransform.rect.width - 2f; int size = baseSize, min = Mathf.Max(10, baseSize * 2 / 3);
            var lines = text.Split('\n');
            while (w > 1f && size > min && System.Array.Exists(lines, l => WidthAt(t, l, size) > w)) size--;
            return size;
        }

        public static void SetSize(Text t, int size) { t.fontSize = t.resizeTextMaxSize = size; t.resizeTextMinSize = Mathf.Min(t.resizeTextMinSize, size); }

        /// Ancho en una linea de un texto cualquiera con la letra y el estilo de t, a un tamaño dado y sin ajuste automatico. Solo mide:
        /// sirve para reservar lugar para textos que todavia no se muestran.
        public static float WidthAt(Text t, string text, int size)
        {
            var g = t.GetGenerationSettings(Vector2.zero); g.fontSize = size; g.resizeTextForBestFit = false;
            return t.cachedTextGeneratorForLayout.GetPreferredWidth(text, g) / t.pixelsPerUnit;
        }

        public static Button Button(Transform parent, string name, string text, Vector2 anchor, Vector2 pos, Vector2 size, Action onClick)
        {
            var rt = Rect(name, parent, anchor, anchor, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>(); img.sprite = S?.button; img.type = UnityEngine.UI.Image.Type.Sliced; img.color = img.sprite ? Color.white : Primary;
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            if (S && S.buttonHover)
            {
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState { highlightedSprite = S.buttonHover, selectedSprite = S.buttonHover, pressedSprite = S.buttonPressed, disabledSprite = S.buttonDisabled };
            }
            var lab = Label(rt, "Text", text, FontButton, Text, TextAnchor.MiddleCenter, true);
            lab.rectTransform.offsetMin = new Vector2(16, 0); lab.rectTransform.offsetMax = new Vector2(-16, 0);
            // foco visible para teclado y mando (no solo hover): anillo ambar
            if (S && S.focus)
            {
                var ring = Image(rt, "Focus", S.focus, Focus); ring.rectTransform.offsetMin = new Vector2(-6, -6); ring.rectTransform.offsetMax = new Vector2(6, 6);
                rt.gameObject.AddComponent<FocusRing>().ring = ring;
            }
            if (onClick != null) b.onClick.AddListener(() => onClick());
            rt.gameObject.AddComponent<ButtonLabelState>().label = lab; // deshabilitado: tambien se atenua el texto
            return b;
        }

        /// Si el panel no entra en el canvas (por ejemplo 21:9 con texto al 150 %), lo reduce lo justo para que entre entero.
        public static void FitInCanvas(RectTransform panel, float margin = 16f) { if (!panel.GetComponent<FitInCanvas>()) panel.gameObject.AddComponent<FitInCanvas>().margin = margin; }

        public static Image Bar(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, bool amber, out Image track)
        {
            var rt = Rect(name, parent, anchor, anchor, anchor, pos, size);
            track = rt.gameObject.AddComponent<Image>(); track.sprite = S?.barTrack; track.type = UnityEngine.UI.Image.Type.Sliced; track.color = track.sprite ? Color.white : Disabled;
            var fill = Image(rt, "Fill", amber ? S?.barAmber : S?.barTeal, track.sprite ? Color.white : (amber ? Focus : Accent));
            fill.type = UnityEngine.UI.Image.Type.Filled; fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal; fill.fillAmount = 1f;
            fill.rectTransform.offsetMin = new Vector2(4, 4); fill.rectTransform.offsetMax = new Vector2(-4, -4);
            return fill;
        }

        /// Color del texto que se escribe en un campo: tinta oscura sobre la tecla clara del kit (su cara es #F3E7CF, el mismo
        /// crema que Text) y crema sobre el panel oscuro si falta el kit.
        public static Color FieldInk(Image box) => box && box.sprite ? Ink : Text;

        public static Image Icon(Transform parent, string name, string icon, Vector2 anchor, Vector2 pos, float size, Color color)
        {
            // pos es el centro del icono (sesion 25): con el pivote en el ancla, el borde izquierdo quedaba en pos y los cuatro
            // iconos del HUD se corrian medio ancho a la derecha, encima del texto de su caja.
            var rt = Rect(name, parent, anchor, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var img = rt.gameObject.AddComponent<Image>(); img.sprite = S?.Icon(icon); img.color = color; img.preserveAspect = true; img.raycastTarget = false;
            img.enabled = img.sprite; return img;
        }
    }

    /// Aparicion de un panel: opacidad y escala en 0,12 s (tiempo real, tambien en pausa). Empieza en 35 % para que un aviso
    /// de peligro se lea desde el primer cuadro; no demora ninguna accion ni mueve la camara.
    public class UiFade : MonoBehaviour
    {
        public const float Duration = 0.12f;
        CanvasGroup cg; float t0; bool done;
        void OnEnable() { if (!cg) cg = GetComponent<CanvasGroup>(); if (!cg) cg = gameObject.AddComponent<CanvasGroup>(); t0 = Time.unscaledTime; done = false; Apply(0f); }
        void Update() { if (done) return; float k = Mathf.Clamp01((Time.unscaledTime - t0) / Duration); Apply(k); done = k >= 1f; }
        public bool Running => !done;
        void Apply(float k)
        {
            float e = 1f - (1f - k) * (1f - k); // salida suave
            cg.alpha = GameSettings.ReduceMotion ? 1f : Mathf.Lerp(0.35f, 1f, e);
            var fit = GetComponent<FitInCanvas>(); float s = (fit ? fit.Scale : 1f) * (GameSettings.ReduceMotion ? 1f : Mathf.Lerp(0.97f, 1f, e));
            transform.localScale = new Vector3(s, s, 1f);
        }
    }

    /// Texto de boton atenuado cuando no se puede usar (el sprite cambia solo; el texto tambien tiene que avisar).
    public class ButtonLabelState : MonoBehaviour
    {
        public Text label; Selectable sel; Color baseColor; bool init;
        void Update()
        {
            if (!label) return; if (!sel) sel = GetComponent<Selectable>();
            if (!init) { baseColor = label.color; init = true; }
            var c = baseColor; if (sel && !sel.IsInteractable()) c.a *= 0.45f; label.color = c;
        }
    }

    /// Anillo de foco visible solo cuando el boton esta seleccionado (teclado/mando).
    public class FocusRing : MonoBehaviour
    {
        public Image ring;
        float focus;
        void OnDisable() { focus = 0f; }

        void Update()
        {
            if (!ring) return;
            bool selected = EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject;
            ring.enabled = selected;
            if (!selected) { focus = 0f; return; }
            focus = GameSettings.ReduceMotion ? 1f : Mathf.MoveTowards(focus, 1f, Time.unscaledDeltaTime * 8f);
            float ease = 1f - (1f - focus) * (1f - focus);
            var margin = Vector2.one * Mathf.Lerp(10f, 6f, ease);
            ring.rectTransform.offsetMin = -margin;
            ring.rectTransform.offsetMax = margin;
            ring.canvasRenderer.SetAlpha(Mathf.Lerp(0.6f, 1f, ease));
        }
    }

    /// Reduce una pagina solo cuando su contenido (alto en unidades de canvas) no entra en el alto disponible.
    public class FitContent : MonoBehaviour
    {
        public float contentHeight;
        void LateUpdate()
        {
            var rt = (RectTransform)transform; float h = rt.rect.height;
            float s = contentHeight > 1f && h > 1f ? Mathf.Min(1f, h / contentHeight) : 1f;
            if (Mathf.Abs(rt.localScale.x - s) > 0.001f) rt.localScale = new Vector3(s, s, 1f);
        }
    }

    /// Reduce un panel solo cuando no entra en el canvas (aspectos bajos y texto grande); 1 en el resto de los casos.
    public class FitInCanvas : MonoBehaviour
    {
        public float margin = 16f;
        public float Scale { get; private set; } = 1f;
        RectTransform rt, canvasRt;
        void LateUpdate()
        {
            if (!rt) rt = (RectTransform)transform;
            if (!canvasRt) { var c = GetComponentInParent<Canvas>(); if (c) canvasRt = (RectTransform)c.rootCanvas.transform; else return; }
            var size = rt.rect.size; var avail = canvasRt.rect.size - new Vector2(margin * 2, margin * 2);
            float s = Mathf.Min(1f, avail.x / Mathf.Max(1f, size.x), avail.y / Mathf.Max(1f, size.y));
            Scale = s;
            var fade = GetComponent<UiFade>(); if (fade && fade.Running) return; // la aparicion aplica la escala
            if (Mathf.Abs(rt.localScale.x - s) > 0.001f) rt.localScale = new Vector3(s, s, 1f);
        }
    }
}
