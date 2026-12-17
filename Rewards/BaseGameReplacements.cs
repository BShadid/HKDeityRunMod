using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Logic;
using ItemChanger;
using ItemChanger.Items;

namespace BorrowedLight.Rewards
{
    /// <summary>
    /// At the start of a run, every base-game charm, mask shard, vessel fragment, charm notch and
    /// Pale Ore lying in a room becomes a 100 Geo pickup. Progression comes from the loop's own
    /// rewards (caches, shrines, guardians, shops) instead. Shops and NPCs are left alone; they
    /// get their own systems. Relics (journals, seals, idols, eggs) stay as they are.
    /// </summary>
    internal static class BaseGameReplacements
    {
        public const int GeoPerPickup = 100;

        private static readonly string[] ReplacedPools = { "Charm", "Mask", "Vessel", "Notch", "Ore" };

        public static void Apply()
        {
            LogicData data = RandoDataLoader.Load();
            var placements = new List<AbstractPlacement>();
            var seen = new HashSet<string>();

            foreach (string pool in ReplacedPools)
            {
                if (!data.LocationsByPool.TryGetValue(pool, out var names)) continue;
                foreach (string name in names)
                {
                    // Pools list some locations more than once (e.g. Salubra's notches); NPCs keep theirs.
                    if (!seen.Add(name) || RandoDataLoader.NotPickups.Contains(name)) continue;

                    AbstractLocation location = Finder.GetLocation(name);
                    if (location == null) continue;
                    AbstractPlacement p = location.Wrap();
                    p.Add(SpawnGeoItem.MakeGeoItem(GeoPerPickup));
                    placements.Add(p);
                }
            }

            ItemChangerMod.AddPlacements(placements, PlacementConflictResolution.Replace);
            NoCityCrest();
            WellShrine.Apply();
            BorrowedLightMod.Instance.Log($"Replaced {placements.Count} base-game charms, mask shards, vessel fragments, notches and Pale Ore with {GeoPerPickup} Geo each");
        }

        /// <summary>
        /// Guardians drop nothing of the base game's (0.9.95: False Knight's City Crest, which opens
        /// only the City's gate no loop uses; 0.9.150: every guardian's own drop, which had become a
        /// 100 Geo pickup in its arena, Brooding Mawlek's mask shard first noticed). Their rewards are
        /// the run's own: the notch or growth and the charm offer. Each spot gets a placement with no
        /// items, which ItemChanger treats as taken, so no pickup appears. Also run on loading a save,
        /// for runs begun before; a spot whose Geo was already picked up is left as it is.
        /// </summary>
        public static void NoCityCrest()
        {
            if (ItemChanger.Internal.Ref.Settings == null) return;
            var emptied = new List<string>();
            var placements = new List<AbstractPlacement>();
            foreach (string name in GuardianDrops)
            {
                AbstractPlacement had = ItemChanger.Internal.Ref.Settings.GetPlacements().FirstOrDefault(p => p.Name == name);
                // Only the base game's drop or its 100 Geo stand-in, not yet picked up: a spot the run
                // has since given one of its own caches is left alone.
                // 0.9.165: a stand-in already picked up is emptied too. Dung Defender's 100 Geo kept coming
                // back: loops make their pickups whole again, so "picked up once" didn't mean gone.
                if (had != null && (had.Items.Count == 0 || had.Items.Any(i => !(i is SpawnGeoItem) && !i.GetType().Name.Contains("Geo")))) continue;
                AbstractLocation loc = Finder.GetLocation(name);
                if (loc == null) continue;
                placements.Add(loc.Wrap());
                emptied.Add(name);
            }
            if (!dropsLogged)
            {
                dropsLogged = true;
                BorrowedLightMod.Instance.Log("Guardians' own drops now: " + string.Join("; ", GuardianDrops.Select(n =>
                {
                    AbstractPlacement p = ItemChanger.Internal.Ref.Settings.GetPlacements().FirstOrDefault(x => x.Name == n);
                    return p == null ? $"{n} unplaced" : $"{n} [{string.Join(", ", p.Items.Select(i => i.name + (i.WasEverObtained() ? " (taken)" : "")).ToArray())}]";
                }).ToArray()) + (placements.Count > 0 ? $"; emptying {string.Join(", ", emptied.ToArray())}" : ""));
            }
            if (placements.Count == 0) return;
            ItemChangerMod.AddPlacements(placements, PlacementConflictResolution.Replace);
            BorrowedLightMod.Instance.Log($"Guardians' own drops: none ({string.Join(", ", emptied.ToArray())}); their rewards are the run's");
        }

        private static bool dropsLogged;

        /// <summary>The base game's pickups that appear when a guardian falls, in or beside its arena.</summary>
        private static readonly string[] GuardianDrops =
        {
            LocationNames.City_Crest,          // False Knight
            "Mask_Shard-Brooding_Mawlek",      // Brooding Mawlek
            "Mark_of_Pride",                   // Mantis Lords
            "Defender's_Crest",                // Dung Defender
            "Flukenest",                       // Flukemarm
            "Pale_Ore-Nosk",                   // Nosk
            "Hiveblood",                       // Hive Knight
            "Mask_Shard-Enraged_Guardian",     // Enraged Guardian
        };
    }
}
