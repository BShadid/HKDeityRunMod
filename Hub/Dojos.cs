using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// The Nailmasters' dojos (0.9.47): once the plaza is clear, its upper left exit (left1, high up:
    /// claws needed) leads to Queen's Station (Fungus2_01), entered by its right1. The station's three
    /// left exits each lead to a Nailmaster's own hut, open once that Nailmaster has been rescued:
    ///
    ///   Fungus2_01[left1]   Mato   Room_nailmaster      Cyclone Slash
    ///   Fungus2_01[left2]   Sheo   Room_nailmaster_02   Great Slash
    ///   Fungus2_01[left3]   Oro    Room_nailmaster_03   Dash Slash
    ///
    /// (If the station's left exits are named otherwise, they're taken in name order and the log
    /// says so.) In their huts they teach as in the base game, with their own state machines. Once
    /// a Nailmaster's dojo is open they leave Dirtmouth's street, as the vendors do. A dojo not yet
    /// open turns the Knight back into the station with a word. The station's other ways out are
    /// sealed, and none of these rooms appear in loops.
    ///
    /// Both ends of each station-to-dojo trip are left exits, so the Knight arrives walking away from
    /// the gate they came through while the player is still holding left: that gate is walled off
    /// behind them until they let go of the direction or walk a few steps into the room.
    ///
    /// The station's bench heals as any bench does, but the respawn stays on Dirtmouth's bench:
    /// waking here after a death in a loop would be outside the loop.
    /// </summary>
    internal static class Dojos
    {
        public const string Station = "Fungus2_01";
        public const string StationEntrance = "right1";
        public const string PlazaGate = "left1";

        private sealed class Dojo
        {
            public string Npc, Scene, StationGate;
            public string Gate = "left1";
        }

        private static readonly Dojo[] All =
        {
            new Dojo { Npc = "Mato", Scene = "Room_nailmaster", StationGate = "left1" },
            new Dojo { Npc = "Sheo", Scene = "Room_nailmaster_02", StationGate = "left2" },
            new Dojo { Npc = "Oro", Scene = "Room_nailmaster_03", StationGate = "left3" },
        };

        /// <summary>The station and the three huts: hub rooms, never in a loop.</summary>
        public static readonly string[] Scenes = { Station, "Room_nailmaster", "Room_nailmaster_02", "Room_nailmaster_03" };

        public static bool IsNailmaster(string npc) => All.Any(d => d.Npc == npc);

        /// <summary>The station is reachable once the plaza is clear.</summary>
        public static bool StationOpen => Market.Open;

        public static bool DojoOpen(string npc) => Market.Open && DirtmouthFigures.IsRescued(npc);

        private const string ShutLine = "The way is dark and quiet. No master trains here yet.";
        private static string pendingNotice;
        private static bool checkedNames;

        public static void Hook()
        {
            On.GameManager.BeginSceneTransition += (orig, self, info) =>
            {
                try { Redirect(self.sceneName, info); }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Dojos: door check failed: {e.Message}"); }
                orig(self, info);
            };
            // The station's bench: rest, but wake in Dirtmouth.
            Modding.ModHooks.SetPlayerBoolHook += (name, value) =>
            {
                if (name == nameof(PlayerData.atBench) && value && InHub() && GameManager.instance.sceneName == Station)
                    GameManager.instance.StartCoroutine(RespawnHomeSoon());
                return value;
            };
        }

        private static bool InHub()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            return ls != null && ls.IsBorrowedLight && !ls.LoopActive && GameManager.instance != null;
        }

        private static IEnumerator RespawnHomeSoon()
        {
            yield return new WaitForSeconds(1f);
            BorrowedLightMod.RespawnAtHomeBench();
            BorrowedLightMod.Instance.Log("Dojos: rested at Queen's Station; the Knight still wakes on Dirtmouth's bench");
        }

        /// <summary>Trips out of the station and the huts go where the hub says, whatever their doors say.</summary>
        private static void Redirect(string from, GameManager.SceneLoadInfo info)
        {
            if (!InHub()) return;
            string to = info.SceneName;
            if (string.IsNullOrEmpty(to) || to.StartsWith("Menu_") || to.StartsWith("Quit_")) return;
            HeroController hero = HeroController.SilentInstance;
            if (hero == null || hero.cState.dead) return;

            Dojo fromDojo = All.FirstOrDefault(d => d.Scene == from);
            if (fromDojo != null)
            {
                if (to != Station || info.EntryGateName != StationGateOf(fromDojo)) Send(info, $"{from} led to {to}[{info.EntryGateName}]", Station, StationGateOf(fromDojo));
                return;
            }
            if (from != Station) return;
            if (to == Market.Plaza) return;
            Dojo dojo = All.FirstOrDefault(d => d.Scene == to || StationGateOf(d) == info.EntryGateName && to == Station);
            if (dojo != null && !DojoOpen(dojo.Npc))
            {
                pendingNotice = ShutLine;
                Send(info, $"{dojo.Npc}'s dojo is shut", Station, StationGateOf(dojo));
            }
        }

        private static void Send(GameManager.SceneLoadInfo info, string why, string scene, string gate)
        {
            BorrowedLightMod.Instance.Log($"Dojos: {why}; on to {scene}[{gate}]");
            info.SceneName = scene;
            info.EntryGateName = gate;
        }

        // The station's left exits as the game names them; assigned in name order if not left1-3.
        private static readonly Dictionary<string, string> gateByNpc = new Dictionary<string, string>();

        private static string StationGateOf(Dojo d) => gateByNpc.TryGetValue(d.Npc, out string g) ? g : d.StationGate;

        /// <summary>Called from Market.OnRoomEntered, between loops.</summary>
        public static void OnRoomEntered(string scene)
        {
            if (!InHub()) return;
            if (scene == Station) { WireStation(); Guard(scene); SayPending(); return; }
            Dojo dojo = All.FirstOrDefault(d => d.Scene == scene);
            if (dojo == null) return;
            Safety.SafeGround.Reset();
            var exits = Market.Exits(scene).ToList();
            List<TransitionPoint> ways = exits.Where(t => t.name == dojo.Gate).ToList();
            if (ways.Count == 0)
            {
                ways = exits;
                BorrowedLightMod.Instance.Log($"Dojos: {scene} has no {dojo.Gate}; its exits are {string.Join(", ", exits.Select(t => t.name))}");
            }
            foreach (TransitionPoint tp in ways) Market.Point(scene, tp.name, Station, StationGateOf(dojo));
            BorrowedLightMod.Instance.Log($"Dojos: in {dojo.Npc}'s dojo ({scene})");
            Guard(scene);
            try { NoBench(scene); }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Dojos: bench: {e.Message}"); }
            try { Blessings.BladeFeats.OnDojo(dojo.Npc, scene); }   // a Blade's training voucher (0.9.147)
            catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Blade feats: {e.Message}"); }
        }

        /// <summary>0.9.300 (user): no resting in a Nailmaster's hut (only Mato's has a bench). It stays as furniture, unlit.</summary>
        private static void NoBench(string scene)
        {
            foreach (RestBench b in Object.FindObjectsOfType<RestBench>())
            {
                if (b.gameObject.scene.name != scene) continue;
                foreach (PlayMakerFSM f in b.GetComponentsInChildren<PlayMakerFSM>(true)) f.enabled = false;
                foreach (Collider2D c in b.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;   // the trigger works with its scripts off
                b.enabled = false;
                foreach (Transform t in b.transform) t.gameObject.SetActive(false);   // its light, its motes, its prompt
                BorrowedLightMod.Instance.Log($"Dojos: the bench in {scene} is only furniture here ({b.name})");
            }
        }

        private static void WireStation()
        {
            Safety.SafeGround.Reset();
            List<TransitionPoint> exits = Market.Exits(Station).ToList();
            if (!checkedNames)
            {
                checkedNames = true;
                List<string> lefts = exits.Select(t => t.name).Where(n => n.StartsWith("left")).OrderBy(n => n).ToList();
                bool usual = All.All(d => lefts.Contains(d.StationGate));
                if (!usual)
                    for (int i = 0; i < All.Length && i < lefts.Count; i++) gateByNpc[All[i].Npc] = lefts[i];
                BorrowedLightMod.Instance.Log($"Dojos: Queen's Station's exits: {string.Join(", ", exits.Select(t => $"{t.name} -> {t.targetScene}[{t.entryPoint}]"))}" +
                    (usual ? "" : $"; the dojos take its left exits in name order: {string.Join(", ", All.Select(d => $"{d.Npc} {StationGateOf(d)}"))}"));
            }
            Market.Point(Station, StationEntrance, Market.Plaza, PlazaGate);
            foreach (Dojo d in All)
            {
                // A shut dojo's way turns the Knight back into the station, with a word (see Redirect).
                if (DojoOpen(d.Npc)) Market.Point(Station, StationGateOf(d), d.Scene, d.Gate);
                else Market.Point(Station, StationGateOf(d), Station, StationGateOf(d));
            }
            var used = new HashSet<string>(All.Select(StationGateOf)) { StationEntrance };
            foreach (TransitionPoint tp in exits)
                if (!used.Contains(tp.name)) Rewiring.Seal(Station, tp);
        }

        private static void SayPending()
        {
            if (pendingNotice == null) return;
            string text = pendingNotice;
            pendingNotice = null;
            GameManager.instance.StartCoroutine(SayWhenStanding(text));
        }

        private static IEnumerator SayWhenStanding(string text)
        {
            float waited = 0f;
            HeroController hero = HeroController.instance;
            while (waited < 5f && (hero == null || hero.cState.transitioning || !hero.CanInput()))
            {
                waited += 0.1f;
                yield return new WaitForSeconds(0.1f);
                hero = HeroController.instance;
            }
            Talk.Say(text);
        }

        // ---- The gate behind the Knight ----

        /// <summary>
        /// The gate the Knight came in by is held shut until the player lets go of the direction that
        /// leads back through it (for a moment), or the Knight is 3 units into the room. 0.9.47 only
        /// switched its trigger off, which left nothing in the way: with left held, the Knight walked
        /// on past the gate, off the edge of the room. From 0.9.49 a solid wall stands where the
        /// trigger is, put up once the Knight has walked in and has control.
        /// </summary>
        private static void Guard(string scene)
        {
            string gate = GameManager.instance.entryGateName;
            TransitionPoint tp = Market.Exits(scene).FirstOrDefault(t => t.name == gate);
            if (tp == null || tp.isADoor) return;
            Collider2D c = tp.GetComponent<Collider2D>();
            if (c == null || !c.enabled) return;
            Bounds area = c.bounds;   // before switching it off: a disabled collider has no bounds
            c.enabled = false;
            GameManager.instance.StartCoroutine(HoldShut(scene, tp, c, area));
        }

        private static IEnumerator HoldShut(string scene, TransitionPoint tp, Collider2D c, Bounds area)
        {
            GameObject wall = null;
            float released = 0f, waited = 0f;
            // Which side of the room the gate is on, by its name (the Knight may not be in place yet).
            bool gateOnLeft = tp.name.StartsWith("left") || !tp.name.StartsWith("right") && area.center.x < 10f;
            string why = "time";
            while (waited < 30f)
            {
                yield return null;
                waited += Time.deltaTime;
                if (tp == null || c == null || GameManager.instance.sceneName != scene) { if (wall != null) Object.Destroy(wall); yield break; }
                HeroController hero = HeroController.instance;
                if (hero == null || hero.cState.transitioning || !hero.acceptingInput) { released = 0f; continue; }

                if (wall == null) wall = MakeWall(scene, area, hero, gateOnLeft);

                // How far into the room, away from the gate.
                float into = gateOnLeft ? hero.transform.position.x - area.max.x : area.min.x - hero.transform.position.x;
                if (into > 3f) { why = "walked in"; break; }
                HeroActions a = InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;
                bool towards = a != null && (gateOnLeft ? a.left.IsPressed : a.right.IsPressed);
                released = towards ? 0f : released + Time.deltaTime;
                if (released >= 0.3f) { why = "let go"; break; }
            }
            if (wall != null) Object.Destroy(wall);
            if (c != null) c.enabled = true;
            BorrowedLightMod.Instance.Log($"Dojos: {scene}[{tp?.name}] behind the Knight is open again ({why}, {waited:0.0}s)");
        }

        /// <summary>A solid wall over the gate's trigger, on the terrain layer, kept clear of the Knight.</summary>
        private static GameObject MakeWall(string scene, Bounds area, HeroController hero, bool gateOnLeft)
        {
            var wall = new GameObject("BorrowedLight Dojo Gate Wall") { layer = 8 };
            UnityEngine.SceneManagement.Scene room = UnityEngine.SceneManagement.SceneManager.GetSceneByName(scene);
            if (room.IsValid()) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(wall, room);
            Bounds b = area;
            // Never over the Knight: if they stand in the trigger's area, the wall stops at their edge.
            Collider2D body = hero.GetComponent<Collider2D>();
            if (body != null && body.bounds.Intersects(b))
            {
                float edge = gateOnLeft ? body.bounds.min.x - 0.05f : body.bounds.max.x + 0.05f;
                float min = gateOnLeft ? b.min.x - 1f : edge;
                float max = gateOnLeft ? edge : b.max.x + 1f;
                b.SetMinMax(new Vector3(min, b.min.y, b.min.z), new Vector3(max, b.max.y, b.max.z));
            }
            wall.transform.position = new Vector3(b.center.x, b.center.y, 0f);
            var box = wall.AddComponent<BoxCollider2D>();
            box.size = new Vector2(Mathf.Max(0.5f, b.size.x), b.size.y + 4f);
            return wall;
        }
    }
}
