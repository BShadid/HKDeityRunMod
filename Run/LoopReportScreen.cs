using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace DeityRun.Run
{
    /// <summary>
    /// The screen shown back in Dirtmouth after a loop is cleared: "LOOP N CLEARED", the grade, and
    /// the loop's numbers. It fades in once the Knight has landed, holds them still, and closes on
    /// any button after a moment.
    /// </summary>
    internal static class LoopReportScreen
    {
        private static GameObject current;

        public static void Show(LoopReport r) => GameManager.instance.StartCoroutine(Run(r));

        private static IEnumerator Run(LoopReport r)
        {
            // Wait for the Knight to land in Dirtmouth.
            float waited = 0f;
            while (waited < 6f)
            {
                HeroController h = HeroController.instance;
                if (h != null && h.cState.onGround && !h.cState.transitioning) break;
                waited += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.4f);

            HeroController hero = HeroController.instance;
            if (hero == null) yield break;
            if (current != null) Object.Destroy(current);
            hero.RelinquishControl();
            hero.StopAnimationControl();
            hero.GetComponent<tk2dSpriteAnimator>()?.Play("Idle");

            current = Build(r, out CanvasGroup group, out Text prompt);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.6f) { group.alpha = t; yield return null; }
            group.alpha = 1f;

            yield return new WaitForSeconds(1.2f);
            prompt.enabled = true;
            while (!AnyButton()) yield return null;

            for (float t = 1; t > 0f; t -= Time.deltaTime / 0.4f) { group.alpha = t; yield return null; }
            Object.Destroy(current);
            current = null;
            Safety.ControlRestore.Restore("the loop report");   // also undoes a dive carried out of the arena
        }

        private static bool AnyButton()
        {
            var a = InputHandler.Instance?.inputActions;
            return a != null && (a.jump.WasPressed || a.attack.WasPressed || a.dash.WasPressed || a.cast.WasPressed
                || a.menuSubmit.WasPressed || a.menuCancel.WasPressed);
        }

        private static Font Find(string part, Font fallback) =>
            Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(f => f.name.Contains(part)) ?? fallback;

        private static GameObject Build(LoopReport r, out CanvasGroup group, out Text prompt)
        {
            Font arial = Resources.GetBuiltinResource<Font>("Arial.ttf");
            Font heading = Find("TrajanPro-Bold", Find("Trajan", arial));
            Font body = Find("Perpetua", Find("Trajan", arial));

            var root = new GameObject("DeityRun Loop Report");
            Object.DontDestroyOnLoad(root);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(root.transform, false);
            var bd = backdrop.GetComponent<RectTransform>();
            bd.anchorMin = Vector2.zero; bd.anchorMax = Vector2.one; bd.offsetMin = bd.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.92f);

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

            Label($"LOOP {r.Loop} CLEARED", heading, 64, new Vector2(0, 360), TextAnchor.MiddleCenter, white, 1400f);
            Label(r.Grade, heading, 150, new Vector2(0, 205), TextAnchor.MiddleCenter, r.Grade == "S" ? gold : white, 400f);
            Label($"{r.Score} / 100", body, 30, new Vector2(0, 105), TextAnchor.MiddleCenter, grey, 400f);

            string time = r.Seconds < 0 ? "—" : $"{r.Seconds / 60}:{r.Seconds % 60:00}";
            var rows = new (string, string)[]
            {
                ("Time taken", time),
                ("Geo collected", r.Geo.ToString()),
                ("Secrets", r.SecretTotal == 0 ? "none this loop" : $"{r.Secrets} of {r.SecretTotal} side branches cleared"),
                ("Grubs rescued", r.GrubTotal == 0 ? "none this loop" : $"{r.Grubs} of {r.GrubTotal}"),
                ("Rooms explored", $"{r.Rooms} of {r.RoomTotal}"),
                ("Damage taken", r.Hits == 0 ? "none" : $"{r.MasksLost} {(r.MasksLost == 1 ? "mask" : "masks")} in {r.Hits} {(r.Hits == 1 ? "hit" : "hits")}"),
                ("Lost wanderer", r.Lost == null ? "nobody this loop" : r.Rescued ? $"{r.Lost}, sent home" : $"{r.Lost}, still lost"),
            };
            float y = 20f;
            foreach (var (label, value) in rows)
            {
                Label(label, body, 36, new Vector2(-30 - 450, y), TextAnchor.MiddleRight, grey);
                Label(value, body, 36, new Vector2(30 + 450, y), TextAnchor.MiddleLeft, white);
                y -= 58f;
            }

            prompt = Label("Press any button", body, 28, new Vector2(0, -440), TextAnchor.MiddleCenter, grey);
            prompt.enabled = false;
            return root;
        }
    }
}
