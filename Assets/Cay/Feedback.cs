using UnityEngine;
namespace Cay
{
    public sealed class Feedback
    {
        readonly CayBook book;
        readonly Profile p;
        readonly AudioSource[] voices = new AudioSource[10];
        readonly AudioSource[] tracks = new AudioSource[2];
        readonly AudioSource click;
        int song, voice;
        public Feedback(CayBook data, Profile profile, Transform parent)
        {
            book = data; p = profile;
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
            Music(book.Audio(name), loop);
        }
        public void Music(AudioClip clip, bool loop = true)
        {
            if (clip == tracks[song].clip && tracks[song].isPlaying) return;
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
        public void Tick()
        {
            for (int i = 0; i < 2; i++)
            {
                var a = tracks[i]; a.volume = Mathf.MoveTowards(a.volume, i == song ? p.music * .52f : 0, Time.unscaledDeltaTime * 1.8f);
                if (i != song && a.volume <= 0 && a.isPlaying) a.Stop();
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
