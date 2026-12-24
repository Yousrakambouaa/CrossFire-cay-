using System;
using System.IO;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Cay
{
    public static class CombatReview
    {
        const string Dir = "Temp/Combat/";
        const string Key = "CayCombatReview";
        [MenuItem("Cay/Combat review")]
        static void Start()
        {
            Directory.CreateDirectory(Dir); File.WriteAllText(Dir + "test.txt", "Starting\n");
            SessionState.SetBool(Key, true); EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Load()
        {
            if (!SessionState.GetBool(Key, false)) return;
            SessionState.EraseBool(Key);
            var game = Object.FindFirstObjectByType<CayGame>(); game.StartCoroutine(Guard(Run(game)));
        }
        static IEnumerator Guard(IEnumerator routine)
        {
            try { while (routine.MoveNext()) yield return routine.Current; }
            finally { Time.captureFramerate = 0; EditorApplication.isPlaying = false; }
        }
        static void Log(string s) => File.AppendAllText(Dir + "test.txt", s + "\n");
        static void Check(bool ok, string label)
        {
            Log((ok ? "PASS " : "FAIL ") + label); if (!ok) throw new Exception(label);
        }
        static void Rules(CayBook b)
        {
            Duel Begin(int rifle = 0)
            {
                var d = new Duel(b, new Profile { sandbox = true, rifle = rifle }, 0, 34); d.Tick(2.11f, 0); return d;
            }
            int Blast(float offset, bool obstruct)
            {
                var d = Begin(); var barrel = d.props.First(x => !x.home && x.kind == Prop.Barrel);
                d.enemy.x = barrel.x + offset;
                foreach (var prop in d.props) if (prop != barrel) prop.hp = 0;
                if (obstruct) d.props.Add(new Barrier(Prop.Wall, false, barrel.x + offset * .5f, .9f, 1, 60));
                d.Shoot(new Vector2(barrel.x, .6f)); return d.enemy.max - d.enemy.health;
            }
            int near = Blast(0, false), far = Blast(1.55f, false), blocked = Blast(1.55f, true), outside = Blast(3, false);
            Check(near > far && far > blocked && outside == 0, $"blast near {near}, far {far}, shielded {blocked}, outside {outside}");
            for (int i = 0; i < 3; i++)
            {
                var d = Begin(i); d.Shoot(new Vector2(0, .95f));
                Check(d.enemy.max - d.enemy.health == b.items[i].power && Mathf.Abs(d.gun.cool - 1 / b.items[i].rate) < .001f, b.items[i].title + " damage and cadence");
                d.Tick(.7f, 0); int hp = d.enemy.health; d.Shoot(new Vector2(5, 2.4f)); Check(hp == d.enemy.health, "clean miss");
            }
            var protectedPlayer = new Profile { vest = true, helmet = true, sandbox = true };
            protectedPlayer.bags[3].count[0] = protectedPlayer.bags[4].count[0] = 1;
            var armored = new Duel(b, protectedPlayer, 0, 123).player;
            Check(armored.Hurt(30, Hit.Body) < 30 && armored.Hurt(30, Hit.Head) < 60, "equipped protection");
            // Compare identical open-lane shots, changing only input after commitment.
            int Defense(bool dodge)
            {
                var d = Begin(); d.left = .001f; d.Tick(.01f, 0); d.left = .001f; d.Tick(.01f, 0);
                while (!d.Locked) d.Tick(1f / 60, 0);
                var aim = d.mark;
                while (d.Locked) d.Tick(1f / 60, dodge ? 1 : 0);
                Check(d.ShotPoint == aim, "no late correction");
                return d.player.max - d.player.health;
            }
            Check(Defense(false) > 0 && Defense(true) == 0, "open lane timing avoids damage");
            foreach (int direction in new[] { -1, 1 })
            {
                var d = Begin(); d.left = .01f; d.Tick(.02f, 0);
                for (int i = 0; i < 72; i++) d.Tick(1f / 30, direction);
                var point = new Vector2(d.player.x, .8f);
                var crate = d.Trace(true, point, out _);
                Check(crate != null && crate.flank, "defense stack " + direction);
                int hp = d.player.health;
                for (int i = 0; i < 6 && crate.hp > 0; i++)
                {
                    d.mark = point; d.shotIn = .01f; d.Tick(.02f, 0); d.Tick(.45f, 0);
                }
                Check(d.player.health == hp && crate.hp == 0, "enemy fire removed cover before damaging player");
                d.mark = point; d.shotIn = .01f; d.Tick(.02f, 0);
                Check(d.player.health < hp, "incoming damage through opening");
            }
            bool left = false, right = false;
            for (int seed = 0; seed < 80 && !(left && right); seed++)
            {
                var d = new Duel(b, new Profile { sandbox = true }, 1, seed); d.Tick(2.11f, 0);
                for (int i = 0; i < 205; i++) { d.Tick(1f / 30, 0); if (d.enemy.crouch) { left |= d.enemy.x < -4; right |= d.enemy.x > 4; } }
            }
            Check(left && right, "AI independently reached and crouched at both flanks");
        }
        static IEnumerator Run(CayGame g)
        {
            Application.runInBackground = true; Time.captureFramerate = 30;
            yield return null;
            g.p.sandbox = true; g.p.sticky = true; Rules(g.book);
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var cam = Camera.main; var rt = new RenderTexture(900, 450, 24); cam.targetTexture = rt;
            var tex = new Texture2D(900, 450, TextureFormat.RGB24, false);
            void Capture(string name)
            {
                var old = RenderTexture.active; RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 900, 450), 0, 0); tex.Apply();
                File.WriteAllBytes(Dir + name + ".png", tex.EncodeToPNG()); RenderTexture.active = old;
            }
            yield return null;
            var ui = (InkUI)typeof(CayGame).GetField("u", flags).GetValue(g);
            for (int a = 0; a < 4; a++)
            {
                int sign = a % 2 == 0 ? -1 : 1;
                g.p.actor = a; g.p.rifle = a % 3; g.mission = 0; g.StartBattle();
                var island = (Island)typeof(CayGame).GetField("island", flags).GetValue(g);
                var d = g.duel; d.left = .01f; yield return null;
                float x = sign * 4.66f;
                // Hold the opponent behind a known stack for repeatable impact checks.
                d.enemy.x = x;
                typeof(Duel).GetField("destination", flags).SetValue(d, x);
                typeof(Duel).GetField("plan", flags).SetValue(d, 12f);
                typeof(Duel).GetField("duck", flags).SetValue(d, 12f);
                var point = new Vector2(x, .81f);
                typeof(CayGame).GetField("aim", flags).SetValue(g, point);
                g.Press(222, new Vector2(ui.Center, ui.mid)); g.Release(222, new Vector2(ui.Center, ui.mid));
                for (int i = 0; i < 15; i++) yield return null;
                Capture("Cover" + a);
                var stack = d.Trace(false, point, out _);
                Check(stack != null && stack.flank && stack.bottom == 0, "enemy behind stack " + a);
                while (stack.hp > 0)
                {
                    if (!d.Shoot(point)) throw new Exception("shot unavailable");
                    while (d.gun.cool > 0) yield return null;
                }
                if (a == 1) Check(d.Trace(false, point, out _) != null, "falling crate intercepts rapid follow-up");
                for (int wait = 0; wait < 12 && d.props.Any(b => b.flank && b.fallSpeed > 0); wait++) yield return null;
                Check(d.enemy.health == d.enemy.max && d.Trace(false, point, out _) == null && d.Trace(false, new Vector2(x, .3f), out _) != null, "gap and settled crate " + a);
                for (int frame = 0; frame < 5; frame++) yield return null;
                Capture("Gap" + a); d.Shoot(point);
                Check(d.enemy.health < d.enemy.max, "exposed torso " + a);
                for (int i = 0; i < 5; i++) yield return null;
                Capture("Hit" + a);
                d.left = .01f; yield return null;
                var pad = new Vector2(sign < 0 ? 86 : ui.W - 86, ui.H - 54);
                g.Press(221, pad);
                for (int i = 0; i < 42; i++) yield return null;
                g.Release(221, pad); Capture("Hide" + a);
                Check(sign * d.player.x > 4.5f && d.Trace(true, new Vector2(d.player.x, .8f), out _)?.flank == true, "player behind stack " + a);
                // Exercise incoming fire through the same geometry on both flanks.
                d.left = .01f; yield return null;
                var last = d.mark;
                while (!d.Locked)
                {
                    yield return null;
                    if (Vector2.Distance(last, d.mark) > g.book.combat.fastTrack / 30 + .002f) throw new Exception("tracking speed");
                    last = d.mark;
                }
                yield return null; Capture("Lock" + a);
                var aim = d.mark; int hp = d.player.health;
                float error = Vector3.Angle(-island.rival.rifle.right, new Vector3(aim.x, aim.y, 0) - island.rival.Muzzle);
                Check(error < .15f, "muzzle error " + error + " degrees");
                var reverse = new Vector2(sign < 0 ? ui.W - 86 : 86, ui.H - 54);
                g.Press(221, reverse);
                while (d.Locked) yield return null;
                g.Release(221, reverse);
                Check(d.ShotPoint == aim, "committed shot " + a);
                for (int i = 0; i < 5; i++) yield return null; Capture("After" + a);
                Log("HP " + hp + " to " + d.player.health);
            }
            cam.targetTexture = null; rt.Release(); Object.Destroy(rt); Object.Destroy(tex); Log("DONE");
        }
    }
}
