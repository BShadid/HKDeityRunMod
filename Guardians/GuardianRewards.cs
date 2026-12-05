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
    /// up; see Caches): +1 charm notch (odd loops and the echo), a Grimmchild level (loops 2 and 4,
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

        public static bool GivesNotch(int loop) => loop % 2 == 1 || loop == Generation.LoopPlans.RunLoops;
        public static bool GivesGrowth(int loop) => !GivesNotch(loop) && loop <= 4;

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

            var items = new List<AbstractItem>();
            if (GivesNotch(loop)) items.Add(Finder.GetItem(ItemNames.Charm_Notch));
            else if (GivesGrowth(loop)) items.Add(GrimmchildGrowthItem.Make());
            else items.Add(Finder.GetItem(ItemNames.Pale_Ore));
            if (ls.GuardianOfferByLoop.TryGetValue(loop, out List<string> offer) && offer.Count > 0)
                items.Add(CacheItem.Make($"L{loop}G", "Guardian's Offer", new List<string>(offer)));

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
