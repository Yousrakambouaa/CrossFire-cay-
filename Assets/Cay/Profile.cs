using System;
using System.Linq;
using UnityEngine;
namespace Cay
{
    [Serializable]
    public class Stock
    {
        public int[] count = new int[6];
        public int Rank => Array.FindLastIndex(count, n => n > 0) + 1;
        public int Pair => Array.FindIndex(count, 0, 5, n => n >= 2);
    }
    [Serializable]
    public class Profile
    {
        public int cash = 200, stage = 1, cleared, rifle, actor, roster = 1, chests = 1, opened, wins;
        public int selectedContract;
        public int orientation; // 0 automatic, 1 portrait, 2 landscape
        public bool helmet, vest, shake = true, haptic = true, high = true, sticky;
        public float music = .46f, sfx = .8f, ui = .7f, aim = 1;
        public Stock[] bags = Enumerable.Range(0, 5).Select(i => new Stock()).ToArray();
        public Profile() { bags[0].count[0] = 1; }
        public const string Key = "Cay.Local.1";
        [NonSerialized] public bool sandbox;
        public static Profile Read(string key = Key)
        {
            try
            {
                var p = JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(key, ""));
                if (p != null && p.bags?.Length == 5 && p.bags.All(s => s?.count?.Length == 6)
                    && p.bags[0].Rank > 0 && p.actor >= 0 && p.actor < 4 && p.rifle >= 0 && p.rifle < 3
                    && p.bags[p.rifle].Rank > 0 && p.stage >= 1 && p.stage <= 14)
                {
                    // Old profiles capped stage at six even after clearing High Tide.
                    if (p.stage == 12 && p.cleared == 12)
                    {
                        p.stage = 13;
                        if (p.selectedContract == 12) p.selectedContract = 13;
                    }
                    if (p.stage == 6 && p.cleared == 6) p.stage = 7;
                    if (p.selectedContract < 1 || p.selectedContract > p.stage) p.selectedContract = p.stage;
                    return p;
                }
            }
            catch (ArgumentException) { }
            return new Profile { high = !Application.isMobilePlatform || SystemInfo.systemMemorySize > 4096 };
        }
        public void Save() { if (sandbox) return; PlayerPrefs.SetString(Key, JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
        public int Cost(int i) => 45 * bags[i].Rank + 15;
        public bool Worn(int i) => i < 3 ? i == rifle : i == 3 ? helmet : i == 4 && vest;
        public int Power(CayBook b, int i) => b.combat.Power(b.items[i], bags[i].Rank);
        public float Guard(CayBook b, int i) => b.combat.Guard(b.items[i], bags[i].Rank);
        public bool Buy(CayBook b, int i)
        {
            Item x = b.items[i]; if (stage < x.unlock || cash < x.cost) return false;
            cash -= x.cost; if (i == 5) chests++; else bags[i].count[0]++; Save(); return true;
        }
        public bool Improve(int i, bool merge)
        {
            var s = bags[i]; int k = merge ? s.Pair : s.Rank - 1; if (k < 0 || k >= 5) return false;
            if (!merge) { int pay = Cost(i); if (cash < pay) return false; cash -= pay; }
            s.count[k] -= merge ? 2 : 1; s.count[k + 1]++; Save(); return true;
        }
        public void Wear(int i)
        {
            if (i >= bags.Length || bags[i].Rank == 0) return;
            if (i < 3) rifle = rifle == i ? 0 : i; else if (i == 3) helmet = !helmet; else vest = !vest; Save();
        }
        public void Collect(int amount) { cash += amount; Save(); }
        public void Victory(int index, CayBook b)
        {
            wins++; chests++; cleared = Mathf.Max(cleared, index + 1); stage = Mathf.Min(b.missions.Length, cleared + 1); selectedContract = stage; Collect(b.missions[index].reward);
        }
        public bool Open(out int coins, out int drop)
        {
            coins = 0; drop = -1; if (chests <= 0) return false;
            chests--; opened++; coins = 40 + opened * 17 % 41; drop = new[] { 0, 3, 4, 0, 1, 4 }[(opened - 1) % 6];
            bags[drop].count[0]++; Collect(coins); return true;
        }
    }
}
