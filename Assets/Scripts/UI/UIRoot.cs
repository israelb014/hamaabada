using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hamaabada
{
    /// Base for every overlay panel: a dim backdrop, a card, open/close tweens and the back-button stack.
    public abstract class Panel
    {
        public RectTransform root, card;
        public CanvasGroup group;
        public bool IsOpen => root && root.gameObject.activeSelf;
        public virtual bool Dim => true;

        protected RectTransform Frame(string title, Vector2 size, Color? bg = null, bool closeButton = true)
        {
            root = UI.Rect(GetType().Name, UIRoot.I.panels).Fill();
            group = root.gameObject.AddComponent<CanvasGroup>();
            if (Dim)
            {
                var dim = UI.Img(root, new Color(0, 0, 0, .5f), null, "dim"); dim.rectTransform.Fill(); dim.raycastTarget = true;
                dim.gameObject.AddComponent<Button>().onClick.AddListener(() => UIRoot.I.Close(this));
            }
            var sh = UI.Img(root, Theme.Shadow, "shadow", "shadow"); sh.rectTransform.At(new Vector2(.5f, .5f), new Vector2(0, -6), size + new Vector2(60, 60));
            var c = UI.Img(root, bg ?? Theme.Panel, "round32", "card"); c.raycastTarget = true;
            card = c.rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, size);
            var glow = UI.Img(card, new Color(Theme.Teal.r, Theme.Teal.g, Theme.Teal.b, .10f), "glow", "glow"); glow.rectTransform.At(new Vector2(1, 1), new Vector2(60, 60), new Vector2(600, 600), new Vector2(1, 1));
            if (title != null)
            {
                var t = UI.Txt(card, title, 46, bg == Theme.Card ? Theme.TextDark : Theme.Text, TextAlignmentOptions.Right, true, "title");
                t.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(110, -96), new Vector2(-44, -24));
            }
            if (closeButton)
            {
                var cb = UI.Btn(card, null, () => UIRoot.I.Close(this), new Color(1, 1, 1, .08f), bg == Theme.Card ? Theme.TextDark : Theme.Text, 34, "close", "circle");
                ((RectTransform)cb.transform).At(new Vector2(0, 1), new Vector2(26, -26), new Vector2(70, 70), new Vector2(0, 1));
                cb.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            }
            return card;
        }

        public abstract void Build();
        public virtual void Refresh() { }
        public virtual void OnClose() { }
    }

    public class UIRoot : MonoBehaviour
    {
        public static UIRoot I;
        public Canvas canvas;
        public RectTransform safe, hud, menu, panels, popups, toasts;
        public readonly List<Panel> stack = new();
        public Hud Hud;
        public MainMenu Menu;
        RTLTMPro.RTLTextMeshPro tooltip; RectTransform tipRect;
        readonly HashSet<string> recent = new();

        public void Build()
        {
            I = this;
            var cg = new GameObject("Canvas", typeof(RectTransform));
            canvas = cg.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var sc = cg.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // phones get a smaller reference resolution, so every control is physically larger
            sc.referenceResolution = Application.isMobilePlatform ? new Vector2(1500, 844) : new Vector2(1920, 1080);
            sc.matchWidthOrHeight = .5f;
            cg.AddComponent<GraphicRaycaster>();
            if (!FindAnyObjectByType<EventSystem>())
            {
                var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
            }
            safe = UI.Rect("safe", cg.transform).Fill(); safe.gameObject.AddComponent<SafeArea>();
            hud = UI.Rect("hud", safe).Fill();
            menu = UI.Rect("menu", safe).Fill();
            panels = UI.Rect("panels", safe).Fill();
            popups = UI.Rect("popups", safe).Fill();
            toasts = UI.Rect("toasts", safe).Place(new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-560, 168), new Vector2(560, 330));
            var tv = UI.VList(toasts, 10, 0, TextAnchor.LowerCenter); tv.childForceExpandWidth = false; tv.childControlWidth = true;
            var tipBg = UI.Img(safe, new Color(.06f, .1f, .17f, .92f), "round16", "tooltip");
            tipRect = tipBg.rectTransform; tipRect.pivot = new Vector2(1, 1);
            var tol = UI.Img(tipBg.transform, new Color(1, 1, 1, .5f), "round16_line", "line"); tol.rectTransform.Fill();
            tooltip = UI.Txt(tipBg.transform, "", 26, Theme.Text, TextAlignmentOptions.Center, true); tooltip.rectTransform.Fill(14);
            tooltip.textWrappingMode = TextWrappingModes.NoWrap; tooltip.overflowMode = TextOverflowModes.Overflow;
            tipBg.gameObject.SetActive(false);
            Hud = new Hud(); Hud.Build(hud);
            Menu = new MainMenu(); Menu.Build(menu);
            hud.gameObject.SetActive(false);
        }

        public T Open<T>(T p) where T : Panel
        {
            if (p.root == null) p.Build();
            p.root.SetAsLastSibling();
            p.Refresh();
            if (!stack.Contains(p)) stack.Add(p);
            Tween.Show(p.group);
            Sound.Play("open", .5f);
            Interact.I.active = false;
            return p;
        }

        public void Close(Panel p)
        {
            if (p == null || !p.IsOpen) return;
            stack.Remove(p);
            p.OnClose();
            Tween.Hide(p.group);
            Sound.Play("close", .4f);
            UpdateInteract();
        }

        public void CloseAll() { foreach (var p in stack.ToArray()) Close(p); }

        public void UpdateInteract() => Interact.I.active = App.I.InGame && stack.Count == 0;

        /// Android back / Escape: closes the top panel; in the game opens the pause menu; on the main menu asks to quit.
        public void Back()
        {
            if (stack.Count > 0) { Close(stack[^1]); return; }
            if (App.I.InGame) { if (Workshop.I.holding != null) { Workshop.I.Hold(null); return; } Open(App.I.Pause); return; }
            Confirm("לצאת מהמשחק?", "ההתקדמות נשמרת אוטומטית.", "יציאה", () => Application.Quit(), "ביטול");
        }

        // ------------------------------------------------------------ toasts, tooltip, dialogs
        public void Toast(string text, float seconds = 2.6f)
        {
            if (string.IsNullOrEmpty(text)) return;
            var bg = UI.Img(toasts, new Color(.07f, .12f, .2f, .95f), "pill", "toast");
            var h = UI.HList(bg.transform, 12, 0, TextAnchor.MiddleCenter); h.padding = new RectOffset(28, 28, 8, 8);
            var line = UI.Img(bg.transform, Theme.Teal, "circle"); line.Size(14, 14);
            var t = UI.Txt(bg.transform, text, 24, Theme.Text, TextAlignmentOptions.Right, true);
            t.textWrappingMode = TextWrappingModes.Normal;
            var le = t.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = Mathf.Min(900, 20 + text.Length * 13);
            var cg = bg.gameObject.AddComponent<CanvasGroup>();
            Tween.Show(cg, .2f);
            StartCoroutine(Kill(cg, seconds));
            while (toasts.childCount > 2) DestroyImmediate(toasts.GetChild(0).gameObject);
        }

        System.Collections.IEnumerator Kill(CanvasGroup g, float s)
        {
            yield return new WaitForSecondsRealtime(s);
            if (g) Tween.Hide(g, .3f, () => { if (g) Destroy(g.gameObject); });
        }

        public void ToastOnce(string t) { if (recent.Add(t)) { Toast(t); StartCoroutine(Forget(t)); } }
        System.Collections.IEnumerator Forget(string t) { yield return new WaitForSecondsRealtime(3); recent.Remove(t); }

        public void Tip(string text, Vector2 screen)
        {
            if (string.IsNullOrEmpty(text) || UI.Touch) { tipRect.gameObject.SetActive(false); return; }
            tipRect.gameObject.SetActive(true);
            if (tooltip.OriginalText != text) tooltip.text = text;
            tipRect.sizeDelta = new Vector2(tooltip.preferredWidth + 34, 56);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, screen, null, out var lp);
            var rect = safe.rect;
            tipRect.anchorMin = tipRect.anchorMax = new Vector2(.5f, .5f);
            var pos = lp + new Vector2(tipRect.sizeDelta.x + 24, -18);
            pos.x = Mathf.Min(pos.x, rect.xMax - 10);
            tipRect.anchoredPosition = pos;
        }

        public void Confirm(string title, string text, string yes, Action onYes, string no = "ביטול", Action onNo = null)
        {
            var d = new Dialog(title, text, yes, onYes, no, onNo);
            Open(d);
        }
    }

    public class Dialog : Panel
    {
        readonly string title, text, yes, no; readonly Action onYes, onNo;
        public Dialog(string title, string text, string yes, Action onYes, string no, Action onNo) { this.title = title; this.text = text; this.yes = yes; this.onYes = onYes; this.no = no; this.onNo = onNo; }
        public override void Build()
        {
            var c = Frame(title, new Vector2(820, 420), Theme.Card, false);
            var t = UI.Txt(c, text, 32, Theme.TextDark, TextAlignmentOptions.TopRight); t.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(48, 130), new Vector2(-48, -120));
            var row = UI.Rect("row", c).Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(40, 34), new Vector2(-40, 120));
            UI.HList(row, 20, 0, TextAnchor.MiddleCenter);
            UI.Btn(row, yes, () => { UIRoot.I.Close(this); onYes?.Invoke(); }, Theme.Teal, Theme.TextDark, 32).Size(300, 80);
            if (no != null) UI.Btn(row, no, () => { UIRoot.I.Close(this); onNo?.Invoke(); }, Theme.H("#D9D6CE"), Theme.TextDark, 32).Size(260, 80);
        }
    }

    // ================================================================ main menu (mockup #1)
    public class MainMenu
    {
        public RectTransform root;
        public void Build(RectTransform parent)
        {
            root = parent;
            var shade = UI.Img(root, new Color(0, 0, 0, .25f), null, "shade"); shade.rectTransform.Fill();
            var glow = UI.Img(root, new Color(.2f, .82f, .76f, .08f), "glow", "glow"); glow.rectTransform.At(new Vector2(.42f, .8f), Vector2.zero, new Vector2(1400, 700));
            var title = UI.Txt(root, "המעבדה", 190, Color.white, TextAlignmentOptions.Center, true, "title");
            title.font = UI.Heavy;
            title.rectTransform.At(new Vector2(.42f, 1), new Vector2(0, -40), new Vector2(1200, 260), new Vector2(.5f, 1));
            var sh = title.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .6f); sh.effectDistance = new Vector2(4, -6);
            var sub = UI.Txt(root, "מעבדת תיקונים · רמלה", 40, Theme.Teal, TextAlignmentOptions.Center, true, "subtitle");
            sub.rectTransform.At(new Vector2(.42f, 1), new Vector2(0, -290), new Vector2(900, 60), new Vector2(.5f, 1));
            // the light card with the four buttons, on the right as in the mockup
            var cardSh = UI.Img(root, Theme.Shadow, "shadow"); cardSh.rectTransform.At(new Vector2(1, .5f), new Vector2(-50, -60), new Vector2(560, 620), new Vector2(1, .5f));
            var card = UI.Img(root, Theme.Card, "round32", "card").rectTransform.At(new Vector2(1, .5f), new Vector2(-80, -60), new Vector2(500, 560), new Vector2(1, .5f));
            card.GetComponent<Image>().raycastTarget = true;
            UI.VList(card, 26, 44, TextAnchor.MiddleCenter);
            void B(string label, Action a) { var b = UI.Btn(card, label, () => a(), Color.white, Theme.TextDark, 38, null, "round32"); b.Size(-1, 92); var o = UI.Img(b.transform, Theme.TextDark, "round16_line", "outline"); o.rectTransform.Fill(); o.GetComponent<Image>().pixelsPerUnitMultiplier = .5f; o.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; }
            B("קריירה", () => UIRoot.I.Open(new SlotsPanel()));
            B("הרכבה חופשית", () => App.I.StartFree());
            B("הגדרות", () => UIRoot.I.Open(App.I.SettingsPanel));
            B("יציאה", () => UIRoot.I.Confirm("לצאת מהמשחק?", "ההתקדמות נשמרת אוטומטית.", "יציאה", () => Application.Quit()));
            var ver = UI.Txt(root, "v" + Application.version, 24, new Color(1, 1, 1, .6f), TextAlignmentOptions.Left);
            ver.rectTransform.At(Vector2.zero, new Vector2(24, 14), new Vector2(300, 40), Vector2.zero);
        }
    }
}
