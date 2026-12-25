using UnityEngine;
using static Cay.InkUI;

namespace Cay
{
    public partial class CayGame
    {
        // Keep the sight on the optical axis even when the safe area is asymmetric.
        float Diameter
        {
            get
            {
                float top = u.screenCenter.y, bottom = H - top;
                float radius = u.Wide
                    ? Mathf.Min((W - 350) * .5f, Mathf.Min(top - 48, bottom - 37))
                    : Mathf.Min(200, Mathf.Min(top - 140, bottom - 176));
                return 2 * Mathf.Max(100, radius);
            }
        }
        float ScopeFov => 2 * Mathf.Atan(Mathf.Tan(22 * Mathf.Deg2Rad) * .5f * u.extent.y / Diameter) * Mathf.Rad2Deg;
        Rect FireArea => u.Wide ? new Rect(W - 167, H - 96, 160, 86) : new Rect(194, H - 137, 196, 112);

        void DrawSight()
        {
            var c = u.screenCenter; float d = Diameter, r = d * .5f;
            if (!aperture) aperture = Radial(false);
            var dark = new Color(.018f, .04f, .069f, .975f);
            scope = u.Box(c.x, c.y, d, d, new Color(0, 0, 0, .08f)).rectTransform;
            u.Box(r, r, d, d, White, scope).texture = aperture;
            float side = Mathf.Max(0, (u.extent.x - d) * .5f), cap = Mathf.Max(0, (u.extent.y - d) * .5f);
            for (int i = 0; i < 2; i++)
            {
                u.Box(i == 0 ? -side * .5f : d + side * .5f, r, side + .5f, u.extent.y, dark, scope);
                u.Box(r, i == 0 ? -cap * .5f : d + cap * .5f, d, cap + .5f, dark, scope);
            }
            u.Art("Scope", r, r, d, d, true, scope);
            var ink = new Color(0, 0, 0, .7f);
            u.Box(r, r, 2, d * .84f, ink, scope); u.Box(r, r, d * .84f, 2, ink, scope); u.Box(r, r, 5, 5, Red, scope);
            guide = u.Label("", r, r - 41, d * .9f, 27, u.Wide ? 18 : 24, Gold, true, true, scope);
            Vector2 fire = new Vector2(u.Wide ? W - 88 : 292, H - (u.Wide ? 54 : 86)) - c + Vector2.one * r;
            u.Art("Plate4", fire.x, fire.y, u.Wide ? 151 : 181, u.Wide ? 67 : 77, false, scope);
            u.Label("FIRE", fire.x, fire.y - 1, 141, 50, u.Wide ? 26 : 31, White, true, true, scope);
            // A scoped camera is metres ahead of the rifle. Keep reflected light at the lens edge.
            if (!glow) glow = Radial(true);
            flash = u.Box(r, r + d * .42f, d * .78f, d * .41f, White, scope);
            flash.texture = glow;
        }
        void WidePause()
        {
            u.Flood(new Color(.02f, .04f, .08f, .72f)); u.Panel(Y, 268, 636, X);
            u.Label("PAUSED", X - 148, Y - 58, 265, 60, 41, Gold, true);
            u.Label("Drag to aim. Tap FIRE between shots.\nMove when the sight turns red.", X - 148, Y + 21, 290, 85, 16, White);
            u.Button("RESUME", X + 152, Y - 75, 266, 59, () => Go(Page.Match), 3, 22);
            u.Button("SETTINGS", X + 152, Y, 266, 55, () => { fromSettings = Page.Pause; Go(Page.Settings); }, 1);
            u.Button("LEAVE BATTLE", X + 152, Y + 73, 266, 52, Home, 4);
        }
        void WideResults()
        {
            float x = W - 173;
            u.Panel(Y, 302, 316, x);
            if (duel.Won) u.Art("Word6", W * .165f, Y - 48, 207, Mathf.Min(149, W * .18f));
            else u.Label("DEFEAT", W * .165f, Y - 35, W * .29f, 75, 46, Red, true, true);
            u.Label(duel.level.title.ToUpperInvariant() + "   /   " + duel.shots + " SHOTS", x, Y - 113, 295, 32, 18, Gold, true);
            counter = u.Label(duel.Won ? "" : book.names[p.actor].ToUpperInvariant() + " DOWN", x, Y - 65, 292, 43, 30, duel.Won ? Mint : Red, true);
            u.Label("$" + duel.claimed + " COLLECTED    /    " + (duel.Won ? "CHEST EARNED" : "TRY ANOTHER ROUTE"), x, Y - 26, 296, 31, 14, White);
            u.Button(duel.Won ? "OPEN CHEST" : "RETRY", x, Y + 37, 284, 60, duel.Won ? OpenChest : StartBattle, 3, 21);
            u.Button("HOME", x, Y + 105, 284, 50, () => { if (duel.Won) mission = p.stage - 1; Home(); }, 1);
        }
        void WidePrize()
        {
            float x = W - 174;
            u.Label("SUPPLY DROP", revealed ? (W - 327) * .5f : X, 46, 330, 56, 35, Gold, true, true);
            if (!revealed) { u.Button("SKIP", W - 100, H - 42, 167, 52, Reveal, 1); return; }
            u.Panel(Y, 316, 315, x);
            u.Art("Gear" + drop, x, Y - 93, 148, 95);
            u.Label(book.items[drop].title + "   /   L1", x, Y - 21, 277, 32, 21, White, true);
            counter = u.Label("+$" + coins, x, Y + 34, 280, 48, 33, Mint, true);
            u.Button("CONTINUE", x, Y + 107, 282, 61, () => { mission = p.stage - 1; Home(); }, 3, 22);
        }
    }
}
