using System;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Rewards;
using ItemChanger;
using ItemChanger.UIDefs;

namespace BorrowedLight.Run
{
    /// <summary>One tithe: a harder rule a Knight may take on for a whole run (0.9.80).</summary>
    internal sealed class TitheDef
    {
        public string Id;
        public string Name;
        public int Weight;
        public string Text;        // what it does, short, for the menu and the tablet
        public string Hint;        // where its tablet is found, while it's locked
        public string Prompt;      // the tablet's Yes/No prompt, before "Take it up?" (0.9.188: the box fits one short line)
        public string Deity;       // only in this blessing's runs; null for every run
        public int MinLoop = 2;    // its tablet turns up from this loop
        public bool DreamOnly;     // its tablet turns up only in a dream loop (past the last, in a won save)
        public bool Built;         // not built yet: no tablet, not on the menu
    }

    /// <summary>
    /// Tithes (0.9.80): harder runs, by choice. Each is found before it can be chosen, like Risk of
    /// Rain's artifacts: a tablet lies in some descent, past its middle. Taking it up starts its
    /// trial, the tithe on for the rest of that descent; clear the descent with it on and it's
    /// found for good (in the global settings, which outlive the save), a toggle on the Tithes
    /// menu beside the blessing cards for every run after. A death, as ever, ends the run.
    ///
    /// Built so far: Cracked Shell, Brittle, Infected, Ascended Dreams, Tithe, The Hunt, (0.9.103)
    /// Devouring Swarm, (0.9.132) Heavy Carapace, (0.9.144) Hesitation, (0.9.197) Copper Nail and (0.9.233) Uncontrolled. The others are planned (README, Tithes) and show nowhere yet.
    /// </summary>
    internal static class Tithes
    {
        public const string CrackedShell = "CrackedShell";
        public const string Brittle = "Brittle";
        public const string Infected = "Infected";
        public const string AscendedDreams = "AscendedDreams";
        public const string Quota = "Quota";
        public const string Hunt = "Hunt";
        public const string DevouringSwarm = "DevouringSwarm";
        public const string HeavyCarapace = "HeavyCarapace";
        public const string Hesitation = "Hesitation";
        public const string CopperNail = "CopperNail";
        public const string Uncontrolled = "Uncontrolled";

        public static readonly List<TitheDef> All = new List<TitheDef>
        {
            new TitheDef { Id = CrackedShell, Prompt = "Double damage", Name = "Cracked Shell", Weight = 2, Built = true,
                Text = "Every hit takes twice the masks.",
                Hint = "Its tablet lies deep in a descent." },
            new TitheDef { Id = Brittle, Prompt = "Charms crack", Name = "Brittle", Weight = 1, MinLoop = 3, Built = true,
                Text = "Each descent, one worn charm cracks: dead weight until the guardian falls.",
                Hint = "Its tablet lies deep in a descent, from the third." },
            new TitheDef { Id = Infected, Prompt = "Foes swell", Name = "Infected", Weight = 2, MinLoop = 4, Built = true,
                Text = "One or two foes a room swell and glow orange: twice the health, twice the Geo.",
                Hint = "Its tablet lies deep in a descent, from the fourth." },
            new TitheDef { Id = AscendedDreams, Prompt = "Ascended dreams", Name = "Ascended Dreams", Weight = 2, DreamOnly = true, Built = true,
                Text = "The Pure Vessel and the dreams are fought at Ascended.",
                Hint = "Its tablet lies in a dream, once a run is won." },
            new TitheDef { Id = Quota, Prompt = "Geo fees", Name = "Tithe", Weight = 2, Built = true,
                Text = "Each descent ends with a Geo fee, 30 more each time. Can't pay, and the run ends.",
                Hint = "Its tablet lies deep in a descent, from the second." },
            new TitheDef { Id = Hunt, Prompt = "A Shade hunts", Name = "The Hunt", Weight = 3, MinLoop = 5, Built = true,
                Text = "Past four minutes in a descent, a Shade hunts the Knight.",
                Hint = "Its tablet lies deep in a descent, from the fifth." },
            new TitheDef { Id = Uncontrolled, Prompt = "Buttons trade", Name = "Uncontrolled", Weight = 3, MinLoop = 3, Built = true,
                Text = "Each descent, two buttons trade actions, on top of the last. Dirtmouth is safe.",
                Hint = "Its tablet lies deep in a descent, from the third." },
            // The blessings' own (pass 3): not on the Tithes menu; the Devout switch brings them.
            new TitheDef { Id = Hesitation, Prompt = "Focus costs more", Name = "Hesitation", Weight = 2, Deity = "Blade", MinLoop = 3, Built = true,
                Text = "Each focus in a descent costs more soul than the last, and benches there don't mend.",
                Hint = "Its tablet lies deep in a descent with the Blade, from the third." },
            new TitheDef { Id = CopperNail, Prompt = "A slow copper nail", Name = "Copper Nail", Weight = 2, Deity = "Sage", MinLoop = 3, Built = true,
                Text = "The nail is recast in copper: it swings 20% slower.",
                Hint = "Its tablet lies deep in a descent with the Sage, from the third." },
            new TitheDef { Id = HeavyCarapace, Prompt = "Lifeblood weighs", Name = "Heavy Carapace", Weight = 2, Deity = "Shell", MinLoop = 3, Built = true,
                Text = "Each lifeblood mask carried slows the Knight.",
                Hint = "Its tablet lies deep in a descent with the Shell, from the third." },
            new TitheDef { Id = DevouringSwarm, Prompt = "The children hunger", Name = "Devouring Swarm", Weight = 2, Deity = "Brood", MinLoop = 3, Built = true,
                Text = "The children must feed on foes, or starve.",
                Hint = "Its tablet lies deep in a descent with the Brood, from the third." },
            new TitheDef { Id = "WasteNot", Prompt = "Overcharm or lose", Name = "Waste Not", Weight = 2, Deity = "Excess", MinLoop = 3,
                Text = "End a descent not overcharmed, and lose a notch.",
                Hint = "Its tablet lies deep in a descent with the Excess, from the third." },
            new TitheDef { Id = "Hollow", Prompt = "No charms", Name = "Hollow", Weight = 3, Deity = "Alone", MinLoop = 3,
                Text = "No charms, all run.",
                Hint = "Its tablet lies deep in a descent gone alone, from the third." },
        };

        public static TitheDef Get(string id) => All.FirstOrDefault(t => t.Id == id);

        /// <summary>Found for good: on the menu (dev mode's "All tithes found" finds every built one).</summary>
        public static bool Found(string id) =>
            BorrowedLightMod.GS.FoundTithes.Contains(id) || (BorrowedLightMod.GS.UnlockAllTithes && Get(id)?.Built == true);

        /// <summary>
        /// The tithes the Tithes menu lists: every built one for any run. A blessing's own isn't on
        /// it (pass 3), so one switched on can't ride along into another blessing's run: Devout
        /// brings it instead (OwnFor).
        /// </summary>
        public static List<TitheDef> Menu() => All.Where(t => t.Built && t.Deity == null).ToList();

        /// <summary>A blessing's own tithe ("Alone" for Go Alone), or null (The Many has none).</summary>
        public static TitheDef OwnFor(string deity) => All.FirstOrDefault(t => t.Deity != null && t.Deity == (deity ?? "Alone"));

        /// <summary>
        /// Any blessing's own tithe found: the blessing menu shows the Devout switch from then on.
        /// Dev mode's "All tithes found" shows it too, built or not, so the switch can be tried.
        /// </summary>
        public static bool AnyOwnFound() => BorrowedLightMod.GS.UnlockAllTithes || All.Any(t => t.Deity != null && t.Built && Found(t.Id));

        /// <summary>A blessing's own tithe a Devout run would start with: switched on, built and found.</summary>
        public static TitheDef DevoutFor(string deity)
        {
            TitheDef own = OwnFor(deity);
            return BorrowedLightMod.GS.Devout && own != null && own.Built && Found(own.Id) ? own : null;
        }

        /// <summary>The run's tithes, chosen on the menu: their names and total weight, for the pages that show them.</summary>
        public static int Weight(IEnumerable<string> ids) => ids.Sum(id => Get(id)?.Weight ?? 0);

        public static string Names(IEnumerable<string> ids) =>
            string.Join(", ", ids.Select(id => Get(id)?.Name ?? id));

        /// <summary>Is this tithe in force now: chosen for the run, or its trial under way this descent.</summary>
        public static bool IsOn(string id)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !ls.IsBorrowedLight) return false;
            if (ls.Tithes != null && ls.Tithes.Contains(id)) return true;
            // 0.9.242: a pocket bench visit to Dirtmouth is still the descent's (Uncontrolled stays in force there).
            return ls.TrialTithe == id && (ls.LoopActive || ls.PocketVisit) && ls.TrialLoop == ls.LoopsCompleted + 1;
        }

        public static void Hook()
        {
            // Before LoopStats hooks the same thing, so the loop report counts the masks really lost
            // (the Modding API hands each handler the last one's answer).
            Modding.ModHooks.TakeHealthHook += damage =>
            {
                if (damage > 0 && IsOn(CrackedShell)) return damage * 2;
                return damage;
            };
            TitheEffects.Hook();
            TheHunt.Hook();
            BorrowedLight.Run.HeavyCarapace.Hook();   // the class, not the tithe's id of the same name
            BorrowedLight.Run.Hesitation.Hook();      // likewise
            BorrowedLight.Run.CopperNail.Hook();      // likewise
            BorrowedLight.Run.Uncontrolled.Hook();    // likewise
            CarapaceBench.Hook();
        }

        /// <summary>A Godhome fight's difficulty (0 Attuned, 1 Ascended): Ascended Dreams lifts it to Ascended at least.</summary>
        public static int BossLevel(int level)
        {
            if (!IsOn(AscendedDreams) || level >= 1) return level;
            BorrowedLightMod.Instance.Log("Tithes: Ascended Dreams: this fight is at Ascended");
            return 1;
        }

        // ---- Tablets ----

        /// <summary>
        /// The tithe whose tablet lies in this loop, or null: at most one a loop, never in loop 1 or
        /// past the last, and only a tithe not yet found, not chosen for this run, and whose own
        /// conditions hold. Drawn once, when the loop's items are placed.
        /// </summary>
        public static string TabletFor(int loop, Random rng)
        {
            GlobalSettings gs = BorrowedLightMod.GS;
            LocalSettings ls = BorrowedLightMod.LS;
            bool test = gs.TestTablets;
            bool dream = Endless.IsDreamLoop(loop);
            if (!test && loop < 2) return null;
            List<TitheDef> open = All.Where(t => t.Built
                && (t.Deity == null || t.Deity == (ls.Deity ?? "Alone"))
                && (test || (loop >= t.MinLoop && !gs.FoundTithes.Contains(t.Id)
                    && (t.DreamOnly ? dream : loop <= Generation.LoopPlans.RunLoops)))
                && (ls.Tithes == null || !ls.Tithes.Contains(t.Id))).ToList();
            double roll = rng.NextDouble();   // drawn either way, so the pick below doesn't depend on the list
            if (open.Count == 0 || (!test && roll >= gs.TabletChance)) return null;
            return open[rng.Next(open.Count)].Id;
        }

        /// <summary>Tithe's fee for a loop: 30 Geo for the first, 30 more each loop after.</summary>
        public static int Fee(int loop) => BorrowedLightMod.GS.TitheFeeStep * Math.Max(1, loop);

        /// <summary>
        /// The fee at a loop's end (called with whether Tithe was on for it): taken if the Knight has
        /// it. Returns the Geo taken, or -1 if they can't pay (the run ends: Displeased).
        /// </summary>
        public static int CollectFee(int loop, bool due)
        {
            if (!due) return 0;
            PlayerData pd = PlayerData.instance;
            int fee = Fee(loop), had = pd.geo;
            if (had < fee)
            {
                BorrowedLightMod.Instance.Log($"Tithes: Tithe: loop {loop}'s fee is {fee} Geo and the Knight has {had}: the deity is displeased");
                return -1;
            }
            try { HeroController.instance.TakeGeo(fee); }
            catch (Exception) { pd.geo -= fee; }
            BorrowedLightMod.Instance.Log($"Tithes: Tithe: loop {loop}'s fee of {fee} Geo paid ({had} -> {had - fee})");
            return fee;
        }

        /// <summary>The fee couldn't be paid: the run ends, as a death does, with its summary.</summary>
        public static void Displeased(int loop)
        {
            int fee = Fee(loop), had = PlayerData.instance.geo;
            Finale.Record(false, $"the deity's displeasure after descent {loop}");
            Finale.BreakSave();
            GameManager.instance.StartCoroutine(DispleasedCard(loop, fee, had));
        }

        private static System.Collections.IEnumerator DispleasedCard(int loop, int fee, int had)
        {
            yield return new UnityEngine.WaitForSeconds(1.5f);
            HeroController hero = HeroController.instance;
            try { hero?.RelinquishControl(); } catch (Exception) { }
            FinaleCard.Show($"Descent {loop}: the tithe was {fee} Geo, and the Knight had {had}", "THE DEITY IS DISPLEASED",
                "The run ends here.", 0.4f, always: true);
            yield return new UnityEngine.WaitForSecondsRealtime(FinaleCard.Duration);
            RunSummaryScreen.Show(false, () =>
            {
                LocalSettings ls = BorrowedLightMod.LS;
                if (ls != null) ls.RunOver = true;
                Finale.BreakSave();
                BorrowedLightMod.Instance.Log("Tithes: Tithe: the run is over; back to the menu");
                UIManager.instance.UIReturnToMainMenu();
            });
        }

        /// <summary>
        /// The tablet's Yes/No prompt, under its name ("Tablet of Cracked Shell"): "Double damage. Take it up?"
        /// (0.9.188: the box shows one short line, so 0.9.80's full sentence was cut off; the full text is
        /// on the menu and the Blessing page).
        /// </summary>
        public static string TrialPrompt(string id)
        {
            TitheDef t = Get(id);
            return t != null && !string.IsNullOrEmpty(t.Prompt) ? $"{t.Prompt}. Take it up?" : "Take it up?";
        }

        /// <summary>The tablet was taken up: its tithe is on until the descent ends.</summary>
        public static void BeginTrial(string id)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            TitheDef t = Get(id);
            if (ls == null || t == null) return;
            ls.TrialTithe = id;
            ls.TrialLoop = ls.LoopsCompleted + 1;
            BorrowedLightMod.Instance.Log($"Tithes: the trial of {t.Name} begins in loop {ls.TrialLoop}: on until the descent ends");
            FinaleCard.Show("THE TRIAL OF A TITHE", t.Name.ToUpperInvariant(), $"{t.Text} Clear this descent to find it for good.");
            // Brittle cracks a charm now (its card follows this one); Infected starts with the next room.
            if (id == Brittle) TitheEffects.Crack(ls.TrialLoop, FinaleCard.Duration + 0.5f);
            if (id == Hunt) TheHunt.StartSoon(BorrowedLightMod.GS.HuntTrialDelay);   // 0.9.191: the Shade comes now
            if (id == Uncontrolled) BorrowedLight.Run.Uncontrolled.OnTrial(ls.TrialLoop, FinaleCard.Duration + 0.5f);   // 0.9.233: one swap, now
        }

        /// <summary>
        /// A loop was cleared (LoopsCompleted already counts it): a trial passed in it finds its tithe
        /// for good. Returns the tithe's name for the loop report, or null.
        /// </summary>
        public static string AtLoopEnd(int cleared)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            try { TitheEffects.Mend(); }
            catch (Exception e) { BorrowedLightMod.Instance.LogError($"Tithes: Brittle: couldn't mend the charm: {e.Message}"); }
            if (ls?.TrialTithe == null) return null;
            string id = ls.TrialTithe;
            bool passed = ls.TrialLoop == cleared;
            ls.TrialTithe = null;
            ls.TrialLoop = 0;
            if (!passed) return null;
            TitheDef t = Get(id);
            BorrowedLightMod.GS.FoundTithes.Add(id);
            Finale.SaveRecord();
            BorrowedLightMod.Instance.Log($"Tithes: the trial of {t?.Name ?? id} is passed; found for good ({BorrowedLightMod.GS.FoundTithes.Count} found)");
            return t?.Name ?? id;
        }
    }

    /// <summary>
    /// A tithe's tablet (0.9.80): a pickup in a descent's later rooms. Taking it, after a Yes/No
    /// prompt that says what it asks, starts the tithe's trial (Tithes.BeginTrial). Left behind, it
    /// fades with the loop's other leftovers. Saved by ItemChanger, so public fields only.
    /// </summary>
    public class TitheTablet : AbstractItem
    {
        public string titheId;

        public static TitheTablet Make(int loop, string titheId)
        {
            TitheDef t = Tithes.Get(titheId);
            // A lore tablet's own icon (ItemChanger's lore item), else the Geo icon.
            ISprite sprite = null;
            try { sprite = (Finder.GetItem("Lore_Tablet-City_Entrance")?.UIDef as MsgUIDef)?.sprite; }
            catch (Exception) { }
            return new TitheTablet
            {
                name = $"BorrowedLight_Tablet_L{loop}",
                titheId = titheId,
                UIDef = new MsgUIDef
                {
                    name = new BoxedString($"Tablet of {t?.Name ?? titheId}"),
                    shopDesc = new BoxedString(t?.Text ?? ""),
                    sprite = sprite ?? new ItemChangerSprite("ShopIcons.Geo"),
                },
            };
        }

        public override void GiveImmediate(GiveInfo info) => Tithes.BeginTrial(titheId);
    }
}
