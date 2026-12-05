using System.Collections.Generic;
using System.Linq;
using DeityRun.Safety;
using UnityEngine;

namespace DeityRun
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

        public static void Apply(string scene)
        {
            CurrentScene = null;
            CurrentReturnGate = null;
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
                    tp.targetScene = target.Scene;
                    tp.entryPoint = target.Name;
                    continue;
                }

                Seal(scene, tp);
            }
        }

        /// <summary>Points one exit of the current room somewhere new, e.g. an arena's way in once its guardian falls.</summary>
        public static void Retarget(string scene, string gate, Gate target)
        {
            foreach (TransitionPoint tp in ExitsIn(scene))
            {
                if (tp.gameObject.name != gate) continue;
                Reopen(scene, tp, target);
                return;
            }
            DeityRunMod.Instance.LogWarn($"Couldn't find {scene}[{gate}] to point at {target}");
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
                    if (t.name == $"DeityRun Sealed {gate}")
                    {
                        SafeGround.RemoveSealedExit(t.position);
                        Object.Destroy(t.gameObject);
                    }
            }
            DeityRunMod.Instance.Log($"{scene}[{gate}] now leads to {target}");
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

            var sealedExit = new GameObject($"DeityRun Sealed {tp.gameObject.name}") { layer = tp.gameObject.layer };
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(sealedExit, tp.gameObject.scene);
            sealedExit.transform.position = b.center;
            var box = sealedExit.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = b.size;
            sealedExit.AddComponent<SealedExit>();
            SafeGround.AddSealedExit(b);

            DeityRunMod.Instance.Log($"Sealed {scene}[{tp.gameObject.name}]: hazard respawn");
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
                SafeGround.RespawnFromSealedExit(what.Replace("DeityRun Sealed ", ""));
            }
        }

        /// <summary>Debug: lists every exit in the room with where it currently leads.</summary>
        public static void LogExits(string scene)
        {
            foreach (TransitionPoint tp in ExitsIn(scene))
                DeityRunMod.Instance.Log($"{scene}[{tp.gameObject.name}] -> {tp.targetScene}[{tp.entryPoint}]");
        }
    }
}
