using System.Collections;
using System.Linq;
using HutongGames.PlayMaker;
using Modding;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Blade with Hesitation in force (Devout, or its trial; Zealot is to join this): a bench
    /// inside a descent saves but doesn't mend. Dirtmouth's bench is as ever.
    ///
    /// 0.9.228 (after 0.9.226–0.9.227's share-of-health rules, too hard to read in play): two rules.
    /// - Masks and lifeblood stay exactly as the Knight sat down with them: nothing refills, and wild
    ///   lifeblood isn't cleared either (the game clears it at any bench). Every heal the game does
    ///   there (resting; CharmUpdate as charms change) is wrapped and put back.
    /// - The charms that set the masks are bound until Dirtmouth: Fragile and Unbreakable Heart (23),
    ///   Lifeblood Heart (8), Lifeblood Core (9) and Joni's Blessing (27) can't be put on or taken off
    ///   there. The charm screen turns them away the way it turns away Void Heart: its "Broken?" state
    ///   (from the collection) and "Black Charm?" (from the Equipped row) read the charm into "Current
    ///   Item Number" and go to their CANCEL ways; an action put first in each does the same for these.
    ///   Their descriptions say so. Hiveblood stays free (the user's call).
    /// With those charms fixed, nothing at the bench can change the masks' maximum, so putting the
    /// masks back is all there is to it.
    /// </summary>
    internal static class BladeBenches
    {
        internal static readonly int[] Bound = { 8, 9, 23, 27 };
        /// <summary>A bound charm, or the Excess's copy of one (0.9.231).</summary>
        internal static bool IsBound(int n) => Bound.Contains(n) || Bound.Contains(CharmCopies.OriginalOf(n));

        private struct State { public int Health, Blue; }

        private static State lastFree;
        private static bool haveFree;
        private static int depth;
        private static State before;
        private static string loggedFor;

        /// <summary>The Blade's run with its own tithe, Hesitation, in force. (Zealot is to join this.)</summary>
        private static bool Strict()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            return ls != null && ls.IsBorrowedLight && BlessingRules.Current?.Id == "Blade" && Run.Tithes.IsOn(Run.Tithes.Hesitation);
        }

        /// <summary>Inside a descent, in a strict Blade run.</summary>
        internal static bool NoMendHere() =>
            Strict() && BorrowedLightMod.LS.LoopActive && GameManager.instance != null && GameManager.instance.sceneName != LoopChain.HubScene;

        private static State Now(PlayerData pd) => new State { Health = pd.health, Blue = pd.healthBlue };

        public static void Hook()
        {
            // 0.9.241: HeroController.MaxHealth (which CharmUpdate calls at the bench) sends the
            // Knight's proxy machine "HeroCtrl-MaxHealth"; its "Healed Max" state broadcasts HERO
            // HEALED FULL, and every HUD mask plays its refill even though the masks are put back
            // after: gaps and wrong counts. At a bench that doesn't mend, it isn't called at all.
            On.HeroController.MaxHealth += (orig, self) => { if (!SkipHeal(self, "MaxHealth")) orig(self); };
            On.HeroController.MaxHealthKeepBlue += (orig, self) => { if (!SkipHeal(self, "MaxHealthKeepBlue")) orig(self); };
            On.HeroController.CharmUpdate += (orig, self) => Wrapped(() => orig(self));
            On.PlayerData.MaxHealth += (orig, self) => Wrapped(() => orig(self));
            On.PlayerData.UpdateBlueHealth += (orig, self) => Wrapped(() => orig(self));

            ModHooks.HeroUpdateHook += () =>
            {
                PlayerData pd = PlayerData.instance;
                HeroController hero = HeroController.instance;
                if (pd == null || hero == null || pd.atBench || !hero.acceptingInput || hero.controlReqlinquished) return;
                lastFree = Now(pd);
                haveFree = true;
            };

            ModHooks.SetPlayerBoolHook += (name, value) =>
            {
                if (name != nameof(PlayerData.atBench) || !value) return value;
                InstallOnCharmScreen();
                PlayerData pd = PlayerData.instance;
                // Mended a moment before the game marked the Knight as sitting: put back as they walked up.
                if (pd != null && haveFree && NoMendHere())
                    Restore(pd, new State { Health = Mathf.Min(lastFree.Health, pd.health), Blue = lastFree.Blue }, "sat down");
                return value;
            };

            ModHooks.LanguageGetHook += (key, sheet, orig) =>
            {
                if (orig == null || sheet != "UI" || !key.StartsWith("CHARM_DESC_")) return orig;
                PlayerData pd = PlayerData.instance;
                if (pd == null || !pd.atBench || !NoMendHere()) return orig;
                string rest = key.Substring("CHARM_DESC_".Length);
                int cut = rest.IndexOf('_');
                if (!int.TryParse(cut < 0 ? rest : rest.Substring(0, cut), out int n) || !IsBound(n)) return orig;
                return orig + "\n\n<color=#e8c860>Bound until Dirtmouth: it can't be put on or taken off at a bench in a descent.</color>";
            };
        }

        private static string skipLoggedFor;

        /// <summary>At a bench in a descent with Hesitation (sitting, or about to: the game heals a moment before it marks the Knight sitting).</summary>
        private static bool SkipHeal(HeroController hero, string what)
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || hero == null || !NoMendHere()) return false;
            if (!pd.atBench && !hero.cState.nearBench) return false;
            string key = $"{BorrowedLightMod.LS.LoopsCompleted}/{GameManager.instance.sceneName}/{what}";
            if (skipLoggedFor != key)
            {
                skipLoggedFor = key;
                BorrowedLightMod.Instance.Log($"Blade (Hesitation): HeroController.{what} skipped at the bench in {GameManager.instance.sceneName} (no heal, no HUD refill); masks {pd.health}/{pd.CurrentMaxHealth}");
            }
            return true;
        }

        private static void Wrapped(System.Action orig)
        {
            PlayerData pd = PlayerData.instance;
            bool act = depth == 0 && pd != null && pd.atBench && NoMendHere();
            if (act) before = Now(pd);
            depth++;
            try { orig(); }
            finally { depth--; }
            if (act) Restore(pd, before, "charms or rest");
        }

        private static void Restore(PlayerData pd, State was, string why)
        {
            int gameHealth = pd.health, gameBlue = pd.healthBlue;
            int health = Mathf.Clamp(was.Health, 1, Mathf.Max(1, pd.CurrentMaxHealth));
            pd.health = health;
            pd.healthBlue = was.Blue;
            if (health != gameHealth || was.Blue != gameBlue)
            {
                GameManager.instance.StartCoroutine(TellHud(gameBlue, was.Blue));
                string key = $"{BorrowedLightMod.LS.LoopsCompleted}/{GameManager.instance.sceneName}/{health}/{was.Blue}";
                if (loggedFor != key)
                {
                    loggedFor = key;
                    BorrowedLightMod.Instance.Log($"Blade (Hesitation): the bench in {GameManager.instance.sceneName} doesn't mend ({why}): masks stay {health}, lifeblood {was.Blue} (the game would have given {gameHealth} and {gameBlue})");
                }
            }
        }

        /// <summary>
        /// The HUD told, the ways the game tells it: a lost mask by HERO DAMAGED; lifeblood the game
        /// cleared and that's kept is added back one mask at a time by ADD BLUE HEALTH (which adds to
        /// healthBlue itself), as the Shell does.
        /// </summary>
        private static IEnumerator TellHud(int gameBlue, int target)
        {
            yield return new WaitForSeconds(0.2f);
            PlayerData pd = PlayerData.instance;
            if (pd == null) yield break;
            EventRegister.SendEvent("HERO DAMAGED");
            if (target > gameBlue)
            {
                pd.healthBlue = gameBlue;
                for (int i = gameBlue; i < target; i++)
                {
                    EventRegister.SendEvent("ADD BLUE HEALTH");
                    yield return new WaitForSeconds(0.08f);
                }
                yield return new WaitForSeconds(0.3f);
                if (pd.healthBlue != target)
                {
                    BorrowedLightMod.Instance.Log($"Blade (Hesitation): the HUD brought lifeblood to {pd.healthBlue} of {target}; set directly");
                    pd.healthBlue = target;
                }
            }
        }

        // ---- The bound charms, on the charm screen ----

        private static void InstallOnCharmScreen()
        {
            try
            {
                Transform charms = GameCameras.instance?.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "Charms" && t.parent != null && t.parent.name == "Inventory");
                PlayMakerFSM ui = charms?.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "UI Charms");
                if (ui == null) { BorrowedLightMod.Instance.LogWarn("Blade: no charm screen (Inventory/Charms \"UI Charms\") to bind charms on"); return; }
                foreach (string name in new[] { "Broken?", "Black Charm?" })
                {
                    FsmState state = ui.FsmStates.FirstOrDefault(s => s.Name == name);
                    if (state == null || !state.Transitions.Any(t => t.EventName == "CANCEL"))
                    {
                        BorrowedLightMod.Instance.LogWarn($"Blade: the charm screen has no \"{name}\" with a CANCEL way; bound charms can't be held there");
                        continue;
                    }
                    if (state.Actions.OfType<HoldBound>().Any()) continue;
                    var mine = new HoldBound { From = name };
                    state.Actions = new FsmStateAction[] { mine }.Concat(state.Actions).ToArray();
                    mine.Init(state);
                    BorrowedLightMod.Instance.Log($"Blade: bound-charm check put first in the charm screen's \"{name}\"");
                }
            }
            catch (System.Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"Blade: couldn't reach the charm screen to bind charms: {e.Message}");
            }
        }

        /// <summary>A bound charm turned away, by the CANCEL way the game uses for Void Heart.</summary>
        private sealed class HoldBound : FsmStateAction
        {
            public string From;

            public override void OnEnter()
            {
                try
                {
                    PlayerData pd = PlayerData.instance;
                    FsmInt item = Fsm.Variables.GetFsmInt("Current Item Number");
                    if (item != null && pd != null && pd.atBench && NoMendHere() && IsBound(item.Value))
                    {
                        BorrowedLightMod.Instance.Log($"Blade (Hesitation): charm {item.Value} is bound until Dirtmouth; turned away ({From})");
                        Fsm.Event(FsmEvent.GetFsmEvent("CANCEL"));
                        return;
                    }
                    if (item == null) BorrowedLightMod.Instance.LogWarn("Blade: the charm screen has no \"Current Item Number\"; bound charms aren't held");
                }
                catch (System.Exception e)
                {
                    BorrowedLightMod.Instance.LogWarn($"Blade: bound-charm check: {e.Message}");
                }
                Finish();
            }
        }
    }
}
