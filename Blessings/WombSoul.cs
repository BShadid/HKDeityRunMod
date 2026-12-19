using System;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// Glowing Womb without its soul price (0.9.95): the Knight's "Hatchling Spawn" machine (on
    /// Charm Effects) takes soul for every hatchling. From 0.9.96 its "Soul Cost" variable is set to 0. In a Borrowed Light run its soul-taking calls (TakeMP)
    /// are switched off, and a soul check against a fixed amount is made to pass at 0, so
    /// hatchlings come on their timer for free. The machine and everything changed are logged once.
    /// </summary>
    internal static class WombSoul
    {
        private static PlayMakerFSM patched;

        public static void Hook() => Modding.ModHooks.HeroUpdateHook += Check;

        private static void Check()
        {
            if (patched != null || BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight || !BorrowedLightMod.GS.FreeWomb) return;
            HeroController hero = HeroController.instance;
            PlayMakerFSM fsm = hero?.GetComponentsInChildren<PlayMakerFSM>(true).FirstOrDefault(f => f.FsmName == "Hatchling Spawn");
            if (fsm == null) return;
            patched = fsm;
            try { Patch(fsm); }
            catch (Exception e) { BorrowedLightMod.Instance.LogError($"Womb: couldn't free its hatchlings: {e.Message}"); }
        }

        private static void Patch(PlayMakerFSM fsm)
        {
            var changed = new System.Collections.Generic.List<string>();
            // Its price is a variable (0.9.95's log: "Can Hatch?" compares MPCharge with "Soul Cost", 8,
            // and "Hatch" sends the Knight a message to take it): at 0, the check passes and nothing is taken.
            FsmInt cost = fsm.FsmVariables.GetFsmInt("Soul Cost");
            if (cost != null && cost.Value != 0) { changed.Add($"Soul Cost {cost.Value} -> 0"); cost.Value = 0; }
            var all = new System.Collections.Generic.List<string>();
            foreach (FsmState state in fsm.FsmStates)
            {
                FsmStateAction[] actions = state.Actions;
                for (int i = 0; i < actions.Length; i++)
                {
                    FsmStateAction a = actions[i];
                    if (a == null) continue;
                    all.Add($"{state.Name}#{i} {CharmScreenScout.Describe(a)}");
                    string method = (Field(a, "methodName") as FsmString)?.Value ?? (Field(a, "method") as FsmString)?.Value
                        ?? (Field(Field(a, "functionCall"), "FunctionName") as string);
                    if (method == "TakeMP" || method == "TakeMPQuick")
                    {
                        a.Enabled = false;
                        changed.Add($"{state.Name}#{i} {method} off");
                        continue;
                    }
                    // A soul check: an int compared with the soul held, against a fixed amount.
                    if (a.GetType().Name == "IntCompare" && Field(a, "integer1") is FsmInt i1 && Field(a, "integer2") is FsmInt i2)
                    {
                        bool soul1 = Mentions(i1), soul2 = Mentions(i2);
                        if (soul1 && !i2.UseVariable) { changed.Add($"{state.Name}#{i} soul check {i2.Value} -> 0"); i2.Value = 0; }
                        else if (soul2 && !i1.UseVariable) { changed.Add($"{state.Name}#{i} soul check {i1.Value} -> 0"); i1.Value = 0; }
                    }
                }
            }
            BorrowedLightMod.Instance.Log($"Womb: hatchlings free of soul ({(changed.Count == 0 ? "nothing found to change" : string.Join("; ", changed))})");
            BorrowedLightMod.Instance.Scout($"Womb: its machine \"{fsm.FsmName}\": {string.Join(" | ", all)}");
        }

        private static bool Mentions(FsmInt v) =>
            v.UseVariable && (v.Name.IndexOf("MP", StringComparison.Ordinal) >= 0 || v.Name.IndexOf("soul", StringComparison.OrdinalIgnoreCase) >= 0);

        private static object Field(object o, string name) =>
            o?.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(o);
    }
}
