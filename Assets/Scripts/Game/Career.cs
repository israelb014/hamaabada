using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Hamaabada
{
    /// The running game: money, XP, days, inventory, deliveries, upgrades, jobs and the save slots.
    public class Career
    {
        public SaveData S;
        public event Action Changed;
        public event Action<string> Toast;
        public event Action<int> LevelUp;
        public bool Free => S.free;

        public static string SavePath(int slot) => Path.Combine(Application.persistentDataPath, $"save_{slot}.json");
        public static SaveData Peek(int slot)
        {
            try { var p = SavePath(slot); return File.Exists(p) ? JsonUtility.FromJson<SaveData>(File.ReadAllText(p)) : null; }
            catch { return null; }
        }
        public static void Delete(int slot) { try { File.Delete(SavePath(slot)); } catch { } }

        public static Career New(int slot, bool free)
        {
            var c = new Career { S = new SaveData { slot = slot, free = free } };
            if (free)
            {
                c.S.money = 999999; c.S.level = 10;
                c.S.upgrades.AddRange(Catalog.Upgrades.Select(u => u.id));
                var d = new DeviceState { uid = "d" + (c.S.nextId++), def = "pc", owner = "free", os = false };
                d.doors.Add(new DoorState { obj = "door_side", open = true, screwsOut = new[] { true, true } });
                c.S.devices.Add(d); c.S.bench[0] = d.uid;
            }
            else
            {
                c.S.inventory.Add(new PartInst { uid = "p" + (c.S.nextId++), def = "paste" });
                Jobs.DailyOffers(c.S);
            }
            return c;
        }

        public static Career Load(int slot)
        {
            var s = Peek(slot);
            return s == null ? null : new Career { S = s };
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
            if (S.money < amount) { Say($"אין מספיק כסף (חסרים ₪{amount - S.money:N0})"); return false; }
            S.money -= amount; S.todayExpense += amount; Notify(); return true;
        }

        public static int XpFor(int level) => 120 + (level - 1) * 95;

        public void AddXp(int xp)
        {
            if (S.free) return;
            S.xp += xp;
            while (S.xp >= XpFor(S.level))
            {
                S.xp -= XpFor(S.level); S.level++;
                LevelUp?.Invoke(S.level);
            }
            Notify();
        }

        public bool Has(string upgrade) => S.free || S.upgrades.Contains(upgrade) || (upgrade == "heatgun" && S.level >= 7);
        public int Capacity => 20 + (Has("shelves") ? 40 : 0);
        public int StockCount => S.inventory.Count(p => p.job == null);

        // ------------------------------------------------------------ shop
        public bool Buy(PartDef p, int qty, bool express)
        {
            int cost = p.price * qty + (express ? ExpressFee(p.price * qty) : 0);
            if (!S.free && StockCount + qty > Capacity) { Say("אין מקום במלאי. מכור חלקים ישנים או קנה מדפים"); return false; }
            if (!Spend(cost)) return false;
            for (int i = 0; i < qty; i++)
            {
                if (express || S.free) Receive(p.id);
                else S.deliveries.Add(new Delivery { def = p.id, day = S.day + 1 });
            }
            Notify(); return true;
        }

        public static int ExpressFee(int total) => Mathf.Max(40, Mathf.RoundToInt(total * .15f / 10f) * 10);

        public PartInst Receive(string def)
        {
            if (def == "paste") { S.pasteUses += 6; return null; }
            var pi = new PartInst { uid = "p" + (S.nextId++), def = def };
            S.inventory.Add(pi); return pi;
        }

        public int SellPrice(PartInst p) => p.broken ? 5 : Mathf.Max(5, Mathf.RoundToInt(p.D.price * (p.used ? .3f : .7f) / 5f) * 5);

        public void Sell(PartInst p)
        {
            S.inventory.Remove(p);
            int v = SellPrice(p); S.money += v; S.todayIncome += v;
            Say($"נמכר: {p.D.name} תמורת ₪{v}"); Notify();
        }

        public bool BuyUpgrade(UpgradeDef u)
        {
            if (Has(u.id)) return false;
            if (S.level < u.level) { Say($"נפתח ברמה {u.level}"); return false; }
            if (!Spend(u.price)) return false;
            S.upgrades.Add(u.id); Say($"שודרג: {u.name}"); Save(); Notify(); return true;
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
            var free = Array.FindIndex(S.bench, b => string.IsNullOrEmpty(b) || Device(b) == null);
            if (free >= 0 && (free == 0 || Has("bench2"))) S.bench[free] = j.device;
            Save(); Notify(); return true;
        }

        public void Decline(Job j) { j.status = "declined"; Notify(); }

        public void PutOnBench(int bench, DeviceState d)
        {
            for (int i = 0; i < S.bench.Length; i++) if (S.bench[i] == d.uid) S.bench[i] = null;
            S.bench[bench] = d.uid; Notify();
        }

        public Jobs.Outcome Return(Job j)
        {
            var d = Device(j.device);
            var o = Jobs.Evaluate(S, j, d);
            j.status = "done"; j.stars = o.stars; j.paid = o.pay; j.result = string.Join("\n", o.notes);
            S.money += o.pay; S.todayIncome += o.pay; S.jobsDone++; S.starsSum += o.stars;
            if (j.tutorial && !S.tutorials.Contains(j.cat.ToString())) S.tutorials.Add(j.cat.ToString());
            j.chat.Add(new ChatLine { text = o.stars >= 4 ? $"קיבלתי, עובד מצוין! העברתי ₪{o.pay:N0}. תודה רבה!" : o.stars >= 2 ? $"קיבלתי... העברתי ₪{o.pay:N0}." : $"זה לא בסדר. העברתי רק ₪{o.pay:N0}." });
            for (int i = 0; i < S.bench.Length; i++) if (S.bench[i] == d.uid) S.bench[i] = null;
            S.devices.Remove(d);
            foreach (var p in S.inventory.Where(p => p.job == j.id)) { p.job = null; p.used = true; }
            AddXp(o.xp);
            Save(); Notify();
            return o;
        }

        /// Advances to the next morning: deliveries arrive, offers refresh, the day is saved.
        public (int income, int expense, int arrived) EndDay()
        {
            var summary = (S.todayIncome, S.todayExpense, 0);
            S.incomeLog.Add(S.todayIncome - S.todayExpense);
            S.day++; S.todayIncome = 0; S.todayExpense = 0;
            var due = S.deliveries.Where(x => x.day <= S.day).ToList();
            foreach (var x in due) { Receive(x.def); S.deliveries.Remove(x); }
            summary.Item3 = due.Count;
            foreach (var j in S.jobs.Where(j => j.status == "accepted" && S.day > j.dayAccepted + j.deadline + 3))
                j.chat.Add(new ChatLine { text = "מתי המכשיר יהיה מוכן? זה כבר מתעכב..." });
            Jobs.DailyOffers(S);
            S.jobs.RemoveAll(j => (j.status == "expired" || j.status == "declined") && S.day - j.dayOffered > 4);
            S.devices.RemoveAll(d => d.owner != "free" && !S.jobs.Any(j => j.id == d.owner && (j.status == "accepted" || j.status == "offered")));
            Save(); Notify();
            return summary;
        }

        // ------------------------------------------------------------ inventory helpers
        public PartInst Take(PartDef def)
        {
            if (S.free) return new PartInst { uid = "p" + (S.nextId++), def = def.id };
            var p = S.inventory.FirstOrDefault(x => x.def == def.id && x.job == null && !x.broken && !x.used) ?? S.inventory.FirstOrDefault(x => x.def == def.id && x.job == null && !x.broken);
            if (p != null) S.inventory.Remove(p);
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
