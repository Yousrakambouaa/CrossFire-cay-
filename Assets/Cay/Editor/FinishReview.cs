using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;
using Unity.Collections;
using Object = UnityEngine.Object;

namespace Cay
{
    public static class FinishReview
    {
        const string Key = "CayFinishReview", Dir = "Temp/FinalShot/";
        [MenuItem("Cay/Record finish review")]
        static void Start()
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Dir + "review.txt", "Starting\n");
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Load()
        {
            if (!SessionState.GetBool(Key, false)) return;
            SessionState.EraseBool(Key);
            var g = Object.FindFirstObjectByType<CayGame>();
            g.StartCoroutine(Review(g));
        }
        [MenuItem("Cay/Record defeat review")]
        static void Loss()
        {
            SessionState.SetBool(Key + "Loss", true);
            Start();
        }
        static void Log(string s) => File.AppendAllText(Dir + "review.txt", s + "\n");
        static void Check(bool result, string s) { Log((result ? "PASS " : "FAIL ") + s); if (!result) throw new Exception(s); }
        static IEnumerator Review(CayGame g)
        {
            var cam = Camera.main;
            Time.captureFramerate = 30; Application.runInBackground = true;
            RenderTexture rt = null; Texture2D tex = null;
            MediaEncoder encoder = null;
            bool audio = false;
            try
            {
                yield return null;
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new Profile()), g.p);
                g.p.sandbox = true; g.p.sticky = true; g.p.music = 0;
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var ui = (InkUI)typeof(CayGame).GetField("u", flags).GetValue(g);
                var a = typeof(CayGame).GetField("aim", flags);
                void Tap(Vector2 point) { g.Press(883, point); g.Release(883, point); }
                bool loss = SessionState.GetBool(Key + "Loss", false);
                SessionState.EraseBool(Key + "Loss");
                foreach (bool wide in new[] { true, false })
                {
                    string id = (loss ? "Defeat" : "") + (wide ? "Landscape" : "Portrait");
                    int w = wide ? 1280 : 720, h = wide ? 720 : 1280;
                    rt = new RenderTexture(w, h, 24); cam.targetTexture = rt;
                    tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    yield return null;
                    g.mission = 0; g.p.actor = wide ? 0 : 3;
                    g.p.rifle = loss || wide ? 0 : 2;
                    g.p.bags[g.p.rifle].count[0] = 1;
                    UnityEngine.Random.InitState(2026);
                    g.StartBattle();
                    var d = g.duel; int wins = g.p.wins;
                    if (loss)
                    {
                        d.Tick(2.2f, 0); d.Tick(d.left + .1f, 0); d.Tick(d.left + .1f, 0);
                        d.player.health = 1;
                    }
                    else d.left = .9f;
                    var center = new Vector2(ui.Center, ui.mid);
                    var fire = wide ? new Vector2(ui.W - 88, ui.H - 54) : new Vector2(292, ui.H - 86);
                    var pad = new Vector2(ui.W - 86, ui.H - 54);
                    var wall = d.props.First(b => !b.home && b.kind == Prop.Wall && b.Contains(new Vector2(-1.425f, .61f)));
                    var video = new VideoTrackAttributes { width = (uint)w, height = (uint)h, frameRate = new MediaRational(30), includeAlpha = false };
                    audio = AudioSettings.speakerMode == AudioSpeakerMode.Stereo && AudioRenderer.Start();
                    var track = new AudioTrackAttributes { sampleRate = new MediaRational(AudioSettings.outputSampleRate), channelCount = 2, language = "eng" };
                    string file = Dir + id + ".mp4";
                    encoder = audio ? new MediaEncoder(file, video, track) : new MediaEncoder(file, video);
                    Log(id + " audio " + audio);
                    int launch = -1, end = -1, results = -1, opened = g.p.opened;
                    var actors = (Island)typeof(CayGame).GetField("island", flags).GetValue(g);
                    float cheer = 0;
                    int contacts = 0;
                    d.impact += (home, pt, hit, dealt, block) => { if (!home && d.Won) contacts++; };
                    float peak = 0;
                    for (int frame = 0; frame < 650; frame++)
                    {
                        if (!loss)
                        {
                            if (frame == 32) { Tap(center); a.SetValue(g, new Vector2(-1.425f, .61f)); }
                            if (frame == 53 || frame == 86) Tap(fire);
                            if (frame == 75) Check(wall.hp > 0 && wall.hp < wall.max && d.props.Count(b => b.hp != b.max) == 1, "single fracture");
                            if (frame == 103) { Check(wall.hp == 0, "open gap"); d.left = .01f; }
                            if (frame == 113) g.Press(882, pad);
                            if (frame == 125) g.Release(882, pad);
                            if (frame == 137) d.left = .01f;
                            if (frame == 183) g.Press(882, new Vector2(86, ui.H - 54));
                            if (frame == 196) g.Release(882, new Vector2(86, ui.H - 54));
                            if (frame == 208) d.left = .01f;
                            if (frame == 211) Tap(center);
                            if (frame >= 211 && d.phase == Phase.Attack)
                            {
                                a.SetValue(g, new Vector2(d.enemy.x, d.enemy.Head));
                                if (frame >= 230 && (frame - 230) % 17 == 0) Tap(fire);
                            }
                        }
                        if (!loss && results >= 0 && frame == results + 50) Tap(wide ? new Vector2(ui.W - 173, ui.mid + 37) : new Vector2(200, ui.H - 124));
                        yield return null;
                        if (d.phase == Phase.Flight && launch < 0)
                        {
                            launch = frame;
                            Check(!loss && !d.Won && Time.timeScale < .1f && !d.Shoot(Vector2.zero), "launch " + launch);
                        }
                        if (g.page == Page.Match && g.p.wins != wins) throw new Exception("early credit");
                        if (!loss && g.page == Page.Match && d.phase == Phase.Finish)
                        {
                            var state = actors.scout.anim.GetCurrentAnimatorStateInfo(0);
                            if (state.IsName("Victory Idle")) cheer = Mathf.Max(cheer, state.normalizedTime);
                        }
                        if (d.phase == Phase.Finish && end < 0)
                        {
                            end = frame; Log("Impact " + end);
                            if (loss) Check(!d.Won && Time.timeScale == 1, "regular defeat");
                            else Check(contacts == 1 && launch >= 0 && Mathf.Abs(end - launch - 30 * Duel.FlightSeconds) < 2 && d.Won && Time.timeScale < .5f && !d.Shoot(Vector2.zero), "slow motion and shot lockout");
                        }

                        if (g.page == Page.Results && results < 0)
                        {
                            results = frame;
                            Check(Time.timeScale == 1 && g.p.wins == wins + (loss ? 0 : 1) && Mathf.Abs(results - end - 30 * (loss ? Duel.FinishSeconds : Duel.VictorySeconds)) < 2, (loss ? "no reward, " : "one reward, ") + "time restored, finish frames " + (results - end));
                        }
                        var old = RenderTexture.active; RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = old;
                        if (!encoder.AddFrame(tex)) throw new Exception("Video frame " + frame);
                        if (audio)
                        {
                            int count = AudioRenderer.GetSampleCountForCaptureFrame();
                            if (count > 0) using (var data = new NativeArray<float>(count * 2, Allocator.Temp))
                                {
                                    if (!AudioRenderer.Render(data) || !encoder.AddSamples(data)) throw new Exception("Audio capture");
                                    for (int sample = 0; sample < data.Length; sample++) peak = Mathf.Max(peak, Mathf.Abs(data[sample]));
                                }
                        }
                        int origin = loss ? end : launch;
                        if (frame == end && end >= 0 || launch >= 0 && frame - launch < 11 || frame == 22 || frame == 49 || frame == 75 || frame == 100 || frame == 165 || frame == 184 || frame == 240 || origin >= 0 && (frame - origin) % (loss ? 6 : 4) == 0)
                            File.WriteAllBytes(Dir + id + (origin < 0 ? frame : 500 + frame - origin) + ".png", tex.EncodeToPNG());
                        if (results >= 0 && frame - results >= (loss ? 22 : 120)) break;
                    }
                    Check(results >= 0, id + " results");
                    if (loss)
                    {
                        Tap(wide ? new Vector2(ui.W - 173, ui.mid + 37) : new Vector2(200, ui.H - 111));
                        Check(g.page == Page.Match && g.duel != d, "retry");
                    }
                    else
                    {
                        Check(cheer > .93f, "Victory Idle playback " + cheer);
                        Check(contacts == 1 && g.page == Page.Chest && g.p.opened == opened + 1 && g.p.wins == wins + 1 && (bool)typeof(CayGame).GetField("revealed", flags).GetValue(g), "single impact, chest opened and revealed");
                    }
                    Log("Effects peak " + peak);
                    if (audio) { AudioRenderer.Stop(); audio = false; }
                    encoder.Dispose(); encoder = null;
                    cam.targetTexture = null; rt.Release(); Object.Destroy(rt); Object.Destroy(tex);
                    rt = null; tex = null;
                }
                Log("DONE");
            }
            finally
            {
                if (audio) AudioRenderer.Stop();
                encoder?.Dispose();
                cam.targetTexture = null;
                if (rt) { rt.Release(); Object.Destroy(rt); }
                if (tex) Object.Destroy(tex);
                Time.timeScale = 1; Time.captureFramerate = 0; EditorApplication.isPlaying = false;
            }
        }
    }
}
