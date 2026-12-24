using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Cay
{
    public static class RotationReview
    {
        const string Dir = "Temp/Rotation/";
        const BindingFlags Access = BindingFlags.Instance | BindingFlags.NonPublic;
        static void Log(string s) => File.AppendAllText(Dir + "test.txt", s + "\n");
        static void Check(bool ok, string name)
        {
            Log((ok ? "PASS " : "FAIL ") + name);
            if (!ok) Debug.LogError(name);
        }
        [MenuItem("Cay/Rotation review")]
        public static void Start()
        {
            Directory.CreateDirectory(Dir); File.WriteAllText(Dir + "test.txt", "Starting\n");
            SessionState.SetBool("CayRotation", true); EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Run()
        {
            if (!SessionState.GetBool("CayRotation", false)) return;
            SessionState.SetBool("CayRotation", false);
            var game = Object.FindFirstObjectByType<CayGame>();
            game.StartCoroutine(Review(game));
        }
        static IEnumerator Review(CayGame g)
        {
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(.55f);
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new Profile()), g.p);
            g.p.sandbox = true; g.mission = 0;
            var cam = Camera.main;
            var ui = (InkUI)typeof(CayGame).GetField("u", Access).GetValue(g);
            var buttons = (System.Collections.Generic.List<InkUI.ActionZone>)typeof(InkUI).GetField("buttons", Access).GetValue(ui);
            var go = typeof(CayGame).GetMethod("Go", Access);
            void Call(string action) => typeof(CayGame).GetMethod(action, Access).Invoke(g, null);
            void Show(Page page) => go.Invoke(g, new object[] { page });
            Vector2 Aim() => (Vector2)typeof(CayGame).GetField("aim", Access).GetValue(g);
            void Tap(Vector2 v) { g.Press(922, v); g.Release(922, v); }
            void Click(string name)
            {
                var zone = buttons.FirstOrDefault(a => a.rect.name.StartsWith(name));
                if (zone == null) { Check(false, "missing " + name + " on " + g.page); return; }
                Tap(zone.bounds.center);
            }
            RenderTexture rt = null;
            void Size(int w, int h, Rect? safe = null)
            {
                ui.testSafeArea = safe;
                if (rt) { cam.targetTexture = null; rt.Release(); Object.Destroy(rt); }
                rt = new RenderTexture(w, h, 24); cam.targetTexture = rt;
            }
            IEnumerator Shot(string name)
            {
                yield return null; yield return null; yield return null;
                var prior = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                File.WriteAllBytes(Dir + name + ".png", tex.EncodeToPNG()); Object.Destroy(tex); RenderTexture.active = prior;
                Log(name + " " + g.page + " " + rt.width + "x" + rt.height);
                foreach (var b in buttons)
                {
                    var r = b.bounds;
                    if (r.xMin < -.1f || r.yMin < -.1f || r.xMax > ui.W + .1f || r.yMax > ui.H + .1f)
                        Check(false, "safe area " + name + " " + b.rect.name);
                    foreach (var other in buttons) if (b != other && r.Overlaps(other.bounds))
                            Check(false, "overlap " + name + " " + b.rect.name + " " + other.rect.name);
                }
            }
            foreach (bool wide in new[] { false, true })
            {
                string key = wide ? "L" : "P";
                Size(wide ? 900 : 450, wide ? 450 : 900);
                yield return null; yield return null;
                Show(Page.Home); yield return Shot(key + "Home");
                foreach (var page in new[] { Page.Campaign, Page.Crew, Page.Store, Page.Confirm, Page.Armory, Page.Settings, Page.Reset })
                {
                    if (page == Page.Settings)
                    {
                        Show(Page.Home); Tap(new Vector2(ui.W - 43, 35));
                        Check(g.page == Page.Settings && buttons.Any(a => a.rect.name == "RESET PROGRESS"), "home settings " + key);
                    }
                    else Show(page);
                    yield return Shot(key + page);
                    if (page == Page.Settings)
                    {
                        for (int i = 1; i <= 3; i++) { Click("ORIENTATION"); Check(g.p.orientation == i % 3, "orientation cycle " + i); }
                    }
                    if (page == Page.Store && wide)
                    {
                        for (int i = 1; i < 6; i++) { Tap(buttons[i + 1].bounds.center); yield return Shot("Equipment" + i); }
                        Tap(buttons[1].bounds.center);
                    }
                }
                Show(Page.Home); Click("x "); yield return Shot(key + "Chest");
                int before = g.p.cash;
                if (buttons.Any(b => b.rect.name == "SKIP")) Click("SKIP");
                yield return new WaitForSecondsRealtime(.27f); yield return Shot(key + "Prize");
                Click("CONTINUE"); Check(g.p.cash == before && g.page == Page.Home, "chest " + key);
                g.mission = 0; Click("PLAY"); yield return Shot(key + "Intro");
                while (g.duel.phase == Phase.Intro) yield return null;
                yield return new WaitForSeconds(.27f); yield return Shot(key + "Attack");
                Tap(new Vector2(ui.Center, ui.mid)); yield return new WaitForSeconds(.34f); yield return Shot(key + "Scope");
                var d = g.duel; var aim = Aim();
                var actual = cam.WorldToViewportPoint(new Vector3(aim.x, aim.y, Duel.Distance));
                Check(Vector2.Distance(new Vector2(actual.x, actual.y), Vector2.one * .5f) < .003f, "centered " + key);
                var fire = wide ? new Vector2(ui.W - 88, ui.H - 54) : new Vector2(292, ui.H - 86);
                Tap(fire); Check(d.shots == 1 && g.scoped, "fire " + key);
                Call("Back"); Call("Back"); yield return Shot(key + "Pause");
                Click("SETTINGS"); yield return Shot(key + "PausedSettings"); Call("Back"); Click("RESUME");
                Check(g.page == Page.Match && g.duel == d, "resume " + key);
                while (d.phase == Phase.Attack) yield return null;
                yield return new WaitForSeconds(.41f); yield return Shot(key + "Hide");
                var right = new Vector2(ui.W - 87, ui.H - 55);
                g.Press(712, right); yield return new WaitForSeconds(.34f); g.Release(712, right);
                Check(d.player.x > .4f, "movement " + key);
                while (d.phase == Phase.Hide) yield return null;
                yield return new WaitForSeconds(.46f); yield return Shot(key + "Defense");
                while (d.phase == Phase.Defense) yield return null;
                for (int i = 0; i < 10 && d.phase == Phase.Attack; i++) { d.Shoot(new Vector2(d.enemy.x, d.enemy.Head)); yield return new WaitForSeconds(.44f); }
                yield return new WaitForSeconds(Duel.VictorySeconds + .6f); yield return Shot(key + "Win"); Check(g.page == Page.Results && d.Won, "win " + key);
                int credit = g.p.cash;
                Size(wide ? 600 : 800, wide ? 800 : 600);
                yield return Shot(key + "ResultTurn");
                Check(g.page == Page.Results && g.duel == d && g.p.cash == credit, "result rotation " + key);
                Size(wide ? 900 : 450, wide ? 450 : 900); yield return null; yield return null;
                g.StartBattle(); d = g.duel;
                for (int i = 0; i < 1500 && d.phase != Phase.Finish; i++) d.Tick(.1f, 0);
                yield return new WaitForSeconds(2.9f); yield return Shot(key + "Loss"); Check(!d.Won && g.page == Page.Results, "loss " + key);
                Click("HOME");
            }
            foreach (var size in new[] { new Vector2Int(800, 600), new Vector2Int(600, 800), new Vector2Int(1000, 450) })
            {
                Size(size.x, size.y, new Rect(42, 19, size.x - 50, size.y - 32));
                foreach (var page in new[] { Page.Home, Page.Store, Page.Settings, Page.Crew })
                {
                    Show(page); yield return Shot("Safe" + size.x + page);
                }
            }
            Show(Page.Home); g.mission = 0; g.StartBattle();
            while (g.duel.phase == Phase.Intro) yield return null;
            Tap(new Vector2(ui.Center, ui.mid)); yield return new WaitForSeconds(.35f);
            var match = g.duel;
            var start = new Vector2(270, 215);
            g.Press(73, start); g.Drag(73, start + Vector2.right * 20 / ui.shortScale);
            Vector2 saved = Aim(); int health = match.player.health;
            Tap(new Vector2(ui.W - 88, ui.H - 54));
            Size(600, 800, new Rect(42,19,550,768));
            yield return Shot("TabletScope");
            Size(450, 1000, new Rect(0, 24, 450, 930));
            yield return Shot("RotatedPortrait");
            g.Drag(73, new Vector2(109, 426));
            Check(Aim() == saved && g.scoped && match == g.duel && health == match.player.health && match.shots == 1, "held aim across rotation");
            g.Drag(73, new Vector2(109 + 20 / ui.shortScale, 426));
            Check(Mathf.Abs(Aim().x - saved.x - .24f) < .001f, "portrait sensitivity");
            g.Drag(73, new Vector2(109, 426));
            yield return new WaitForSeconds(.48f);
            Tap(new Vector2(292, ui.H - 86));
            Size(1000, 450, new Rect(42, 19, 950, 418));
            yield return new WaitForSeconds(.48f);
            g.Drag(73, start); g.Drag(73, start + Vector2.left * 20 / ui.shortScale);
            Tap(new Vector2(ui.W - 88, ui.H - 54)); g.Release(73, start + Vector2.left * 20 / ui.shortScale);
            yield return Shot("RotatedLandscape");
            Check(match.shots == 3 && match.gun.ammo == match.gun.spec.mag - 3 && g.scoped && Mathf.Abs(Aim().x - saved.x + .24f) < .001f, "three shots, ammo and sensitivity");
            Call("Back"); Call("Back"); float left = match.left;
            Size(450, 800); yield return Shot("RotatedPause");
            Check(match.left == left && g.page == Page.Pause, "pause stays frozen");
            Click("RESUME"); while (match.phase == Phase.Attack) yield return null;
            g.Press(72, new Vector2(300, ui.H - 65));
            Size(900, 450); yield return new WaitForSeconds(.3f);
            Check(match.player.x > .3f && g.duel == match, "held movement across rotation");
            g.Release(72, new Vector2(700, 345));
            while (match.phase == Phase.Hide) yield return null;
            Size(450, 900); yield return Shot("RotatedDefense");
            Check(match.phase == Phase.Defense && match == g.duel, "defense preserved");
            Show(Page.Home); Call("OpenChest"); int cash = g.p.cash, opened = g.p.opened;
            Size(900, 450); yield return new WaitForSeconds(1.56f); Size(450, 900); yield return Shot("RotatedReward");
            Check(g.p.cash == cash && g.p.opened == opened && g.page == Page.Chest, "rotation credits once");
            cam.targetTexture = null; rt.Release(); Object.Destroy(rt); Log("DONE"); EditorApplication.isPlaying = false;
        }
    }
}
