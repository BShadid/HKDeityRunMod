using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace BorrowedLight.Safety
{
    /// <summary>
    /// 0.9.224: the mod was Deity Run until then, and its old name is in what it saved. The Modding API
    /// names the settings file after the mod's class and keeps each save's data under the mod's name;
    /// ItemChanger keeps the mod's pickups by their class and assembly, and by names the mod gave them.
    /// So before the mod's first settings are read, the old settings file is copied under the new name,
    /// and each save's .modded.json still in the old name is put into the new one. Every save changed is
    /// first copied beside itself (…modded.json.deity-run); the old settings file is left as it was.
    ///
    /// Once done there's nothing left in the old name, so later starts only look.
    /// </summary>
    internal static class OldName
    {
        private const string OldId = "DeityRun", NewId = "BorrowedLight";
        private const string OldTitle = "\"Deity Run\"", NewTitle = "\"Borrowed Light\"";   // quoted, as a JSON key or value
        private const string Kept = ".deity-run";

        private static readonly List<string> said = new List<string>(), troubles = new List<string>();

        /// <summary>Called as the mod is made, before the Modding API reads its settings. Hands its argument back.</summary>
        public static string CarriedOver(string title)
        {
            try { Convert(Application.persistentDataPath); }
            catch (Exception e) { Trouble($"couldn't look through the saves: {e.Message}"); }
            return title;
        }

        internal static void Convert(string folder)
        {
            string oldSettings = Path.Combine(folder, OldId + "Mod.GlobalSettings.json");
            string newSettings = Path.Combine(folder, NewId + "Mod.GlobalSettings.json");
            try
            {
                if (File.Exists(oldSettings) && !File.Exists(newSettings))
                {
                    Write(newSettings, Renamed(File.ReadAllText(oldSettings)));
                    said.Add("the settings and the record of past runs are carried over");
                }
            }
            catch (Exception e) { Trouble($"the settings couldn't be carried over: {e.Message}"); }

            foreach (string save in Directory.GetFiles(folder, "user*.modded.json").Where(f => f.EndsWith(".modded.json")))
            {
                string name = Path.GetFileName(save);
                try
                {
                    string text = File.ReadAllText(save);
                    if (!text.Contains(OldId) && !text.Contains(OldTitle)) continue;
                    // Already carried over, then opened once more with the old build, which leaves an
                    // empty run of its own beside the real one: the real one stands.
                    if (text.Contains(NewTitle + ":"))
                    {
                        said.Add($"{name} holds both names' data; the new name's is used, the file left as it is");
                        continue;
                    }
                    string kept = save + Kept;
                    for (int n = 2; File.Exists(kept); n++) kept = save + Kept + n;
                    File.Copy(save, kept);
                    Write(save, Renamed(text));
                    said.Add($"{name} carried over (as it was: {Path.GetFileName(kept)})");
                }
                catch (Exception e) { Trouble($"{name} couldn't be carried over: {e.Message}"); }
            }
        }

        private static string Renamed(string text) => text.Replace(OldId, NewId).Replace(OldTitle, NewTitle);

        /// <summary>Written whole beside the file first, so a write cut short can't leave half a save.</summary>
        private static void Write(string path, string text)
        {
            string part = path + ".part";
            File.WriteAllText(part, text, new UTF8Encoding(false));
            if (File.Exists(path)) File.Delete(path);
            File.Move(part, path);
        }

        private static void Trouble(string what) => troubles.Add(what);

        /// <summary>The log isn't there yet while the saves are looked through, so what happened is said after.</summary>
        public static void Report(Modding.ILogger log)
        {
            foreach (string s in said) log.Log("From Deity Run: " + s);
            foreach (string s in troubles) log.LogError("From Deity Run: " + s);
            said.Clear();
            troubles.Clear();
        }

        /// <summary>The old build still in the Mods folder: two of the same mod would run at once.</summary>
        public static bool OldBuildLoaded => AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == OldId);
    }
}
