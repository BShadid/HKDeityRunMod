using System.Collections.Generic;
using System.Linq;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// One deity: its notch-cost rule and how it's presented at the shrine.
    /// The template (design doc "Charms, Guardians, Finale &amp; Economy"): the strength applies from
    /// the start of the run, the left favor (left challenge) drops the strength's floor to 0, the right
    /// favor (right challenge) adds a signature effect, and the weakness never changes.
    /// </summary>
    public sealed class Deity
    {
        public string Id;            // saved in the save file: Blade, Sage, Shell, Brood, Excess, Many, Alone
        public string Name;          // "The Blade"
        public string Prompt;        // the deity's rules in one breath (log)
        public string Flavor;        // the line under the card
        public string Plus;          // the strength, shown in white on the card
        public string Minus;         // the weakness, shown in red
        public string LeftFavor;     // what clearing the left challenge adds
        public string RightFavor;    // what clearing the right challenge adds
        public string LeftWon;       // 0.11.1 (user): what's said of it at the course's end, if that isn't LeftFavor and LeftHow: vague, the Blessing page has the detail
        public string LeftHow;       // how to use the left favor, when it isn't obvious: shown when it's earned
        public string LeftShort, RightShort;   // the favors in a few words, for the blessing menu (0.9.52)
        public string LeftName, RightName;     // the favors' names, shown in bold before them (0.9.53)
        public string RightHow;
        // 0.9.222: a second perk from the hard course, a row of its own (the Sage's Storm Cloak).
        public string RightExtraName, RightExtraFavor, RightExtraIcon;
        public string SpriteCharm;   // ItemChanger item whose icon stands in for the deity
        public string Strength;      // category made cheaper, if any
        public string Weakness;      // category made dearer, if any
        public bool Locked;          // The Many: unlocked by finishing a run
        public bool FavorIsFloor = true;   // the left favor drops the strength's cost floor to 0 (the Blade's is parry stacks instead)

        /// <summary>Locked and not unlocked yet (finish a run, or the UnlockAllDeities test setting).</summary>
        public bool IsLocked => Locked && !BorrowedLightMod.GS.ManyUnlocked && !BorrowedLightMod.GS.UnlockAllDeities;
    }

    public static class DeityTable
    {
        public static readonly List<Deity> All = new List<Deity>
        {
            new Deity { Id = "Blade", LeftName = "Restless", LeftShort = "Parries quicken your nail; the bonus resets when you heal", RightName = "Deep Cut", RightShort = "Each cut makes a foe take more from the next", Name = "The Blade", Flavor = "The nail is enough", Plus = "Nail charms cost 1 less", Minus = "Spell and soul charms cost 1 more", Strength = "Blade", Weakness = "Sage", SpriteCharm = "Fury_of_the_Fallen", LeftFavor = "Each parry adds +3% attack speed, up to +30%; the bonus resets when you Focus or rest", RightFavor = "Nail hits wound bleeding foes, up to +60% nail damage on one; deep wounds close fast, so keep hitting", FavorIsFloor = false,
                Prompt = "Nail charms cost 1 less. Spell and soul charms cost 1 more." },
            new Deity { Id = "Sage", LeftName = "Resonance", LeftWon = "Practice all you know, and never let them break your concentration.",   // the user's words
                 LeftShort = "Vary your spells, and part of their soul comes back", RightName = "Stormblade", RightShort = "Harness the power of lightning", Name = "The Sage", Flavor = "Power drawn from soul", Plus = "Spell and soul charms cost 1 less", Minus = "Nail charms cost 1 more", Strength = "Sage", Weakness = "Blade", SpriteCharm = "Shaman_Stone", LeftFavor = "Chain different spells: each that hits gives back up to two thirds of its soul. The chain breaks if you're hurt, or 5 seconds after its last hit", FavorIsFloor = false, RightFavor = "Nail arts call lightning for 33 soul. Once a chain has held all three spells, each one after it stores a charge that pays instead, 3 at most", RightExtraName = "Storm Cloak", RightExtraFavor = "Dream Nail + Down: a cloak of lightning turns back the next 3 blows, for 3 charges or 99 soul", RightExtraIcon = "Mothwing_Cloak",
                Prompt = "Spell and soul charms cost 1 less. Nail charms cost 1 more." },
            new Deity { Id = "Shell", LeftName = "Lifeseed Graft", LeftShort = "Throw lifeseeds that feed on foes; pop them with a nail art", RightName = "Bulwark", RightShort = "Brace behind a shield that stuns what strikes it", Name = "The Shell", Flavor = "Endure, and endure", Plus = "Defense charms cost 1 less", Minus = "Nail charms cost 1 more; nail upgrades cost 50% more", Strength = "Shell", Weakness = "Blade", SpriteCharm = "Baldur_Shell", LeftFavor = "Dream Nail pulls a lifeseed and throws it. It feeds on the foe it hits; once full, a nail art pops it and the mask comes back, or it bursts", FavorIsFloor = false,
                RightFavor = "Hold Dream Nail + Down to brace behind a shield; a blow on it stuns the foes in front",
                Prompt = "Defense charms cost 1 less. Nail charms cost 1 more, and nail upgrades half again as much." },
            new Deity { Id = "Brood", LeftName = "Broodmother", LeftShort = "Brood charms that cost 1 become free", RightName = "Mitosis", RightShort = "All companions come in twos", Name = "The Brood", Flavor = "Never fight alone", Plus = "Brood charms cost 1 less", Minus = "Mobility charms cost 1 more", Strength = "Brood", Weakness = "Mobility", SpriteCharm = "Glowing_Womb", LeftFavor = "Brood charms that cost 1 notch become free", RightFavor = "Hatchlings, weaverlings and Grimmchild come in twos",
                Prompt = "Brood charms cost 1 less. Start with Grimmchild, which costs nothing (the Grimm Troupe comes to Dirtmouth with it). Mobility charms cost 1 more." },
            new Deity { Id = "Excess", LeftName = "Midnight Snack", LeftShort = "A bell that brings the charm menu to you", RightName = "Excess Pays", RightShort = "More damage for every notch you're over", Name = "The Excess", Flavor = "More than you can bear", Plus = "Wear as many charms as you like, however few notches are left", Minus = "Every 3 notches over the limit, or part of 3, each hit hurts by 1 more", SpriteCharm = "Fragile_Strength", LeftFavor = "Once a descent, Dream Nail + Down rings for service: change your charms where you stand, while everything waits",
                RightFavor = "+10% damage for every notch you're over the limit, on everything you hit",
                Prompt = "Overcharm without end, but every 3 notches over the limit make each hit hurt by 1 more. Take 2 charms from every shrine and guardian offer, but guardians give only 4 notches in a run." },
            new Deity { Id = "Many", LeftName = "Small Mercies", LeftShort = "2-notch charms cost 1", RightName = "Hoard", RightShort = "Soul per hit for each charm worn", Name = "The Many", Flavor = "Small things, gathered", Plus = "1-notch charms cost nothing", Minus = "Charms of 3+ notches cost 1 more", SpriteCharm = "Gathering_Swarm", Locked = true, LeftFavor = "2-notch charms cost 1", RightFavor = "+1 soul per nail hit for each equipped charm",
                Prompt = "1-notch charms cost nothing. Charms costing 3 or more cost 1 more." },
            new Deity { Id = "Alone", Name = "Go Alone", Flavor = "The purist's path", SpriteCharm = "Wayward_Compass",
                Prompt = "No blessing. No help. The purist's path." },
        };

        public static Deity Get(string id) => All.FirstOrDefault(d => d.Id == id);

        /// <summary>The cards on the blessing menu, in order. Go Alone is its own button, not a card.</summary>
        public static List<Deity> Cards => All.Where(d => d.Id != "Alone").ToList();

        /// <summary>
        /// Each charm's category by charm number (PlayerData's gotCharm_N / charmCost_N), from the design doc.
        /// 40 is Grimmchild (Brood); Carefree Melody shares the number but isn't in the pool.
        /// Wayward Compass (2) is free in every run and has no category.
        /// </summary>
        public static readonly Dictionary<int, string> CategoryOf = new Dictionary<int, string>
        {
            // Blade: your nail swing is your damage
            { 6, "Blade" }, { 13, "Blade" }, { 14, "Blade" }, { 15, "Blade" }, { 18, "Blade" },
            { 25, "Blade" }, { 26, "Blade" }, { 32, "Blade" }, { 35, "Blade" },
            // Sage: spells and gaining soul
            { 3, "Sage" }, { 11, "Sage" }, { 19, "Sage" }, { 20, "Sage" }, { 21, "Sage" }, { 33, "Sage" }, { 36, "Sage" },
            // Shell: staying alive
            { 4, "Shell" }, { 5, "Shell" }, { 7, "Shell" }, { 8, "Shell" }, { 9, "Shell" },
            { 23, "Shell" }, { 27, "Shell" }, { 28, "Shell" }, { 29, "Shell" }, { 34, "Shell" },
            { 38, "Shell" },   // Dreamshield (0.9.53; it was Brood): it reads as a shield
            // Brood: damage that happens without you attacking
            { 10, "Brood" }, { 12, "Brood" }, { 17, "Brood" }, { 22, "Brood" }, { 39, "Brood" }, { 40, "Brood" },
            // Mobility: how you move
            { 16, "Mobility" }, { 31, "Mobility" }, { 37, "Mobility" },
            // Neutral: same cost for every deity
            { 1, "Neutral" }, { 24, "Neutral" }, { 30, "Neutral" },
        };

        /// <summary>
        /// The base game's charms by number (0.9.50, for the blessing menu, which shows before any
        /// save exists): ItemChanger item name and base notch cost. Wayward Compass (2, free in every
        /// run) and Dream Wielder (30, no Dream Nail in a run) are left off the menu.
        /// </summary>
        public static readonly (int Number, string Item, int Cost)[] BaseCharms =
        {
            (1, "Gathering_Swarm", 1), (3, "Grubsong", 1), (4, "Stalwart_Shell", 2), (5, "Baldur_Shell", 2),
            (6, "Fury_of_the_Fallen", 2), (7, "Quick_Focus", 3), (8, "Lifeblood_Heart", 2), (9, "Lifeblood_Core", 3),
            (10, "Defender's_Crest", 1), (11, "Flukenest", 3), (12, "Thorns_of_Agony", 1), (13, "Mark_of_Pride", 3),
            (14, "Steady_Body", 1), (15, "Heavy_Blow", 2), (16, "Sharp_Shadow", 2), (17, "Spore_Shroom", 1),
            (18, "Longnail", 2), (19, "Shaman_Stone", 3), (20, "Soul_Catcher", 2), (21, "Soul_Eater", 4),
            (22, "Glowing_Womb", 2), (23, "Fragile_Heart", 2), (24, "Fragile_Greed", 2), (25, "Fragile_Strength", 3),
            (26, "Nailmaster's_Glory", 1), (27, "Joni's_Blessing", 4), (28, "Shape_of_Unn", 2), (29, "Hiveblood", 4),
            (31, "Dashmaster", 2), (32, "Quick_Slash", 3), (33, "Spell_Twister", 2), (34, "Deep_Focus", 4),
            (35, "Grubberfly's_Elegy", 3), (36, "Kingsoul", 5), (37, "Sprintmaster", 1), (38, "Dreamshield", 3),
            (39, "Weaversong", 2), (40, "Grimmchild2", 2),
        };

        /// <summary>
        /// What else a deity does, beyond notch costs, for the blessing menu's details panel (0.9.50):
        /// good things, then costs (shown in red). The Shade's egg is a secret and isn't listed.
        /// </summary>
        public static readonly Dictionary<string, (string[] Good, string[] Bad)> Details = new Dictionary<string, (string[], string[])>
        {
            // Kept short (0.9.52): the Blessing page and the challenges' clears explain the rest.
            ["Blade"] = (new string[0], new string[0]),
            ["Sage"] = (new[] { "<b>Prodigy</b>: Spells arrive fully upgraded" }, new string[0]),
            ["Shell"] = (new[] { "<b>Bloodbank</b>: Wild lifeblood you rest with is kept", "<b>Bloodburst</b>: Breaking lifeblood hurts foes nearby",
                                 "<b>Pocket Bench</b>: Once a descent, Focus + Down opens a bench home" },
                         new[] { "Nail upgrades cost 50% more" }),
            ["Brood"] = (new[] { "<b>Firstborn</b>: Start with Grimmchild, free; the Grimm Troupe is in Dirtmouth from the start", "Glowing Womb's hatchlings cost no soul" }, new string[0]),
            ["Excess"] = (new[] { "<b>Same Again</b>: Overcharm without end. Spend a Charm Token to wear a second copy of a charm", "<b>Second Helping</b>: Take two charms from every offer" },
                          new[] { "Every 3 notches over the limit, each hit hurts by 1 more; guardians give 4 notches, not 7" }),
            ["Many"] = (new string[0], new string[0]),
            ["Alone"] = (new[] { "Every charm at its usual cost" }, new[] { "Challenges give no favors" }),
        };

        public const int WaywardCompass = 2;
        public const int Grimmchild = 40;

        /// <summary>A charm's notch cost under a deity. leftFavor: the deity's left challenge is cleared.</summary>
        public static int Cost(Deity deity, int charm, int baseCost, bool leftFavor)
        {
            if (charm == WaywardCompass) return 0;
            if (deity == null) return baseCost;
            if (deity.Id == "Brood" && charm == Grimmchild) return 0;   // the Brood's gift
            CategoryOf.TryGetValue(charm, out string category);

            if (deity.Id == "Many")
            {
                if (baseCost <= 1) return 0;
                if (baseCost == 2) return leftFavor ? 1 : 2;
                return baseCost + 1;
            }

            int cost = baseCost;
            if (deity.Strength != null && category == deity.Strength) cost = System.Math.Max(leftFavor && deity.FavorIsFloor ? 0 : 1, baseCost - 1);
            if (deity.Weakness != null && category == deity.Weakness) cost = baseCost + 1;
            return cost;
        }
    }
}
