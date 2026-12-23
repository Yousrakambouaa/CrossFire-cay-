using UnityEngine;
using UnityEngine.UI;
using static Cay.InkUI;
namespace Cay
{
    public partial class CayGame
    {
        Text phaseText, ammo, hp1, hp2, hint, notice, guide, wallet;
        RawImage hpFill, foeFill, timeFill, laser, reticle, word, flash;
        RectTransform scope, arrows;
        float hp, enemyHp, popupTime;
        Texture2D aperture, glow;
        static Texture2D Radial(bool light)
        {
            const int n = 256;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var colors = new Color32[n * n];
            for (int i = 0; i < colors.Length; i++)
            {
                float x = (i % n + .5f) / 128 - 1, y = (i / n + .5f) / 128 - 1;
                float r = Mathf.Sqrt(x * x + y * y);
                colors[i] = light ? new Color(1, .75f, .12f, Mathf.Clamp01(1 - r) * .78f) : new Color(.018f, .04f, .069f, Mathf.SmoothStep(0, .975f, (r - .84f) * 18));
            }
            t.SetPixels32(colors); t.Apply(false, true); return t;
        }
        Text Health(float x, string title, out RawImage fill)
        {
            u.Box(x, 41, 151, 56, Ink);
            var value = u.Label(title, x, 31, 147, 26, 16, White, true);
            u.Box(x, 54, 137, 11, new Color(.19f, .22f, .27f));
            fill = u.Box(x - 68.5f, 54, 137, 11, x < 200 ? Mint : Red);
            fill.rectTransform.pivot = new Vector2(0, .5f);
            return value;
        }
        int cachedHealth, cachedRival, cachedCash, cachedAmmo, cachedSeconds;
        string cachedPhase;
        void Hud()
        {
            cachedHealth = cachedRival = cachedCash = cachedSeconds = -1;
            cachedAmmo = int.MinValue;
            if (duel.phase == Phase.Finish) return;
            scope = u.Box(200, u.mid, 400, H, new Color(0, 0, 0, .08f)).rectTransform;
            if (!aperture) aperture = Radial(false);
            u.Box(200, u.mid, 400, 400, White, scope).texture = aperture;
            u.Box(200, (u.mid - 200) / 2, 400, u.mid - 199, new Color(.018f, .04f, .069f, .975f), scope);
            u.Box(200, H - (u.mid - 200) / 2, 400, u.mid - 199, new Color(.018f, .04f, .069f, .975f), scope);
            u.Art("Scope", 200, u.mid, 400, 400, true, scope);
            u.Box(200, u.mid, 2, 335, new Color(0, 0, 0, .7f), scope); u.Box(200, u.mid, 335, 2, new Color(0, 0, 0, .7f), scope);
            u.Box(200, u.mid, 5, 5, Red, scope);
            guide = u.Label("", 200, u.mid - 41, 376, 26, 24, Gold, true, true, scope);
            u.Art("Plate4", 292, H - 86, 181, 77, false, scope); u.Label("FIRE", 292, H - 87, 167, 55, 31, White, true, true, scope);
            flash = u.Art("Burst2", 164, H - 161, 120, 113, true, scope);
            arrows = u.Box(200, H - 86, 363, 72, new Color(.024f, .048f, .085f, .88f)).rectTransform;
            u.Label("<    LEFT", 86, 36, 152, 45, 24, Gold, true, false, arrows);
            u.Label("RIGHT    >", 273, 36, 152, 45, 24, Gold, true, false, arrows);
            u.Box(181, 36, 2, 48, White, arrows);
            laser = u.Box(200, 300, 3, 220, Red); reticle = u.Art("Scope", 200, 300, 69, 69); reticle.color = Red;
            hp1 = Health(85, book.names[p.actor], out hpFill); hp2 = Health(315, book.names[duel.level.rival], out foeFill);
            u.Button("", 200, 40, 52, 51, () => Go(Page.Pause), 1, 18, "Icon6");
            phaseText = u.Label("", 200, 101, 360, 44, 26, White, true, true);
            u.Box(200, 130, 216, 10, Ink); timeFill = u.Box(94, 130, 212, 6, Gold); timeFill.rectTransform.pivot = new Vector2(0, .5f);
            wallet = u.Label("", 61, 95, 107, 30, 16, Mint, true, true);
            hint = u.Label("", 200, H - 160, 365, 36, 18, White, true, true);
            ammo = u.Label("", 105, H - 88, 182, 58, 21, Gold, true, true);
            notice = u.Label("", 200, u.mid - 125, 320, 50, 26, Gold, true, true);
            word = u.Art("Word0", 200, u.mid + 112, 125, 92, false);
            HudStep(0);
        }
        void Popup(string text, Color tint, int icon)
        {
            if (!notice) return;
            popupTime = .53f; notice.text = text; notice.color = tint;
            word.texture = icon >= 0 ? book.Pic("Word" + icon) : null;
        }
        Vector2 Project(Vector3 pt)
        {
            var v = cam.WorldToViewportPoint(pt); return new Vector2(v.x * 400, (1 - v.y) * H);
        }
        void HudStep(float dt)
        {
            var f = duel.phase; if (f == Phase.Finish) return;
            hp = Mathf.MoveTowards(hp, duel.player.health, dt * 194); enemyHp = Mathf.MoveTowards(enemyHp, duel.enemy.health, dt * 194);
            hpFill.rectTransform.sizeDelta = new Vector2(hp / duel.player.max * 137, 11);
            foeFill.rectTransform.sizeDelta = new Vector2(enemyHp / duel.enemy.max * 137, 11);
            if (cachedHealth != duel.player.health)
                hp1.text = book.names[p.actor] + "   " + (cachedHealth = duel.player.health) + " HP";
            if (cachedRival != duel.enemy.health)
                hp2.text = book.names[duel.level.rival] + "   " + (cachedRival = duel.enemy.health) + " HP";
            if (cachedCash != p.cash) wallet.text = "$ " + (cachedCash = p.cash);
            bool danger = f == Phase.Defense, hide = f == Phase.Hide, off = f == Phase.Attack;
            var phaseTitle = danger ? duel.Locked ? "LOCKED" : "DODGE" : hide ? "HIDE" : off ? "ATTACK" : "READY";
            int seconds = Mathf.CeilToInt(duel.left);
            if (cachedSeconds != seconds || cachedPhase != phaseTitle)
            {
                cachedSeconds = seconds;
                cachedPhase = phaseTitle;
                phaseText.text = phaseTitle + "   " + seconds;
            }
            timeFill.color = phaseText.color = danger ? Red : off ? Gold : White;
            timeFill.rectTransform.sizeDelta = new Vector2(212 * duel.left / (off || danger ? duel.level.duration : hide ? 2.2f : 2.1f), 6);
            scope.gameObject.SetActive(scoped); arrows.gameObject.SetActive(danger || hide);
            guide.text = Mathf.Abs(duel.enemy.x - aim.x) > 1.27f ? duel.enemy.x < aim.x ? "<   TARGET" : "TARGET   >" : "";
            flash.enabled = kick > .033f;
            var mag = duel.gun;
            int rounds = !off ? -100 : mag.reload > 0 ? -Mathf.CeilToInt(mag.reload * 10) : mag.ammo;
            if (cachedAmmo != rounds)
            {
                cachedAmmo = rounds;
                ammo.text = off ? (mag.reload > 0 ? "RELOAD " + mag.reload.ToString("0.0") : mag.ammo + " / " + mag.spec.mag + "\n" + mag.spec.title) : "";
            }
            hint.text = off ? scoped ? "DRAG TO AIM    /    TAP TO FIRE" : "TAP TO SCOPE" : hide ? "SLIDE TO COVER    /    GRAB CASH" : danger ? duel.Locked ? "MOVE NOW!" : "SLIDE TO DODGE" : duel.level.title.ToUpperInvariant();
            popupTime -= dt; notice.enabled = popupTime > 0; word.enabled = popupTime > 0 && word.texture;
            notice.rectTransform.anchoredPosition = new Vector2(200, -u.mid + 142 - 36 * popupTime);
            laser.enabled = reticle.enabled = danger;
            if (danger)
            {
                var a = Project(new Vector3(duel.enemy.x, 1.4f, Duel.Distance)); var z = Project(new Vector3(duel.mark.x, duel.mark.y, 0));
                var d = z - a;
                laser.rectTransform.anchoredPosition = Vector2.Scale((a + z) / 2, new Vector2(1, -1));
                laser.rectTransform.sizeDelta = new Vector2(duel.Locked ? 5 : 2, d.magnitude);
                laser.rectTransform.localEulerAngles = Vector3.forward * (Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
                reticle.rectTransform.anchoredPosition = new Vector2(z.x, -z.y);
                laser.color = reticle.color = duel.Locked ? Red : Gold;
            }
        }
        void Paused()
        {
            u.Box(200, u.mid, 400, H, new Color(.02f, .04f, .08f, .76f)); u.Panel(u.mid, 414);
            u.Label("PAUSED", 200, u.mid - 159, 343, 54, 40, Gold, true);
            u.Label("Drag to aim. Tap FIRE between shots.\nMove when the sight turns red.", 200, u.mid - 91, 338, 62, 17, White);
            u.Button("RESUME", 200, u.mid - 5, 303, 61, () => Go(Page.Match));
            u.Button("SETTINGS", 200, u.mid + 72, 303, 55, () => { fromSettings = Page.Pause; Go(Page.Settings); }, 1);
            u.Button("LEAVE BATTLE", 200, u.mid + 143, 303, 51, Home, 4);
        }
        void Results()
        {
            if (duel.Won) u.Art("Word6", 200, 112, 245, 180);
            else u.Label("DEFEAT", 200, 117, 383, 75, 54, Red, true, true);
            u.Panel(H - 157, 270);
            u.Label(duel.level.title.ToUpperInvariant() + "   /   " + duel.shots + " SHOTS", 200, H - 261, 344, 33, 19, Gold, true);
            counter = u.Label(duel.Won ? "" : book.names[p.actor].ToUpperInvariant() + " DOWN", 200, H - 217, 332, 42, 29, duel.Won ? Mint : Red, true);
            u.Label("$" + duel.claimed + " COLLECTED    /    " + (duel.Won ? "CHEST EARNED" : "TRY ANOTHER ROUTE"), 200, H - 181, 333, 30, 15, White);
            u.Button(duel.Won ? "OPEN CHEST" : "RETRY", 200, H - 124, 314, 58, duel.Won ? OpenChest : StartBattle, 3, 23);
            u.Button("HOME", 200, H - 59, 314, 48, () => { if (duel.Won) mission = p.stage - 1; Home(); }, 1);
        }
        void Prize()
        {
            u.Label("SUPPLY DROP", 200, 87, 365, 60, 38, Gold, true, true);
            if (!revealed) { u.Button("SKIP", 200, H - 73, 200, 54, Reveal, 1); return; }
            if (!glow) glow = Radial(true);
            u.Box(200, u.mid + 25, 376, 264, White).texture = glow;
            u.Art("Burst7", 200, u.mid - 36, 165, 143);
            u.Panel(H - 126, 207); u.Art("Gear" + drop, 75, H - 161, 78, 80);
            counter = u.Label("+$" + coins, 244, H - 181, 238, 43, 32, Mint, true);
            u.Label(book.items[drop].title + "   /   L1", 243, H - 139, 231, 28, 18, White, true);
            u.Button("CONTINUE", 200, H - 71, 315, 62, () => { mission = p.stage - 1; Home(); }, 3, 23);
        }
    }
}
