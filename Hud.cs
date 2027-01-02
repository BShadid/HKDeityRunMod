using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight
{
    /// <summary>Which copy of a room an object belongs to, when a room loads over itself.</summary>
    internal static class SceneObjects
    {
        /// <summary>
        /// The object is in this room, and in its live copy: when a room loads again over itself
        /// (a shut door back into the plaza, a Dream Gate return), the old copy is still around for a
        /// moment with the same name. If the room is the active scene, only the active copy counts.
        /// </summary>
        public static bool IsLive(GameObject go, string scene)
        {
            if (go == null || go.scene.name != scene) return false;
            UnityEngine.SceneManagement.Scene active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            return active.name != scene || go.scene == active;
        }

        /// <summary>
        /// 0.9.248: a foe in this room, its boss scene included. A guardian's fight is often a scene
        /// of its own loaded on top of the room (Soul Master in Ruins1_24_boss, False Knight in
        /// Crossroads_10_boss), so <see cref="IsLive"/> alone missed him: lifeseeds wouldn't graft onto
        /// Soul Master and bursts didn't reach him.
        /// </summary>
        public static bool IsLiveFoe(GameObject go, string scene) =>
            go != null && (IsLive(go, scene) || (go.scene.isLoaded && go.scene.name.StartsWith(scene + "_boss")));
    }

    /// <summary>Shared pieces for the mod's on-screen overlays.</summary>
    internal static class Hud
    {
        private static Font font;
        private static System.Reflection.FieldInfo inventoryOpen = typeof(PlayerData).GetField("isInventoryOpen");

        /// <summary>The game's Trajan font once it's loaded, Arial before then.</summary>
        public static Font Font
        {
            get
            {
                if (font == null || !font.name.Contains("Trajan"))
                    font = Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(f => f.name.Contains("Trajan"))
                           ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
                return font;
            }
        }

        /// <summary>Overlays show only in play: not paused, not in the inventory, not on the menus.</summary>
        public static bool Playing()
        {
            GameManager gm = GameManager.instance;
            if (gm == null || HeroController.instance == null || gm.isPaused) return false;
            if (gm.sceneName == null || gm.sceneName.StartsWith("Menu_") || gm.sceneName == "Quit_To_Menu") return false;
            if (gm.gameState != GlobalEnums.GameState.PLAYING) return false;
            if (inventoryOpen != null && PlayerData.instance != null && (bool)inventoryOpen.GetValue(PlayerData.instance)) return false;
            if (InventoryShowing()) return false;
            return true;
        }

        /// <summary>The inventory's machine, once it's been looked for (0.11.29).</summary>
        public static PlayMakerFSM Inventory { get { InventoryShowing(); return inventoryFsm; } }

        // The inventory's own state machine. 0.9.41: the charm screen opened from a bench left
        // isInventoryOpen false, so overlays (the riot shield's icon) stayed on top of it. Whatever
        // way the inventory opens, its "Inventory Control" leaves "Closed" (0.9.42).
        private static PlayMakerFSM inventoryFsm;
        private static GameCameras inventoryOf;
        private static readonly HashSet<string> openStatesSeen = new HashSet<string>();

        /// <summary>The inventory (charms, map, journal, the Blessing page...) is on screen or on its way.</summary>
        public static bool InventoryShowing()
        {
            GameCameras gc = GameCameras.instance;
            if (gc == null) return false;
            if (inventoryFsm == null || inventoryOf != gc)
            {
                inventoryOf = gc;
                inventoryFsm = gc.GetComponentsInChildren<PlayMakerFSM>(true).FirstOrDefault(f => f.FsmName == "Inventory Control");
                if (inventoryFsm == null) return false;
            }
            string state = inventoryFsm.ActiveStateName;
            if (string.IsNullOrEmpty(state) || state == "Closed" || state == "Init") return false;
            // Which states count as open, logged once each, so a stray idle state would show up.
            if (openStatesSeen.Count < 40 && openStatesSeen.Add(state))
                BorrowedLightMod.Instance.Log($"HUD: overlays hide while the inventory is in \"{state}\"" +
                    (inventoryOpen != null && PlayerData.instance != null && !(bool)inventoryOpen.GetValue(PlayerData.instance) ? " (isInventoryOpen is false here)" : ""));
            return true;
        }

        // The game's screen fader(s): found once by name under GameCameras, so overlays can dim with
        // the rest of the screen when a room fades out and in (0.9.11).
        private static List<Renderer> faders;
        private static GameCameras fadersOf;

        /// <summary>How dark the game's screen fade is right now: 0 clear, 1 black.</summary>
        public static float ScreenFade()
        {
            GameCameras gc = GameCameras.instance;
            if (gc == null) return 0f;
            if (faders == null || fadersOf != gc)
            {
                fadersOf = gc;
                faders = gc.GetComponentsInChildren<Renderer>(true)
                    .Where(r => { string n = r.name.ToLower(); return n.Contains("fader") || n.Contains("blanker"); })
                    .ToList();
                BorrowedLightMod.Instance.Log($"HUD: screen faders under GameCameras: {(faders.Count > 0 ? string.Join(", ", faders.Select(r => r.name)) : "none")}");
            }
            // While the Knight is free to move the screen isn't black: anything that reads fully dark
            // then isn't a screen fade (or is hidden some other way), so it's left out from then on.
            HeroController hero = HeroController.instance;
            bool clearNow = hero != null && hero.acceptingInput && !hero.cState.transitioning;
            float dark = 0f;
            for (int i = faders.Count - 1; i >= 0; i--)
            {
                Renderer r = faders[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                float a = 0f;
                if (r is SpriteRenderer sr) a = sr.color.a;
                else
                {
                    var tk = r.GetComponent<tk2dBaseSprite>();
                    if (tk != null) a = tk.color.a;
                }
                if (clearNow && a >= 0.99f)
                {
                    BorrowedLightMod.Instance.Log($"HUD: {r.name} reads dark while the Knight can move; not a screen fade, left out");
                    faders.RemoveAt(i);
                    continue;
                }
                dark = Mathf.Max(dark, a);
            }
            return Mathf.Clamp01(dark);
        }

        /// <summary>
        /// How visible an overlay should be: hidden off play (paused, inventory, menus), dimmed with the
        /// screen fade, and faded out while the Knight walks through a door, eased toward over time.
        /// </summary>
        private static Font japanese;
        private static bool japaneseLooked;

        /// <summary>
        /// A font with Japanese in it (0.9.192, for the finisher's report): one the game has loaded whose
        /// name says so, else one of the computer's own (Yu Gothic, Meiryo, MS Gothic...). Null if none.
        /// </summary>
        public static Font JapaneseFont
        {
            get
            {
                if (japanese != null || japaneseLooked) return japanese;
                japaneseLooked = true;
                var all = Resources.FindObjectsOfTypeAll<Font>();
                string[] hints = { "jp", "ja", "japan", "cjk", "noto", "gothic", "mincho", "meiryo" };
                japanese = all.FirstOrDefault(f => f != null && hints.Any(h => f.name.ToLowerInvariant().Contains(h)));
                string how = japanese != null ? $"the game's {japanese.name}" : null;
                if (japanese == null)
                {
                    try
                    {
                        japanese = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic UI", "Yu Gothic", "Meiryo", "MS Gothic", "Noto Sans CJK JP", "Hiragino Sans", "Noto Sans JP" }, 40);
                        if (japanese != null) how = "the computer's own (Yu Gothic, Meiryo or MS Gothic)";
                    }
                    catch (System.Exception) { }
                }
                BorrowedLightMod.Instance.Log($"Japanese text: {how ?? "no font found"}; the game's fonts: {string.Join(", ", all.Where(f => f != null).Select(f => f.name).Distinct().ToArray())}");
                return japanese;
            }
        }

        /// <summary>Something of the mod's own has the screen to itself (0.9.190: the finisher): overlays hide at once.</summary>
        public static bool Hidden => Time.unscaledTime < HiddenUntil;
        /// <summary>Until when (real time; it runs out by itself, so an interrupted finisher can't leave the overlays hidden).</summary>
        public static float HiddenUntil;

        private static System.Reflection.FieldInfo hudCameraField;

        /// <summary>The game's own HUD is drawn (its camera on): ours goes with it.</summary>
        private static bool GameHudShown()
        {
            if (GameCameras.instance == null) return true;
            hudCameraField = hudCameraField ?? typeof(GameCameras).GetField("hudCamera");
            Camera hud = hudCameraField?.GetValue(GameCameras.instance) as Camera;
            return hud == null || hud.enabled;
        }

        private static PlayMakerFSM hudSlide;
        private static bool hudSlideLogged;

        /// <summary>
        /// 0.9.248: the game's HUD (masks, soul, Geo) has slid out, as it does for a conversation or
        /// a lore tablet: our overlays beside it go with it (Heavy Carapace's "-24% speed" stayed on
        /// top of Quirrel's text box). Read from the HUD canvas's "Slide Out" machine: its "Is HUD Out"
        /// flag, or its state (Go Out, Go Out Instant, Out).
        /// </summary>
        public static bool GameHudOut()
        {
            if (hudSlide == null)
            {
                if (GameCameras.instance == null) return false;
                GameObject canvas = typeof(GameCameras).GetField("hudCanvas")?.GetValue(GameCameras.instance) as GameObject;
                hudSlide = canvas != null ? canvas.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Slide Out") : null;
                if (!hudSlideLogged)
                {
                    hudSlideLogged = true;
                    BorrowedLightMod.Instance.Log(hudSlide != null ? "HUD: overlays slide out with the game's HUD (its \"Slide Out\" machine)"
                        : "HUD: the game's HUD has no \"Slide Out\" machine; overlays don't follow it out");
                }
                if (hudSlide == null) return false;
            }
            HutongGames.PlayMaker.FsmBool flag = hudSlide.FsmVariables.FindFsmBool("Is HUD Out");
            if (flag != null) return flag.Value;
            string state = hudSlide.ActiveStateName;
            return state == "Out" || state == "Go Out" || state == "Go Out Instant";
        }

        public static float Visibility(float current, bool wanted)
        {
            HeroController hero = HeroController.instance;
            bool transitioning = hero != null && hero.cState.transitioning;
            float target = wanted && Playing() && !transitioning && !Hidden && GameHudShown() && !GameHudOut() ? 1f - ScreenFade() : 0f;
            // Fading out quickly and in a little slower, like the room itself.
            float speed = Hidden ? 1000f : target < current ? 6f : 3f;
            return Mathf.MoveTowards(current, target, Time.unscaledDeltaTime * speed);
        }

        /// <summary>A screen-space canvas laid out for 1920x1080, kept across rooms.</summary>
        public static GameObject Canvas(string name, int order, out CanvasGroup group)
        {
            var go = new GameObject(name);
            Object.DontDestroyOnLoad(go);
            var canvas = go.AddComponent<UnityEngine.Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            group = go.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            return go;
        }

        /// <summary>A text box. anchor: where on the screen (0..1), pivot: which corner sits there.</summary>
        public static Text Label(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 at, int size, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = at;
            rt.sizeDelta = new Vector2(500f, size * 1.6f);
            var t = go.GetComponent<Text>();
            t.font = Font; t.fontSize = size; t.alignment = align;
            t.color = Color.white;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        /// <summary>A plain coloured rectangle, from the top-left of its parent.</summary>
        public static RectTransform Rect(Transform parent, string name, Vector2 at, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = at;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return rt;
        }
    }

    /// <summary>
    /// One line of text at the top right of the screen, like "3 enemies left" while the plaza is
    /// being cleared. Hidden while paused or in the inventory.
    /// </summary>
    internal sealed class ScreenNote : MonoBehaviour
    {
        private static ScreenNote instance;
        private CanvasGroup group;
        private Text text;
        private string wanted;

        public static void Show(string line)
        {
            Ensure();
            if (instance.wanted != line) BorrowedLightMod.Instance.Log($"Screen note: {line}");
            instance.wanted = line;
        }

        public static void Hide()
        {
            if (instance != null) instance.wanted = null;
        }

        private static void Ensure()
        {
            if (instance != null) return;
            GameObject go = Hud.Canvas("BorrowedLight Screen Note", 60, out CanvasGroup group);
            instance = go.AddComponent<ScreenNote>();
            instance.group = group;
            instance.text = Hud.Label(go.transform, "Note", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-70f, -70f), 34, TextAnchor.UpperRight);
        }

        private void Update()
        {
            bool show = wanted != null && Hud.Playing();
            if (show) text.text = wanted;
            // A short fade, so the count doesn't flicker on and off.
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        }
    }
}
