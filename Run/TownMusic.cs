using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// 0.10.5 (user): Dirtmouth's music is "Safety", the song the trams' gramophones play. The game has one
    /// recording of it, clean; the gramophone sound is an effect of the room's (the "Normal - Gramaphone" mix),
    /// so played as ordinary music it has none.
    ///
    /// No music cue of the game's holds the song, so one is made from the town's own cue with the clip changed.
    /// Wherever the game asks for the town's music (the street, the houses on it, the walk out to the well),
    /// it gets that one. The accordion version, for a town Nymm has settled in, is replaced as well. The accordion
    /// at the Troupe's tents is a thing in the world, not the town's music, and plays on. A Knight who goes alone still hears only the wind (0.9.93).
    /// </summary>
    internal static class TownMusic
    {
        private const string Tram = "Room_Tram", Gramophone = "gramaphone";   // the game's spelling
        private static readonly HashSet<string> TownCues = new HashSet<string> { "Dirtmouth", "DirtmouthAccordion" };

        private static AudioClip safety;
        /// <summary>"Safety" itself, or null if it isn't loaded (0.11.29: Midnight Snack plays it too).</summary>
        internal static AudioClip Song => safety;
        private static MusicCue ours;
        private static bool failed, aloneLogged;

        public static List<(string, string)> PreloadNames() =>
            BorrowedLightMod.GS.TownSafety ? new List<(string, string)> { (Tram, Gramophone) } : new List<(string, string)>();

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            if (!BorrowedLightMod.GS.TownSafety) return;
            if (preloaded.TryGetValue(Tram, out var objects) && objects.TryGetValue(Gramophone, out GameObject go) && go != null)
                safety = go.GetComponent<AudioSource>()?.clip;
            if (safety == null) BorrowedLightMod.Instance.LogWarn("Town music: the tram's gramophone has no song; Dirtmouth keeps its own");
            else BorrowedLightMod.Instance.Log($"Town music: \"{safety.name}\" ready ({safety.length:0} s)");
        }

        public static void Hook()
        {
            On.AudioManager.ApplyMusicCue += (orig, self, cue, delay, transition, applySnapshot) =>
            {
                try { cue = InPlaceOf(cue); }
                catch (Exception e) { failed = true; BorrowedLightMod.Instance.LogError($"Town music: {e.Message}; Dirtmouth keeps its own"); }
                orig(self, cue, delay, transition, applySnapshot);
            };
        }

        private static MusicCue InPlaceOf(MusicCue cue)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (cue == null || cue == ours || ls == null || !ls.IsBorrowedLight || !TownCues.Contains(cue.name)) return cue;
            if (LoopStyle.IsAlone())
            {
                MusicCue silence = LoopStyle.Silence();
                if (silence == null) return cue;
                if (!aloneLogged) { aloneLogged = true; BorrowedLightMod.Instance.Log("Town music: none for a Knight who goes alone"); }
                return silence;
            }
            if (!BorrowedLightMod.GS.TownSafety || safety == null || failed) return cue;
            if (ours == null) ours = Make(cue);
            return ours;
        }

        private static MusicCue Make(MusicCue town)
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            MusicCue made = UnityEngine.Object.Instantiate(town);
            // The street's region looks for this name: heading back in from the well, the music comes up over 3 s, not 1.
            made.name = "Dirtmouth";
            var channels = (Array)typeof(MusicCue).GetField("channelInfos", any).GetValue(made);
            object main = channels.GetValue((int)MusicChannels.Main);
            main.GetType().GetField("clip", any).SetValue(main, safety);
            FieldInfo others = typeof(MusicCue).GetField("alternatives", any);
            others.SetValue(made, Array.CreateInstance(others.FieldType.GetElementType(), 0));   // Nymm's accordion
            BorrowedLightMod.Instance.Log($"Town music: Dirtmouth plays \"{safety.name}\"");
            return made;
        }
    }
}
