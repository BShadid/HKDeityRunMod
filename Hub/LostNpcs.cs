using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DeityRun.Generation;
using HutongGames.PlayMaker;
using ItemChanger;
using ItemChanger.Extensions;
using ItemChanger.FsmStateActions;
using ItemChanger.Internal;
using UnityEngine;
using Random = System.Random;

namespace DeityRun.Hub
{
    /// <summary>
    /// Hub stage 2: each loop, one NPC is lost in a room of the main path. They stand a little inside
    /// the door you come in by, facing it. Talking to them rescues them: they say a few words, fade
    /// away, and are in Dirtmouth from then on.
    ///
    /// The order is shuffled once per run from its seed (one NPC per loop, eight NPCs for eight loops).
    /// The room is drawn from the loop's main path, past its first third and short of the guardian,
    /// among rooms entered by a side door.
    ///
    /// Talking uses the figure's own "npc_control" state machine (the Listen prompt, turning the Knight
    /// to face them, taking and giving back control). Its "Convo Start" state is given our lines in
    /// the game's own dialogue box; their other state machines stay off, since they expect their homes.
    /// </summary>
    internal static class LostNpcs
    {
        private static readonly Dictionary<string, string> Lines = new Dictionary<string, string>
        {
            ["Salubra"] = "Oh! A visitor, all the way down here? Aren't you a sweet little thing.<br>I came looking for a charm I'd heard whispers of, and now every tunnel looks the same.<page>Dirtmouth, you say? I'll set out my wares there. Do visit, darling. And bring Geo!",
            ["LegEater"] = "You... You're not here for my legs, are you? No? Good. Good.<br>This place has gone sour. Nobody to trade with but the bugs that bite.<page>A town up top, you say? Plenty of customers there. I'll go.",
            ["Nailsmith"] = "A wielder. And a nail dull as stone, if I'm any judge.<br>I followed a vein of ore down here and lost my way back to the forge.<page>Dirtmouth... I'll set my anvil there. Come to me, and I'll make that nail sing.",
            ["Lemm"] = "Hmph. Don't touch anything.<br>I was chasing a rumour of an old relic, and the passages turned on me.<page>Dirtmouth? Fine. Bring me what you find down here. And don't waste my time with junk.",
            ["Mato"] = "Ha! A warrior, wandering where even I lost my bearings.<br>My hut is far from here, and I've walked in circles for days.<page>If Dirtmouth will have me, I'll wait there. Then we'll see what you're made of.",
            ["Sheo"] = "Ah. A small visitor, and a painter with no paints.<br>I followed a colour I'd never seen before, and found only stone.<page>Lead me home... Dirtmouth will do. I'll begin again there.",
            ["Oro"] = "Who goes there? ...A little thing, alone, this deep.<br>I came looking for my brothers and found nothing but dark.<page>Dirtmouth. Fine. I'll go. Perhaps they'll find their way there too.",
            ["Bretta"] = "You... you came all the way down here? For me?<br>Nobody ever comes looking for me.<page>I'll go home to Dirtmouth right away. Thank you. Thank you!",
        };

        // Rooms entered by these gates get a lost NPC standing inside the door.
        private static bool SideDoor(string gate) => gate.StartsWith("left") || gate.StartsWith("right");

        private static string SceneOf(string named) => named.Substring(0, named.IndexOf('['));
        private static string GateOf(string named) { int i = named.IndexOf('['); return named.Substring(i + 1, named.Length - i - 2); }

        /// <summary>When a loop starts: who's lost in it, and in which room.</summary>
        public static void Schedule(int loop, LoopLayout layout, int runSeed)
        {
            LocalSettings ls = DeityRunMod.LS;
            if (ls.RescueOrder.Count == 0)
            {
                var rng = new Random(unchecked(runSeed * 31 + 12345));
                ls.RescueOrder = NpcRoster.All.Select(n => n.Id).OrderBy(_ => rng.Next()).ToList();
                DeityRunMod.Instance.Log($"Lost this run, loop by loop: {string.Join(", ", ls.RescueOrder)}");
            }

            string id = !string.IsNullOrEmpty(DeityRunMod.GS.ForceRescue) && NpcRoster.Get(DeityRunMod.GS.ForceRescue) != null
                ? DeityRunMod.GS.ForceRescue
                : loop <= ls.RescueOrder.Count && !ls.Rescued.Contains(ls.RescueOrder[loop - 1])
                    ? ls.RescueOrder[loop - 1]
                    // Already rescued (Bretta the base-game way): the next one still lost, if any.
                    : ls.RescueOrder.FirstOrDefault(x => !ls.Rescued.Contains(x) && !ls.RescueByLoop.Any(kv => kv.Key < loop && kv.Value.Id == x));
            if (id == null || ls.Rescued.Contains(id))
            {
                ls.RescueByLoop.Remove(loop);
                DeityRunMod.Instance.Log($"  Nobody is lost in loop {loop}");
                return;
            }

            // Main-path rooms: link i arrives in room i + 1. Skip the first room and the guardian's.
            var candidates = new List<int>();
            for (int i = 1; i < layout.MainPath.Count; i++)
            {
                string entry = layout.MainPath[i].Entry;
                if (SceneOf(entry) == layout.GuardianScene || !SideDoor(GateOf(entry))) continue;
                candidates.Add(i);
            }
            if (candidates.Count == 0)
            {
                // Short loops (test lengths) may have no room entered by a side door: any room but
                // the guardian's will do, the first included; they'll stand by one of its side doors.
                for (int i = 0; i < layout.MainPath.Count; i++)
                    if (SceneOf(layout.MainPath[i].Entry) != layout.GuardianScene) candidates.Add(i);
            }
            if (candidates.Count == 0)
            {
                ls.RescueByLoop.Remove(loop);
                DeityRunMod.Instance.LogWarn($"  No room for {id} in loop {loop}; they stay lost");
                return;
            }
            var later = candidates.Where(i => i >= layout.MainPath.Count / 3).ToList();
            var pick = later.Count > 0 ? later : candidates;
            var roomRng = new Random(unchecked(runSeed * 131 + loop * 977));
            int chosen = pick[roomRng.Next(pick.Count)];
            string at = layout.MainPath[chosen].Entry;
            ls.RescueByLoop[loop] = new RescueSpot { Id = id, Scene = SceneOf(at), Gate = GateOf(at) };
            DeityRunMod.Instance.Log($"  {NpcRoster.Get(id).Name} is lost in room {chosen + 1}, {at}");
        }

        /// <summary>Every room entered during a loop: stands the lost NPC in theirs.</summary>
        public static void OnRoomEntered(string scene)
        {
            LocalSettings ls = DeityRunMod.LS;
            int loop = ls.LoopsCompleted + 1;
            if (!ls.LoopActive || !ls.RescueByLoop.TryGetValue(loop, out RescueSpot spot)) return;
            if (spot.Scene != scene || DirtmouthFigures.IsRescued(spot.Id)) return;
            GameManager.instance.StartCoroutine(SpawnSoon(spot));
        }

        // A frame later, so the room's gates and floors are in place.
        private static IEnumerator SpawnSoon(RescueSpot spot)
        {
            yield return null;
            try { Spawn(spot); }
            catch (Exception e) { DeityRunMod.Instance.LogError($"Couldn't stand {spot.Id} in {spot.Scene}: {e}"); }
        }

        private static void Spawn(RescueSpot spot)
        {
            Npc n = NpcRoster.Get(spot.Id);
            GameObject template = NpcRoster.LostTemplate(spot.Id) ?? NpcRoster.Template(spot.Id);
            if (n == null || template == null)
            {
                DeityRunMod.Instance.LogWarn($"No figure to stand {spot.Id} in {spot.Scene}");
                return;
            }
            var doors = UnityEngine.Object.FindObjectsOfType<TransitionPoint>().Where(t => t.gameObject.scene.name == spot.Scene).ToList();
            // The door they came in by, or (for a room entered from above or below) any side door.
            TransitionPoint door = doors.FirstOrDefault(t => t.name == spot.Gate && SideDoor(t.name))
                ?? doors.Where(t => SideDoor(t.name)).OrderBy(t => t.name).FirstOrDefault();
            if (door == null)
            {
                DeityRunMod.Instance.LogWarn($"No side door in {spot.Scene} to stand {n.Name} by");
                return;
            }

            // A little inside the door, on the floor the Knight walks in on. The door's respawn marker is
            // where the Knight stands on arrival; a floor more than a few units below it is a lower
            // level the Knight may never pass (0.6.8: Mato, lost in Deepnest_01b, was never come near),
            // so those are only a last resort.
            bool fromLeft = door.name.StartsWith("left");
            Vector3 d = door.respawnMarker != null ? door.respawnMarker.transform.position : door.transform.position;
            float inward = fromLeft ? 1f : -1f;
            Vector3? at = null, low = null;
            foreach (float step in new[] { 5f, 4f, 6.5f, 3f, 8f, 2f, 10f })
            {
                float? floor = FigureBuilder.FloorBelow(new Vector2(d.x + inward * step, d.y + 2f), 14f);
                if (!floor.HasValue) continue;
                var spotHere = new Vector3(d.x + inward * step, floor.Value, 0f);
                if (floor.Value >= d.y - 3f) { at = spotHere; break; }
                if (low == null) low = spotHere;
            }
            if (at == null && low != null)
            {
                DeityRunMod.Instance.LogWarn($"No floor level with {spot.Scene}[{door.name}]; {n.Name} stands {d.y - low.Value.y:0.0} below it");
                at = low;
            }
            if (at == null)
            {
                DeityRunMod.Instance.LogWarn($"No floor inside {spot.Scene}[{door.name}] to stand {n.Name} on");
                return;
            }

            // Facing the door the Knight comes in by. Lost Bretta keeps her own pose and has no props.
            bool own = NpcRoster.LostTemplate(spot.Id) == null;
            var group = FigureBuilder.Build(n, template, at.Value, faceRight: !fromLeft, $"Lost {n.Name}", withProps: own);
            FigureBuilder.Ground(group, onlyLift: false, searchFrom: 2f, searchDepth: 6f);
            GameObject fig = group[0];

            if (!MakeTalkable(fig, spot, group))
            {
                // Without a working conversation, rescue them on approach so the run isn't stuck.
                DeityRunMod.Instance.LogWarn($"{n.Name}'s conversation couldn't be set up; they're rescued on sight");
                Rescue(spot, group);
                return;
            }
            DeityRunMod.Instance.Log($"Lost {n.Name} stands in {spot.Scene}, {Mathf.Abs(at.Value.x - d.x):0.0} inside {door.name}, {at.Value.y - d.y:+0.0;-0.0} from where the Knight comes in");
            GameManager.instance.StartCoroutine(ReportState(fig, n.Name));
        }

        /// <summary>Talking to them says our lines and then rescues them.</summary>
        private static bool MakeTalkable(GameObject fig, RescueSpot spot, List<GameObject> group)
        {
            string text = Lines.TryGetValue(spot.Id, out string t) ? t : "...";
            Talk.Make(fig, NpcRoster.Get(spot.Id)?.Name ?? spot.Id, () => text, () => Rescue(spot, group), once: true);
            return true;
        }

        private static void Rescue(RescueSpot spot, List<GameObject> group)
        {
            if (DeityRunMod.LS.Rescued.Add(spot.Id))
                DeityRunMod.Instance.Log($"Rescued {NpcRoster.Get(spot.Id)?.Name ?? spot.Id}: they'll be in Dirtmouth");
            GameManager.instance.StartCoroutine(FadeAway(group));
        }

        private static IEnumerator FadeAway(List<GameObject> group)
        {
            yield return new WaitForSeconds(0.4f);   // let control come back first
            var sprites = group.Where(g => g != null).SelectMany(g => g.GetComponentsInChildren<tk2dSprite>(true)).ToList();
            var renderers = group.Where(g => g != null).SelectMany(g => g.GetComponentsInChildren<SpriteRenderer>(true)).ToList();
            foreach (GameObject g in group.Where(g => g != null))
                foreach (Collider2D c in g.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;
            for (float a = 1f; a > 0f; a -= Time.deltaTime / 0.8f)
            {
                foreach (tk2dSprite s in sprites) if (s != null) s.color = new Color(s.color.r, s.color.g, s.color.b, a);
                foreach (SpriteRenderer r in renderers) if (r != null) r.color = new Color(r.color.r, r.color.g, r.color.b, a);
                yield return null;
            }
            foreach (GameObject g in group) if (g != null) UnityEngine.Object.Destroy(g);
        }

        // For the first tests: where npc_control settles, in case a figure's Init sends it somewhere it can't talk from.
        private static IEnumerator ReportState(GameObject fig, string name)
        {
            yield return new WaitForSeconds(1f);
            PlayMakerFSM control = fig != null ? fig.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "npc_control") : null;
            if (control != null) DeityRunMod.Instance.Log($"Lost {name}'s npc_control is in state {control.ActiveStateName}");
        }
    }
}
