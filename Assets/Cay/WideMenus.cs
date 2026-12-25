using UnityEngine;
using static Cay.InkUI;

namespace Cay
{
    public partial class CayGame
    {
        float W => u.W;
        float X => u.Center;
        float Y => u.mid;
        void OrientationOption(float x, float y, float width)
        {
            var mode = p.orientation == 1 ? "PORTRAIT" : p.orientation == 2 ? "LANDSCAPE" : "AUTO";
            u.Button("ORIENTATION   /   " + mode + "   >", x, y, width, 48, () =>
            {
                p.orientation = (p.orientation + 1) % 3; p.Save(); ApplyOrientation(); Go(Page.Settings);
            }, p.orientation == 0 ? 1 : 5, 16);
        }
        void WideHeader(string title, bool scene = false)
        {
            if (!scene) u.Back(true);
            u.Box(u.screenCenter.x, -10, u.extent.x, 144, new Color(.025f, .055f, .09f, .89f));
            u.Box(u.screenCenter.x, 62, u.extent.x, 2, Gold);
            u.Wallet(p.cash); u.Label(title, X, 32, W - 315, 48, 30, Gold, true, true);
            u.Button("", W - 41, 31, 53, 46, Back, 4, 18, "Icon8");
        }
        bool WidePage()
        {
            switch (page)
            {
                case Page.Home: WideHome(); break;
                case Page.Campaign: WideCampaign(); break;
                case Page.Store: case Page.Armory: WideGear(page == Page.Store); break;
                case Page.Crew: WideCrew(); break;
                case Page.Settings: WideSettings(); break;
                case Page.Reset: case Page.Confirm: WideConfirm(page == Page.Reset); break;
                case Page.Pause: WidePause(); break;
                case Page.Chest: WidePrize(); break;
                case Page.Results: WideResults(); break;
                default: return false;
            }
            return true;
        }
        void WideHome()
        {
            u.Back(arena: CayBook.Arena(mission)); u.Wallet(p.cash);
            u.Button("", W - 40, 35, 52, 48, () => { fromSettings = Page.Home; Go(Page.Settings); }, 1, 18, "Icon2");
            float x = Mathf.Min(W * .245f, 232);
            float y = (H - 400) * .43f;
            u.Label("CROSSFIRE", x, 90 + y, 320, 60, 49, White, true, true).transform.localEulerAngles = Vector3.forward * 4;
            u.Label("CAY", x, 144 + y, 260, 74, 68, Gold, true, true).transform.localEulerAngles = Vector3.forward * 4;
            u.Button("CREW", x - 74, H - 191, 141, 47, () => { agent = p.actor; Go(Page.Crew); }, 1, 17, "Badge1");
            u.Button("x " + p.chests, x + 74, H - 191, 141, 47, p.chests > 0 ? OpenChest : null, 1, 19, "Gear7");
            u.Box(x, H - 112, 298, 87, new Color(.025f, .05f, .09f, .93f));
            u.Box(x, H - 156, 298, 3, Gold);
            u.Label(CayBook.Arenas[CayBook.Arena(mission)].ToUpperInvariant() + "   /   " + (mission + 1).ToString("00"), x, H - 134, 290, 25, 14, Mint);
            u.Label(book.missions[mission].title.ToUpperInvariant(), x, H - 104, 289, 36, 26, White, true);
            u.Button("PLAY", x, H - 51, 312, 69, StartBattle, 3, 34, "Icon0");
            float width = Mathf.Min(178, (W - x - 192) / 3);
            for (int i = 0; i < 3; i++)
            {
                int id = i;
                u.Button(new[] { "CAMPAIGN", "STORE", "ARMORY" }[i], W - 14 - (2.5f - i) * width, H - 45, width - 5, 54, () =>
                {
                    if (id == 0) Go(Page.Campaign);
                    else { item = id == 1 ? 0 : p.rifle; Go(id == 1 ? Page.Store : Page.Armory); }
                }, 1, width < 135 ? 15 : 18, i == 0 ? null : i == 1 ? "Gear6" : "Icon3");
            }
        }
        void WideCampaign()
        {
            WideHeader(CayBook.Arenas[campaignArena].ToUpperInvariant());
            ArenaTabs(86, 167);
            float step = Mathf.Min(385, (W - 24) / 2), dy = Mathf.Min(108, (H - 114) / 3);
            for (int slot = 0; slot < (campaignArena == 0 ? 6 : 2); slot++)
            {
                int i = campaignArena == 0 ? slot : 4 + campaignArena * 2 + slot;
                int id = i; var level = book.missions[i];
                float x = X + (slot % 2 - .5f) * step, y = campaignArena == 0 ? (H + 104) * .5f + (slot / 2 - 1) * dy : H - 52;
                u.Button("", x, y, step - 10, 78, i < p.stage ? () => { mission = id; p.selectedContract = id + 1; p.Save(); Home(); } : null, i == mission ? 3 : 1);
                u.Art(i < p.cleared ? "Badge8" : i < p.stage ? "Badge2" : "Badge6", x - step * .39f, y, 33, 35);
                u.Label(level.title, x - 9, y - 11, step * .55f, 29, 20, i == mission ? Ink : White, true);
                u.Label(book.names[level.rival] + "   /   " + level.health + " HP", x - 9, y + 13, step * .55f, 23, 13, i == mission ? Ink : Mint);
                u.Label("$" + level.reward, x + step * .35f, y, 65, 25, 18, i == mission ? Ink : Gold, true);
            }
        }
        void WideGear(bool shop)
        {
            u.Flood(Ink);
            float panel = Mathf.Min(352, W * .415f), left = W - panel, x = left + panel * .5f;
            float artH = H - 63;
            // Fit the full painting between the header and the item rail.
            var art = book.Pic("BackdropShop");
            float artY = (H - 19) * .5f;
            float width = left + u.extent.x * .5f - u.screenCenter.x;
            float height = Mathf.Min(H - 145, width * art.height / art.width);
            u.Art("BackdropShop", left - width * .5f, artY, width, height);
            WideHeader(shop ? "FIELD STORE" : "ARMORY", true);
            float y = 63 + artH * .5f;
            int count = shop ? 6 : 5;
            float cell = Mathf.Min(85, (left - 20) / count);
            for (int i = 0; i < count; i++)
            {
                int id = i; float cx = left * .5f + (i - (count - 1) * .5f) * cell;
                u.Button("", cx, H - 43, cell - 5, 60, () => { item = id; Go(page); }, i == item ? 3 : 1);
                u.Art("Gear" + (i == 5 ? 7 : i), cx, H - 43, cell - 12, 44);
                if (i < 5 && p.Worn(i)) u.Art("Badge8", cx + cell * .26f, H - 27, 19, 19);
            }
            preview = new Inspection(book, p, u, item, artY, false, left * .5f, Mathf.Min(left - 24, height * art.width / art.height), Mathf.Min(height - 8, 260), true);
            var it = book.items[item];
            bool worn = p.Worn(item); var bag = item < 5 ? p.bags[item] : null;
            u.Label(item == 5 ? "SUPPLIES" : item < 3 ? "RIFLE" : "PROTECTION", x, y - 137, panel - 20, 24, 14, Mint, true);
            u.Label(it.title.ToUpperInvariant(), x, y - 101, panel - 18, 44, 30, Gold, true);
            u.Label(item == 5 ? "Cash and one gear card" : Stat(item), x, y - 61, panel - 20, 30, 15, White);
            string status = item == 5 ? "IN STASH   " + p.chests : bag.Rank == 0 ? "UNOWNED" : (worn ? "EQUIPPED    /    " : "") + "LEVEL " + bag.Rank + "    /    x" + bag.count[bag.Rank - 1];
            u.Label(status, x, y - 31, panel - 22, 27, 15, Mint, true);
            float w = panel - 24;
            if (shop)
            {
                string buy = it.unlock > p.stage ? "UNLOCK AT CONTRACT " + it.unlock : p.cash < it.cost ? "NEED $" + (it.cost - p.cash) : "BUY   /   $" + it.cost;
                u.Button(buy, x, y + 39, w, 61, p.stage >= it.unlock && p.cash >= it.cost ? () => { offer = item; Go(Page.Confirm); } : null, 3, 21);
                u.Button(item == 5 ? "OPEN CHEST   x" + p.chests : "TO ARMORY", x, y + 108, w, 53, item == 5 ? (p.chests > 0 ? OpenChest : null) : () => Go(Page.Armory), 1);
            }
            else
            {
                if (item < 3 && !worn) u.Label("CURRENT    " + Stat(p.rifle), x, y - 6, w, 21, 13, White);
                if (bag.Rank == 0) u.Button("FIND IN STORE", x, y + 77, w, 60, () => Go(Page.Store));
                else
                {
                    u.Button(worn ? (item == 0 ? "EQUIPPED" : "UNEQUIP") : "EQUIP", x, y + 32, w, 49, worn && item == 0 ? null : () => { p.Wear(item); fx.Tap(true); Go(page); });
                    u.Button(bag.Rank < 6 ? "UPGRADE    $" + p.Cost(item) : "MAX LEVEL", x, y + 85, w, 48, bag.Rank < 6 && p.cash >= p.Cost(item) ? () => Improve(false) : null, 5);
                    u.Button(bag.Pair < 0 ? "MERGE    /    NEED A PAIR" : "MERGE  2 x L" + (bag.Pair + 1) + "   >   L" + (bag.Pair + 2), x, y + 138, w, 48, bag.Pair >= 0 ? () => Improve(true) : null, 1, 15);
                }
            }
        }
        void WideCrew()
        {
            u.Back(true); WideHeader("CREW", true);
            float x = W * .741f, y = Y + 32, w = Mathf.Min(344, W * .46f);
            preview = new Inspection(book, p, u, agent, y, true, W * .255f, W * .47f, H - 82);
            u.Panel(y, 304, w, x);
            u.Label(book.names[agent].ToUpperInvariant(), x, y - 107, w - 18, 48, 37, Gold, true);
            u.Label(new[] { "POINT OPERATIVE", "RIFLEMAN", "HEAVY", "ELITE SNIPER" }[agent] + "    /    " + book.hp[agent] + " HP", x, y - 68, w - 20, 26, 16, Mint);
            for (int i = 0; i < 4; i++)
            {
                int id = i; u.Button(book.names[i], x + (i % 2 - .5f) * (w - 22) * .5f, y - 16 + i / 2 * 54, (w - 32) * .5f, 49, () => { agent = id; Go(Page.Crew); }, i == agent ? 3 : 1, 18);
            }
            bool owned = (p.roster & (1 << agent)) != 0;
            u.Button(p.actor == agent ? "DEPLOYED" : owned ? "SELECT" : "RECRUIT    $" + book.prices[agent], x, y + 107, w - 28, 56, p.actor != agent && (owned || p.cash >= book.prices[agent]) ? () =>
            {
                if (!owned) { offer = agent + 6; Go(Page.Confirm); } else { p.actor = agent; p.Save(); Home(); }
            }
            : null);
        }
        void WideSettings()
        {
            WideHeader("SETTINGS");
            float w = Mathf.Min(364, (W - 42) / 2), x = X - w * .5f - 6, right = X + w * .5f + 6, y = Y + 32;
            u.Panel(y, 294, w, x); u.Panel(y, 294, w, right);
            void Adjust(string name, int i, float val, System.Action<float> set)
            {
                float row = y - 99 + i * 66;
                void Change(float d) { set(Mathf.Clamp(val + d, i == 3 ? .5f : 0, i == 3 ? 2 : 1)); p.Save(); Go(page); }
                u.Label(name, x - w * .27f, row, w * .4f, 31, 17, White, true);
                u.Button("-", x - 3, row, 47, 47, () => Change(-.1f), 1, 24);
                u.Label(Mathf.RoundToInt(val * 100) + "%", x + w * .18f, row, 65, 34, 17, Gold);
                u.Button("+", x + w * .38f, row, 47, 47, () => Change(.1f), 1, 24);
            }
            Adjust("MUSIC", 0, p.music, v => p.music = v); Adjust("EFFECTS", 1, p.sfx, v => p.sfx = v);
            Adjust("INTERFACE", 2, p.ui, v => p.ui = v); Adjust("AIM SPEED", 3, p.aim, v => p.aim = v);
            void Toggle(int i, string title, bool on, System.Action act)
            {
                u.Button(title, right + (i % 2 - .5f) * (w - 19) * .5f, y - 103 + i / 2 * 61, (w - 28) * .5f, 51, () => { act(); p.Save(); Quality(); Go(page); }, on ? 5 : 1, 15);
            }
            Toggle(0, "SHAKE " + (p.shake ? "ON" : "OFF"), p.shake, () => p.shake = !p.shake);
            Toggle(1, "HAPTICS " + (p.haptic ? "ON" : "OFF"), p.haptic, () => p.haptic = !p.haptic);
            Toggle(2, p.high ? "QUALITY   60" : "ECO   30", p.high, () => p.high = !p.high);
            Toggle(3, p.sticky ? "STAY SCOPED" : "AUTO ZOOM OUT", p.sticky, () => p.sticky = !p.sticky);
            OrientationOption(right, y + 26, w - 22);
            if (fromSettings == Page.Home) u.Button("RESET PROGRESS", right, y + 102, w - 22, 49, () => Go(Page.Reset), 4, 16);
        }
        void WideConfirm(bool reset)
        {
            WideHeader(reset ? "START OVER?" : "CONFIRM");
            bool crew = offer >= 6; float y = Y + 32;
            u.Panel(y, 262, 622, X);
            if (reset)
            {
                u.Label("Erase all local progress and purchases?", X, y - 58, 580, 50, 23, White, true);
                u.Button("KEEP MY SAVE", X - 145, y + 40, 275, 62, Back);
                u.Button("ERASE SAVE", X + 145, y + 40, 275, 62, EraseSave, 4);
                return;
            }
            u.Art(crew ? "Badge1" : "Gear" + (item == 5 ? 7 : item), X - 161, y, 255, 189);
            int price = crew ? book.prices[agent] : book.items[item].cost;
            u.Label(crew ? book.names[agent] : book.items[item].title, X + 132, y - 90, 290, 38, 29, Gold, true);
            u.Label("$" + p.cash + "   >   $" + (p.cash - price), X + 132, y - 45, 290, 33, 21, Mint);
            u.Button("BUY FOR $" + price, X + 132, y + 16, 285, 55, BuyOffer);
            u.Button("CANCEL", X + 132, y + 82, 285, 52, Back, 1);
        }
    }
}
