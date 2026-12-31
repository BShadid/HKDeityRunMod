using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Generation;
using UnityEngine;
using Random = System.Random;

namespace BorrowedLight.Hub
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
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls.RescueOrder.Count == 0)
            {
                var rng = new Random(unchecked(runSeed * 31 + 12345));
                ls.RescueOrder = NpcRoster.All.Select(n => n.Id).OrderBy(_ => rng.Next()).ToList();
                BorrowedLightMod.Instance.Log($"Lost this run, loop by loop: {string.Join(", ", ls.RescueOrder)}");
            }

            string id = !string.IsNullOrEmpty(BorrowedLightMod.GS.ForceRescue) && NpcRoster.Get(BorrowedLightMod.GS.ForceRescue) != null
                ? BorrowedLightMod.GS.ForceRescue
                : loop <= ls.RescueOrder.Count && !ls.Rescued.Contains(ls.RescueOrder[loop - 1])
                    ? ls.RescueOrder[loop - 1]
                    // Already rescued (Bretta the base-game way): the next one still lost, if any.
                    : ls.RescueOrder.FirstOrDefault(x => !ls.Rescued.Contains(x) && !ls.RescueByLoop.Any(kv => kv.Key < loop && kv.Value.Id == x));
            if (id == null || ls.Rescued.Contains(id))
            {
                ls.RescueByLoop.Remove(loop);
                BorrowedLightMod.Instance.Log($"  Nobody is lost in loop {loop}");
                return;
            }

            // Main-path rooms: link i arrives in room i + 1. Skip the first room and the guardian's.
            var candidates = new List<int>();
            for (int i = 1; i < layout.MainPath.Count; i++)
            {
                string entry = layout.MainPath[i].Entry;
                if (SceneOf(entry) == layout.GuardianScene || SceneOf(entry) == LoopPlans.DreamThreshold || !SideDoor(GateOf(entry))) continue;
                candidates.Add(i);
            }
            if (candidates.Count == 0)
            {
                // Short loops (test lengths) may have no room entered by a side door: any room but
                // the guardian's will do, the first included; they'll stand by one of its side doors.
                for (int i = 0; i < layout.MainPath.Count; i++)
                    if (SceneOf(layout.MainPath[i].Entry) != layout.GuardianScene && SceneOf(layout.MainPath[i].Entry) != LoopPlans.DreamThreshold) candidates.Add(i);
            }
            if (candidates.Count == 0)
            {
                ls.RescueByLoop.Remove(loop);
                BorrowedLightMod.Instance.LogWarn($"  No room for {id} in loop {loop}; they stay lost");
                return;
            }
            var later = candidates.Where(i => i >= layout.MainPath.Count / 3).ToList();
            var pick = later.Count > 0 ? later : candidates;
            var roomRng = new Random(unchecked(runSeed * 131 + loop * 977));
            int chosen = pick[roomRng.Next(pick.Count)];
            string at = layout.MainPath[chosen].Entry;
            ls.RescueByLoop[loop] = new RescueSpot { Id = id, Scene = SceneOf(at), Gate = GateOf(at) };
            BorrowedLightMod.Instance.Log($"  {NpcRoster.Get(id).Name} is lost in room {chosen + 1}, {at}");
        }

        /// <summary>Every room entered during a loop: stands the lost NPC in theirs.</summary>
        public static void OnRoomEntered(string scene)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            int loop = ls.LoopsCompleted + 1;
            if (!ls.LoopActive || !ls.RescueByLoop.TryGetValue(loop, out RescueSpot spot)) return;
            if (spot.Scene != scene || DirtmouthFigures.IsRescued(spot.Id)) return;
            GameManager.instance.StartCoroutine(SpawnSoon(spot));
        }

        // A frame later, so the room's gates and floors are in place.
        internal static IEnumerator SpawnSoon(RescueSpot spot)
        {
            yield return null;
            try { Spawn(spot); }
            catch (Exception e) { BorrowedLightMod.Instance.LogError($"Couldn't stand {spot.Id} in {spot.Scene}: {e}"); }
        }

        private static void Spawn(RescueSpot spot)
        {
            // 0.9.217: Cornifer stands in a descent the same way (CorniferVisit), with his own talk.
            // 0.9.259: and the Mask Maker (MaskMakerVisit). "cornifer" below means a visitor like them.
            bool mask = spot.Id == MaskMakerVisit.Id;
            bool cornifer = spot.Id == CorniferVisit.Id || mask;
            Npc n = mask ? MaskMakerVisit.Figure : cornifer ? CorniferVisit.Figure : NpcRoster.Get(spot.Id);
            GameObject template = mask ? MaskMakerVisit.Template : cornifer ? CorniferVisit.Template : NpcRoster.LostTemplate(spot.Id) ?? NpcRoster.Template(spot.Id);
            if (n == null || template == null)
            {
                BorrowedLightMod.Instance.LogWarn($"No figure to stand {spot.Id} in {spot.Scene}");
                return;
            }
            var doors = UnityEngine.Object.FindObjectsOfType<TransitionPoint>().Where(t => t.gameObject.scene.name == spot.Scene).ToList();
            // The door they came in by, or (for a room entered from above or below) any side door.
            TransitionPoint door = doors.FirstOrDefault(t => t.name == spot.Gate && SideDoor(t.name))
                ?? doors.Where(t => SideDoor(t.name)).OrderBy(t => t.name).FirstOrDefault();
            if (door == null)
            {
                BorrowedLightMod.Instance.LogWarn($"No side door in {spot.Scene} to stand {n.Name} by");
                return;
            }

            // On the floor the Knight walks in on, a few steps inside (0.9.75): found by walking in from
            // where the Knight arrives, half a unit at a time, over solid floor only (no gap, no wall, no
            // step up the Knight couldn't take, room overhead, no hazard), so the spot can be reached
            // and they stand on something. 0.6.8-0.9.74 cast down from a few spots ahead, which could
            // find a ledge or a floor the way in doesn't reach.
            // The door they came in by first; if there's no floor to walk in on there, the door the
            // loop leaves the room by (the Knight passes both).
            var tryDoors = new List<TransitionPoint> { door };
            string exitGate = BorrowedLightMod.LS.Links?.Where(l => SceneOf(l.Exit) == spot.Scene).Select(l => GateOf(l.Exit)).FirstOrDefault(g => SideDoor(g) && g != door.name);
            TransitionPoint exitDoor = exitGate == null ? null : doors.FirstOrDefault(t => t.name == exitGate);
            if (exitDoor != null) tryDoors.Add(exitDoor);

            bool fromLeft = false;
            Vector3 d = Vector3.zero;
            Vector3? at = null;
            string how = "";
            List<Vector3> walk = new List<Vector3>();
            string stopped = "";
            foreach (TransitionPoint tryDoor in tryDoors)
            {
                door = tryDoor;
                fromLeft = door.name.StartsWith("left");
                d = door.respawnMarker != null ? door.respawnMarker.transform.position : door.transform.position;
                walk = WalkIn(new Vector2(d.x, d.y), fromLeft ? 1f : -1f, 10f, out stopped);
                if (walk.Count > 0) break;
                BorrowedLightMod.Instance.Log($"Lost {n.Name}: no floor to stand on inside {spot.Scene}[{door.name}] ({stopped})");
            }
            if (walk.Count > 0)
            {
                // About 5 in if the floor goes that far, else as far as it goes; never right in the doorway
                // if there's more room than that.
                Vector3 pick = walk.Where(w => Mathf.Abs(w.x - d.x) <= 5.25f).LastOrDefault();
                if (pick == default(Vector3)) pick = walk[0];
                if (InWater(pick))
                {
                    var dry = walk.Where(w => !InWater(w)).ToList();
                    if (dry.Count > 0) pick = dry.OrderBy(w => Mathf.Abs(Mathf.Abs(w.x - d.x) - 5f)).First();
                    else { walk.Clear(); stopped += "; all of it under water"; }
                }
                if (walk.Count > 0)
                {
                    at = pick;
                    how = $"walked {Mathf.Abs(walk[walk.Count - 1].x - d.x):0.0} in along the floor ({stopped})";
                }
                else how = $"no dry floor to walk in on ({stopped})";
            }
            else
            {
                how = $"no floor to walk in on ({stopped})";
            }
            if (at == null)
            {
                if (cornifer)
                {
                    // 0.9.218: Cornifer has no rescue to fall back on: any wide enough floor in the room
                    // will do (Waterways_07's doors open over drops, so he was never placed in loop 5).
                    Vector3? anywhere = Platform(-2.8f, 2.8f, new Vector2(d.x, d.y), out string where);
                    if (anywhere == null) { BorrowedLightMod.Instance.LogWarn($"{n.Name}: no floor anywhere in {spot.Scene} for him; he isn't met this descent"); return; }
                    at = anywhere;
                    how = where;
                }
                else
                {
                BorrowedLightMod.Instance.LogWarn($"No solid floor inside {spot.Scene}[{door.name}] to stand {n.Name} on: {how}; they're rescued without being met");
                if (BorrowedLightMod.LS.Rescued.Add(spot.Id))
                    BorrowedLightMod.Instance.Log($"Rescued {n.Name}: they'll be in Dirtmouth");
                return;
                }
            }

            // Facing the door the Knight comes in by. Lost Bretta keeps her own pose and has no props.
            bool own = NpcRoster.LostTemplate(spot.Id) == null;
            var group = FigureBuilder.Build(n, template, at.Value, faceRight: !fromLeft, $"Lost {n.Name}", withProps: own);
            // Their whole width on the floor walked (0.9.146): the walk finds a spot for their middle,
            // and Leg Eater with his seat hung half over Crossroads_18's drop. Moved toward the door
            // until all of them (props too) stands over floor the walk crossed.
            if (walk.Count > 0)
            {
                Vector3 fitted = Fit(group, at.Value, walk.Where(w => !InWater(w)).DefaultIfEmpty(at.Value).ToList(), d.x, out string fit, out bool hangs, out float left, out float right);
                // Still hanging over (0.9.148): the floor by the door is shorter than they are (lost
                // Bretta on Fungus2_19's ledge, 2.3 wide on 1.5 of floor). Somewhere else in the room,
                // then: the nearest floor wide enough for all of them.
                if (hangs)
                {
                    Vector3? wide = Platform(left, right, new Vector2(d.x, walk[0].y), out string where);
                    if (wide.HasValue) { fitted = wide.Value; fit = where; }
                    else fit += "; no wider floor found in the room";
                }
                if (fitted != at.Value)
                {
                    Vector3 move = fitted - at.Value;
                    foreach (GameObject g in group) if (g != null) g.transform.position += move;
                    at = fitted;
                }
                if (fit != null) how += $"; {fit}";
            }
            // As on Dirtmouth's street: feet on the floor found, lifted if the sprite reaches below it.
            FigureBuilder.GroundTo(group, at.Value.y, onlyLift: true);
            GameObject fig = group[0];

            if (mask) { MaskMakerVisit.MakeTalkable(fig, spot); BorrowedLightMod.Instance.Log($"The Mask Maker stands in {spot.Scene}, {Mathf.Abs(at.Value.x - d.x):0.0} inside {door.name}; {how}"); return; }
            if (cornifer) { CorniferVisit.MakeTalkable(fig, spot); BorrowedLightMod.Instance.Log($"Cornifer stands in {spot.Scene}, {Mathf.Abs(at.Value.x - d.x):0.0} inside {door.name}; {how}"); return; }
            if (!MakeTalkable(fig, spot, group))
            {
                // Without a working conversation, rescue them on approach so the run isn't stuck.
                BorrowedLightMod.Instance.LogWarn($"{n.Name}'s conversation couldn't be set up; they're rescued on sight");
                Rescue(spot, group);
                return;
            }
            BorrowedLightMod.Instance.Log($"Lost {n.Name} stands in {spot.Scene}, {Mathf.Abs(at.Value.x - d.x):0.0} inside {door.name}, {at.Value.y - d.y:+0.0;-0.0} from where the Knight comes in; {how}");
            GameManager.instance.StartCoroutine(ReportState(fig, n.Name));
        }

        /// <summary>
        /// The standing spot, of those walked, where the figure's whole width (its pictures and props)
        /// lies over the floor between the door and the last spot reached: the farthest in, up to
        /// about 5 in, that fits; else the one that hangs over least.
        /// </summary>
        private static Vector3 Fit(List<GameObject> group, Vector3 at, List<Vector3> walk, float doorX, out string fit, out bool hangs, out float left, out float right)
        {
            fit = null;
            hangs = false;
            left = right = 0f;
            Bounds? extent = null;
            foreach (GameObject g in group)
            {
                if (g == null) continue;
                foreach (Renderer pic in g.GetComponentsInChildren<Renderer>())
                {
                    if (!pic.enabled || !(pic is MeshRenderer || pic is SpriteRenderer)) continue;
                    if (extent.HasValue) { Bounds e = extent.Value; e.Encapsulate(pic.bounds); extent = e; }
                    else extent = pic.bounds;
                }
            }
            if (!extent.HasValue) return at;
            left = extent.Value.min.x - at.x;
            right = extent.Value.max.x - at.x;
            float l = left, r = right;
            float lo = Mathf.Min(doorX, walk.Min(w => w.x)), hi = Mathf.Max(doorX, walk.Max(w => w.x));
            float Over(Vector3 w) => Mathf.Max(0f, lo - (w.x + l)) + Mathf.Max(0f, (w.x + r) - hi);
            if (Over(at) <= 0.01f) return at;

            var fits = walk.Where(w => Over(w) <= 0.01f).ToList();
            Vector3 pick = fits.Count > 0
                ? fits.Where(w => Mathf.Abs(w.x - doorX) <= 5.25f).DefaultIfEmpty(fits.OrderBy(w => Mathf.Abs(w.x - doorX)).First()).Last()
                : walk.OrderBy(Over).First();
            hangs = fits.Count == 0;
            fit = fits.Count > 0
                ? $"moved {Mathf.Abs(pick.x - at.x):0.0} toward the door so all {extent.Value.size.x:0.0} of them stands on the floor (it hung {Over(at):0.0} over)"
                : $"{extent.Value.size.x:0.0} wide, more than the floor walked; placed hanging over least ({Over(pick):0.0})";
            return pick;
        }

        /// <summary>
        /// The nearest floor in the whole room wide enough for the figure (its extent left and right
        /// of its spot, with a little to spare): every upward-facing terrain surface, in columns a
        /// quarter unit apart, tried as a middle; the floor must run flat under all of them, with
        /// room overhead, no hazard and no doorway close by. Nearest to where the Knight comes in,
        /// counting climbing up as twice the distance.
        /// </summary>
        /// <summary>
        /// Inside the room, not on top of its outer walls (0.9.208): lost Salubra was put on
        /// Fungus2_11's left wall top, out of sight (x 3, 8 up), heard but not seen. Looking left
        /// and right from just above the floor, terrain must be met both ways before the room's edge.
        /// </summary>
        private static bool Enclosed(float x, float y, float width)
        {
            Vector2 from = new Vector2(x, y + 1f);
            bool l = Physics2D.Raycast(from, Vector2.left, x + 1f, Terrain).collider != null;
            bool r = Physics2D.Raycast(from, Vector2.right, width - x + 1f, Terrain).collider != null;
            return l && r;
        }

        /// <summary>Clear height over a floor found elsewhere in the room: the tallest figure (Cornifer, ~3) and some.</summary>
        private const float PlatformHeadroom = 3.75f;

        /// <summary>
        /// What hides a secret area until it's found: the game's masks (objects named for a mask or a roof,
        /// drawn in front of the room, often with an Unmasker or Remasker; and the "Secret Mask"/"Hidden" covers).
        /// </summary>
        private static List<(string name, UnityEngine.Bounds b)> Covers()
        {
            var list = new List<(string, UnityEngine.Bounds)>();
            foreach (Renderer r in UnityEngine.Object.FindObjectsOfType<Renderer>())
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                string n = r.gameObject.name.ToLowerInvariant();
                string p = r.transform.parent != null ? r.transform.parent.name.ToLowerInvariant() : "";
                bool named = n.Contains("mask") || n.Contains("roof") || n.Contains("secret") || n.Contains("hidden") || p.Contains("mask") || p.Contains("secret") || p.Contains("roof");
                if (!named || n.Contains("masker")) continue;
                if (r.transform.position.z > 0.5f) continue;   // in front of the play, not a backdrop
                UnityEngine.Bounds b = r.bounds;
                if (b.size.x < 1f || b.size.y < 1f) continue;
                list.Add((r.gameObject.name, b));
            }
            return list;
        }

        private static Vector3? Platform(float left, float right, Vector2 near, out string found)
        {
            found = null;
            float width = GameManager.instance != null ? GameManager.instance.sceneWidth : 0f;
            float height = GameManager.instance != null ? GameManager.instance.sceneHeight : 0f;
            if (width <= 0f || height <= 0f) return null;
            const float Step = 0.25f, Spare = 0.4f;
            var doors = UnityEngine.Object.FindObjectsOfType<TransitionPoint>()
                .Select(t => t.GetComponent<Collider2D>()).Where(c => c != null).Select(c => c.bounds).ToList();
            // 0.9.288 (user: Cornifer stood in Fungus2_06's hidden room, inside the black): a secret area's cover
            // (a mask drawn in front of it until the Knight finds the way in) rules out any floor under it.
            var covers = Covers();
            int hidden = 0;

            Vector3? best = null;
            float bestScore = float.MaxValue;
            int tried = 0, sealedOff = 0;
            HashSet<int> open = null;   // worked out for the first floor that passes everything else
            for (float x = Step; x < width; x += Step)
            {
                foreach (RaycastHit2D h in Physics2D.RaycastAll(new Vector2(x, height + 2f), Vector2.down, height + 4f, Terrain))
                {
                    if (h.collider == null || h.collider.isTrigger || h.normal.y < 0.7f) continue;
                    Collider2D buried = Physics2D.OverlapPoint(h.point + Vector2.up * 0.15f, Terrain);
                    if (buried != null && !buried.isTrigger) continue;
                    float y = h.point.y;
                    Vector3 spot = new Vector3(x, y, 0f);
                    float dy = y - near.y;
                    float score = Mathf.Abs(x - near.x) + (dy > 0f ? 2f * dy : -dy);
                    if (score >= bestScore) continue;
                    tried++;
                    // 0.9.241: room for all of them overhead. 2.5 let Cornifer (about 3 tall) stand in
                    // the hollow under Crossroads_18's thin ledge, inside the stonework the art draws.
                    if (!Flat(x + left - Spare, x + right + Spare, y, PlatformHeadroom)) continue;
                    if (Hazard(new Vector2(x, y))) continue;
                    if (!Enclosed(x, y, width)) continue;
                    // 0.9.222: not on the room's roof, out of reach (Cornifer stood in Fungus1_26's top
                    // corner): a floor near the top edge, or with no ceiling over it, is passed over.
                    if (y > height - 3f) continue;
                    if (Physics2D.Raycast(new Vector2(x, y + 0.5f), Vector2.up, height - y + 2f, Terrain).collider == null && y > near.y + 6f) continue;
                    if (doors.Any(b => b.min.x - 2f < x + right && b.max.x + 2f > x + left && b.min.y - 2f < y + 3f && b.max.y + 2f > y)) continue;
                    if (covers.Any(c => c.b.min.x < x + right && c.b.max.x > x + left && c.b.min.y < y + 2.5f && c.b.max.y > y + 0.5f)) { hidden++; continue; }
                    open = open ?? OpenAir(near, width, height);
                    if (open.Count > 0 && !InOpenAir(open, new Vector2(x, y + 1f), Mathf.CeilToInt(width))) { sealedOff++; continue; }
                    best = spot;
                    bestScore = score;
                }
            }
            if (hidden > 0 || covers.Count > 0)
                BorrowedLightMod.Instance.Log($"Wanderers: {covers.Count} secret cover(s) in the room ({string.Join(", ", covers.Select(c => c.name).Distinct().Take(6))}); {hidden} floor(s) under them passed over");
            if (sealedOff > 0) BorrowedLightMod.Instance.Log($"Wanderers: {sealedOff} floor(s) inside the walls passed over (no open way to them from the door)");
            if (best.HasValue)
                found = $"the floor by the door was too short for all {right - left:0.0} of them; moved to a wider floor at ({best.Value.x:0.0}, {best.Value.y:0.0}), " +
                    $"{best.Value.x - near.x:+0.0;-0.0} across and {best.Value.y - near.y:+0.0;-0.0} up from where the Knight comes in ({PlatformHeadroom} clear overhead)";
            return best;
        }

        /// <summary>
        /// 0.9.299 (user: Cornifer stood in Fungus2_06's wall again): the air that joins up with the way in. The
        /// rooms' walls are outlines with nothing in them, so a roof's back inside the rock looked like a wide,
        /// clear floor. From where the Knight comes in, a cell at a time (the rooms are built on a grid of 1),
        /// wherever no ground stands between two cells. What a breakable wall or a shut gate closes off counts as closed.
        /// </summary>
        private static HashSet<int> OpenAir(Vector2 near, float width, float height)
        {
            var open = new HashSet<int>();
            int w = Mathf.CeilToInt(width), h = Mathf.CeilToInt(height);
            Vector2 from = near + Vector2.up;
            var next = new Queue<int>();
            Vector2 Middle(int i, int j) => new Vector2(i + 0.5f, j + 0.5f);
            void Try(int i, int j, Vector2 at)
            {
                if (i < 0 || j < 0 || i >= w || j >= h || open.Contains(j * w + i)) return;
                if (SolidBetween(at, Middle(i, j))) return;
                open.Add(j * w + i);
                next.Enqueue(j * w + i);
            }
            for (int i = Mathf.FloorToInt(from.x) - 2; i <= Mathf.FloorToInt(from.x) + 2; i++)
                for (int j = Mathf.FloorToInt(from.y) - 2; j <= Mathf.FloorToInt(from.y) + 2; j++)
                    Try(i, j, from);
            while (next.Count > 0)
            {
                int c = next.Dequeue(), i = c % w, j = c / w;
                Vector2 at = Middle(i, j);
                Try(i + 1, j, at); Try(i - 1, j, at); Try(i, j + 1, at); Try(i, j - 1, at);
            }
            // Next to nothing reached: the way in itself is odd (a door over a drop); no use as a rule then.
            if (open.Count < 20)
            {
                BorrowedLightMod.Instance.Log($"Wanderers: only {open.Count} cells of open air by the door; floors aren't checked for a way to them");
                open.Clear();
            }
            return open;
        }

        private static bool InOpenAir(HashSet<int> open, Vector2 at, int w)
        {
            for (int i = Mathf.FloorToInt(at.x) - 1; i <= Mathf.FloorToInt(at.x) + 1; i++)
                for (int j = Mathf.FloorToInt(at.y); j <= Mathf.FloorToInt(at.y) + 1; j++)
                    if (i >= 0 && i < w && open.Contains(j * w + i) && !SolidBetween(at, new Vector2(i + 0.5f, j + 0.5f))) return true;
            return false;
        }

        private static readonly RaycastHit2D[] between = new RaycastHit2D[8];

        private static bool SolidBetween(Vector2 a, Vector2 b)
        {
            int n = Physics2D.LinecastNonAlloc(a, b, between, Terrain);
            for (int k = 0; k < n; k++) if (between[k].collider != null && !between[k].collider.isTrigger) return true;
            return false;
        }

        /// <summary>Floor at about this height all the way from one x to the other, with room above it.</summary>
        private static bool Flat(float from, float to, float y, float headroom = 2.5f)
        {
            for (float x = from; x <= to + 0.01f; x += 0.25f)
            {
                float? f = SolidFloor(new Vector2(x, y + 0.6f), 1.2f);
                if (!f.HasValue || Mathf.Abs(f.Value - y) > 0.3f) return false;
                if (SolidAlong(new Vector2(x, f.Value + 0.1f), Vector2.up, headroom)) return false;
            }
            return true;
        }

        private const int Terrain = 1 << 8;

        /// <summary>
        /// Solid floor under a point: the first upward-facing terrain surface below it that isn't buried
        /// in other terrain, skipping one the point starts inside. Null if none within depth.
        /// </summary>
        private static float? SolidFloor(Vector2 from, float depth)
        {
            foreach (RaycastHit2D h in Physics2D.RaycastAll(from, Vector2.down, depth, Terrain).OrderBy(h => h.distance))
            {
                if (h.collider == null || h.collider.isTrigger) continue;
                if (h.distance < 0.01f) continue;      // started inside it
                if (h.normal.y < 0.7f) continue;       // a wall's or steep slope's side, not a floor
                Collider2D buried = Physics2D.OverlapPoint(h.point + Vector2.up * 0.15f, Terrain);
                if (buried != null && !buried.isTrigger) continue;
                return h.point.y;
            }
            return null;
        }

        private static bool SolidAlong(Vector2 from, Vector2 dir, float distance) =>
            Physics2D.RaycastAll(from, dir, distance, Terrain).Any(h => h.collider != null && !h.collider.isTrigger && h.distance > 0.01f);

        /// <summary>Something that hurts the Knight close to a spot (spikes, acid, thorns).</summary>
        private static bool Hazard(Vector2 at) =>
            Physics2D.OverlapCircleAll(at + Vector2.up * 0.6f, 1f).Any(c => c != null && c.GetComponent<DamageHero>() != null) || InWater(at);

        /// <summary>
        /// Standing in water (0.9.221): Cornifer was put at the bottom of Ruins1_27's fountain pool,
        /// out of reach. Any trigger at the figure's knees or chest whose object, or a component on it,
        /// is named for water.
        /// </summary>
        internal static bool InWater(Vector2 at)
        {
            foreach (float up in new[] { 0.6f, 1.5f })
                foreach (Collider2D c in Physics2D.OverlapCircleAll(at + Vector2.up * up, 0.4f))
                {
                    if (c == null || !c.isTrigger) continue;
                    if (c.gameObject.name.ToLowerInvariant().Contains("water")) return true;
                    if (c.GetComponents<Component>().Any(k => k != null && k.GetType().Name.ToLowerInvariant().Contains("water"))) return true;
                    if (c.GetComponents<PlayMakerFSM>().Any(f => f.FsmName.ToLowerInvariant().Contains("water"))) return true;
                }
            return false;
        }

        /// <summary>
        /// The standing spots on the way in from a door: from the floor under where the Knight arrives,
        /// in half-unit steps over continuous floor (steps up to 0.9, drops to 1.5), stopping at a wall,
        /// a gap or a low ceiling. Spots near a hazard are walked past but not stood on.
        /// </summary>
        private static List<Vector3> WalkIn(Vector2 arrive, float inward, float maxDistance, out string stopped)
        {
            var spots = new List<Vector3>();
            float? y0 = SolidFloor(arrive + Vector2.up * 0.5f, 8f);
            if (!y0.HasValue) { stopped = "nothing under where the Knight arrives"; return spots; }
            float x = arrive.x, y = y0.Value;
            stopped = $"went the full {maxDistance:0}";
            for (float gone = 0.5f; gone <= maxDistance; gone += 0.5f)
            {
                float nx = arrive.x + inward * gone;
                if (SolidAlong(new Vector2(x, y + 0.6f), new Vector2(inward, 0f), 0.5f)) { stopped = $"a wall {gone:0.0} in"; break; }
                float? ny = SolidFloor(new Vector2(nx, y + 1.2f), 3f);
                if (!ny.HasValue || ny.Value < y - 1.5f) { stopped = $"a gap or drop {gone:0.0} in"; break; }
                if (ny.Value > y + 0.9f) { stopped = $"a step too high {gone:0.0} in"; break; }
                if (SolidAlong(new Vector2(nx, ny.Value + 0.1f), Vector2.up, 1.8f)) { stopped = $"a low ceiling {gone:0.0} in"; break; }
                x = nx; y = ny.Value;
                if (gone >= 1.5f && !Hazard(new Vector2(x, y))) spots.Add(new Vector3(x, y, 0f));
            }
            return spots;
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
            if (BorrowedLightMod.LS.Rescued.Add(spot.Id))
                BorrowedLightMod.Instance.Log($"Rescued {NpcRoster.Get(spot.Id)?.Name ?? spot.Id}: they'll be in Dirtmouth");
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
            if (control != null) BorrowedLightMod.Instance.Log($"Lost {name}'s npc_control is in state {control.ActiveStateName}");
        }
    }
}
