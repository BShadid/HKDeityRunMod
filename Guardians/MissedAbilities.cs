using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Generation;
using BorrowedLight.Hub;
using ItemChanger;
using ItemChanger.Internal;
using ItemChanger.Locations;
using UnityEngine;

namespace BorrowedLight.Guardians
{
    /// <summary>
    /// Abilities walked past in a loop (0.9.61). The loop's report names them, and they wait in
    /// Dirtmouth beside the bench, a few steps clear of anyone standing there and of any door,
    /// every visit until they're taken (before, the ability was dropped beside the Knight as they
    /// came up the well, which was always awkward, and was gone after a reload).
    ///
    /// The loop's own ability keeps its placement (taking it anywhere marks it taken in its room
    /// too). Vengeful Spirit, optional in loop 1 for every blessing but the Sage, is the base
    /// game's own in the Ancestral Mound, a room no later loop uses: if it's walked past, a
    /// placement of its own is made for it, in a scene that never loads, and shown here.
    ///
    /// Guardian rewards not taken in the arena wait here too (0.9.62), to the right of the well,
    /// where there's open street, instead of beside the Knight as they come up out of it.
    ///
    /// From 0.9.93 Sly sells a walked-past ability instead (SlyShop.SellMissed), on every visit until
    /// it's bought; the bench is only a fallback if his shop can't take it.
    /// From 0.9.92 a walked-past ability isn't free: it's bought back, for MissedAbilityPrice plus
    /// MissedAbilityPerLoop for each loop (100 Geo for loop 1's, 275 for loop 8's), through the
    /// pickup's own Yes/No Geo prompt. Guardian rewards left in the arena stay free.
    /// </summary>
    internal static class MissedAbilities
    {
        private const string SpellPlacement = "BorrowedLight_Missed_Vengeful_Spirit";
        internal const string Nowhere = "BorrowedLight_Waiting";   // never loaded: only this class shows it
        private const float Clearance = 2.5f;                 // from a figure or a door
        private const float FirstStep = 3f, LastStep = 16f;   // either side of the bench
        private const float WellRight = 4f;   // right of the well, clear of the Knight coming up (where 0.9.62's fallback put it, and it looked right)

        /// <summary>The loop just ended: what was walked past joins the waiting list. Their names, for the report.</summary>
        public static List<string> AtLoopEnd(int loop, string abilityLocation)
        {
            var names = new List<string>();
            LocalSettings ls = BorrowedLightMod.LS;

            if (abilityLocation != null)
            {
                AbstractPlacement p = Find(abilityLocation);
                List<AbstractItem> left = p?.Items.Where(i => !i.IsObtained()).ToList() ?? new List<AbstractItem>();
                if (left.Count > 0)
                {
                    // Sly sells it (0.9.93), at the walked-past price; beside the bench if he can't.
                    int price = Price(loop);
                    bool sold = left.All(i => SlyShop.SellMissed(i.name, price));
                    if (!sold) Wait(abilityLocation, loop);
                    names.AddRange(left.Select(i => $"{Display(i.name)} ({price} Geo)"));
                    BorrowedLightMod.Instance.Log($"Loop {loop}'s ability ({string.Join(", ", left.Select(i => i.name))}) was walked past; " +
                        (sold ? $"Sly sells it for {price} Geo" : $"it waits beside Dirtmouth's bench, for {price} Geo"));
                }
            }

            // Vengeful Spirit in loop 1, when it was off the way (everyone but the Sage).
            if (loop == 1 && BorrowedLightMod.GS.SpellFirst && !LoopPlans.SpellRequiredInLoop1
                && PlayerData.instance.GetInt(nameof(PlayerData.fireballLevel)) == 0
                && SlyShop.SellMissed(ItemNames.Vengeful_Spirit, Price(loop)))
            {
                names.Add($"Vengeful Spirit ({Price(loop)} Geo)");
                BorrowedLightMod.Instance.Log($"Loop 1: the Ancestral Mound was passed by; Sly sells Vengeful Spirit for {Price(loop)} Geo");
            }
            else if (loop == 1 && BorrowedLightMod.GS.SpellFirst && !LoopPlans.SpellRequiredInLoop1
                && PlayerData.instance.GetInt(nameof(PlayerData.fireballLevel)) == 0)
            {
                if (Find(SpellPlacement) == null)
                {
                    var location = new CoordinateLocation
                    {
                        name = SpellPlacement,
                        sceneName = Nowhere,
                        x = 0f,
                        y = 0f,
                        elevation = 0f,
                        flingType = FlingType.DirectDeposit,
                    };
                    AbstractPlacement p = location.Wrap();
                    p.Add(Finder.GetItem(ItemNames.Vengeful_Spirit));
                    ItemChangerMod.AddPlacements(new[] { p }, PlacementConflictResolution.Replace);
                }
                int price = Wait(SpellPlacement, loop);
                names.Add($"Vengeful Spirit ({price} Geo)");
                BorrowedLightMod.Instance.Log($"Loop 1: the Ancestral Mound was passed by; Vengeful Spirit waits beside Dirtmouth's bench, for {price} Geo");
            }
            return names;
        }

        /// <summary>A guardian reward not taken in the arena: it waits right of the well.</summary>
        public static void WaitForGuardian(string placement)
        {
            List<string> list = BorrowedLightMod.LS.WaitingGuardianRewards;
            if (!list.Contains(placement)) list.Add(placement);
        }

        /// <summary>In Dirtmouth: put out whatever is waiting.</summary>
        public static void OnTown()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || ls.WaitingAbilities.Count == 0 && ls.WaitingGuardianRewards.Count == 0) return;
            GameManager.instance.StartCoroutine(PutOut());
        }

        private static IEnumerator PutOut()
        {
            // After the figures are placed, so the spots keep clear of them.
            yield return new WaitForSeconds(0.6f);
            if (GameManager.instance.sceneName != LoopChain.HubScene) yield break;

            LocalSettings ls = BorrowedLightMod.LS;
            var taken = new List<float>();   // spots already used this visit
            PutOut(ls.WaitingAbilities, "beside the bench", BenchSpots, taken, priced: true);
            PutOut(ls.WaitingGuardianRewards, "right of the well", WellSpots, taken, priced: false);
        }

        private static void PutOut(List<string> list, string where, System.Func<int, List<float>, List<Vector3>> spotsFor, List<float> taken, bool priced)
        {
            var waiting = new List<(AbstractPlacement Placement, List<AbstractItem> Items)>();
            foreach (string name in list.ToList())
            {
                AbstractPlacement p = Find(name);
                List<AbstractItem> left = p?.Items.Where(i => !i.IsObtained()).ToList();
                if (left == null || left.Count == 0) { list.Remove(name); continue; }
                waiting.Add((p, left));
            }
            if (waiting.Count == 0) return;

            List<Vector3> spots = spotsFor(waiting.Count, taken);
            for (int i = 0; i < waiting.Count; i++)
            {
                // A walked-past ability is bought back: the pickup asks for its Geo (0.9.92).
                Cost cost = null;
                int price = 0;
                if (priced && BorrowedLightMod.LS.WaitingPrices.TryGetValue(waiting[i].Placement.Name, out price) && price > 0)
                    cost = new GeoCost(price);
                GuardianRewards.Place(waiting[i].Placement, waiting[i].Items, spots[i], cost);
                taken.Add(spots[i].x);
                BorrowedLightMod.Instance.Log($"Waiting in Dirtmouth, {where}: {string.Join(", ", waiting[i].Items.Select(it => it.name))} at ({spots[i].x:0.0}, {spots[i].y:0.0})" +
                    (cost != null ? $", for {price} Geo" : ""));
            }
        }

        /// <summary>Spots on the street beside the bench, right of it first, then left.</summary>
        private static List<Vector3> BenchSpots(int count, List<float> taken)
        {
            GameObject bench = GameObject.Find("RestBench");
            if (bench == null)
            {
                BorrowedLightMod.Instance.LogWarn("Waiting in Dirtmouth: no bench found; right of the well instead");
                return WellSpots(count, taken);
            }
            Vector3 b = bench.transform.position;
            float? street = FigureBuilder.FloorBelow(new Vector2(b.x, b.y + 4f), 12f);
            return StreetSpots(b.x, street ?? b.y - 1f, 0.5f, FirstStep, LastStep, bothSides: true, count, taken);
        }

        /// <summary>
        /// Spots on the open street right of the well the Knight comes home by: 4 units right of it,
        /// then 1.5 further for each more, at the street's height (0.9.63: fixed, as 0.9.62's search
        /// found no ground it trusted there and its fallback, this spot, looked right in play).
        /// </summary>
        private static List<Vector3> WellSpots(int count, List<float> taken)
        {
            TransitionPoint well = Object.FindObjectsOfType<TransitionPoint>().FirstOrDefault(t => t.gameObject.name == LoopChain.HubReturnGate);
            if (well != null)
            {
                // The well's gate is down its shaft, so the street's height comes from the bench's.
                GameObject bench = GameObject.Find("RestBench");
                float? street = bench != null ? FigureBuilder.FloorBelow(new Vector2(bench.transform.position.x, bench.transform.position.y + 4f), 12f) : null;
                float streetY = street ?? well.transform.position.y;
                var spots = new List<Vector3>();
                float x = well.transform.position.x + WellRight;
                while (spots.Count < count)
                {
                    if (!taken.Any(t => Mathf.Abs(t - x) < 1f)) spots.Add(new Vector3(x, streetY + 1f, 0f));
                    x += 1.5f;
                }
                return spots;
            }

            BorrowedLightMod.Instance.LogWarn($"Waiting in Dirtmouth: no {LoopChain.HubReturnGate} (the well) found; beside the Knight instead");
            Vector3 hero = HeroController.instance != null ? HeroController.instance.transform.position : Vector3.zero;
            var result = new List<Vector3>();
            for (int i = 0; i < count; i++) result.Add(hero + new Vector3(3f + 1.5f * i, 0.5f, 0f));
            return result;
        }

        /// <summary>
        /// Spots on the street (floor within tolerance of streetY), from first to last units right of
        /// originX (and then left, if bothSides), each clear of every standing figure (anyone with a
        /// conversation), every door, and the spots already used.
        /// </summary>
        private static List<Vector3> StreetSpots(float originX, float streetY, float tolerance, float first, float last, bool bothSides, int count, List<float> taken)
        {
            var result = new List<Vector3>();
            var blockers = new List<float>(taken);
            foreach (PlayMakerFSM f in Object.FindObjectsOfType<PlayMakerFSM>())
                if (f.FsmName == "npc_control" && f.gameObject.activeInHierarchy) blockers.Add(f.transform.position.x);
            foreach (TransitionPoint t in Object.FindObjectsOfType<TransitionPoint>())
                blockers.Add(t.transform.position.x);

            IEnumerable<float> Steps()
            {
                for (float d = first; d <= last; d += 0.5f) yield return d;
                if (bothSides) for (float d = first; d <= last; d += 0.5f) yield return -d;
            }
            foreach (float d in Steps())
            {
                if (result.Count == count) break;
                float x = originX + d;
                if (blockers.Any(bx => Mathf.Abs(bx - x) < Clearance)) continue;
                float? floor = FigureBuilder.FloorBelow(new Vector2(x, streetY + 4f), 12f);
                if (!floor.HasValue || Mathf.Abs(floor.Value - streetY) > tolerance) continue;
                result.Add(new Vector3(x, floor.Value + 1f, 0f));
                blockers.Add(x);
            }
            while (result.Count < count)
            {
                BorrowedLightMod.Instance.LogWarn($"Waiting in Dirtmouth: no clear spot near x {originX:0.0}; just right of it");
                result.Add(new Vector3(originX + first + 1.5f * result.Count, streetY + 1f, 0f));
            }
            return result;
        }

        /// <summary>A walked-past ability's price: MissedAbilityPrice plus MissedAbilityPerLoop for each loop.</summary>
        private static int Price(int loop) => BorrowedLightMod.GS.MissedAbilityPrice + BorrowedLightMod.GS.MissedAbilityPerLoop * loop;

        /// <summary>A walked-past ability joins the waiting list, priced by the loop it was missed in. Its price.</summary>
        private static int Wait(string placement, int loop)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (!ls.WaitingAbilities.Contains(placement)) ls.WaitingAbilities.Add(placement);
            if (!ls.WaitingPrices.TryGetValue(placement, out int price))
            {
                price = Price(loop);
                ls.WaitingPrices[placement] = price;
            }
            return price;
        }

        private static AbstractPlacement Find(string name) =>
            Ref.Settings.GetPlacements().FirstOrDefault(p => p.Name == name);

        /// <summary>An item's name as a player would say it: Isma's_Tear -> Isma's Tear.</summary>
        private static string Display(string itemName) => itemName.Replace('_', ' ');
    }
}
