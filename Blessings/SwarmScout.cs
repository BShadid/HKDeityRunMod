using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The sound of Divine eating, for the children's bites (0.9.102). Until 0.9.301 this file also logged each
    /// companion's machines and scripts, once, to build Devouring Swarm from; what it found is in that code.
    /// </summary>
    internal static class SwarmScout
    {
        /// <summary>
        /// Divine eating ("Divine_eat_01"), the bite the children will make when they feed. She lives
        /// in her own tent (Grimm_Divine), so she's loaded at start-up for her sounds; where she
        /// stands in it isn't known, so a few paths are tried. The sound found is kept here.
        /// </summary>
        public static AudioClip EatClip;
        private const string DivineScene = "Grimm_Divine";
        private static readonly string[] DivinePaths = { "Divine NPC", "_NPCs/Divine NPC" };

        public static List<(string, string)> PreloadNames() => DivinePaths.Select(p => (DivineScene, p)).ToList();

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            string from = null;
            if (preloaded != null && preloaded.TryGetValue(DivineScene, out var objects))
                from = DivinePaths.FirstOrDefault(p => objects.TryGetValue(p, out GameObject go) && go != null);
            var divine = Resources.FindObjectsOfTypeAll<AudioClip>()
                .Where(c => c != null && c.name.IndexOf("divine", StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            EatClip = divine.FirstOrDefault(c => c.name.Equals("Divine_eat_01", StringComparison.OrdinalIgnoreCase))
                ?? divine.FirstOrDefault(c => c.name.IndexOf("eat", StringComparison.OrdinalIgnoreCase) >= 0);
            BorrowedLightMod.Instance.Log($"Swarm: Divine {(from != null ? $"kept from {DivineScene}/{from}" : $"not found in {DivineScene} (tried {string.Join(", ", DivinePaths)})")}; " +
                $"her sounds: {(divine.Count == 0 ? "none" : string.Join(", ", divine.Select(c => $"{c.name} ({c.length:0.0}s)").Distinct()))}; " +
                $"the bite: {(EatClip != null ? EatClip.name : "none found")}");
        }
    }
}
