using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// 0.9.299 (user): the first time a child starves in a run, how to wake it, at the bottom of the screen with
    /// the player's own buttons: hold [Dream Nail] + [Down]  Wake the starved (33 Soul). It stays until one is
    /// woken, or for SwarmWakePromptTime seconds of play (time with control out of the player's hands doesn't count).
    /// </summary>
    internal sealed class WakePrompt : MonoBehaviour
    {
        private static WakePrompt instance;
        private CanvasGroup group;
        private float left;
        private bool going;

        public static void ChildStarved()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || ls.WakeHintShown || instance != null || string.IsNullOrEmpty(BorrowedLightMod.GS.SwarmWakePromptText)) return;
            try { Build(); }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Wake prompt: {e.Message}"); }
        }

        /// <summary>One was woken: they know.</summary>
        public static void Woken()
        {
            if (BorrowedLightMod.LS != null) BorrowedLightMod.LS.WakeHintShown = true;
            if (instance != null) instance.going = true;
        }

        private static void Build()
        {
            HeroActions set = InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;
            UIButtonSkins skins = UIManager.instance != null ? UIManager.instance.uiButtonSkins : null;
            if (set == null || skins == null) { BorrowedLightMod.Instance.Log("Wake prompt: no buttons to show (no input or skins)"); return; }
            ButtonSkin nail = skins.GetButtonSkinFor(set.dreamNail), down = skins.GetButtonSkinFor(set.down);
            GameObject canvas = Hud.Canvas("BorrowedLight Wake Prompt", 75, out CanvasGroup g);
            DontDestroyOnLoad(canvas);
            instance = canvas.AddComponent<WakePrompt>();
            instance.group = g;
            instance.left = Mathf.Max(3f, BorrowedLightMod.GS.SwarmWakePromptTime);
            g.alpha = 0f;
            var row = new GameObject("Row", typeof(RectTransform));
            row.transform.SetParent(canvas.transform, false);
            var rrt = row.GetComponent<RectTransform>();
            rrt.anchorMin = rrt.anchorMax = rrt.pivot = new Vector2(0.5f, 0f);
            rrt.anchoredPosition = new Vector2(0f, BorrowedLightMod.GS.ShellCellPromptY);
            float h = Mathf.Max(24f, BorrowedLightMod.GS.ShellCellPromptSize);
            RectTransform Words(string text, float size, TextAnchor anchor)
            {
                Text t = Hud.Label(row.transform, text, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Mathf.RoundToInt(h * size), anchor);
                t.text = text;
                t.rectTransform.sizeDelta = new Vector2(t.preferredWidth + 8f, h);
                return t.rectTransform;
            }
            RectTransform[] parts =
            {
                Words("Hold", 0.62f, TextAnchor.MiddleRight),
                Run.Uncontrolled.Icon(row.transform, "Dream Nail", nail, h),
                Words("+", 0.6f, TextAnchor.MiddleCenter),
                Run.Uncontrolled.Icon(row.transform, "Down", down, h),
                Words(BorrowedLightMod.GS.SwarmWakePromptText.Replace("{soul}", DevouringSwarm.ReviveCost.ToString()), 0.62f, TextAnchor.MiddleLeft),
            };
            float gap = h * 0.25f;
            float x = -(parts.Sum(p => p.sizeDelta.x) + gap * parts.Length) / 2f;
            for (int i = 0; i < parts.Length; i++)
            {
                if (i == parts.Length - 1) x += gap;   // a little more before the words
                parts[i].anchoredPosition = new Vector2(x + parts[i].sizeDelta.x / 2f, h / 2f);
                x += parts[i].sizeDelta.x + gap;
            }
            BorrowedLightMod.Instance.Log($"Wake prompt: the run's first starved child; shown for up to {instance.left:0} s ({nail?.sprite?.name ?? "no picture"} + {down?.sprite?.name ?? "no picture"}, {nail?.skinType})");
        }

        private void Update()
        {
            if (group == null) return;
            if (HeroController.instance == null || !DevouringSwarm.Active) going = true;
            bool now = !going && !DevouringSwarm.ControlTaken;
            group.alpha = Mathf.MoveTowards(group.alpha, now ? 1f : 0f, Time.unscaledDeltaTime * (now ? 2.5f : 4f));
            if (now && group.alpha >= 1f)
            {
                left -= Time.deltaTime;
                // Seen long enough to read: not shown again this run.
                if (BorrowedLightMod.GS.SwarmWakePromptTime - left > 3f && !BorrowedLightMod.LS.WakeHintShown) BorrowedLightMod.LS.WakeHintShown = true;
                if (left <= 0f) going = true;
            }
            if (going && group.alpha <= 0f) { Destroy(gameObject); instance = null; }
        }
    }
}
