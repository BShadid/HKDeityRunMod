using System;
using System.Collections.Generic;

namespace BorrowedLight.Generation
{
    /// <summary>A loop's key ability: the ItemChanger item, and the logic terms it gives.</summary>
    public sealed class KeyAbility
    {
        public string Item;
        public Dictionary<string, int> Terms;
    }

    /// <summary>
    /// Which ability each loop places. Most open exits, so they make locked branches. Desolate Dive
    /// opens a few, through the quake floors the logic tracks; Howling Wraiths opens almost none (one
    /// secret wall), so its loops usually have no locked branch. Both are the first level of the
    /// spell; the Sage's arrive fully grown (Blessings.SageSpells).
    /// </summary>
    public static class AbilitySchedule
    {
        private static KeyAbility Ability(string item, params (string term, int count)[] terms)
        {
            var d = new Dictionary<string, int>();
            foreach (var (term, count) in terms) d[term] = count;
            return new KeyAbility { Item = item, Terms = d };
        }

        private static readonly KeyAbility Cloak = Ability("Mothwing_Cloak", ("LEFTDASH", 1), ("RIGHTDASH", 1));
        private static readonly KeyAbility LeftClaw = Ability("Left_Mantis_Claw", ("LEFTCLAW", 1));
        private static readonly KeyAbility RightClaw = Ability("Right_Mantis_Claw", ("RIGHTCLAW", 1));
        private static readonly KeyAbility CrystalHeart = Ability("Crystal_Heart", ("LEFTSUPERDASH", 1), ("RIGHTSUPERDASH", 1));
        private static readonly KeyAbility IsmasTear = Ability("Isma's_Tear", ("ACID", 1));
        private static readonly KeyAbility Wings = Ability("Monarch_Wings", ("WINGS", 1));
        private static readonly KeyAbility ShadeCloak = Ability("Shade_Cloak", ("LEFTDASH", 2), ("RIGHTDASH", 2));
        private static readonly KeyAbility Dive = Ability("Desolate_Dive", ("QUAKE", 1));
        private static readonly KeyAbility Shriek = Ability("Howling_Wraiths", ("SCREAM", 1));

        /// <summary>
        /// The loop's key ability, or null if it has none: loops 10 and 11 (everything is found by
        /// then) and loop 12, the echo.
        /// </summary>
        public static KeyAbility For(int loop, int runSeed)
        {
            // Two choices are made once per run: which Claw half comes first,
            // and whether Crystal Heart or Isma's Tear comes first.
            var rng = new Random(runSeed);
            bool leftClawFirst = rng.Next(2) == 0;
            bool heartFirst = rng.Next(2) == 0;

            switch (loop)
            {
                case 1: return Cloak;
                case 2: return leftClawFirst ? LeftClaw : RightClaw;
                case 3: return leftClawFirst ? RightClaw : LeftClaw;
                case 4: return Dive;
                case 5: return heartFirst ? CrystalHeart : IsmasTear;
                case 6: return Wings;
                case 7: return heartFirst ? IsmasTear : CrystalHeart;
                case 8: return Shriek;
                case 9: return ShadeCloak;
                default: return null;
            }
        }

        /// <summary>
        /// Abilities a loop can't be finished without (0.9.61): the room logic leans on them most.
        /// Desolate Dive is needed already (loop 4 opens through Soul Master's arena).
        /// </summary>
        public static bool Required(KeyAbility a) =>
            a == Cloak || a == LeftClaw || a == RightClaw || a == CrystalHeart;

        /// <summary>True if the player already has everything this ability gives (e.g. replaying an abandoned loop).</summary>
        public static bool AlreadyHas(KeyAbility a, IReadOnlyDictionary<string, int> items)
        {
            foreach (var kv in a.Terms)
                if (!items.TryGetValue(kv.Key, out int have) || have < kv.Value) return false;
            return true;
        }
    }
}
