using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Run
{
    /// <summary>
    /// The screen shown back in Dirtmouth after a loop is cleared: "LOOP N CLEARED", the grade, and
    /// the loop's numbers. It fades in once the Knight has landed, holds them still, and closes on
    /// any button after a moment.
    /// </summary>
    internal static class LoopReportScreen
    {
        private static GameObject current;
        private static RectTransform stamp;   // 0.9.194: the finisher's verdict, stamped on a Japanese report

        public static void Show(LoopReport r) => GameManager.instance.StartCoroutine(Run(r));

        /// <summary>A loop report is on screen (0.9.203: the challenges' call waits for it).</summary>
        public static bool Showing => current != null;

        private static IEnumerator Run(LoopReport r)
        {
            // 0.10.7: from a dream, they wake on the bench first, and stay on it.
            while (BenchWaking.Waking) yield return null;
            bool seated = BenchWaking.Seated;
            if (seated) yield return new WaitForSeconds(Mathf.Max(0f, BorrowedLightMod.GS.BenchReportDelay));

            // Wait for the Knight to land in Dirtmouth.
            float waited = 0f;
            while (waited < 6f && !seated)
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
            if (!seated)
            {
                hero.RelinquishControl();
                hero.StopAnimationControl();
                hero.GetComponent<tk2dSpriteAnimator>()?.Play("Idle");
            }

            current = Build(r, out CanvasGroup group, out Text prompt);
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.6f) { group.alpha = t; yield return null; }
            group.alpha = 1f;

            if (stamp != null)
            {
                // A beat to read the Japanese, then the stamp comes down hard.
                yield return new WaitForSeconds(BorrowedLightMod.GS.BladeVerdictDelay);
                stamp.gameObject.SetActive(true);
                CanvasGroup ink = stamp.GetComponent<CanvasGroup>();
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.12f)
                {
                    stamp.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, t * t);
                    ink.alpha = t;
                    yield return null;
                }
                stamp.localScale = Vector3.one;
                ink.alpha = 1f;
                AudioClip thud = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == "hero_land_hard");
                if (thud != null) Sfx.PlayPitched(thud, 0.8f, 1.1f);   // the Knight's hard landing: a heavy stamp
                BorrowedLightMod.Instance.Log($"Loop report: stamped \"{BorrowedLightMod.GS.BladeFinisherWords}\"");
                stamp = null;
            }

            yield return new WaitForSeconds(1.2f);
            prompt.enabled = true;
            while (!AnyButton()) yield return null;

            for (float t = 1; t > 0f; t -= Time.deltaTime / 0.4f) { group.alpha = t; yield return null; }
            Object.Destroy(current);
            current = null;
            if (!seated) Safety.ControlRestore.Restore("the loop report");   // also undoes a dive carried out of the arena
            Blessings.BladeFeats.ShowVoucherPrompt();   // a Flawless loop's voucher, now the report is closed (0.9.168)
        }

        private static bool AnyButton()
        {
            var a = InputHandler.Instance?.inputActions;
            return a != null && (a.jump.WasPressed || a.attack.WasPressed || a.dash.WasPressed || a.cast.WasPressed
                || a.menuSubmit.WasPressed || a.menuCancel.WasPressed);
        }

        /// <summary>
        /// A hanko-style stamp: a red frame, tilted, "公認" (officially certified) small at the top and
        /// the verdict under it. Built hidden; <see cref="Run"/> brings it down once the report is up.
        /// </summary>
        private static RectTransform Stamp(Transform parent, string words, Font english, Font japanese)
        {
            Color red = new Color(0.86f, 0.12f, 0.1f);
            var go = new GameObject("Verdict Stamp", typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(380f, 170f);
            rt.anchoredPosition = new Vector2(400f, 215f);
            rt.localRotation = Quaternion.Euler(0f, 0f, -12f);
            go.GetComponent<CanvasGroup>().alpha = 0f;

            void Bar(Vector2 min, Vector2 max)
            {
                var b = new GameObject("Edge", typeof(RectTransform), typeof(Image));
                b.transform.SetParent(go.transform, false);
                var br = b.GetComponent<RectTransform>();
                br.anchorMin = min; br.anchorMax = max; br.offsetMin = br.offsetMax = Vector2.zero;
                b.GetComponent<Image>().color = red;
            }
            const float edge = 0.04f;
            Bar(new Vector2(0f, 1f - edge * 2.2f), Vector2.one);   // top
            Bar(Vector2.zero, new Vector2(1f, edge * 2.2f));        // bottom
            Bar(Vector2.zero, new Vector2(edge, 1f));                // left
            Bar(new Vector2(1f - edge, 0f), Vector2.one);            // right

            Text Line(string text, Font font, int size, float y)
            {
                var t = new GameObject("Text", typeof(RectTransform), typeof(Text));
                t.transform.SetParent(go.transform, false);
                var tr = t.GetComponent<RectTransform>();
                tr.sizeDelta = new Vector2(360f, size * 1.5f);
                tr.anchoredPosition = new Vector2(0f, y);
                var label = t.GetComponent<Text>();
                label.text = text; label.font = font; label.fontSize = size; label.color = red;
                label.alignment = TextAnchor.MiddleCenter;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                return label;
            }
            if (japanese != null) Line("公認", japanese, 34, 42f);
            Line(words, english, 58, japanese != null ? -18f : 0f);
            go.SetActive(false);
            return rt;
        }

        private static Font Find(string part, Font fallback) =>
            Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(f => f.name.Contains(part)) ?? fallback;

        private static GameObject Build(LoopReport r, out CanvasGroup group, out Text prompt)
        {
            Font arial = Resources.GetBuiltinResource<Font>("Arial.ttf");
            Font heading = Find("TrajanPro-Bold", Find("Trajan", arial));
            Font body = Find("Perpetua", Find("Trajan", arial));
            // 0.9.192: a guardian felled by the finisher: this one report in Japanese.
            bool ja = BorrowedLightMod.LS != null && BorrowedLightMod.LS.JapaneseReportLoop == r.Loop && Hud.JapaneseFont != null;
            Font english = heading;   // the verdict stays in English: the one line that does
            if (ja) { heading = Hud.JapaneseFont; body = Hud.JapaneseFont; }
            string T(string en, string jp) => ja ? jp : en;

            var root = new GameObject("BorrowedLight Loop Report");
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

            Label(T($"DESCENT {r.Loop} CLEARED", $"第{r.Loop}降下　クリア"), heading, 64, new Vector2(0, 360), TextAnchor.MiddleCenter, white, 1400f);
            Label(r.Grade, heading, 150, new Vector2(0, 205), TextAnchor.MiddleCenter, r.Grade == "S" ? gold : white, 400f);
            Label($"{r.Score} / 100", body, 30, new Vector2(0, 105), TextAnchor.MiddleCenter, grey, 400f);

            string time = r.Seconds < 0 ? "—" : $"{r.Seconds / 60}:{r.Seconds % 60:00}";
            var rows = new (string, string)[]
            {
                (T("Time taken", "所要時間"), time),
                (T("Geo collected", "獲得ジオ"), r.Geo.ToString()),
                (T("Secrets", "秘密"), r.SecretTotal == 0 ? T("none this descent", "なし") : T($"{r.Secrets} of {r.SecretTotal} side branches cleared", $"脇道 {r.Secrets} / {r.SecretTotal} 制覇")),
                (T("Grubs rescued", "救出した幼虫"), r.GrubTotal == 0 ? T("none this descent", "なし") : T($"{r.Grubs} of {r.GrubTotal}", $"{r.Grubs} / {r.GrubTotal}")),
                (T("Rooms explored", "探索した部屋"), T($"{r.Rooms} of {r.RoomTotal}", $"{r.Rooms} / {r.RoomTotal}")),
                (T("Damage taken", "被ダメージ"), r.Hits == 0 ? T("none", "なし") : T($"{r.MasksLost} {(r.MasksLost == 1 ? "mask" : "masks")} in {r.Hits} {(r.Hits == 1 ? "hit" : "hits")}", $"{r.Hits}回の被弾で仮面 {r.MasksLost} 枚")),
                (T("Lost wanderer", "迷い人"), r.Lost == null ? T("nobody this descent", "なし") : r.Rescued ? T($"{r.Lost}, sent home", $"{r.Lost}（帰還）") : T($"{r.Lost}, still lost", $"{r.Lost}（行方不明）")),
            };
            float y = 20f;
            foreach (var (label, value) in rows)
            {
                Label(label, body, 36, new Vector2(-30 - 450, y), TextAnchor.MiddleRight, grey);
                Label(value, body, 36, new Vector2(30 + 450, y), TextAnchor.MiddleLeft, white);
                y -= 58f;
            }

            // Gold lines under the numbers: a tithe found (0.9.80), an ability walked past (0.9.61).
            var notes = new List<string>();
            if (r.TithePaid > 0) notes.Add(T($"Tithe paid: {r.TithePaid} Geo.", $"献納：{r.TithePaid} ジオ。"));
            if (r.Feat != null) notes.Add(ja && r.Feat.StartsWith("Flawless") ? "無傷：一撃も受けずに降下を終えた。ネイルマスターの道場で使う修行券を一枚。" : r.Feat);
            if (r.TitheFound != null) notes.Add(T($"Tithe found: {r.TitheFound}. It can be chosen on the Tithes menu from the next run.", $"献納を発見：{r.TitheFound}。次の旅から献納メニューで選べる。"));
            if (r.Missed != null && r.Missed.Count > 0)
            {
                string what = string.Join(ja ? "、" : " and ", r.Missed);
                notes.Add(T($"Missed: {what}. Sly sells {(r.Missed.Count == 1 ? "it" : "them")} in Dirtmouth.", $"見逃し：{what}。ダートマウスのスライが売っている。"));
            }
            float noteY = notes.Count > 1 ? -370f : -388f;
            foreach (string note in notes)
            {
                Label(note, body, notes.Count > 1 ? 30 : 34, new Vector2(0, noteY), TextAnchor.MiddleCenter, gold, 1600f);
                noteY -= 36f;
            }

            // 0.9.191: under the last gold line, never on it (three lines reached -442, where it sat).
            float promptY = Mathf.Max(-515f, Mathf.Min(-440f, noteY - 6f));
            prompt = Label(T("Press any button", "ボタンを押してください"), body, 28, new Vector2(0, promptY), TextAnchor.MiddleCenter, grey);
            prompt.enabled = false;

            // 0.9.194: a guardian felled by the finisher: the verdict, as an official red stamp by the grade.
            stamp = null;
            string words = BorrowedLightMod.GS.BladeFinisherWords;
            if (BorrowedLightMod.LS != null && BorrowedLightMod.LS.JapaneseReportLoop == r.Loop && !string.IsNullOrEmpty(words))
                stamp = Stamp(root.transform, words, english, ja ? Hud.JapaneseFont : null);
            return root;
        }
    }
}
