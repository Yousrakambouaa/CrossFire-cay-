using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Cay
{
    // Record the real gameplay camera and HUD. The driver sets aim and shortens waits between turns.
    public static class VfxReview
    {
        const string Key = "Cay.VfxReview", Dir = "Verification/VFX/";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly FieldInfo Aim = typeof(CayGame).GetField("aim", Private);
        static readonly FieldInfo Ui = typeof(CayGame).GetField("u", Private);
        static void Log(string line) => File.AppendAllText(Dir + "Review.txt", line + Environment.NewLine);

        [MenuItem("Cay/Record VFX review")]
        public static void Start()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !Object.FindFirstObjectByType<CayGame>()) return;
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Dir + "Review.txt", "Unity Editor " + Application.unityVersion + " / " +
                SystemInfo.graphicsDeviceName + " / " + SystemInfo.graphicsDeviceType + Environment.NewLine);
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Loaded()
        {
            if (!SessionState.GetBool(Key, false)) return;
            SessionState.EraseBool(Key);
            var g = Object.FindFirstObjectByType<CayGame>();
            g.StartCoroutine(Run(g));
        }

        static IEnumerator Run(CayGame g)
        {
            bool background = Application.runInBackground;
            int target = Application.targetFrameRate;
            var cam = Camera.main;
            var old = cam.targetTexture;
            RenderTexture rt = null;
            Texture2D frame = null;
            try
            {
                Application.runInBackground = true;
                yield return null;
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new Profile()), g.p);
                g.p.sandbox = g.p.sticky = g.p.vest = true;
                g.p.bags[4].count[0] = 1;
                g.p.music = 0;
                g.mission = 0;
                var ui = (InkUI)Ui.GetValue(g);
                foreach (bool wide in new[] { true, false })
                {
                    string label = wide ? "Landscape" : "Portrait";
                    int w = wide ? 768 : 432, h = wide ? 432 : 768;
                    rt = new RenderTexture(w, h, 24);
                    cam.targetTexture = rt;
                    yield return null;
                    Time.captureFramerate = 30;
                    g.p.high = wide;
                    g.p.rifle = wide ? 0 : 2;
                    g.p.bags[g.p.rifle].count[0] = 1;
                    UnityEngine.Random.InitState(1024);
                    g.StartBattle();
                    var d = g.duel;
                    d.left = .1f;
                    frame = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    var video = new VideoTrackAttributes { width = (uint)w, height = (uint)h,
                        frameRate = new MediaRational(30), includeAlpha = false };
                    int index = 0, impacts = 0, fired = 0, finish = -1;
                    d.fire += local => { fired++; Log($"{label} {index} fire {(local ? "player" : "enemy")} {d.phase}"); };
                    d.impact += (home, point, hit, damage, block) =>
                    {
                        impacts++;
                        Log($"{label} {index} {hit} {block?.kind} {point:F3} damage {damage} guard {(home ? d.player : d.enemy).absorbed}");
                    };
                    void Scope()
                    {
                        var c = new Vector2(ui.Center, ui.mid);
                        g.Press(771, c); g.Release(771, c);
                    }
                    using (var writer = new MediaEncoder(Dir + label + ".mp4", video))
                    {
                        for (; index < 850; index++)
                        {
                            if (index == 20) Scope();
                            if (index < 199)
                            {
                                Vector2 point = index < 20 ? new Vector2(3.1f, .16f) :
                                    index < 76 ? new Vector2(-1.425f, .61f) :
                                    index < 146 ? new Vector2(1.28f, .63f) :
                                    index < 166 ? new Vector2(.46f, .16f) : new Vector2(-2.84f, .58f);
                                Aim.SetValue(g, point);
                                if (index == 15 || index == 37 || index == 57 || index == 85 || index == 105 ||
                                    index == 125 && wide || index == 148 || index == 171)
                                    if (!d.Shoot(point)) throw new Exception("Rejected shot " + index);
                            }
                            if (index == 199 || index == 220 || index == 288) d.left = .005f;
                            if (index == 228 || index == 260)
                            {
                                d.shotIn = .26f;
                                d.mark = index == 228 ? new Vector2(0, .78f) : new Vector2(2.84f, .58f);
                            }
                            if (index == 293) Scope();
                            if (index >= 293 && d.phase == Phase.Attack)
                            {
                                var point = new Vector2(d.enemy.x, d.enemy.Head);
                                Aim.SetValue(g, point);
                                if (index >= 310 && (index - 310) % 20 == 0) d.Shoot(point);
                            }
                            yield return null;
                            if (d.phase == Phase.Finish && finish < 0) finish = index;
                            var previous = RenderTexture.active;
                            RenderTexture.active = rt;
                            frame.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                            RenderTexture.active = previous;
                            frame.Apply();
                            if (!writer.AddFrame(frame)) throw new Exception("Frame " + index);
                            if (index == 16 || index == 39 || index == 62 || index == 87 || index == (wide ? 131 : 111)
                                || index == 151 || index == 154 || index == 174 || index == 181 || index == 237 || index == 239
                                || index == 271 || index == 313 || g.page == Page.Results ||
                                d.phase == Phase.Flight && (d.left > 1.39f || d.left < .06f) || finish >= 0 && (index == finish + 2 || index == finish + 6))
                                File.WriteAllBytes("Temp/" + label + index + ".jpg", frame.EncodeToJPG(90));
                            if (g.page == Page.Results) break;
                        }
                    }
                    Log($"{label} frames {index + 1} shots {fired} impacts {impacts} finish {finish} page {g.page}");
                    if (!d.Won || fired != impacts || g.page != Page.Results) throw new Exception("Incomplete sequence");
                    Object.Destroy(frame);
                    cam.targetTexture = old;
                    rt.Release(); Object.Destroy(rt);
                }
                Time.captureFramerate = 0;
                Application.targetFrameRate = -1;
                rt = new RenderTexture(768, 432, 24); cam.targetTexture = rt;
                foreach (bool high in new[] { true, false })
                {
                    g.p.high = high;
                    g.p.rifle = 1;
                    g.p.bags[1].count[0] = 1;
                    g.StartBattle();
                    var d = g.duel;
                    d.left = .1f;
                    var fx = g.GetComponentInChildren<CombatVfx>();
                    var particles = fx.GetComponentsInChildren<ParticleSystem>(true);
                    var frames = new List<double>(2048);
                    int peakParticles = 0, peakInstances = 0, shots = 0, peakFragments = 0;
                    var island = (Island)typeof(CayGame).GetField("island", Private).GetValue(g);
                    var chips = Array.FindAll(island.root.GetComponentsInChildren<MeshRenderer>(true), r => r.name == "Chip");
                    var layers = fx.GetComponentsInChildren<SpriteRenderer>(true);
                    var roots = Array.FindAll(particles, ps => ps.transform.parent == fx.transform);
                    double dispatch = 0, longestShot = 0;
                    var targets = new[] { new Vector2(1.28f,.6f), new Vector2(-1.425f,.61f), new Vector2(-2.84f,.6f),
                        new Vector2(4.66f,.61f), new Vector2(3.2f,.16f) };
                    while (d.phase == Phase.Intro) yield return null;
                    g.Press(771, ui.screenCenter); g.Release(771, ui.screenCenter);
                    yield return new WaitForSeconds(.55f);
                    using var main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1024);
                    using var render = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Render Thread", 1024);
                    using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 1024);
                    double previous = Time.realtimeSinceStartupAsDouble;
                    while (d.phase == Phase.Attack && shots < 14)
                    {
                        var point = targets[shots < 6 ? shots / 3 : shots == 6 ? 2 : shots < 10 ? 3 : 4];
                        Aim.SetValue(g, point);
                        double before = Time.realtimeSinceStartupAsDouble;
                        if (d.Shoot(point))
                        {
                            double cost = (Time.realtimeSinceStartupAsDouble - before) * 1000;
                            longestShot = Math.Max(longestShot, cost);
                            dispatch += cost;
                            shots++;
                        }
                        yield return null;
                        double now = Time.realtimeSinceStartupAsDouble;
                        frames.Add((now - previous) * 1000);
                        previous = now;
                        int count = 0, active = 0;
                        foreach (var ps in particles) if (ps.gameObject.activeInHierarchy) count += ps.particleCount;
                        foreach (var ps in roots) if (ps.gameObject.activeSelf) active++;
                        foreach (var sr in layers) if (sr.enabled) active++;
                        int fragments = 0;
                        foreach (var chip in chips) if (chip.gameObject.activeSelf) fragments++;
                        peakFragments = Mathf.Max(peakFragments, fragments);
                        peakInstances = Mathf.Max(active, peakInstances);
                        peakParticles = Mathf.Max(count, peakParticles);
                    }
                    frames.Sort();
                    double sum = 0;
                    foreach (double ms in frames) sum += ms;
                    string Average(ProfilerRecorder r, double scale)
                    {
                        if (!r.Valid || r.Count == 0) return "unavailable";
                        double total = 0;
                        for (int i = 0; i < r.Count; i++) total += r.GetSample(i).Value;
                        return (total * scale / r.Count).ToString("F2");
                    }
                    Log($"Editor 768x432 {(high ? "Quality" : "Eco")} VFX only, uncapped, no recording. " +
                        $"{frames.Count} frames, {shots} shots. Mean {sum / frames.Count:F2} ms, " +
                        $"p95 {frames[(frames.Count - 1) * 95 / 100]:F2} ms, max {frames[frames.Count - 1]:F2} ms. " +
                        $"Peak particles {peakParticles}, peak active roots including sprite accents {peakInstances}. " +
                        $"Peak debris meshes {peakFragments}. Shot dispatch mean {dispatch / shots:F3} ms, max {longestShot:F3} ms. " +
                        $"Mean main {Average(main, 1e-6)} ms, render {Average(render, 1e-6)} ms, draw calls {Average(draws, 1)}.");
                }
                Log("DONE");
            }
            finally
            {
                Time.captureFramerate = 0;
                Application.runInBackground = background;
                Application.targetFrameRate = target;
                cam.targetTexture = old;
                if (frame) Object.Destroy(frame);
                if (rt) { rt.Release(); Object.Destroy(rt); }
                EditorApplication.isPlaying = false;
            }
        }
    }
}
