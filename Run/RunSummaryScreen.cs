using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Run
{
    /// <summary>
    /// The end of a run (0.9.65): "THE PURE VESSEL FALLS" or "RUN OVER", the blessing, the loops and
    /// their grades, the time, who was sent home and what was earned. Laid out like the loop report;
    /// any button, after a moment, closes it and calls back (the finale then goes to the menu).
    /// </summary>
    internal static class RunSummaryScreen
    {
        private static GameObject current;

        public static void Show(bool won, Action then) => GameManager.instance.StartCoroutine(Run(won, then));

        private static IEnumerator Run(bool won, Action then)
        {
            // Wait for the Knight to land.
            float waited = 0f;
            while (waited < 6f)
            {
                HeroController h = HeroController.instance;
                if (h != null && h.cState.onGround && !h.cState.transitioning) break;
                if (h != null && (h.cState.dead || PlayerData.instance.health <= 0)) break;
                waited += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.6f);

            HeroController hero = HeroController.instance;
            // (Not a Knight who fell where the run ended, 0.9.76: they'd stand back up in their idle.)
            if (hero != null && !hero.cState.dead && PlayerData.instance.health > 0)
            {
                hero.RelinquishControl();
                hero.StopAnimationControl();
                hero.GetComponent<tk2dSpriteAnimator>()?.Play("Idle");
            }
            if (current != null) UnityEngine.Object.Destroy(current);

            current = Build(won, out CanvasGroup group, out Text prompt);
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.2f) { group.alpha = t; yield return null; }
            group.alpha = 1f;

            yield return new WaitForSeconds(2f);
            prompt.enabled = true;
            while (!AnyButton()) yield return null;

            prompt.enabled = false;
            try { then?.Invoke(); }
            catch (Exception e) { BorrowedLightMod.Instance.LogError($"Run summary: {e}"); }
            // The screen goes by itself once the game is back at the menu (GoneAtMenu): going to the
            // menu stops this coroutine, so 0.9.66's wait here never ended and the screen stayed.
        }

        private static bool AnyButton()
        {
            var a = InputHandler.Instance?.inputActions;
            return a != null && (a.jump.WasPressed || a.attack.WasPressed || a.dash.WasPressed || a.cast.WasPressed
                || a.menuSubmit.WasPressed || a.menuCancel.WasPressed);
        }

        private static Font Find(string part, Font fallback) =>
            Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(f => f.name.Contains(part)) ?? fallback;

        private static GameObject Build(bool won, out CanvasGroup group, out Text prompt)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            Font arial = Resources.GetBuiltinResource<Font>("Arial.ttf");
            Font heading = Find("TrajanPro-Bold", Find("Trajan", arial));
            Font body = Find("Perpetua", Find("Trajan", arial));

            var root = new GameObject("BorrowedLight Run Summary");
            UnityEngine.Object.DontDestroyOnLoad(root);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            root.AddComponent<GoneAtMenu>();

            var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(root.transform, false);
            var bd = backdrop.GetComponent<RectTransform>();
            bd.anchorMin = Vector2.zero; bd.anchorMax = Vector2.one; bd.offsetMin = bd.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.95f);

            Text Label(string text, Font font, int size, Vector2 at, TextAnchor anchor, Color color, float width = 900f)
            {
                var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
                go.transform.SetParent(root.transform, false);
                var rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(width, size * 1.6f);
                rt.anchoredPosition = at;
                var t = go.GetComponent<Text>();
                t.text = text; t.font = font; t.fontSize = size; t.alignment = anchor; t.color = color;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                return t;
            }

            Color white = new Color(0.95f, 0.95f, 0.95f);
            Color grey = new Color(0.65f, 0.65f, 0.7f);
            Color gold = new Color(1f, 0.82f, 0.35f);
            Color red = new Color(0.85f, 0.4f, 0.4f);

            Blessings.Deity deity = Blessings.DeityTable.Get(ls.Deity ?? "Alone");
            bool alone = deity == null || deity.Id == "Alone";
            string deityName = alone ? "No blessing (Go Alone)" : deity.Name;

            Label(won ? "THE PURE VESSEL FALLS" : "RUN OVER", heading, 64, new Vector2(0, 380), TextAnchor.MiddleCenter, won ? gold : white, 1600f);
            Label(won ? (alone ? "A vessel that answers to no god, and still not empty" : "A vessel blessed, and not emptied")
                      : ls.FinaleOutcome == "lost" ? "The god-made vessel still stands" : Endless.FellTo != null ? $"The descent ends in a dream: {Endless.FellTo}" : "The descent ends here",
                body, 36, new Vector2(0, 300), TextAnchor.MiddleCenter, grey, 1600f);

            int total = Finale.TotalSeconds();
            string time = total < 0 ? "—" : total >= 3600 ? $"{total / 3600}:{total % 3600 / 60:00}:{total % 60:00}" : $"{total / 60}:{total % 60:00}";
            string grades = ls.LoopReports.Count == 0 ? "—" : string.Join("  ", ls.LoopReports.Select(r => r.Grade ?? "?"));
            // The difficulty stands with the blessing, apart from the tithes (0.10.10).
            bool devout = Tithes.DifficultyOf(ls.Tithes, ls.Deity ?? "Alone") >= Blessings.BestWin.Devout;
            List<string> chosen = Tithes.Chosen(ls.Tithes);
            string favors = !ls.LeftFavor && !ls.RightFavor ? "none" : ls.LeftFavor && ls.RightFavor ? "both" : ls.LeftFavor ? "Medium" : "Hard";
            var rows = new (string, string, Color)[]
            {
                ("Blessing", devout ? $"{deityName}, Devout" : deityName, devout ? gold : white),
                ("Descents cleared", $"{ls.LoopsCompleted} of {BorrowedLightMod.GS.FinaleAfterLoop}", white),
                ("Pure Vessel", ls.FinaleOutcome == "won" ? "defeated" : ls.FinaleOutcome == "lost" ? "fell to it" : "not reached", ls.FinaleOutcome == "won" ? gold : ls.FinaleOutcome == "lost" ? red : grey),
                ("Grades", grades, white),
                ("Run time", time, white),
                ("Folk sent home", $"{ls.Rescued.Count}", white),
                ("Challenges cleared", alone ? "—" : favors, white),
                ("Nightmares", ls.Nightmares == 0 ? "none" : ls.Nightmares.ToString(), ls.Nightmares == 0 ? white : red),
                ("Tithes", chosen.Count == 0 ? "none" : Tithes.Names(chosen), chosen.Count == 0 ? white : gold),
            };
            float y = 180f;
            foreach (var (label, value, color) in rows)
            {
                Label(label, body, 36, new Vector2(-30 - 450, y), TextAnchor.MiddleRight, grey);
                Label(value, body, 36, new Vector2(30 + 450, y), TextAnchor.MiddleLeft, color);
                y -= 58f;
            }

            if (won && BorrowedLightMod.GS.RunHistory.Count(r => r.Won) == 1)
                Label("The Many will answer the next Knight who calls.", body, 32, new Vector2(0, -330), TextAnchor.MiddleCenter, gold, 1600f);
            Label($"Seed {ls.RunSeed}", body, 24, new Vector2(0, -380), TextAnchor.MiddleCenter, grey, 600f);

            prompt = Label("Press any button", body, 28, new Vector2(0, -440), TextAnchor.MiddleCenter, grey);
            prompt.enabled = false;
            return root;
        }
    }

    /// <summary>Takes the run summary away once the game is back at the menu (or quitting to it).</summary>
    internal sealed class GoneAtMenu : MonoBehaviour
    {
        private void Update()
        {
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (scene == "Menu_Title" || scene == "Quit_To_Menu") Destroy(gameObject);
        }
    }

    /// <summary>The finale's opening words: three lines in the middle of the screen, fading in and out.</summary>
    internal sealed class FinaleCard : MonoBehaviour
    {
        private static FinaleCard instance;
        private CanvasGroup group;
        private Text super, main, sub;
        private float shownAt = -100f;
        private bool always;
        private const float Hold = 4f;
        /// <summary>Its whole time on screen: in over 1 s, held, out over 1.5 s.</summary>
        public const float Duration = 1f + Hold + 1.5f;

        /// <summary>A card is on screen now (0.9.190: the finisher's verdict waits for it).</summary>
        public static bool Showing => instance != null && Time.unscaledTime - instance.shownAt < Duration;

        /// <param name="height">Where it sits, from the bottom of the screen (0.3, the lower third, by default;
        /// a won save's card in Dirtmouth sits high, clear of the Knight on the bench, 0.9.71).</param>
        /// <param name="always">Shown even when the game isn't in play (a lost fight's black screen, 0.9.76).</param>
        public static void Show(string superLine, string mainLine, string subLine, float height = 0.3f, bool always = false)
        {
            if (instance == null)
            {
                GameObject go = Hud.Canvas("BorrowedLight Finale Card", 70, out CanvasGroup group);
                instance = go.AddComponent<FinaleCard>();
                instance.group = group;
                // In the lower third (0.9.68): higher up, it ran into the Pure Vessel's title and the Shade's card.
                var at = new Vector2(0.5f, 0.3f);
                var mid = new Vector2(0.5f, 0.5f);
                instance.super = Hud.Label(go.transform, "Super", at, mid, new Vector2(0f, 70f), 30, TextAnchor.MiddleCenter);
                instance.main = Hud.Label(go.transform, "Main", at, mid, Vector2.zero, 48, TextAnchor.MiddleCenter);
                instance.sub = Hud.Label(go.transform, "Sub", at, mid, new Vector2(0f, -66f), 30, TextAnchor.MiddleCenter);
                instance.super.color = instance.sub.color = new Color(0.82f, 0.82f, 0.88f, 1f);
                // 0.9.221: long lines wrap instead of running off screen (Brittle's trial card ran
                // past both edges). The big line shrinks to fit one line; the small one wraps
                // downward from where its first line always was.
                instance.main.rectTransform.sizeDelta = new Vector2(1600f, 48f * 1.6f);
                instance.main.horizontalOverflow = HorizontalWrapMode.Wrap;
                instance.main.resizeTextForBestFit = true;
                instance.main.resizeTextMinSize = 24;
                instance.main.resizeTextMaxSize = 48;
                foreach (Text small in new[] { instance.super, instance.sub })
                {
                    small.horizontalOverflow = HorizontalWrapMode.Wrap;
                    small.rectTransform.sizeDelta = new Vector2(1300f, 30f * 1.6f);
                }
                instance.sub.rectTransform.pivot = new Vector2(0.5f, 1f);
                instance.sub.rectTransform.anchoredPosition = new Vector2(0f, -66f + 24f);
            }
            foreach (Text t in new[] { instance.super, instance.main, instance.sub })
            {
                RectTransform rt = t.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, height);
            }
            instance.always = always;
            instance.super.text = superLine;
            instance.main.text = mainLine;
            instance.sub.text = subLine;
            instance.shownAt = Time.unscaledTime;
        }

        private void Update()
        {
            float t = Time.unscaledTime - shownAt;
            float a = t < 1f ? t : t < 1f + Hold ? 1f : 1f - (t - 1f - Hold) / 1.5f;
            group.alpha = Mathf.Clamp01(a) * (always || Hud.Playing() ? 1f : 0f);
        }
    }
}
