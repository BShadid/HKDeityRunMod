using System;
using System.Collections.Generic;
using System.Linq;
using ItemChanger;

namespace BorrowedLight.Rewards
{
    public enum Rarity { Common = 1, Uncommon = 2, Rare = 3 }

    /// <summary>
    /// The charms that can be offered, with rarity tiers from the design doc. Categories are kept
    /// for the Blessings, which will change notch costs by category.
    /// Left out: Wayward Compass (free at run start, not built yet), Dream Wielder (no Dream Nail
    /// in a run), Void Heart (not a build charm), Carefree Melody (ItemChanger has no item for it).
    /// </summary>
    public static class CharmPool
    {
        public sealed class Charm
        {
            public string Item;       // ItemChanger item name
            public string Category;   // Blade, Sage, Shell, Brood, Mobility, Neutral
            public Rarity Rarity;
        }

        private static Charm C(string item, string category, Rarity rarity) =>
            new Charm { Item = item, Category = category, Rarity = rarity };

        public static readonly List<Charm> All = new List<Charm>
        {
            // Common (loop 1+)
            C("Steady_Body", "Blade", Rarity.Common),
            C("Heavy_Blow", "Blade", Rarity.Common),
            C("Longnail", "Blade", Rarity.Common),
            C("Fury_of_the_Fallen", "Blade", Rarity.Common),
            C("Soul_Catcher", "Sage", Rarity.Common),
            C("Grubsong", "Sage", Rarity.Common),
            C("Baldur_Shell", "Shell", Rarity.Common),
            C("Stalwart_Shell", "Shell", Rarity.Common),
            C("Lifeblood_Heart", "Shell", Rarity.Common),
            C("Thorns_of_Agony", "Brood", Rarity.Common),
            C("Defender's_Crest", "Brood", Rarity.Common),
            C("Spore_Shroom", "Brood", Rarity.Common),
            C("Sprintmaster", "Mobility", Rarity.Common),
            C("Gathering_Swarm", "Neutral", Rarity.Common),
            C("Fragile_Greed", "Neutral", Rarity.Common),

            // Uncommon (loop 3+)
            C("Mark_of_Pride", "Blade", Rarity.Uncommon),
            C("Nailmaster's_Glory", "Blade", Rarity.Uncommon),
            C("Grubberfly's_Elegy", "Blade", Rarity.Uncommon),
            C("Spell_Twister", "Sage", Rarity.Uncommon),
            C("Flukenest", "Sage", Rarity.Uncommon),
            C("Quick_Focus", "Shell", Rarity.Uncommon),
            C("Shape_of_Unn", "Shell", Rarity.Uncommon),
            C("Joni's_Blessing", "Shell", Rarity.Uncommon),
            C("Hiveblood", "Shell", Rarity.Uncommon),
            C("Fragile_Heart", "Shell", Rarity.Uncommon),
            C("Weaversong", "Brood", Rarity.Uncommon),
            C("Glowing_Womb", "Brood", Rarity.Uncommon),
            C("Dreamshield", "Shell", Rarity.Uncommon),
            C("Dashmaster", "Mobility", Rarity.Uncommon),
            C("Sharp_Shadow", "Mobility", Rarity.Uncommon),

            // Rare (loop 5+)
            C("Quick_Slash", "Blade", Rarity.Rare),
            C("Fragile_Strength", "Blade", Rarity.Rare),
            C("Shaman_Stone", "Sage", Rarity.Rare),
            C("Soul_Eater", "Sage", Rarity.Rare),
            C("Kingsoul", "Sage", Rarity.Rare),
            C("Deep_Focus", "Shell", Rarity.Rare),
            C("Lifeblood_Core", "Shell", Rarity.Rare),
            C("Grimmchild2", "Brood", Rarity.Rare),   // leveling by guardian comes later
        };

        /// <summary>The highest rarity a loop's shrine can offer: Common 1+, Uncommon 3+, Rare 5+.</summary>
        public static Rarity MaxRarity(int loop) => loop >= 7 ? Rarity.Rare : loop >= 4 ? Rarity.Uncommon : Rarity.Common;

        /// <summary>
        /// Draws distinct charm offers. A guardian offers one tier higher than the loop's shrine,
        /// with at least one option from that higher tier when there is one.
        /// </summary>
        public static List<string> Draw(int loop, bool guardian, int count, Random rng, ICollection<string> exclude)
        {
            Rarity max = MaxRarity(loop);
            if (guardian && max < Rarity.Rare) max = max + 1;

            List<Charm> available = All
                .Where(c => c.Rarity <= max && !exclude.Contains(c.Item) && CanOffer(c))
                .OrderBy(_ => rng.Next())
                .ToList();

            var picks = new List<Charm>();
            if (guardian)
            {
                Charm top = available.FirstOrDefault(c => c.Rarity == max);
                if (top != null) picks.Add(top);
            }
            foreach (Charm c in available)
            {
                if (picks.Count >= count) break;
                if (!picks.Contains(c)) picks.Add(c);
            }
            return picks.Select(c => c.Item).ToList();
        }

        /// <summary>
        /// 0.9.226: an offer is drawn when its descent is made, so a charm bought in Dirtmouth after
        /// that could still be in it. As the offer opens, each charm the Knight already has is swapped
        /// for one not owned, of its rarity if one is left (else any up to it), not already offered.
        /// Returns what was swapped, "old -> new" (empty: nothing was).
        /// </summary>
        public static List<string> SwapOwned(List<string> options, Random rng)
        {
            var swapped = new List<string>();
            for (int i = 0; i < options.Count; i++)
            {
                Charm had = All.FirstOrDefault(c => c.Item == options[i]);
                if (had == null || CanOffer(had)) continue;   // not a charm, or still wanted
                List<Charm> free = All.Where(c => !options.Contains(c.Item) && c.Rarity <= had.Rarity && CanOffer(c)).OrderBy(_ => rng.Next()).ToList();
                Charm swap = free.FirstOrDefault(c => c.Rarity == had.Rarity) ?? free.FirstOrDefault();
                if (swap == null) continue;
                swapped.Add($"{options[i]} -> {swap.Item}");
                options[i] = swap.Item;
            }
            return swapped;
        }

        internal static bool CanOffer(Charm c)
        {
            // Sharp Shadow does nothing until you have Shade Cloak.
            if (c.Item == "Sharp_Shadow" && !PlayerData.instance.GetBool("hasShadowDash")) return false;
            // Already owned.
            AbstractItem item = Finder.GetItem(c.Item);
            return item != null && !item.Redundant();
        }
    }
}
