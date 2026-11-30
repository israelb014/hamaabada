using System;
using System.Collections.Generic;
using System.Linq;

namespace Hamaabada
{
    [Serializable] public class PartInst { public string uid, def; public bool broken; public string job; public bool used; public PartDef D => Catalog.Part(def); }

    /// One slot of a device. A part that is in the slot is held by its screws, its latch (socket lever, RAM clips, battery tabs),
    /// glue or solder (fastened) and its cables (kept on the device).
    [Serializable]
    public class SlotState
    {
        public string slot; public PartInst part;
        public bool fastened = true;          // glue / solder holds
        public bool opened;                   // hinge parts: swung open
        public float work;                    // progress of a hold tool
        public bool[] screws = new bool[0];   // true = screwed in
        public bool latch = true;             // true = closed
        public bool coverOn = true;           // slot cover / heatsink / shield in place
        public bool[] coverScrews = new bool[0];
        public int ScrewsIn => screws.Count(x => x);
        public int ScrewsOut => screws.Count(x => !x);
    }

    [Serializable] public class DoorState { public string obj; public bool open; public bool[] screwsOut = new bool[0]; }

    [Serializable] public class PasteState { public string slot; public int state; }   // 0 none, 1 fresh, 2 dried, 3 fresh over old (bad)

    [Serializable]
    public class DeviceState
    {
        public string uid, def, owner;        // owner: job id, or "free"
        public int version;                   // 2 = screws, latches and split cables; saves from 1.0.0 have none and read 0
        public List<SlotState> slots = new();
        public List<DoorState> doors = new();
        public List<string> cables = new();   // connected cable ids
        public List<PasteState> paste = new();
        public float dust;
        public bool os = true, virus, battConnected = true, flipped;
        public string backupDrive;   // uid of the drive whose data was backed up (single-drive devices)
        public bool bios = true, drivers = true, cloned;   // BIOS settings valid, drivers installed, data cloned to a new drive
        public int ocCpu, ocGpu, skinCase;
        public DeviceDef D => Catalog.Devices[def];

        public SlotState S(string slot)
        {
            var s = slots.FirstOrDefault(x => x.slot == slot);
            if (s == null) { s = new SlotState { slot = slot }; slots.Add(s); Rules.InitSlot(this, s); }
            return s;
        }
        public PartInst Part(string slot) => slots.FirstOrDefault(x => x.slot == slot)?.part;
        public DoorState Door(string obj) => doors.FirstOrDefault(x => x.obj == obj);
        public int Paste(string slot) => paste.FirstOrDefault(p => p.slot == slot)?.state ?? 0;
        public void SetPaste(string slot, int v) { var p = paste.FirstOrDefault(x => x.slot == slot); if (p == null) paste.Add(new PasteState { slot = slot, state = v }); else p.state = v; }
        public IEnumerable<PartInst> AllParts() => slots.Where(s => s.part != null).Select(s => s.part);
        public bool Cabled(string id) => cables.Contains(id);
    }

    [Serializable] public class ChatLine { public bool me; public string text; }

    [Serializable]
    public class Job
    {
        public string id, customer, city, device, title, kind, customerId, eventId;
        public Cat cat;
        public List<string> faults = new();     // encoded faults, see Rules.FaultFixed
        public List<string> original = new();   // "slot=uid" snapshot when the device arrived
        public List<ChatLine> chat = new();
        public List<string> seen = new();       // slots (or fault keys) the player has diagnosed
        public int pay, xp, dayOffered, dayAccepted, deadline, stars, paid, avatar, budget, tip;
        public string status = "offered";       // offered, accepted, done, declined, expired
        public bool tutorial, unread = true, rush, vip;
        public string result;                    // Hebrew summary after return
        public float seconds;                    // time spent with the device on the bench
    }

    [Serializable] public class Delivery { public string def; public int day; }
    [Serializable] public class CustomerMemo { public string id; public int jobs, starsSum, lastDay; }
    [Serializable] public class StatEntry { public string key; public int value; }

    [Serializable]
    public class SaveData
    {
        public int version = 2, slot;
        public string name = "המעבדה שלי";
        public bool free;
        public int day = 1, money = 2000, xp, level = 1, nextId = 1, pasteUses, jobsDone, starsSum;
        public List<PartInst> inventory = new();
        public List<DeviceState> devices = new();
        public List<Job> jobs = new();
        public List<string> upgrades = new();
        public List<Delivery> deliveries = new();
        public List<string> tutorials = new();
        public List<string> achievements = new();
        public List<string> hintsSeen = new();
        public List<CustomerMemo> customers = new();
        public List<StatEntry> stats = new();
        public string[] bench = new string[3];
        public float played;
        public string savedAt;
        public List<int> incomeLog = new();
        public int todayIncome, todayExpense, todayJobs, perfectStreak;
        public string eventToday;

        public int Stat(string key) => stats.FirstOrDefault(s => s.key == key)?.value ?? 0;
        public void AddStat(string key, int n = 1) { var s = stats.FirstOrDefault(x => x.key == key); if (s == null) stats.Add(new StatEntry { key = key, value = n }); else s.value += n; }
        public void MaxStat(string key, int v) { var s = stats.FirstOrDefault(x => x.key == key); if (s == null) stats.Add(new StatEntry { key = key, value = v }); else if (v > s.value) s.value = v; }
    }

    [Serializable]
    public class Settings
    {
        public int quality = -1;        // -1: not chosen yet (auto on first launch)
        public int width, height; public bool fullscreen = true;
        public float music = .6f, sfx = .8f, ambience = .6f, sensitivity = 1f, brightness = .5f, uiScale = 1f;
        public bool hints = true, assistant = true, autoFocus = true, haptics = true, invertY;
        public string skipVersion = "";
    }
}
