using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DeityRun.Rewards;
using ItemChanger;
using ItemChanger.Internal;
using ItemChanger.Locations;
using ItemChanger.UIDefs;
using ItemChanger.Util;
using UnityEngine;

namespace DeityRun.Guardians
{
    /// <summary>
    /// A fallen guardian leaves one pickup, together with the guardian's offer (3 charms, one tier
    /// up; see Caches): +1 charm notch (odd loops and the echo; the Excess only loops 1, 5, 9 and the echo), a Grimmchild level (loops 2 and 4,
    /// which take it from level 2 to its highest, 4), or Pale Ore (the other even loops: 6, 8, 10).
    ///
    /// It appears in the arena a moment after the guardian falls. If the Knight leaves without it,
    /// or the mod missed the fall, it's waiting for them in Dirtmouth instead.
    /// </summary>
    internal static class GuardianRewards
    {
        private const string Prefix = "DeityRun_Guardian_L";
        private const float SettleSeconds = 2.5f;     // let the death animation and Geo burst finish
        private const float MaxGroundWait = 8f;

        /// <summary>The usual schedule: odd loops and the echo (7 in a run).</summary>
        public static bool NormallyGivesNotch(int loop) => loop % 2 == 1 || loop == Generation.LoopPlans.RunLoops;

        /// <summary>
        /// The Excess gets half (0.9.23): loops 1, 5 and 9 and the echo, 4 in a run. Its other odd
        /// loops (3, 7, 11) give Pale Ore instead.
        /// </summary>
        public static bool GivesNotch(int loop) => Blessings.BlessingRules.Current?.Id == "Excess"
            ? loop % 4 == 1 || loop == Generation.LoopPlans.RunLoops
            : NormallyGivesNotch(loop);
        public static bool GivesGrowth(int loop) => !NormallyGivesNotch(loop) && loop <= 4;

        /// <summary>The headline reward, as the log names it.</summary>
        public static string RewardName(int loop) =>
            GivesNotch(loop) ? "+1 notch" : GivesGrowth(loop) ? "Grimmchild grows" : "Pale Ore";

        public static void SpawnInArena(int loop)
        {
            if (DeityRunMod.LS.GuardianRewardSpawned.Contains(loop)) return;
            GameManager.instance.StartCoroutine(SpawnWhenGrounded(loop, LoopChain.GuardianScene, SettleSeconds));
        }

        /// <summary>Arriving in Dirtmouth at the end of a loop: hand over anything the arena didn't.</summary>
        public static void OnReturnHome(int loop)
        {
            // Home without beating it (0.4.4 found a way round False Knight): no reward.
            if (!DeityRunMod.LS.GuardianDefeated && !DeityRunMod.LS.GuardianRewardSpawned.Contains(loop))
            {
                DeityRunMod.Instance.LogWarn($"Back home from loop {loop} without beating its guardian: no reward");
                return;
            }
            AbstractPlacement existing = Placement(loop);
            if (!DeityRunMod.LS.GuardianRewardSpawned.Contains(loop) || existing == null)
            {
                GameManager.instance.StartCoroutine(SpawnWhenGrounded(loop, LoopChain.HubScene, 0.5f));
                return;
            }

            List<AbstractItem> left = existing.Items.Where(i => !i.IsObtained()).ToList();
            if (left.Count == 0) return;
            DeityRunMod.Instance.Log($"Loop {loop}'s guardian reward was left behind; it followed you home");
            GameManager.instance.StartCoroutine(Respawn(existing, left));
        }

        private static IEnumerator SpawnWhenGrounded(int loop, string scene, float settle)
        {
            yield return new WaitForSeconds(settle);
            yield return WaitForGround();
            if (GameManager.instance.sceneName != scene) yield break;   // left first: Dirtmouth has it
            if (DeityRunMod.LS.GuardianRewardSpawned.Contains(loop)) yield break;
            Spawn(loop, scene);
        }

        private static IEnumerator Respawn(AbstractPlacement placement, List<AbstractItem> items)
        {
            yield return new WaitForSeconds(0.5f);
            yield return WaitForGround();
            Place(placement, items, HeroController.instance.transform.position);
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

        private static void Spawn(int loop, string scene)
        {
            LocalSettings ls = DeityRunMod.LS;
            Vector3 at = HeroController.instance.transform.position;
            // In the arena, a fixed spot in the middle of its floor (0.9.17): beside the Knight, the
            // offer's charms could land in awkward places. At home, beside the Knight as before.
            if (scene == LoopChain.GuardianScene) at = ArenaCenter(at);

            var items = new List<AbstractItem>();
            if (GivesNotch(loop)) items.Add(Finder.GetItem(ItemNames.Charm_Notch));
            else if (GivesGrowth(loop)) items.Add(GrimmchildGrowthItem.Make());
            else items.Add(Finder.GetItem(ItemNames.Pale_Ore));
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

            Place(p, p.Items, at);
            DeityRunMod.Instance.Log($"Guardian reward for loop {loop} in {scene}: {string.Join(", ", p.Items.Select(i => i.name))}" +
                (offer != null ? $" ({string.Join(", ", offer)})" : ""));
        }

        /// <summary>
        /// The loop's ability, if it was walked past (0.4.5: Right Mantis Claw was skipped, and the
        /// next loops are generated as if you have it). It waits beside you in Dirtmouth, a little
        /// apart from the guardian's reward, the same way that reward follows you home.
        /// </summary>
        public static void AbilityFollowsHome(int loop, string abilityLocation)
        {
            if (abilityLocation == null) return;
            AbstractPlacement p = Ref.Settings.GetPlacements().FirstOrDefault(x => x.Name == abilityLocation);
            if (p == null) return;
            List<AbstractItem> left = p.Items.Where(i => !i.IsObtained()).ToList();
            if (left.Count == 0) return;
            DeityRunMod.Instance.Log($"Loop {loop}'s ability ({string.Join(", ", left.Select(i => i.name))}) was walked past; it followed you home");
            GameManager.instance.StartCoroutine(RespawnBeside(p, left, 2.5f));
        }

        private static IEnumerator RespawnBeside(AbstractPlacement placement, List<AbstractItem> items, float dx)
        {
            yield return new WaitForSeconds(0.5f);
            yield return WaitForGround();
            Vector3 hero = HeroController.instance.transform.position;
            // Toward open floor: whichever side has more room before a wall.
            RaycastHit2D right = Physics2D.Raycast(hero, Vector2.right, 6f, 1 << 8);
            RaycastHit2D left = Physics2D.Raycast(hero, Vector2.left, 6f, 1 << 8);
            float rightRoom = right.collider != null ? right.distance : 6f;
            float leftRoom = left.collider != null ? left.distance : 6f;
            float x = rightRoom >= leftRoom ? hero.x + Mathf.Min(dx, rightRoom - 0.8f) : hero.x - Mathf.Min(dx, leftRoom - 0.8f);
            Place(placement, items, new Vector3(x, hero.y, hero.z));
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
                DeityRunMod.Instance.Log($"Guardian reward: no floor at the middle of the arena (x {centerX:0.0}, from {how}); placed beside the Knight");
                return hero;
            }
            DeityRunMod.Instance.Log($"Guardian reward: placed at the middle of the arena, x {centerX:0.0} (from {how}); the Knight was at x {hero.x:0.0}");
            return new Vector3(centerX, floor.point.y + above, hero.z);
        }

        private static void Place(AbstractPlacement p, IEnumerable<AbstractItem> items, Vector3 at)
        {
            var info = new ContainerInfo(Container.Shiny, p, items, FlingType.DirectDeposit);
            GameObject shiny = ShinyUtility.MakeNewMultiItemShiny(info);
            shiny.transform.position = new Vector3(at.x, at.y, shiny.transform.position.z);
            shiny.SetActive(true);
        }

        private static AbstractPlacement Placement(int loop) =>
            Ref.Settings.GetPlacements().FirstOrDefault(p => p.Name == Prefix + loop);

        /// <summary>
        /// Grimmchild's level: 2 when first found (ItemChanger's Grimmchild2), +1 for each of loops 2
        /// and 4's guardians beaten, up to 4. Levels earned before finding Grimmchild apply when it's found.
        /// Called on every room change, so it catches up whenever Grimmchild arrives.
        /// </summary>
        public static void ApplyGrimmchild()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || !pd.GetBool(nameof(PlayerData.gotCharm_40))) return;
            int target = Mathf.Min(4, 2 + DeityRunMod.LS.GrimmchildGrowth);
            if (pd.GetInt(nameof(PlayerData.grimmChildLevel)) < target)
                pd.SetInt(nameof(PlayerData.grimmChildLevel), target);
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
                name = "DeityRun_Grimmchild_Growth",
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
            DeityRunMod.LS.GrimmchildGrowth++;
            GuardianRewards.ApplyGrimmchild();
            DeityRunMod.Instance.Log($"Grimmchild growth now {DeityRunMod.LS.GrimmchildGrowth}" +
                (PlayerData.instance.GetBool(nameof(PlayerData.gotCharm_40)) ? "" : " (applies once Grimmchild is found)"));
        }
    }
}
