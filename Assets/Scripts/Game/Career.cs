using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Hamaabada
{
    /// The running game: money, XP, days, inventory, deliveries, upgrades, jobs, statistics and the save slots.
    public class Career
    {
        public SaveData S;
        public event Action Changed;
        public event Action<string> Toast;
        public event Action<int> LevelUp;
        public bool Free => S.free;
        public const int MaxLevel = 99;

        public static string SavePath(int slot) => Path.Combine(Application.persistentDataPath, $"save_{slot}.json");
        public static SaveData Peek(int slot)
        {
            try { var p = SavePath(slot); return File.Exists(p) ? JsonUtility.FromJson<SaveData>(File.ReadAllText(p)) : null; }
            catch { return null; }
        }
        public static void Delete(int slot) { try { File.Delete(SavePath(slot)); File.Delete(SavePath(slot) + ".bak"); } catch { } }

        public static Career New(int slot, bool free)
        {
            var c = new Career { S = new SaveData { slot = slot, free = free } };
            if (free)
            {
                c.S.money = 999999; c.S.level = 10;
                c.S.upgrades.AddRange(Catalog.Upgrades.Select(u => u.id));
                var d = Jobs.EmptyCase(c.S, true); d.owner = "free";
                c.S.devices.Add(d); c.S.bench[0] = d.uid;
            }
            else
            {
                c.S.pasteUses = 6;
                Jobs.DailyOffers(c.S);
            }
            return c;
        }

        public static Career Load(int slot)
        {
            var s = Peek(slot);
            if (s == null) return null;
            // saves from 1.0.0: two benches, no screws, one SATA cable
            if (s.bench == null || s.bench.Length < Workshop.Benches) { var b = new string[Workshop.Benches]; if (s.bench != null) Array.Copy(s.bench, b, Mathf.Min(s.bench.Length, b.Length)); s.bench = b; }
            s.achievements ??= new(); s.customers ??= new(); s.stats ??= new(); s.hintsSeen ??= new();
            foreach (var d in s.devices.ToList())
            {
                if (!Catalog.Devices.ContainsKey(d.def)) { s.devices.Remove(d); continue; }
                foreach (var x in d.slots) if (x.part != null && (string.IsNullOrEmpty(x.part.def) || x.part.D == null)) x.part = null;
                Rules.Migrate(d);
            }
            s.inventory.RemoveAll(p => p == null || p.D == null);
            // Unity's JSON reads a missing or null string back as "": the game means "no job" by null
            foreach (var p in s.inventory) if (p.job == "") p.job = null;
            foreach (var j in s.jobs) { if (j.eventId == "") j.eventId = null; if (j.customerId == "") j.customerId = null; if (j.result == "") j.result = null; }
            if (s.eventToday == "") s.eventToday = null;
            for (int i = 0; i < s.bench.Length; i++) if (s.bench[i] == "") s.bench[i] = null;
            s.version = 2;
            return new Career { S = s };
        }

        public void Save()
        {
            if (S.free) return;
            try
            {
                S.savedAt = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
                var p = SavePath(S.slot);
                File.WriteAllText(p + ".tmp", JsonUtility.ToJson(S));
                if (File.Exists(p)) File.Copy(p, p + ".bak", true);
                File.Delete(p); File.Move(p + ".tmp", p);
            }
            catch (Exception e) { Debug.LogError("Save failed: " + e.Message); }
        }

        public void Notify() => Changed?.Invoke();
        public void Say(string t) => Toast?.Invoke(t);

        // ------------------------------------------------------------ money and XP
        public bool Spend(int amount)
        {
            if (S.free) return true;
            if (S.money < amount) { Say($"אין מספיק כסף (חסרים {UI.Money(amount - S.money)})"); return false; }
            S.money -= amount; S.todayExpense += amount; S.AddStat("spent", amount); Notify(); return true;
        }

        public void Earn(int amount) { S.money += amount; S.todayIncome += amount; S.AddStat("earned", amount); S.MaxStat("max_money", S.money); }

        public static int XpFor(int level) => 120 + (level - 1) * 95;

        public void AddXp(int xp)
        {
            if (S.free) return;
            S.xp += xp;
            while (S.level < MaxLevel && S.xp >= XpFor(S.level))
            {
                S.xp -= XpFor(S.level); S.level++;
                LevelUp?.Invoke(S.level);
            }
            if (S.level >= MaxLevel) S.xp = Mathf.Min(S.xp, XpFor(MaxLevel));
            Notify();
        }

        /// What a level opens, for the level-up card.
        public static List<string> Unlocks(int level)
        {
            var l = new List<string>();
            if (level == 3) l.Add("נפתחו תיקוני מחשבים ניידים");
            if (level == 5) l.Add("נפתחו קונסולות משחק ובקרים");
            if (level == 7) l.Add("נפתחו טלפונים חכמים, וקיבלת אקדח חום");
            foreach (var u in Catalog.Upgrades.Where(u => u.level == level)) l.Add("שדרוג חדש: " + u.name);
            var parts = Catalog.Parts.Where(p => p.level == level && p.fits == null && level > 1).ToList();
            if (parts.Count > 0) l.Add($"{parts.Count} חלקים חדשים בחנות");
            if (level % 3 == 0 && level <= 6) l.Add("עוד לקוח פונה אליך בכל יום");
            return l;
        }

        public bool Has(string upgrade) => S.free || S.upgrades.Contains(upgrade) || (upgrade == "heatgun" && S.level >= 7);
        public int Capacity => 20 + (Has("shelves") ? 40 : 0);
        public int StockCount => S.inventory.Count(p => p.job == null);
        public int BenchCount => 1 + (Has("bench2") ? 1 : 0);

        // ------------------------------------------------------------ shop
        public int Price(PartDef p) => p.price;
        public bool Locked(PartDef p) => !S.free && S.level < p.level;

        public bool Buy(PartDef p, int qty, bool express, bool fee = true)
        {
            int cost = Price(p) * qty + (express && fee ? ExpressFee(Price(p) * qty) : 0);
            if (Locked(p)) { Say($"נפתח ברמה {p.level}"); return false; }
            if (!S.free && p.id != "paste" && StockCount + qty > Capacity) { Say("אין מקום במלאי. מכור חלקים ישנים או קנה מדפים"); return false; }
            if (!Spend(cost)) return false;
            for (int i = 0; i < qty; i++)
            {
                if (express || S.free) Receive(p.id);
                else S.deliveries.Add(new Delivery { def = p.id, day = S.day + 1 });
            }
            S.AddStat("bought", qty);
            Notify(); return true;
        }

        public int ExpressFee(int total) => Mathf.Max(40, Mathf.RoundToInt(total * .15f / 10f) * 10);

        public PartInst Receive(string def)
        {
            if (def == "paste") { S.pasteUses += 6; return null; }
            var pi = new PartInst { uid = "p" + (S.nextId++), def = def };
            S.inventory.Add(pi); return pi;
        }

        public int SellPrice(PartInst p) => p.broken ? 5 : Mathf.Max(5, Mathf.RoundToInt(p.D.price * (p.used ? .35f : .7f) / 5f) * 5);

        public void Sell(PartInst p)
        {
            S.inventory.Remove(p);
            int v = SellPrice(p); Earn(v); S.AddStat("sold");
            Say($"נמכר: {p.D.name} תמורת {UI.Money(v)}"); Notify();
        }

        public bool BuyUpgrade(UpgradeDef u)
        {
            if (Has(u.id)) return false;
            if (S.level < u.level) { Say($"נפתח ברמה {u.level}"); return false; }
            if (!Spend(u.price)) return false;
            S.upgrades.Add(u.id); Say($"נרכש: {u.name}"); S.AddStat("upgrades");
            Save(); Notify(); return true;
        }

        // ------------------------------------------------------------ jobs and days
        public DeviceState Device(string uid) => S.devices.FirstOrDefault(d => d.uid == uid);
        public Job JobOf(DeviceState d) => d == null ? null : S.jobs.FirstOrDefault(j => j.id == d.owner);
        public int Active => S.jobs.Count(j => j.status == "accepted");
        public int MaxActive => Has("bench2") ? 4 : 3;

        public bool Accept(Job j)
        {
            if (Active >= MaxActive) { Say($"יש כבר {Active} עבודות פתוחות. סיים אחת קודם"); return false; }
            Jobs.Accept(S, j);
            int free = -1;
            for (int i = 0; i < BenchCount; i++) if (string.IsNullOrEmpty(S.bench[i]) || Device(S.bench[i]) == null) { free = i; break; }
            if (free >= 0) S.bench[free] = j.device;
            S.AddStat("accepted");
            Save(); Notify(); return true;
        }

        public void Decline(Job j) { j.status = "declined"; S.AddStat("declined"); Notify(); }

        public void PutOnBench(int bench, DeviceState d)
        {
            for (int i = 0; i < S.bench.Length; i++) if (S.bench[i] == d.uid) S.bench[i] = null;
            S.bench[bench] = d.uid; Notify();
        }

        public Jobs.Outcome Return(Job j)
        {
            var d = Device(j.device);
            var o = Jobs.Evaluate(S, j, d);
            // a build job: the customer pays the budget; parts fitted from stock were paid for at the shop already
            j.status = "done"; j.stars = o.stars; j.paid = o.pay; j.tip = o.tip; j.result = string.Join("\n", o.notes);
            Earn(o.pay + o.tip); S.jobsDone++; S.starsSum += o.stars; S.todayJobs++;
            if (j.tutorial && !S.tutorials.Contains(j.cat.ToString())) S.tutorials.Add(j.cat.ToString());
            j.chat.Add(new ChatLine { text = o.stars >= 4 ? $"קיבלתי, עובד מצוין! העברתי {UI.Money(o.pay)}. תודה רבה!" : o.stars >= 2 ? $"קיבלתי... העברתי {UI.Money(o.pay)}." : $"זה לא בסדר. העברתי רק {UI.Money(o.pay)}." });
            for (int i = 0; i < S.bench.Length; i++) if (S.bench[i] == d.uid) S.bench[i] = null;
            S.devices.Remove(d);
            // the customer's dead parts go to recycling so they do not clog the shelves; working leftovers stay as used stock
            int scrap = S.inventory.RemoveAll(p => p.job == j.id && p.broken);
            if (scrap > 0) { Earn(scrap * 5); o.notes.Add(scrap == 1 ? "החלק התקול נמכר לגרוטאות ב-₪5" : $"{scrap} חלקים תקולים נמכרו לגרוטאות ב-{UI.Money(scrap * 5)}"); j.result = string.Join("\n", o.notes); }
            foreach (var p in S.inventory.Where(p => p.job == j.id)) { p.job = null; p.used = true; }
            // statistics
            S.AddStat("jobs_" + j.cat); S.AddStat("kind_" + j.kind);
            if (o.stars == 5) { S.AddStat("perfect"); S.perfectStreak++; S.MaxStat("streak", S.perfectStreak); } else S.perfectStreak = 0;
            if (o.tip > 0) { S.AddStat("tips"); S.AddStat("tip_money", o.tip); }
            if (j.rush && o.stars >= 4) S.AddStat("rush");
            if (j.vip && o.stars == 5) S.AddStat("vip");
            if (j.eventId == "month" && o.stars >= 4) S.AddStat("month");
            if (j.faults.Contains("build") && o.fixedAll) S.AddStat("builds");
            if (j.seconds > 0 && o.fixedAll) { int sec = Mathf.RoundToInt(j.seconds); if (S.Stat("fastest") == 0 || sec < S.Stat("fastest")) { S.stats.RemoveAll(x => x.key == "fastest"); S.AddStat("fastest", sec); } }
            S.AddStat("seconds", Mathf.RoundToInt(j.seconds));
            var memo = S.customers.FirstOrDefault(m => m.id == j.customerId);
            if (memo == null) { memo = new CustomerMemo { id = j.customerId }; S.customers.Add(memo); }
            else S.AddStat("returning");
            memo.jobs++; memo.starsSum += o.stars; memo.lastDay = S.day;
            AddXp(o.xp);
            Save(); Notify();
            return o;
        }

        /// Advances to the next morning: deliveries arrive, offers refresh, the day is saved.
        public (int income, int expense, int arrived) EndDay()
        {
            var summary = (S.todayIncome, S.todayExpense, 0);
            S.incomeLog.Add(S.todayIncome - S.todayExpense);
            if (S.incomeLog.Count > 60) S.incomeLog.RemoveAt(0);
            S.day++; S.todayIncome = 0; S.todayExpense = 0; S.todayJobs = 0; S.AddStat("days");
            var due = S.deliveries.Where(x => x.day <= S.day).ToList();
            foreach (var x in due) { Receive(x.def); S.deliveries.Remove(x); }
            summary.Item3 = due.Count;
            foreach (var j in S.jobs.Where(j => j.status == "accepted" && S.day == j.dayAccepted + j.deadline + 1))
                j.chat.Add(new ChatLine { text = "מתי המכשיר יהיה מוכן? זה כבר מתעכב..." });
            Jobs.DailyOffers(S);
            S.jobs.RemoveAll(j => (j.status == "expired" || j.status == "declined") && S.day - j.dayOffered > 3);
            // keep the last 30 finished chats
            var done = S.jobs.Where(j => j.status == "done").ToList();
            foreach (var j in done.Take(Mathf.Max(0, done.Count - 30))) S.jobs.Remove(j);
            S.devices.RemoveAll(d => d.owner != "free" && !S.jobs.Any(j => j.id == d.owner && (j.status == "accepted" || j.status == "offered")));
            // never stuck: a small family loan when the till is empty and there is nothing to sell
            if (S.money < 150 && S.inventory.Count(p => p.job == null && !p.broken) == 0 && S.day - S.Stat("loan_day") >= 4)
            {
                Earn(500); S.stats.RemoveAll(x => x.key == "loan_day"); S.AddStat("loan_day", S.day); S.AddStat("loans");
                Say("הקופה ריקה. המשפחה העבירה לך ₪500 כדי להמשיך");
            }
            Save(); Notify();
            return summary;
        }

        // ------------------------------------------------------------ inventory helpers
        public PartInst Take(PartDef def)
        {
            if (S.free) return new PartInst { uid = "p" + (S.nextId++), def = def.id };
            var p = S.inventory.FirstOrDefault(x => x.def == def.id && x.job == null && !x.broken && !x.used) ?? S.inventory.FirstOrDefault(x => x.def == def.id && x.job == null && !x.broken);
            return p;
        }

        public void Stow(PartInst p, DeviceState from)
        {
            if (S.free && from.owner == "free") return;   // free build: removed parts go back to the endless stock
            p.job = from.owner == "free" ? null : from.owner;
            S.inventory.Add(p);
        }
    }
}
