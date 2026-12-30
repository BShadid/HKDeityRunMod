using System.Linq;
using HutongGames.PlayMaker;
using Modding;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Excess's favors.
    ///
    /// Right (0.9.23): the further over the notch limit, the harder everything the Knight hits
    /// takes it. +ExcessDamagePerNotch (10%) for each notch over, so with one free notch and
    /// Kingsoul (5) worn last, 4 over is +40%. Counts the Knight's own hits (nail, nail arts,
    /// spells, Grubberfly's beams, Sharp Shadow) and what the Knight's charms send out: anything
    /// hitting from an object named "Knight …" (hatchlings, Spore Shroom's and Defender's Crest's
    /// clouds), weaverlings, Grimmchild's fireballs and the Dreamshield. An enemy's hit on
    /// another enemy never counts.
    ///
    /// Left (0.9.24; reworked 0.9.27): a second overcharm. The charm screen's state machine
    /// ("UI Charms" on Inventory/Charms, logged in 0.9.26) refuses a charm in its "Slot Open?"
    /// state when the notches filled are at or past the notches. With the favor, one action is
    /// put in that state just before its comparison: while the second overcharm is on offer,
    /// the screen's own copy of the notch count is set one past the notches filled, for that one
    /// check. Everything after it is the game's own: the charm goes in, "Check Points" sees the
    /// real notches overfilled and goes the overcharm way (instantly if the Knight has broken
    /// through before, by the cracks if not), and the purple notches and the OVERCHARMED label
    /// come from the game. (0.9.24-0.9.26 changed how the notch count and "overcharmed" read
    /// everywhere instead, which left the row and the label out of step.)
    /// </summary>
    internal static class ExcessFavors
    {
        private static int lastOver = -1;

        public static bool RightActive =>
            BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && BlessingRules.Current?.Id == "Excess"
            && (BorrowedLightMod.LS.RightFavor || BorrowedLightMod.GS.TestRightFavor);

        public static bool LeftActive =>
            BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && BlessingRules.Current?.Id == "Excess" && BlessingRules.LeftFavor;

        public static void Hook()
        {
            On.HealthManager.Hit += OnHit;
            // The charm screen lives with the game's cameras, made again after the main menu:
            // checked whenever the Knight sits at a bench, put in once per screen.
            ModHooks.SetPlayerBoolHook += (name, value) =>
            {
                if (name == nameof(PlayerData.atBench) && value) InstallOnCharmScreen();
                return value;
            };
        }

        /// <summary>Notches worn beyond the Knight's notches; 0 when not overcharmed.</summary>
        public static int NotchesOver
        {
            get
            {
                PlayerData pd = PlayerData.instance;
                if (pd == null) return 0;
                return Mathf.Max(0, pd.charmSlotsFilled - pd.charmSlots);
            }
        }

        // ---- The second overcharm ----

        /// <summary>
        /// Charms that went on with no notch free, counting along the order they were equipped in:
        /// the second overcharm, if it's been used. (The first overcharm went on with a notch free.)
        /// </summary>
        private static int PastTheLimit(PlayerData pd)
        {
            int filled = 0, past = 0;
            foreach (int charm in pd.equippedCharms)
            {
                if (filled >= pd.charmSlots) past++;
                filled += pd.GetInt($"charmCost_{charm}");
            }
            return past;
        }

        /// <summary>
        /// Overcharmed twice: one charm took the Knight over the limit with a notch free (the
        /// first overcharm), and another went on with none free (the second). A charm put on with
        /// none free when the notches were exactly full is only the first overcharm.
        /// </summary>
        public static bool DoubleOvercharmed
        {
            get
            {
                PlayerData pd = PlayerData.instance;
                if (pd == null || !LeftActive || pd.charmSlotsFilled <= pd.charmSlots) return false;
                int filled = 0, crossed = 0, past = 0;
                foreach (int charm in pd.equippedCharms)
                {
                    int after = filled + pd.GetInt($"charmCost_{charm}");
                    if (filled >= pd.charmSlots) past++;
                    else if (after > pd.charmSlots) crossed++;
                    filled = after;
                }
                return crossed + past >= 2;
            }
        }

        /// <summary>At a bench with every notch filled or overfilled, and the second overcharm not used yet.</summary>
        public static bool SecondOvercharmOffered
        {
            get
            {
                PlayerData pd = PlayerData.instance;
                if (pd == null || !LeftActive || !pd.atBench) return false;
                return pd.charmSlotsFilled >= pd.charmSlots && PastTheLimit(pd) == 0;
            }
        }

        private static void InstallOnCharmScreen()
        {
            if (BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight) return;   // 0.9.298: another save's charm screen is left alone
            try
            {
                Transform charms = GameCameras.instance?.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "Charms" && t.parent != null && t.parent.name == "Inventory");
                PlayMakerFSM ui = charms?.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "UI Charms");
                if (ui == null) { BorrowedLightMod.Instance.LogWarn("Excess: no charm screen (Inventory/Charms \"UI Charms\") to allow the second overcharm on"); return; }
                FsmState state = ui.FsmStates.FirstOrDefault(st => st.Name == "Slot Open?");
                if (state == null) { BorrowedLightMod.Instance.LogWarn("Excess: the charm screen has no \"Slot Open?\" state"); return; }
                if (charms.GetComponent<UnbearableLook>() == null) charms.gameObject.AddComponent<UnbearableLook>();
                if (state.Actions.OfType<AllowSecondOvercharm>().Any()) return;
                int compare = System.Array.FindIndex(state.Actions, a => a is HutongGames.PlayMaker.Actions.IntCompare);
                if (compare < 0) { BorrowedLightMod.Instance.LogWarn("Excess: \"Slot Open?\" has no comparison to come before"); return; }
                var actions = state.Actions.ToList();
                var mine = new AllowSecondOvercharm();
                actions.Insert(compare, mine);
                state.Actions = actions.ToArray();
                mine.Init(state);
                BorrowedLightMod.Instance.Log($"Excess: second overcharm check put in the charm screen's \"Slot Open?\" (before action {compare})");
            }
            catch (System.Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"Excess: couldn't reach the charm screen: {e.Message}");
            }
        }

        /// <summary>
        /// In "Slot Open?", after it has read the notches and the notches filled into its own
        /// variables and before it compares them: if the second overcharm is on offer, its notch
        /// count is one past the notches filled, so the charm isn't turned away.
        /// </summary>
        private sealed class AllowSecondOvercharm : FsmStateAction
        {
            public override void OnEnter()
            {
                try
                {
                    if (SecondOvercharmOffered)
                    {
                        PlayerData pd = PlayerData.instance;
                        FsmInt notches = Fsm.Variables.GetFsmInt("Notches");
                        if (notches != null)
                        {
                            notches.Value = pd.charmSlotsFilled + 1;
                            BorrowedLightMod.Instance.Log($"Excess: second overcharm: a charm may go on ({pd.charmSlotsFilled} of {pd.charmSlots} notches filled)");
                        }
                    }
                }
                catch (System.Exception e)
                {
                    BorrowedLightMod.Instance.LogWarn($"Excess: second overcharm check: {e.Message}");
                }
                Finish();
            }
        }

        /// <summary>
        /// The charm screen's look when overcharmed twice (0.9.28): the OVERCHARMED label reads
        /// ExcessDoubleName ("UNBEARABLE") and it, the purple notches past the limit and the purple
        /// streak behind the charms turn ExcessDoubleColor (hot crimson). Only the colour's hue is
        /// set, every frame the screen is open; how see-through each piece is stays the game's, so
        /// its fades still work. Back to the game's own text and colours once it's over.
        /// </summary>
        private sealed class UnbearableLook : MonoBehaviour
        {
            private Component label;
            private System.Reflection.PropertyInfo labelText, labelColor, labelWrap;
            private bool? gameWrap;
            private string gameText;
            private Color gameLabelColor;
            private readonly System.Collections.Generic.List<Component> pieces = new System.Collections.Generic.List<Component>();
            private readonly System.Collections.Generic.Dictionary<Component, Color> gameColors = new System.Collections.Generic.Dictionary<Component, Color>();
            private bool found, wasDouble, logged;
            private int lastFilled = -1;
            private float elevenStart = -1000f;
            private System.Reflection.PropertyInfo labelVisible;
            private int? gameVisible;

            private void Find()
            {
                found = true;
                Transform text = transform.Find("Equipped Charms/Text Overcharmed");
                if (text != null)
                {
                    label = text.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "TextMeshPro");
                    labelText = label?.GetType().GetProperty("text");
                    labelColor = label?.GetType().GetProperty("color");
                    labelWrap = label?.GetType().GetProperty("enableWordWrapping");
                    labelVisible = label?.GetType().GetProperty("maxVisibleCharacters");
                }
                foreach (string path in new[] { "Equipped Charms/Notches/Over Indicator", "Overcharm/OC Backboard" })
                {
                    Transform t = transform.Find(path);
                    if (t == null) continue;
                    foreach (SpriteRenderer r in t.GetComponentsInChildren<SpriteRenderer>(true)) pieces.Add(r);
                    foreach (tk2dSprite s in t.GetComponentsInChildren<tk2dSprite>(true)) pieces.Add(s);
                }
                string labelWas = label != null && labelColor != null ? ((Color)labelColor.GetValue(label, null)).ToString() : "none";
                string pieceWas = string.Join(", ", pieces.Take(3).Select(p => $"{p.name} {Get(p)}"));
                BorrowedLightMod.Instance.Log($"Excess: the second overcharm's look covers the label ({(label != null ? "found" : "not found")}, colour {labelWas}) and {pieces.Count} notch and streak pieces ({pieceWas}…)");
            }

            private static Color Get(Component c) => c is SpriteRenderer r ? r.color : c is tk2dSprite s ? s.color : Color.white;
            private static void Set(Component c, Color col)
            {
                if (c is SpriteRenderer r) r.color = col;
                else if (c is tk2dSprite s) s.color = col;
            }

            private void LateUpdate()
            {
                try
                {
                    bool isDouble = DoubleOvercharmed;
                    if (!isDouble && !wasDouble) return;
                    if (!found) Find();
                    Color hot = ColorUtility.TryParseHtmlString(BorrowedLightMod.GS.ExcessDoubleColor, out Color c) ? c : new Color(1f, 0.16f, 0.33f);

                    if (label != null && labelText != null && labelColor != null)
                    {
                        if (gameText == null)
                        {
                            gameText = labelText.GetValue(label, null) as string;
                            gameLabelColor = (Color)labelColor.GetValue(label, null);
                        }
                        // The Easter egg (0.9.30): overcharmed twice and up to eleven notches filled,
                        // the label quotes Spinal Tap for a few seconds before it settles.
                        int filled = PlayerData.instance.charmSlotsFilled;
                        if (isDouble && filled >= BorrowedLightMod.GS.ExcessElevenAt && lastFilled < BorrowedLightMod.GS.ExcessElevenAt)
                        {
                            elevenStart = Time.unscaledTime;
                            BorrowedLightMod.Instance.Log($"Excess: {filled} notches filled: {BorrowedLightMod.GS.ExcessElevenText}");
                        }
                        lastFilled = filled;
                        // 0.9.32: it rolls out left to right over ExcessElevenReveal seconds, then holds.
                        float since = Time.unscaledTime - elevenStart;
                        float reveal = Mathf.Max(0.01f, BorrowedLightMod.GS.ExcessElevenReveal);
                        bool eleven = isDouble && since < reveal + BorrowedLightMod.GS.ExcessElevenHold;
                        string quote = BorrowedLightMod.GS.ExcessElevenText ?? "";
                        int shownChars = eleven ? Mathf.Clamp(Mathf.CeilToInt(quote.Length * since / reveal), 0, quote.Length) : quote.Length;
                        bool byVisible = labelVisible != null && labelVisible.PropertyType == typeof(int);
                        if (byVisible)
                        {
                            if (gameVisible == null) gameVisible = (int)labelVisible.GetValue(label, null);
                            labelVisible.SetValue(label, eleven ? shownChars : gameVisible.Value, null);
                        }
                        string elevenText = byVisible ? quote : quote.Substring(0, shownChars);
                        Color now = (Color)labelColor.GetValue(label, null);
                        labelText.SetValue(label, eleven ? elevenText : isDouble ? BorrowedLightMod.GS.ExcessDoubleName : gameText, null);
                        // The quote is far longer than OVERCHARMED: kept on one line while it shows (0.9.31).
                        if (labelWrap != null && labelWrap.PropertyType == typeof(bool))
                        {
                            if (gameWrap == null) gameWrap = (bool)labelWrap.GetValue(label, null);
                            labelWrap.SetValue(label, eleven ? false : gameWrap.Value, null);
                        }
                        Color to = isDouble ? hot : gameLabelColor;
                        labelColor.SetValue(label, new Color(to.r, to.g, to.b, now.a), null);
                    }
                    foreach (Component p in pieces)
                    {
                        if (p == null) continue;
                        Color now = Get(p);
                        if (!gameColors.ContainsKey(p)) gameColors[p] = now;
                        Color to = isDouble ? hot : gameColors[p];
                        Set(p, new Color(to.r, to.g, to.b, now.a));
                    }
                    if (isDouble != wasDouble && (isDouble || logged))
                    {
                        logged = true;
                        BorrowedLightMod.Instance.Log(isDouble ? $"Excess: overcharmed twice: {BorrowedLightMod.GS.ExcessDoubleName}" : "Excess: no longer overcharmed twice");
                    }
                    wasDouble = isDouble;
                }
                catch (System.Exception e)
                {
                    BorrowedLightMod.Instance.LogWarn($"Excess: the second overcharm's look: {e.Message}");
                    enabled = false;
                }
            }
        }

        internal static class UnbearableColors
        {
            public static Color Hot => ColorUtility.TryParseHtmlString(BorrowedLightMod.GS.ExcessDoubleColor, out Color c) ? c : new Color(1f, 0.16f, 0.33f);
            public static Color Get(Component c) => c is SpriteRenderer r ? r.color : c is tk2dSprite s ? s.color : Color.white;
            public static void Set(Component c, Color col)
            {
                if (c is SpriteRenderer r) r.color = col;
                else if (c is tk2dSprite s) s.color = col;
            }
        }

        // ---- The right favor: damage for every notch over ----

        /// <summary>The bonus as a fraction (0.3 = +30%).</summary>
        public static float Bonus
        {
            get
            {
                float bonus = NotchesOver * Mathf.Max(0f, BorrowedLightMod.GS.ExcessDamagePerNotch);
                float max = BorrowedLightMod.GS.ExcessDamageMax;
                return max > 0f ? Mathf.Min(bonus, max) : bonus;
            }
        }

        private static void OnHit(On.HealthManager.orig_Hit orig, HealthManager self, HitInstance hit)
        {
            try
            {
                if (RightActive && hit.DamageDealt > 0 && FromKnight(hit))
                {
                    int over = NotchesOver;
                    if (over != lastOver)
                    {
                        lastOver = over;
                        BorrowedLightMod.Instance.Log(over > 0
                            ? $"Excess: {over} notch{(over == 1 ? "" : "es")} over the limit, +{Bonus * 100f:0}% damage"
                            : "Excess: not overcharmed, no extra damage");
                    }
                    float bonus = Bonus;
                    if (bonus > 0f) hit.DamageDealt = Mathf.CeilToInt(hit.DamageDealt * (1f + bonus) - 0.0001f);
                }
            }
            catch (System.Exception e)
            {
                BorrowedLightMod.Instance.LogError($"Excess: {e.Message}");
            }
            orig(self, hit);
        }

        private static bool FromKnight(HitInstance hit)
        {
            switch (hit.AttackType)
            {
                case AttackTypes.Nail:
                case AttackTypes.Spell:
                case AttackTypes.NailBeam:
                case AttackTypes.SharpShadow:
                    return true;
            }
            GameObject source = hit.Source;
            if (source == null) return false;
            if (source.GetComponentInParent<HealthManager>() != null) return false;   // an enemy's own
            HeroController hero = HeroController.instance;
            if (hero != null && source.transform.IsChildOf(hero.transform)) return true;
            string name = source.name;
            return name.StartsWith("Knight ") || name.Contains("Weaverling") || name.Contains("Grimmball")
                || name.Contains("Grimmchild") || name.Contains("Orbit Shield") || name.Contains("Dream Shield");
        }
    }
}
