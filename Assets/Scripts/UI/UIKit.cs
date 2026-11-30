using System;
using System.Collections.Generic;
using System.Linq;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hamaabada
{
    /// One palette, one set of sizes and radii for every screen.
    public static class Theme
    {
        public static readonly Color Navy = H("#0D1624"), Panel = H("#14213A", .96f), Panel2 = H("#1D2E4C"), Panel3 = H("#27406A"), Card = H("#F3F1EC"), CardAlt = H("#E6F3F0"), CardDark = H("#1E2F4D"),
            Teal = H("#33D1C1"), TealDim = H("#16857C"), Orange = H("#FF9F45"), Text = H("#EEF4FA"), TextDark = H("#18212F"), Muted = H("#93A8BF"), MutedDark = H("#5E6B7C"),
            Red = H("#FF5C66"), RedDark = H("#D63A45"), Green = H("#4CD38A"), GreenDark = H("#1E9A57"), Line = H("#2C4266"), Gold = H("#FFC94D"), Shadow = new(0, 0, 0, .4f), Soft = H("#DAD6CD");
        public static Color H(string hex, float a = 1) { ColorUtility.TryParseHtmlString(hex, out var c); c.a = a; return c; }
        // type scale
        public const float Title = 44, H2 = 32, Body = 26, Small = 22, Tiny = 19;
    }

    /// Code-built uGUI: every screen is assembled from these helpers. All text goes through RTLTextMeshPro,
    /// boxes are placed with anchors and layout groups, and labels shrink before they would clip.
    public static class UI
    {
        static TMP_FontAsset bold, regular, heavy;
        static readonly Dictionary<string, Sprite> sprites = new();
        public static bool Touch => Phone || (Input.touchSupported && Input.touchCount > 0);
        /// Phone layout: larger controls, compact cards. Forced on PC with -phoneui for the audits.
        public static readonly bool Phone = Application.isMobilePlatform || Probe.Has("-phoneui");

        public static TMP_FontAsset Bold => bold ??= Resources.Load<TMP_FontAsset>("Fonts/Rubik-700 SDF");
        public static TMP_FontAsset Heavy => heavy ??= Resources.Load<TMP_FontAsset>("Fonts/Rubik-800 SDF");
        public static TMP_FontAsset Regular => regular ??= Resources.Load<TMP_FontAsset>("Fonts/Heebo-400 SDF");

        public static Sprite S(string name)
        {
            if (!sprites.TryGetValue(name, out var s) || !s) { s = Resources.Load<Sprite>("UI/" + name) ?? Resources.Load<Sprite>("UI/icons/" + name); sprites[name] = s; }
            return s;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            g.layer = 5;
            return (RectTransform)g.transform;
        }

        public static RectTransform Place(this RectTransform r, Vector2 aMin, Vector2 aMax, Vector2 offMin = default, Vector2 offMax = default)
        {
            r.anchorMin = aMin; r.anchorMax = aMax; r.offsetMin = offMin; r.offsetMax = offMax; return r;
        }
        public static RectTransform Fill(this RectTransform r, float pad = 0) => r.Place(Vector2.zero, Vector2.one, new Vector2(pad, pad), new Vector2(-pad, -pad));
        /// Fixed size at an anchor point with a pivot-relative position.
        public static RectTransform At(this RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            r.anchorMin = r.anchorMax = anchor; r.pivot = pivot ?? anchor; r.sizeDelta = size; r.anchoredPosition = pos; return r;
        }
        static LayoutElement LE(Component c) => c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
        public static T Size<T>(this T c, float w, float h) where T : Component { var le = LE(c); if (w >= 0) { le.preferredWidth = w; le.minWidth = w; if (le.flexibleWidth < 0) le.flexibleWidth = 0; } if (h >= 0) { le.preferredHeight = h; le.minHeight = h; if (le.flexibleHeight < 0) le.flexibleHeight = 0; } return c; }
        public static T Pref<T>(this T c, float w, float h) where T : Component { var le = LE(c); if (w >= 0) le.preferredWidth = w; if (h >= 0) le.preferredHeight = h; return c; }
        public static T Min<T>(this T c, float w, float h) where T : Component { var le = LE(c); if (w >= 0) le.minWidth = w; if (h >= 0) le.minHeight = h; return c; }
        public static T Flex<T>(this T c, float w = 1, float h = -1) where T : Component { var le = LE(c); if (w >= 0) le.flexibleWidth = w; if (h >= 0) le.flexibleHeight = h; return c; }
        public static T Free<T>(this T c) where T : Component { LE(c).ignoreLayout = true; return c; }
        /// Grows the box to fit its children along the chosen axes.
        public static T Hug<T>(this T c, bool w = false, bool h = true) where T : Component
        {
            var f = c.gameObject.GetComponent<ContentSizeFitter>() ?? c.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = w ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            f.verticalFit = h ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            return c;
        }

        public static Image Img(Transform parent, Color c, string sprite = "round16", string name = "img")
        {
            var r = Rect(name, parent);
            var i = r.gameObject.AddComponent<Image>();
            i.sprite = sprite == null ? null : S(sprite); i.color = c;
            i.type = sprite is "round8" or "round16" or "round32" or "pill" or "round16_line" or "shadow" ? Image.Type.Sliced : Image.Type.Simple;
            i.preserveAspect = sprite != null && i.type == Image.Type.Simple;
            i.raycastTarget = false;
            return i;
        }

        public static Image Icon(Transform parent, string icon, Color c, float size)
        {
            var i = Img(parent, c, icon, "icon_" + icon); i.preserveAspect = true;
            i.rectTransform.sizeDelta = new Vector2(size, size);
            i.Size(size, size);
            return i;
        }

        /// A text label. Wraps by default; `fit` lets it shrink to 65% of its size before it clips, and single-line labels shrink further.
        public static RTLTextMeshPro Txt(Transform parent, string text, float size, Color c, TextAlignmentOptions align = TextAlignmentOptions.Right, bool bold = false, string name = "txt", bool fit = true, bool oneLine = false)
        {
            var r = Rect(name, parent);
            r.gameObject.SetActive(false);
            var t = r.gameObject.AddComponent<RTLTextMeshPro>();
            t.font = bold ? Bold : Regular;
            t.fontSize = size; t.color = c; t.alignment = align;
            t.textWrappingMode = oneLine ? TextWrappingModes.NoWrap : TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Ellipsis;
            if (fit) { t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = Mathf.Max(13, size * (oneLine ? .55f : .7f)); }
            t.raycastTarget = false; t.richText = true;
            t.Farsi = false; t.PreserveNumbers = true; t.FixTags = true; t.ForceFix = false;
            t.lineSpacing = -8;
            r.gameObject.SetActive(true);
            t.text = text ?? "";
            return t;
        }

        /// A label inside a layout group: takes the width it is given and reports the height it needs.
        public static RTLTextMeshPro Para(Transform parent, string text, float size, Color c, TextAlignmentOptions align = TextAlignmentOptions.TopRight, bool bold = false)
        {
            var t = Txt(parent, text, size, c, align, bold, "para", false);
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        public static Button Btn(Transform parent, string label, UnityAction onClick, Color? bg = null, Color? fg = null, float size = 28, string icon = null, string sprite = "round16")
        {
            var img = Img(parent, bg ?? Theme.Teal, sprite, "btn");
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Sound.Play("select", .6f); onClick?.Invoke(); });
            img.gameObject.AddComponent<Press>();
            var h = img.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter; h.spacing = 10; h.padding = new RectOffset(18, 18, 6, 6);
            h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false; h.reverseArrangement = true;
            if (icon != null) Icon(img.transform, icon, fg ?? Theme.TextDark, size * 1.05f);
            if (!string.IsNullOrEmpty(label))
            {
                var t = Txt(img.transform, label, size, fg ?? Theme.TextDark, TextAlignmentOptions.Center, true, "label", true, true);
                t.Min(20, -1);
            }
            h.childForceExpandWidth = false;
            img.Min(-1, Phone ? 60 : 52);
            img.Flex(0);
            return b;
        }

        /// Square icon-only button.
        public static Button IconBtn(Transform parent, string icon, UnityAction onClick, float size = 64, Color? bg = null, Color? fg = null, string sprite = "round16")
        {
            var b = Btn(parent, null, onClick, bg ?? Theme.Panel2, fg ?? Theme.Text, size * .5f, icon, sprite);
            b.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            b.Size(size, size);
            return b;
        }

        /// The circular bar button: dark disc, teal rim, white line icon, label under it.
        public static Button Round(Transform parent, string icon, string label, UnityAction onClick, float d = 80)
        {
            var root = Rect("round_" + icon, parent);
            float w = d + 24, h = d + (label != null ? 30 : 0);
            root.sizeDelta = new Vector2(w, h);
            root.Size(w, h);
            var disc = Img(root, Theme.Panel2, "circle", "disc"); disc.rectTransform.At(new Vector2(.5f, 1), Vector2.zero, new Vector2(d, d), new Vector2(.5f, 1));
            disc.raycastTarget = true;
            var ring = Img(disc.transform, Theme.Teal, "ring", "ring"); ring.rectTransform.Fill(-2);
            Icon(disc.transform, icon, Theme.Text, d * .48f).Free().rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(d * .48f, d * .48f));
            var b = disc.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Sound.Play("select", .6f); onClick?.Invoke(); });
            disc.gameObject.AddComponent<Press>();
            if (label != null)
            {
                var t = Txt(root, label, 21, Theme.Text, TextAlignmentOptions.Center, true, "label", true, true);
                t.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(-8, 0), new Vector2(8, 30));
                t.outlineWidth = .22f; t.outlineColor = new Color32(6, 12, 22, 230);
            }
            return b;
        }

        public static Image Ring(Transform parent, float size, float value, Color c, out Image fill)
        {
            var bg = Img(parent, new Color(1, 1, 1, .14f), "ring", "ringbg"); bg.rectTransform.sizeDelta = new Vector2(size, size);
            fill = Img(bg.transform, c, "ring", "ringfill"); fill.rectTransform.Fill();
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Radial360; fill.fillOrigin = (int)Image.Origin360.Top; fill.fillClockwise = true; fill.fillAmount = value;
            return bg;
        }

        /// A horizontal progress bar; returns the fill image (fillAmount 0..1, grows from the right as Hebrew reads).
        public static Image Bar(Transform parent, Color back, Color fill, float height = 14)
        {
            var bg = Img(parent, back, "pill", "bar"); bg.Size(-1, height);
            var f = Img(bg.transform, fill, "pill", "fill"); f.rectTransform.Fill();
            f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; f.fillOrigin = 1; f.fillAmount = 0;
            return f;
        }

        public static VerticalLayoutGroup VList(Transform t, float spacing = 12, int pad = 0, TextAnchor align = TextAnchor.UpperCenter)
        {
            var v = t.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.padding = new RectOffset(pad, pad, pad, pad); v.childAlignment = align;
            v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HList(Transform t, float spacing = 12, int pad = 0, TextAnchor align = TextAnchor.MiddleRight)
        {
            var h = t.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.padding = new RectOffset(pad, pad, pad, pad); h.childAlignment = align; h.reverseArrangement = true;
            h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            return h;
        }

        /// A row inside a vertical list (right to left).
        public static RectTransform Row(Transform parent, float height = -1, float spacing = 12, TextAnchor align = TextAnchor.MiddleRight)
        {
            var r = Rect("row", parent); HList(r, spacing, 0, align);
            if (height >= 0) r.Size(-1, height);
            return r;
        }

        /// A column inside a horizontal list.
        public static RectTransform Col(Transform parent, float width = -1, float spacing = 8, TextAnchor align = TextAnchor.UpperRight)
        {
            var r = Rect("col", parent); VList(r, spacing, 0, align);
            if (width >= 0) r.Size(width, -1);
            return r;
        }

        /// A vertical scroll view; returns the content transform (a vertical list, or a grid whose columns follow the width).
        public static RectTransform Scroll(Transform parent, out ScrollRect sr, bool grid = false, Vector2 cell = default, float spacing = 16)
        {
            var root = Rect("scroll", parent);
            sr = root.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 60; sr.inertia = true; sr.decelerationRate = .1f;
            var vp = Rect("viewport", root).Fill();
            vp.gameObject.AddComponent<RectMask2D>();
            var vimg = vp.gameObject.AddComponent<Image>(); vimg.color = new Color(0, 0, 0, 0.001f);
            var content = Rect("content", vp);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1); content.sizeDelta = Vector2.zero;
            if (grid)
            {
                var g = content.gameObject.AddComponent<GridLayoutGroup>();
                g.cellSize = cell; g.spacing = new Vector2(spacing, spacing); g.startCorner = GridLayoutGroup.Corner.UpperRight; g.childAlignment = TextAnchor.UpperRight;
                g.padding = new RectOffset(6, 6, 6, 6);
                content.gameObject.AddComponent<GridFit>().min = cell;
            }
            else VList(content, spacing, 6);
            var fit = content.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            // a slim scrollbar on the left edge
            var sb = Rect("scrollbar", root); sb.Place(new Vector2(0, 0), new Vector2(0, 1), new Vector2(-12, 4), new Vector2(-6, -4));
            var sbi = sb.gameObject.AddComponent<Image>(); sbi.sprite = S("pill"); sbi.type = Image.Type.Sliced; sbi.color = new Color(0, 0, 0, .07f);
            var bar = sb.gameObject.AddComponent<Scrollbar>(); bar.direction = Scrollbar.Direction.BottomToTop;
            var handle = Img(sb, new Color(.45f, .5f, .56f, .8f), "pill", "handle"); handle.raycastTarget = true; handle.rectTransform.Fill();
            bar.handleRect = handle.rectTransform; bar.targetGraphic = handle;
            sr.verticalScrollbar = bar; sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            sr.viewport = vp; sr.content = content;
            return content;
        }

        /// A text input with a magnifier icon. Hebrew is shown through an RTL label on top of the hidden TMP text.
        public static TMP_InputField Search(Transform parent, string placeholder, Action<string> changed)
        {
            var bg = Img(parent, Color.white, "round16", "search"); bg.raycastTarget = true;
            bg.Min(-1, Phone ? 60 : 52);
            Icon(bg.transform, "search", Theme.MutedDark, 28).Free().rectTransform.At(new Vector2(1, .5f), new Vector2(-14, 0), new Vector2(28, 28), new Vector2(1, .5f));
            var area = Rect("area", bg.transform).Place(Vector2.zero, Vector2.one, new Vector2(52, 4), new Vector2(-52, -4));
            area.gameObject.AddComponent<RectMask2D>();
            var raw = Rect("raw", area).Fill().gameObject.AddComponent<TextMeshProUGUI>();
            raw.font = Regular; raw.fontSize = 26; raw.color = new Color(0, 0, 0, 0); raw.alignment = TextAlignmentOptions.Right; raw.raycastTarget = false;
            var shown = Txt(area, "", 26, Theme.TextDark, TextAlignmentOptions.Right, false, "shown", true, true); shown.rectTransform.Fill();
            var ph = Txt(area, placeholder, 24, Theme.MutedDark, TextAlignmentOptions.Right, false, "placeholder", true, true); ph.rectTransform.Fill();
            var input = bg.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area; input.textComponent = raw; input.caretColor = Theme.TealDim; input.customCaretColor = true; input.selectionColor = new Color(.2f, .82f, .76f, .3f);
            input.lineType = TMP_InputField.LineType.SingleLine; input.characterLimit = 40; input.richText = false;
            input.onValueChanged.AddListener(v => { shown.text = v; ph.gameObject.SetActive(string.IsNullOrEmpty(v)); changed?.Invoke(v); });
            var clear = IconBtn(bg.transform, "close", () => { input.text = ""; }, 36, new Color(0, 0, 0, .08f), Theme.MutedDark, "circle");
            clear.Free(); ((RectTransform)clear.transform).At(new Vector2(0, .5f), new Vector2(10, 0), new Vector2(36, 36), new Vector2(0, .5f));
            return input;
        }

        /// A small rounded tag ("DDR5", "מתאים"). Sized by its text, never wider than `maxWidth` (then the text shrinks).
        public static Image Chip(Transform parent, string text, Color bg, Color fg, float size = 18, float maxWidth = 260)
        {
            var c = Img(parent, bg, "round8", "chip");
            var t = Txt(c.transform, text, size, fg, TextAlignmentOptions.Center, true, "chiptxt", true, true);
            t.rectTransform.Fill(); t.rectTransform.offsetMin = new Vector2(8, 0); t.rectTransform.offsetMax = new Vector2(-8, 0);
            t.ForceMeshUpdate();
            // a first-time glyph is not in the dynamic font atlas yet and measures as nothing: allow for the letters by count as well
            float w = Mathf.Clamp(Mathf.Max(t.GetPreferredValues(t.text, 4000, 100).x, text.Length * size * .62f) + 22, 44, maxWidth);
            c.Size(w, size + 12);
            c.rectTransform.sizeDelta = new Vector2(w, size + 12);
            return c;
        }

        /// A selectable pill used for tabs, categories and filters.
        public static Button Tab(Transform parent, string label, bool selected, UnityAction onClick, float size = 24, string icon = null, bool light = false)
        {
            var b = Btn(parent, label, onClick, selected ? Theme.Teal : light ? Color.white : Theme.Panel2, selected || light ? Theme.TextDark : Theme.Text, size, icon, "pill");
            return b;
        }

        public static Slider MakeSlider(Transform parent, float value, Action<float> set, float min = 0, float max = 1, bool whole = false, Color? color = null, Color? back = null)
        {
            var sl = Rect("slider", parent); sl.Size(-1, 50); sl.Flex(1);
            var s = sl.gameObject.AddComponent<Slider>();
            var bg = Img(sl, back ?? Theme.H("#CFCBC2"), "pill"); bg.rectTransform.Place(new Vector2(0, .34f), new Vector2(1, .66f));
            var fa = Rect("fill", sl).Place(new Vector2(0, .34f), new Vector2(1, .66f));
            var fill = Img(fa, color ?? Theme.Teal, "pill"); fill.rectTransform.Fill();
            var ha = Rect("handle", sl).Fill(); ha.offsetMin = new Vector2(20, 0); ha.offsetMax = new Vector2(-20, 0);
            var knob = Img(ha, Theme.TextDark, "circle"); knob.rectTransform.sizeDelta = new Vector2(40, 40); knob.raycastTarget = true;
            s.fillRect = fill.rectTransform; s.handleRect = knob.rectTransform; s.targetGraphic = knob;
            s.direction = Slider.Direction.RightToLeft;
            s.minValue = min; s.maxValue = max; s.wholeNumbers = whole; s.value = value;
            s.onValueChanged.AddListener(x => set(x));
            return s;
        }

        public static void Divider(Transform parent, Color? c = null)
        {
            var d = Img(parent, c ?? new Color(1, 1, 1, .1f), null, "divider"); d.Size(-1, 2);
        }

        public static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { var c = t.GetChild(i).gameObject; c.SetActive(false); UnityEngine.Object.Destroy(c); } }

        public static string Money(int v) => "₪" + v.ToString("N0");
        public static string Stars(float s) => $"דירוג {Mathf.RoundToInt(s)}/5";
        public static string Size(int gb) => gb >= 1000 ? (gb / 1000f).ToString("0.#") + "TB" : gb + "GB";

        /// Five star icons (the fonts have no star glyph).
        public static RectTransform StarRow(Transform parent, float value, float size)
        {
            var r = Rect("stars", parent);
            var h = HList(r, size * .12f, 0, TextAnchor.MiddleCenter); h.reverseArrangement = false;
            for (int i = 0; i < 5; i++)
            {
                bool on = i < Mathf.RoundToInt(value);
                Icon(r, on ? "star" : "star_line", on ? Theme.Gold : new Color(.6f, .6f, .6f, .6f), size);
            }
            r.Size(size * 5.6f, size);
            return r;
        }
    }

    /// Chooses the number of grid columns from the width, so cards never spill out of a narrow panel.
    [RequireComponent(typeof(GridLayoutGroup))]
    public class GridFit : MonoBehaviour
    {
        public Vector2 min; float lastW = -1;
        void OnEnable() { lastW = -1; }
        void OnRectTransformDimensionsChange() { Apply(); }
        void LateUpdate() { Apply(); }
        void Apply()
        {
            var r = (RectTransform)transform; float w = r.rect.width;
            if (w <= 0 || Mathf.Abs(w - lastW) < .5f) return;
            lastW = w;
            var g = GetComponent<GridLayoutGroup>();
            float inner = w - g.padding.left - g.padding.right;
            int cols = Mathf.Max(1, Mathf.FloorToInt((inner + g.spacing.x) / (min.x + g.spacing.x)));
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = cols;
            g.cellSize = new Vector2((inner - g.spacing.x * (cols - 1)) / cols, min.y);
        }
    }

    /// Small press and hover feedback for buttons.
    public class Press : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        float target = 1, cur = 1; Image img; Color baseColor; bool hover;
        void Awake() { img = GetComponent<Image>(); }
        public void OnPointerDown(PointerEventData e) => target = .94f;
        public void OnPointerUp(PointerEventData e) => target = hover ? 1.03f : 1;
        public void OnPointerEnter(PointerEventData e) { if (!UI.Touch) { hover = true; target = 1.03f; Sound.Play("hover", .25f); } }
        public void OnPointerExit(PointerEventData e) { hover = false; target = 1; }
        void OnDisable() { cur = target = 1; transform.localScale = Vector3.one; hover = false; }
        void Update() { if (Mathf.Abs(cur - target) < .0005f) return; cur = Mathf.Lerp(cur, target, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 20)); transform.localScale = Vector3.one * cur; }
    }

    /// Keeps a RectTransform inside the screen's safe area (notches, rounded corners).
    public class SafeArea : MonoBehaviour
    {
        Rect last;
        void Update()
        {
            var sa = Screen.safeArea;
            if (sa == last) return;
            last = sa;
            var r = (RectTransform)transform;
            r.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            r.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }
}
