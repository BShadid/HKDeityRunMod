using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// A look inside the charm screen, logged once a session the first time the Knight sits at a
    /// bench (0.9.26). The Excess's second overcharm works by how the notch count and
    /// "overcharmed" read, but the notch row and the Equipped / OVERCHARMED label don't follow it
    /// well, and the screen's machinery isn't known from here. This writes it down: the charm
    /// screen's objects (named for notches, the label, overcharm), every state machine on them with
    /// its states, and every action in those machines that touches the notch count, the notches
    /// filled or "overcharmed", with its settings. Off with ScoutCharmScreen.
    /// </summary>
    internal static class CharmScreenScout
    {
        private static bool done;
        private static readonly string[] Words = { "charmSlots", "overcharm", "Overcharm", "OVERCHARM", "charmSlotsFilled", "Notch", "notch", "Equipped", "EQUIPPED" };


        public static void Hook()
        {
            Modding.ModHooks.HeroUpdateHook += () =>
            {
                if (done || !BorrowedLightMod.GS.ScoutCharmScreen || PlayerData.instance == null || !PlayerData.instance.atBench) return;
                done = true;
                try { Dump(); } catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Charm screen: couldn't look inside: {e.Message}"); }
            };
        }

        private static void Dump()
        {
            Transform charms = GameCameras.instance?.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "Charms" && t.parent != null && t.parent.name == "Inventory");
            if (charms == null) { BorrowedLightMod.Instance.LogWarn("Charm screen: no Inventory/Charms found"); return; }
            BorrowedLightMod.Instance.Log($"Charm screen: {Path(charms)}");

            // Objects whose names suggest the notch row or the label, with their components.
            foreach (Transform t in charms.GetComponentsInChildren<Transform>(true))
            {
                if (!Words.Any(w => t.name.Contains(w)) && t.parent != charms) continue;
                string comps = string.Join(", ", t.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name));
                string text = TextOf(t);
                BorrowedLightMod.Instance.Log($"Charm screen: object {Path(t)} (active {t.gameObject.activeSelf}) [{comps}]{text}");
            }

            // Every state machine under the charm screen: its states, and the actions that touch notches or overcharm.
            foreach (PlayMakerFSM fsm in charms.GetComponentsInChildren<PlayMakerFSM>(true))
            {
                BorrowedLightMod.Instance.Log($"Charm screen: FSM {Path(fsm.transform)} \"{fsm.FsmName}\": {string.Join(", ", fsm.FsmStates.Select(s => s.Name))}");
                foreach (FsmState state in fsm.FsmStates)
                {
                    FsmStateAction[] actions;
                    try { actions = state.Actions; } catch { continue; }
                    if (actions == null) continue;
                    for (int i = 0; i < actions.Length; i++)
                    {
                        if (actions[i] == null) continue;
                        string desc = Describe(actions[i]);
                        if (!Words.Any(w => desc.Contains(w))) continue;
                        BorrowedLightMod.Instance.Log($"Charm screen:   \"{fsm.FsmName}\" / {state.Name} #{i}: {desc}");
                    }
                    string ways = string.Join(", ", state.Transitions.Select(tr => $"{tr.EventName}->{tr.ToState}"));
                    if (Words.Any(w => state.Name.Contains(w)) || state.Actions.Any(a => a != null && Words.Any(w => Describe(a).Contains(w))))
                        BorrowedLightMod.Instance.Log($"Charm screen:   \"{fsm.FsmName}\" / {state.Name} goes on by: {ways}");
                }
            }

            // C# behaviours on the screen that aren't state machines, which may draw the notches themselves.
            var types = charms.GetComponentsInChildren<MonoBehaviour>(true).Where(m => m != null && !(m is PlayMakerFSM))
                .Select(m => m.GetType().Name).Distinct().OrderBy(n => n);
            BorrowedLightMod.Instance.Log($"Charm screen: behaviours: {string.Join(", ", types)}");
        }

        private static void DumpHud()
        {
            Transform hud = GameCameras.instance?.hudCamera?.transform;
            if (hud == null) { BorrowedLightMod.Instance.LogWarn("HUD overcharm: no HUD camera"); return; }
            PlayerData pd = PlayerData.instance;
            BorrowedLightMod.Instance.Log($"HUD overcharm: overcharmed {pd.overcharmed}, {pd.charmSlotsFilled} of {pd.charmSlots} notches filled, in {GameManager.instance?.sceneName}");
            foreach (Transform t in hud.GetComponentsInChildren<Transform>(true))
            {
                if (InInventory(t)) continue;
                if (t.name.IndexOf("overcharm", StringComparison.OrdinalIgnoreCase) >= 0 || t.name.IndexOf("charm", StringComparison.OrdinalIgnoreCase) >= 0 && t.parent != null && t.parent.name.IndexOf("overcharm", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    string comps = string.Join(", ", t.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name));
                    string color = t.GetComponent<SpriteRenderer>() is SpriteRenderer r ? $" colour {r.color}, sprite {r.sprite?.name}" : t.GetComponent<tk2dSprite>() is tk2dSprite s ? $" colour {s.color}" : "";
                    BorrowedLightMod.Instance.Log($"HUD overcharm: object {Path(t)} (active {t.gameObject.activeSelf}, in hierarchy {t.gameObject.activeInHierarchy}) [{comps}]{color}");
                }
            }
            foreach (PlayMakerFSM fsm in hud.GetComponentsInChildren<PlayMakerFSM>(true))
            {
                if (InInventory(fsm.transform)) continue;
                bool mentions = false;
                foreach (FsmState state in fsm.FsmStates)
                {
                    FsmStateAction[] actions;
                    try { actions = state.Actions; } catch { continue; }
                    if (actions == null) continue;
                    for (int i = 0; i < actions.Length; i++)
                    {
                        if (actions[i] == null) continue;
                        string desc = Describe(actions[i]);
                        if (desc.IndexOf("overcharm", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        if (!mentions)
                        {
                            mentions = true;
                            BorrowedLightMod.Instance.Log($"HUD overcharm: FSM {Path(fsm.transform)} \"{fsm.FsmName}\" now in {fsm.ActiveStateName}: {string.Join(", ", fsm.FsmStates.Select(s => s.Name))}");
                        }
                        BorrowedLightMod.Instance.Log($"HUD overcharm:   {state.Name} #{i}: {desc} (goes on by: {string.Join(", ", state.Transitions.Select(tr => $"{tr.EventName}->{tr.ToState}"))})");
                    }
                }
            }
        }

        private static bool InInventory(Transform t)
        {
            for (; t != null; t = t.parent) if (t.name == "Inventory") return true;
            return false;
        }

        internal static string Describe(FsmStateAction a)
        {
            var sb = new StringBuilder(a.GetType().Name);
            foreach (FieldInfo f in a.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object v;
                try { v = f.GetValue(a); } catch { continue; }
                string s = Value(v);
                if (s == null) continue;
                sb.Append($" {f.Name}={s}");
            }
            return sb.ToString();
        }

        private static string Value(object v)
        {
            switch (v)
            {
                case null: return null;
                case NamedVariable nv:
                    string val = nv.RawValue is UnityEngine.Object o ? (o == null ? "null" : o.name) : nv.RawValue?.ToString();
                    return string.IsNullOrEmpty(nv.Name) ? val : $"{nv.Name}({val})";
                case FsmEvent e: return e.Name;
                case FsmOwnerDefault od: return od.OwnerOption.ToString() + (od.GameObject?.Value != null ? ":" + od.GameObject.Value.name : "");
                case string s: return s;
                case bool _: case int _: case float _: case Enum _: return v.ToString();
                case FsmEvent[] es: return "[" + string.Join(",", es.Select(x => x?.Name)) + "]";
                case FsmInt[] ints: return "[" + string.Join(",", ints.Select(x => Value(x))) + "]";
                default: return null;
            }
        }

        private static string TextOf(Transform t)
        {
            foreach (Component c in t.GetComponents<Component>())
            {
                if (c == null) continue;
                PropertyInfo p = c.GetType().GetProperty("text", BindingFlags.Public | BindingFlags.Instance);
                if (p == null || p.PropertyType != typeof(string)) continue;
                try { return $" text \"{p.GetValue(c, null)}\""; } catch { }
            }
            return "";
        }

        private static string Path(Transform t) => t.parent == null ? t.name : $"{Path(t.parent)}/{t.name}";
    }
}
