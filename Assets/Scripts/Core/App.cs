using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hamaabada
{
    /// Boots the game and glues the systems together: settings, quality, sound, the lab, the bench workshop, the UI and the career.
    public class App : MonoBehaviour
    {
        public static App I;
        public Settings Settings = new();
        public Career Career;
        public bool InGame;
        public int LastBench;
        public Workshop Work; public Interact Input_; public Lab Lab; public UIRoot UIR; public Updater Updater;
        public ShopPanel Shop = new(); public InventoryPanel Inventory = new(); public PhonePanel Phone = new(); public UpgradesPanel Upgrades = new();
        public DiagPanel Diag = new(); public SettingsPanel SettingsPanel = new(); public PausePanel Pause = new();
        public Hud Hud => UIR.Hud;
        DeviceView demo;
        float saveT;
        ColorAdjustments exposure; float baseExposure;
        public static float BootSeconds;   // launch to main menu, for the audits

        static string SettingsPath => Path.Combine(Application.persistentDataPath, "settings.json");
        public static bool TestRun => Probe.Args.Any(a => a is "-testflow" or "-shots" or "-tiertest" or "-flicker" or "-audit" or "-bot" or "-perf" or "-strings");

        void Awake()
        {
            I = this;
            try { if (File.Exists(SettingsPath)) Settings = JsonUtility.FromJson<Settings>(File.ReadAllText(SettingsPath)) ?? new Settings(); } catch { Settings = new Settings(); }
            if (Settings.brightness <= 0 && Settings.ambience <= 0) { Settings.brightness = .5f; Settings.ambience = .6f; Settings.assistant = true; Settings.autoFocus = true; Settings.haptics = true; Settings.uiScale = 1; }   // file from 1.0.0
            if (Settings.quality < 0) { Settings.quality = QualityTier.Auto(); SaveSettings(); Debug.Log($"QUALITY auto tier {Settings.quality} (ram {SystemInfo.systemMemorySize}MB, gpu {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsMemorySize}MB)"); }
            if (Probe.Has("-tier")) Settings.quality = int.Parse(Probe.Arg("-tier"));   // tests force a quality tier without saving it
            QualityTier.Apply(Settings.quality);
            if (!Application.isMobilePlatform && Settings.width > 0 && !TestRun) Screen.SetResolution(Settings.width, Settings.height, Settings.fullscreen);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Sound.Init(gameObject);
            Work = gameObject.AddComponent<Workshop>();
            Input_ = gameObject.AddComponent<Interact>();
            Lab = gameObject.AddComponent<Lab>();
            Updater = gameObject.AddComponent<Updater>();
            var cam = Camera.main; if (!cam.GetComponent<CameraRig>()) cam.gameObject.AddComponent<CameraRig>();
            SetupExposure();
            UIR = gameObject.AddComponent<UIRoot>(); UIR.Build();
            Work.Init();
            Lab.Init();
            ToMenu();
            BootSeconds = Time.realtimeSinceStartup;
            Debug.Log($"BOOT menu ready after {BootSeconds:0.00}s");
            if (!TestRun || Probe.Has("-updatecheck"))
                StartCoroutine(Updater.Check(v => UIR.Confirm("יש גרסה חדשה. לעדכן?", $"גרסה {v.TrimStart('v')} זמינה להורדה. אצלך מותקנת גרסה {Application.version}", "עדכן", () => StartCoroutine(DoUpdate()), "לא עכשיו", () => { Settings.skipVersion = v; SaveSettings(); })));
            gameObject.AddComponent<SelfTest>();
        }

        /// The brightness slider drives a post-exposure offset on its own global volume, on top of the scene's grading.
        void SetupExposure()
        {
            var g = new GameObject("BrightnessVolume");
            var v = g.AddComponent<Volume>(); v.isGlobal = true; v.priority = 10;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            exposure = prof.Add<ColorAdjustments>(true);
            var scene = FindObjectsByType<Volume>(FindObjectsInactive.Exclude).FirstOrDefault(x => x != v && x.sharedProfile && x.sharedProfile.TryGet<ColorAdjustments>(out _));
            if (scene && scene.sharedProfile.TryGet<ColorAdjustments>(out var sc)) baseExposure = sc.postExposure.value;
            v.sharedProfile = prof;
            ApplyBrightness();
        }

        public void ApplyBrightness()
        {
            if (!exposure) return;
            // 0.5 is the calibrated picture; the ends are about one stop darker or brighter
            exposure.postExposure.Override(baseExposure + (QualityTier.Mobile ? .3f : 0) + (Settings.brightness - .5f) * 2f);
        }

        IEnumerator DoUpdate()
        {
            var info = new InfoPanel("מוריד עדכון...", "0%", "download", null);
            UIR.Open(info);
            yield return Updater.Install(p => info.textLabel.text = Mathf.RoundToInt(p * 100) + "%", err => { UIR.Close(info); Toast(err, 5); });
            if (!string.IsNullOrEmpty(Updater.Downloaded)) { UIR.Close(info); AskInstall(); }
        }

        /// Android: the update is downloaded; the player presses "install" (again, after allowing installs from this app).
        void AskInstall()
        {
            UIR.Confirm("העדכון ירד", "לחץ 'התקן'. אם אנדרואיד מבקש לאשר התקנה מהמשחק: אשר, חזור לכאן ולחץ שוב 'התקן'.", "התקן", () =>
            {
                if (!Updater.InstallDownloaded()) Toast("אשר 'התקנה ממקור זה' ואז חזור למשחק", 5);
                StartCoroutine(AskAgain());
            }, "לא עכשיו", () => { });
        }
        IEnumerator AskAgain() { yield return new WaitForSecondsRealtime(1.5f); AskInstall(); }

        public void SaveSettings() { try { File.WriteAllText(SettingsPath, JsonUtility.ToJson(Settings)); } catch { } }

        public void Toast(string t, float s = 2.6f) => UIR.Toast(t, s);
        public void ToastOnce(string t) => UIR.ToastOnce(t);

        // ------------------------------------------------------------ flow
        public void ToMenu()
        {
            if (Career != null && !Career.Free) Career.Save();
            InGame = false; Career = null;
            if (UIR.toasts) UIR.ClearToasts();
            Work.Clear(); Work.holding = null; Work.tool = Tool.Hand;
            UIR.menu.gameObject.SetActive(true); UIR.Hud.Show(false);
            Input_.active = false;
            CameraRig.I.menu = true;
            Lab.Apply();
            // a finished PC on the bench for the backdrop, lights on
            if (demo) Destroy(demo.gameObject);
            var tmp = new SaveData();
            var d = Jobs.NewDevice(tmp, "pc", 4); d.dust = 0;
            demo = DeviceView.Create(d, Work.anchors[0]);
            demo.SetPower(true); demo.Load = .2f;
            Sound.Hum(false); Sound.Scene(false);
        }

        void EnterGame()
        {
            if (demo) { Destroy(demo.gameObject); demo = null; }
            UIR.ClearToasts();
            InGame = true;
            UIR.menu.gameObject.SetActive(false); UIR.Hud.Show(true);
            Career.Changed += () => { UIR.Hud.Refresh(); };
            Career.Toast += t => Toast(t);
            Career.LevelUp += lvl =>
            {
                Sound.Play("levelup");
                var unlocks = Career.Unlocks(lvl);
                UIR.Open(new InfoPanel($"עלית לרמה {lvl}!", unlocks.Count > 0 ? string.Join("\n", unlocks) : "כל הכבוד, ממשיכים", "upgrade"));
                Lab.Apply(); UIR.Hud.BuildTools();
            };
            Lab.Apply();
            Work.Sync();
            int b = !string.IsNullOrEmpty(Career.S.bench[0]) ? 0 : !string.IsNullOrEmpty(Career.S.bench[1]) && Career.Has("bench2") ? 1 : 0;
            Work.FocusBench(b, true);
            UIR.UpdateInteract();
            UIR.Hud.Refresh(); UIR.Hud.BuildTools();
            Sound.Scene(true);
        }

        public void StartCareer(int slot, bool fresh)
        {
            var c = fresh ? Career.New(slot, false) : Career.Load(slot);
            if (c == null) { Toast("השמירה פגומה ולא נטענה"); return; }
            Career = c;
            Career.Unlocked += a => { Sound.Play("found"); Toast($"הישג חדש: {a.name}", 4); };
            if (fresh) Career.Save();
            EnterGame();
            if (fresh) UIR.Open(new InfoPanel("ברוכים הבאים למעבדה!", "פתחת מעבדת תיקונים קטנה ברמלה.\nהזמנות מגיעות לטלפון: מקבלים עבודה, מתקנים את המכשיר ומחזירים ללקוח.\nעוזר ההרכבה שמשמאל מראה בכל רגע מה הצעד הבא.", "home", "יוצאים לדרך"));
        }

        public void StartFree()
        {
            Career = Career.New(0, true);
            EnterGame();
            Tutorial("free", "הרכבה חופשית", "כסף בלתי מוגבל וכל החלקים פתוחים.\nפותחים את המלאי, לוקחים חלק ביד ומניחים אותו במקום שמאיר בירוק. כל חלק מהדקים בברגים ומחברים בכבלים, כמו במציאות.\nעוזר ההרכבה מוביל שלב אחרי שלב.");
        }

        /// First-time explanation for a device category (or a mode). Shown once per save; can be switched off in the settings.
        public void Tutorial(string key, string title, string text)
        {
            if (!Settings.hints || Career == null || TestRun) return;
            if (Career.S.hintsSeen.Contains(key)) return;
            Career.S.hintsSeen.Add(key);
            UIR.Open(new InfoPanel(title, text, "info", "הבנתי"));
        }

        public void CategoryTutorial(Cat cat)
        {
            switch (cat)
            {
                case Cat.Desktop: Tutorial("cat_pc", "מחשב נייח", "1. משחררים את ארבעת ברגי האצבע ומחליקים את פנל הזכוכית הצידה.\n2. כל חלק מוחזק בברגים, בתפסים או בכבלים. משחררים אותם ורק אז מוציאים את החלק.\n3. בסוף מחזירים הכול, סוגרים את הפנל ומבריגים."); break;
                case Cat.Laptop: Tutorial("cat_laptop", "מחשב נייד", "1. הופכים את המחשב ומשחררים את שמונת ברגי המכסה התחתון.\n2. קודם כול מנתקים את מחבר הסוללה. רכיב שיוצא כשהסוללה מחוברת נשרף.\n3. מקלדת ומסך מחליפים מהצד העליון, אחרי שהסוללה מנותקת."); break;
                case Cat.Console: Tutorial("cat_console", "קונסולת משחק", "1. ארבעה ברגים מחזיקים את המעטפת העליונה.\n2. המאוורר מכסה את גוף הקירור: מנתקים את הכבל שלו, משחררים ברגים ומוציאים.\n3. שקע ה-HDMI מולחם ללוח. מחזיקים עליו את המלחם כדי לשחרר, וכדי להלחים את החדש."); break;
                case Cat.Controller: Tutorial("cat_pad", "בקר משחק", "ארבעה ברגים פותחים את המעטפת. מודולי הסטיק מולחמים ללוח: מלחם לשחרור, חלק חדש, ומלחם שוב."); break;
                case Cat.Phone: Tutorial("cat_phone", "טלפון חכם", "1. מחממים את המסך באקדח החום עד שהדבק מתרכך, ופותחים אותו על הציר.\n2. משחררים את חמשת ברגי לוחית המגן ומוציאים אותה.\n3. מנתקים את מחבר הסוללה לפני כל דבר אחר. קצר חשמלי שורף את החלק ועולה ₪150.\n4. את הסוללה משחררים במשיכת פסי הדבק."); break;
            }
        }

        public void FreeDevice(string id, bool empty)
        {
            var s = Career.S;
            foreach (var old in s.devices.Where(d => d.owner == "free").ToList()) s.devices.Remove(old);
            DeviceState dev;
            if (id == "pc" && empty) dev = Jobs.EmptyCase(s, true);
            else { dev = Jobs.NewDevice(s, id, 4); dev.dust = 0; }
            dev.owner = "free";
            s.devices.Add(dev); s.bench[0] = dev.uid; s.bench[1] = null;
            LastBench = 0;
            Work.Sync(); Work.FocusBench(0, true);
            CategoryTutorial(dev.D.cat);
        }

        public void OnAccepted(Job j)
        {
            var d = Career.Device(j.device);
            if (Career.S.bench.Contains(d.uid)) { Work.Sync(); int i = System.Array.IndexOf(Career.S.bench, d.uid); Work.FocusBench(i, true); }
            else { Work.Sync(); Toast("אין שולחן פנוי: המכשיר מחכה. פנה שולחן ושים אותו מההזמנות", 4); }
            Toast($"המכשיר של {j.customer} הגיע למעבדה");
            CategoryTutorial(j.cat);
        }

        public void PutOnBench(DeviceState d)
        {
            int b = Work.bench;
            if (b >= Career.BenchCount) b = 0;
            // prefer an empty bench over swapping out the current device
            for (int i = 0; i < Career.BenchCount; i++) if (string.IsNullOrEmpty(Career.S.bench[i]) || Career.Device(Career.S.bench[i]) == null) { b = i; break; }
            Career.PutOnBench(b, d);
            Work.Sync(); Work.FocusBench(b, true);
        }

        public void ReturnJob()
        {
            if (Career.Free) { UIR.Open(new FreeDevicePanel()); return; }
            var job = Work.JobNow; if (job == null) return;
            if (Work.View.Powered) { Toast("קודם מכבים את המכשיר"); Sound.Play("deny"); return; }
            var why = Rules.NotClosed(Work.Dev);
            if (why != null) { Toast("אי אפשר להחזיר עדיין: " + why, 3.5f); Sound.Play("deny"); Hud.FocusStep(true); return; }
            var open = job.faults.Where(f => !Rules.FaultFixed(Work.Dev, f)).ToList();
            string warn = open.Count > 0 ? $"שים לב: עדיין לא בוצע: {string.Join(", ", open.Select(Rules.FaultName))}. הלקוח ישלם רק חלק מהסכום." : $"{job.customer} יקבל את המכשיר ויבדוק אותו.";
            UIR.Confirm("להחזיר ללקוח?", warn, "החזר", () =>
            {
                var o = Career.Return(job);
                Sound.Play(o.stars >= 4 ? "coin" : "deny"); Haptics.Medium();
                Work.Sync(); Work.FocusBench(Work.bench, true);
                UIR.Open(new ResultPanel(job, o));
            });
        }

        public void EndDayAsk()
        {
            int open = Career.S.jobs.Count(j => j.status == "accepted");
            UIR.Confirm($"לסיים את יום {Career.S.day}?", open > 0 ? $"יש {open} עבודות פתוחות. הן יחכו למחר. הזמנות מהחנות יגיעו בבוקר." : "הזמנות מהחנות יגיעו בבוקר ולקוחות חדשים ישלחו הודעות.", "סיום יום", () =>
            {
                UIR.CloseAll();
                UIR.FadeThrough(() =>
                {
                    foreach (var v in Work.views) if (v && v.Powered) v.SetPower(false);
                    var (inc, exp, arrived) = Career.EndDay();
                    Work.Sync(); Hud.Refresh();
                    Sound.Play("morning");
                    UIR.Open(new InfoPanel($"בוקר טוב! יום {Career.S.day}", $"אתמול: הכנסות {UI.Money(inc)} · הוצאות {UI.Money(exp)}\n{(arrived > 0 ? (arrived == 1 ? "הגיע חלק אחד מהחנות. " : $"הגיעו {arrived} חלקים מהחנות. ") : "")}יש הודעות חדשות בהזמנות.{(Career.S.eventToday != null ? "\n\nהיום: " + Jobs.EventName(Career.S.eventToday) : "")}", Career.S.eventToday != null ? "star" : "clock"));
                }, .4f);
            });
        }

        void Update()
        {
            Sound.Tick();
            UIR.Hud.Tick();
            if (Input.GetKeyDown(KeyCode.Escape)) UIR.Back();
            bool hum = Work.views.Any(v => v && v.Powered) || (!InGame && demo);
            Sound.Hum(hum);
            if (InGame && Career != null && !Career.Free) { Career.S.played += Time.unscaledDeltaTime; saveT += Time.unscaledDeltaTime; if (saveT > 90) { saveT = 0; Career.Save(); } }
        }

        void OnApplicationPause(bool p) { if (p && Career != null) Career.Save(); if (p) SaveSettings(); }
        void OnApplicationQuit() { if (Career != null) Career.Save(); SaveSettings(); }
    }
}
