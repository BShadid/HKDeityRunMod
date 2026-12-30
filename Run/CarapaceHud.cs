using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Run
{
    /// <summary>
    /// Heavy Carapace on the HUD (0.9.247, the user's request): how much the load slows the Knight,
    /// as "-16% speed" right of the Geo count (<see cref="GlobalSettings.CarapaceHudLeft"/>,
    /// <see cref="GlobalSettings.CarapaceHudTop"/>), in lifeblood blue, deepening as the load nears
    /// its most. Shown while the tithe is on and any lifeblood weighs on the Knight; it swells
    /// briefly when the number changes.
    /// </summary>
    internal sealed class CarapaceHud : MonoBehaviour
    {
        private CanvasGroup group;
        private Text line;
        private int shown = -1;
        private float pop;

        private string shownClass;

        /// <summary>0.9.291: the weight class for a number of masks (GlobalSettings.CarapaceClasses, "masks:name,…").</summary>
        internal static string ClassOf(int masks)
        {
            string best = "";
            int bestAt = int.MinValue;
            foreach (string part in (BorrowedLightMod.GS.CarapaceClasses ?? "").Split(','))
            {
                string[] kv = part.Split(new[] { ':' }, 2);
                if (kv.Length != 2 || !int.TryParse(kv[0].Trim(), out int at)) continue;
                if (at <= masks && at > bestAt) { bestAt = at; best = kv[1].Trim(); }
            }
            return best;
        }

        private void Build()
        {
            GameObject canvas = Hud.Canvas("BorrowedLight Heavy Carapace HUD", 50, out group);
            line = Hud.Label(canvas.transform, "Load", new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(BorrowedLightMod.GS.CarapaceHudLeft, BorrowedLightMod.GS.CarapaceHudTop),
                Mathf.Max(12, BorrowedLightMod.GS.CarapaceHudFont), TextAnchor.MiddleLeft);
        }

        private void Update()
        {
            bool on = Tithes.IsOn(Tithes.HeavyCarapace);
            int n = on ? HeavyCarapace.Masks : 0;
            int pct = n > 0 ? Mathf.RoundToInt((1f - HeavyCarapace.RunFactor(n)) * 100f) : 0;
            // 0.9.291 (user): the load as a weight class, with the slowdown once there is one.
            bool want = on;
            if (group == null)
            {
                if (!want || !Hud.Playing()) return;
                Build();
            }
            group.alpha = Hud.Visibility(group.alpha, want);
            if (!want) return;

            line.rectTransform.anchoredPosition = new Vector2(BorrowedLightMod.GS.CarapaceHudLeft, BorrowedLightMod.GS.CarapaceHudTop);
            int key = n * 1000 + pct;
            if (key != shown)
            {
                string cls = ClassOf(n);
                if (shown >= 0 && cls != shownClass) pop = 1f;
                shown = key;
                shownClass = cls;
                line.text = pct > 0 ? $"{cls}  -{pct}% speed" : cls;
            }
            float most = Mathf.Max(0.01f, BorrowedLightMod.GS.CarapaceSlowMax * 100f);
            line.color = Color.Lerp(new Color(0.72f, 0.9f, 1f, 1f), new Color(0.35f, 0.65f, 1f, 1f), Mathf.Clamp01(pct / most));
            pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 2.5f);
            line.rectTransform.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(pop * Mathf.PI));
        }
    }
}
