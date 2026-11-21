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
        }

        private static void OnDie(On.HealthManager.orig_Die orig, HealthManager self,
            float? attackDirection, AttackTypes attackType, bool ignoreEvasion)
        {
            orig(self, attackDirection, attackType, ignoreEvasion);

            if (current == null || self.gameObject.scene.name != arenaScene) return;
            string name = self.gameObject.name;
            DeityRunMod.Instance.Log($"  {name} died in {current.Name}'s arena");
            if (!DeityRunMod.LS.GuardianDefeated && current.BossObjects.Any(b => name.StartsWith(b)))
                Defeated($"{name} died");
        }

        private static void Defeated(string how)
        {
            LocalSettings ls = DeityRunMod.LS;
            ls.GuardianDefeated = true;
            int loop = ls.LoopsCompleted + 1;
            DeityRunMod.Instance.Log($"{current.Name} has fallen ({how})");

            // The way out now leads home (an arena's way in; a fight-gated room's sealed exit).
            Rewiring.Retarget(arenaScene, LoopChain.GuardianExit, LoopChain.Home);

            GuardianRewards.SpawnInArena(loop);
            GameManager.instance.StartCoroutine(OpenGates(arenaScene));
        }

        private static IEnumerator OpenGates(string scene)
        {
            yield return new WaitForSeconds(GateDelaySeconds);
            if (GameManager.instance.sceneName != scene) yield break;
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
