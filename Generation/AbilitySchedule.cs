using System;
using System.Collections.Generic;

namespace DeityRun.Generation
{
    /// <summary>A loop's key ability: the ItemChanger item, and the logic terms it gives.</summary>
    public sealed class KeyAbility
    {
        public string Item;
        public Dictionary<string, int> Terms;
    }

    /// <summary>
    /// Which ability each loop places. Only abilities that open exits work as keys:
    /// prototyping showed Desolate Dive and Lumafly Lantern create no locks, so they
    /// aren't in the schedule (Dive joins the spells; Lantern can go to Sly's shop).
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

        /// <summary>The loop's key ability, or null if it has none (loop 8, the echo).</summary>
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
                case 4: return heartFirst ? CrystalHeart : IsmasTear;
                case 5: return Wings;
                case 6: return heartFirst ? IsmasTear : CrystalHeart;
                case 7: return ShadeCloak;
                default: return null;
            }
        }

        /// <summary>True if the player already has everything this ability gives (e.g. replaying an abandoned loop).</summary>
        public static bool AlreadyHas(KeyAbility a, IReadOnlyDictionary<string, int> items)
        {
            foreach (var kv in a.Terms)
                if (!items.TryGetValue(kv.Key, out int have) || have < kv.Value) return false;
            return true;
        }
    }
}
