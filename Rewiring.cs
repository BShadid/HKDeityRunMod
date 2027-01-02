using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Safety;
using UnityEngine;

namespace BorrowedLight
{
    /// <summary>
    /// Points each chain room's exits at the next room in the loop, and turns every other exit
    /// into a hazard respawn. Runs when a room becomes active, before the Knight can touch any exit.
    /// </summary>
    public static class Rewiring
    {
        /// <summary>The current loop room and the exit its Dream Gate return leads to (see ReturnToEntrance).</summary>
        public static string CurrentScene { get; private set; }
        public static string CurrentReturnGate { get; private set; }

        // 0.9.192: a door's own machine changes scene with the base game's destination, not the
        // TransitionPoint's: Crossroads_06's door1 went on to the Shaman's temple, and the off-path guard
        // sent the Knight back into the room. Each chain door's base-game destination is kept here, so
        // that scene change can be turned to where the loop leads.
        private static readonly Dictionary<string, Gate> doorWays = new Dictionary<string, Gate>();

        /// <summary>A scene change from this room to (to, entry) is one of its chain doors: where the loop leads instead.</summary>
        public static bool DoorWay(string from, string to, string entry, out Gate target) =>
            doorWays.TryGetValue($"{from}|{to}|{entry}", out target) || doorWays.TryGetValue($"{from}|{to}|*", out target)
            || NearChainDoor(from, out target);

        /// <summary>
        /// 0.9.193: the destinations didn't match in 0.9.192's test (Crossroads_06's door1 still went for
        /// the Shaman's temple), so also: the Knight is standing at one of this room's chain doors (within
        /// a few units of it, the nearest) as the scene changes. The door's details are logged once.
        /// </summary>
        private static bool NearChainDoor(string scene, out Gate target)
        {
            target = default(Gate);
            HeroController hero = HeroController.SilentInstance;
            if (hero == null || !LoopChain.IsChainScene(scene)) return false;
            TransitionPoint best = null;
            float bestDistance = 4f;
            foreach (TransitionPoint tp in ExitsIn(scene))
            {
                if (!tp.isADoor || !LoopChain.TryGetTarget(scene, tp.gameObject.name, out _)) continue;
                // 0.10.6: a dream's way in is no door. Won near it, the dream sent the Knight out of the well, not to Grimm's tent.
                if (tp.gameObject.name.StartsWith("door_dream")) continue;
                Collider2D c = tp.GetComponent<Collider2D>();
                Vector2 at = c != null && c.enabled ? (Vector2)c.bounds.ClosestPoint(hero.transform.position) : (Vector2)tp.transform.position;
                float d = Vector2.Distance(at, hero.transform.position);
                if (d < bestDistance) { bestDistance = d; best = tp; }
            }
            if (best == null || !LoopChain.TryGetTarget(scene, best.gameObject.name, out target)) return false;
            if (!doorLogged)
            {
                doorLogged = true;
                BorrowedLightMod.Instance.Log($"Doors: by the Knight's place at {scene}[{best.gameObject.name}] ({bestDistance:0.0} away; its TransitionPoint now says {best.targetScene}[{best.entryPoint}]; recorded doors: {string.Join(", ", doorWays.Keys.ToArray())})");
            }
            return true;
        }
        private static bool doorLogged;

        /// <summary>
        /// 0.9.194: a door fades the music out as the Knight goes in (the inside of a building has its
        /// own). A chain door leads on through the same loop, whose music carries on across the rooms,
        /// so the door's sound changes are switched off: the music actions in its machines and the
        /// TransitionPoint's own sound snapshots. What was switched off is logged.
        /// </summary>
        private static void QuietDoor(string scene, TransitionPoint tp)
        {
            var quiet = new List<string>();
            try
            {
                foreach (PlayMakerFSM fsm in tp.GetComponentsInChildren<PlayMakerFSM>(true))
                    foreach (HutongGames.PlayMaker.FsmState state in fsm.FsmStates)
                    {
                        HutongGames.PlayMaker.FsmStateAction[] actions;
                        try { actions = state.Actions; } catch { continue; }
                        foreach (HutongGames.PlayMaker.FsmStateAction a in actions)
                        {
                            if (a == null) continue;
                            string type = a.GetType().Name;
                            if (type != "TransitionToAudioSnapshot" && type != "ApplyMusicCue" && type != "ApplyAtmosCue") continue;
                            a.Enabled = false;
                            quiet.Add($"{fsm.FsmName}/{state.Name}/{type}");
                        }
                    }
                foreach (System.Reflection.FieldInfo f in typeof(TransitionPoint).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
                {
                    if (f.FieldType.Name != "AudioMixerSnapshot" || f.GetValue(tp) == null) continue;
                    f.SetValue(tp, null);
                    quiet.Add($"TransitionPoint.{f.Name}");
                }
            }
            catch (System.Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"Doors: couldn't quiet {scene}[{tp.gameObject.name}]: {e.Message}");
                return;
            }
            BorrowedLightMod.Instance.Log($"Doors: {scene}[{tp.gameObject.name}]'s sound changes switched off: {(quiet.Count > 0 ? string.Join(", ", quiet.ToArray()) : "none found")}");
        }

        public static void Apply(string scene)
        {
            CurrentScene = null;
            CurrentReturnGate = null;
            doorWays.Clear();
            SafeGround.Reset();
            if (!LoopChain.IsChainScene(scene)) return;

            List<TransitionPoint> exits = new List<TransitionPoint>(ExitsIn(scene));
            string returnGate = ReturnGate(scene, exits);
            CurrentScene = scene;
            CurrentReturnGate = returnGate;

            foreach (TransitionPoint tp in exits)
            {
                string gate = tp.gameObject.name;

                if (LoopChain.TryGetTarget(scene, gate, out Gate target))
                {
                    if (tp.isADoor)
                    {
                        // 0.9.194: logged whatever it says (0.9.193's test showed nothing here: its destination was
                        // empty when the room was set up, the door's machine holds the real one).
                        BorrowedLightMod.Instance.Log($"Doors: {scene}[{gate}] went to {(string.IsNullOrEmpty(tp.targetScene) ? "(its machine's destination)" : $"{tp.targetScene}[{tp.entryPoint}]")}; now {target}");
                        if (!string.IsNullOrEmpty(tp.targetScene))
                        {
                            doorWays[$"{scene}|{tp.targetScene}|{tp.entryPoint}"] = target;
                            doorWays[$"{scene}|{tp.targetScene}|*"] = target;   // its machine may name the way in differently
                        }
                        QuietDoor(scene, tp);
                    }
                    tp.targetScene = target.Scene;
                    tp.entryPoint = target.Name;
                    continue;
                }

                Seal(scene, tp);
            }
        }

        /// <summary>
        /// Points every exit of the room (not its doors) at one place, sealed ones included: a
        /// fallen guardian's room, so no exit is a softlock (Gruz Mother's way in, 0.8.1, was a drop
        /// the Knight couldn't climb back up without the right claw).
        /// </summary>
        public static void RetargetAll(string scene, Gate target)
        {
            foreach (TransitionPoint tp in ExitsIn(scene).ToList())
                if (!tp.isADoor) Reopen(scene, tp, target);
        }

        private static void Reopen(string scene, TransitionPoint tp, Gate target)
        {
            string gate = tp.gameObject.name;
            tp.targetScene = target.Scene;
            tp.entryPoint = target.Name;
            // A sealed exit (or a fight-gated guardian's way out) has its trigger off: open it up again.
            Collider2D trigger = tp.GetComponent<Collider2D>();
            if (trigger != null && !trigger.enabled)
            {
                trigger.enabled = true;
                foreach (Transform t in tp.gameObject.scene.GetRootGameObjects().Select(g => g.transform))
                    if (t.name == $"BorrowedLight Sealed {gate}")
                    {
                        SafeGround.RemoveSealedExit(t.position);
                        Object.Destroy(t.gameObject);
                    }
            }
            BorrowedLightMod.Instance.Log($"{scene}[{gate}] now leads to {target}");
        }

        /// <summary>
        /// Exits that belong to this room only. When a room becomes active, the previous
        /// room is often still loaded, and its exits must not be touched.
        /// </summary>
        private static IEnumerable<TransitionPoint> ExitsIn(string scene)
        {
            foreach (TransitionPoint tp in Object.FindObjectsOfType<TransitionPoint>())
                if (SceneObjects.IsLive(tp.gameObject, scene))
                    yield return tp;
        }

        /// <summary>
        /// Where the Dream Gate return sends the Knight: the exit they came in by. After loading a
        /// save mid-room there is none, so fall back to any exit of this room that's part of the loop.
        /// </summary>
        private static string ReturnGate(string scene, List<TransitionPoint> exits)
        {
            string entered = GameManager.instance.entryGateName;
            if (!string.IsNullOrEmpty(entered) && exits.Exists(tp => tp.gameObject.name == entered)) return entered;

            foreach (TransitionPoint tp in exits)
                if (!tp.isADoor && LoopChain.TryGetTarget(scene, tp.gameObject.name, out _))
                    return tp.gameObject.name;
            return null;
        }

        /// <summary>
        /// An exit that isn't part of this loop. It can't be a wall: the room logic assumes every
        /// exit leads somewhere, so an area you can only drop into may have a sealed exit as its
        /// only way out, and a wall there is a softlock. Instead, touching it is a hazard respawn,
        /// like falling into spikes but without the damage: the Knight reappears on the last solid
        /// ground they stood on, away from sealed exits (see SafeGround). If that's still stuck,
        /// the Dream Gate return (hold Dream Nail + Up) gets them out.
        /// Doors only work when you press up at them, so disabling those is enough.
        /// </summary>
        internal static void Seal(string scene, TransitionPoint tp)
        {
            Collider2D trigger = tp.GetComponent<Collider2D>();
            if (trigger == null || !trigger.enabled) return;   // already sealed

            // Read the trigger's area BEFORE disabling it: a disabled collider reports empty bounds.
            Bounds b = trigger.bounds;
            trigger.enabled = false;
            if (tp.isADoor) return;

            var sealedExit = new GameObject($"BorrowedLight Sealed {tp.gameObject.name}") { layer = tp.gameObject.layer };
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(sealedExit, tp.gameObject.scene);
            sealedExit.transform.position = b.center;
            var box = sealedExit.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = b.size;
            sealedExit.AddComponent<SealedExit>();
            SafeGround.AddSealedExit(b);

            BorrowedLightMod.Instance.Log($"Sealed {scene}[{tp.gameObject.name}]: hazard respawn");
        }

        /// <summary>0.11.15: somewhere to fall that isn't a way out: the same hazard respawn.</summary>
        internal static void Fall(UnityEngine.SceneManagement.Scene scene, Bounds b, string name)
        {
            var go = new GameObject($"BorrowedLight Sealed {name}") { layer = 13 };
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            go.transform.position = b.center;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = b.size;
            go.AddComponent<SealedExit>();
            SafeGround.AddSealedExit(b);
        }

        /// <summary>
        /// Touching a sealed exit: hazard respawn. Checked every frame
        /// the Knight is inside, not just on entering: a Knight who slipped in while a respawn was
        /// already under way must not fall on through and out of the room.
        /// </summary>
        private sealed class SealedExit : MonoBehaviour
        {
            private static float lastRespawn = -10f;

            private void OnTriggerEnter2D(Collider2D other) => Touch(other, name);
            private void OnTriggerStay2D(Collider2D other) => Touch(other, name);

            private static void Touch(Collider2D other, string what)
            {
                HeroController hero = HeroController.instance;
                if (hero == null || other.gameObject != hero.gameObject) return;
                // Already on the way back (or leaving): a second respawn now would restart the first.
                if (SafeGround.Busy) return;   // already being put back
                if (hero.cState.hazardDeath || hero.cState.hazardRespawning || hero.cState.transitioning) return;
                if (Time.time - lastRespawn < 0.2f) return;
                lastRespawn = Time.time;
                StopSuperdash(hero);   // 0.9.168: Crystal Heart kept carrying the Knight on through, out of the room
                SafeGround.RespawnFromSealedExit(what.Replace("BorrowedLight Sealed ", ""));
            }
        }

        private static bool superdashLogged;

        /// <summary>
        /// A Crystal Heart dash into a sealed exit is stopped as if it hit a wall: its machine is sent
        /// the way out its current state offers for a wall or a cancel (else put in its "Hit Wall" or
        /// "Regain Control" state), and the dash's own push is taken off the Knight.
        /// </summary>
        internal static void StopSuperdash(HeroController hero)
        {
            PlayMakerFSM sd = hero.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Superdash");
            if (sd == null || (!hero.cState.superDashing && (sd.ActiveStateName == "Inactive" || sd.ActiveStateName == "Idle"))) return;
            string from = sd.ActiveStateName;
            string how;
            var state = sd.Fsm.ActiveState;
            var exit = state?.Transitions.FirstOrDefault(t => t.EventName.Contains("WALL")) ?? state?.Transitions.FirstOrDefault(t => t.EventName.Contains("CANCEL"));
            if (exit != null) { sd.SendEvent(exit.EventName); how = $"sent {exit.EventName}"; }
            else
            {
                string to = new[] { "Hit Wall", "Regain Control", "Inactive" }.FirstOrDefault(n => sd.FsmStates.Any(x => x.Name == n));
                if (to != null) sd.SetState(to);
                how = to != null ? $"set to {to}" : "no way to stop it";
            }
            hero.cState.superDashing = false;
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = Vector2.zero;
            if (!superdashLogged)
            {
                superdashLogged = true;
                BorrowedLightMod.Instance.Log($"Sealed exit: Crystal Heart stopped from \"{from}\" ({how}); its states: {string.Join(", ", sd.FsmStates.Select(x => x.Name).ToArray())}");
            }
        }

        /// <summary>Debug: lists every exit in the room with where it currently leads.</summary>
        public static void LogExits(string scene)
        {
            foreach (TransitionPoint tp in ExitsIn(scene))
                BorrowedLightMod.Instance.Log($"{scene}[{tp.gameObject.name}] -> {tp.targetScene}[{tp.entryPoint}]");
        }
    }
}
