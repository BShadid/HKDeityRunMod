using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DeityRun.Generation;
using Modding;
using UnityEngine;

namespace DeityRun.Guardians
{
    /// <summary>
    /// Watches the guardian's arena for the guardian falling, then opens the way home (for a dead
    /// end or open room) and puts the guardian's reward down.
    ///
    /// Two signals, either one is enough: a PlayerData flag the game sets when the boss is beaten
    /// (checked for going from false to true, so a flag already set doesn't count), and the boss
    /// object's death. Every death in the arena is logged, so a guardian the mod misses shows up
    /// in the log with the name to add.
    /// </summary>
    internal static class GuardianTracker
    {
        private const float PollSeconds = 0.25f;

        // After the fall, the arena's battle gates are told to open. Some arenas only open them in a
        // later step of their own: Hornet Protector's open when you take the Mothwing Cloak she leaves,
        // and in a run you already have it, so that step never comes.
        private const float GateDelaySeconds = 3f;

        private static GuardianInfo current;
        private static string arenaScene;
        private static readonly List<string> watchedFlags = new List<string>();
        private static float nextPoll;
        private static int bossDeaths;
        private static bool wallsSeen;
        private static float wallsDownFor;
        private static float noneStandingFor;
        private static float nextStandingLog;

        /// <summary>
        /// In the arena: the room itself, and, for a guardian with no flag (the Watcher Knights), a
        /// fight loaded on top of it as a scene of its own (Ruins2_03_boss).
        ///
        /// Only for those: 0.8.8 counted the boss scene for every guardian, and False Knight's body
        /// "dies" each time his armour breaks (Crossroads_10_boss), so his first stagger ended the
        /// fight. Guardians with a flag go by the flag, which the game sets only when they're beaten.
        /// </summary>
        private static bool InArena(GameObject g, string scene)
        {
            if (g == null || scene == null || g.scene.name == null) return false;
            if (g.scene.name == scene) return true;
            return current != null && current.Flags.Length == 0 && g.scene.name.StartsWith(scene);
        }

        // Flags that exist on PlayerData. A misspelled one would log an error on every check.
        private static HashSet<string> knownFlags;

        public static void Hook()
        {
            ModHooks.HeroUpdateHook += Poll;
            On.HealthManager.Die += OnDie;

            knownFlags = new HashSet<string>();
            foreach (string flag in GuardianPool.All.SelectMany(g => g.Flags).Distinct())
            {
                if (typeof(PlayerData).GetField(flag) != null) knownFlags.Add(flag);
                else DeityRunMod.Instance.LogWarn($"Guardian flag {flag} isn't a PlayerData field; relying on the boss's death instead");
            }
        }

        /// <summary>Called for every room the Knight enters during a loop, after rewiring.</summary>
        public static void OnRoomEntered(string scene)
        {
            current = null;
            arenaScene = null;
            watchedFlags.Clear();
            bossDeaths = 0;
            wallsSeen = false;
            wallsDownFor = 0f;
            noneStandingFor = 0f;
            if (!DeityRunMod.LoopIsRunning() || scene != LoopChain.GuardianScene) return;

            LocalSettings ls = DeityRunMod.LS;
            current = GuardianPool.Get(ls.Layout?.GuardianId) ?? GuardianPool.Get("False_Knight");
            arenaScene = scene;
            int loop = ls.LoopsCompleted + 1;

            if (ls.GuardianDefeated)
            {
                // Back in the arena after the fight (a reload): make sure the reward exists.
                GuardianRewards.SpawnInArena(loop);
                return;
            }

            // Beaten before the loop was abandoned and replayed: there's no fight left to see.
            if (ls.GuardianRewardSpawned.Contains(loop) ||
                current.Flags.Any(f => knownFlags.Contains(f) && PlayerData.instance.GetBool(f)))
            {
                Defeated("already beaten earlier");
                return;
            }

            // Only flags that are still false now can signal this fight.
            foreach (string flag in current.Flags)
                if (knownFlags.Contains(flag) && !PlayerData.instance.GetBool(flag)) watchedFlags.Add(flag);

            DeityRunMod.Instance.Log($"Entered the arena of {current.Name} (loop {loop}); " +
                $"way home: {(LoopChain.GuardianIsArena ? "back the way you came, once it falls" : $"{LoopChain.GuardianExit}, past it")}");
        }

        private static void Poll()
        {
            if (current == null || DeityRunMod.LS.GuardianDefeated || Time.time < nextPoll) return;
            nextPoll = Time.time + PollSeconds;

            foreach (string flag in watchedFlags)
                if (PlayerData.instance.GetBool(flag))
                {
                    Defeated($"flag {flag}");
                    return;
                }

            // A guardian with no flag (the Watcher Knights): once one has fallen, none left standing
            // for 3 seconds ends it. 0.8.8 saw five of the six knights die and missed the last, so
            // counting deaths alone isn't enough.
            if (current.Flags.Length == 0 && bossDeaths > 0)
            {
                int standing = Object.FindObjectsOfType<HealthManager>().Count(h => h != null && !h.isDead
                    && h.gameObject.activeInHierarchy && InArena(h.gameObject, arenaScene)
                    && current.BossObjects.Any(b => h.name.StartsWith(b)));
                noneStandingFor = standing == 0 ? noneStandingFor + PollSeconds : 0f;
                // Near the end, say who's still counted as standing (every 10 s), in case one never falls.
                if (standing > 0 && bossDeaths >= current.BossCount - 1 && Time.time >= nextStandingLog)
                {
                    nextStandingLog = Time.time + 10f;
                    DeityRunMod.Instance.Log($"  Still standing in {current.Name}'s arena: " + string.Join(", ", Object.FindObjectsOfType<HealthManager>()
                        .Where(h => h != null && !h.isDead && h.gameObject.activeInHierarchy && InArena(h.gameObject, arenaScene)
                                    && current.BossObjects.Any(b => h.name.StartsWith(b)))
                        .Select(h => $"{h.name} ({h.hp} hp, at {h.transform.position.x:0}, {h.transform.position.y:0})")));
                }
                if (noneStandingFor >= 3f)
                {
                    Defeated($"{bossDeaths} of {current.BossCount} seen falling, and none left standing");
                    return;
                }
            }

            // Or the arena's own walls going up and then down for good.
            if (current.Flags.Length == 0)
            {
                bool up = BattleWallsUp(arenaScene);
                if (up && !wallsSeen)
                {
                    wallsSeen = true;
                    DeityRunMod.Instance.Log($"{current.Name}'s battle has begun (the arena's walls are up)");
                }
                wallsDownFor = wallsSeen && !up ? wallsDownFor + PollSeconds : 0f;
                if (wallsDownFor >= 2f) Defeated("the arena's walls came down");
            }
        }

        private static void OnDie(On.HealthManager.orig_Die orig, HealthManager self,
            float? attackDirection, AttackTypes attackType, bool ignoreEvasion)
        {
            orig(self, attackDirection, attackType, ignoreEvasion);

            if (current == null || !InArena(self.gameObject, arenaScene)) return;
            string name = self.gameObject.name;
            DeityRunMod.Instance.Log($"  {name} died in {current.Name}'s arena ({self.gameObject.scene.name})");
            if (DeityRunMod.LS.GuardianDefeated || !current.BossObjects.Any(b => name.StartsWith(b))) return;
            bossDeaths++;
            if (bossDeaths >= Mathf.Max(1, current.BossCount))
                Defeated(current.BossCount > 1 ? $"{name} died, the last of {current.BossCount}" : $"{name} died");
            else DeityRunMod.Instance.Log($"  {bossDeaths} of {current.BossCount} down");
        }

        /// <summary>Dev mode: the guardian counts as fallen, if the Knight is in its arena and it hasn't.</summary>
        public static void EndByHand()
        {
            if (current == null || DeityRunMod.LS.GuardianDefeated)
            {
                DeityRunMod.Instance.LogWarn(current == null ? "Dev: not in a guardian's arena" : "Dev: the guardian has already fallen");
                return;
            }
            Defeated("ended by hand (dev mode)");
        }

        private static void Defeated(string how)
        {
            LocalSettings ls = DeityRunMod.LS;
            ls.GuardianDefeated = true;
            int loop = ls.LoopsCompleted + 1;
            DeityRunMod.Instance.Log($"{current.Name} has fallen ({how})");

            // Every way out now leads home: the planned one (an arena's way in, a fight-gated room's
            // sealed exit) and the rest, which may be the only ones the Knight can reach.
            Rewiring.RetargetAll(arenaScene, LoopChain.Home);

            GuardianRewards.SpawnInArena(loop);
            var alreadyThere = new HashSet<HealthManager>(Object.FindObjectsOfType<HealthManager>()
                .Where(h => InArena(h.gameObject, arenaScene) && !h.isDead));
            // The guardian itself is fallen, dead or not (Mantis Lords bow, Hornet kneels).
            alreadyThere.RemoveWhere(h => current.BossObjects.Any(b => h.name.StartsWith(b)));
            bossNames = current.BossObjects;
            GameManager.instance.StartCoroutine(OpenGates(arenaScene, current, alreadyThere));
        }

        /// <summary>The arena's own walls ("Battle Scene/Colliders"), still solid?</summary>
        private static bool BattleWallsUp(string scene) =>
            Object.FindObjectsOfType<Collider2D>().Any(c => c.enabled && c.gameObject.activeInHierarchy
                && InArena(c.gameObject, scene) && PathOf(c.transform).Contains("Battle Scene/Colliders"));

        /// <summary>
        /// What the arena's battle still has standing: enemies in its "Battle Scene", and any that
        /// turned up after the guardian fell (Gruz Mother's hatchlings burst from her). In the base
        /// game the gates open only once those are dead too; 0.6.10 opened Gruz Mother's at her fall.
        /// </summary>
        private static string[] bossNames = new string[0];

        private static List<HealthManager> BattleLeft(string scene, HashSet<HealthManager> alreadyThere) =>
            Object.FindObjectsOfType<HealthManager>()
                .Where(h => h != null && !h.isDead && h.gameObject.activeInHierarchy && InArena(h.gameObject, scene)
                            && !bossNames.Any(b => h.name.StartsWith(b))
                            && (!alreadyThere.Contains(h) || PathOf(h.transform).Contains("Battle Scene")))
                .ToList();

        private static IEnumerator OpenGates(string scene, GuardianInfo guardian, HashSet<HealthManager> alreadyThere)
        {
            bool afterTalk = guardian.OpensAfterTalk;
            yield return new WaitForSeconds(GateDelaySeconds);
            if (GameManager.instance.sceneName != scene) yield break;

            // Gruz Mother lies still for a while before her hatchlings burst out; until then the arena
            // looks empty, and 0.8.1 opened the gates in that pause. Wait for the brood to appear.
            if (guardian.SpawnsAfterFall)
            {
                float spawnWait = 0f;
                while (BattleLeft(scene, alreadyThere).Count == 0 && spawnWait < 20f)
                {
                    yield return new WaitForSeconds(0.25f);
                    spawnWait += 0.25f;
                    if (GameManager.instance.sceneName != scene) yield break;
                }
                DeityRunMod.Instance.Log(spawnWait < 20f
                    ? $"{guardian.Name}'s brood appeared {GateDelaySeconds + spawnWait:0.0}s after the fall"
                    : $"{guardian.Name}'s brood never appeared (20s); opening the gates anyway");
            }

            // Let the last of the battle (spawned after the fall, or still in it) be cleared first.
            // Things that spawn take a moment, so the battle is only over once it has stayed empty.
            float quiet = 0f, waited = 0f;
            bool logged = false;
            while (quiet < 1.5f && waited < 60f)
            {
                List<HealthManager> left = BattleLeft(scene, alreadyThere);
                if (left.Count == 0) quiet += 0.5f;
                else
                {
                    quiet = 0f;
                    if (!logged)
                    {
                        DeityRunMod.Instance.Log($"Gates in {scene} wait for the rest of the battle: {string.Join(", ", left.Select(h => h.name))}");
                        logged = true;
                    }
                }
                yield return new WaitForSeconds(0.5f);
                waited += 0.5f;
                if (GameManager.instance.sceneName != scene) yield break;
            }

            if (afterTalk && BattleWallsUp(scene))
            {
                // Hornet Sentinel: she's talked to once she falls, and her walls hold the Knight in
                // till then. Opening the gates as she fell (0.6.9) looked wrong: wait for the walls.
                DeityRunMod.Instance.Log($"Gates in {scene} wait for the talk");
                while (BattleWallsUp(scene))
                {
                    yield return new WaitForSeconds(0.5f);
                    if (GameManager.instance.sceneName != scene) yield break;
                }
                yield return new WaitForSeconds(0.5f);
                if (GameManager.instance.sceneName != scene) yield break;
            }
            // Every battle gate listens for this event (ItemChanger opens Hornet's gates the same way).
            PlayMakerFSM.BroadcastEvent("BG OPEN");
            DeityRunMod.Instance.Log($"Opened the battle gates in {scene}");

            // Hornet's gates opened in 0.4.0, but something unseen still blocked the way out. Once
            // the gates have had time to open, anything solid left on a gate is switched off, and
            // what's still solid near each exit is logged.
            yield return new WaitForSeconds(1.5f);
            if (GameManager.instance.sceneName != scene) yield break;
            ClearGates(scene);
        }

        private static string PathOf(Transform t) => t.parent == null ? t.name : $"{PathOf(t.parent)}/{t.name}";

        private static void ClearGates(string scene)
        {
            // In 0.4.2 nothing with a "BG Control" machine or "gate" in its own name was still solid,
            // and only the doors' enemy detectors stood near the exits, yet Hornet's arena stayed shut.
            // So: anything solid with gate, barrier or block anywhere in its path is switched off, and
            // every solid thing the Knight can touch (except plain terrain chunks) is logged.
            var cleared = new List<string>();
            var solid = new List<string>();
            Vector3 hero = HeroController.instance != null ? HeroController.instance.transform.position : Vector3.zero;
            foreach (Collider2D c in Object.FindObjectsOfType<Collider2D>())
            {
                if (c.isTrigger || !c.enabled || !c.gameObject.activeInHierarchy) continue;
                if (c.GetComponentInParent<TransitionPoint>() != null) continue;
                if (Physics2D.GetIgnoreLayerCollision(9, c.gameObject.layer)) continue;   // 9: the Knight
                string path = PathOf(c.transform);
                string lower = path.ToLower();
                // "Hornet Saver": two tall walls that keep the Knight in Hornet's arena until the base
                // game's cloak cutscene takes them down (found in 0.4.3's log).
                if (lower.Contains("gate") || lower.Contains("barrier") || lower.Contains("block") || lower.Contains("hornet saver"))
                {
                    c.enabled = false;
                    cleared.Add(path);
                    continue;
                }
                if (c.name.StartsWith("Chunk")) continue;
                Bounds b = c.bounds;
                solid.Add($"{path} [layer {c.gameObject.layer}, {b.size.x:0.0}x{b.size.y:0.0} at ({b.center.x - hero.x:0.0}, {b.center.y - hero.y:0.0}) from the Knight]");
            }
            DeityRunMod.Instance.Log(cleared.Count > 0
                ? $"Switched off what still blocked the way: {string.Join("; ", cleared.Distinct())}"
                : "Nothing named gate, barrier or block was still solid");
            // Only worth the space when nothing was found to switch off.
            if (cleared.Count == 0)
                DeityRunMod.Instance.Log($"  Solid things the Knight can touch in {scene} (besides terrain chunks), from the Knight at ({hero.x:0.0}, {hero.y:0.0}):\n    " +
                    string.Join("\n    ", solid.Distinct().Take(60)));
        }
    }
}
