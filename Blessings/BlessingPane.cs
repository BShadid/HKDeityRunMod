using System.Collections.Generic;
using System.Linq;
using System.Text;
using BorrowedLight.Generation;
using BorrowedLight.Guardians;
using ItemChanger;
using ItemChanger.Internal;
using ItemChanger.UIDefs;
using Modding;
using SFCore;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// A "Blessing" page in the inventory, beside Inventory, Charms, Map and Journal, shown only in
    /// Borrowed Light saves. Left: the deity's card, as on the blessing menu, with the run's progress
    /// under it. Right: the deity's name, its rules, and its favors, earned or not.
    ///
    /// SFCore makes the page (an empty copy of the Inventory pane, keeping its border and arrows).
    /// The text objects are copies of the Inventory pane's own name and description text (set by reflection, see GameText), so they
    /// match the game's fonts and sizes; positions are worked out from the pane's arrows.
    /// </summary>
    internal static class BlessingPane
    {
        /// <summary>The Blessing page is the one the inventory shows (0.9.230: the stuck watch excuses it).</summary>
        internal static bool PageShowing => View.Showing;

        private const string PaneBool = "borrowedLightBlessingPane";
        private const string ConvKey = "PANE_BORROWEDLIGHT_BLESSING";
        private const string EventName = "BORROWEDLIGHT BLESSING";
        private const string Weak = "#e0524a";   // the weakness red, as on the cards
        private const string Dim = "#8c909a";    // not yet earned

        /// <summary>
        /// Each deity's innate perks (what it has from the start; one or two), with placeholder icons:
        /// game charms that fit each perk. Where a deity's only innate is a charm cost, that's it.
        /// </summary>
        private static readonly Dictionary<string, (string Icon, string Text)[]> Innate = new Dictionary<string, (string, string)[]>
        {
            { "Blade",  new[] { ("Nailmaster's_Glory", "Nail charms cost 1 less") } },
            // Named in bold (0.9.53), as on the blessing menu.
            { "Sage",   new[] { ("Spell_Twister", "<b>Prodigy</b>: spells arrive fully grown: Shade Soul, Descending Dark, Abyss Shriek") } },
            { "Shell",  new[] { ("Lifeblood_Core", "<b>Bloodbank</b>: lifeblood you rest at a bench with is kept, topped up at every bench"),
                                ("Thorns_of_Agony", "<b>Bloodburst</b>: each lifeblood mask that breaks bursts, hurting foes nearby") } },
            { "Brood",  new[] { ("Grimmchild2", "<b>Firstborn</b>: Grimmchild from the start, free; the Troupe comes to Dirtmouth"),
                                ("Glowing_Womb", "<b>Glowing Womb</b>: its hatchlings cost no soul") } },
            { "Excess", new[] { ("Fragile_Heart", "<b>Same Again</b>: earn Charm Tokens on your descents, and spend one to wear a second copy of a charm you own"),
                                ("Fragile_Greed", "<b>Second Helping</b>: take two charms from every shrine and guardian offer; guardians give 4 notches in a run, not 7") } },
            { "Many",   new[] { ("Grubsong", "1-notch charms cost 0") } },
        };

        /// <summary>Placeholder icons for each deity's left and right challenge perks.</summary>
        /// <summary>The ItemChanger item whose picture stands for the medium course's perk.</summary>
        internal static string LeftIcon(string deity) => ChallengeIcons.TryGetValue(deity ?? "", out var i) ? i.Left : null;
        internal static string RightIcon(string deity) => ChallengeIcons.TryGetValue(deity ?? "", out var i) ? i.Right : null;

        private static readonly Dictionary<string, (string Left, string Right)> ChallengeIcons = new Dictionary<string, (string, string)>
        {
            { "Blade",  ("Quick_Slash", "Fragile_Strength") },
            { "Sage",   ("Flukenest", "Spell_Twister") },
            { "Shell",  ("Lifeblood_Heart", "Dreamshield") },
            { "Brood",  ("Glowing_Womb", "Weaversong") },
            { "Excess", (MidnightSnackHud.PerkName, "Unbreakable_Strength") },
            { "Many",   ("Sprintmaster", "Dashmaster") },
        };

        private const int MaxPerkRows = 5;   // costs, two innate, left, right (0.9.151: the costs row)

        /// <summary>The perk rows for a deity, in order: innate ones, then left, then right (Side null for innate).</summary>
        private static List<(string Icon, string Text, string Side)> PerksOf(Deity d)
        {
            var rows = new List<(string, string, string)>();
            if (d == null || d.Id == "Alone" || !Innate.TryGetValue(d.Id, out var innate) || !ChallengeIcons.TryGetValue(d.Id, out var ch))
                return rows;
            // The charm costs in one row (0.9.151): strength and weakness together, the weakness in red
            // under it. A deity whose own innate perk is its cost rule (the Blade, the Many: unnamed)
            // has it there, beside that perk's icon; the others get a row of their own, by a notch.
            string costs = string.Join("\n", new[] { d.Plus, string.IsNullOrEmpty(d.Minus) ? null : $"<color={Weak}>{d.Minus}</color>" }
                .Where(t => !string.IsNullOrEmpty(t)).ToArray());
            bool merged = false;
            foreach (var p in innate)
            {
                string text = p.Text;
                if (!merged && costs.Length > 0 && !text.Contains("<b>")) { text = costs; merged = true; }
                // The Bloodbank's row says what's banked so far (0.9.46).
                int banked = BorrowedLightMod.LS?.ShellBankedBlue ?? 0;
                if (d.Id == "Shell" && p.Icon == "Lifeblood_Core" && banked > 0) text += $" (banked: +{banked})";
                rows.Add((p.Icon, text, null));
            }
            if (!merged && costs.Length > 0) rows.Insert(0, ("Charm_Notch", costs, null));
            rows.Add((ch.Left, d.LeftName != null ? $"<b>{d.LeftName}</b>: {d.LeftFavor}" : d.LeftFavor, "Left"));
            rows.Add((ch.Right, d.RightName != null ? $"<b>{d.RightName}</b>: {d.RightFavor}" : d.RightFavor, "Right"));
            if (d.RightExtraName != null)
                rows.Add((d.RightExtraIcon ?? ch.Right, $"<b>{d.RightExtraName}</b>: {d.RightExtraFavor}", "Right"));
            return rows;
        }

        /// <summary>A challenge perk to show being unlocked the next time the page is open ("Left" or "Right").</summary>
        private static string pendingReveal;
        /// <summary>The side whose perk the cursor starts on, the next time the page is turned to (0.11.32, user).</summary>
        private static string startSide;

        /// <summary>
        /// A challenge is cleared and the Knight is home: once they're standing, the inventory opens
        /// straight to this page and the side's perk unlocks on it.
        /// </summary>
        public static void ShowUnlock(string side)
        {
            pendingReveal = side;
            startSide = side;
            GameManager.instance.StartCoroutine(OpenWhenSettled());
        }

        private static System.Collections.IEnumerator OpenWhenSettled()
        {
            float waited = 0f;
            while (waited < 10f)
            {
                HeroController h = HeroController.instance;
                if (h != null && h.acceptingInput && !h.cState.transitioning && h.cState.onGround) break;
                // 0.11.31: woken on the bench (the Excess's dinner): the bench has the Knight, and the white is still clearing.
                if (waited > 2.2f && h != null && !h.cState.transitioning && PlayerData.instance.atBench && !Run.BenchWaking.Active) break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.6f);
            HeroController hero = HeroController.instance;
            BorrowedLightMod.Instance.Log($"Blessing page: opening after {waited:0.0} s (accepting input: {hero?.acceptingInput}, on ground: {hero?.cState.onGround})");
            // 0.11.33: the player may have opened the inventory first. It's theirs: this page opens once they've closed it, unless
            // they've turned to it themselves by then, or left.
            if (Hud.InventoryShowing())
            {
                string where = GameManager.instance.sceneName;
                BorrowedLightMod.Instance.Log("Blessing page: the inventory is open already; waiting for it to close");
                while (pendingReveal != null && GameManager.instance.sceneName == where)
                {
                    HeroController h = HeroController.instance;
                    if (!Hud.InventoryShowing() && h != null && !h.cState.transitioning && (h.acceptingInput && h.cState.onGround || PlayerData.instance.atBench)) break;
                    yield return null;
                }
                if (pendingReveal == null || GameManager.instance.sceneName != where) { BorrowedLightMod.Instance.Log("Blessing page: no need to open it"); yield break; }
                yield return new WaitForSeconds(0.4f);
            }
            PlayMakerFSM inv = OpenToThisPage();
            if (inv == null) yield break;
            string before = inv.ActiveStateName;
            // Wait for the inventory to settle open (its "Opened" state), then look at which page shows.
            float t = 0f;
            while (t < 2f && inv.ActiveStateName != "Opened") { t += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(0.25f);
            BorrowedLightMod.Instance.Log($"Blessing page: the inventory went from {before} to {inv.ActiveStateName}" +
                (ForcePage.Armed ? "; it never checked which page to show (send this line)" : "") +
                $"; this page is {(View.Showing ? "showing" : "not showing")}");
            ForcePage.Armed = false;   // never carried over to a later, ordinary opening
            // A fallback (0.9.58): if it still opened on another page, it's turned to this one the way
            // the shoulder buttons turn it, one page at a time.
            if (!View.Showing && inv.ActiveStateName == "Opened") yield return TurnToThisPage(inv);
        }

        private static PlayMakerFSM Inventory() => GameCameras.instance == null ? null : GameCameras.instance
            .GetComponentsInChildren<PlayMakerFSM>(true).FirstOrDefault(f => f.FsmName == "Inventory Control");

        /// <summary>
        /// Turns the open inventory a page at a time until this page shows, by the event the open
        /// inventory moves to the next page on (one with PANE in its name; right first, else left).
        /// </summary>
        private static System.Collections.IEnumerator TurnToThisPage(PlayMakerFSM inv)
        {
            HutongGames.PlayMaker.FsmState opened = inv.FsmStates.FirstOrDefault(s => s.Name == "Opened");
            var events = (opened?.Transitions ?? new HutongGames.PlayMaker.FsmTransition[0])
                .Concat(inv.FsmGlobalTransitions ?? new HutongGames.PlayMaker.FsmTransition[0])
                .Select(tr => tr.EventName).Where(e => !string.IsNullOrEmpty(e)).Distinct().ToList();
            bool IsPane(string e) => e.ToUpperInvariant().Contains("PANE");
            bool IsRight(string e) { string u = e.ToUpperInvariant(); return u.EndsWith(" R") || u.EndsWith("_R") || u.Contains("RIGHT") || u.Contains("NEXT"); }
            bool IsLeft(string e) { string u = e.ToUpperInvariant(); return u.EndsWith(" L") || u.EndsWith("_L") || u.Contains("LEFT") || u.Contains("PREV"); }
            string right = events.FirstOrDefault(e => IsPane(e) && IsRight(e));
            string left = events.FirstOrDefault(e => IsPane(e) && IsLeft(e));
            BorrowedLightMod.Instance.Log($"Blessing page: opened on another page; the open inventory goes on by: {string.Join(", ", events)}; turning by {right ?? "(none)"} / {left ?? "(none)"}");
            foreach (string way in new[] { right, left })
            {
                if (way == null) continue;
                for (int step = 1; step <= 8 && !View.Showing; step++)
                {
                    inv.SendEvent(way);
                    float t = 0f;
                    // Away from "Opened" (the pages sliding), then back to it.
                    while (t < 0.5f && inv.ActiveStateName == "Opened") { t += Time.unscaledDeltaTime; yield return null; }
                    bool moved = inv.ActiveStateName != "Opened";
                    while (t < 2f && inv.ActiveStateName != "Opened") { t += Time.unscaledDeltaTime; yield return null; }
                    yield return new WaitForSecondsRealtime(0.1f);
                    BorrowedLightMod.Instance.Log($"Blessing page: turned by {way} (step {step}): {(moved ? "the pages moved" : "nothing moved")}; this page is {(View.Showing ? "showing" : "not showing")}");
                    if (!moved) break;   // that way is a dead end; try the other
                }
                if (View.Showing) break;
            }
            if (!View.Showing) BorrowedLightMod.Instance.LogWarn("Blessing page: couldn't turn the inventory to this page (send the lines above)");
        }

        /// <summary>
        /// Opens the inventory on the Blessing page. SFCore chooses the page to open with an integer
        /// switch in the inventory's "Check Current Pane" state; that integer is set to this page's
        /// number first, then the inventory is opened as the Inventory button would.
        /// </summary>
        private static PlayMakerFSM OpenToThisPage()
        {
            try
            {
                // The state machine "Inventory Control", wherever it is under GameCameras (SFCore finds
                // it on the "Inventory" object; searching by name could stop at another "Inventory").
                PlayMakerFSM inv = Inventory();
                if (inv == null) { BorrowedLightMod.Instance.LogWarn("Blessing page: no inventory to open"); return null; }

                HutongGames.PlayMaker.FsmState check = inv.FsmStates.FirstOrDefault(s => s.Name == "Check Current Pane");
                var sw = check?.Actions.OfType<HutongGames.PlayMaker.Actions.IntSwitch>()
                    .FirstOrDefault(a => a.sendEvent != null && a.sendEvent.Any(e => e != null && e.Name == EventName));
                if (sw != null)
                {
                    int i = System.Array.FindIndex(sw.sendEvent, e => e != null && e.Name == EventName);
                    int page = sw.compareTo[i].Value;
                    // What really picks the page (found in 0.9.58's trace): "Check Current Pane" reads
                    // the save's own "currentInvPane" (the last page open, kept by "Opened") into its
                    // page number just before the switch, overwriting whatever was set. So the saved
                    // page is set to this one, here and again as that state starts.
                    SetSavedPage(page);
                    sw.intVariable.Value = page;
                    ForcePage.Install(check, sw.intVariable, page);
                    ForcePage.Armed = true;
                }
                else BorrowedLightMod.Instance.LogWarn("Blessing page: couldn't find this page's number; the inventory opens where it last was");
                // The event the inventory's current state ("Closed") moves on by, as if the Inventory
                // button were pressed. 0.9.2 sent OPEN and it stayed Closed: Closed listens for the
                // button itself and goes on by BUTTON PRESSED (most likely), then checks whether it
                // may open. Whichever of these the state actually has is used; its ways on are logged.
                HutongGames.PlayMaker.FsmState now = inv.FsmStates.FirstOrDefault(s => s.Name == inv.ActiveStateName);
                string[] ways = now?.Transitions.Select(t => t.EventName).ToArray() ?? new string[0];
                BorrowedLightMod.Instance.Log($"Blessing page: the inventory's {inv.ActiveStateName} goes on by: {string.Join(", ", ways)}");
                string Open = new[] { "BUTTON PRESSED", "OPEN" }.FirstOrDefault(e => ways.Contains(e));
                if (Open == null)
                {
                    BorrowedLightMod.Instance.LogWarn("Blessing page: none of those opens it; the page waits to be opened by hand");
                    return null;
                }
                inv.SendEvent(Open);
                BorrowedLightMod.Instance.Log($"Blessing page: sent {Open} to {inv.gameObject.name} (state {inv.ActiveStateName}) to show the {pendingReveal} perk unlocking");
                return inv;
            }
            catch (System.Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"Blessing page: couldn't open the inventory: {e.Message}");
                return null;
            }
        }

        private static void SetSavedPage(int page)
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null) return;
            int was = pd.GetInt("currentInvPane");
            pd.SetInt("currentInvPane", page);
            if (was != page) BorrowedLightMod.Instance.Log($"Blessing page: the saved last page was {was}; set to {page} (this page)");
        }

        /// <summary>
        /// Put in front of the inventory's "Check Current Pane" state: when armed (a challenge was
        /// just cleared), sets the saved last page and the page number to this page's, once, then disarms.
        /// </summary>
        private sealed class ForcePage : HutongGames.PlayMaker.FsmStateAction
        {
            public static bool Armed;
            public static int Frame = -1;   // 0.11.31: the frame this page is being picked in. At a bench the inventory would go to the charms first
            private HutongGames.PlayMaker.FsmInt variable;
            private int page;

            public static void Install(HutongGames.PlayMaker.FsmState state, HutongGames.PlayMaker.FsmInt variable, int page)
            {
                ForcePage existing = state.Actions.OfType<ForcePage>().FirstOrDefault();
                if (existing != null) { existing.variable = variable; existing.page = page; return; }
                var action = new ForcePage { variable = variable, page = page };
                var actions = new List<HutongGames.PlayMaker.FsmStateAction>(state.Actions);
                actions.Insert(0, action);
                state.Actions = actions.ToArray();
                action.Init(state);
            }

            public override void OnEnter()
            {
                if (Armed)
                {
                    Armed = false;
                    Frame = Time.frameCount;
                    SetSavedPage(page);
                    variable.Value = page;
                }
                Finish();
            }
        }

        public static void Hook()
        {
            InventoryHelper.AddInventoryPage(InventoryPageType.Empty, "Borrowed Light Blessing", ConvKey, EventName, PaneBool, Build);
            ModHooks.GetPlayerBoolHook += (name, orig) => orig && name == nameof(PlayerData.atBench) && ForcePage.Frame == Time.frameCount ? false : orig;
            ModHooks.GetPlayerBoolHook += (name, orig) => name == PaneBool ? BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight : orig;
            ModHooks.LanguageGetHook += (key, sheet, orig) => key == ConvKey ? "Blessing" : orig;
        }

        private static void Build(GameObject pane)
        {
            try
            {
                Transform inventory = pane.transform.parent;
                Transform inv = FindDeep(inventory, "Inv");
                Transform textName = inv != null ? FindDeep(inv, "Text Name") : null;
                Transform textDesc = inv != null ? FindDeep(inv, "Text Desc") : null;
                // The arrows are the pane's FSM variables; the objects may live outside the pane itself.
                Transform arrowL = FindDeep(pane.transform, "Arrow L") ?? FsmObject(pane, "Arrow L");
                Transform arrowR = FindDeep(pane.transform, "Arrow R") ?? FsmObject(pane, "Arrow R");

                if (inv == null || textName == null || textDesc == null)
                {
                    BorrowedLightMod.Instance.LogError($"Blessing page: missing from the Inventory page:" +
                        $"{(inv == null ? " Inv" : "")}{(textName == null ? " Text Name" : "")}{(textDesc == null ? " Text Desc" : "")}. " +
                        $"Children of {inventory.name}: {string.Join(", ", inventory.Cast<Transform>().Select(t => t.name))}");
                    return;
                }
                if (arrowL == null || arrowR == null)
                    BorrowedLightMod.Instance.LogWarn("Blessing page: no arrows found; sizing the card from the text instead. " +
                        $"Children of the page: {string.Join(", ", pane.transform.Cast<Transform>().Select(t => t.name))}");

                if (pane.GetComponent<View>() == null)
                    pane.AddComponent<View>().Init(pane, inv, textName, textDesc, arrowL, arrowR);
                BorrowedLightMod.Instance.Log("Blessing page added to the inventory");
            }
            catch (System.Exception e)
            {
                BorrowedLightMod.Instance.LogError($"Couldn't build the Blessing page: {e}");
            }
        }

        /// <summary>A GameObject one of the pane's state machines keeps in a variable (e.g. its arrows).</summary>
        private static Transform FsmObject(GameObject pane, string variable)
        {
            foreach (PlayMakerFSM fsm in pane.GetComponents<PlayMakerFSM>())
            {
                GameObject go = fsm.FsmVariables.FindFsmGameObject(variable)?.Value;
                if (go != null) return go.transform;
            }
            return null;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                Transform found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>
        /// The game's inventory text (an old TextMeshPro, TMProOld.TextMeshPro), reached by reflection so
        /// the mod needs no compile-time reference to wherever that type lives.
        /// </summary>
        internal sealed class GameText
        {
            private readonly Component tmp;
            private readonly System.Type type;

            public GameText(GameObject go)
            {
                foreach (Component c in go.GetComponents<Component>())
                    if (c != null && c.GetType().Name == "TextMeshPro") { tmp = c; break; }
                if (tmp == null) BorrowedLightMod.Instance.LogError($"Blessing page: no TextMeshPro on {go.name}");
                type = tmp?.GetType();
                Transform = go.transform;
            }

            public Transform Transform { get; }

            public string Text
            {
                set => Set("text", value);
            }

            public void SetRichText(bool on) => Set("richText", on);

            /// <summary>Places the text's top center at a point, wrapping at this width, lines centered (0.9.150: on the card).</summary>
            public void CenterWrap(Vector3 localPoint, float width) => Place(localPoint, width, new Vector2(0.5f, 1f), "Top", "Top");

            /// <summary>Places the text's top left corner at a point, wrapping at this width (0.9.150: the right column).</summary>
            public void TopLeftOn(Vector3 localPoint, float width) => Place(localPoint, width, new Vector2(0f, 1f), "TopLeft", "TopLeft");

            private void Place(Vector3 localPoint, float width, Vector2 pivot, string anchor, string alignment)
            {
                if (Transform is RectTransform rt) { rt.pivot = pivot; rt.sizeDelta = new Vector2(width, rt.sizeDelta.y); }
                foreach (Component c in Transform.GetComponents<Component>())
                {
                    if (c == null || c.GetType().Name != "TextContainer") continue;
                    var anchorProp = c.GetType().GetProperty("anchorPosition");
                    try { anchorProp?.SetValue(c, System.Enum.Parse(anchorProp.PropertyType, anchor), null); }
                    catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Blessing page: text anchor {anchor}: {e.Message}"); }
                    c.GetType().GetProperty("width")?.SetValue(c, width, null);
                }
                SetAlignment(alignment);
                Transform.localPosition = localPoint;
            }

            public void ScaleFont(float factor)
            {
                var prop = type?.GetProperty("fontSize");
                if (prop != null) prop.SetValue(tmp, (float)prop.GetValue(tmp, null) * factor, null);
            }

            /// <summary>Places the text's left edge, middle height, at a point, wrapping at this width.</summary>
            public void LeftOn(Vector3 localPoint, float width)
            {
                if (Transform is RectTransform rt) rt.pivot = new Vector2(0f, 0.5f);
                foreach (Component c in Transform.GetComponents<Component>())
                {
                    if (c == null || c.GetType().Name != "TextContainer") continue;
                    var anchorProp = c.GetType().GetProperty("anchorPosition");
                    try { anchorProp?.SetValue(c, System.Enum.Parse(anchorProp.PropertyType, "Left"), null); }
                    catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Blessing page: text anchor: {e.Message}"); }
                    c.GetType().GetProperty("width")?.SetValue(c, width, null);
                }
                SetAlignment("Left");
                Transform.localPosition = localPoint;
            }

            public float Alpha
            {
                set => Set("alpha", value);
            }

            /// <summary>What the text draws, in its parent's space (0.11.32). Empty before it's laid out.</summary>
            public Rect Drawn
            {
                get
                {
                    if (tmp == null || !(type.GetProperty("bounds")?.GetValue(tmp, null) is Bounds b)) return new Rect();
                    Vector3 p = Transform.localPosition, s = Transform.localScale;
                    return new Rect(p.x + b.min.x * s.x, p.y + b.min.y * s.y, b.size.x * s.x, b.size.y * s.y);
                }
            }

            private string middledFor;
            private static bool loggedMiddle;

            /// <summary>
            /// Moves the text up or down so the middle of what it draws sits at this height (in its
            /// parent's space), whatever its number of lines (0.9.60: the rows grew downward from their
            /// first line, so a two- or three-line perk hung below its icon). Measured from the drawn
            /// text's own bounds, after the text is laid out; only redone when the text changes.
            /// </summary>
            public void MiddleAt(float y, string text)
            {
                if (tmp == null || text == middledFor) return;
                try
                {
                    var force = type.GetMethod("ForceMeshUpdate", System.Type.EmptyTypes);
                    if (force != null) force.Invoke(tmp, null);
                    else type.GetMethods().FirstOrDefault(m => m.Name == "ForceMeshUpdate" && m.GetParameters().All(pa => pa.ParameterType == typeof(bool)))
                        ?.Invoke(tmp, new object[] { false });
                    var boundsProp = type.GetProperty("bounds");
                    if (boundsProp == null || !(boundsProp.GetValue(tmp, null) is Bounds b) || b.size.y <= 0f) return;
                    Vector3 p = Transform.localPosition;
                    float drawnMiddle = p.y + b.center.y * Transform.localScale.y;
                    p.y += y - drawnMiddle;
                    Transform.localPosition = p;
                    middledFor = text;
                    if (!loggedMiddle)
                    {
                        loggedMiddle = true;
                        BorrowedLightMod.Instance.Log($"Blessing page: perk text middled on its icon (moved {y - drawnMiddle:0.00} units, {b.size.y:0.00} tall)");
                    }
                }
                catch (System.Exception e)
                {
                    middledFor = text;   // don't retry every refresh
                    BorrowedLightMod.Instance.LogWarn($"Blessing page: couldn't middle a perk's text: {e.Message}");
                }
            }

            public void SetAlignment(string option)
            {
                var prop = type?.GetProperty("alignment");
                if (prop == null) return;
                try { prop.SetValue(tmp, System.Enum.Parse(prop.PropertyType, option), null); }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Blessing page: alignment {option}: {e.Message}"); }
            }

            private void Set(string property, object value)
            {
                var prop = type?.GetProperty(property);
                if (prop != null) prop.SetValue(tmp, value, null);
            }
        }

        /// <summary>A page's units per screen pixel (1080 tall).</summary>
        internal static float UnitsPerPixel(GameObject pane) => View.PixelSize(pane);

        /// <summary>The page's contents, refreshed while it's showing.</summary>
        private sealed class View : MonoBehaviour
        {
            // Screen layout, in pixels on a 1920x1080 reference (y measured from the top).
            private const float TitleX = 1510f, TitleY = 215f;     // where the copied item name lands
            // Card center. Measured in game (0.1.7): the title's anchor sits about 105 px higher than
            // assumed, so the card drew 105 px low; CardY is corrected for that. On screen the card
            // now runs from about y 200 to 760, level with the title, and the progress text fits
            // above the bottom ornament.
            // 0.9.1: the card is smaller (400 px tall, was 560), its top where it was, leaving more
            // room for the run's progress under it.
            private const float CardX = 520f, CardY = 295f;
            private const float CardHeightPx = 400f;
            private const float FallbackPixelsPerUnit = 64f;

            private GameText title, body, progress, flavor;
            // The right column (0.9.150): the rules, then the run's progress under them.
            private const float RightX = 1280f, ProgressY = 330f, ProgressTopY = 185f, RightWidthPx = 540f;
            private float progressAt = -1f;
            private Vector3 progressAlone, progressTop;
            private float progressWidth;
            private const float CardTextWidthPx = 236f;
            private SpriteRenderer frame, icon;

            // The three perks, beside the card: innate, left challenge, right challenge.
            // Screen layout (1920x1080): icons at x 754, rows at y 265, 345, 425; text from x 800.
            private const float PerkIconX = 754f, PerkTextX = 800f, PerkTextWidthPx = 430f, PerkIconPx = 64f;
            private static readonly float[] PerkY = { 265f, 345f, 425f, 505f, 585f };
            private readonly SpriteRenderer[] perkIcon = new SpriteRenderer[MaxPerkRows];
            private readonly SpriteRenderer[] perkLock = new SpriteRenderer[MaxPerkRows];
            private readonly GameText[] perkText = new GameText[MaxPerkRows];
            private readonly float[] perkMiddleY = new float[MaxPerkRows];   // each row's icon center, in the page's space
            private float unitsPerPixelCached;
            // The Blade's training vouchers (0.9.148): a row under the perks, with the map's shop picture.
            private const float VoucherY = 665f;
            private SpriteRenderer voucherIcon;
            private GameText voucherText;
            private float voucherMiddleY;
            private bool voucherIconTokens;
            private string revealSide;     // a perk unlocking on screen right now
            private float revealT;
            private float cardHeight;
            private float nextRefresh;
            private string shownDeity;

            public void Init(GameObject pane, Transform inv, Transform textName, Transform textDesc, Transform arrowL, Transform arrowR)
            {
                var sprites = new SpriteManager(typeof(BorrowedLightMod).Assembly, "BorrowedLight.Resources.");
                SpriteRenderer reference = arrowL != null ? arrowL.GetComponentInChildren<SpriteRenderer>() : null;
                if (reference == null) reference = pane.GetComponentInChildren<SpriteRenderer>(true);
                int layer = pane.layer;

                // Layout in screen terms, on a 1920x1080 reference, anchored to the title, which lands
                // where the Inventory page's item name does (centered at about x 1510, y 215 from the top).
                // The inventory camera converts pixels to this page's units.
                float unitsPerPixel = PixelSize(pane);
                title = Copy(textName, inv, pane, layer);
                Vector3 anchor = title.Transform.localPosition;
                Vector3 At(float px, float pyFromTop) => new Vector3(
                    anchor.x + (px - TitleX) * unitsPerPixel,
                    anchor.y - (pyFromTop - TitleY) * unitsPerPixel,
                    anchor.z);

                // The card, on the left half: as tall as the text column, centered in the open space.
                cardHeight = CardHeightPx * unitsPerPixel;
                var card = new GameObject("Blessing Card") { layer = layer };
                card.transform.SetParent(pane.transform, false);
                card.transform.localPosition = At(CardX, CardY);
                frame = NewRenderer("Frame", card.transform, layer, reference, 0);
                frame.sprite = sprites.GetSprite("card_focus");
                frame.transform.localScale = Vector3.one * (cardHeight / frame.sprite.bounds.size.y);
                icon = NewRenderer("Icon", card.transform, layer, reference, 1);

                // The perks, between the card and the rules.
                unitsPerPixelCached = unitsPerPixel;
                Sprite lockSprite = sprites.GetSprite("lock");
                var rows = new GameObject[MaxPerkRows];
                for (int i = 0; i < MaxPerkRows; i++)
                {
                    var row = rows[i] = new GameObject($"Perk {i + 1}") { layer = layer };
                    row.transform.SetParent(pane.transform, false);
                    row.transform.localPosition = At(PerkIconX, PerkY[i]);
                    perkIcon[i] = NewRenderer("Icon", row.transform, layer, reference, 1);
                    perkLock[i] = NewRenderer("Lock", row.transform, layer, reference, 2);
                    perkLock[i].sprite = lockSprite;
                    if (lockSprite != null) perkLock[i].transform.localScale = Vector3.one * (PerkIconPx * 0.75f * unitsPerPixel / lockSprite.bounds.size.y);
                    perkText[i] = Copy(textDesc, inv, pane, layer);
                    perkText[i].ScaleFont(0.62f);
                    perkText[i].LeftOn(At(PerkTextX, PerkY[i]), PerkTextWidthPx * unitsPerPixel);
                    perkMiddleY[i] = row.transform.localPosition.y;
                }
                pane.AddComponent<PerkCursor>().Init(rows, () => Mathf.Min(MaxPerkRows, PerksOf(Blessed).Count), PerkBox, StartRow);

                {
                    var row = new GameObject("Training Vouchers") { layer = layer };
                    row.transform.SetParent(pane.transform, false);
                    row.transform.localPosition = At(PerkIconX, VoucherY);
                    voucherIcon = NewRenderer("Icon", row.transform, layer, reference, 1);
                    voucherText = Copy(textDesc, inv, pane, layer);
                    voucherText.ScaleFont(0.62f);
                    voucherText.LeftOn(At(PerkTextX, VoucherY), PerkTextWidthPx * unitsPerPixel);
                    voucherMiddleY = row.transform.localPosition.y;
                }

                // Rules on the right, where the Inventory page shows an item's description.
                body = Copy(textDesc, inv, pane, layer);
                body.ScaleFont(0.85f);

                // On the card (0.9.150): the deity's name across its top, its words across its bottom.
                // The right column is left for the rules and the run's progress.
                title.ScaleFont(0.62f);
                title.CenterWrap(At(CardX, CardY - CardHeightPx / 2f + 22f), CardTextWidthPx * unitsPerPixel);
                flavor = Copy(textDesc, inv, pane, layer);
                flavor.ScaleFont(0.62f);
                flavor.CenterWrap(At(CardX, CardY + CardHeightPx / 2f - 82f), CardTextWidthPx * unitsPerPixel);

                // Run progress on the right, under the rules (under the card until 0.9.150).
                progress = Copy(textDesc, inv, pane, layer);
                progress.ScaleFont(0.75f);
                progress.TopLeftOn(At(RightX, ProgressY), RightWidthPx * unitsPerPixel);
                progressAlone = At(RightX, ProgressY);
                progressTop = At(RightX, ProgressTopY);
                progressWidth = RightWidthPx * unitsPerPixel;
                BorrowedLightMod.Instance.Log($"Blessing page: {1f / unitsPerPixel:0.0} px per unit");

                Refresh();
            }

            /// <summary>This page's units per screen pixel (1080 tall), from the inventory's orthographic camera.</summary>
            internal static float PixelSize(GameObject pane)
            {
                Camera cam = GameCameras.instance != null ? GameCameras.instance.hudCamera : null;
                float worldPerPixel = cam != null && cam.orthographic
                    ? 2f * cam.orthographicSize / 1080f
                    : 1f / FallbackPixelsPerUnit;
                if (cam == null || !cam.orthographic)
                    BorrowedLightMod.Instance.LogWarn("Blessing page: no orthographic inventory camera; guessing the scale");
                float scale = Mathf.Abs(pane.transform.lossyScale.y);
                return worldPerPixel / (scale > 0f ? scale : 1f);
            }

            private static SpriteRenderer NewRenderer(string name, Transform parent, int layer, SpriteRenderer reference, int orderOffset)
            {
                var go = new GameObject(name) { layer = layer };
                go.transform.SetParent(parent, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                if (reference != null)
                {
                    sr.sortingLayerID = reference.sortingLayerID;
                    sr.sortingOrder = reference.sortingOrder + orderOffset;
                }
                return sr;
            }

            private static GameText Copy(Transform original, Transform inv, GameObject pane, int layer)
            {
                GameObject copy = Instantiate(original.gameObject, pane.transform);
                copy.name = "Blessing " + original.name;
                copy.layer = layer;
                // The same place on this page as the original has on the Inventory page.
                copy.transform.localPosition = inv.InverseTransformPoint(original.position);
                var text = new GameText(copy);
                text.SetRichText(true);
                text.Text = "";
                return text;
            }

            /// <summary>Whether this page is the one the inventory shows (its object is active only then).</summary>
            public static bool Showing => showingCount > 0;
            private static int showingCount;
            private void OnEnable() => showingCount++;
            private void OnDisable() => showingCount = Mathf.Max(0, showingCount - 1);

            private void Update()
            {
                AnimateReveal();
                if (Time.unscaledTime < nextRefresh) return;
                nextRefresh = Time.unscaledTime + 0.5f;
                Refresh();
            }

            private void Refresh()
            {
                LocalSettings ls = BorrowedLightMod.LS;
                if (ls == null || !ls.IsBorrowedLight) return;
                Deity d = DeityTable.Get(ls.Deity);
                if (d == null) return;

                if (shownDeity != d.Id)
                {
                    shownDeity = d.Id;
                    Sprite s = CharmSprite(d.SpriteCharm);
                    icon.sprite = s;
                    if (s != null)
                    {
                        float target = cardHeight * 0.4f;
                        icon.transform.localScale = Vector3.one * (target / Mathf.Max(s.bounds.size.x, s.bounds.size.y));
                    }
                }

                title.Text = d.Name.ToUpperInvariant();
                flavor.Text = string.IsNullOrEmpty(d.Flavor) ? "" : $"<i>{d.Flavor}</i>";
                body.Text = Rules(d, ls);
                progress.Text = Progress(ls);
                // Under Go Alone's words, or at the top of the column for a blessing (its rules are rows now).
                float py = d.Id == "Alone" ? ProgressY : ProgressTopY;
                if (!Mathf.Approximately(py, progressAt)) { progressAt = py; progress.TopLeftOn(d.Id == "Alone" ? progressAlone : progressTop, progressWidth); }
                RefreshPerks(d, ls);
                RefreshVouchers();
            }

            /// <summary>The Blade's training vouchers: the map's picture, how many are held, and the arts trained.</summary>
            private void RefreshVouchers()
            {
                string line = BladeFeats.VoucherLine();
                bool tokens = false;
                if (line == null) { line = CharmCopies.TokenLine(); tokens = line != null; }   // 0.9.231: the Excess's Charm Tokens, same row
                bool shown = line != null;
                voucherIcon.gameObject.SetActive(shown);
                if (!shown) { voucherText.Text = ""; return; }
                if (voucherIcon.sprite == null || voucherIconTokens != tokens)
                {
                    voucherIconTokens = tokens;
                    Sprite s = tokens ? CharmCopies.TokenSprite : BladeFeats.VoucherSprite();
                    voucherIcon.sprite = s;
                    if (s != null) voucherIcon.transform.localScale = Vector3.one * IconScale(s);
                }
                voucherText.Text = line;
                voucherText.MiddleAt(voucherMiddleY, line);
            }

            private static Deity Blessed => BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight ? null : DeityTable.Get(BorrowedLightMod.LS.Deity);

            /// <summary>Where the cursor starts: the perk a challenge has just unlocked, or the first.</summary>
            private static int StartRow()
            {
                string side = startSide;
                startSide = null;
                return side == null ? 0 : Mathf.Max(0, PerksOf(Blessed).FindIndex(p => p.Side == side));
            }

            /// <summary>A perk's icon and words together, seen from its row's object (at the icon's middle).</summary>
            private Rect PerkBox(int i)
            {
                float u = unitsPerPixelCached, edge = (PerkIconPx / 2f + 10f) * u, most = (PerkTextX - PerkIconX + PerkTextWidthPx + 14f) * u;
                Rect words = perkText[i].Drawn;
                float right = perkText[i].Transform.parent == null || words.width <= 0f ? most
                    : Mathf.Clamp(words.xMax - perkIcon[i].transform.parent.localPosition.x + 20f * u, 2f * edge, most);
                float tall = Mathf.Clamp(words.height + 10f * u, (PerkIconPx + 10f) * u, 86f * u);   // the rows are 80 apart
                return new Rect(-edge, -tall / 2f, edge + right, tall);
            }

            /// <summary>The perk rows: icon and text when earned, a padlock when not (and nothing for Go Alone).</summary>
            private void RefreshPerks(Deity d, LocalSettings ls)
            {
                var perks = PerksOf(d);
                if (pendingReveal != null && revealSide == null && perks.Count > 0)
                {
                    revealSide = pendingReveal;   // the page is open: play it now
                    pendingReveal = null;
                    revealT = 0f;
                }
                for (int i = 0; i < MaxPerkRows; i++)
                {
                    bool shown = i < perks.Count;
                    perkIcon[i].gameObject.SetActive(shown);
                    perkLock[i].gameObject.SetActive(shown);
                    if (!shown) { perkText[i].Text = ""; continue; }

                    var perk = perks[i];
                    bool earned = perk.Side == null || (perk.Side == "Left" ? ls.LeftFavor : ls.RightFavor);
                    Sprite s = CharmSprite(perk.Icon);
                    if (perkIcon[i].sprite != s)
                    {
                        perkIcon[i].sprite = s;
                        if (s != null) perkIcon[i].transform.localScale = Vector3.one * IconScale(s);
                    }
                    if (revealSide != null && i == perks.FindIndex(p => p.Side == revealSide)) continue;   // the animation draws this one
                    perkIcon[i].enabled = earned;
                    perkLock[i].enabled = !earned;
                    perkText[i].Alpha = 1f;
                    string line = earned ? perk.Text : $"<color={Dim}>{(perk.Side == "Left" ? "Medium" : "Hard")} challenge: not yet cleared</color>";
                    perkText[i].Text = line;
                    perkText[i].MiddleAt(perkMiddleY[i], line);
                }
            }

            private float IconScale(Sprite s) => PerkIconPx * unitsPerPixelCached / Mathf.Max(s.bounds.size.x, s.bounds.size.y);

            /// <summary>
            /// A challenge perk unlocking: the padlock swells and fades, the perk's icon pops in
            /// (overshooting a little), then its text fades in. About a second and a half.
            /// </summary>
            private void AnimateReveal()
            {
                if (revealSide == null) return;
                Deity d = DeityTable.Get(BorrowedLightMod.LS?.Deity);
                var perks = PerksOf(d);
                int i = perks.FindIndex(p => p.Side == revealSide);
                if (i < 0) { revealSide = null; return; }
                if (revealT == 0f) BorrowedLightMod.Instance.Log($"Blessing page: the {revealSide} perk unlocks");
                revealT += Time.unscaledDeltaTime;

                float lockK = Mathf.Clamp01(revealT / 0.5f);
                perkLock[i].enabled = lockK < 1f;
                perkLock[i].color = new Color(1f, 1f, 1f, 1f - lockK);
                if (perkLock[i].sprite != null)
                    perkLock[i].transform.localScale = Vector3.one * (PerkIconPx * 0.75f * unitsPerPixelCached / perkLock[i].sprite.bounds.size.y) * (1f + 0.6f * lockK);

                float popK = Mathf.Clamp01((revealT - 0.35f) / 0.5f);
                perkIcon[i].enabled = popK > 0f;
                if (perkIcon[i].sprite != null)
                {
                    float overshoot = popK < 1f ? Mathf.Sin(popK * Mathf.PI * 0.75f) / Mathf.Sin(Mathf.PI * 0.75f) : 1f;
                    perkIcon[i].transform.localScale = Vector3.one * IconScale(perkIcon[i].sprite) * Mathf.Max(0.01f, overshoot);
                }

                float textK = Mathf.Clamp01((revealT - 0.8f) / 0.6f);
                perkText[i].Text = perks[i].Text;
                perkText[i].MiddleAt(perkMiddleY[i], perks[i].Text);
                perkText[i].Alpha = textK;
                if (revealT >= 1.6f)
                {
                    revealSide = null;
                    nextRefresh = 0f;   // settle into the earned look
                }
            }

            private static string Rules(Deity d, LocalSettings ls)
            {
                var sb = new StringBuilder();
                if (d.Id == "Alone")
                {
                    sb.Append("No blessing, and no weakness.\nClearing the right challenge is its own reward.");
                    return sb.ToString();
                }
                // The costs and downsides are a perk row beside the card from 0.9.151.
                return "";
            }

            private static string Progress(LocalSettings ls)
            {
                var sb = new StringBuilder();
                int done = ls.LoopsCompleted;
                if (ls.FinaleOutcome == "won") sb.Append("<color=#e8c860>The Pure Vessel has fallen: the run is won</color>\n");
                sb.Append(ls.LoopActive
                    ? $"Descent {done + 1} of {LoopPlans.RunLoops}"
                    : done == 0 ? "The well awaits" : $"{done} of {LoopPlans.RunLoops} descents survived");

                List<string> beaten = ls.GuardianByLoop
                    .Where(kv => kv.Key <= done)
                    .OrderBy(kv => kv.Key)
                    .Select(kv => GuardianPool.Get(kv.Value.Id)?.Name ?? kv.Value.Id)
                    .Distinct()   // past the last loop they come round again (0.9.70)
                    .ToList();
                if (beaten.Count > 0) sb.Append($"\nGuardians fallen: {string.Join(", ", beaten)}");

                if (ls.LoopActive && ls.Layout?.GuardianId != null && !ls.GuardianDefeated)
                    sb.Append($"\nThis descent ends at {GuardianPool.Get(ls.Layout.GuardianId)?.Name ?? ls.Layout.GuardianId}");

                var rescued = Hub.NpcRoster.All.Where(n => ls.Rescued.Contains(n.Id)).Select(n => n.Name).ToList();
                if (rescued.Count > 0) sb.Append($"\nFound and sent home: {string.Join(", ", rescued)}");
                if (ls.LettersNews != null && ls.TranslatedForLoop == ls.LoopsCompleted + 1) sb.Append($"\nCornifer's news: {ls.LettersNews}");
                if (ls.MapTier > 0) sb.Append($"\nCornifer's map: level {ls.MapTier} (hold Quick Map in a descent)");
                if (ls.LoopReports.Count > 0) sb.Append($"\nGrades: {string.Join(", ", ls.LoopReports.Select(r => r.Grade))}");
                if (ls.LoopActive && ls.RescueByLoop.TryGetValue(done + 1, out RescueSpot lost) && !ls.Rescued.Contains(lost.Id))
                    sb.Append("\nSomeone is lost in this descent");

                // Tithes (0.9.80): the run's, a trial under way, a tablet still lying in this descent.
                List<string> chosen = Run.Tithes.Chosen(ls.Tithes);
                if (Run.Tithes.DifficultyOf(ls.Tithes, ls.Deity ?? "Alone") >= BestWin.Devout)
                    sb.Append($"\nDevout: {Run.Tithes.OwnFor(ls.Deity).Name}{(chosen.Count > 0 ? $". Tithes: {Run.Tithes.Names(chosen)}" : "")}");
                else if (chosen.Count > 0) sb.Append($"\nTithes: {Run.Tithes.Names(chosen)}");
                if (ls.TrialTithe != null && Run.Tithes.IsOn(ls.TrialTithe))
                    sb.Append($"\n<color=#e8c860>Trial of {Run.Tithes.Get(ls.TrialTithe)?.Name}: clear this descent to find it</color>");
                else if (ls.LoopActive && ls.TabletByLoop.ContainsKey(done + 1) && ls.TrialLoop != done + 1)
                    sb.Append("\nA tithe's tablet lies in this descent");
                // Tithe's fee and The Hunt's clock (0.9.90).
                if (ls.LoopActive && Run.Tithes.IsOn(Run.Tithes.Quota))
                    sb.Append($"\nTithe: {Run.Tithes.Fee(done + 1)} Geo due when this descent ends");
                string kin = BroodKin.Summary();
                if (kin != null) sb.Append($"\n<color=#f0dc8c>{kin}</color>");
                string swarm = DevouringSwarm.Summary();
                if (swarm != null) sb.Append($"\n<color=#e8c860>{swarm}</color>");
                string carapace = Run.HeavyCarapace.Summary();
                if (carapace != null) sb.Append($"\n<color=#e8c860>{carapace}</color>");
                string feats = BladeFeats.Summary();
                if (feats != null) sb.Append($"\n<color=#f0dc8c>{feats}</color>");
                string hesitation = Run.Hesitation.Summary();
                if (hesitation != null) sb.Append($"\n<color=#e8c860>{hesitation}</color>");
                string copper = Run.CopperNail.Summary();
                if (copper != null) sb.Append($"\n<color=#e8c860>{copper}</color>");
                if (ls.LoopActive && Run.Tithes.IsOn(Run.Tithes.Hunt))
                {
                    float left = Run.TheHunt.Par - Run.TheHunt.Clock;
                    sb.Append(ls.GuardianDefeated ? "\nThe Hunt: over for this descent"
                        : left > 0f ? $"\nThe Hunt: the Shade comes in {(int)left / 60}:{(int)left % 60:00}"
                        : "\n<color=#e8c860>The Hunt: the Shade is hunting</color>");
                }

                int notches = Enumerable.Range(1, done).Count(GuardianRewards.GivesNotch);
                if (notches > 0) sb.Append($"\nNotches from guardians: {notches}");
                if (ls.ChallengeSide != null) sb.Append($"\nRunning the {ls.ChallengeSide.ToLower()} course");
                if (ls.Nightmares > 0) sb.Append($"\nNightmares: {ls.Nightmares}");
                return sb.ToString();
            }

            private static readonly Dictionary<string, Sprite> charmSprites = new Dictionary<string, Sprite>();

            private static Sprite CharmSprite(string item)
            {
                if (item == MidnightSnackHud.PerkName) return MidnightSnackHud.Icon;   // 0.11.29: the Retainer's own picture
                // Grimmchild: the game's own charm icon (0.9.66). ItemChanger's Grimmchild2 picture had
                // a stray mark at its top right corner.
                if (item.StartsWith("Grimmchild"))
                {
                    Sprite own = Economy.CharmExchange.Icon(40);
                    if (own != null) return own;
                }
                if (charmSprites.TryGetValue(item, out Sprite cached)) return cached;
                Sprite sprite = null;
                try { sprite = (Finder.GetItem(item)?.UIDef as MsgUIDef)?.sprite?.Value; }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"No icon for {item}: {e.Message}"); }
                charmSprites[item] = sprite;
                return sprite;
            }
        }
    }
}
