using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Generation;
using Modding;
using UnityEngine;

namespace BorrowedLight.Guardians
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
        private static bool finale;   // the Pure Vessel's fight (0.9.65): its fall ends the run, not a loop
        private static bool dream;    // a Godhome dream, descent 12's or past the last (0.9.73): no exits to open, its reward waits at home

        /// <summary>The guardian whose arena the Knight is in, or null.</summary>
        public static GuardianInfo Current => current;

        /// <summary>One of the guardian's own bodies (by name), in its arena.</summary>
        public static bool IsBoss(HealthManager h) =>
            h != null && current != null && InArena(h.gameObject, arenaScene)
            && (current.BossObjects.Any(b => h.name.StartsWith(b)) || current.Bodies.Any(b => h.name.StartsWith(b)));
        /// <summary>0.9.300: one of this arena's guardian's bodies, once the guardian is counted as beaten.</summary>
        public static bool IsFallen(HealthManager h) =>
            h != null && current != null && BorrowedLightMod.LS != null && BorrowedLightMod.LS.GuardianDefeated
            && current.BossObjects.Any(b => h.name.StartsWith(b) || h.transform.parent != null && h.transform.parent.name.StartsWith(b));
        private static string arenaScene;

        /// <summary>
        /// The blow that ends the guardian (0.9.187, for the Passing Cut's finisher): one of its bodies,
        /// and the last of them still to fall, before it's counted beaten. (Its health is checked by the caller.)
        /// </summary>
        public static bool IsFinalBlow(HealthManager h)
        {
            if (h == null || current == null || BorrowedLightMod.LS == null || BorrowedLightMod.LS.GuardianDefeated) return false;
            if (current.FinalBodies.Length > 0) return LastStanding(h);
            if (!current.BossObjects.Any(b => h.name.StartsWith(b))) return false;
            // 0.9.188: the body may live in the room's boss scene (Flukemarm in Waterways_12_boss), which
            // IsBoss leaves out for guardians with a flag; the egg didn't fire on her. Not for those whose
            // body falls at each phase (False Knight's armour, Failed Champion's).
            string scene = h.gameObject.scene.name;
            bool here = scene == arenaScene || (scene != null && arenaScene != null && scene.StartsWith(arenaScene + "_"));
            if (!here || current.Name == "False Knight" || current.Name == "Failed Champion") return false;
            return bossDeaths >= Mathf.Max(1, current.BossCount) - 1;
        }
        /// <summary>
        /// 0.9.195: the Mantis Lords never counted (no BossObjects; they bow, and the flag ends the fight).
        /// Here the blow is final when it falls on one of the last phase's bodies and no other of them
        /// is still standing (in play, alive, with health left). Logged, as it's only asked on a killing blow.
        /// </summary>
        private static bool LastStanding(HealthManager h)
        {
            if (!current.FinalBodies.Any(b => h.name.StartsWith(b))) return false;
            string scene = h.gameObject.scene.name;
            if (!(scene == arenaScene || (scene != null && arenaScene != null && scene.StartsWith(arenaScene + "_")))) return false;
            var standing = UnityEngine.Object.FindObjectsOfType<HealthManager>()
                .Where(o => o.gameObject != h.gameObject && o.gameObject.activeInHierarchy && !o.isDead && o.hp > 0
                    && current.FinalBodies.Any(b => o.name.StartsWith(b)))
                .Select(o => $"{o.name} ({o.hp} hp)").ToList();
            BorrowedLightMod.Instance.Log($"Finisher check: {h.name} in {current.Name}'s last phase; others standing: {(standing.Count > 0 ? string.Join(", ", standing.ToArray()) : "none, so it's the final blow")}");
            return standing.Count == 0;
        }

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
                else BorrowedLightMod.Instance.LogWarn($"Guardian flag {flag} isn't a PlayerData field; relying on the boss's death instead");
            }
        }

        /// <summary>Called for every room the Knight enters during a loop, after rewiring.</summary>
        public static void OnRoomEntered(string scene)
        {
            current = null;
            finale = false;
            dream = false;
            arenaScene = null;
            watchedFlags.Clear();
            bossDeaths = 0;
            wallsSeen = false;
            wallsDownFor = 0f;
            noneStandingFor = 0f;
            if (!BorrowedLightMod.LoopIsRunning() || scene != LoopChain.GuardianScene) return;

            LocalSettings ls = BorrowedLightMod.LS;
            current = GuardianPool.Get(ls.Layout?.GuardianId) ?? GuardianPool.Get("False_Knight");
            arenaScene = scene;
            dream = ls.Layout != null && ls.Layout.Dream;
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

            BorrowedLightMod.Instance.Log($"Entered the arena of {current.Name} (loop {loop}); " +
                $"way home: {(LoopChain.GuardianIsArena ? "back the way you came, once it falls" : $"{LoopChain.GuardianExit}, past it")}");
            Blessings.ShadeAlly.OnArena();
            Blessings.BladeFeats.OnArenaEntered();
        }

        private static void Poll()
        {
            if (current == null || BorrowedLightMod.LS.GuardianDefeated || Time.time < nextPoll) return;
            nextPoll = Time.time + PollSeconds;

            foreach (string flag in watchedFlags)
                if (PlayerData.instance.GetBool(flag))
                {
                    Defeated($"flag {flag}");
                    return;
                }

            // A dream's fight is seen by the arena's own word, or its boss's death: its walls and
            // stragglers aren't a guardian room's.
            if (dream) return;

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
                    BorrowedLightMod.Instance.Log($"  Still standing in {current.Name}'s arena: " + string.Join(", ", Object.FindObjectsOfType<HealthManager>()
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
                    BorrowedLightMod.Instance.Log($"{current.Name}'s battle has begun (the arena's walls are up)");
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
            BorrowedLightMod.Instance.Log($"  {name} died in {current.Name}'s arena ({self.gameObject.scene.name})");
            if (BorrowedLightMod.LS.GuardianDefeated && !current.BossObjects.Any(b => name.StartsWith(b))) diedSinceFall.Add(self);
            if (BorrowedLightMod.LS.GuardianDefeated || !current.BossObjects.Any(b => name.StartsWith(b))) return;
            bossDeaths++;
            if (bossDeaths >= Mathf.Max(1, current.BossCount))
                Defeated(current.BossCount > 1 ? $"{name} died, the last of {current.BossCount}" : $"{name} died");
            else BorrowedLightMod.Instance.Log($"  {bossDeaths} of {current.BossCount} down");
        }

        /// <summary>
        /// The finale's arena (0.9.65): watched like a guardian's (its fall, the Shade's Easter egg),
        /// but its fall goes to Finale.Won, with no reward and no exits to rewire.
        /// </summary>
        public static void EnterFinale(GuardianInfo boss, string scene)
        {
            current = boss;
            arenaScene = scene;
            finale = true;
            BorrowedLightMod.LS.GuardianDefeated = false;
            BorrowedLightMod.Instance.Log($"Entered the finale's arena: {boss.Name} in {scene}");
            Blessings.ShadeAlly.OnArena();
            Blessings.BladeFeats.OnArenaEntered();
        }

        /// <summary>A Godhome arena's own word that its bosses are dead (BossSceneController.OnBossesDead).</summary>
        public static void ArenaSaysDead()
        {
            if (current == null || BorrowedLightMod.LS.GuardianDefeated) return;
            Defeated("the arena says its bosses are dead");
        }

        /// <summary>Dev mode: the guardian counts as fallen, if the Knight is in its arena and it hasn't.</summary>
        public static void EndByHand()
        {
            if (current == null || BorrowedLightMod.LS.GuardianDefeated)
            {
                BorrowedLightMod.Instance.LogWarn(current == null ? "Dev: not in a guardian's arena" : "Dev: the guardian has already fallen");
                return;
            }
            Defeated("ended by hand (dev mode)");
        }

        private static void Defeated(string how)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            ls.GuardianDefeated = true;
            int loop = ls.LoopsCompleted + 1;
            BorrowedLightMod.Instance.Log($"{current.Name} has fallen ({how})");
            if (how != "already beaten earlier")
            {
                try { Blessings.BladeFeats.OnGuardianDefeated(current.Name); }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Blade feats: {e.Message}"); }
            }
            // Brittle's charm is whole again, the build put back as it was (0.9.83).
            try { Run.TitheEffects.Mend(); }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Tithes: Brittle: couldn't mend the charm: {e.Message}"); }
            if (finale)
            {
                Run.Finale.Won(how);
                return;
            }
            if (dream)
            {
                // No exits to open and no reward in the arena: it waits right of the well at home.
                Run.Endless.Won(how);
                return;
            }

            // Every way out now leads home: the planned one (an arena's way in, a fight-gated room's
            // sealed exit) and the rest, which may be the only ones the Knight can reach.
            Rewiring.RetargetAll(arenaScene, LoopChain.Home);

            GuardianRewards.SpawnInArena(loop);
            diedSinceFall.Clear();
            var alreadyThere = new HashSet<HealthManager>(Object.FindObjectsOfType<HealthManager>()
                .Where(h => InArena(h.gameObject, arenaScene) && !h.isDead));
            // The guardian itself is fallen, dead or not (Mantis Lords bow, Hornet kneels).
            alreadyThere.RemoveWhere(h => current.BossObjects.Any(b => h.name.StartsWith(b)));
            // 0.9.300: Gruz Mother's young wait, awake, some 25 below the room until they burst from her, so they
            // counted as there before the fall, and the gates sat out the 20 s looking for them (0.9.295's log on).
            if (current.SpawnsAfterFall)
            {
                int parked = alreadyThere.RemoveWhere(h => h.transform.position.y < 0f);
                BorrowedLightMod.Instance.Log($"{current.Name}'s brood: {parked} waiting under the room; the gates open once they've come and been dealt with");
            }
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

        /// <summary>0.9.295: foes (not the guardian) that died in the arena after its fall.</summary>
        private static readonly HashSet<HealthManager> diedSinceFall = new HashSet<HealthManager>();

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
                // 0.9.295: a brood struck down before this looked had appeared all the same (it waited the 20 s out).
                while (BattleLeft(scene, alreadyThere).Count == 0 && !diedSinceFall.Any(h => !alreadyThere.Contains(h)) && spawnWait < 20f)
                {
                    yield return new WaitForSeconds(0.25f);
                    spawnWait += 0.25f;
                    if (GameManager.instance.sceneName != scene) yield break;
                }
                BorrowedLightMod.Instance.Log(spawnWait < 20f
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
                        BorrowedLightMod.Instance.Log($"Gates in {scene} wait for the rest of the battle: {string.Join(", ", left.Select(h => h.name))}");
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
                BorrowedLightMod.Instance.Log($"Gates in {scene} wait for the talk");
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
            BorrowedLightMod.Instance.Log($"Opened the battle gates in {scene}");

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
            BorrowedLightMod.Instance.Log(cleared.Count > 0
                ? $"Switched off what still blocked the way: {string.Join("; ", cleared.Distinct())}"
                : "Nothing named gate, barrier or block was still solid");
            // Only worth the space when nothing was found to switch off.
            if (cleared.Count == 0)
                BorrowedLightMod.Instance.Log($"  Solid things the Knight can touch in {scene} (besides terrain chunks), from the Knight at ({hero.x:0.0}, {hero.y:0.0}):\n    " +
                    string.Join("\n    ", solid.Distinct().Take(60)));
        }
    }
}
