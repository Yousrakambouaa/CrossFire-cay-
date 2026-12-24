using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using Object = UnityEngine.Object;

namespace Cay
{
    public static class StrideReview
    {
        const string Key = "CayStride";
        [MenuItem("Cay/Stride review")] static void Start() => Begin("Stride");
        [MenuItem("Cay/Live dodge review")] static void Battle() => Begin("LiveDodge");
        public static void Begin(string name)
        {
            SessionState.SetString(Key, name);
            EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Load()
        {
            string name = SessionState.GetString(Key, "");
            if (name == "") return;
            SessionState.EraseString(Key);
            var game = Object.FindFirstObjectByType<CayGame>();
            game.StartCoroutine(Guard(Review(game, name)));
        }
        static IEnumerator Guard(IEnumerator routine)
        {
            try { while (routine.MoveNext()) yield return routine.Current; }
            finally { Time.captureFramerate = 0; EditorApplication.isPlaying = false; }
        }
        static IEnumerator Live(CayGame g, string dir, System.Action<string> capture, System.Action<string> log)
        {
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var ui = (InkUI)typeof(CayGame).GetField("u", flags).GetValue(g);
            var baked = new Mesh();
            var shots = new Texture2D(720, 400, TextureFormat.RGB24, false);
            var targets = new[] { new RenderTexture(360, 400, 24), new RenderTexture(360, 400, 24) };
            var cameras = new Camera[2];
            foreach (var j in new[] { 0, 1 })
            {
                var cam = cameras[j] = new GameObject("Stride inspection").AddComponent<Camera>();
                cam.cullingMask = 1 << 30; cam.targetTexture = targets[j]; cam.orthographic = true; cam.orthographicSize = 1.04f;
                cam.nearClipPlane = .01f; cam.farClipPlane = 2.45f; cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(.32f, .43f, .52f);
            }
            var points = new System.Collections.Generic.List<Vector3>();
            for (int actor = 0; actor < 4; actor++) for (int rifle = 0; rifle < 3; rifle++)
                {
                    foreach (var cam in cameras) cam.transform.SetParent(null);
                    string id = $"A{actor}R{rifle}";
                    g.p.actor = actor; g.p.rifle = rifle; g.mission = 0; g.StartBattle();
                    var island = (Island)typeof(CayGame).GetField("island", flags).GetValue(g);
                    island.rival.root.gameObject.SetActive(false); Object.Destroy(island.rival.root.gameObject);
                    island.rival = new Performer(g.book, island.root, actor, rifle, false, false);
                    var fighters = new[] { island.scout, island.rival };
                    var skins = fighters.Select(f => f.root.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(r => r.bones.Length).First()).ToArray();
                    for (int j = 0; j < 2; j++)
                    {
                        foreach (var part in fighters[j].root.GetComponentsInChildren<Renderer>(true)) part.gameObject.layer = 30;
                        var lens = cameras[j].transform;
                        lens.SetParent(fighters[j].root, false);
                        lens.localRotation = Quaternion.Euler(0, rifle == 0 ? 165 : rifle == 1 ? 218 : 112, 0);
                        lens.localPosition = (Vector3.up * .91f - lens.localRotation * Vector3.forward * 1.12f) / fighters[j].root.lossyScale.x;
                    }
                    var d = g.duel;
                    var right = new Vector2(ui.W - 86, ui.H - 54);
                    var left = new Vector2(86, ui.H - 54);
                    float floor = 1, above = -1, grip = 0, slip = 0;
                    var previousRoot = new Vector3[2];
                    var initial = new Vector3[4]; var last = new Vector3[4]; var contacts = new float[4];
                    for (int i = 0; i < 149; i++)
                    {
                        if (i < 56)
                        {
                            float v = i < 5 ? 0 : i < 10 ? 1.3f : i < 16 ? 3 : i < 22 ? -3 : i < 26 ? -1.3f : i < 36 ? 0 : i < 42 ? -4 : i < 48 ? 4 : 0;
                            d.enemy.speed = v; d.player.speed = v; d.player.x += v / 30; d.enemy.x += v / 30;
                            d.enemy.crouch = d.player.crouch = i >= 23 && i < 48;
                        }
                        if (i == 56) d.left = .01f;
                        if (i == 64) d.left = .01f;
                        if (i == 76) { d.left = .19f; g.Press(715, right); }
                        if (i == 89) { g.Release(715, right); g.Press(715, left); }
                        if (i == 104) { g.Release(715, left); g.Press(715, right); }
                        if (i == 109) { g.Release(715, right); g.Press(715, left); }
                        if (i == 113) g.Release(715, left);
                        if (i == 119) { g.Press(715, new Vector2(ui.Center, ui.mid)); g.Drag(715, new Vector2(ui.Center + 90, ui.mid)); }
                        if (i == 123) g.Drag(715, new Vector2(ui.Center + 42, ui.mid));
                        if (i == 127) g.Release(715, new Vector2(ui.Center + 42, ui.mid));
                        if (i == 131) d.left = .01f;
                        bool snap = i == 13 || i == 22 || i == 9 || i == 18 || i == 29 || i == 34 || i == 39 || i == 45 || i == 51 || i == 59 || i == 69 || i == 82 || i == 91 || i == 105 || i == 110 || i == 121 || i == 135 || i == 144 || actor == 0 && rifle == 0;
                        foreach (var cam in cameras) cam.enabled = snap;
                        yield return null;
                        if (snap)
                        {
                            var prev = RenderTexture.active;
                            for (int j = 0; j < 2; j++)
                            {
                                RenderTexture.active = targets[j]; shots.ReadPixels(new Rect(0, 0, 360, 400), 360 * j, 0);
                            }
                            shots.Apply(); RenderTexture.active = prev;
                            File.WriteAllBytes(dir + id + "Pair" + i + ".jpg", shots.EncodeToJPG(94));
                        }
                        if (i == 85 && (d.phase != Phase.Defense || d.player.speed < 5)) throw new System.Exception("Hold lost " + d.phase + " " + d.player.speed);
                        if (i == 93 && d.player.speed > -5) throw new System.Exception("Reverse failed");
                        if (i == 126 && d.player.speed > -5) throw new System.Exception("Swipe failed");
                        if (i == 117 && d.player.speed != 0) throw new System.Exception("Stop failed");
                        if (i == 72 || i == 86 || i == 96 || i == 134 || (actor == 0 && rifle == 0 && i >= 75 && i <= 124)) capture(id + "F" + i);
                        // The coroutine resumes between Update and animation evaluation.
                        // The sampled bones still belong to the previous rendered root.
                        if (i < 2) { for (int j = 0; j < 2; j++) previousRoot[j] = fighters[j].root.position; continue; }
                        for (int j = 0; j < 2; j++)
                        {
                            var f = fighters[j];
                            for (int side = 0; side < 2; side++)
                            {
                                int index = j * 2 + side;
                                var wrist = f.anim.GetBoneTransform(side == 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                                var offset = Quaternion.Inverse(f.rifle.rotation) * (wrist.position - f.rifle.position);
                                var foot = f.anim.GetBoneTransform(side == 0 ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot).position + previousRoot[j] - f.root.position;
                                if (i == 2) { initial[index] = offset; contacts[index] = foot.y; }
                                grip = Mathf.Max(grip, Vector3.Distance(offset, initial[index]));
                                if (i > 2 && Mathf.Abs(last[index].y - contacts[index]) < .0005f && Mathf.Abs(foot.y - contacts[index]) < .0005f)
                                {
                                    float dx = Mathf.Abs(last[index].x - foot.x);
                                    if (dx > .005f && dx > slip) log($"{id} frame {i} leg {index} slip {dx:F4}");
                                    slip = Mathf.Max(slip, dx);
                                }
                                last[index] = foot;
                            }
                            previousRoot[j] = f.root.position;
                            if (i % 3 == 0)
                            {
                                var skin = skins[j];
                                skin.BakeMesh(baked); baked.GetVertices(points);
                                var matrix = skin.transform.localToWorldMatrix;
                                float y = float.PositiveInfinity;
                                foreach (var point in points) y = Mathf.Min(y, matrix.MultiplyPoint3x4(point).y);
                                floor = Mathf.Min(floor, y); above = Mathf.Max(above, y);
                            }
                        }
                    }
                    log($"{id} both roles | sole range {floor:F4} to {above:F4} | planted step {slip:F4} | grip drift {grip:F5} m");
                    if (!float.IsFinite(floor + grip + slip) || floor < -.003f || floor > .005f || grip > .001f || slip > .005f)
                        throw new System.Exception("Check contacts for " + id);
                }
            foreach (var cam in cameras) Object.Destroy(cam.gameObject);
            foreach (var rt in targets) { rt.Release(); Object.Destroy(rt); }
            Object.Destroy(shots); Object.Destroy(baked);
        }
        static IEnumerator Review(CayGame g, string name)
        {
            Application.runInBackground = true;
            Time.captureFramerate = 30;
            string dir = "Temp/" + name + "/";
            Directory.CreateDirectory(dir);
            File.WriteAllText(dir + "log.txt", "Start\n");
            void Log(string text) => File.AppendAllText(dir + "log.txt", text + "\n");
            yield return null;
            g.p.sandbox = true;
            var cam = Camera.main;
            var tex = new Texture2D(1120, 440, TextureFormat.RGB24, false);
            var rt = new RenderTexture(tex.width, tex.height, 24);
            cam.targetTexture = rt;
            void Capture(string file)
            {
                var prev = RenderTexture.active; RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                File.WriteAllBytes(dir + file + ".png", tex.EncodeToPNG()); RenderTexture.active = prev;
            }
            if (name.StartsWith("Live"))
            {
                yield return null; var live = Live(g, dir, Capture, Log); while (live.MoveNext()) yield return live.Current;
                cam.targetTexture = null; rt.Release(); Object.Destroy(rt); Object.Destroy(tex); Log("DONE");
                yield break;
            }
            g.enabled = false; Object.FindFirstObjectByType<Canvas>().enabled = false;
            cam.orthographic = true; cam.orthographicSize = 1.08f;
            var group = new GameObject("Locomotion");
            var cast = new Performer[4];
            for (int a = 0; a < 4; a++)
            {
                var f = cast[a] = new Performer(g.book, group.transform, a, a % 3, false, false);
                f.root.position = new Vector3((a - 1.5f) * 1.28f, 0, 0);
            }
            Vector3 Local(Performer f, HumanBodyBones h) => Quaternion.Inverse(f.root.rotation) * (f.anim.GetBoneTransform(h).position - f.root.position);
            foreach (string clip in new[] { "Rifle Idle", "Stand To Crouch", "Idle Crouching", "Crouch Walk Strafe Left", "Crouch Walk Strafe Right", "Crouch To Standing With Rifle", "Strafe Left", "Strafe Right", "Run Left", "Run Right", "Rifle Aiming Idle", "Firing Rifle", "Reloading", "Hit Reaction", "Walking", "Rifle Run", "Victory Idle", "Death" })
            {
                bool armed = clip != "Victory Idle" && clip != "Death";
                foreach (var f in cast) { f.Pose(clip, .08f); f.rifle.gameObject.SetActive(armed); }
                bool lateral = clip.Contains("Strafe") || clip.StartsWith("Run ");
                float velocity = lateral ? (clip.EndsWith("Right") ? 1 : -1) * (clip.StartsWith("Strafe") ? 1.2f : 4.9f) : 0;
                for (int frame = 0; frame < 31; frame++)
                {
                    bool side = frame >= 20;
                    foreach (var f in cast) f.root.rotation = Quaternion.Euler(0, side ? 96 : 166, 0);
                    group.transform.position += Vector3.left * velocity / 30;
                    cam.transform.SetPositionAndRotation(group.transform.position + new Vector3(0, .99f, -4), Quaternion.identity);
                    yield return null;
                    if (frame == 5 || frame == 13 || frame == 24)
                    {
                        string id = clip.Replace(" ", "") + frame;
                        Capture(id);
                        var f = cast[0];
                        Log(id + " hip " + Local(f, HumanBodyBones.Hips).ToString("F3") + " head " + Local(f, HumanBodyBones.Head).ToString("F3") + " L " + Local(f, HumanBodyBones.LeftFoot).ToString("F3") + " R " + Local(f, HumanBodyBones.RightFoot).ToString("F3"));
                    }
                }
            }
            group.SetActive(false);
            cam.targetTexture = null; rt.Release(); Object.Destroy(rt); Object.Destroy(tex);
            Log("DONE");
        }
    }
}
