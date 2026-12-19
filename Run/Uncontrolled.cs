using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using InControl;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Run
{
    /// <summary>
    /// Uncontrolled (0.9.233), a tithe on the Tithes menu: each descent from Dirtmouth, two random
    /// actions trade buttons, on top of every swap before (a lucky pair can undo one). Dirtmouth is
    /// safe, and so is the pause menu: controls are the player's own there.
    ///
    /// How: the swap trades InControl bindings at runtime, on InputHandler's HeroActions, for the
    /// keyboard and the controller together. The player's settings are never written: the game
    /// writes bindings to its settings only as its keyboard or controller menu closes (UIManager's
    /// HideCurrentMenu), and every way it writes or rebuilds them is wrapped so the player's own
    /// layout is put back first. A crash or a quit can't leave the scramble behind, since it only
    /// ever lived in memory. The run's swaps are in LS.UncontrolledSwaps.
    /// </summary>
    internal static class Uncontrolled
    {
        /// <summary>The actions that swap: the eight a controller can rebind.</summary>
        public static readonly string[] Pool = { "jump", "attack", "dash", "cast", "superDash", "dreamNail", "quickMap", "quickCast" };
        public static readonly string[] Names = { "Jump", "Attack", "Dash", "Focus / Cast", "Super Dash", "Dream Nail", "Quick Map", "Quick Cast" };

        private static HeroActions snapshotOf;                // the action set our snapshot came from
        private static List<BindingSource>[] own;             // each pool action's own bindings, as the game set them
        private static string appliedLayout;                  // the layout now live, or null: the player's own

        public static bool Applied => appliedLayout != null;

        private static void Log(string m) => BorrowedLightMod.Instance.Log("Uncontrolled: " + m);

        public static void Hook()
        {
            // Everything that writes the bindings to the settings, or rebuilds them from the
            // settings, sees the player's own layout first. The watcher swaps back in afterwards.
            On.InputHandler.SendKeyBindingsToGameSettings += (orig, self) => { Restore("the game is saving key bindings"); orig(self); };
            On.InputHandler.SendButtonBindingsToGameSettings += (orig, self) => { Restore("the game is saving button bindings"); orig(self); };
            On.InputHandler.MapControllerButtons += (orig, self, type) => { Restore("the game is remapping the controller"); orig(self, type); };
            On.InputHandler.MapKeyboardLayoutFromGameSettings += (orig, self) => { Restore("the game is remapping the keyboard"); orig(self); };
            On.InputHandler.MapDefaultKeyboardLayout += (orig, self) => { Restore("the game is resetting the keyboard"); orig(self); };
            On.InputHandler.ResetDefaultKeyBindings += (orig, self) => { Restore("the game is resetting key bindings"); orig(self); };
            On.InputHandler.ResetDefaultControllerButtonBindings += (orig, self) => { Restore("the game is resetting button bindings"); orig(self); };
            On.InputHandler.ResetAllControllerButtonBindings += (orig, self) => { Restore("the game is resetting all button bindings"); orig(self); };
            On.InputHandler.DestroyCurrentActionSet += (orig, self) => { Restore("the game is rebuilding its actions"); orig(self); };

            var go = new GameObject("BorrowedLight Uncontrolled");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<Watcher>();
            go.AddComponent<PauseReminder>();
        }

        // ---- The run's layout ----

        /// <summary>The swaps in force now, in order: those of this descent and the ones before.</summary>
        private static IEnumerable<UncontrolledSwap> SwapsNow()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls?.UncontrolledSwaps == null) return Enumerable.Empty<UncontrolledSwap>();
            int loop = ls.LoopsCompleted + 1;
            return ls.UncontrolledSwaps.Where(s => s.Loop <= loop);
        }

        /// <summary>
        /// The layout now: holds[i] is the action whose own button action i is on (i itself when
        /// it hasn't moved).
        /// </summary>
        public static int[] Layout()
        {
            // Cached by save, swap count and loop: the watcher asks every frame.
            LocalSettings ls = BorrowedLightMod.LS;
            int count = ls?.UncontrolledSwaps?.Count ?? 0, loop = ls != null ? ls.LoopsCompleted + 1 : 0;
            if (cachedLayout != null && cachedFor == ls && cachedCount == count && cachedLoop == loop) return cachedLayout;
            cachedFor = ls; cachedCount = count; cachedLoop = loop;
            return cachedLayout = BuildLayout();
        }

        private static LocalSettings cachedFor;
        private static int cachedCount = -1, cachedLoop = -1;
        private static int[] cachedLayout;

        private static int[] BuildLayout()
        {
            int[] holds = Enumerable.Range(0, Pool.Length).ToArray();
            foreach (UncontrolledSwap s in SwapsNow())
            {
                if (s.A < 0 || s.B < 0 || s.A >= Pool.Length || s.B >= Pool.Length) continue;
                (holds[s.A], holds[s.B]) = (holds[s.B], holds[s.A]);
            }
            return holds;
        }

        private static string Key(int[] holds) => string.Join(",", holds);

        /// <summary>"Jump on Dream Nail's, Dream Nail on Jump's", for the log.</summary>
        public static string Describe(int[] holds)
        {
            var moved = Enumerable.Range(0, holds.Length).Where(i => holds[i] != i).Select(i => $"{Names[i]} on {Names[holds[i]]}'s").ToList();
            return moved.Count == 0 ? "every action on its own button" : string.Join(", ", moved);
        }

        /// <summary>Should the scramble be live now: the tithe in force, in a descent, out of Dirtmouth, playing, not paused.</summary>
        private static bool Wanted()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            GameManager gm = GameManager.instance;
            // 0.9.242: a pocket bench visit to Dirtmouth keeps the descent's scramble (no swapping back and forth mid-descent).
            bool visit = Blessings.PocketBench.Visiting || Blessings.PocketBench.Travelling;
            if (ls == null || !ls.IsBorrowedLight || !(ls.LoopActive || visit) || gm == null || HeroController.instance == null) return false;
            if (!Tithes.IsOn(Tithes.Uncontrolled)) return false;
            if (gm.isPaused) return false;
            string scene = gm.sceneName;
            if (string.IsNullOrEmpty(scene) || (scene == LoopChain.HubScene && !visit) || scene.StartsWith("Menu_") || scene == "Quit_To_Menu") return false;
            if (!gm.IsGameplayScene()) return false;
            return true;
        }

        // ---- Swapping ----

        private static PlayerAction Action(HeroActions set, int i)
        {
            switch (Pool[i])
            {
                case "jump": return set.jump;
                case "attack": return set.attack;
                case "dash": return set.dash;
                case "cast": return set.cast;
                case "superDash": return set.superDash;
                case "dreamNail": return set.dreamNail;
                case "quickMap": return set.quickMap;
                case "quickCast": return set.quickCast;
                default: return null;
            }
        }

        /// <summary>Which pool action this is, or -1.</summary>
        public static int PoolIndex(PlayerAction a)
        {
            HeroActions set = Set();
            if (set == null || a == null) return -1;
            for (int i = 0; i < Pool.Length; i++) if (Action(set, i) == a) return i;
            return -1;
        }

        /// <summary>The action's name as the game's Controls menu writes it.</summary>
        public static string GameName(int i)
        {
            try
            {
                HeroActions set = Set();
                string name = set != null && InputHandler.Instance != null
                    ? Language.Language.Get(InputHandler.Instance.ActionButtonLocalizedKey(Action(set, i)), "MainMenu") : null;
                if (!string.IsNullOrEmpty(name) && !name.StartsWith("#")) return name;
            }
            catch (Exception) { }
            return Names[i];
        }

        private static HeroActions Set() => InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;

        /// <summary>Puts the layout live: each pool action gets the bindings of the action it holds.</summary>
        private static void Apply(int[] holds)
        {
            HeroActions set = Set();
            if (set == null) return;
            if (snapshotOf != set) { snapshotOf = null; own = null; appliedLayout = null; }   // a new action set: built from the settings
            if (appliedLayout == null)
            {
                own = new List<BindingSource>[Pool.Length];
                for (int i = 0; i < Pool.Length; i++) own[i] = Action(set, i).UnfilteredBindings.ToList();
                snapshotOf = set;
            }
            Rebind(set, holds);
            appliedLayout = Key(holds);
        }

        private static void Rebind(HeroActions set, int[] holds)
        {
            for (int i = 0; i < Pool.Length; i++) Action(set, i).ClearBindings();
            for (int i = 0; i < Pool.Length; i++)
                foreach (BindingSource b in own[holds[i]])
                    Action(set, i).AddBinding(b);
        }

        /// <summary>The player's own layout back, if it was scrambled.</summary>
        public static void Restore(string why)
        {
            if (appliedLayout == null) return;
            HeroActions set = Set();
            if (set != null && set == snapshotOf && own != null)
                Rebind(set, Enumerable.Range(0, Pool.Length).ToArray());
            appliedLayout = null;
            if (why != null) Log($"own controls back ({why})");
        }

        /// <summary>Keeps the live bindings matching Wanted() and the run's layout.</summary>
        private sealed class Watcher : MonoBehaviour
        {
            private string lastWhy, key;
            private int[] keyOf;

            private void Update()
            {
                try
                {
                    HeroActions set = Set();
                    if (appliedLayout != null && set != snapshotOf)
                    {
                        // The game made a new action set from the settings: nothing of ours is in it.
                        appliedLayout = null; own = null; snapshotOf = null;
                        Log("the game rebuilt its actions; the scramble goes back on");
                    }
                    if (!Wanted())
                    {
                        if (appliedLayout != null) Restore(WhyNot());
                        return;
                    }
                    int[] holds = Layout();
                    if (holds != keyOf) { keyOf = holds; key = Key(holds); }
                    if (appliedLayout == key) return;
                    bool fresh = appliedLayout == null;
                    Apply(holds);
                    if (fresh || lastWhy != key) Log($"scrambled controls on: {Describe(holds)}");
                    lastWhy = key;
                }
                catch (Exception e)
                {
                    BorrowedLightMod.Instance.LogError($"Uncontrolled: {e}");
                    try { Restore("an error"); } catch (Exception) { }
                    enabled = false;   // one error, not one a frame; the player keeps their own controls
                }
            }

            private static string WhyNot()
            {
                GameManager gm = GameManager.instance;
                LocalSettings ls = BorrowedLightMod.LS;
                if (gm == null || ls == null) return "back to the menu";
                if (gm.isPaused) return "paused";
                if (gm.sceneName == LoopChain.HubScene && !ls.PocketVisit) return "Dirtmouth";
                if (!ls.LoopActive && !ls.PocketVisit) return "the descent is over";
                if (!Tithes.IsOn(Tithes.Uncontrolled)) return "the tithe isn't in force";
                return "not in play";
            }
        }

        // ---- Each descent ----

        /// <summary>A descent begins with the tithe in force: this descent's swap (a replay keeps its own), and its card.</summary>
        public static void OnLoopStart(int loop) => Swap(loop, 0f, false);

        /// <summary>The tablet was taken up: this descent's swap now, its card after the trial's.</summary>
        public static void OnTrial(int loop, float delay) => Swap(loop, delay, true);

        /// <summary>Dev mode: one more swap in this descent, now.</summary>
        public static void DevSwap()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !ls.IsBorrowedLight || GameManager.instance == null) return;
            ls.UncontrolledSwaps ??= new List<UncontrolledSwap>();
            int loop = ls.LoopsCompleted + 1;
            UncontrolledSwap s = Draw(loop, ls.UncontrolledSwaps.Count(x => x.Loop == loop));
            ls.UncontrolledSwaps.Add(s);
            Log($"dev: another swap in loop {loop}: {Names[s.A]} and {Names[s.B]}; now {Describe(Layout())}" + (Tithes.IsOn(Tithes.Uncontrolled) ? "" : " (the tithe isn't in force: no change till it is)"));
            GameManager.instance.StartCoroutine(SwapCard.Play(s, 0f, false, false));
        }

        private static void Swap(int loop, float delay, bool trial)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null) return;
            ls.UncontrolledSwaps ??= new List<UncontrolledSwap>();
            UncontrolledSwap s = ls.UncontrolledSwaps.FirstOrDefault(x => x.Loop == loop);
            bool replay = s != null;
            if (s == null)
            {
                s = Draw(loop, 0);
                ls.UncontrolledSwaps.Add(s);
            }
            Log($"loop {loop}{(trial ? " (trial)" : "")}: {Names[s.A]} and {Names[s.B]} trade buttons{(replay ? " (replayed: the same pair)" : "")}; " +
                $"the layout is now {Describe(Layout())}");
            // 0.9.240: the game's big first-visit title shows if the save has never been in the
            // Crossroads; read the flag now, before the room's title sets it.
            bool bigTitle = PlayerData.instance != null && !PlayerData.instance.visitedCrossroads;
            GameManager.instance.StartCoroutine(SwapCard.Play(s, delay, trial, replay, bigTitle));
        }

        /// <summary>Two different actions, at random from the run's seed and the loop.</summary>
        private static UncontrolledSwap Draw(int loop, int extra)
        {
            int seed = unchecked(BorrowedLightMod.LS.RunSeed * 31 + loop * 7919 + extra * 104729 + 0x55AC);
            var rng = new System.Random(seed);
            int a = rng.Next(Pool.Length);
            int b = rng.Next(Pool.Length - 1);
            if (b >= a) b++;
            if (a > b) (a, b) = (b, a);
            return new UncontrolledSwap { Loop = loop, A = a, B = b };
        }

        // ---- Button pictures ----

        /// <summary>
        /// The game's own icon for the button action i is on in this layout, for the device in use
        /// (UIButtonSkins, as the game's prompts and controls menu draw them).
        /// </summary>
        public static ButtonSkin SkinFor(int i, int[] holds)
        {
            HeroActions set = Set();
            UIButtonSkins skins = UIManager.instance != null ? UIManager.instance.uiButtonSkins : null;
            if (set == null || skins == null) return null;
            // While scrambled, action i is on its button; otherwise its button is still on the action it holds.
            PlayerAction a = Applied && appliedLayout == Key(holds) ? Action(set, i) : Action(set, holds[i]);
            try { return skins.GetButtonSkinFor(a); }
            catch (Exception) { return null; }
        }

        private static bool loggedSkins;

        /// <summary>A button icon: the skin's picture, with its key's letter for a keyboard key.</summary>
        public static RectTransform Icon(Transform parent, string name, ButtonSkin skin, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            SetIcon(rt, skin, height);
            return rt;
        }

        public static void SetIcon(RectTransform rt, ButtonSkin skin, float height)
        {
            Image img = rt.GetComponent<Image>();
            Sprite sprite = skin?.sprite;
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = sprite != null ? Color.white : new Color(1f, 1f, 1f, 0f);
            float aspect = sprite != null && sprite.rect.height > 0 ? sprite.rect.width / sprite.rect.height : 1f;
            rt.sizeDelta = new Vector2(height * aspect, height);
            Text label = rt.GetComponentInChildren<Text>(true);
            if (label == null)
            {
                label = Hud.Label(rt, "Key", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, 30, TextAnchor.MiddleCenter);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            string symbol = skin?.symbol ?? "";
            bool keyboard = skin != null && skin.skinType != GlobalEnums.ButtonSkinType.CONTROLLER;
            label.text = keyboard ? symbol : "";
            label.fontSize = Mathf.RoundToInt(height * (skin != null && skin.skinType == GlobalEnums.ButtonSkinType.WIDE ? 0.34f : 0.5f));
            label.rectTransform.sizeDelta = rt.sizeDelta;
            if (!loggedSkins && skin != null)
            {
                loggedSkins = true;
                Log($"a button icon: sprite \"{sprite?.name}\" ({sprite?.rect.width}x{sprite?.rect.height}), type {skin.skinType}, symbol \"{symbol}\"");
            }
        }
    }

    /// <summary>
    /// The swap shown as a descent begins: the two actions' names, and their buttons trading places
    /// beneath them, then held, then gone. Waits for the Knight to land and for any card on screen
    /// (Brittle's, a trial's) to finish.
    /// </summary>
    internal sealed class SwapCard : MonoBehaviour
    {
        private static SwapCard instance;
        private CanvasGroup group;
        private Text super, nameA, nameB, sub;
        private RectTransform iconA, iconB;
        private float shownAt = -100f;
        private const float In = 0.8f, Wait = 0.6f, Move = 1.1f, Hold = 3.2f, Out = 1.2f;
        private const float Spread = 230f, IconHeight = 84f, IconY = -30f;
        private int a, b;

        public static IEnumerator Play(UncontrolledSwap s, float delay, bool trial, bool replay, bool bigTitle = false)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            yield return new WaitForSeconds(1f);
            float waited = 0f;
            while (waited < 8f)
            {
                HeroController h = HeroController.instance;
                if (h != null && h.cState.onGround && !h.cState.transitioning && h.acceptingInput) break;
                waited += Time.deltaTime;
                yield return null;
            }
            float landedAt = Time.time;   // game time: the title's machine waits in game time, so a pause holds both
            yield return new WaitForSeconds(0.4f);
            if (bigTitle)
            {
                // 0.9.240, timed from the user's video: "Descent 1 of 12" fades in ~2.5 s after the
                // landing, peaks ~7 s after, and is gone ~9 s after. The card comes 9.5 s after.
                // (0.9.235's watch on the title's "Large Title Folder" never saw it.)
                BorrowedLightMod.Instance.Log($"Uncontrolled: the save's first Crossroads visit: the swap card waits {BigTitleWait} s after the landing for the big area title");
                while (Time.time - landedAt < BigTitleWait) yield return null;
            }
            float cap = 0f;
            while ((FinaleCard.Showing || BigAreaTitleShowing()) && cap < 15f) { cap += Time.unscaledDeltaTime; yield return null; }
            // The scramble is live by now (the watcher puts it on as soon as the descent is in play).
            float settle = 0f;
            while (!Uncontrolled.Applied && settle < 3f) { settle += Time.unscaledDeltaTime; yield return null; }
            string subLine = trial ? "Until this descent ends." : replay ? "As before. Dirtmouth is safe." : "Two more each descent. Dirtmouth is safe.";
            Show(s.A, s.B, subLine);
        }

        /// <summary>Seconds from the landing to the swap card when the big area title shows (it's gone by ~9 s).</summary>
        private const float BigTitleWait = 9.5f;

        private static GameObject largeTitle;

        /// <summary>
        /// The game's big area title is on screen: AreaTitle's "Large Title Folder" is switched on
        /// only from "Set Text Large" until its machine's "Done" (resources.assets, "Area Title Control").
        /// </summary>
        public static bool BigAreaTitleShowing()
        {
            try
            {
                if (largeTitle == null)
                {
                    var f = typeof(AreaTitle).GetField("instance", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    Component at = f?.GetValue(null) as Component;
                    GameObject root = at != null ? at.gameObject : null;
                    if (root == null) return false;
                    largeTitle = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Large Title Folder")?.gameObject;
                    if (largeTitle == null) return false;
                }
                return largeTitle.activeInHierarchy;
            }
            catch (Exception) { return false; }
        }

        private static void Show(int a, int b, string subLine)
        {
            if (instance == null)
            {
                GameObject go = Hud.Canvas("BorrowedLight Uncontrolled Card", 71, out CanvasGroup group);
                instance = go.AddComponent<SwapCard>();
                instance.group = group;
                var at = new Vector2(0.5f, 0.62f);
                var mid = new Vector2(0.5f, 0.5f);
                instance.super = Hud.Label(go.transform, "Super", at, mid, new Vector2(0f, 120f), 30, TextAnchor.MiddleCenter);
                instance.super.color = new Color(0.82f, 0.82f, 0.88f, 1f);
                instance.nameA = Hud.Label(go.transform, "Name A", at, mid, new Vector2(-Spread, 50f), 36, TextAnchor.MiddleCenter);
                instance.nameB = Hud.Label(go.transform, "Name B", at, mid, new Vector2(Spread, 50f), 36, TextAnchor.MiddleCenter);
                instance.sub = Hud.Label(go.transform, "Sub", at, mid, new Vector2(0f, -110f), 26, TextAnchor.MiddleCenter);
                instance.sub.color = instance.super.color;
                instance.sub.rectTransform.sizeDelta = new Vector2(1000f, 26f * 1.6f);
                var holder = new GameObject("Icons", typeof(RectTransform));
                holder.transform.SetParent(go.transform, false);
                var hr = holder.GetComponent<RectTransform>();
                hr.anchorMin = hr.anchorMax = at;
                hr.sizeDelta = Vector2.zero;
                instance.iconA = Uncontrolled.Icon(holder.transform, "Icon A", null, IconHeight);
                instance.iconB = Uncontrolled.Icon(holder.transform, "Icon B", null, IconHeight);
            }
            int[] holds = Uncontrolled.Layout();
            instance.a = a;
            instance.b = b;
            instance.super.text = "UNCONTROLLED";
            instance.nameA.text = Uncontrolled.Names[a];
            instance.nameB.text = Uncontrolled.Names[b];
            instance.sub.text = subLine;
            // The buttons as they were: A on what B has now, B on what A has now. They trade places.
            Uncontrolled.SetIcon(instance.iconA, Uncontrolled.SkinFor(b, holds), IconHeight);
            Uncontrolled.SetIcon(instance.iconB, Uncontrolled.SkinFor(a, holds), IconHeight);
            instance.shownAt = Time.unscaledTime;
            instance.clicked = false;
            instance.Place(0f);
        }

        private bool clicked;
        private static AudioClip click;
        private static bool clickLogged;

        private static void Click()
        {
            string want = BorrowedLightMod.GS.UncontrolledSwapSound;
            if (string.IsNullOrEmpty(want)) return;
            if (click == null || click.name != want)
                click = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == want);
            if (!clickLogged) { clickLogged = true; BorrowedLightMod.Instance.Log($"Uncontrolled: the swap's sound {(click != null ? click.name : $"\"{want}\" isn't loaded; none")}"); }
            if (click != null) Sfx.Play(click, Mathf.Clamp01(BorrowedLightMod.GS.UncontrolledSwapVolume));
        }

        /// <summary>The icons' places: t 0 as they were, 1 traded. The first arcs over, the second under.</summary>
        private void Place(float t)
        {
            float e = t * t * (3f - 2f * t);
            float x = Mathf.Lerp(-Spread, Spread, e);
            float lift = Mathf.Sin(e * Mathf.PI) * 55f;
            iconA.anchoredPosition = new Vector2(x, IconY + lift);
            iconB.anchoredPosition = new Vector2(-x, IconY - lift);
            float pop = 1f + Mathf.Sin(e * Mathf.PI) * 0.15f;
            iconA.localScale = iconB.localScale = new Vector3(pop, pop, 1f);
        }

        private void Update()
        {
            float t = Time.unscaledTime - shownAt;
            float total = In + Wait + Move + Hold + Out;
            float alpha = t < In ? t / In : t < total - Out ? 1f : 1f - (t - (total - Out)) / Out;
            group.alpha = Mathf.Clamp01(alpha) * (Hud.Playing() ? 1f : 0f);
            float k = Mathf.Clamp01((t - In - Wait) / Move);
            Place(k);
            // 0.9.249 (the user's pick): once the buttons have reached each other's places, the swap's
            // done: ui_button_confirm.
            if (k >= 1f && !clicked) { clicked = true; Click(); }
        }
    }


    /// <summary>
    /// On the pause menu, in a descent with the tithe in force (0.9.234: the bottom left, clear of
    /// the mod list): the whole layout as play will resume it.
    /// - On a controller: the game's own diagram for the pad in use (`ControllerDetect`'s image for
    ///   InputHandler.activeGamepadType, as the Controller menu shows it), with every line's label
    ///   where the game puts it; actions that moved are gold.
    /// - On the keyboard (or if no diagram is found): all eight actions with their keys, moved ones gold.
    /// Paused, the controls are the player's own, so the game's lookups give each button's own
    /// action, and the layout says which action is on it in play.
    /// </summary>
    internal sealed class PauseReminder : MonoBehaviour
    {
        private static readonly Color Moved = new Color(0.91f, 0.78f, 0.38f, 1f);
        private static readonly Color Still = new Color(0.82f, 0.82f, 0.88f, 1f);
        private const float Left = 50f, Bottom = 50f, BoxW = 760f, BoxH = 380f, TextSize = 22;

        private GameObject root, panel;
        private CanvasGroup group;
        private string shownKey;
        private bool loggedDiagram;

        private bool Wanted()
        {
            GameManager gm = GameManager.instance;
            UIManager ui = UIManager.instance;
            LocalSettings ls = BorrowedLightMod.LS;
            if (gm == null || ui == null || ls == null || !ls.IsBorrowedLight || !(ls.LoopActive || ls.PocketVisit)) return false;
            if (!gm.isPaused || ui.menuState != GlobalEnums.MainMenuState.PAUSE_MENU) return false;
            if (gm.sceneName == LoopChain.HubScene && !ls.PocketVisit) return false;
            return Tithes.IsOn(Tithes.Uncontrolled);
        }

        private void Update()
        {
            bool want;
            try { want = Wanted() && !Uncontrolled.Applied; }   // the watcher puts the player's own back first
            catch (Exception) { want = false; }
            if (!want)
            {
                if (group != null) group.alpha = 0f;
                shownKey = null;
                return;
            }
            if (root == null) root = Hud.Canvas("BorrowedLight Uncontrolled Reminder", 72, out group);
            InputHandler ih = InputHandler.Instance;
            int[] holds = Uncontrolled.Layout();
            bool pad = ih != null && (ih.lastActiveController == BindingSourceType.DeviceBindingSource
                || ih.lastActiveController == BindingSourceType.UnknownDeviceBindingSource);
            string key = string.Join(",", holds) + "|" + (pad ? ih.activeGamepadType.ToString() : "keys");
            if (key != shownKey)
            {
                shownKey = key;
                if (panel != null) Destroy(panel);
                panel = new GameObject("Panel", typeof(RectTransform));
                panel.transform.SetParent(root.transform, false);
                var pr = panel.GetComponent<RectTransform>();
                pr.anchorMin = pr.anchorMax = pr.pivot = Vector2.zero;
                pr.anchoredPosition = new Vector2(Left, Bottom);
                pr.sizeDelta = new Vector2(BoxW, BoxH);
                bool drawn = false;
                if (pad)
                {
                    try { drawn = Diagram(pr, ih, holds); }
                    catch (Exception e) { BorrowedLightMod.Instance.LogError($"Uncontrolled: the controller diagram: {e.Message}"); }
                }
                if (!drawn) List(pr, holds);
                BorrowedLightMod.Instance.Log($"Uncontrolled: the pause panel: {(drawn ? "the controller diagram" : "the key list")} (input {ih?.lastActiveController}, pad {ih?.activeGamepadType})");
            }
            group.alpha = 1f;
        }

        private static Text Title(RectTransform pr, float y)
        {
            Text t = Hud.Label(pr, "Title", Vector2.zero, Vector2.zero, new Vector2(0f, y), 28, TextAnchor.LowerLeft);
            t.text = "UNCONTROLLED";
            t.color = Still;
            return t;
        }

        /// <summary>The game's controller diagram, drawn as its Controller menu draws it. False if it can't be found.</summary>
        private bool Diagram(RectTransform pr, InputHandler ih, int[] holds)
        {
            // 0.9.236: there's more than one ControllerDetect (0.9.235 took one with no picture of
            // its own); the Controller menu's is the one with both its picture and its pads.
            var all = UIManager.instance.GetComponentsInChildren<ControllerDetect>(true)
                .Concat(Resources.FindObjectsOfTypeAll<ControllerDetect>())
                .Where(c => c != null).Distinct().ToList();
            if (!loggedCandidates)
            {
                loggedCandidates = true;
                BorrowedLightMod.Instance.Log($"Uncontrolled: {all.Count} ControllerDetect(s): " + string.Join("; ", all.Select(c =>
                    $"{Path(c.transform)} (scene \"{c.gameObject.scene.name}\", picture {(CdImage(c) != null ? CdImage(c).name : "none")}, pads {c.controllerImages?.Length ?? 0})")));
            }
            ControllerDetect cd = all.FirstOrDefault(c => CdImage(c) != null && c.controllerImages != null && c.controllerImages.Length > 0);
            if (cd == null) return Fail(all.Count == 0 ? "no ControllerDetect (the Controller menu's script) found" : "no ControllerDetect has both a picture and pads");
            GlobalEnums.GamepadType type = ih.activeGamepadType;
            if (type == GlobalEnums.GamepadType.PS3_WIN) type = GlobalEnums.GamepadType.PS4;   // as the game does
            if (!loggedTable)
            {
                loggedTable = true;
                BorrowedLightMod.Instance.Log($"Uncontrolled: the Controller menu ({cd.name}, under {cd.transform.parent?.name}) has {cd.controllerImages.Length} pads: " +
                    string.Join("; ", cd.controllerImages.Where(c => c != null).Select(c =>
                        $"{c.name} {c.gamepadType} sprite \"{c.sprite?.name}\" labels {(c.buttonPositions != null ? $"{c.buttonPositions.name} ({c.buttonPositions.GetComponentsInChildren<ControllerButtonLabel>(true).Length})" : "none")} scale {c.displayScale} y {c.offsetY}")) +
                    $"; the pad in use: {ih.activeGamepadType}, its input {ih.lastActiveController}");
            }
            ControllerImage ci = cd.controllerImages.FirstOrDefault(c => c != null && c.gamepadType == type)
                ?? cd.controllerImages.FirstOrDefault(c => c != null && c.gamepadType == GlobalEnums.GamepadType.XBOX_360)
                ?? cd.controllerImages.FirstOrDefault(c => c != null);
            if (ci == null || ci.sprite == null) return Fail($"no picture for {type}");
            // A pad with no labels of its own borrows another's: the lines on the pictures meet the same places.
            ControllerButtonPositions positions = ci.buttonPositions
                ?? cd.controllerImages.FirstOrDefault(c => c?.buttonPositions != null && c.gamepadType == GlobalEnums.GamepadType.XBOX_360)?.buttonPositions
                ?? cd.controllerImages.FirstOrDefault(c => c?.buttonPositions != null)?.buttonPositions;
            if (positions == null) return Fail($"no button labels for {ci.name} or any other pad");

            // Lay the menu out for this pad, as its own ShowController does (the menu is hidden, so
            // nothing on screen changes), then measure it.
            // Laid out as ShowController would for this pad, measured, then everything put back
            // (0.9.236): the menu's own Awake may not have run yet, and reads its place from here.
            Image menuImage = CdImage(cd);
            RectTransform img = menuImage.rectTransform;
            float profileY = ProfileY(cd);
            Sprite oldSprite = menuImage.sprite;
            Vector3 oldScale = img.localScale;
            Vector2 oldPos = img.anchoredPosition;
            var oldActive = cd.controllerImages.Where(c => c?.buttonPositions != null).Select(c => c.buttonPositions.gameObject).Distinct()
                .ToDictionary(g => g, g => g.activeSelf);
            Rect imgRect;
            List<(ControllerButtonLabel Label, Rect World)> measured;
            try
            {
                foreach (GameObject g in oldActive.Keys) g.SetActive(g == positions.gameObject);
                menuImage.sprite = ci.sprite;
                img.localScale = new Vector3(ci.displayScale, ci.displayScale, 1f);
                img.anchoredPosition = new Vector2(oldPos.x, profileY + ci.offsetY);
                imgRect = WorldRect(img);
                measured = positions.GetComponentsInChildren<ControllerButtonLabel>(true)
                    .Where(l => l != null && LabelText(l) != null)
                    .Select(l => (l, WorldRect(LabelText(l).rectTransform))).ToList();
            }
            finally
            {
                menuImage.sprite = oldSprite;
                img.localScale = oldScale;
                img.anchoredPosition = oldPos;
                foreach (var kv in oldActive) kv.Key.SetActive(kv.Value);
            }
            if (imgRect.width < 1e-4f || imgRect.height < 1e-4f) return Fail($"the Controller menu's picture measures {imgRect.width}x{imgRect.height} (never laid out?)");


            // Everything in units of the image: x 0..1 across it, y 0..1 up it.
            Rect Norm(Rect r) => new Rect((r.xMin - imgRect.xMin) / imgRect.width, (r.yMin - imgRect.yMin) / imgRect.height,
                r.width / imgRect.width, r.height / imgRect.height);
            if (measured.Count == 0) return Fail($"{positions.name} holds no labels with text");
            var placed = measured.Select(m => (Label: m.Label, At: Norm(m.World))).ToList();
            // 0.9.238: heights come from the menu (they matched), but not the sideways places: the
            // unopened menu's layout hasn't centred its picture, so labels measured ~190 px off.
            // The lines on the game's pictures run out to the picture's edges, so each label sits
            // at its line's end: left-side ones right-aligned outside the left edge, right-side
            // ones left-aligned past the right edge.
            const float Gap = 10f, TitleRoom = 44f;
            float rectAspect = imgRect.width / imgRect.height;   // the menu picture's box, in screen units
            float spriteAspect = ci.sprite.rect.height > 0 ? ci.sprite.rect.width / ci.sprite.rect.height : rectAspect;
            bool keepAspect = menuImage.preserveAspect;
            float minY = Mathf.Min(0f, placed.Min(p => p.At.yMin)), maxY = Mathf.Max(1f, placed.Max(p => p.At.yMax));

            // The labels' words first, to know how wide each side's column is.
            var words = new List<(ControllerButtonLabel Label, Rect At, string Text, bool Moved, bool Left, Text T)>();
            foreach (var (l, at) in placed)
            {
                string text = Caption(ih, l, holds, out bool moved);
                Text t = Hud.Label(pr, $"Label {l.name}", Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, (int)TextSize, TextAnchor.MiddleLeft);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                if (LabelText(l).font != null) t.font = LabelText(l).font;
                t.text = text;
                t.color = moved ? Moved : Still;
                words.Add((l, at, text, moved, at.center.x < 0.5f, t));
            }
            float leftCol = words.Where(w => w.Left).Select(w => w.T.preferredWidth).DefaultIfEmpty(0f).Max();
            float rightCol = words.Where(w => !w.Left).Select(w => w.T.preferredWidth).DefaultIfEmpty(0f).Max();

            // The picture as big as fits between the columns, and under the title.
            float drawnAspect = keepAspect ? Mathf.Min(rectAspect, spriteAspect) : rectAspect;   // the sprite's own part of the box
            float availW = BoxW - leftCol - rightCol - 2f * Gap;
            float H = Mathf.Min((BoxH - TitleRoom) / (maxY - minY), availW / drawnAspect);
            float drawnW = H * drawnAspect;                // the picture (and its lines) as drawn
            float drawnH = drawnW / spriteAspect;
            float spriteLeft = leftCol + Gap;              // the drawn picture's left edge in the panel
            Vector2 origin = new Vector2(spriteLeft, -minY * H);   // the menu box's bottom left (heights are measured in it)
            // 0.9.239: a preserveAspect Image draws its sprite against its pivot, not centred (0.9.238
            // slid the pad left off the screen), so our picture gets a box exactly its own size, placed
            // where the menu would draw it within its box (by that box's pivot).
            float boxSlackY = (H - drawnH) * menuImage.rectTransform.pivot.y;

            var ig = new GameObject("Diagram", typeof(RectTransform), typeof(Image));
            ig.transform.SetParent(pr, false);
            ig.transform.SetAsFirstSibling();
            var irt = ig.GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = irt.pivot = Vector2.zero;
            irt.anchoredPosition = new Vector2(spriteLeft, origin.y + (keepAspect ? boxSlackY : 0f));
            irt.sizeDelta = new Vector2(drawnW, keepAspect ? drawnH : H);
            Image im = ig.GetComponent<Image>();
            im.sprite = ci.sprite;
            im.preserveAspect = false;   // the box already has the sprite's shape
            im.color = new Color(1f, 1f, 1f, 0.9f);

            var lines = new List<string>();
            foreach (var w in words)
            {
                float y = origin.y + w.At.center.y * H;
                RectTransform rt = w.T.rectTransform;
                rt.sizeDelta = new Vector2(Mathf.Max(w.T.preferredWidth, 10f), TextSize * 1.6f);
                if (w.Left)
                {
                    rt.pivot = new Vector2(1f, 0.5f);
                    w.T.alignment = TextAnchor.MiddleRight;
                    rt.anchoredPosition = new Vector2(spriteLeft - Gap, y);
                }
                else
                {
                    rt.pivot = new Vector2(0f, 0.5f);
                    w.T.alignment = TextAnchor.MiddleLeft;
                    rt.anchoredPosition = new Vector2(spriteLeft + drawnW + Gap, y);
                }
                lines.Add($"{w.Label.name}={w.Text}{(w.Moved ? "*" : "")}");
            }
            Title(pr, (maxY - minY) * H + 8f);
            if (!loggedDiagram)
            {
                loggedDiagram = true;
                BorrowedLightMod.Instance.Log($"Uncontrolled: the pause diagram: {ci.name} ({type}, sprite \"{ci.sprite.name}\", image {imgRect.width:0.##}x{imgRect.height:0.##}), " +
                    $"{placed.Count} labels, picture drawn {drawnW:0}x{(keepAspect ? drawnH : H):0} at x {spriteLeft:0} (menu box aspect {rectAspect:0.00}, sprite {spriteAspect:0.00}, keeps aspect {keepAspect}): {string.Join("; ", lines)}");
            }
            return true;
        }

        /// <summary>The label as the game would write it, but for the action that will be on its button in play.</summary>
        private static string Caption(InputHandler ih, ControllerButtonLabel l, int[] holds, out bool moved)
        {
            moved = false;
            if (!string.IsNullOrEmpty(l.overrideLabelKey) && l.controllerButton == InputControlType.None)
                return Language.Language.Get(l.overrideLabelKey, "MainMenu");
            if (l.controllerButton == InputControlType.None) return Language.Language.Get("CTRL_UNMAPPED", "MainMenu");
            PlayerAction own = ih.GetActionForMappableControllerButton(l.controllerButton);
            if (own == null)
            {
                if (!string.IsNullOrEmpty(l.overrideLabelKey)) return Language.Language.Get(l.overrideLabelKey, "MainMenu");
                own = ih.GetActionForDefaultControllerButton(l.controllerButton);
                return own != null ? Language.Language.Get(ih.ActionButtonLocalizedKey(own), "MainMenu") : Language.Language.Get("CTRL_UNMAPPED", "MainMenu");
            }
            int j = Uncontrolled.PoolIndex(own);
            if (j < 0) return Language.Language.Get(ih.ActionButtonLocalizedKey(own), "MainMenu");
            int i = Array.IndexOf(holds, j);   // the action on j's own button in play
            moved = i != j;
            return Uncontrolled.GameName(i);
        }

        /// <summary>The keyboard's (or a pad with no diagram): all eight, each with the button it's on in play.</summary>
        private static void List(RectTransform pr, int[] holds)
        {
            const float row = 44f, icon = 36f;
            int n = Uncontrolled.Pool.Length;
            for (int r = 0; r < n; r++)
            {
                float y = (n - 1 - r) * row + row / 2f;
                bool moved = holds[r] != r;
                Text t = Hud.Label(pr, $"Name {r}", Vector2.zero, new Vector2(0f, 0.5f), new Vector2(0f, y), (int)TextSize, TextAnchor.MiddleLeft);
                t.rectTransform.sizeDelta = new Vector2(230f, row);
                t.text = Uncontrolled.GameName(r);
                t.color = moved ? Moved : Still;
                RectTransform ic = Uncontrolled.Icon(pr, $"Icon {r}", null, icon);
                ic.anchorMin = ic.anchorMax = Vector2.zero;
                ic.pivot = new Vector2(0f, 0.5f);
                ic.anchoredPosition = new Vector2(240f, y);
                Uncontrolled.SetIcon(ic, Uncontrolled.SkinFor(r, holds), icon);
            }
            Title(pr, n * row + 8f);
        }

        private static bool loggedTable, loggedCandidates;

        private static string Path(Transform t)
        {
            var names = new List<string>();
            for (; t != null && names.Count < 6; t = t.parent) names.Insert(0, t.name);
            return string.Join("/", names);
        }
        private static readonly HashSet<string> failures = new HashSet<string>();

        /// <summary>Why the diagram couldn't be drawn (each reason logged once); the key list shows instead.</summary>
        private static bool Fail(string why)
        {
            if (failures.Add(why)) BorrowedLightMod.Instance.Log($"Uncontrolled: no controller diagram, the key list instead: {why}");
            return false;
        }

        private static T Field<T>(object o, string name)
        {
            var f = o?.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            return f != null && f.GetValue(o) is T v ? v : default;
        }

        /// <summary>The Controller menu's picture: set in its Awake, which hasn't run if the menu was never opened; it's the Image on its own object.</summary>
        private static Image CdImage(ControllerDetect cd)
        {
            Image img = Field<Image>(cd, "controllerImage");
            return img != null ? img : cd.GetComponent<Image>();
        }

        /// <summary>The picture's base height (Awake reads it from its own place before anything moves it).</summary>
        private static float ProfileY(ControllerDetect cd)
        {
            if (Field<Image>(cd, "controllerImage") != null) return Field<float>(cd, "profileYPos");
            RectTransform rt = cd.GetComponent<RectTransform>();
            return rt != null ? rt.anchoredPosition.y : 0f;
        }
        /// <summary>The label's text box: set in its Awake (GetComponent&lt;Text&gt;), which hasn't run while the menu is unopened (0.9.237).</summary>
        private static Text LabelText(ControllerButtonLabel l)
        {
            Text t = Field<Text>(l, "buttonText");
            return t != null ? t : l.GetComponent<Text>();
        }

        private static Rect WorldRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            float x0 = c.Min(v => v.x), x1 = c.Max(v => v.x), y0 = c.Min(v => v.y), y1 = c.Max(v => v.y);
            return new Rect(x0, y0, x1 - x0, y1 - y0);
        }
    }
}
