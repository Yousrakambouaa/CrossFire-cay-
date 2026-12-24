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
            fill = u.Box(x - 68.5f, 54, 137, 11, x < X ? Mint : Red);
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
            DrawSight();
            arrows = u.Box(X, H - (u.Wide ? 47 : 86), u.Wide ? W : 363, 72, u.Wide ? Color.clear : new Color(.024f, .048f, .085f, .88f)).rectTransform;
            if (u.Wide)
            {
                u.Art("Plate1", 92, 36, 161, 59, false, arrows);
                u.Art("Plate1", W - 92, 36, 161, 59, false, arrows);
            }
            u.Label("<    LEFT", u.Wide ? 92 : 86, 36, 152, 45, 22, Gold, true, false, arrows);
            u.Label("RIGHT    >", u.Wide ? W - 92 : 273, 36, 152, 45, 22, Gold, true, false, arrows);
            if (!u.Wide) u.Box(181, 36, 2, 48, White, arrows);
            laser = u.Box(X, Y, 3, 220, Red); reticle = u.Art("Scope", X, Y, 69, 69); reticle.color = Red;
            hp1 = Health(85, book.names[p.actor], out hpFill); hp2 = Health(W - 85, book.names[duel.level.rival], out foeFill);
            u.Button("", u.Wide ? W - 199 : X, 40, 52, 51, () => Go(Page.Pause), 1, 18, "Icon6");
            phaseText = u.Label("", X, u.Wide ? 21 : 101, u.Wide ? 193 : 185, 40, u.Wide ? 21 : 26, White, true, true);
            float timeY = u.Wide ? 42 : 130;
            u.Box(X, timeY, 216, 10, Ink); timeFill = u.Box(X - 106, timeY, 212, 6, Gold); timeFill.rectTransform.pivot = new Vector2(0, .5f);
            wallet = u.Label("", u.Wide ? 84 : 56, u.Wide ? 87 : 95, 101, 28, 16, Mint, true, true);
            hint = u.Label("", X, H - (u.Wide ? 24 : 160), u.Wide ? 320 : 365, 32, u.Wide ? 15 : 18, White, true, true);
            ammo = u.Label("", u.Wide ? 90 : 105, H - (u.Wide ? 51 : 88), u.Wide ? 160 : 182, 58, u.Wide ? 18 : 21, Gold, true, true);
            notice = u.Label("", X, Y - 125, 310, 42, u.Wide ? 21 : 26, Gold, true, true);
            word = u.Art("Word0", u.Wide ? W - 91 : X, u.Wide ? Y : Y + 112, 112, 82, false);
            if (popupTime > 0) { notice.text = lastNotice; notice.color = lastColor; word.texture = lastIcon; }
            HudStep(0);
        }
        string lastNotice;
        Color lastColor;
        Texture lastIcon;
        void Popup(string text, Color tint, int icon)
        {
            if (!notice) return;
            popupTime = .53f; notice.text = lastNotice = text; notice.color = lastColor = tint;
            word.texture = lastIcon = icon >= 0 ? book.Pic("Word" + icon) : null;
        }
        Vector2 Project(Vector3 pt)
        {
            var v = cam.WorldToViewportPoint(pt); return u.Viewport(v);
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
            notice.rectTransform.anchoredPosition = new Vector2(X, u.Wide ? -69 - 20 * popupTime : -u.mid + 142 - 36 * popupTime);
            laser.enabled = reticle.enabled = danger;
        }
        // Refresh after the arm solve so the warning starts on the current muzzle.
        void UpdateThreatLine()
        {
            if (page == Page.Match && duel.phase == Phase.Defense)
            {
                var a = Project(island.rival.Muzzle);
                duel.TraceRay(true, duel.mark, out var at);
                var z = Project(at);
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
            u.Flood(new Color(.02f, .04f, .08f, .76f)); u.Panel(u.mid, 414);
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
