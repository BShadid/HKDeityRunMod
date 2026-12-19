using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// 0.9.249: what the Shell's boss tools and the challenges' call need, loaded with the mod and
    /// described in the log at start-up, so no trip is needed to scout them. Paths were read from the
    /// rooms' own files (Dec 18):
    /// - The Mask Maker: Room_Mask_Maker "Maskmaker NPC" (an Animator, a "Mask" child, a voice loop).
    /// - The stag station's bell: Room_Town_Stag_Station "Station Bell" (its "Bell", the bell_hit sound).
    /// - The Colosseum's distant crowd: Room_Colosseum_01 "Audio Field" (col_distant_atmos, a loop):
    ///   the beckon when the Shell's hard course ("Shell in a Cell") opens, the user's pick.
    /// - The Godseeker's call: GG_Unlock_Wastes "Sequence/Hallownest_call_event/Audio Player Actor"
    ///   (Hallownest_Call): the challenges' beckon, the user's pick.
    /// The Knight's own fall clips (Stumble 0.4's, for the splash) are logged the first time the
    /// Knight is met. Each object is kept switched off for the session.
    /// </summary>
    internal static class ShellScouts
    {
        private const string MaskScene = "Room_Mask_Maker", MaskPath = "Maskmaker NPC";
        private const string BellScene = "Room_Town_Stag_Station", BellPath = "Station Bell";
        private const string CrowdScene = "Room_Colosseum_01", CrowdPath = "Audio Field";
        private const string CallScene = "GG_Unlock_Wastes", CallPath = "Sequence/Hallownest_call_event/Audio Player Actor";

        internal static GameObject MaskMaker, Bell;
        internal static AudioClip Crowd, HallownestCall, BellHit;
        internal static GameObject CrowdField;   // 0.9.279: the Colosseum's distant crowd as placed outside its doors

        public static List<(string, string)> PreloadNames() => new List<(string, string)>
        {
            (MaskScene, MaskPath), (BellScene, BellPath), (CrowdScene, CrowdPath), (CallScene, CallPath),
        };

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            MaskMaker = Keep(preloaded, MaskScene, MaskPath, "the Mask Maker");
            Bell = Keep(preloaded, BellScene, BellPath, "the stag station's bell");
            GameObject crowd = Keep(preloaded, CrowdScene, CrowdPath, "the Colosseum's distant crowd");
            CrowdField = crowd;
            GameObject call = Keep(preloaded, CallScene, CallPath, "the Godseeker's call");
            Crowd = crowd?.GetComponentsInChildren<AudioSource>(true).Select(a => a.clip).FirstOrDefault(c => c != null);
            HallownestCall = call?.GetComponentsInChildren<AudioSource>(true).Select(a => a.clip).FirstOrDefault(c => c != null);
            if (Bell != null)
                BellHit = Clips(Bell).FirstOrDefault(c => c.name == "bell_hit") ?? Clips(Bell).FirstOrDefault(c => c.name.ToLower().Contains("bell"));
            BorrowedLightMod.Instance.Log($"Scouts: the crowd's sound {Crowd?.name ?? "not found"} ({(Crowd != null ? $"{Crowd.length:0.0}s" : "-")}), " +
                $"the call {HallownestCall?.name ?? "not found"} ({(HallownestCall != null ? $"{HallownestCall.length:0.0}s" : "-")}), " +
                $"the bell {BellHit?.name ?? "not found"} ({(BellHit != null ? $"{BellHit.length:0.0}s" : "-")})");
        }

        private static GameObject Keep(Dictionary<string, Dictionary<string, GameObject>> preloaded, string scene, string path, string what)
        {
            if (preloaded == null || !preloaded.TryGetValue(scene, out var objects) || !objects.TryGetValue(path, out GameObject go) || go == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Scouts: {what} ({scene}/{path}) didn't load");
                return null;
            }
            Object.DontDestroyOnLoad(go);
            go.SetActive(false);
            if (BorrowedLightMod.GS.VerboseScouting) Describe(go, $"{what} ({scene}/{path})");
            return go;
        }

        /// <summary>Every audio clip the object holds: in its sources and in its machines' actions.</summary>
        private static IEnumerable<AudioClip> Clips(GameObject go) =>
            go.GetComponentsInChildren<AudioSource>(true).Select(a => a.clip)
                .Concat(Blessings.ShadeAllyBody.FsmValues(go).Select(x => x.value).OfType<AudioClip>())
                .Where(c => c != null).Distinct();

        private static string PathOf(Transform t, Transform root) => t == root ? t.name : $"{PathOf(t.parent, root)}/{t.name}";

        /// <summary>The object, three deep: its parts, animations (tk2d and Animator), machines and their states, and sounds.</summary>
        private static void Describe(GameObject root, string what)
        {
            var lines = new List<string>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                int depth = 0;
                for (Transform p = t; p != root.transform && p != null; p = p.parent) depth++;
                if (depth > 3) continue;
                string parts = string.Join(", ", t.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name));
                lines.Add($"{new string(' ', depth * 2)}{t.name}{(t.gameObject.activeSelf ? "" : " (off)")} @({t.localPosition.x:0.00}, {t.localPosition.y:0.00}): {parts}");
                tk2dSpriteAnimator tk = t.GetComponent<tk2dSpriteAnimator>();
                if (tk != null && tk.Library != null)
                    lines.Add($"{new string(' ', depth * 2)}  tk2d {tk.Library.name}: " + string.Join(", ", tk.Library.clips.Where(c => c != null && !string.IsNullOrEmpty(c.name)).Select(c => $"{c.name} {c.frames?.Length ?? 0}f {c.fps:0}fps")));
                Animator an = t.GetComponent<Animator>();
                if (an != null && an.runtimeAnimatorController != null)
                    lines.Add($"{new string(' ', depth * 2)}  Animator {an.runtimeAnimatorController.name}: " + string.Join(", ", an.runtimeAnimatorController.animationClips.Where(c => c != null).Select(c => $"{c.name} {c.length:0.00}s").Distinct()));
                foreach (PlayMakerFSM fsm in t.GetComponents<PlayMakerFSM>())
                    lines.Add($"{new string(' ', depth * 2)}  FSM \"{fsm.FsmName}\": " + string.Join(", ", fsm.FsmStates.Select(s => s.Name)));
            }
            var sounds = Blessings.ShadeAllyBody.FsmValues(root).Where(x => x.value is AudioClip).Select(x => $"{x.state}: {((AudioClip)x.value).name}").Distinct()
                .Concat(root.GetComponentsInChildren<AudioSource>(true).Where(a => a.clip != null).Select(a => $"{a.gameObject.name}'s source: {a.clip.name} ({a.clip.length:0.0}s, loop {a.loop})"));
            var texts = Blessings.ShadeAllyBody.FsmValues(root).Where(x => x.value is string s && s.Length > 0 && s.Length < 60 && s.ToUpper() == s && s.Contains("_"))
                .Select(x => $"{x.state}: {x.value}").Distinct();
            BorrowedLightMod.Instance.Log($"Scouts: {what}:\n    " + string.Join("\n    ", lines) +
                $"\n  sounds: {string.Join("; ", sounds)}" +
                $"\n  convo keys: {string.Join("; ", texts)}");
        }

        private static bool knightLogged;

        /// <summary>The Knight's fall and rise clips (for the splash), once.</summary>
        public static void LogKnight(HeroController hero)
        {
            if (knightLogged || hero == null) return;
            tk2dSpriteAnimator a = hero.GetComponent<tk2dSpriteAnimator>();
            if (a == null || a.Library == null) return;
            knightLogged = true;
            string[] want = { "Collect Magical Fall", "Collect Magical Land", "Prostrate Rise", "Prostrate", "Collect StandToNormal", "Collect Normal 1", "Collect Normal 2", "Collect Normal 3", "Quake Fall", "Quake Land", "Quake Antic" };
            var found = want.Select(n => a.Library.GetClipByName(n)).Where(c => c != null)
                .Select(c => $"{c.name} {c.frames?.Length ?? 0}f {c.fps:0}fps ({c.wrapMode}{(c.loopStart > 0 ? $", loop from {c.loopStart}" : "")})");
            var missing = want.Where(n => a.Library.GetClipByName(n) == null);
            BorrowedLightMod.Instance.Scout($"Scouts: the Knight's clips for the splash: {string.Join(", ", found)}{(missing.Any() ? $"; not in the library: {string.Join(", ", missing)}" : "")}");
            // 0.9.253: every clip the Knight has, looping ones marked, to look for a held pose whose cloak moves.
            BorrowedLightMod.Instance.Scout("Scouts: all the Knight's clips (name frames, * loops): " + string.Join(", ", a.Library.clips
                .Where(c => c != null && !string.IsNullOrEmpty(c.name))
                .Select(c => $"{c.name} {c.frames?.Length ?? 0}{(c.wrapMode == tk2dSpriteAnimationClip.WrapMode.Loop || c.wrapMode == tk2dSpriteAnimationClip.WrapMode.LoopSection || c.wrapMode == tk2dSpriteAnimationClip.WrapMode.PingPong ? "*" : "")}")));
        }
    }
}
