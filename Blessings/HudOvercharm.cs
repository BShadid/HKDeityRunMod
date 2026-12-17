using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using Modding;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The HUD's overcharm streak (pink behind the masks), 0.9.30.
    ///
    /// The HUD's "Low Health FX" machine (Hud Canvas/Health) only looks at "overcharmed" when it
    /// starts, on loading a save ("Overcharmed Init") and when the HUD comes back in ("Overcharmed?"):
    /// so a change at a bench showed nothing until the next save and load (0.9.29's log). Here,
    /// when the Knight's overcharm changes (none, once, twice), the streak is put right at once: the objects those two states switch on are found by reading their
    /// actions, and they're switched on or off to match. Overcharmed twice, they turn
    /// ExcessDoubleColor (hue only, so the game's fades still work).
    ///
    /// The whole machine is written to the log once (ScoutHudOvercharm), every state and action,
    /// in case its streak isn't switched on the way assumed here.
    /// </summary>
    internal static class HudOvercharm
    {
        private static int shown = -1;           // what the streak shows: 0 none, 1 once, 2 twice
        private static PlayMakerFSM fsm;
        private static readonly List<GameObject> streak = new List<GameObject>();
        private static readonly Dictionary<Component, Color> gameColors = new Dictionary<Component, Color>();
        private static readonly Dictionary<ParticleSystem, ParticleSystem.MinMaxGradient> gameParticles = new Dictionary<ParticleSystem, ParticleSystem.MinMaxGradient>();
        private static bool dumped;

        public static void Hook()
        {
            ModHooks.HeroUpdateHook += Update;
            // A new HUD comes with a new game load: it starts right by itself.
            ModHooks.SavegameLoadHook += _ => { fsm = null; streak.Clear(); gameColors.Clear(); gameParticles.Clear(); shown = -1; };
        }

        private static int Status()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || !pd.GetBool(nameof(PlayerData.overcharmed))) return 0;
            return ExcessFavors.DoubleOvercharmed ? 2 : 1;
        }

        private static void Update()
        {
            // Followed at once, at the bench too (0.9.31: 0.9.30 waited for the Knight to stand up).
            PlayerData pd = PlayerData.instance;
            if (pd == null) return;
            int now = Status();
            if (shown == -1) { shown = now; Find(); if (now == 2) Show(2); return; }   // as loaded: the game drew it
            if (now == shown) return;
            Show(now);
        }

        private static void Find()
        {
            if (fsm != null) return;
            try
            {
                Transform health = GameCameras.instance?.hudCamera?.transform.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "Health" && t.parent != null && t.parent.name == "Hud Canvas");
                fsm = health?.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Low Health FX");
                if (fsm == null) { BorrowedLightMod.Instance.LogWarn("HUD overcharm: no Hud Canvas/Health \"Low Health FX\""); return; }

                if (!dumped && BorrowedLightMod.GS.ScoutHudOvercharm)
                {
                    dumped = true;
                    foreach (FsmState st in fsm.FsmStates)
                    {
                        FsmStateAction[] acts;
                        try { acts = st.Actions; } catch { continue; }
                        BorrowedLightMod.Instance.Log($"HUD overcharm: \"Low Health FX\" / {st.Name} (goes on by: {string.Join(", ", st.Transitions.Select(tr => $"{tr.EventName}->{tr.ToState}"))})");
                        for (int i = 0; acts != null && i < acts.Length; i++)
                            if (acts[i] != null) BorrowedLightMod.Instance.Log($"HUD overcharm:   #{i}: {CharmScreenScout.Describe(acts[i])}");
                    }
                }

                // The streak is OC Backboard, under Health (logged in 0.9.30). Found by name: the
                // machine's own variable for it is only filled in a few seconds after a load, so
                // 0.9.31, looking at once, found nothing and kept the pink (0.9.32).
                Transform oc = health.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "OC Backboard");
                if (oc != null) streak.Add(oc.gameObject);
                // Anything else "Overcharmed Init" and "Overcharmed?" switch on, as their actions name it.
                foreach (string name in new[] { "Overcharmed Init", "Overcharmed?" })
                {
                    FsmState st = fsm.FsmStates.FirstOrDefault(s => s.Name == name);
                    if (st == null) continue;
                    foreach (FsmStateAction a in st.Actions)
                        foreach (GameObject go in ObjectsNamedBy(a))
                            if (go != null && !streak.Contains(go) && go != fsm.gameObject && go.name != "_GameManager") streak.Add(go);
                }
                BorrowedLightMod.Instance.Log(streak.Count > 0
                    ? $"HUD overcharm: the streak is {string.Join(", ", streak.Select(g => $"{g.name} (showing {g.activeSelf})"))}"
                    : "HUD overcharm: found nothing that the overcharm states switch on");
                if (streak.Count == 0) fsm = null;   // look again next time
            }
            catch (Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"HUD overcharm: {e.Message}");
            }
        }

        private static IEnumerable<GameObject> ObjectsNamedBy(FsmStateAction a)
        {
            foreach (FieldInfo f in a.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object v;
                try { v = f.GetValue(a); } catch { continue; }
                if (v is FsmOwnerDefault od && od.OwnerOption == OwnerDefaultOption.SpecifyGameObject && od.GameObject?.Value != null)
                    yield return od.GameObject.Value;
                else if (v is FsmGameObject g && g.Value != null)
                    yield return g.Value;
            }
        }

        private static void Show(int status)
        {
            Find();
            int was = shown;
            shown = status;
            if (streak.Count == 0) return;
            foreach (GameObject go in streak)
            {
                if (go == null) continue;
                go.SetActive(status > 0);
                Tint(go, status == 2);
            }
            BorrowedLightMod.Instance.Log($"HUD overcharm: the streak {(status == 0 ? "off" : status == 1 ? "on" : "on, " + BorrowedLightMod.GS.ExcessDoubleName)} (was {(was == 0 ? "off" : was == 1 ? "on" : "twice")})");
        }

        private static void Tint(GameObject go, bool hot)
        {
            Color to = ExcessFavors.UnbearableColors.Hot;
            foreach (SpriteRenderer r in go.GetComponentsInChildren<SpriteRenderer>(true)) Recolour(r, hot, to);
            foreach (tk2dSprite s in go.GetComponentsInChildren<tk2dSprite>(true)) Recolour(s, hot, to);
            foreach (ParticleSystem p in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = p.main;
                if (!gameParticles.ContainsKey(p)) gameParticles[p] = main.startColor;
                if (hot)
                {
                    float a = gameParticles[p].mode == ParticleSystemGradientMode.Color ? gameParticles[p].color.a : 1f;
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(to.r, to.g, to.b, a));
                }
                else main.startColor = gameParticles[p];
            }
        }

        private static void Recolour(Component c, bool hot, Color to)
        {
            Color now = ExcessFavors.UnbearableColors.Get(c);
            if (!gameColors.ContainsKey(c)) gameColors[c] = now;
            Color target = hot ? to : gameColors[c];
            ExcessFavors.UnbearableColors.Set(c, new Color(target.r, target.g, target.b, now.a));
        }
    }
}
