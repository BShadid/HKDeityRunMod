using UnityEngine;

namespace BorrowedLight
{
    /// <summary>
    /// One-shot sounds played flat (2D), through the same mixer group as the Knight's own sounds,
    /// so the game's sound volume applies and nothing is lost to distance. AudioSource.PlayClipAtPoint
    /// makes a 3D sound at a point in the room, and the game's listener sits on the camera, well away
    /// from the room's plane, so such sounds come out faint (0.9.63: the lifeseed grenade's burst).
    /// </summary>
    internal static class Sfx
    {
        private static AudioSource source;

        public static void Play(AudioClip clip, float volume = 1f)
        {
            if (clip == null) return;
            if (source == null)
            {
                var go = new GameObject("BorrowedLight Sfx");
                Object.DontDestroyOnLoad(go);
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
            }
            if (source.outputAudioMixerGroup == null) source.outputAudioMixerGroup = Mixer;
            source.PlayOneShot(clip, volume);
        }

        /// <summary>The game's sound-effects mixer group (the Knight's own), so its volume settings apply.</summary>
        public static UnityEngine.Audio.AudioMixerGroup Mixer
        {
            get
            {
                AudioSource hero = HeroController.instance != null ? HeroController.instance.GetComponent<AudioSource>() : null;
                return hero != null ? hero.outputAudioMixerGroup : null;
            }
        }

        /// <summary>
        /// (0.9.249) Part of a clip (a loop, like the Colosseum's crowd), faded in and out: heard for
        /// <paramref name="seconds"/> in all, through the game's sound volume.
        /// </summary>
        public static void PlayFaded(AudioClip clip, float volume, float seconds, float fadeIn, float fadeOut) =>
            PlayFaded(clip, volume, seconds, fadeIn, fadeOut, 1f);

        /// <summary>As above, with the samples multiplied by gain (0.9.261): a source's volume stops at 1,
        /// and the Colosseum's distant crowd is a quiet recording even there.</summary>
        public static void PlayFaded(AudioClip clip, float volume, float seconds, float fadeIn, float fadeOut, float gain)
        {
            if (clip == null) return;
            var go = new GameObject("BorrowedLight Sfx (faded)");
            Object.DontDestroyOnLoad(go);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.outputAudioMixerGroup = Mixer;
            s.clip = clip;
            s.loop = true;
            s.volume = 0f;
            if (gain > 1.001f) go.AddComponent<SfxGain>().Gain = gain;   // before Play, so the filter is in the chain
            s.Play();
            go.AddComponent<SfxFade>().Init(s, volume, seconds, fadeIn, fadeOut);
        }

        /// <summary>
        /// A one-shot at a pitch of its own (0.9.127), on a source made for it and gone after, through
        /// the game's sound volume. A source with no mixer group plays at full volume whatever the
        /// settings (the nursery's sounds did, 0.9.120-0.9.126).
        /// </summary>
        /// <summary>
        /// A one-shot louder than full volume (0.9.252): PlayOneShot's scale isn't capped at 1 as a source's
        /// volume is, so a gain of 1.6 really is louder. At a pitch of its own, through the game's sound volume.
        /// </summary>
        public static void PlayLoud(AudioClip clip, float gain, float pitch = 1f)
        {
            if (clip == null || gain <= 0f) return;
            var go = new GameObject("BorrowedLight Sfx (loud)");
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.outputAudioMixerGroup = Mixer;
            s.pitch = pitch;
            s.volume = 1f;
            s.PlayOneShot(clip, gain);
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }

        public static void PlayPitched(AudioClip clip, float volume, float pitch, float cut = 0f) => PlayPitched(clip, volume, pitch, cut, 0f);

        /// <summary>As PlayPitched, through a low-pass filter at lowPassHz if that's above 0 (0.9.258, the knockout bell).</summary>
        public static void PlayPitched(AudioClip clip, float volume, float pitch, float cut, float lowPassHz)
        {
            if (clip == null) return;
            var go = new GameObject("BorrowedLight Sfx (pitched)");
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.outputAudioMixerGroup = Mixer;
            s.clip = clip;
            s.volume = volume;
            s.pitch = pitch;
            if (lowPassHz > 0f) go.AddComponent<AudioLowPassFilter>().cutoffFrequency = lowPassHz;
            s.Play();
            Object.Destroy(go, cut > 0f ? cut : clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }
    }

    /// <summary>
    /// 0.9.261: multiplies the source's samples by Gain (on the audio thread), for a clip too quiet
    /// even at full volume. Kept within -1..1 so a loud peak clips softly rather than wrapping.
    /// </summary>
    internal sealed class SfxGain : MonoBehaviour
    {
        public float Gain = 1f;

        private void OnAudioFilterRead(float[] data, int channels)
        {
            float g = Gain;
            for (int i = 0; i < data.Length; i++)
            {
                float v = data[i] * g;
                data[i] = v > 1f ? 1f : v < -1f ? -1f : v;
            }
        }
    }

    /// <summary>Fades a source in, holds, fades it out, then removes it (real time, so a pause doesn't hold it).</summary>
    internal sealed class SfxFade : MonoBehaviour
    {
        private AudioSource s;
        private float peak, total, fin, fout, t;

        public void Init(AudioSource source, float volume, float seconds, float fadeIn, float fadeOut)
        {
            s = source; peak = volume; total = seconds; fin = Mathf.Max(0.01f, fadeIn); fout = Mathf.Max(0.01f, fadeOut);
        }

        private void Update()
        {
            t += Time.unscaledDeltaTime;
            if (s == null || t >= total) { Destroy(gameObject); return; }
            float k = Mathf.Min(1f, t / fin, (total - t) / fout);
            s.volume = peak * Mathf.Clamp01(k);
        }
    }
}
