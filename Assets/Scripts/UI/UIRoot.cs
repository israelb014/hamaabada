using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hamaabada
{
    /// Base for every overlay panel: a dim backdrop, a card that never exceeds the screen, a header with a title and a
    /// close button, a body area for the content, open/close tweens and the back-button stack.
    public abstract class Panel
    {
        public RectTransform root, card, body;
        public CanvasGroup group;
        public bool IsOpen => root && root.gameObject.activeSelf && UIRoot.I.stack.Contains(this);
        public virtual bool Dim => true;
        protected bool light;

        /// `size` is the wished size on a 1920x1080 canvas; the card shrinks to the canvas it actually gets.
        protected RectTransform Frame(string title, Vector2 size, Color? bg = null, bool closeButton = true, Vector2? anchor = null)
        {
            root = UI.Rect(GetType().Name, UIRoot.I.panels).Fill();
            group = root.gameObject.AddComponent<CanvasGroup>();
            if (Dim)
            {
                var dim = UI.Img(root, new Color(.05f, .09f, .15f, .5f), null, "dim"); dim.rectTransform.Fill(); dim.raycastTarget = true;
                dim.gameObject.AddComponent<Button>().onClick.AddListener(() => UIRoot.I.Close(this));
            }
            var canvas = UIRoot.I.safe.rect.size;
            size = new Vector2(Mathf.Min(size.x, canvas.x - 32), Mathf.Min(size.y, canvas.y - 24));
            bg ??= Theme.Card;
            light = bg.Value.grayscale > .5f;
            var a = anchor ?? new Vector2(.5f, .5f);
            Vector2 pos = new Vector2(a.x == 0 ? 16 : a.x == 1 ? -16 : 0, 0);
            var sh = UI.Img(root, Theme.Shadow, "shadow", "shadow"); sh.rectTransform.At(a, pos + new Vector2(0, -6), size + new Vector2(56, 56));
            var c = UI.Img(root, bg.Value, "round32", "card"); c.raycastTarget = true;
            card = c.rectTransform.At(a, pos, size);
            float head = title != null ? (UI.Phone ? 76 : 88) : 20;
            if (title != null)
            {
                var t = UI.Txt(card, title, UI.Phone ? 36 : Theme.Title, light ? Theme.TextDark : Theme.Text, TextAlignmentOptions.Right, true, "title", true, true);
                t.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(closeButton ? 100 : 36, -head), new Vector2(-36, -12));
            }
            if (closeButton)
            {
                var cb = UI.IconBtn(card, "close", () => UIRoot.I.Close(this), 60, light ? new Color(0, 0, 0, .08f) : new Color(1, 1, 1, .1f), light ? Theme.TextDark : Theme.Text, "circle");
                ((RectTransform)cb.transform).At(new Vector2(0, 1), new Vector2(20, -(head - 60) / 2 - 6), new Vector2(60, 60), new Vector2(0, 1));
                cb.name = "close";
            }
            body = UI.Rect("body", card).Place(Vector2.zero, Vector2.one, new Vector2(28, 24), new Vector2(-28, -head - 6));
            return body;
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
        CanvasScaler scaler;
        public Image fade;

        public void Build()
        {
            I = this;
            var cg = new GameObject("Canvas", typeof(RectTransform));
            canvas = cg.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            scaler = cg.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            ApplyScale();
            cg.AddComponent<GraphicRaycaster>();
            if (!FindAnyObjectByType<EventSystem>())
            {
                var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
            }
            safe = UI.Rect("safe", cg.transform).Fill(); safe.gameObject.AddComponent<SafeArea>();
            Canvas.ForceUpdateCanvases();
            hud = UI.Rect("hud", safe).Fill();
            menu = UI.Rect("menu", safe).Fill();
            panels = UI.Rect("panels", safe).Fill();
            popups = UI.Rect("popups", safe).Fill();
            toasts = UI.Rect("toasts", safe).Place(new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(-480, UI.Phone ? 132 : 150), new Vector2(480, 380));
            var tv = UI.VList(toasts, 8, 0, TextAnchor.LowerCenter); tv.childForceExpandWidth = false; tv.childControlWidth = true;
            var tipBg = UI.Img(safe, new Color(.05f, .09f, .16f, .95f), "round16", "tooltip");
            tipRect = tipBg.rectTransform; tipRect.pivot = new Vector2(0, 1);
            var tol = UI.Img(tipBg.transform, new Color(1, 1, 1, .35f), "round16_line", "line"); tol.rectTransform.Fill();
            tooltip = UI.Txt(tipBg.transform, "", 24, Theme.Text, TextAlignmentOptions.Center, true, "tip", false, true); tooltip.rectTransform.Fill(12);
            tooltip.overflowMode = TextOverflowModes.Overflow;
            tipBg.gameObject.SetActive(false);
            Hud = new Hud(); Hud.Build(hud);
            Menu = new MainMenu(); Menu.Build(menu);
            hud.gameObject.SetActive(false);
            fade = UI.Img(cg.transform, new Color(.03f, .05f, .09f, 1), null, "fade"); fade.rectTransform.Fill();
            Tween.Run(Tween.Anim(.6f, t => { if (fade) fade.color = new Color(.03f, .05f, .09f, 1 - t); }, () => fade.gameObject.SetActive(false)));
        }

        /// PC lays out on a 1080-high canvas, phones on a 780-high one so every control is physically larger.
        /// Narrower-than-16:9 windows match the width instead, so nothing falls off the sides.
        public void ApplyScale()
        {
            float h = (UI.Phone ? 780 : 1080) / Mathf.Clamp(App.I.Settings.uiScale, .8f, 1.3f);
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            scaler.referenceResolution = new Vector2(h * 16 / 9f, h);
            scaler.matchWidthOrHeight = aspect < 16 / 9f ? 0 : 1;
        }

        int lastW, lastH;
        void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH) { lastW = Screen.width; lastH = Screen.height; ApplyScale(); }
        }

        /// Blink to black and back, for scene changes (menu to bench, next day).
        public void FadeThrough(Action mid, float dur = .28f)
        {
            fade.gameObject.SetActive(true); fade.transform.SetAsLastSibling();
            Tween.Run(Tween.Anim(dur, t => fade.color = new Color(.03f, .05f, .09f, t), () =>
            {
                mid?.Invoke();
                Tween.Run(Tween.Anim(dur * 1.4f, t => fade.color = new Color(.03f, .05f, .09f, 1 - t), () => fade.gameObject.SetActive(false)));
            }));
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
            Tip(null, default);
            if (!App.I.InGame && p.Dim) menu.gameObject.SetActive(false);   // the title and menu buttons do not show through a panel
            return p;
        }

        public void Close(Panel p)
        {
            if (p == null || !stack.Contains(p)) return;
            stack.Remove(p);
            p.OnClose();
            Tween.Hide(p.group);
            Sound.Play("close", .4f);
            UpdateInteract();
            if (App.I.InGame) Hud.Refresh();
            else if (stack.Count == 0) menu.gameObject.SetActive(true);
        }

        public void CloseAll() { foreach (var p in stack.ToArray()) Close(p); }

        public void UpdateInteract() => Interact.I.active = App.I.InGame && stack.Count == 0;

        /// Android back / Escape: closes the top panel; in the game puts the held part back, then opens the pause menu; on the main menu asks to quit.
        public void Back()
        {
            if (stack.Count > 0) { Close(stack[^1]); return; }
            if (App.I.InGame) { if (Workshop.I.holding != null) { Workshop.I.Hold(null); Sound.Play("close", .4f); return; } Open(App.I.Pause); return; }
            Confirm("לצאת מהמשחק?", "ההתקדמות נשמרת אוטומטית.", "יציאה", () => Application.Quit(), "ביטול");
        }

        // ------------------------------------------------------------ toasts, tooltip, dialogs
        public string LastToast;
        public void Toast(string text, float seconds = 2.6f)
        {
            if (string.IsNullOrEmpty(text)) return;
            LastToast = text;
            // the same message twice in a row only restarts its timer
            for (int i = 0; i < toasts.childCount; i++) { var c = toasts.GetChild(i); if (c.name == "toast:" + text && c.gameObject.activeSelf) return; }
            var bg = UI.Img(toasts, new Color(.05f, .09f, .16f, .96f), "round16", "toast:" + text);
            var h = UI.HList(bg.transform, 12, 0, TextAnchor.MiddleCenter); h.padding = new RectOffset(22, 22, 10, 10);
            var dot = UI.Img(bg.transform, Theme.Teal, "circle"); dot.Size(12, 12);
            var t = UI.Para(bg.transform, text, UI.Phone ? 24 : 23, Theme.Text, TextAlignmentOptions.Right, true);
            float w = Mathf.Min(860, t.GetPreferredValues(text, 860, 0).x + 4);
            t.Size(w, -1);
            var cg = bg.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false;
            Tween.Show(cg, .2f);
            StartCoroutine(Kill(cg, seconds));
            int n = 0; for (int i = toasts.childCount - 1; i >= 0; i--) if (++n > 3) { var old = toasts.GetChild(i).gameObject; old.SetActive(false); Destroy(old); }
        }

        System.Collections.IEnumerator Kill(CanvasGroup g, float s)
        {
            yield return new WaitForSecondsRealtime(s);
            if (g) Tween.Hide(g, .3f, () => { if (g) Destroy(g.gameObject); });
        }

        public void ClearToasts() { for (int i = toasts.childCount - 1; i >= 0; i--) Destroy(toasts.GetChild(i).gameObject); }

        public void ToastOnce(string t) { if (recent.Add(t)) { Toast(t); StartCoroutine(Forget(t)); } }
        System.Collections.IEnumerator Forget(string t) { yield return new WaitForSecondsRealtime(3); recent.Remove(t); }

        public void Tip(string text, Vector2 screen)
        {
            if (string.IsNullOrEmpty(text) || UI.Touch) { if (tipRect.gameObject.activeSelf) tipRect.gameObject.SetActive(false); return; }
            tipRect.gameObject.SetActive(true);
            if (tooltip.OriginalText != text) tooltip.text = text;
            var rect = safe.rect;
            float w = Mathf.Min(tooltip.preferredWidth + 30, rect.width * .6f);
            tipRect.sizeDelta = new Vector2(w, 50);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, screen, null, out var lp);
            tipRect.anchorMin = tipRect.anchorMax = new Vector2(.5f, .5f);
            var pos = lp + new Vector2(22, -20);
            pos.x = Mathf.Clamp(pos.x, rect.xMin + 8, rect.xMax - w - 8);
            pos.y = Mathf.Clamp(pos.y, rect.yMin + 58, rect.yMax - 8);
            tipRect.anchoredPosition = pos;
        }

        public void Confirm(string title, string text, string yes, Action onYes, string no = "ביטול", Action onNo = null)
        {
            var d = new Dialog(title, text, yes, onYes, no, onNo);
            Open(d);
        }

        // ------------------------------------------------------------ layout lint (for the audits)
        /// Finds text that is clipped or shrunk hard, controls that fall off the screen, and sibling controls that overlap.
        public List<string> Lint(string screen)
        {
            var issues = new List<string>();
            Canvas.ForceUpdateCanvases();
            var bounds = new Rect(0, 0, Screen.width, Screen.height);
            var corners = new Vector3[4];
            Rect ScreenRect(RectTransform r) { r.GetWorldCorners(corners); return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y); }
            string Path(Transform t) { var s = t.name; int n = 0; while (t.parent && n++ < 4) { t = t.parent; s = t.name + "/" + s; } return s; }
            bool Visible(Component c)
            {
                if (!c.gameObject.activeInHierarchy) return false;
                foreach (var g in c.GetComponentsInParent<CanvasGroup>()) if (g.alpha < .5f) return false;
                // inside a scroll view only what the viewport shows counts
                var mask = c.GetComponentInParent<RectMask2D>();
                if (mask) { var m = ScreenRect(mask.rectTransform); var r = ScreenRect((RectTransform)c.transform); if (!m.Overlaps(r)) return false; }
                return true;
            }
            foreach (var t in canvas.GetComponentsInChildren<TMP_Text>(false))
            {
                if (!Visible(t) || string.IsNullOrEmpty(t.text) || t.color.a < .05f || t.name is "preview" or "tip") continue;
                t.ForceMeshUpdate();
                var r = ScreenRect(t.rectTransform);
                string sample = t is RTLTMPro.RTLTextMeshPro rt ? rt.OriginalText : t.text;
                if (sample.Length > 28) sample = sample.Substring(0, 28);
                bool inMask = t.GetComponentInParent<RectMask2D>();
                if (t.isTextTruncated || (t.overflowMode == TextOverflowModes.Ellipsis && t.isTextOverflowing)) issues.Add($"{screen}: text clipped \"{sample}\" at {Path(t.transform)}");
                else if (t.enableAutoSizing && t.fontSize < t.fontSizeMax * .72f && t.fontSize < 17) issues.Add($"{screen}: text shrunk to {t.fontSize:0} \"{sample}\" at {Path(t.transform)}");
                if (!inMask && (r.xMin < -2 || r.yMin < -2 || r.xMax > bounds.width + 2 || r.yMax > bounds.height + 2) && r.width > 1) issues.Add($"{screen}: text off screen \"{sample}\" at {Path(t.transform)}");
                // text taller or wider than the box it sits in spills over its neighbours
                if (t.overflowMode == TextOverflowModes.Overflow && !t.enableAutoSizing)
                {
                    var pv = t.GetPreferredValues(t.text, t.rectTransform.rect.width, 0);
                    if (pv.y > t.rectTransform.rect.height + 6 && t.rectTransform.rect.height > 1 && !t.GetComponentInParent<ContentSizeFitter>()) issues.Add($"{screen}: text overflows its box \"{sample}\" at {Path(t.transform)}");
                }
            }
            // interactive controls: on screen, and not overlapping another control that is not their parent or child
            var controls = canvas.GetComponentsInChildren<Selectable>(false).Where(c => Visible(c) && c.interactable && c.name != "dim").ToList();
            var topPanel = stack.Count > 0 ? stack[^1].root : null;
            if (topPanel) controls = controls.Where(c => c.transform.IsChildOf(topPanel)).ToList();
            // a control inside a scrolling list only takes the part of the screen its mask lets through
            Rect Clipped(Selectable c)
            {
                var r = ScreenRect((RectTransform)c.transform);
                var m = c.GetComponentInParent<RectMask2D>(); if (!m) return r;
                var mr = ScreenRect((RectTransform)m.transform);
                float x0 = Mathf.Max(r.xMin, mr.xMin), y0 = Mathf.Max(r.yMin, mr.yMin), x1 = Mathf.Min(r.xMax, mr.xMax), y1 = Mathf.Min(r.yMax, mr.yMax);
                return x1 > x0 && y1 > y0 ? Rect.MinMaxRect(x0, y0, x1, y1) : new Rect(r.x, r.y, 0, 0);
            }
            var full = controls.Select(c => ScreenRect((RectTransform)c.transform)).ToList();
            var rects = controls.Select(Clipped).ToList();
            for (int i = 0; i < controls.Count; i++)
            {
                var a = rects[i];
                bool masked = controls[i].GetComponentInParent<RectMask2D>();
                if (!masked && (a.xMin < -2 || a.yMin < -2 || a.xMax > bounds.width + 2 || a.yMax > bounds.height + 2)) issues.Add($"{screen}: control off screen {Path(controls[i].transform)}");
                float min = UI.Phone ? 40 : 30;
                if (full[i].height * (1080f / Screen.height) < min - 1 && full[i].width > 4 && !(controls[i] is Scrollbar)) issues.Add($"{screen}: control too small ({a.width:0}x{a.height:0}) {Path(controls[i].transform)}");
                for (int k = i + 1; k < controls.Count; k++)
                {
                    if (controls[i].transform.IsChildOf(controls[k].transform) || controls[k].transform.IsChildOf(controls[i].transform)) continue;
                    if (controls[i] is Scrollbar || controls[k] is Scrollbar || controls[i] is ScrollRect || controls[k] is ScrollRect) continue;
                    var b = rects[k];
                    float ox = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), oy = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
                    if (ox > 6 && oy > 6) issues.Add($"{screen}: controls overlap {Path(controls[i].transform)} and {Path(controls[k].transform)}");
                }
            }
            // text over text
            var texts = canvas.GetComponentsInChildren<TMP_Text>(false).Where(t => Visible(t) && !(t.name is "preview" or "tip") && !string.IsNullOrEmpty(t.text) && t.color.a > .05f && (!topPanel || t.transform.IsChildOf(topPanel))).ToList();
            var trs = texts.Select(t => { var b = t.textBounds; var r = t.rectTransform; var wc = r.TransformPoint(b.center); var ws = r.TransformVector(b.size); return new Rect(wc.x - Mathf.Abs(ws.x) / 2, wc.y - Mathf.Abs(ws.y) / 2, Mathf.Abs(ws.x), Mathf.Abs(ws.y)); }).ToList();
            for (int i = 0; i < texts.Count; i++)
                for (int k = i + 1; k < texts.Count; k++)
                {
                    if (trs[i].width < 2 || trs[k].width < 2) continue;
                    float ox = Mathf.Min(trs[i].xMax, trs[k].xMax) - Mathf.Max(trs[i].xMin, trs[k].xMin), oy = Mathf.Min(trs[i].yMax, trs[k].yMax) - Mathf.Max(trs[i].yMin, trs[k].yMin);
                    if (ox > 8 && oy > Mathf.Min(trs[i].height, trs[k].height) * .45f && oy > 6)
                    {
                        // the search box keeps a hidden raw text under the shown one
                        if (texts[i].color.a < .05f || texts[k].color.a < .05f || texts[i].transform.parent == texts[k].transform.parent && texts[i].transform.parent.name == "area") continue;
                        string A = texts[i] is RTLTMPro.RTLTextMeshPro r1 ? r1.OriginalText : texts[i].text, B = texts[k] is RTLTMPro.RTLTextMeshPro r2 ? r2.OriginalText : texts[k].text;
                        issues.Add($"{screen}: text overlaps \"{(A.Length > 20 ? A.Substring(0, 20) : A)}\" and \"{(B.Length > 20 ? B.Substring(0, 20) : B)}\"");
                    }
                }
            return issues.Distinct().ToList();
        }
    }

    public class Dialog : Panel
    {
        readonly string title, text, yes, no; readonly Action onYes, onNo;
        public Dialog(string title, string text, string yes, Action onYes, string no, Action onNo) { this.title = title; this.text = text; this.yes = yes; this.onYes = onYes; this.no = no; this.onNo = onNo; }
        public override void Build()
        {
            var b = Frame(title, new Vector2(820, 400), Theme.Card, false);
            UI.VList(b, 16, 0, TextAnchor.UpperCenter);
            var t = UI.Txt(b, text, 30, Theme.TextDark, TextAlignmentOptions.TopRight); t.Flex(1, 1);
            var row = UI.Row(b, UI.Phone ? 84 : 76, 18, TextAnchor.MiddleCenter);
            UI.Btn(row, yes, () => { UIRoot.I.Close(this); onYes?.Invoke(); }, Theme.Teal, Theme.TextDark, 30).Size(300, UI.Phone ? 80 : 72);
            if (no != null) UI.Btn(row, no, () => { UIRoot.I.Close(this); onNo?.Invoke(); }, Theme.Soft, Theme.TextDark, 30).Size(260, UI.Phone ? 80 : 72);
        }
    }

    // ================================================================ main menu
    public class MainMenu
    {
        public RectTransform root;
        RTLTMPro.RTLTextMeshPro cont;
        public void Build(RectTransform parent)
        {
            root = parent;
            // a soft dark band behind the title and the buttons keeps them readable over the bright lab
            var band = UI.Img(root, new Color(.04f, .07f, .12f, .55f), null, "band"); band.rectTransform.Place(new Vector2(1, 0), new Vector2(1, 1), new Vector2(UI.Phone ? -560 : -640, 0), Vector2.zero);
            var edge = UI.Img(root, new Color(.04f, .07f, .12f, .55f), "fade_h", "edge"); edge.rectTransform.Place(new Vector2(1, 0), new Vector2(1, 1), new Vector2(UI.Phone ? -760 : -900, 0), new Vector2(UI.Phone ? -560 : -640, 0));
            var col = UI.Rect("col", root).Place(new Vector2(1, 0), new Vector2(1, 1), new Vector2(UI.Phone ? -520 : -590, 30), new Vector2(UI.Phone ? -40 : -60, -30));
            var v = UI.VList(col, UI.Phone ? 14 : 18, 0, TextAnchor.MiddleCenter);
            var title = UI.Txt(col, "המעבדה", UI.Phone ? 110 : 140, Color.white, TextAlignmentOptions.Center, true, "title", true, true);
            title.font = UI.Heavy; title.Size(-1, UI.Phone ? 120 : 150);
            var sub = UI.Txt(col, "מעבדת תיקונים · רמלה", UI.Phone ? 30 : 36, Theme.Teal, TextAlignmentOptions.Center, true, "subtitle", true, true); sub.Size(-1, UI.Phone ? 40 : 48);
            UI.Rect("gap", col).Size(-1, UI.Phone ? 6 : 20);
            float bh = UI.Phone ? 78 : 86;
            Button B(string label, string icon, Action a, bool primary = false)
            {
                var b = UI.Btn(col, label, () => a(), primary ? Theme.Teal : Theme.Card, Theme.TextDark, UI.Phone ? 32 : 36, icon, "round16"); b.Size(-1, bh);
                return b;
            }
            B("קריירה", "play", () => UIRoot.I.Open(new SlotsPanel()), true);
            B("הרכבה חופשית", "chip", () => App.I.StartFree());
            B("הגדרות", "settings", () => UIRoot.I.Open(App.I.SettingsPanel));
            if (!Application.isMobilePlatform) B("יציאה", "exit", () => UIRoot.I.Confirm("לצאת מהמשחק?", "ההתקדמות נשמרת אוטומטית.", "יציאה", () => Application.Quit()));
            var ver = UI.Txt(root, "גרסה " + Application.version, 22, new Color(1, 1, 1, .8f), TextAlignmentOptions.Left, false, "version", false, true);
            ver.rectTransform.At(Vector2.zero, new Vector2(20, 12), new Vector2(300, 34), Vector2.zero);
            ver.outlineWidth = .2f; ver.outlineColor = new Color32(0, 0, 0, 200);
        }
    }
}
