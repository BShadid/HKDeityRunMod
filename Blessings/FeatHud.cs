using ItemChanger;
using ItemChanger.UIDefs;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// On the left of the screen with the deity's own HUD (0.9.151), two small trackers, each an
    /// icon with its number beside it and a short line under:
    /// - **Untouched** (the Blade's feat): Great Slash's picture and "arts 14% faster" ("arts draw at
    ///   once" in gold at the Iai), under the Blade's nail and its damage (0.9.152; it stood right of
    ///   it with "x2" in 0.9.151).
    /// - **Hesitation** (the Blade's tithe): from 0.9.165 just a red "+33% focus cost" by the soul
    ///   vessel's corner (<see cref="GlobalSettings.HesitationHudLeft"/>, <see cref="GlobalSettings.HesitationHudTop"/>),
    ///   from the first focus, up to +200% (a full vessel); nothing before it.
    /// Each swells briefly when its number changes. Placed by <see cref="GlobalSettings.FeatHudLeft"/>
    /// and <see cref="GlobalSettings.FeatHudTop"/> (right of the Blade's nail).
    /// </summary>
    internal sealed class FeatHud : MonoBehaviour
    {
        private sealed class Tracker
        {
            public RectTransform Rect;
            public Image Icon;
            public Text Number, Line;
            public string Shown;
            public float Pop;
        }

        private const float IconSize = 52f, Width = 190f;
        private static FeatHud instance;
        private CanvasGroup group;
        private Tracker untouched, hesitation;

        public static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("BorrowedLight Feat HUD holder");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<FeatHud>();
        }

        private void Build()
        {
            GameObject canvas = Hud.Canvas("BorrowedLight Feat HUD", 50, out group);
            untouched = Make(canvas.transform, "Untouched", "Great_Slash");   // a nail art's own picture (0.9.152)
            untouched.Number.gameObject.SetActive(false);
            untouched.Line.rectTransform.anchoredPosition = new Vector2(IconSize + 11f, -IconSize * 0.5f);
            hesitation = Make(canvas.transform, "Hesitation", null);   // words alone (0.9.165)
            hesitation.Icon.enabled = false;
            hesitation.Number.gameObject.SetActive(false);
            hesitation.Line.fontSize = BorrowedLightMod.GS.HesitationHudFont;
            hesitation.Line.rectTransform.anchoredPosition = new Vector2(0f, -IconSize * 0.5f);
            hesitation.Line.rectTransform.sizeDelta = new Vector2(320f, hesitation.Line.rectTransform.sizeDelta.y);
        }

        private static Tracker Make(Transform canvas, string name, string icon)
        {
            var t = new Tracker();
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            t.Rect = go.GetComponent<RectTransform>();
            t.Rect.anchorMin = t.Rect.anchorMax = new Vector2(0f, 1f);
            t.Rect.pivot = new Vector2(0f, 1f);
            t.Rect.sizeDelta = new Vector2(Width, IconSize);
            var img = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            img.transform.SetParent(t.Rect, false);
            var irt = img.GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = new Vector2(0f, 1f);
            irt.pivot = new Vector2(0f, 1f);
            irt.anchoredPosition = Vector2.zero;
            irt.sizeDelta = new Vector2(IconSize, IconSize);
            t.Icon = img.GetComponent<Image>();
            t.Icon.preserveAspect = true;
            t.Icon.sprite = icon != null ? Picture(icon) : null;
            t.Icon.enabled = t.Icon.sprite != null;
            t.Number = Hud.Label(t.Rect, "Number", new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(IconSize + 10f, -IconSize * 0.36f), 32, TextAnchor.MiddleLeft);
            t.Line = Hud.Label(t.Rect, "Line", new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(IconSize + 11f, -IconSize * 0.86f), 22, TextAnchor.MiddleLeft);
            t.Line.color = new Color(0.85f, 0.85f, 0.9f, 1f);
            return t;
        }

        private static Sprite Picture(string item)
        {
            try { return (Finder.GetItem(item)?.UIDef as MsgUIDef)?.sprite?.Value; }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Feat HUD: no picture for {item}: {e.Message}"); return null; }
        }

        private void Update()
        {
            bool showU = BladeFeats.Unhit > 0;
            int extra = Run.Hesitation.InForce ? Mathf.RoundToInt((Run.Hesitation.Cost(33) - 33) * 100f / 33f) : 0;
            bool showH = extra > 0;   // from the first focus
            if (group == null)
            {
                if (!(showU || showH) || !Hud.Playing()) return;
                Build();
            }
            group.alpha = Hud.Visibility(group.alpha, showU || showH);

            untouched.Rect.gameObject.SetActive(showU);
            if (showU)
            {
                // Under the Blade's nail and its damage (0.9.152), or in its place before a favor shows it.
                bool nailShown = BladeFavors.BloodActive || BladeFavors.ParryActive;
                untouched.Rect.anchoredPosition = new Vector2(BorrowedLightMod.GS.BladeHudLeft,
                    BorrowedLightMod.GS.BladeHudTop - (nailShown ? BorrowedLightMod.GS.UntouchedHudBelow : 0f));
                string pct = BladeFeats.Iai ? "arts draw at once" : $"arts {BladeFeats.ChargeCut * 100f:0}% faster";
                Show(untouched, pct, pct, BladeFeats.Iai ? new Color(1f, 0.88f, 0.5f) : Color.white);
                untouched.Line.color = BladeFeats.Iai ? new Color(1f, 0.88f, 0.5f) : new Color(0.85f, 0.85f, 0.9f, 1f);
            }
            hesitation.Rect.gameObject.SetActive(showH);
            if (showH)
            {
                hesitation.Rect.anchoredPosition = new Vector2(BorrowedLightMod.GS.HesitationHudLeft, BorrowedLightMod.GS.HesitationHudTop);
                string text = $"+{extra}% focus cost";
                Show(hesitation, text, text, Color.white);
                hesitation.Line.color = new Color(1f, 0.28f, 0.22f, 1f);
            }
        }

        private static void Show(Tracker t, string number, string line, Color colour)
        {
            if (number != t.Shown)
            {
                if (t.Shown != null) t.Pop = 1f;
                t.Shown = number;
                t.Number.text = number;
            }
            t.Line.text = line;
            t.Number.color = colour;
            t.Pop = Mathf.MoveTowards(t.Pop, 0f, Time.unscaledDeltaTime * 2.5f);
            t.Rect.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(t.Pop * Mathf.PI));
        }
    }
}
