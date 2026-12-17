using System.Collections.Generic;
using BorrowedLight.Generation;

namespace BorrowedLight
{
    /// <summary>One side of a room exit: a scene and the name of its gate object.</summary>
    public readonly struct Gate
    {
        public readonly string Scene;
        public readonly string Name;

        public Gate(string scene, string name) { Scene = scene; Name = name; }

        /// <summary>Parses the Randomizer's "Scene[gate]" form.</summary>
        public static Gate Parse(string full)
        {
            int open = full.IndexOf('[');
            return new Gate(full.Substring(0, open), full.Substring(open + 1, full.Length - open - 2));
        }

        public override string ToString() => $"{Scene}[{Name}]";
    }

    /// <summary>
    /// The current loop's chain of rooms, and lookups for where each exit leads.
    /// The chain itself is generated at loop start and saved in the save file.
    /// </summary>
    public static class LoopChain
    {
        public const string HubScene = "Town";
        public const string StartScene = "Crossroads_01";
        public const string StartGate = "top1";               // where the well drops you
        public const string HubReturnGate = "bot1";            // arrive in Dirtmouth at the well

        // The current loop's guardian. False Knight is the default: the fallback chain and saves
        // from 0.0.10 and earlier end at him.
        public static string GuardianScene { get; private set; } = "Crossroads_10";
        public static string GuardianEntry { get; private set; } = "right1";
        public static string GuardianExit { get; private set; } = "left1";

        /// <summary>A dead end or open room: the way in becomes the way home once the guardian falls.</summary>
        public static bool GuardianIsArena => GuardianExit == GuardianEntry;

        /// <summary>
        /// Used only if generation fails. Playtested in 0.0.3 (tools/chainfind.py, seed 1).
        /// </summary>
        private static readonly string[,] FallbackLinks =
        {
            { "Crossroads_01[right1]", "Fungus1_30[left1]" },
            { "Fungus1_30[top3]",      "Crossroads_27[bot1]" },
            { "Crossroads_27[left2]",  "Fungus2_06[right2]" },
            { "Fungus2_06[left1]",     "Fungus2_08[right1]" },
            { "Fungus2_08[left2]",     "Crossroads_14[right2]" },
            { "Crossroads_14[left2]",  "Crossroads_05[right1]" },
            { "Crossroads_05[left1]",  "Crossroads_16[right1]" },
            { "Crossroads_16[bot1]",   "Fungus2_04[top1]" },
            { "Fungus2_04[right1]",    "Fungus1_07[left1]" },
            { "Fungus1_07[right1]",    "Crossroads_07[left2]" },
            { "Crossroads_07[left1]",  "Fungus1_11[right2]" },
            { "Fungus1_11[right1]",    "Fungus2_11[left1]" },
            { "Fungus2_11[top1]",      "Fungus1_06[bot1]" },
            { "Fungus1_06[left1]",     "Crossroads_10[right1]" },
        };

        private static readonly Dictionary<string, Gate> targets = new Dictionary<string, Gate>();
        private static readonly HashSet<string> chainScenes = new HashSet<string>();

        public static List<ChainLink> Fallback()
        {
            var list = new List<ChainLink>();
            for (int i = 0; i < FallbackLinks.GetLength(0); i++)
                list.Add(new ChainLink { Exit = FallbackLinks[i, 0], Entry = FallbackLinks[i, 1] });
            return list;
        }

        /// <summary>Makes this layout the current loop (null: no loop).</summary>
        public static void SetLayout(LoopLayout layout)
        {
            if (layout?.GuardianScene != null)
            {
                GuardianScene = layout.GuardianScene;
                GuardianEntry = layout.GuardianEntry;
                GuardianExit = layout.GuardianExit;
            }
            else
            {
                GuardianScene = "Crossroads_10";
                GuardianEntry = "right1";
                GuardianExit = "left1";
            }
            SetLinks(layout?.AllLinks());
        }

        /// <summary>Makes these links the current loop. Every link works both ways.</summary>
        public static void SetLinks(IList<ChainLink> links)
        {
            targets.Clear();
            chainScenes.Clear();
            if (links == null || links.Count == 0) return;

            foreach (ChainLink link in links)
            {
                Gate a = Gate.Parse(link.Exit);
                Gate b = Gate.Parse(link.Entry);
                targets[a.ToString()] = b;   // forward
                targets[b.ToString()] = a;   // backtracking
                chainScenes.Add(a.Scene);
                chainScenes.Add(b.Scene);
            }

            // A fight-gated guardian's far exit takes you home. One way: the well never leads back here.
            // An arena's way in does too, but only once the guardian falls (see TryGetTarget).
            // A fight-gated guardian's way out does too, also only once it falls: until then it's
            // sealed (False Knight's arena had a way round the fight in 0.4.4).
        }

        /// <summary>Where an exit leads during a loop, if it's part of the chain.</summary>
        public static bool TryGetTarget(string scene, string gate, out Gate target)
        {
            // Once the guardian falls, every exit of its room leads home: the way you came in may be
            // a drop you can't climb back up (Gruz Mother's, without the right claw).
            if (scene == GuardianScene && BorrowedLightMod.LS.GuardianDefeated) { target = Home; return true; }
            if (scene == GuardianScene && gate == GuardianExit)
            {
                // An arena's way in is also its way out: back the way you came, until it falls.
                if (!GuardianIsArena) { target = default; return false; }
            }
            return targets.TryGetValue($"{scene}[{gate}]", out target);
        }

        /// <summary>Where leaving the guardian's room takes you once it falls.</summary>
        public static Gate Home => new Gate(HubScene, HubReturnGate);

        public static bool IsChainScene(string scene) => chainScenes.Contains(scene);
    }
}
