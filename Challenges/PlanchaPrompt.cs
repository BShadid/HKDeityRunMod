using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// 0.9.276 (user): while Hornet holds the Hollow Knight, a reminder at the bottom of the screen with the
    /// player's own buttons, as the game shows newly learned abilities: [Super Dash] + [Down]  Pale Plancha.
    /// The pictures are the game's own button skins for the device in use (UIButtonSkins, as Uncontrolled
    /// draws them), so a keyboard shows its keys and a pad its buttons. Not dimmed with the HUD.
    /// </summary>
    internal sealed class PlanchaPrompt : MonoBehaviour
    {
        private static PlanchaPrompt instance;
        private CanvasGroup group;
        private bool showing;
        private float showAt;

        public static void Show()
        {
            if (!Blessings.PalePlancha.Owned || PlayerData.instance == null || PlayerData.instance.healthBlue < Mathf.Max(1, BorrowedLightMod.GS.PlanchaMasks)) return;
            if (string.IsNullOrEmpty(BorrowedLightMod.GS.ShellCellPromptText)) return;
            if (instance == null) Build();
            if (instance == null) return;
            if (!instance.showing) instance.showAt = Time.unscaledTime + Mathf.Max(0f, BorrowedLightMod.GS.ShellCellPromptDelay);
            instance.showing = true;
        }

        public static void Hide() { if (instance != null) instance.showing = false; }

        private static void Build()
        {
            HeroActions set = InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;
            UIButtonSkins skins = UIManager.instance != null ? UIManager.instance.uiButtonSkins : null;
            if (set == null || skins == null) { BorrowedLightMod.Instance.Log("Plancha prompt: no buttons to show (no input or skins)"); return; }
            ButtonSkin sd = null, down = null;
            try { sd = skins.GetButtonSkinFor(set.superDash); down = skins.GetButtonSkinFor(set.down); } catch { }
            GameObject canvas = Hud.Canvas("BorrowedLight Knockout Prompt", 75, out CanvasGroup g);
            instance = canvas.AddComponent<PlanchaPrompt>();
            instance.group = g;
            var row = new GameObject("Row", typeof(RectTransform));
            row.transform.SetParent(canvas.transform, false);
            var rrt = row.GetComponent<RectTransform>();
            rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0f);
            rrt.pivot = new Vector2(0.5f, 0f);
            rrt.anchoredPosition = new Vector2(0f, BorrowedLightMod.GS.ShellCellPromptY);
            float h = Mathf.Max(24f, BorrowedLightMod.GS.ShellCellPromptSize);
            RectTransform a = Run.Uncontrolled.Icon(row.transform, "Super Dash", sd, h);
            Text plus = Hud.Label(row.transform, "Plus", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Mathf.RoundToInt(h * 0.6f), TextAnchor.MiddleCenter);
            plus.text = "+";
            plus.rectTransform.sizeDelta = new Vector2(h * 0.6f, h);
            RectTransform b = Run.Uncontrolled.Icon(row.transform, "Down", down, h);
            Text name = Hud.Label(row.transform, "Name", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Mathf.RoundToInt(h * 0.62f), TextAnchor.MiddleLeft);
            name.text = BorrowedLightMod.GS.ShellCellPromptText;
            name.rectTransform.sizeDelta = new Vector2(name.preferredWidth + 8f, h);
            float gap = h * 0.25f;
            RectTransform[] parts = { a, plus.rectTransform, b, name.rectTransform };
            float total = parts.Sum(p => p.sizeDelta.x) + gap * (parts.Length - 1) + gap;   // a little more before the name
            float x = -total / 2f;
            for (int i = 0; i < parts.Length; i++)
            {
                if (i == 3) x += gap;
                parts[i].anchoredPosition = new Vector2(x + parts[i].sizeDelta.x / 2f, h / 2f);
                x += parts[i].sizeDelta.x + gap;
            }
            BorrowedLightMod.Instance.Log($"Plancha prompt: built ({sd?.sprite?.name ?? "no picture"}{(string.IsNullOrEmpty(sd?.symbol) ? "" : $" \"{sd.symbol}\"")} + {down?.sprite?.name ?? "no picture"}{(string.IsNullOrEmpty(down?.symbol) ? "" : $" \"{down.symbol}\"")}, {sd?.skinType})");
        }

        private void Update()
        {
            if (group == null) return;
            // 0.9.277 (user): a few seconds in first, for players to find the way themselves.
            float target = showing && Time.unscaledTime >= showAt && HeroController.instance != null ? 1f : 0f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * (target > group.alpha ? 2.5f : 4f));
            if (!showing && group.alpha <= 0f) { Destroy(gameObject); instance = null; }
        }
    }
}
