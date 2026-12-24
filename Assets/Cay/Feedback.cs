using System;
using UnityEngine;
using Object = UnityEngine.Object;
namespace Cay
{
    public sealed class Feedback
    {
        readonly CayBook book;
        readonly Profile p;
        readonly AudioSource[] voices = new AudioSource[10];
        readonly AudioSource[] tracks = new AudioSource[2];
        readonly AudioSource click;
        readonly Transform anchor;
        readonly GameObject[,] bursts;
        readonly float[,] expiry;
        readonly int[] next;
        int song, voice;
        public Feedback(CayBook data, Profile profile, Transform parent)
        {
            book = data; p = profile; anchor = parent;
            bursts = new GameObject[book.particles.Length, 3]; expiry = new float[book.particles.Length, 3]; next = new int[book.particles.Length];
            AudioSource Channel(string group, int priority)
            {
                var a = parent.gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.priority = priority;
                a.outputAudioMixerGroup = book.mixer.FindMatchingGroups(group)[0]; return a;
            }
            for (int i = 0; i < voices.Length; i++) voices[i] = Channel("Effects", 105);
            for (int i = 0; i < 2; i++) tracks[i] = Channel("Music", 60);
            click = Channel("Interface", 80);
        }
        public void Music(string name, bool loop = true)
        {
            var clip = book.Audio(name); if (clip == tracks[song].clip && tracks[song].isPlaying) return;
            song = 1 - song; var a = tracks[song]; a.clip = clip; a.volume = 0; a.loop = loop; a.Play();
        }
        public void Sfx(string name, float gain = .6f, float pitch = 1)
        {
            var a = voices[voice++ % voices.Length]; a.clip = book.Audio(name); a.pitch = pitch * UnityEngine.Random.Range(.95f, 1.045f); a.volume = gain * p.sfx; a.Play();
        }
        public void Tap(bool bright = false)
        {
            click.clip = book.Audio(bright ? "ping" : "click"); click.volume = p.ui * (bright ? .36f : .65f); click.pitch = UnityEngine.Random.Range(1, 1.12f); click.Play();
        }
        public void Emit(int kind, Vector3 at, float size = 1, bool cinematic = false)
        {
            // The previous shot can still have live particles when time slows down.
            if (cinematic)
            {
                for (int i = 0; i < bursts.GetLength(1); i++)
                {
                    if (bursts[kind, i]) bursts[kind, i].SetActive(false);
                    expiry[kind, i] = 0;
                }
            }
            int slot = next[kind]++ % (p.high ? 3 : 1); var g = bursts[kind, slot];
            if (!g) { g = bursts[kind, slot] = Object.Instantiate(book.particles[kind], anchor); }
            g.SetActive(false); g.transform.position = at; g.transform.localScale = Vector3.one * size;
            g.SetActive(true); expiry[kind, slot] = Time.time + (kind == 6 ? 2 : 1.35f);
            foreach (var ps in g.GetComponentsInChildren<ParticleSystem>())
            {
                if (kind == 4)
                {
                    var main = ps.main;
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                    main.simulationSpeed = 1.65f;
                }
                if (kind == 0)
                {
                    var main = ps.main;
                    main.simulationSpeed = cinematic ? 4 : 1;
                }
                ps.Clear(false);
                // The first few milliseconds of the burst are empty at low time scales.
                if (cinematic) ps.Simulate(kind == 0 ? .10f : .056f, false, true, false);
                ps.Play(false);
            }
        }
        public void Tick()
        {
            for (int i = 0; i < 2; i++)
            {
                var a = tracks[i]; a.volume = Mathf.MoveTowards(a.volume, i == song ? p.music * .52f : 0, Time.unscaledDeltaTime * 1.8f);
                if (i != song && a.volume <= 0 && a.isPlaying) a.Stop();
            }
            for (int i = 0; i < next.Length; i++) for (int j = 0; j < 3; j++) if (expiry[i, j] != 0 && Time.time >= expiry[i, j])
                    {
                        bursts[i, j].SetActive(false); expiry[i, j] = 0;
                    }
        }
        public void Buzz()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
  if(p.haptic)Handheld.Vibrate();
#endif
        }
    }
}
