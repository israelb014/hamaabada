using System;
using System.Collections.Generic;
using System.Linq;

namespace Hamaabada
{
    [Serializable] public class PartInst { public string uid, def; public bool broken; public string job; public bool used; public PartDef D => Catalog.Part(def); }

    [Serializable] public class SlotState { public string slot; public PartInst part; public bool fastened = true; public bool opened; public float work; }

    [Serializable] public class DoorState { public string obj; public bool open; public bool[] screwsOut = new bool[0]; }

    [Serializable] public class PasteState { public string slot; public int state; }   // 0 none, 1 fresh, 2 dried, 3 fresh over old (bad)

    [Serializable]
    public class DeviceState
    {
        public string uid, def, owner;        // owner: job id, or "free"
        public List<SlotState> slots = new();
        public List<DoorState> doors = new();
        public List<string> cables = new();   // connected cable ids
        public List<PasteState> paste = new();
        public float dust;
        public bool os = true, virus, battConnected = true, flipped;
        public int ocCpu, ocGpu;
        public DeviceDef D => Catalog.Devices[def];

        public SlotState S(string slot) { var s = slots.FirstOrDefault(x => x.slot == slot); if (s == null) { s = new SlotState { slot = slot }; slots.Add(s); } return s; }
        public PartInst Part(string slot) => slots.FirstOrDefault(x => x.slot == slot)?.part;
        public DoorState Door(string obj) => doors.FirstOrDefault(x => x.obj == obj);
        public int Paste(string slot) => paste.FirstOrDefault(p => p.slot == slot)?.state ?? 0;
        public void SetPaste(string slot, int v) { var p = paste.FirstOrDefault(x => x.slot == slot); if (p == null) paste.Add(new PasteState { slot = slot, state = v }); else p.state = v; }
        public IEnumerable<PartInst> AllParts() => slots.Where(s => s.part != null).Select(s => s.part);
    }

    [Serializable] public class ChatLine { public bool me; public string text; }

    [Serializable]
    public class Job
    {
        public string id, customer, city, device, title, kind;
        public Cat cat;
        public List<string> faults = new();     // encoded faults, see Rules.FaultFixed
        public List<string> original = new();   // "slot=uid" snapshot when the device arrived
        public List<ChatLine> chat = new();
        public List<string> seen = new();       // slots the player has diagnosed
        public int pay, xp, dayOffered, dayAccepted, deadline, stars, paid, avatar;
        public string status = "offered";       // offered, accepted, done, declined, expired
        public bool tutorial, unread = true;
        public string result;                    // Hebrew summary after return
    }

    [Serializable] public class Delivery { public string def; public int day; }

    [Serializable]
    public class SaveData
    {
        public int version = 1, slot;
        public string name = "המעבדה שלי";
        public bool free;
        public int day = 1, money = 2000, xp, level = 1, nextId = 1, pasteUses, jobsDone, starsSum;
        public List<PartInst> inventory = new();
        public List<DeviceState> devices = new();
        public List<Job> jobs = new();
        public List<string> upgrades = new();
        public List<Delivery> deliveries = new();
        public List<string> tutorials = new();
        public string[] bench = new string[2];
        public float played;
        public string savedAt;
        public List<int> incomeLog = new();
        public int todayIncome, todayExpense;
    }

    [Serializable]
    public class Settings
    {
        public int quality = -1;        // -1: not chosen yet (auto on first launch)
        public int width, height; public bool fullscreen = true;
        public float music = .6f, sfx = .8f, sensitivity = 1f;
        public bool hints = true;
        public string skipVersion = "";
    }
}
