using System.Collections.Generic;
using System.Linq;
using System.Text;
using DeityRun.Generation;
using DeityRun.Guardians;
using ItemChanger;
using ItemChanger.Internal;
using ItemChanger.UIDefs;
using Modding;
using SFCore;
using UnityEngine;

namespace DeityRun.Blessings
{
    /// <summary>
    /// A "Blessing" page in the inventory, beside Inventory, Charms, Map and Journal, shown only in
    /// Deity Run saves. Left: the deity's card, as on the blessing menu, with the run's progress
    /// under it. Right: the deity's name, its rules, and its favors, earned or not.
    ///
    /// SFCore makes the page (an empty copy of the Inventory pane, keeping its border and arrows).
    /// The text objects are copies of the Inventory pane's own name and description text (set by reflection, see GameText), so they
    /// match the game's fonts and sizes; positions are worked out from the pane's arrows.
    /// </summary>
    internal static class BlessingPane
    {
        private const string PaneBool = "deityRunBlessingPane";
        private const string ConvKey = "PANE_DEITYRUN_BLESSING";
        private const string EventName = "DEITYRUN BLESSING";
        private const string Weak = "#e0524a";   // the weakness red, as on the cards
        private const string Dim = "#8c909a";    // not yet earned

        /// <summary>
        /// Each deity's innate perks (what it has from the start; one or two), with placeholder icons:
        /// game charms that fit each perk. Where a deity's only innate is a charm cost, that's it.
        /// </summary>
        private static readonly Dictionary<string, (string Icon, string Text)[]> Innate = new Dictionary<string, (string, string)[]>
        {
            { "Blade",  new[] { ("Nailmaster's_Glory", "Nail charms cost 1 less") } },
            { "Sage",   new[] { ("Spell_Twister", "Spells arrive fully grown: Shade Soul, Descending Dark, Abyss Shriek") } },
            { "Shell",  new[] { ("Lifeblood_Core", "Bloodbank: lifeblood you bring home is kept, topped up at every bench"),
                                ("Thorns_of_Agony", "Bloodburst: each lifeblood mask that breaks bursts, hurting foes nearby") } },
            { "Brood",  new[] { ("Grimmchild2", "Grimmchild from the start, free; the Troupe comes to Dirtmouth") } },
            { "Excess", new[] { ("Fragile_Heart", "Overcharming doesn't double damage taken"),
                                ("Fragile_Greed", "Take two charms from every shrine and guardian offer") } },
            { "Many",   new[] { ("Grubsong", "1-notch charms cost 0") } },
        };

        /// <summary>Placeholder icons for each deity's left and right challenge perks.</summary>
        private static readonly Dictionary<string, (string Left, string Right)> ChallengeIcons = new Dictionary<string, (string, string)>
        {
            { "Blade",  ("Quick_Slash", "Fragile_Strength") },
            { "Sage",   ("Flukenest", "Spell_Twister") },
            { "Shell",  ("Stalwart_Shell", "Dreamshield") },
            { "Brood",  ("Glowing_Womb", "Weaversong") },
            { "Excess", ("Unbreakable_Heart", "Unbreakable_Strength") },
            { "Many",   ("Sprintmaster", "Dashmaster") },
        };

        private const int MaxPerkRows = 4;   // two innate, left, right

        /// <summary>The perk rows for a deity, in order: innate ones, then left, then right (Side null for innate).</summary>
        private static List<(string Icon, string Text, string Side)> PerksOf(Deity d)
        {
            var rows = new List<(string, string, string)>();
            if (d == null || d.Id == "Alone" || !Innate.TryGetValue(d.Id, out var innate) || !ChallengeIcons.TryGetValue(d.Id, out var ch))
                return rows;
            foreach (var p in innate) rows.Add((p.Icon, p.Text, null));
            rows.Add((ch.Left, d.LeftFavor, "Left"));
            rows.Add((ch.Right, d.RightFavor, "Right"));
            return rows;
        }

        /// <summary>A challenge perk to show being unlocked the next time the page is open ("Left" or "Right").</summary>
        private static string pendingReveal;

        /// <summary>
        /// A challenge is cleared and the Knight is home: once they're standing, the inventory opens
        /// straight to this page and the side's perk unlocks on it.
        /// </summary>
        public static void ShowUnlock(string side)
        {
            pendingReveal = side;
            GameManager.instance.StartCoroutine(OpenWhenSettled());
        }

        private static System.Collections.IEnumerator OpenWhenSettled()
        {
            float waited = 0f;
            while (waited < 10f)
            {
                HeroController h = HeroController.instance;
                if (h != null && h.acceptingInput && !h.cState.transitioning && h.cState.onGround) break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.6f);
            HeroController hero = HeroController.instance;
            DeityRunMod.Instance.Log($"Blessing page: opening after {waited:0.0} s (accepting input: {hero?.acceptingInput}, on ground: {hero?.cState.onGround})");
            PlayMakerFSM inv = OpenToThisPage();
            if (inv == null) yield break;
            string before = inv.ActiveStateName;
            yield return new WaitForSeconds(1f);
            DeityRunMod.Instance.Log($"Blessing page: the inventory went from {before} to {inv.ActiveStateName}");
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
                PlayMakerFSM inv = GameCameras.instance == null ? null : GameCameras.instance
                    .GetComponentsInChildren<PlayMakerFSM>(true).FirstOrDefault(f => f.FsmName == "Inventory Control");
                if (inv == null) { DeityRunMod.Instance.LogWarn("Blessing page: no inventory to open"); return null; }

                HutongGames.PlayMaker.FsmState check = inv.FsmStates.FirstOrDefault(s => s.Name == "Check Current Pane");
                var sw = check?.Actions.OfType<HutongGames.PlayMaker.Actions.IntSwitch>()
                    .FirstOrDefault(a => a.sendEvent != null && a.sendEvent.Any(e => e != null && e.Name == EventName));
                if (sw != null)
                {
                    int i = System.Array.FindIndex(sw.sendEvent, e => e != null && e.Name == EventName);
                    sw.intVariable.Value = sw.compareTo[i].Value;
                }
                else DeityRunMod.Instance.LogWarn("Blessing page: couldn't find this page's number; the inventory opens where it last was");
                // The event the inventory's current state ("Closed") moves on by, as if the Inventory
                // button were pressed. 0.9.2 sent OPEN and it stayed Closed: Closed listens for the
                // button itself and goes on by BUTTON PRESSED (most likely), then checks whether it
                // may open. Whichever of these the state actually has is used; its ways on are logged.
                HutongGames.PlayMaker.FsmState now = inv.FsmStates.FirstOrDefault(s => s.Name == inv.ActiveStateName);
                string[] ways = now?.Transitions.Select(t => t.EventName).ToArray() ?? new string[0];
                DeityRunMod.Instance.Log($"Blessing page: the inventory's {inv.ActiveStateName} goes on by: {string.Join(", ", ways)}");
                string Open = new[] { "BUTTON PRESSED", "OPEN" }.FirstOrDefault(e => ways.Contains(e));
                if (Open == null)
                {
                    DeityRunMod.Instance.LogWarn("Blessing page: none of those opens it; the page waits to be opened by hand");
                    return null;
                }
                inv.SendEvent(Open);
                DeityRunMod.Instance.Log($"Blessing page: sent {Open} to {inv.gameObject.name} (state {inv.ActiveStateName}) to show the {pendingReveal} perk unlocking");
                return inv;
            }
            catch (System.Exception e)
            {
                DeityRunMod.Instance.LogWarn($"Blessing page: couldn't open the inventory: {e.Message}");
                return null;
            }
        }

        public static void Hook()
        {
            InventoryHelper.AddInventoryPage(InventoryPageType.Empty, "Deity Run Blessing", ConvKey, EventName, PaneBool, Build);
            ModHooks.GetPlayerBoolHook += (name, orig) => name == PaneBool ? DeityRunMod.LS != null && DeityRunMod.LS.IsDeityRun : orig;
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
                    DeityRunMod.Instance.LogError($"Blessing page: missing from the Inventory page:" +
                        $"{(inv == null ? " Inv" : "")}{(textName == null ? " Text Name" : "")}{(textDesc == null ? " Text Desc" : "")}. " +
                        $"Children of {inventory.name}: {string.Join(", ", inventory.Cast<Transform>().Select(t => t.name))}");
                    return;
                }
                if (arrowL == null || arrowR == null)
                    DeityRunMod.Instance.LogWarn("Blessing page: no arrows found; sizing the card from the text instead. " +
                        $"Children of the page: {string.Join(", ", pane.transform.Cast<Transform>().Select(t => t.name))}");

                if (pane.GetComponent<View>() == null)
                    pane.AddComponent<View>().Init(pane, inv, textName, textDesc, arrowL, arrowR);
                DeityRunMod.Instance.Log("Blessing page added to the inventory");
            }
            catch (System.Exception e)
            {
                DeityRunMod.Instance.LogError($"Couldn't build the Blessing page: {e}");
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
        private sealed class GameText
        {
            private readonly Component tmp;
            private readonly System.Type type;

            public GameText(GameObject go)
            {
                foreach (Component c in go.GetComponents<Component>())
                    if (c != null && c.GetType().Name == "TextMeshPro") { tmp = c; break; }
                if (tmp == null) DeityRunMod.Instance.LogError($"Blessing page: no TextMeshPro on {go.name}");
                type = tmp?.GetType();
                Transform = go.transform;
            }

            public Transform Transform { get; }

            public string Text
            {
                set => Set("text", value);
            }

            public void SetRichText(bool on) => Set("richText", on);

            /// <summary>Places the text's top center at a point, whichever edge the original hung from.</summary>
            public void CenterOn(Vector3 localPoint)
            {
                if (Transform is RectTransform rt) rt.pivot = new Vector2(0.5f, 1f);
                // Old TextMeshPro sizes world text with a TextContainer, which has its own anchor.
                foreach (Component c in Transform.GetComponents<Component>())
                {
                    if (c == null || c.GetType().Name != "TextContainer") continue;
                    var prop = c.GetType().GetProperty("anchorPosition");
                    if (prop == null) continue;
                    try { prop.SetValue(c, System.Enum.Parse(prop.PropertyType, "Top"), null); }
                    catch (System.Exception e) { DeityRunMod.Instance.LogWarn($"Blessing page: text anchor: {e.Message}"); }
                }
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
                    catch (System.Exception e) { DeityRunMod.Instance.LogWarn($"Blessing page: text anchor: {e.Message}"); }
                    c.GetType().GetProperty("width")?.SetValue(c, width, null);
                }
                SetAlignment("Left");
                Transform.localPosition = localPoint;
            }

            public float Alpha
            {
                set => Set("alpha", value);
            }

            public void SetAlignment(string option)
            {
                var prop = type?.GetProperty("alignment");
                if (prop == null) return;
                try { prop.SetValue(tmp, System.Enum.Parse(prop.PropertyType, option), null); }
                catch (System.Exception e) { DeityRunMod.Instance.LogWarn($"Blessing page: alignment {option}: {e.Message}"); }
            }

            private void Set(string property, object value)
            {
                var prop = type?.GetProperty(property);
                if (prop != null) prop.SetValue(tmp, value, null);
            }
        }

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

            private GameText title, body, progress;
            private SpriteRenderer frame, icon;

            // The three perks, beside the card: innate, left challenge, right challenge.
            // Screen layout (1920x1080): icons at x 754, rows at y 265, 345, 425; text from x 800.
            private const float PerkIconX = 754f, PerkTextX = 800f, PerkTextWidthPx = 430f, PerkIconPx = 64f;
            private static readonly float[] PerkY = { 265f, 345f, 425f, 505f };
            private readonly SpriteRenderer[] perkIcon = new SpriteRenderer[MaxPerkRows];
            private readonly SpriteRenderer[] perkLock = new SpriteRenderer[MaxPerkRows];
            private readonly GameText[] perkText = new GameText[MaxPerkRows];
            private float unitsPerPixelCached;
            private string revealSide;     // a perk unlocking on screen right now
            private float revealT;
            private float cardHeight;
            private float nextRefresh;
            private string shownDeity;

            public void Init(GameObject pane, Transform inv, Transform textName, Transform textDesc, Transform arrowL, Transform arrowR)
            {
                var sprites = new SpriteManager(typeof(DeityRunMod).Assembly, "DeityRun.Resources.");
                SpriteRenderer reference = arrowL != null ? arrowL.GetComponentInChildren<SpriteRenderer>() : null;
                if (reference == null) reference = pane.GetComponentInChildren<SpriteRenderer>(true);
                int layer = pane.layer;

                // Layout in screen terms, on a 1920x1080 reference, anchored to the title, which lands
                // where the Inventory page's item name does (centered at about x 1510, y 215 from the top).
                // The inventory camera converts pixels to this page's units.
                float unitsPerPixel = UnitsPerPixel(pane);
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
                for (int i = 0; i < MaxPerkRows; i++)
                {
                    var row = new GameObject($"Perk {i + 1}") { layer = layer };
                    row.transform.SetParent(pane.transform, false);
                    row.transform.localPosition = At(PerkIconX, PerkY[i]);
                    perkIcon[i] = NewRenderer("Icon", row.transform, layer, reference, 1);
                    perkLock[i] = NewRenderer("Lock", row.transform, layer, reference, 2);
                    perkLock[i].sprite = lockSprite;
                    if (lockSprite != null) perkLock[i].transform.localScale = Vector3.one * (PerkIconPx * 0.75f * unitsPerPixel / lockSprite.bounds.size.y);
                    perkText[i] = Copy(textDesc, inv, pane, layer);
                    perkText[i].ScaleFont(0.62f);
                    perkText[i].LeftOn(At(PerkTextX, PerkY[i]), PerkTextWidthPx * unitsPerPixel);
                }

                // Rules on the right, where the Inventory page shows an item's description.
                body = Copy(textDesc, inv, pane, layer);
                body.ScaleFont(0.85f);

                // Run progress under the card, centered on it.
                progress = Copy(textDesc, inv, pane, layer);
                progress.SetAlignment("Top");
                progress.CenterOn(At(CardX, CardY + CardHeightPx / 2f + 30f));
                progress.ScaleFont(0.75f);
                DeityRunMod.Instance.Log($"Blessing page: {1f / unitsPerPixel:0.0} px per unit");

                Refresh();
            }

            /// <summary>This page's units per screen pixel (1080 tall), from the inventory's orthographic camera.</summary>
            private static float UnitsPerPixel(GameObject pane)
            {
                Camera cam = GameCameras.instance != null ? GameCameras.instance.hudCamera : null;
                float worldPerPixel = cam != null && cam.orthographic
                    ? 2f * cam.orthographicSize / 1080f
                    : 1f / FallbackPixelsPerUnit;
                if (cam == null || !cam.orthographic)
                    DeityRunMod.Instance.LogWarn("Blessing page: no orthographic inventory camera; guessing the scale");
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

            private void Update()
            {
                AnimateReveal();
                if (Time.unscaledTime < nextRefresh) return;
                nextRefresh = Time.unscaledTime + 0.5f;
                Refresh();
            }

            private void Refresh()
            {
                LocalSettings ls = DeityRunMod.LS;
                if (ls == null || !ls.IsDeityRun) return;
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
                body.Text = Rules(d, ls);
                progress.Text = Progress(ls);
                RefreshPerks(d, ls);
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
                    if (revealSide != null && perk.Side == revealSide) continue;   // the animation draws this one
                    perkIcon[i].enabled = earned;
                    perkLock[i].enabled = !earned;
                    perkText[i].Alpha = 1f;
                    perkText[i].Text = earned ? perk.Text : $"<color={Dim}>{perk.Side} challenge: not yet cleared</color>";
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
                Deity d = DeityTable.Get(DeityRunMod.LS?.Deity);
                var perks = PerksOf(d);
                int i = perks.FindIndex(p => p.Side == revealSide);
                if (i < 0) { revealSide = null; return; }
                if (revealT == 0f) DeityRunMod.Instance.Log($"Blessing page: the {revealSide} perk unlocks");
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
                sb.Append($"<i>{d.Flavor}</i>\n\n");
                if (d.Id == "Alone")
                {
                    sb.Append("No blessing, and no weakness.\nClearing the right challenge is its own reward.");
                    return sb.ToString();
                }
                // The challenges' favors are the perks beside the card now.
                sb.Append($"{d.Plus}\n<color={Weak}>{d.Minus}</color>");
                return sb.ToString();
            }

            private static string Progress(LocalSettings ls)
            {
                var sb = new StringBuilder();
                int done = ls.LoopsCompleted;
                sb.Append(ls.LoopActive
                    ? $"Descent {done + 1} of {LoopPlans.RunLoops}"
                    : done == 0 ? "The well awaits" : $"{done} of {LoopPlans.RunLoops} descents survived");

                List<string> beaten = ls.GuardianByLoop
                    .Where(kv => kv.Key <= done)
                    .OrderBy(kv => kv.Key)
                    .Select(kv => GuardianPool.Get(kv.Value.Id)?.Name ?? kv.Value.Id)
                    .ToList();
                if (beaten.Count > 0) sb.Append($"\nGuardians fallen: {string.Join(", ", beaten)}");

                if (ls.LoopActive && ls.Layout?.GuardianId != null && !ls.GuardianDefeated)
                    sb.Append($"\nThis descent ends at {GuardianPool.Get(ls.Layout.GuardianId)?.Name ?? ls.Layout.GuardianId}");

                var rescued = Hub.NpcRoster.All.Where(n => ls.Rescued.Contains(n.Id)).Select(n => n.Name).ToList();
                if (rescued.Count > 0) sb.Append($"\nFound and sent home: {string.Join(", ", rescued)}");
                if (ls.LettersNews != null && ls.TranslatedForLoop == ls.LoopsCompleted + 1) sb.Append($"\nCornifer's news: {ls.LettersNews}");
                if (ls.LoopReports.Count > 0) sb.Append($"\nGrades: {string.Join(", ", ls.LoopReports.Select(r => r.Grade))}");
                if (ls.LoopActive && ls.RescueByLoop.TryGetValue(done + 1, out RescueSpot lost) && !ls.Rescued.Contains(lost.Id))
                    sb.Append("\nSomeone is lost in this descent");

                int notches = Enumerable.Range(1, done).Count(GuardianRewards.GivesNotch);
                if (notches > 0) sb.Append($"\nNotches from guardians: {notches}");
                if (ls.ChallengeSide != null) sb.Append($"\nRunning the {ls.ChallengeSide.ToLower()} course");
                if (ls.Nightmares > 0) sb.Append($"\nNightmares: {ls.Nightmares}");
                return sb.ToString();
            }

            private static readonly Dictionary<string, Sprite> charmSprites = new Dictionary<string, Sprite>();

            private static Sprite CharmSprite(string item)
            {
                if (charmSprites.TryGetValue(item, out Sprite cached)) return cached;
                Sprite sprite = null;
                try { sprite = (Finder.GetItem(item)?.UIDef as MsgUIDef)?.sprite?.Value; }
                catch (System.Exception e) { DeityRunMod.Instance.LogWarn($"No icon for {item}: {e.Message}"); }
                charmSprites[item] = sprite;
                return sprite;
            }
        }
    }
}
