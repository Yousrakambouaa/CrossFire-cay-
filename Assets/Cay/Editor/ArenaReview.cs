using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Cay
{
    public static class ArenaReview
    {
        const string Folder = "Temp/Arena/";
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        [MenuItem("Cay/Arena review")]
        public static void Start()
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Folder + "review.txt", "");
            SessionState.SetBool("ArenaReview", true);
            EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Run()
        {
            if (!SessionState.GetBool("ArenaReview", false)) return;
            SessionState.SetBool("ArenaReview", false);
            var g = Object.FindFirstObjectByType<CayGame>();
            g.StartCoroutine(Review(g));
        }
        static void Log(string s) => File.AppendAllText(Folder + "review.txt", s + "\n");
        static void Verify(bool ok, string label)
        {
            Log((ok ? "PASS " : "FAIL ") + label);
            if (!ok) Debug.LogError(label);
        }
        static IEnumerator Review(CayGame g)
        {
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(.8f);
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new Profile()), g.p); g.p.sandbox = true;
            var cam = Camera.main;
            RenderTexture rt = null;
            void Size(int w, int h)
            {
                if (rt) { cam.targetTexture = null; rt.Release(); Object.Destroy(rt); }
                rt = new RenderTexture(w, h, 24); cam.targetTexture = rt; cam.rect = new Rect(0, 0, 1, 1);
            }
            void Save(string id)
            {
                var prior = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                Verify(!tex.GetRawTextureData<Color32>().ToArray().Any(c => c.r > 247 && c.b > 247 && c.g < 6), "shader " + id);
                File.WriteAllBytes(Folder + id + ".png", tex.EncodeToPNG()); Object.Destroy(tex); RenderTexture.active = prior;
            }
            IEnumerator View(string id, Vector3 from, Vector3 to, float fov = 42)
            {
                cam.transform.position = from; cam.transform.LookAt(to); cam.fieldOfView = fov;
                yield return null; yield return null; Save(id);
            }
            var resolve = typeof(Duel).GetMethod("Resolve", Private);
            void HitAt(bool near, float x, float y) => resolve.Invoke(g.duel, new object[] { near, new Vector2(x, y), 34 });
            void HitBlock(Barrier c) => HitAt(c.home, c.x, c.bottom + c.height * .5f);
            Size(400, 800);
            for (int stage = 0; stage < 3; stage++)
            {
                Random.InitState(710 + stage); g.enabled = true; g.mission = stage; g.StartBattle();
                while (g.duel.phase == Phase.Intro) yield return null;
                var d = g.duel;
                yield return new WaitForSeconds(.18f); Save("Normal" + stage);
                if (stage == 0)
                {
                    g.Press(2, new Vector2(190, 425)); g.Release(2, new Vector2(190, 425)); g.Press(1, new Vector2(190, 425)); g.Drag(1, new Vector2(593, 470));
                    yield return new WaitForSeconds(.6f); Save("RightScope");
                    g.Drag(1, new Vector2(-148, 470)); yield return new WaitForSeconds(.15f); Save("LeftScope");
                    g.Release(1, new Vector2(-148, 470));
                }
                var island = (Island)typeof(CayGame).GetField("island", Private).GetValue(g);
                g.enabled = false;
                var ui = Object.FindFirstObjectByType<Canvas>(); ui.enabled = false;
                Size(720, 360);
                if (stage == 0)
                {
                    yield return View("Backshore", new Vector3(0, 3, 5), new Vector3(0, 1, -2), 54);
                    yield return View("Arena", new Vector3(0, 19, -5), new Vector3(0, 0, 13), 55);
                    yield return View("Far", new Vector3(0, 3, 13), new Vector3(0, 1, 21), 52);
                    foreach (int side in new[] { -1, 1 })
                    {
                        yield return View("Coast" + side, new Vector3(0, 7, 10), new Vector3(side * 7, 0, 11), 63);
                        yield return View("Scope" + side, new Vector3(side * 4.45f, .95f, 13.65f), new Vector3(side * 4.45f, .95f, 21), 44);
                    }
                    foreach (var b in d.props.Where(x => x.kind == Prop.Barrel))
                    {
                        var pos = new Vector3(b.x, .6f, b.home ? .88f : 20.34f);
                        yield return View("Barrel" + b.home, pos + new Vector3(0, .35f, -2), pos);
                        yield return View("Reverse" + b.home, pos + new Vector3(0, .35f, 2), pos);
                    }
                    foreach (float x in new[] { -5.5f, 5.5f })
                    {
                        yield return View("Limit" + (int)x, new Vector3(x, .13f, 13.65f), new Vector3(x, .13f, 21), 44);
                    }
                    var wall = d.props.First(x => !x.home && x.Contains(new Vector2(-2.095f, .61f)));
                    var center = new Vector3(-1.425f, .63f, 20.34f);
                    var originals = island.root.Cast<Transform>().Where(t => t.name.StartsWith("Intact")).Select(t => t.GetComponentInChildren<MeshRenderer>()).ToArray();
                    var paint = originals[0].sharedMaterial;
                    var texture = paint.mainTexture;
                    var tint = paint.color;
                    yield return View("Intact", center + new Vector3(0, .25f, -2), center);
                    HitBlock(wall);
                    for (int i = 0; i < 30; i++) { island.Tick(); yield return null; }
                    Verify(originals.All(r => r && r.sharedMaterial == paint) && originals.Count(r => r.HasPropertyBlock()) == 1 && paint.mainTexture == texture && paint.color == tint, "untouched concrete renderers and paint");
                    Verify(d.props.All(x => x.hp == (x == wall ? x.max - 34 : x.max)), "isolated shot");
                    yield return View("Front", center + new Vector3(0, .25f, -2), center);
                    yield return View("Rear", center + new Vector3(0, .25f, 2), center);
                    yield return View("End", center + new Vector3(-1.09f, .04f, -.35f), center + Vector3.left * .85f);
                    HitBlock(wall);
                    Verify(!wall.Contains(new Vector2(wall.x, .61f)) && d.props.Any(x => !x.home && x.Contains(new Vector2(-1.425f, .61f))), "gap and neighboring cover");
                    HitAt(true, .755f, .61f);
                    yield return View("Pier", new Vector3(-6, 1.35f, 10), new Vector3(-10, 1, 5));
                    yield return View("Beach", new Vector3(0, 1.1f, 21.8f), new Vector3(0, 1.1f, 30), 61);
                }
                yield return View("Layout" + stage, new Vector3(0, 2.5f, 14), new Vector3(0, .75f, 20.4f));
                if (stage > 0)
                {
                    var target = d.props.First(x => x.home && x.kind == Prop.Wall && x.Top > 1);
                    HitBlock(target);
                }
                var crates = d.props.Where(x => x.kind == Prop.Crate).OrderByDescending(x => x.bottom).ToList();
                var visible = island.root.Cast<Transform>().Where(t => t.name.StartsWith("Wooden supply crate")).ToArray();
                Verify(visible.Length == crates.Count, "all visible crates mapped " + stage);
                foreach (var c in crates)
                {
                    var t = visible.Single(x => x && Mathf.Abs(x.position.x - c.x) < .001f && Mathf.Abs(x.position.y - c.bottom) < .001f && (x.position.z < 10) == c.home);
                    int total = crates.Sum(x => x.hp);
                    HitBlock(c);
                    Verify(c.hp == c.max - 34 && crates.Sum(x => x.hp) == total - 34 && t.GetComponentInChildren<MeshRenderer>().HasPropertyBlock() && t.GetComponentsInChildren<MeshRenderer>().Length > 1, "localized crate " + stage + " " + c.home + " " + c.x);
                    for (int frame = 0; frame < 4; frame++) { island.Tick(); yield return null; }
                    HitBlock(c);
                    if (c.flank && c.bottom > 0 && !c.home && c.x > 0 && stage == 0)
                        yield return View("StackHit", new Vector3(4.66f, 1.12f, 17.15f), new Vector3(4.66f, .96f, 20.34f));
                    HitBlock(c);
                    Verify(c.hp == 0 && !t.gameObject.activeSelf && !c.Contains(new Vector2(c.x, c.bottom + .1f)), "crate removed " + stage + " " + c.home + " " + c.x);
                    for (int frame = 0; frame < 6; frame++) { island.Tick(); yield return null; }
                    if (c.flank && c.bottom == 0 && !c.home && c.x > 0 && stage == 0)
                        yield return View("StackGone", new Vector3(4.66f, 1.12f, 17.15f), new Vector3(4.66f, .96f, 20.34f));
                }
                Verify(!island.root.Cast<Transform>().Any(t => t.gameObject.activeSelf && t.name.StartsWith("Wooden supply crate")), "no surviving crate visuals " + stage);
                ui.enabled = true; Size(400, 800); g.enabled = true;
                while (d.phase == Phase.Attack && d.left > 0)
                {
                    d.Shoot(new Vector2(d.enemy.x, d.enemy.Head));
                    if (d.phase == Phase.Flight) { while (d.phase == Phase.Flight) yield return null; break; }
                    yield return new WaitForSeconds(.43f);
                }
                Verify(d.Won, "victory " + stage);
                if (d.Won)
                {
                    foreach (var elapsed in new[] { .61f, 1.02f, 1.62f })
                    {
                        while (d.left > Duel.VictorySeconds - elapsed) yield return null;
                        Save("Orbit" + stage + "-" + Mathf.RoundToInt(elapsed * 100));
                    }
                    Verify(d.props.Any(b => b.home && b.kind == Prop.Wall && b.hp > 0 && b.hp < b.max), "damage persists through orbit " + stage);
                    yield return new WaitForSeconds(d.left + .1f);
                }
            }
            // Check that losing a lower crate moves its surviving mate and its collision together.
            g.mission = 0; g.StartBattle();
            while (g.duel.phase == Phase.Intro) yield return null;
            var lower = g.duel.props.Single(x => !x.home && x.flank && x.x < 0 && x.bottom == 0);
            var upper = g.duel.props.Single(x => !x.home && x.flank && x.x < 0 && x.bottom > 0);
            for (int i = 0; i < 3; i++)
            {
                Verify(g.duel.Shoot(new Vector2(lower.x, .5f)), "flank shot " + i);
                yield return new WaitForSeconds(.48f);
            }
            Verify(upper.hp == upper.max && upper.bottom == 0 && upper.Contains(new Vector2(upper.x, .3f)) && !upper.Contains(new Vector2(upper.x, 1.3f)), "top crate lands intact with new collision");
            cam.targetTexture = null; rt.Release(); Object.Destroy(rt);
            Log("DONE"); EditorApplication.isPlaying = false;
        }
    }
}
