using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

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

        static string SettingsPath => Path.Combine(Application.persistentDataPath, "settings.json");

        void Awake()
        {
            I = this;
            try { if (File.Exists(SettingsPath)) Settings = JsonUtility.FromJson<Settings>(File.ReadAllText(SettingsPath)) ?? new Settings(); } catch { Settings = new Settings(); }
            if (Settings.quality < 0) { Settings.quality = QualityTier.Auto(); SaveSettings(); Debug.Log($"QUALITY auto tier {Settings.quality} (ram {SystemInfo.systemMemorySize}MB, gpu {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsMemorySize}MB)"); }
            QualityTier.Apply(Settings.quality);
            if (!Application.isMobilePlatform && Settings.width > 0) Screen.SetResolution(Settings.width, Settings.height, Settings.fullscreen);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Sound.Init(gameObject);
            Work = gameObject.AddComponent<Workshop>();
            Input_ = gameObject.AddComponent<Interact>();
            Lab = gameObject.AddComponent<Lab>();
            Updater = gameObject.AddComponent<Updater>();
            var cam = Camera.main; if (!cam.GetComponent<CameraRig>()) cam.gameObject.AddComponent<CameraRig>();
            UIR = gameObject.AddComponent<UIRoot>(); UIR.Build();
            Work.Init();
            Lab.Init();
            ToMenu();
            if (!System.Environment.GetCommandLineArgs().Any(a => a.StartsWith("-test") || a == "-shots" || a == "-tiertest"))
                StartCoroutine(Updater.Check(v => UIR.Confirm("יש גרסה חדשה – לעדכן?", $"גרסה {v.TrimStart('v')} זמינה (מותקנת {Application.version}).", "עדכן", () => StartCoroutine(DoUpdate()), "לא עכשיו", () => { Settings.skipVersion = v; SaveSettings(); })));
            gameObject.AddComponent<SelfTest>();
        }

        IEnumerator DoUpdate()
        {
            var info = new InfoPanel("מוריד עדכון...", "0%", "download");
            UIR.Open(info);
            var txt = info.root.GetComponentsInChildren<RTLTMPro.RTLTextMeshPro>().Last(t => t.OriginalText == "0%");
            yield return Updater.Install(p => txt.text = Mathf.RoundToInt(p * 100) + "%", err => { UIR.Close(info); Toast(err, 5); });
        }

        public void SaveSettings() { try { File.WriteAllText(SettingsPath, JsonUtility.ToJson(Settings)); } catch { } }

        public void Toast(string t, float s = 2.6f) => UIR.Toast(t, s);
        public void ToastOnce(string t) => UIR.ToastOnce(t);

        // ------------------------------------------------------------ flow
        public void ToMenu()
        {
            if (Career != null && !Career.Free) Career.Save();
            InGame = false; Career = null;
            Work.Clear(); Work.holding = null; Work.tool = Tool.Hand;
            UIR.menu.gameObject.SetActive(true); UIR.Hud.Show(false);
            Input_.active = false;
            CameraRig.I.menu = true;
            Lab.Apply();
            // a finished PC on the bench for the backdrop, lights on
            var tmp = new SaveData();
            var d = Jobs.NewDevice(tmp, "pc", 4); d.dust = 0; d.Door("door_side").open = false;
            demo = DeviceView.Create(d, Work.anchors[0]);
            demo.transform.localRotation = Quaternion.Euler(0, 25, 0);
            demo.SetPower(true); demo.Load = .2f;
            Sound.Hum(false);
        }

        void EnterGame()
        {
            if (demo) { Destroy(demo.gameObject); demo = null; }
            InGame = true;
            UIR.menu.gameObject.SetActive(false); UIR.Hud.Show(true);
            Career.Changed += () => { UIR.Hud.Refresh(); };
            Career.Toast += t => Toast(t);
            Career.LevelUp += lvl =>
            {
                Sound.Play("levelup");
                string unlock = lvl == 3 ? "נפתחו תיקוני מחשבים ניידים!" : lvl == 5 ? "נפתחו קונסולות משחק ובקרים!" : lvl == 7 ? "נפתחו טלפונים חכמים! קיבלת אקדח חום" : "שדרוגים חדשים זמינים במעבדה";
                UIR.Open(new InfoPanel($"עלית לרמה {lvl}!", unlock));
                Lab.Apply(); UIR.Hud.BuildTools();
            };
            Lab.Apply();
            Work.Sync();
            int b = Career.S.bench[0] != null ? 0 : Career.S.bench[1] != null && Career.Has("bench2") ? 1 : 0;
            Work.FocusBench(b, true);
            UIR.UpdateInteract();
            UIR.Hud.Refresh(); UIR.Hud.BuildTools();
        }

        public void StartCareer(int slot, bool fresh)
        {
            Career = fresh ? Career.New(slot, false) : Career.Load(slot);
            if (Career == null) { Toast("השמירה פגומה"); return; }
            if (fresh) Career.Save();
            EnterGame();
            if (fresh) UIR.Open(new InfoPanel("ברוכים הבאים למעבדה!", "פתחת מעבדת תיקונים קטנה ברמלה. הזמנות מגיעות לטלפון: קבל עבודה, תקן את המכשיר והחזר ללקוח. העבודה הראשונה כוללת הדרכה צעד אחר צעד.", "home"));
        }

        public void StartFree()
        {
            Career = Career.New(0, true);
            EnterGame();
            Toast("הרכבה חופשית: כסף בלתי מוגבל וכל החלקים פתוחים", 4);
        }

        public void FreeDevice(string id, bool empty)
        {
            var s = Career.S;
            foreach (var old in s.devices.Where(d => d.owner == "free").ToList()) s.devices.Remove(old);
            DeviceState dev;
            if (id == "pc" && empty)
            {
                dev = new DeviceState { uid = "d" + (s.nextId++), def = "pc", owner = "free", os = false };
                dev.doors.Add(new DoorState { obj = "door_side", open = true, screwsOut = new[] { true, true } });
            }
            else { dev = Jobs.NewDevice(s, id, 4); dev.owner = "free"; dev.dust = 0; }
            s.devices.Add(dev); s.bench[0] = dev.uid; s.bench[1] = null;
            Work.Sync(); Work.FocusBench(0, true);
        }

        public void OnAccepted(Job j)
        {
            var d = Career.Device(j.device);
            if (Career.S.bench.Contains(d.uid)) { Work.Sync(); int i = System.Array.IndexOf(Career.S.bench, d.uid); if (Work.View == null) Work.FocusBench(i, true); }
            Toast($"המכשיר של {j.customer} הגיע למעבדה");
            if (j.tutorial) Toast("זו עבודת הדרכה: עקוב אחרי השורה בראש המסך", 4);
        }

        public void PutOnBench(DeviceState d)
        {
            int b = Work.bench;
            if (b == 1 && !Career.Has("bench2")) b = 0;
            Career.PutOnBench(b, d);
            Work.Sync(); Work.FocusBench(b, true);
        }

        public void ReturnJob()
        {
            if (Career.Free) { UIR.Open(new FreeDevicePanel()); return; }
            var job = Work.JobNow; if (job == null) return;
            if (Work.View.Powered) { Toast("קודם מכבים את המכשיר"); return; }
            var why = Rules.NotClosed(Work.Dev);
            if (why != null) { Toast("אי אפשר להחזיר עדיין: " + why, 3.5f); Sound.Play("deny"); return; }
            UIR.Confirm("להחזיר ללקוח?", $"{job.customer} יקבל את המכשיר ויבדוק אותו. לוודא שהכול תוקן.", "החזר", () =>
            {
                var o = Career.Return(job);
                Sound.Play(o.stars >= 4 ? "coin" : "deny");
                Work.Sync(); Work.FocusBench(Work.bench, true);
                UIR.Open(new ResultPanel(job, o));
            });
        }

        public void EndDayAsk()
        {
            int open = Career.S.jobs.Count(j => j.status == "accepted");
            UIR.Confirm($"לסיים את יום {Career.S.day}?", open > 0 ? $"יש {open} עבודות פתוחות. הן יחכו למחר. הזמנות מהחנות יגיעו בבוקר." : "הזמנות מהחנות יגיעו בבוקר ולקוחות חדשים ישלחו הודעות.", "סיום יום", () =>
            {
                var (inc, exp, arrived) = Career.EndDay();
                Work.Sync();
                UIR.CloseAll();
                UIR.Open(new InfoPanel($"בוקר טוב! יום {Career.S.day}", $"אתמול: הכנסות {UI.Money(inc)} · הוצאות {UI.Money(exp)}\n{(arrived > 0 ? $"הגיעו {arrived} חלקים מהחנות. " : "")}יש הודעות חדשות בטלפון.", "clock"));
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

        void OnApplicationPause(bool p) { if (p && Career != null) Career.Save(); }
        void OnApplicationQuit() { if (Career != null) Career.Save(); }
    }
}
