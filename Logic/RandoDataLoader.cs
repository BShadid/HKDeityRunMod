using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;

namespace BorrowedLight.Logic
{
    /// <summary>
    /// Reads room data and logic from the installed RandomizerMod at runtime.
    /// RandomizerMod is LGPL-2.1: reading its files from its own assembly, rather than
    /// copying them into this mod, keeps that boundary clean. Requires RandomizerMod installed.
    /// </summary>
    public static class RandoDataLoader
    {
        private static LogicData cached;

        public static LogicData Load()
        {
            if (cached != null) return cached;

            Assembly rando = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "RandomizerMod");
            if (rando == null)
                throw new InvalidOperationException("RandomizerMod is not installed; Borrowed Light needs it for room logic.");

            var data = new LogicData();

            // Data/transitions.json: direction and one-way sides of every exit.
            JObject gateData = (JObject)Read(rando, "Data.transitions.json");
            // Logic/transitions.json: what it takes to reach each exit.
            JArray gateLogic = (JArray)Read(rando, "Logic.transitions.json");
            foreach (JObject t in gateLogic)
            {
                string name = (string)t["Name"];
                if (!(gateData[name] is JObject d)) continue;
                data.AddGate(new GateInfo
                {
                    Name = name,
                    Scene = (string)t["sceneName"],
                    Gate = (string)t["gateName"],
                    Direction = (string)d["Direction"],
                    Sides = (string)d["Sides"],
                    VanillaTarget = (string)d["VanillaTarget"],
                    Logic = LogicExpr.Parse(Stricter((string)t["sceneName"], name, (string)t["logic"])),
                });
            }

            foreach (JObject w in (JArray)Read(rando, "Logic.waypoints.json"))
                data.Waypoints[(string)w["name"]] = LogicExpr.Parse((string)w["logic"] ?? "FALSE");

            foreach (var kv in (JObject)Read(rando, "Logic.macros.json"))
                data.AddMacro(kv.Key, kv.Value.Type == JTokenType.Null ? null : (string)kv.Value);

            foreach (var kv in (JObject)Read(rando, "Data.rooms.json"))
                data.MapAreaOfScene[kv.Key] = (string)kv.Value["MapArea"];

            LoadPickups(rando, data);

            int pickups = data.PickupsByScene.Values.Sum(l => l.Count);
            BorrowedLightMod.Instance.Log($"Loaded room logic: {data.Gates.Count} exits, {data.Waypoints.Count} waypoints, {pickups} pickup spots");
            cached = data;
            return data;
        }

        // Pools whose locations are shinies or chests in the base game.
        // A HashSet, not an array: array.Contains is an extension method, and the game's assembly has a
        // global extension named Contains whose signature needs PlayMaker, which this mod doesn't reference.
        private static readonly HashSet<string> PickupPools = new HashSet<string>
            { "Skill", "Charm", "Mask", "Vessel", "Notch", "Ore", "Relic", "Key", "Geo" };

        // Locations in those pools that are NPCs or shops, not pickups lying in a room.
        public static readonly HashSet<string> NotPickups = new HashSet<string>
        {
            "Sly", "Sly_(Key)", "Iselda", "Salubra", "Salubra_(Requires_Charms)", "Leg_Eater",
            "Grubfather", "Seer", "Egg_Shop", "Start", "Focus", "Lemm",
        };

        /// <summary>
        /// Borrowed Light's own additions to a spot's logic, added with "+": jumps the randomizer's logic
        /// allows that are too precise to ask of a regular player. Fungus1_11's journal (0.9.194):
        /// reachable with the left claw alone only by a very tight jump, so it needs the right claw.
        /// </summary>
        /// <summary>
        /// 0.9.218: whole rooms Borrowed Light asks more of, added with "+" to every exit's logic in them.
        /// Fungus1_15, outside Sheo's hut: its way across needs a dash (Mothwing Cloak or Crystal Heart),
        /// whatever the randomizer's logic allows.
        /// </summary>
        public static readonly Dictionary<string, string> StricterRooms = new Dictionary<string, string>
        {
            { "Fungus1_15", "LEFTDASH | RIGHTDASH | LEFTSUPERDASH | RIGHTSUPERDASH" },
        };

        /// <summary>
        /// 0.9.222: single exits Borrowed Light asks more of. Waterways_06[right1] needs Crystal Heart, or
        /// Monarch Wings with Isma's Tear.
        /// </summary>
        public static readonly Dictionary<string, string> StricterGates = new Dictionary<string, string>
        {
            { "Waterways_06[right1]", "LEFTSUPERDASH | RIGHTSUPERDASH | (WINGS + ACID)" },
        };

        private static string Stricter(string scene, string gate, string logic)
        {
            if (logic == null) return "FALSE";
            if (scene != null && StricterRooms.TryGetValue(scene, out string more)) logic = $"({logic}) + ({more})";
            if (gate != null && StricterGates.TryGetValue(gate, out string gateMore)) logic = $"({logic}) + ({gateMore})";
            return logic;
        }

        public static readonly Dictionary<string, string> StricterPickups = new Dictionary<string, string>
        {
            { "Wanderer's_Journal-Greenpath_Lower", "RIGHTCLAW" },
        };

        private static void LoadPickups(Assembly rando, LogicData data)
        {
            JObject locationData = (JObject)Read(rando, "Data.locations.json");
            var logicByName = new Dictionary<string, string>();
            foreach (JObject l in (JArray)Read(rando, "Logic.locations.json"))
                logicByName[(string)l["name"]] = (string)l["logic"];

            foreach (JObject pool in (JArray)Read(rando, "Data.pools.json"))
            {
                string poolName = (string)pool["Name"];
                if (!(pool["IncludeLocations"] is JArray names)) continue;

                if (!data.LocationsByPool.TryGetValue(poolName, out var all)) data.LocationsByPool[poolName] = all = new List<string>();
                foreach (JToken n in names) all.Add((string)n);

                if (!PickupPools.Contains(poolName)) continue;

                foreach (JToken n in names)
                {
                    string name = (string)n;
                    if (!(locationData[name] is JObject d)) continue;
                    string scene = (string)d["SceneName"];

                    if (poolName == "Skill") data.SkillScenes.Add(scene);
                    if (NotPickups.Contains(name) || !logicByName.TryGetValue(name, out string logic)) continue;
                    if (StricterPickups.TryGetValue(name, out string more) && logic != null) logic = $"({logic}) + {more}";
                    data.AddPickup(scene, name, LogicExpr.Parse(logic ?? "FALSE"));
                }
            }
        }

        private static JToken Read(Assembly rando, string file)
        {
            string resource = "RandomizerMod.Resources." + file;
            using (Stream s = rando.GetManifestResourceStream(resource))
            {
                if (s == null) throw new InvalidOperationException($"RandomizerMod resource not found: {resource}");
                using (var reader = new StreamReader(s))
                    return JToken.Parse(reader.ReadToEnd());   // Newtonsoft skips the files' // comments
            }
        }
    }
}
