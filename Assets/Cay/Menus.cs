using UnityEngine;
using UnityEngine.UI;
using static Cay.InkUI;
namespace Cay
{
    public enum Page { Home, Campaign, Store, Armory, Crew, Settings, Reset, Confirm, Match, Pause, Results, Chest }
    public partial class CayGame
    {
        int item, agent, tab, offer;
        Page fromSettings;
        Text counter;
        float H => u.H;
        void Home() => Go(Page.Home);
        void Header(string title)
        {
            u.Back(true); u.Wallet(p.cash);
            u.Button("", 355, 38, 54, 47, Back, 4, 18, "Icon8");
            u.Label(title, 200, 104, 385, 62, 39, Gold, true, true);
        }
        void Landing()
        {
            u.Back(arena: CayBook.Arena(mission)); u.Wallet(p.cash);
            u.Button("", 356, 38, 54, 48, () => { fromSettings = Page.Home; Go(Page.Settings); }, 1, 18, "Icon2");
            var title = u.Label("CROSSFIRE", 123, 111, 245, 52, 39, White, true, true); title.transform.localEulerAngles = Vector3.forward * 5;
            var sub = u.Label("CAY", 101, 163, 195, 75, 68, Gold, true, true); sub.transform.localEulerAngles = Vector3.forward * 5;
            float bottom = H - 216;
            u.Button("CREW", 73, bottom - 119, 118, 46, () => { agent = p.actor; Go(Page.Crew); }, 1, 16, "Badge1");
            u.Button("x " + p.chests, 73, bottom - 61, 118, 48, p.chests > 0 ? OpenChest : null, 1, 19, "Gear7");
            u.Box(u.screenCenter.x, H - 107 + Mathf.Max(0, u.extent.y - H), u.extent.x, 214 + Mathf.Max(0, u.extent.y - H) * 2, new Color(.026f, .06f, .1f, .94f));
            u.Box(u.screenCenter.x, bottom, u.extent.x, 4, Gold);
            u.Label(CayBook.Arenas[CayBook.Arena(mission)].ToUpperInvariant() + "   /   " + (mission + 1).ToString("00"), 111, bottom + 25, 178, 23, 13, Mint);
            u.Label(book.missions[mission].title.ToUpperInvariant(), 127, bottom + 51, 228, 30, 22, White, true);
            u.Button("CAMPAIGN", 312, bottom + 38, 145, 43, () => Go(Page.Campaign), 1, 16);
            u.Button("PLAY", 200, H - 105, 362, 75, () => StartBattle(), 3, 37, "Icon0");
            u.Button("STORE", 108, H - 37, 177, 54, () => { item = 0; Go(Page.Store); }, 1, 20, "Gear6");
            u.Button("ARMORY", 292, H - 37, 177, 54, () => { item = p.rifle; Go(Page.Armory); }, 1, 20, "Icon3");
        }
        int campaignArena;
        void ArenaTabs(float y, float width)
        {
            int first = campaignArena == 0 ? 0 : 4 + campaignArena * 2;
            string state = first >= p.stage ? "LOCKED  /  CLEAR " + first : p.cleared + " OF " + book.missions.Length + " CLEARED";
            u.Button("<", X - width, y, 49, 38, () => { campaignArena = (campaignArena + CayBook.Arenas.Length - 1) % CayBook.Arenas.Length; Draw(); }, 1, 22);
            u.Label($"ARENA 0{campaignArena + 1}   /   {state}", X, y, width * 2 - 54, 30, 14, Mint, true, true);
            u.Button(">", X + width, y, 49, 38, () => { campaignArena = (campaignArena + 1) % CayBook.Arenas.Length; Draw(); }, 1, 22);
            if (campaignArena == 0) return;
            float height = u.Wide ? H - 214 : Mathf.Max(72, H - 398);
            float w = Mathf.Min(W - 48, height * 2.1f);
            var art = Resources.Load<Texture2D>("Arenas/Preview" + campaignArena);
            if (!art) art = Resources.Load<Texture2D>("Arenas/Home" + campaignArena);
            var preview = u.Box(X, u.Wide ? 112 + height * .5f : 184 + height * .5f, w, height, White);
            preview.texture = art;
            float ratio = w * art.height / (height * art.width);
            float dx = Mathf.Min(1, ratio), dy = Mathf.Min(1, 1 / ratio);
            preview.uvRect = new Rect((1 - dx) / 2, (1 - dy) / 2, dx, dy);
        }
        void Campaign()
        {
            Header(CayBook.Arenas[campaignArena].ToUpperInvariant());
            ArenaTabs(153, 155);
            for (int slot = 0; slot < (campaignArena == 0 ? 6 : 2); slot++)
            {
                int i = campaignArena == 0 ? slot : 4 + campaignArena * 2 + slot;
                int id = i; var level = book.missions[i]; float y = campaignArena == 0 ? 212 + (H - 276) * slot / 5 : H - 151 + slot * 86;
                u.Button("", 200, y, 362, 68, i < p.stage ? () => { mission = id; p.selectedContract = id + 1; p.Save(); Home(); } : null, i == mission ? 3 : 1);
                u.Art(i < p.cleared ? "Badge8" : i < p.stage ? "Badge2" : "Badge6", 53, y, 33, 35);
                u.Label(level.title, 178, y - 9, 195, 31, 20, i == mission ? Ink : White, true);
                u.Label(book.names[level.rival] + "   /   " + level.health + " HP", 178, y + 12, 190, 22, 13, i == mission ? Ink : Mint);
                u.Label("$" + level.reward, 329, y, 72, 25, 18, i == mission ? Ink : Gold, true);
            }
        }
        string Stat(int i)
        {
            var x = book.items[i]; int rank = Mathf.Max(1, p.bags[i].Rank);
            if (i < 3) return p.Power(book, i) + " DMG   /   " + x.rate + " SHOTS/S   /   " + x.mag + " RDS";
            return Mathf.RoundToInt(p.Guard(book, i) * 100) + "% " + (i == 3 ? "HEAD PROTECTION" : "BODY GUARD   /   +" + (book.combat.vestHealth * rank) + " HP");
        }
        void Gear(bool shop)
        {
            float y;
            u.Flood(Ink);
            float top = 64, end = H - (shop ? 196 : 241);
            var art = book.Pic("BackdropShop");
            float artHeight = Mathf.Min(u.extent.x * art.height / art.width, end - top - 197);
            float sceneY = top + artHeight * .5f;
            u.ShopScene(sceneY, artHeight);
            u.Box(u.screenCenter.x, top / 2 - 60, u.extent.x, top + 120, Ink);
            u.Box(u.screenCenter.x, top + artHeight + H * .5f, u.extent.x, H, Ink);
            u.Wallet(p.cash); u.Button("", 355, 32, 54, 47, Back, 4, 18, "Icon8");
            u.Label(shop ? "FIELD STORE" : "ARMORY", 235, 32, 163, 42, 24, Gold, true, true);
            float row = top + artHeight + 37;


            int count = shop ? 6 : 5;
            for (int i = 0; i < count; i++)
            {
                int id = i; float x = 200 + (i - (count - 1) * .5f) * 360 / count;
                u.Button("", x, row, 344 / count, 62, () => { item = id; Go(page); }, i == item ? 3 : 1);
                u.Art("Gear" + (i == 5 ? 7 : i), x, row, 300 / count, 45);
                if (i < 5 && p.Worn(i)) u.Art("Badge8", x + 17, row + 18, 20, 20);
            }
            var it = book.items[item];
            preview = new Inspection(book, p, u, item, sceneY, false, 200, 340, Mathf.Min(155, artHeight - 18), true);
            y = row - 49 + Mathf.Max(0, end - top - artHeight - 197) * .42f;
            u.Label(it.title.ToUpperInvariant(), 200, y + 122, 340, 32, 27, Gold, true);
            if (item == 5)
            {
                u.Label("Cash and one gear card", 200, y + 158, 332, 30, 18, White);
                u.Label("IN STASH   " + p.chests, 200, y + 184, 320, 22, 15, Mint);
            }
            else
            {
                var bag = p.bags[item];
                u.Label(Stat(item), 200, y + 157, 350, 25, 16, White);
                u.Label((p.Worn(item) ? "EQUIPPED   /   " : "") + (bag.Rank > 0 ? "LEVEL " + bag.Rank + "   /   " + bag.count[bag.Rank - 1] + " AT THIS LEVEL" : "UNOWNED"), 200, y + 184, 336, 23, 14, Mint);
            }
            if (shop)
            {
                string buy = it.unlock > p.stage ? "UNLOCK AT CONTRACT " + it.unlock : p.cash < it.cost ? "NEED $" + (it.cost - p.cash) : "BUY   /   $" + it.cost;
                u.Button(buy, 200, H - 156, 344, 61, p.stage >= it.unlock && p.cash >= it.cost ? () => { offer = item; Go(Page.Confirm); } : null, 3, 22);
                u.Button(item == 5 ? "OPEN CHEST   x" + p.chests : "TO ARMORY", 200, H - 79, 344, 54, item == 5 ? (p.chests > 0 ? OpenChest : null) : () => Go(Page.Armory), 1);
            }
            else
            {
                Stock s = p.bags[item]; bool worn = p.Worn(item);
                if (item < 3 && !worn) u.Label("CURRENT    " + Stat(p.rifle), 200, H - 218, 350, 22, 13, White);
                if (s.Rank == 0) u.Button("FIND IN STORE", 200, H - 140, 336, 60, () => Go(Page.Store));
                else
                {
                    u.Button(worn ? (item == 0 ? "EQUIPPED" : "UNEQUIP") : "EQUIP", 200, H - 168, 346, 53, worn && item == 0 ? null : () => { p.Wear(item); fx.Tap(true); Go(page); });
                    u.Button(s.Rank < 6 ? "UPGRADE    $" + p.Cost(item) : "MAX LEVEL", 200, H - 106, 346, 51, s.Rank < 6 && p.cash >= p.Cost(item) ? () => Improve(false) : null, 5);
                    u.Button(s.Pair < 0 ? "MERGE    /    NEED A PAIR" : "MERGE  2 x L" + (s.Pair + 1) + "   >   L" + (s.Pair + 2), 200, H - 46, 346, 48, s.Pair >= 0 ? () => Improve(true) : null, 1, 16);
                }
            }
        }
        void Improve(bool merge) { if (p.Improve(item, merge)) fx.Tap(true); Go(page); }
        void Crew()
        {
            Header("CREW");
            string[] roles = { "POINT OPERATIVE", "RIFLEMAN", "HEAVY", "ELITE SNIPER" };
            u.Panel(u.mid + 6, 398);
            preview = new Inspection(book, p, u, agent, u.mid - 69, true);
            u.Label(book.names[agent].ToUpperInvariant(), 200, u.mid + 67, 332, 50, 36, Gold, true);
            u.Label(roles[agent] + "    /    " + book.hp[agent] + " HP", 200, u.mid + 104, 330, 28, 17, White);
            for (int i = 0; i < 4; i++)
            {
                int id = i; u.Button(book.names[i], 74 + i * 84, u.mid + 157, 81, 50, () => { agent = id; Go(Page.Crew); }, i == agent ? 3 : 1, 17);
            }
            bool owned = (p.roster & (1 << agent)) != 0;
            u.Button(p.actor == agent ? "DEPLOYED" : owned ? "SELECT" : "RECRUIT    $" + book.prices[agent], 200, H - 82, 337, 65, p.actor != agent && (owned || p.cash >= book.prices[agent]) ? () =>
            {
                if (!owned) { offer = agent + 6; Go(Page.Confirm); } else { p.actor = agent; p.Save(); Home(); }
            }
            : null);
        }
        void Confirm()
        {
            bool crew = offer >= 6;
            string name = crew ? book.names[agent] : book.items[item].title;
            int price = crew ? book.prices[agent] : book.items[item].cost;
            Header("CONFIRM"); u.Panel(u.mid - 26, 242);
            u.Art(crew ? "Badge1" : "Gear" + (item == 5 ? 7 : item), 200, u.mid - 70, 151, 115);
            u.Label(name, 200, u.mid + 14, 345, 37, 28, Gold, true);
            u.Label("$" + p.cash + "    >    $" + (p.cash - price), 200, u.mid + 65, 325, 36, 22, Mint);
            u.Button("BUY FOR $" + price, 200, H - 146, 325, 59, BuyOffer);
            u.Button("CANCEL", 200, H - 71, 325, 54, Back, 1);
        }
        void BuyOffer()
        {
            bool crew = offer >= 6;
            int price = crew ? book.prices[agent] : book.items[item].cost;
            {
                if (crew && p.cash >= price && (p.roster & (1 << agent)) == 0) { p.cash -= price; p.roster |= 1 << agent; p.actor = agent; p.Save(); }
                if (!crew) p.Buy(book, item); fx.Tap(true); Go(crew ? Page.Crew : Page.Store);
            }
        }
        void Settings()
        {
            Header("SETTINGS");
            void Adjust(string label, int n, float value, System.Action<float> setter)
            {
                float y = 178 + n * 59;
                void Change(float by) { setter(Mathf.Clamp(value + by, n == 3 ? .5f : 0, n == 3 ? 2 : 1)); p.Save(); Go(page); }
                u.Label(label, 106, y, 185, 37, 19, White, true); u.Label(Mathf.RoundToInt(value * 100) + "%", 286, y, 74, 40, 18, Gold);
                u.Button("-", 219, y, 53, 47, () => Change(-.1f), 1, 27); u.Button("+", 353, y, 53, 47, () => Change(.1f), 1, 24);
            }
            Adjust("MUSIC", 0, p.music, v => p.music = v); Adjust("EFFECTS", 1, p.sfx, v => p.sfx = v); Adjust("INTERFACE", 2, p.ui, v => p.ui = v); Adjust("AIM SPEED", 3, p.aim, v => p.aim = v);
            void Option(string text, float x, float y, bool on, System.Action change)
            {
                u.Button(text, x, y, 176, 56, () => { change(); p.Save(); Quality(); Go(page); }, on ? 5 : 1, 15);
            }
            Option("SHAKE " + (p.shake ? "ON" : "OFF"), 107, 437, p.shake, () => p.shake = !p.shake);
            Option("HAPTICS " + (p.haptic ? "ON" : "OFF"), 293, 437, p.haptic, () => p.haptic = !p.haptic);
            Option(p.high ? "QUALITY   60" : "ECO   30", 107, 505, p.high, () => p.high = !p.high);
            Option(p.sticky ? "STAY SCOPED" : "AUTO ZOOM OUT", 293, 505, p.sticky, () => p.sticky = !p.sticky);
            OrientationOption(200, 568, 360);
            if (fromSettings == Page.Home) u.Button("RESET PROGRESS", 200, H - 70, 260, 49, () => Go(Page.Reset), 4, 16);
        }
        void ResetPanel()
        {
            Header("START OVER?");
            u.Label("Erase all local progress and purchases?", 200, u.mid - 62, 360, 44, 18, White);
            u.Button("KEEP MY SAVE", 200, u.mid + 13, 326, 58, Back);
            u.Button("ERASE SAVE", 200, u.mid + 90, 326, 53, EraseSave, 4);
        }
        void EraseSave()
        {
            p = new Profile { sandbox = p.sandbox }; p.Save(); mission = 0; fx = new Feedback(book, p, NewBus()); ApplyOrientation(); Quality(); Home();
        }
    }
}
