using UnityEngine;
using UnityEditor;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Object = UnityEngine.Object;
namespace Cay
{
    public static class CayChecks
    {
        const string Path = "Temp/CayChecks.txt";
        static void Log(string msg) => File.AppendAllText(Path, msg + "\n");
        static void Check(bool ok, string name)
        {
            if (!ok) { Log("FAIL " + name); throw new Exception(name); }
        }
        [MenuItem("Cay/Play verification")]
        public static void Start()
        {
            File.WriteAllText(Path, "Starting\n"); SessionState.SetBool("CheckCay", true);
            EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Auto()
        {
            if (!SessionState.GetBool("CheckCay", false)) return;
            SessionState.SetBool("CheckCay", false);
            var g = Object.FindFirstObjectByType<CayGame>();
            g.StartCoroutine(Guard(Play(g)));
        }
        static IEnumerator Guard(IEnumerator run)
        {
            while (true)
            {
                bool advance;
                try { advance = run.MoveNext(); } catch (Exception ex) { Log(ex.ToString()); Debug.LogException(ex); break; }
                if (!advance) break;
                yield return run.Current;
            }
            EditorApplication.isPlaying = false;
        }
        static void Logic(CayBook b)
        {
            var p = new Profile { sandbox = true };
            var f = new Fighter(300);
            Check(f.Hurt(40, f.Zone(new Vector2(1, 1))) == 0 && f.Hurt(40, f.Zone(new Vector2(.3f, 1))) == 17 && f.Hurt(40, f.Zone(new Vector2(0, 1.2f))) == 54 && f.Hurt(40, f.Zone(new Vector2(0, 1.64f))) == 80, "zone damage");
            Check(Duel.Splash(100, 1, 2) == 50 && Duel.Splash(100, 3, 2) == 0, "falloff");
            var mag = new Magazine(b.items[1]);
            for (int i = 0; i < 27; i++) { Check(mag.Fire() && !mag.Fire(), "cadence"); mag.Tick(.3f); }
            Check(mag.reload > 0 && !mag.Fire(), "empty"); mag.Tick(2); Check(mag.ammo == 27, "reload");
            Check(p.Buy(b, 3) && p.Buy(b, 3) && !p.Buy(b, 3) && p.Improve(3, true) && p.bags[3].Rank == 2, "buy merge");
            p.Wear(3); Check(new Duel(b, p, 0, 1).player.headGuard > .32f, "gear");
            Check(p.Open(out _, out _) && !p.Open(out _, out _), "chest");
            string key = "Cay.QA.Test"; PlayerPrefs.SetString(key, JsonUtility.ToJson(p)); PlayerPrefs.Save();
            var restored = Profile.Read(key); PlayerPrefs.DeleteKey(key);
            Check(restored.helmet && restored.opened == 1 && restored.bags[3].Rank == 2 && restored.cash == p.cash, "round trip");
            Log("PASS zones, falloff, cadence, reload, purchase, gear, merge, chest, save round trip");
            int wins = 0, losses = 0;
            for (int i = 0; i < 60; i++)
            {
                var match = new Duel(b, new Profile { sandbox = true }, i % 6, 141 + i);
                for (int n = 0; n < 60 * 150 && match.phase != Phase.Finish; n++)
                {
                    match.Tick(1f / 60, 0);
                    if (i % 12 < 6 && match.phase == Phase.Attack) match.Shoot(new Vector2(match.enemy.x, match.enemy.Head));
                }
                Check(match.phase == Phase.Finish && match.Won == (i % 12 < 6), "battle " + i);
                if (match.Won) wins++; else { Check(match.shots == 0, "no shot"); losses++; }
            }
            Log("PASS " + wins + " victories and " + losses + " zero-shot defeats across all contracts");
            var d = new Duel(b, new Profile(), 0, 19);
            while (d.phase != Phase.Attack) d.Tick(.1f, 0);
            var point = new Vector2(-1.425f, .61f);
            var wall = d.props.First(x => !x.home && x.Contains(point));
            Check(d.props.Count(x => x.kind == Prop.Wall && x.home) == 13 && d.props.Count(x => x.kind == Prop.Wall && !x.home) == 13, "both walls");
            d.Shoot(point); d.Tick(.45f, 0);
            Check(wall.hp > 0 && wall.hp < wall.max && wall.Contains(point), "fracture");
            d.Shoot(point); d.Tick(.45f, 0);
            Check(!d.props.Any(x => !x.home && x.Contains(point)) && wall.hp == 0, "gap");
            var neighbor = point + Vector2.right * wall.width;
            d.enemy.x = neighbor.x;
            d.Shoot(neighbor); d.Tick(.45f, 0);
            Check(d.enemy.health == d.enemy.max, "adjacent cover");
            d.enemy.x = point.x;
            d.Shoot(point); d.Tick(.45f, 0);
            Check(d.enemy.health < d.enemy.max, "through gap");
            Log("PASS both walls, fracture, open gap, adjacent cover and shot through gap");
            d = new Duel(b, new Profile(), 0, 19);
            while (d.phase != Phase.Attack) d.Tick(.1f, 0);
            var foot = new Vector2(-2.095f, .14f);
            var ledge = d.props.First(x => !x.home && x.Contains(new Vector2(-1.76f, .35f)));
            foreach (float x in new[] { foot.x, -1.425f })
                for (int i = 0; i < 2; i++) { Check(d.Shoot(new Vector2(x, foot.y)), "foundation"); d.Tick(.45f, 0); }
            Check(ledge.bottom == 0 && ledge.Contains(foot + Vector2.right * .33f), "settling");
            Log("PASS unsupported course settles and blocks its new location");
            d = new Duel(b, new Profile(), 0, 19);
            while (d.phase != Phase.Attack) d.Tick(.1f, 0);
            var barrel = d.props.First(x => !x.home && x.kind == Prop.Barrel); d.enemy.x = barrel.x + .5f;
            d.Shoot(new Vector2(barrel.x, .6f));
            Check(d.enemy.max - d.enemy.health == Duel.Splash(b.blastDamage, Vector2.Distance(new Vector2(barrel.x, barrel.Z), new Vector2(d.enemy.x, Duel.Distance)), b.blastRadius), "blast once"); Log("PASS cover removal and single barrel event");
            // A fatal barrel shot must defer both the splash and the prop break.
            d = new Duel(b, new Profile(), 0, 19);
            while (d.phase != Phase.Attack) d.Tick(.1f, 0);
            barrel = d.props.First(x => !x.home && x.kind == Prop.Barrel);
            d.enemy.x = barrel.x + .5f;
            d.enemy.health = 1;
            int hits = 0;
            d.impact += (home, pt, hit, amount, block) => { if (hit == Hit.Blast && amount == 1 && block == barrel) hits++; };
            Check(d.Shoot(new Vector2(barrel.x, .6f)) && d.phase == Phase.Flight, "fatal barrel launch");
            d.Tick(Duel.FlightSeconds - .01f, 0);
            Check(hits == 0 && barrel.hp == 1 && !d.Won && !d.Shoot(Vector2.zero), "deferred splash");
            d.Tick(.02f, 0);
            d.Tick(.5f, 0);
            Check(hits == 1 && d.Won && barrel.hp == 0 && d.phase == Phase.Finish, "fatal barrel once");
            Log("PASS lethal barrel flight, contact and single splash");
        }
        static IEnumerator Play(CayGame g)
        {
            Application.runInBackground = true;
            var cam = Camera.main;
            Log("Play " + EditorUserBuildSettings.activeBuildTarget);
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new Profile()), g.p); g.p.sandbox = true; g.mission = 0;
            var rt = new RenderTexture(450, 900, 24); cam.targetTexture = rt;
            WaitForSecondsRealtime Wait(float t) => new WaitForSecondsRealtime(t);
            void Shot(string name)
            {
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply(); File.WriteAllBytes("Temp/" + name + ".png", tex.EncodeToPNG());
                RenderTexture.active = prev; Object.Destroy(tex); Log(name + " " + g.page);
            }
            void Tap(float x, float y) { g.Press(123, new Vector2(x, y)); g.Release(123, new Vector2(x, y)); }
            yield return Wait(.68f); Shot("Home");
            var touch = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Touchscreen>();
            var contact = new UnityEngine.InputSystem.LowLevel.TouchState
            {
                touchId = 813,
                phase = UnityEngine.InputSystem.TouchPhase.Began,
                position = new Vector2(82, 377)
            };
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(touch, contact);
            contact.phase = UnityEngine.InputSystem.TouchPhase.Ended;
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(touch, contact);
            for (int i = 0; i < 12 && g.page == Page.Home; i++) yield return null;
            yield return Wait(.56f);
            UnityEngine.InputSystem.InputSystem.RemoveDevice(touch);
            Check(g.page == Page.Crew, "same-frame tap");
            Log("PASS same-frame input system tap");
            Shot("Crew");
            Tap(326, 557); yield return Wait(.45f); Shot("Viper");
            Tap(355, 38); Tap(312, 622); yield return Wait(.4f); Shot("Contracts");
            Tap(355, 38); Tap(356, 38); yield return Wait(.4f); Shot("Settings"); Tap(355, 38);
            Tap(105, 763); yield return Wait(.45f); Shot("Store");
            Tap(200, 644); Tap(200, 654); Check(g.p.cash == 135 && g.p.bags[0].Pair == 0, "purchase");
            Tap(200, 721); Tap(200, 754); Check(g.p.bags[0].Rank == 2, "merge UI");
            yield return Wait(.4f); Shot("Armory");
            Tap(355, 38); Tap(73, 523); yield return Wait(.39f); Shot("Chest"); Tap(200, 727); yield return Wait(.43f); Shot("Prize");
            int money = g.p.cash; Tap(200, 729); Check(g.p.opened == 1 && g.p.cash == money && g.page == Page.Home, "skip + continue");
            Tap(200, 695); yield return Wait(.87f); Shot("Intro");
            Check(g.page == Page.Match, "play");
            for (int k = 0; k < 50 && g.duel.phase == Phase.Intro; k++) yield return Wait(.1f);
            Shot("Ready"); Tap(140, 418); yield return Wait(.26f); Shot("Scope");
            g.Press(1, new Vector2(120, 510));
            g.Drag(1, new Vector2(34, 555));
            yield return Wait(.1f); Shot("Wall");
            for (int i = 0; i < 3; i++)
            {
                Tap(295, 713); yield return Wait(.12f); Shot(i == 0 ? "Crack" : i == 1 ? "Rubble" : "Impacts"); yield return Wait(.34f); if (i == 0) Shot("Fracture");
            }
            Log("Shots " + g.duel.shots + " health " + g.duel.enemy.health);
            Check(g.duel.shots == 3 && g.scoped, "continuous fire");
            g.Drag(1, new Vector2(259, 555)); yield return Wait(.1f);
            for (int i = 0; i < 3; i++)
            {
                Tap(295, 713); yield return Wait(.12f); Shot("Wood" + i); yield return Wait(.34f); Shot("Boards" + i);
            }
            Check(g.duel.shots == 6 && g.scoped, "continuous wood fire");
            Check(g.duel.props.First(x => !x.home && x.kind == Prop.Crate).hp == 0, "wood collapse");
            g.Drag(1, new Vector2(-84, 555)); yield return Wait(.12f);
            Tap(295, 713); yield return Wait(.13f); Shot("Barrel");
            Check(g.duel.shots == 7 && g.scoped && g.duel.gun.reload == 0, "seven shots");
            yield return Wait(.42f); Shot("Smoke");
            g.Release(1, new Vector2(-84, 555));
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials)
                    Check(m && m.shader && m.shader.isSupported && !m.shader.name.Contains("ErrorShader"), "material " + r.name);
            Log("PASS seven consecutive scoped shots, crate collapse, barrel and active renderer materials");
            for (int k = 0; k < 80 && g.duel.phase == Phase.Attack; k++) yield return Wait(.1f);
            yield return Wait(.55f); Shot("Hide");
            g.Press(55, new Vector2(287, 714)); yield return Wait(.46f); g.Release(55, new Vector2(287, 714));
            Check(g.duel.player.x > .5f && g.duel.claimed > 0, "slide and collect");
            for (int k = 0; k < 50 && g.duel.phase != Phase.Defense; k++) yield return Wait(.1f);
            yield return Wait(.66f); Shot("Defense");
            double start = Time.realtimeSinceStartupAsDouble;
            int frames = 0;
            while (Time.realtimeSinceStartupAsDouble - start < 2)
            {
                yield return null;
                frames++;
            }
            Log($"Editor defense, 450x900 render texture, {frames} frames over {Time.realtimeSinceStartupAsDouble - start:F3} seconds");
            Tap(200, 42); yield return Wait(.35f); Shot("Pause"); Tap(200, 395); Check(g.page == Page.Match, "resume");
            g.p.helmet = g.p.vest = true; g.StartBattle(); yield return Wait(2.4f); Shot("Gear");
            for (int i = 0; i < 12 && g.duel.phase != Phase.Finish; i++) { g.duel.Shoot(new Vector2(g.duel.enemy.x, g.duel.enemy.Head)); yield return Wait(.45f); }
            yield return Wait(Duel.VictorySeconds + .6f); Shot("Won");
            Check(g.page == Page.Results && g.duel.Won, "result");
            Tap(200, 676); yield return Wait(1.8f); Shot("Reward"); Tap(200, 729);
            g.StartBattle();
            for (int i = 0; i < 1200 && g.duel.phase != Phase.Finish; i++) g.duel.Tick(.1f, 0);
            Check(g.duel.phase == Phase.Finish && !g.duel.Won, "defeat");
            yield return Wait(2.85f); Shot("Defeat"); Tap(200, 676);
            Check(g.page == Page.Match && g.duel.player.health == g.duel.player.max, "retry");
            Tap(200, 42); Tap(200, 543); Check(g.page == Page.Home, "leave");
            Log("PASS Play Mode"); Logic(g.book);
            foreach (int h in new[] { 800, 1000 })
            {
                cam.targetTexture = null; rt.Release(); Object.Destroy(rt);
                rt = new RenderTexture(450, h, 24); cam.targetTexture = rt;
                yield return Wait(.47f); Shot("Home" + h);
            }
            var group = new GameObject("Fit checks"); var cast = new Performer[4];
            Object.FindFirstObjectByType<Canvas>().enabled = false;
            cam.targetTexture = null; rt.Release(); Object.Destroy(rt);
            rt = new RenderTexture(1200, 600, 24); cam.targetTexture = rt; cam.rect = new Rect(0, 0, 1, 1);
            cam.transform.position = new Vector3(0, 1.03f, -3.65f); cam.transform.rotation = Quaternion.identity; cam.fieldOfView = 32;
            g.enabled = false;
            for (int i = 0; i < 4; i++)
            {
                var model = cast[i] = new Performer(g.book, group.transform, i, i % 3, true, true);
                model.root.position = new Vector3((i - 1.5f) * 1.03f, 0, 0); model.root.rotation = Quaternion.Euler(0, 161, 0);
            }
            foreach (string name in new[] { "Rifle Aiming Idle", "Idle Crouching", "Victory Idle", "Reloading", "Strafe Left", "Firing Rifle", "Hit Reaction" })
            {
                foreach (var m in cast) { m.Pose(name, .02f); m.rifle.gameObject.SetActive(name != "Victory Idle"); }
                for (int k = 0; k < 12; k++) yield return null;
                Shot(name);
            }
            foreach (var actor in cast) actor.root.gameObject.SetActive(false);
            int fits = 0;
            for (int actor = 0; actor < 4; actor++)
                for (int rifle = 0; rifle < 3; rifle++)
                    for (int equipment = 0; equipment < 4; equipment++)
                    {
                        var fit = new Performer(g.book, group.transform, actor, rifle, (equipment & 1) > 0, (equipment & 2) > 0);
                        foreach (string pose in new[] { "Rifle Aiming Idle", "Idle Crouching", "Firing Rifle", "Strafe Right", "Reloading", "Victory Idle" })
                        {
                            fit.Pose(pose, 0);
                            fit.anim.Update(.15f);
                            fit.Align();
                            Check(fit.anim.isHuman && !float.IsNaN(fit.Muzzle.x) && (fit.Muzzle - fit.root.position).magnitude < 3, "pose " + pose);
                        }
                        Object.Destroy(fit.root.gameObject);
                        fits++;
                        if (fits % 4 == 0) yield return null;
                    }
            Log("PASS " + fits + " cast and loadout combinations, six poses, finite transform checks");
            cam.targetTexture = null; rt.Release(); Object.Destroy(rt); Log("DONE");
        }
    }
}
