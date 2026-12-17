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
        /// A one-shot at a pitch of its own (0.9.127), on a source made for it and gone after, through
        /// the game's sound volume. A source with no mixer group plays at full volume whatever the
        /// settings (the nursery's sounds did, 0.9.120-0.9.126).
        /// </summary>
        public static void PlayPitched(AudioClip clip, float volume, float pitch, float cut = 0f)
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
            s.Play();
            Object.Destroy(go, cut > 0f ? cut : clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }
    }
}
