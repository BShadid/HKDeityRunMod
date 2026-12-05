using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace DeityRun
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
            return true;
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
            if (instance.wanted != line) DeityRunMod.Instance.Log($"Screen note: {line}");
            instance.wanted = line;
        }

        public static void Hide()
        {
            if (instance != null) instance.wanted = null;
        }

        private static void Ensure()
        {
            if (instance != null) return;
            GameObject go = Hud.Canvas("DeityRun Screen Note", 60, out CanvasGroup group);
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
