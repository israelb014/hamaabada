using System;
using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hamaabada
{
    public static class Theme
    {
        public static readonly Color Navy = H("#0D1624"), Panel = H("#14213A", .94f), Panel2 = H("#1B2B47"), Card = H("#F1EFEA"), CardDark = H("#1E2F4D"),
            Teal = H("#33D1C1"), TealDim = H("#1E8F86"), Orange = H("#FF9F45"), Text = H("#EAF2F8"), TextDark = H("#18212F"), Muted = H("#8EA3BA"),
            Red = H("#FF5C66"), Green = H("#4CD38A"), Line = H("#2C4266"), Gold = H("#FFC94D"), Shadow = new(0, 0, 0, .45f);
        public static Color H(string hex, float a = 1) { ColorUtility.TryParseHtmlString(hex, out var c); c.a = a; return c; }
    }

    /// Code-built uGUI: every screen is assembled from these helpers. All text goes through RTLTextMeshPro.
    public static class UI
    {
        static TMP_FontAsset bold, regular, heavy;
        static readonly Dictionary<string, Sprite> sprites = new();
        public static bool Touch => Application.isMobilePlatform || Input.touchSupported && Input.touchCount > 0;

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
        public static T Size<T>(this T c, float w, float h) where T : Component { var le = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>(); if (w >= 0) { le.preferredWidth = w; le.minWidth = w; } if (h >= 0) { le.preferredHeight = h; le.minHeight = h; } return c; }
        public static T Flex<T>(this T c, float w = 1, float h = -1) where T : Component { var le = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>(); if (w >= 0) le.flexibleWidth = w; if (h >= 0) le.flexibleHeight = h; return c; }

        public static Image Img(Transform parent, Color c, string sprite = "round16", string name = "img")
        {
            var r = Rect(name, parent);
            var i = r.gameObject.AddComponent<Image>();
            i.sprite = sprite == null ? null : S(sprite); i.color = c;
            i.type = sprite is "round16" or "round32" or "pill" or "round16_line" or "shadow" ? Image.Type.Sliced : Image.Type.Simple;
            i.preserveAspect = sprite != null && i.type == Image.Type.Simple;
            i.raycastTarget = false;
            return i;
        }

        public static Image Icon(Transform parent, string icon, Color c, float size)
        {
            var i = Img(parent, c, icon, "icon_" + icon); i.preserveAspect = true;
            i.rectTransform.sizeDelta = new Vector2(size, size);
            return i;
        }

        public static RTLTextMeshPro Txt(Transform parent, string text, float size, Color c, TextAlignmentOptions align = TextAlignmentOptions.Right, bool bold = false, string name = "txt")
        {
            var r = Rect(name, parent);
            r.gameObject.SetActive(false);
            var t = r.gameObject.AddComponent<RTLTextMeshPro>();
            t.font = bold ? Bold : Regular;
            t.fontSize = size; t.color = c; t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal; t.overflowMode = TextOverflowModes.Ellipsis;
            t.raycastTarget = false; t.richText = true;
            t.Farsi = false; t.PreserveNumbers = true; t.FixTags = true; t.ForceFix = false;
            r.gameObject.SetActive(true);
            t.text = text ?? "";
            return t;
        }

        public static Button Btn(Transform parent, string label, UnityAction onClick, Color? bg = null, Color? fg = null, float size = 30, string icon = null, string sprite = "pill")
        {
            var img = Img(parent, bg ?? Theme.Teal, sprite, "btn");
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Sound.Play("select", .6f); onClick?.Invoke(); });
            img.gameObject.AddComponent<Press>();
            var h = img.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter; h.spacing = 12; h.padding = new RectOffset(26, 26, 8, 8);
            h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = false; h.reverseArrangement = true;
            if (icon != null) Icon(img.transform, icon, fg ?? Theme.TextDark, size * 1.1f).Size(size * 1.1f, size * 1.1f);
            if (!string.IsNullOrEmpty(label)) { var t = Txt(img.transform, label, size, fg ?? Theme.TextDark, TextAlignmentOptions.Center, true); t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow; }
            return b;
        }

        /// The circular bottom-bar button from the mockup: dark disc, teal rim, white line icon, label under it.
        public static Button Round(Transform parent, string icon, string label, UnityAction onClick, float d = 92)
        {
            var root = Rect("round_" + icon, parent);
            root.sizeDelta = new Vector2(d + 40, d + 46);
            root.Size(d + 40, d + 46);
            var disc = Img(root, Theme.Panel2, "circle", "disc"); disc.rectTransform.At(new Vector2(.5f, 1), Vector2.zero, new Vector2(d, d), new Vector2(.5f, 1));
            disc.raycastTarget = true;
            var ring = Img(disc.transform, Theme.Teal, "ring", "ring"); ring.rectTransform.Fill(-3);
            Icon(disc.transform, icon, Theme.Text, d * .5f).rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(d * .5f, d * .5f));
            var b = disc.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { Sound.Play("select", .6f); onClick?.Invoke(); });
            disc.gameObject.AddComponent<Press>();
            if (label != null)
            {
                var t = Txt(root, label, 22, Theme.Text, TextAlignmentOptions.Center, true); t.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(-20, 0), new Vector2(20, 40));
                t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow;
                var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .7f); sh.effectDistance = new Vector2(1, -2);
            }
            return b;
        }

        public static Image Ring(Transform parent, float size, float value, Color c, out Image fill)
        {
            var bg = Img(parent, new Color(1, 1, 1, .12f), "ring", "ringbg"); bg.rectTransform.sizeDelta = new Vector2(size, size);
            fill = Img(bg.transform, c, "ring", "ringfill"); fill.rectTransform.Fill();
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Radial360; fill.fillOrigin = (int)Image.Origin360.Top; fill.fillClockwise = true; fill.fillAmount = value;
            return bg;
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

        /// A vertical scroll view; returns the content transform (which has a layout group of the given kind).
        public static RectTransform Scroll(Transform parent, out ScrollRect sr, bool grid = false, Vector2 cell = default, float spacing = 16)
        {
            var root = Rect("scroll", parent);
            sr = root.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40; sr.inertia = true;
            var vp = Rect("viewport", root).Fill();
            vp.gameObject.AddComponent<RectMask2D>();
            var vimg = vp.gameObject.AddComponent<Image>(); vimg.color = new Color(0, 0, 0, 0.001f);
            var content = Rect("content", vp);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1); content.sizeDelta = Vector2.zero;
            if (grid)
            {
                var g = content.gameObject.AddComponent<GridLayoutGroup>();
                g.cellSize = cell; g.spacing = new Vector2(spacing, spacing); g.startCorner = GridLayoutGroup.Corner.UpperRight; g.childAlignment = TextAnchor.UpperCenter;
                g.padding = new RectOffset(8, 8, 8, 8);
            }
            else VList(content, spacing, 6);
            var fit = content.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = vp; sr.content = content;
            return content;
        }

        public static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject); }

        public static string Money(int v) => "₪" + v.ToString("N0");
        public static string Stars(float s) => $"דירוג {Mathf.RoundToInt(s)}/5";

        /// Five star icons (the fonts have no star glyph).
        public static RectTransform StarRow(Transform parent, float value, float size)
        {
            var r = Rect("stars", parent);
            var h = HList(r, size * .12f, 0, TextAnchor.MiddleCenter); h.reverseArrangement = false;
            for (int i = 0; i < 5; i++)
            {
                bool on = i < Mathf.RoundToInt(value);
                Icon(r, on ? "star" : "star_line", on ? Theme.Gold : new Color(.6f, .6f, .6f, .6f), size).Size(size, size);
            }
            r.Size(size * 5.6f, size);
            return r;
        }
    }

    /// Small press feedback for buttons.
    public class Press : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        float target = 1, cur = 1;
        public void OnPointerDown(PointerEventData e) => target = .93f;
        public void OnPointerUp(PointerEventData e) => target = 1;
        public void OnPointerEnter(PointerEventData e) { if (!UI.Touch) target = 1.04f; }
        public void OnPointerExit(PointerEventData e) => target = 1;
        void Update() { cur = Mathf.Lerp(cur, target, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 18)); transform.localScale = Vector3.one * cur; }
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
