using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Rewards;
using ItemChanger;
using ItemChanger.Internal;
using ItemChanger.Locations;
using ItemChanger.UIDefs;
using ItemChanger.Util;
using UnityEngine;

namespace BorrowedLight.Guardians
{
    /// <summary>
    /// A fallen guardian leaves one pickup, together with the guardian's offer (3 charms, one tier
    /// up; see Caches): +1 charm notch (odd loops and the echo; the Excess only loops 1, 5, 9 and the echo), a Grimmchild level (loops 2 and 4,
    /// which take it from level 2 to its highest, 4; Pale Ore without Grimmchild, 0.9.223), or Pale Ore
    /// (the other even loops: 6, 8, 10).
    ///
    /// It appears in the arena a moment after the guardian falls. If the Knight leaves without it,
    /// or the mod missed the fall, it's waiting for them in Dirtmouth instead, right of the well.
    /// </summary>
    internal static class GuardianRewards
    {
        private const string Prefix = "BorrowedLight_Guardian_L";
        private const float SettleSeconds = 2.5f;     // let the death animation and Geo burst finish
        private const float MaxGroundWait = 8f;

        /// <summary>The usual schedule: odd loops and the echo (7 in a run).</summary>
        public static bool NormallyGivesNotch(int loop) => loop % 2 == 1 || loop == Generation.LoopPlans.RunLoops;

        /// <summary>
        /// The Excess gets half (0.9.23): loops 1, 5 and 9 and the echo, 4 in a run. Its other odd
        /// loops (3, 7, 11) give Pale Ore instead.
        /// </summary>
        public static bool GivesNotch(int loop) => loop > Generation.LoopPlans.RunLoops ? false   // past the last: Pale Ore (0.9.70)
            : Blessings.BlessingRules.Current?.Id == "Excess"
            ? loop % 4 == 1 || loop == Generation.LoopPlans.RunLoops
            : NormallyGivesNotch(loop);
        /// <summary>Loops 2 and 4, with Grimmchild owned as the guardian falls; without it, Pale Ore (0.9.223).</summary>
        public static bool GivesGrowth(int loop) => !NormallyGivesNotch(loop) && loop <= 4
            && PlayerData.instance != null && PlayerData.instance.GetBool(nameof(PlayerData.gotCharm_40));

        /// <summary>
        /// 0.9.231: the Excess's guardians that would have given a notch (loops 3, 7, 11) give a Charm
        /// Token instead of Pale Ore (GS.ExcessCharmTokens).
        /// </summary>
        public static bool GivesToken(int loop) => BorrowedLightMod.GS.ExcessCharmTokens && Blessings.BlessingRules.Current?.Id == "Excess"
            && loop <= Generation.LoopPlans.RunLoops && NormallyGivesNotch(loop) && !GivesNotch(loop);

        /// <summary>The headline reward, as the log names it.</summary>
        public static string RewardName(int loop) =>
            (GivesNotch(loop) ? "+1 notch" : GivesGrowth(loop) ? "Grimmchild grows" : GivesToken(loop) ? "a Charm Token" : "Pale Ore") + (DreamerSeal.Due(loop) ? ", a Dreamer's seal" : "");

        public static void SpawnInArena(int loop)
        {
            if (BorrowedLightMod.LS.GuardianRewardSpawned.Contains(loop)) return;
            GameManager.instance.StartCoroutine(SpawnWhenGrounded(loop, LoopChain.GuardianScene, SettleSeconds));
        }

        /// <summary>
        /// Arriving in Dirtmouth at the end of a loop: anything the arena didn't hand over waits to
        /// the right of the well (0.9.62; it used to land beside the Knight as they came up out of it),
        /// every visit until taken.
        /// </summary>
        public static void OnReturnHome(int loop)
        {
            // Home without beating it (0.4.4 found a way round False Knight): no reward.
            if (!BorrowedLightMod.LS.GuardianDefeated && !BorrowedLightMod.LS.GuardianRewardSpawned.Contains(loop))
            {
                BorrowedLightMod.Instance.LogWarn($"Back home from loop {loop} without beating its guardian: no reward");
                return;
            }
            AbstractPlacement existing = Placement(loop);
            if (!BorrowedLightMod.LS.GuardianRewardSpawned.Contains(loop) || existing == null)
                existing = Make(loop, MissedAbilities.Nowhere, Vector3.zero);
            else if (SceneOf(existing) == LoopChain.HubScene)
                return;   // an older save's, made in Dirtmouth: ItemChanger puts it out itself

            if (existing.Items.All(i => i.IsObtained())) return;
            MissedAbilities.WaitForGuardian(existing.Name);
            BorrowedLightMod.Instance.Log($"Loop {loop}'s guardian reward wasn't taken in the arena; it waits right of the well in Dirtmouth");
        }

        /// <summary>The scene a placement's location is in, by reflection (null if it can't tell).</summary>
        private static string SceneOf(AbstractPlacement p)
        {
            object location = p.GetType().GetField("Location")?.GetValue(p) ?? p.GetType().GetProperty("Location")?.GetValue(p, null);
            return (location as AbstractLocation)?.sceneName;
        }

        private static IEnumerator SpawnWhenGrounded(int loop, string scene, float settle)
        {
            yield return new WaitForSeconds(settle);
            yield return WaitForGround();
            if (GameManager.instance.sceneName != scene) yield break;   // left first: Dirtmouth has it
            if (BorrowedLightMod.LS.GuardianRewardSpawned.Contains(loop)) yield break;
            Spawn(loop, scene);
        }

        private static IEnumerator WaitForGround()
        {
            float waited = 0f;
            while (waited < MaxGroundWait)
            {
                HeroController hero = HeroController.instance;
                if (hero != null && hero.cState.onGround && !hero.cState.transitioning) yield break;
                waited += Time.deltaTime;
                yield return null;
            }
        }

        /// <summary>In the arena, a fixed spot in the middle of its floor (0.9.17): beside the Knight, the offer's charms could land in awkward places.</summary>
        private static void Spawn(int loop, string scene)
        {
            Vector3 at = ArenaCenter(HeroController.instance.transform.position);
            AbstractPlacement p = Make(loop, scene, at);
            Place(p, p.Items, at);
        }

        /// <summary>The loop's guardian reward as a placement: its headline item and the guardian's offer.</summary>
        private static AbstractPlacement Make(int loop, string scene, Vector3 at)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            var items = new List<AbstractItem>();
            if (GivesNotch(loop)) items.Add(Finder.GetItem(ItemNames.Charm_Notch));
            else if (GivesGrowth(loop)) items.Add(GrimmchildGrowthItem.Make());
            else if (GivesToken(loop)) items.Add(Blessings.CharmTokenItem.Make());
            else items.Add(Finder.GetItem(ItemNames.Pale_Ore));
            if (DreamerSeal.Due(loop)) items.Add(DreamerSeal.Make(ls.RunSeed));
            if (ls.GuardianOfferByLoop.TryGetValue(loop, out List<string> offer) && offer.Count > 0)
                items.Add(CacheItem.Make($"L{loop}G", "Guardian's Offer", new List<string>(offer), Blessings.BlessingRules.OfferPicks));

            var location = new CoordinateLocation
            {
                name = Prefix + loop,
                sceneName = scene,
                x = at.x,
                y = at.y,
                elevation = 0f,
                flingType = FlingType.DirectDeposit,
            };
            AbstractPlacement p = location.Wrap();
            p.Add(items.Where(i => i != null));
            ItemChangerMod.AddPlacements(new[] { p }, PlacementConflictResolution.Replace);
            ls.GuardianRewardSpawned.Add(loop);
            BorrowedLightMod.Instance.Log($"Guardian reward for loop {loop} in {scene}: {string.Join(", ", p.Items.Select(i => i.name))}" +
                (offer != null ? $" ({string.Join(", ", offer)})" : ""));
            return p;
        }

        private const int Terrain = 1 << 8;

        /// <summary>
        /// The middle of the arena's floor, at the Knight's level. The arena is the camera's lock area
        /// the Knight stands in (bosses keep the camera inside theirs), the smallest if several; failing
        /// that, the span of floor between the walls either side of the Knight. The spot must have
        /// floor under it near the Knight's own floor, or the reward stays beside the Knight.
        /// </summary>
        private static Vector3 ArenaCenter(Vector3 hero)
        {
            float centerX = hero.x;
            string how = "beside the Knight";
            Bounds? arena = null;
            float spanMin = hero.x - 15f, spanMax = hero.x + 15f, top = hero.y + 10f;
            foreach (CameraLockArea area in Object.FindObjectsOfType<CameraLockArea>())
            {
                Collider2D c = area.GetComponent<Collider2D>();
                if (c == null) continue;
                Bounds b = c.bounds;
                if (b.min.x > hero.x || b.max.x < hero.x || b.min.y > hero.y || b.max.y < hero.y) continue;
                if (arena == null || b.size.x * b.size.y < arena.Value.size.x * arena.Value.size.y) arena = b;
            }
            if (arena != null)
            {
                centerX = arena.Value.center.x;
                how = $"the camera's lock area ({arena.Value.min.x:0.0} to {arena.Value.max.x:0.0})";
                spanMin = arena.Value.min.x; spanMax = arena.Value.max.x; top = arena.Value.max.y;
            }
            else
            {
                Vector2 waist = new Vector2(hero.x, hero.y);
                RaycastHit2D right = Physics2D.Raycast(waist, Vector2.right, 40f, Terrain);
                RaycastHit2D left = Physics2D.Raycast(waist, Vector2.left, 40f, Terrain);
                if (right.collider != null && left.collider != null)
                {
                    centerX = (right.point.x + left.point.x) / 2f;
                    how = $"the floor between the walls ({left.point.x:0.0} to {right.point.x:0.0})";
                    spanMin = left.point.x; spanMax = right.point.x;
                }
            }

            // Stand it on the floor at the same height above it as the Knight stands.
            RaycastHit2D heroFloor = Physics2D.Raycast(hero, Vector2.down, 6f, Terrain);
            float above = heroFloor.collider != null ? hero.y - heroFloor.point.y : 0.5f;
            Vector2 from = new Vector2(centerX, hero.y + 1.5f);
            RaycastHit2D floor = Physics2D.OverlapPoint(from, Terrain) == null
                ? Physics2D.Raycast(from, Vector2.down, 8f, Terrain) : default;
            float heroFloorY = heroFloor.collider != null ? heroFloor.point.y : hero.y - above;
            if (floor.collider == null || Mathf.Abs(floor.point.y - heroFloorY) > 4f)
            {
                // 0.9.218: an arena of platforms (Flukemarm's): the lowest floor wide enough to lay the
                // offer's choices out on, rather than the narrow perch the Knight stands on.
                Vector3? wide = LowestWideFloor(spanMin, spanMax, top, above, hero.z, out string where);
                if (wide.HasValue)
                {
                    BorrowedLightMod.Instance.Log($"Guardian reward: no floor at the middle of the arena (x {centerX:0.0}, from {how}); placed on {where}");
                    return wide.Value;
                }
                BorrowedLightMod.Instance.Log($"Guardian reward: no floor at the middle of the arena (x {centerX:0.0}, from {how}), nor a wide one below; placed beside the Knight");
                return hero;
            }
            BorrowedLightMod.Instance.Log($"Guardian reward: placed at the middle of the arena, x {centerX:0.0} (from {how}); the Knight was at x {hero.x:0.0}");
            return new Vector3(centerX, floor.point.y + above, hero.z);
        }

        private const float WideEnough = 6f;   // three choices 1.6 apart, with room either side

        /// <summary>
        /// The lowest stretch of level floor across the arena at least WideEnough long: straight down
        /// from its top every half unit, runs of hits at the same height. Its middle, at the Knight's
        /// height above the floor.
        /// </summary>
        private static Vector3? LowestWideFloor(float minX, float maxX, float top, float above, float z, out string where)
        {
            where = null;
            const float step = 0.5f;
            var hits = new List<(float x, float y)>();
            for (float x = minX + 0.5f; x <= maxX - 0.5f; x += step)
            {
                Vector2 from = new Vector2(x, top - 0.5f);
                if (Physics2D.OverlapPoint(from, Terrain) != null) { hits.Add((x, float.NaN)); continue; }
                RaycastHit2D h = Physics2D.Raycast(from, Vector2.down, 80f, Terrain);
                hits.Add((x, h.collider != null ? h.point.y : float.NaN));
            }
            (float x0, float x1, float y)? best = null;
            int i = 0;
            while (i < hits.Count)
            {
                if (float.IsNaN(hits[i].y)) { i++; continue; }
                int j = i;
                while (j + 1 < hits.Count && !float.IsNaN(hits[j + 1].y) && Mathf.Abs(hits[j + 1].y - hits[i].y) < 0.3f) j++;
                float x0 = hits[i].x, x1 = hits[j].x;
                if (x1 - x0 >= WideEnough && (best == null || hits[i].y < best.Value.y)) best = (x0, x1, hits[i].y);
                i = j + 1;
            }
            if (best == null) return null;
            float mid = (best.Value.x0 + best.Value.x1) / 2f;
            where = $"the lowest wide floor, {best.Value.x0:0.0} to {best.Value.x1:0.0} at height {best.Value.y:0.0}";
            return new Vector3(mid, best.Value.y + above, z);
        }

        internal static void Place(AbstractPlacement p, IEnumerable<AbstractItem> items, Vector3 at, Cost cost = null)
        {
            // A cost (a walked-past ability's price, 0.9.92) makes the pickup ask before it gives.
            var info = new ContainerInfo(Container.Shiny, p, items, FlingType.DirectDeposit, cost);
            GameObject shiny = ShinyUtility.MakeNewMultiItemShiny(info);
            shiny.transform.position = new Vector3(at.x, at.y, shiny.transform.position.z);
            shiny.SetActive(true);
        }

        private static AbstractPlacement Placement(int loop) =>
            Ref.Settings.GetPlacements().FirstOrDefault(p => p.Name == Prefix + loop);

        /// <summary>
        /// The Grimmchild by the Knight, made again so it reads its new level now (0.9.94): a copy of it
        /// in its place, the old one gone. Mitosis twins are left be (they go at the next room).
        /// </summary>
        public static void RemakeGrimmchild()
        {
            foreach (PlayMakerFSM fsm in Object.FindObjectsOfType<PlayMakerFSM>())
            {
                GameObject g = fsm?.gameObject;
                if (g == null || fsm.FsmName != "Control" || !g.name.StartsWith("Grimmchild") || g.name.Contains("Mitosis")) continue;
                GameObject copy = Object.Instantiate(g, g.transform.parent);
                copy.name = g.name;
                copy.transform.position = g.transform.position;
                Object.Destroy(g);
                BorrowedLight.Blessings.DevouringSwarm.OnMade(copy, 0);   // asleep, it stays out of sight (0.9.128)
                BorrowedLightMod.Instance.Log($"Grimmchild grows now: {g.name} made again at level {PlayerData.instance.GetInt(nameof(PlayerData.grimmChildLevel))}");
                return;
            }
            BorrowedLightMod.Instance.Log("Grimmchild grows: no Grimmchild by the Knight to remake (it'll be grown in the next room)");
        }

        /// <summary>
        /// The run's Grimmchild level: 2 when first found (ItemChanger's Grimmchild2), +1 for each of
        /// loops 2 and 4's guardians beaten, up to 4 (+1 for Troupe Master Grimm); under Devouring
        /// Swarm, while any Grimmchild is starved, at least the best they reached before starving.
        /// </summary>
        internal static int FullLevel()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            int full = Mathf.Min(4, 2 + ls.GrimmchildGrowth + TroupeBonus());
            if (BorrowedLight.Blessings.DevouringSwarm.Active && ls.SwarmGrimmLost > 0)
                full = Mathf.Max(full, Mathf.Min(4, ls.SwarmGrimmBest));
            return full;
        }

        /// <summary>
        /// One Grimmchild's level (0.9.113): 0 the one by the Knight, 1 its Mitosis twin. Each starving
        /// takes a level of its own while it has one to spare (0.9.128: down to 2, the last that
        /// hunts; starving there it curls up asleep instead), the other keeping its own.
        /// </summary>
        internal static int ChildLevel(int slot)
        {
            int full = FullLevel();
            if (!BorrowedLight.Blessings.DevouringSwarm.Active) return full;
            return Mathf.Max(Mathf.Min(2, full), full - BorrowedLight.Blessings.DevouringSwarm.Down(slot));
        }

        /// <summary>The save's level: the Grimmchild by the Knight's.</summary>
        internal static int TargetLevel() => ChildLevel(0);

        /// <summary>
        /// Troupe Master Grimm beaten in his tent (0.9.109): Grimmchild grows a level for it, as in
        /// the base game, on top of the guardians' growth (still no higher than 4). Beat him early and
        /// the child is stronger early. From 0.9.120 by the run's own record of his fall
        /// (`TroupeMasterBeaten`, Hub.GrimmTent): the game marks him killed as his fight begins.
        /// </summary>
        internal static int TroupeBonus() => BorrowedLightMod.LS != null && BorrowedLightMod.LS.TroupeMasterBeaten && !Hub.GrimmTent.AwaitingSnap ? 1 : 0;

        /// <summary>Troupe Master Grimm's fall counts now, with no snap to wait for: Grimmchild grows there and then.</summary>
        internal static void TroupeMasterFell()
        {
            if (!ApplyGrimmchild()) return;
            BorrowedLightMod.Instance.Log("Grimmchild grows with Troupe Master Grimm's fall");
            RemakeGrimmchild();
        }

        /// <summary>
        /// 0.9.299: he snaps his fingers. The level is the run's from here; the game's own "LEVEL UP 2",
        /// sent to the Grimmchild by the Knight right after, makes it show. Its Mitosis twin is told too.
        /// </summary>
        internal static void TroupeMasterSnapped()
        {
            ApplyGrimmchild();
            BorrowedLightMod.Instance.Log($"Grimmchild grows as Troupe Master Grimm snaps his fingers (level {PlayerData.instance.GetInt(nameof(PlayerData.grimmChildLevel))})");
            foreach (BorrowedLight.Blessings.BroodMitosis.Twin t in Object.FindObjectsOfType<BorrowedLight.Blessings.BroodMitosis.Twin>())
            {
                if (t == null || t.kind == null || !t.kind.Contains("Grimmchild")) continue;
                PlayMakerFSM f = t.GetComponents<PlayMakerFSM>().FirstOrDefault(m => m.FsmName == "Control");
                if (f != null && f.enabled) f.SendEvent("LEVEL UP 2");
            }
        }

        /// <summary>
        /// Grimmchild's level, set to the run's (TargetLevel). Called on every room change, so it
        /// catches up whenever Grimmchild arrives. From 0.9.108 the run owns the level outright, down
        /// as well as up: 0.9.107's save held 5 (Carefree Melody's number, set by the game, not the
        /// mod), which the child's machine doesn't know; it flew as level 1 and shot flameballs of 0
        /// damage, never hungered, and loop 2's growth was skipped. Returns whether it changed.
        /// </summary>
        public static bool ApplyGrimmchild()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight || !pd.GetBool(nameof(PlayerData.gotCharm_40))) return false;
            int now = pd.GetInt(nameof(PlayerData.grimmChildLevel));
            int target = TargetLevel();
            if (now == target) return false;
            settingLevel = true;
            try { pd.SetInt(nameof(PlayerData.grimmChildLevel), target); }
            finally { settingLevel = false; }
            if (now > 4 || now < 1) BorrowedLightMod.Instance.LogWarn($"Grimmchild: its level read {now}; set to the run's {target}");
            else BorrowedLightMod.Instance.Log($"Grimmchild: level {now} -> {target} (growth {BorrowedLightMod.LS.GrimmchildGrowth}" +
                (TroupeBonus() > 0 ? ", +1 for Troupe Master Grimm" : "") + (target < FullLevel() ? ", a level down for hunger" : "") + ")");
            return true;
        }

        /// <summary>
        /// The Grimmchild by the Knight reads its level only as it's made: once settled ("Follow"),
        /// if the level it flies at isn't the save's, it's made again (0.9.108; so a level put right
        /// on a room change shows at once, whichever came first, the change or the child).
        /// </summary>
        public static void CheckGrimmchild()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight || HeroController.instance == null) return;
            if (!pd.GetBool(nameof(PlayerData.equippedCharm_40))) return;
            int level = pd.GetInt(nameof(PlayerData.grimmChildLevel));
            // The one found last time, while it lasts (0.9.131: every machine in the room was looked
            // through once a second for it).
            if (knownChild == null || !knownChild.gameObject.activeInHierarchy)
            {
                knownChild = null;
                foreach (PlayMakerFSM fsm in Object.FindObjectsOfType<PlayMakerFSM>())
                {
                    if (fsm == null || fsm.FsmName != "Control") continue;
                    string n = fsm.gameObject.name;
                    if (n.StartsWith("Grimmchild") && !n.Contains("Mitosis")) { knownChild = fsm; break; }
                }
            }
            foreach (PlayMakerFSM fsm in knownChild != null ? new[] { knownChild } : new PlayMakerFSM[0])
            {
                GameObject g = fsm.gameObject;
                if (fsm.ActiveStateName != "Follow") return;
                HutongGames.PlayMaker.FsmInt flying = fsm.FsmVariables.IntVariables.FirstOrDefault(v => v.Name == "Grimm Level");
                if (flying == null || flying.Value == level) return;
                // Never round and round: if a remake doesn't take (something answering for the
                // save with another level), it's said once and left.
                string scene = GameManager.instance != null ? GameManager.instance.sceneName : "";
                if (remakeScene != scene) { remakeScene = scene; remakes = 0; }
                if (++remakes > 2)
                {
                    if (remakes == 3) BorrowedLightMod.Instance.LogWarn($"Grimmchild: still flying at level {flying.Value} after being made again at {level}; left as it is in {scene}");
                    return;
                }
                BorrowedLightMod.Instance.Log($"Grimmchild: flying at level {flying.Value}, the save says {level}; made again");
                RemakeGrimmchild();
                return;
            }
        }

        private static PlayMakerFSM knownChild;
        private static string remakeScene;
        private static int remakes;
        private static bool settingLevel;
        private static readonly HashSet<string> levelTold = new HashSet<string>();

        /// <summary>
        /// In a Borrowed Light run, nothing but the run sets Grimmchild's level (0.9.108): anything else that
        /// tries (the Troupe's tent, another mod) is kept to the run's level, and logged once with
        /// where it came from, so whatever set 5 in 0.9.107's save can be found.
        /// </summary>
        public static void HookGrimmLevel()
        {
            Modding.ModHooks.SetPlayerIntHook += (name, value) =>
            {
                if (name != nameof(PlayerData.grimmChildLevel) || settingLevel) return value;
                PlayerData pd = PlayerData.instance;
                LocalSettings ls = BorrowedLightMod.LS;
                if (pd == null || ls == null || !ls.IsBorrowedLight || !pd.GetBool(nameof(PlayerData.gotCharm_40))) return value;
                int want = TargetLevel();
                if (value == want) return value;
                string scene = GameManager.instance != null ? GameManager.instance.sceneName : "?";
                if (levelTold.Add($"{value}@{scene}"))
                    BorrowedLightMod.Instance.LogWarn($"Grimmchild: something set its level to {value} in {scene}; kept at the run's {want}. From: {Caller()}");
                return want;
            };
        }

        /// <summary>The methods that led here, past the hook itself, for the log.</summary>
        private static string Caller()
        {
            try
            {
                var frames = new System.Diagnostics.StackTrace(1, false).GetFrames() ?? new System.Diagnostics.StackFrame[0];
                var names = frames.Select(f => f.GetMethod()).Where(m => m != null && m.DeclaringType != null)
                    .Select(m => $"{m.DeclaringType.Name}.{m.Name}")
                    .Where(n => !n.StartsWith("GuardianRewards") && !n.StartsWith("ModHooks") && !n.StartsWith("<"))
                    .Take(6);
                return string.Join(" < ", names.ToArray());
            }
            catch { return "?"; }
        }
    }

    /// <summary>
    /// A Dreamer's seal (0.9.114): left by one guardian partway through the run (GS.DreamerLoop, loop
    /// 6 of 12), with its usual reward. Breaking it infects the Crossroads, as the first Dreamer does
    /// in the base game: more and fiercer foes there for the rest of the run, the well's room
    /// included. Which Dreamer is drawn from the run's seed. Only the Dreamer's own flags and the
    /// infection are set, not the rest of ItemChanger's Dreamer (Lemm leaving his shop for the
    /// fountain would empty his market stall; the count of Dreamers moves other things along).
    /// </summary>
    public class DreamerSeal : AbstractItem
    {
        public string dreamer;

        private static readonly string[] Dreamers = { "Lurien", "Monomon", "Herrah" };

        public static bool Due(int loop)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            int at = BorrowedLightMod.GS.DreamerLoop;
            return ls != null && at > 0 && loop == at && loop <= Generation.LoopPlans.RunLoops && ls.DreamerTaken == null;
        }

        public static DreamerSeal Make(int runSeed)
        {
            string who = Dreamers[new System.Random(unchecked(runSeed * 13 + 0xD4EA)).Next(Dreamers.Length)];
            UIDef ui = Finder.GetItem(who)?.UIDef?.Clone();
            if (ui is BigUIDef big)
            {
                big.descOne = new BoxedString("A seal is broken.");
                big.descTwo = new BoxedString("The Infection spreads through the Crossroads.");
            }
            return new DreamerSeal
            {
                name = "BorrowedLight_Dreamer",
                dreamer = who,
                UIDef = ui ?? new MsgUIDef
                {
                    name = new BoxedString(who),
                    shopDesc = new BoxedString("The Infection spreads through the Crossroads."),
                    sprite = new ItemChangerSprite("ShopIcons.Geo"),
                },
            };
        }

        public override void GiveImmediate(GiveInfo info)
        {
            PlayerData pd = PlayerData.instance;
            switch (dreamer)
            {
                case "Lurien": pd.SetBool(nameof(PlayerData.lurienDefeated), true); pd.SetBool(nameof(PlayerData.maskBrokenLurien), true); break;
                case "Monomon": pd.SetBool(nameof(PlayerData.monomonDefeated), true); pd.SetBool(nameof(PlayerData.maskBrokenMonomon), true); break;
                case "Herrah": pd.SetBool(nameof(PlayerData.hegemolDefeated), true); pd.SetBool(nameof(PlayerData.maskBrokenHegemol), true); break;
            }
            pd.SetBool(nameof(PlayerData.crossroadsInfected), true);
            BorrowedLightMod.LS.DreamerTaken = dreamer;
            BorrowedLightMod.Instance.Log($"Dreamer: {dreamer}'s seal broken; the Crossroads are infected from the next room on");
        }
    }

    /// <summary>An even-loop guardian's gift: Grimmchild grows (now, or once it's found).</summary>
    public class GrimmchildGrowthItem : AbstractItem
    {
        public static GrimmchildGrowthItem Make()
        {
            ISprite sprite = (Finder.GetItem(ItemNames.Grimmchild2)?.UIDef as MsgUIDef)?.sprite
                             ?? new ItemChangerSprite("ShopIcons.Geo");
            return new GrimmchildGrowthItem
            {
                name = "BorrowedLight_Grimmchild_Growth",
                UIDef = new MsgUIDef
                {
                    name = new BoxedString("Grimmchild Grows"),
                    shopDesc = new BoxedString("The flame within the child burns brighter."),
                    sprite = sprite,
                },
            };
        }

        public override void GiveImmediate(GiveInfo info)
        {
            BorrowedLightMod.LS.GrimmchildGrowth++;
            int before = PlayerData.instance.GetInt(nameof(PlayerData.grimmChildLevel));
            GuardianRewards.ApplyGrimmchild();
            // Grown now, in the arena (0.9.94): the Grimmchild by the Knight reads its level only as
            // it's made, so it's made again, a fresh copy in its place.
            if (PlayerData.instance.GetInt(nameof(PlayerData.grimmChildLevel)) > before) GuardianRewards.RemakeGrimmchild();
            BorrowedLightMod.Instance.Log($"Grimmchild growth now {BorrowedLightMod.LS.GrimmchildGrowth}" +
                (PlayerData.instance.GetBool(nameof(PlayerData.gotCharm_40)) ? "" : " (applies once Grimmchild is found)"));
        }
    }
}
