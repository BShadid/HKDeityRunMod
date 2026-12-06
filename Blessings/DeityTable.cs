using System.Collections.Generic;
using System.Linq;

namespace DeityRun.Blessings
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
        public string SpriteCharm;   // ItemChanger item whose icon stands in for the deity
        public string Strength;      // category made cheaper, if any
        public string Weakness;      // category made dearer, if any
        public bool Locked;          // The Many: unlocked by finishing a run
        public bool FavorIsFloor = true;   // the left favor drops the strength's cost floor to 0 (the Blade's is parry stacks instead)

        /// <summary>Locked and not unlocked yet (finish a run, or the UnlockAllDeities test setting).</summary>
        public bool IsLocked => Locked && !DeityRunMod.GS.ManyUnlocked && !DeityRunMod.GS.UnlockAllDeities;
    }

    public static class DeityTable
    {
        public static readonly List<Deity> All = new List<Deity>
        {
            new Deity { Id = "Blade", Name = "The Blade", Flavor = "The nail is enough", Plus = "Nail charms cost 1 less", Minus = "Spell charms cost 1 more", Strength = "Blade", Weakness = "Sage", SpriteCharm = "Fury_of_the_Fallen", LeftFavor = "Each parry: +3% attack speed, up to +30%, until you Focus or rest", RightFavor = "Bleeding foes fill a blood meter at full soul; the fuller it is, the harder you hit", FavorIsFloor = false,
                Prompt = "Nail charms cost 1 less. Spell and soul charms cost 1 more." },
            new Deity { Id = "Sage", Name = "The Sage", Flavor = "Power drawn from soul", Plus = "Spell charms cost 1 less\nSpells arrive fully grown", Minus = "Nail charms cost 1 more", Strength = "Sage", Weakness = "Blade", SpriteCharm = "Shaman_Stone", LeftFavor = "Spell charms can cost nothing", RightFavor = "Nail arts cast lightning, for soul",
                Prompt = "Spell and soul charms cost 1 less. Nail charms cost 1 more." },
            new Deity { Id = "Shell", Name = "The Shell", Flavor = "Endure, and endure", Plus = "Defense charms cost 1 less\nLifeblood you bring home is kept, and bursts when it breaks", Minus = "Nail charms +1, upgrades +50%", Strength = "Shell", Weakness = "Blade", SpriteCharm = "Baldur_Shell", LeftFavor = "Defense charms can cost nothing", RightFavor = "Riot shield: hold Dream Nail to brace; a blow on it stuns the foes in front",
                Prompt = "Defense charms cost 1 less. Nail charms cost 1 more, and nail upgrades half again as much." },
            new Deity { Id = "Brood", Name = "The Brood", Flavor = "Never fight alone", Plus = "Brood charms cost 1 less\nStart with Grimmchild, free", Minus = "Mobility charms cost 1 more", Strength = "Brood", Weakness = "Mobility", SpriteCharm = "Glowing_Womb", LeftFavor = "Brood charms can cost nothing", RightFavor = "Mitosis: hatchlings, weaverlings and Grimmchild come in twos",
                Prompt = "Brood charms cost 1 less. Start with Grimmchild, which costs nothing (the Grimm Troupe comes to Dirtmouth with it). Mobility charms cost 1 more." },
            new Deity { Id = "Excess", Name = "The Excess", Flavor = "More than you can bear", Plus = "Overcharm without double damage; take 2 charms from every offer", Minus = "Guardians give half the notches (4, not 7)", SpriteCharm = "Fragile_Strength", LeftFavor = "You can overcharm a second time", RightFavor = "+10% damage for every notch you're over the limit",
                Prompt = "Overcharming no longer doubles damage taken. Take 2 charms from every shrine and guardian offer, but guardians give only 4 notches in a run." },
            new Deity { Id = "Many", Name = "The Many", Flavor = "Small things, gathered", Plus = "1-notch charms cost nothing", Minus = "Charms of 3+ notches cost 1 more", SpriteCharm = "Gathering_Swarm", Locked = true, LeftFavor = "2-notch charms cost 1", RightFavor = "+1 soul per nail hit for each equipped charm",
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
            // Brood: damage that happens without you attacking
            { 10, "Brood" }, { 12, "Brood" }, { 17, "Brood" }, { 22, "Brood" }, { 38, "Brood" }, { 39, "Brood" }, { 40, "Brood" },
            // Mobility: how you move
            { 16, "Mobility" }, { 31, "Mobility" }, { 37, "Mobility" },
            // Neutral: same cost for every deity
            { 1, "Neutral" }, { 24, "Neutral" }, { 30, "Neutral" },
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
