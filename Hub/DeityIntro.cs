using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// A blessing's opening titles (0.10.17, the user's design), when "Play deity intro sequences" is on: the difficulty
    /// poem a line at a time, and credits that come and go as the Knight falls. The Shell's is the first; its story is told in
    /// <see cref="ShellHatch"/>, and this has the words and the sky.
    /// </summary>
    internal static class DeityIntro
    {
        /// <summary>The poem for each blessing: one line for each difficulty reached, so any number of them reads as a thought.</summary>
        private static readonly Dictionary<string, string[]> poems = new Dictionary<string, string[]>
        {
            ["Shell"] = new[] { "Blood outweighs the blade,", "your heavy shell slows you down,", "borrowed life comes due." },
        };

        /// <summary>Each line's colour, by blessing: shades of its own, from the palest to the strongest (0.10.20, user: the Shell's are lifeblood's blue).</summary>
        private static readonly Dictionary<string, Color[]> shades = new Dictionary<string, Color[]>
        {
            ["Shell"] = new[] { new Color(0.86f, 0.95f, 1f), new Color(0.5f, 0.81f, 1f), new Color(0.16f, 0.6f, 1f) },
        };

        /// <summary>The credits, by blessing: what was done, then by whom.</summary>
        private static readonly Dictionary<string, (string Did, string[] Who)[]> credits = new Dictionary<string, (string, string[])[]>
        {
            ["Shell"] = new[]
            {
                ("Created by", new[] { "TCM" }),
                ("Shell art created by", new[] { "[first artist]", "[second artist]" }),   // the user's to fill in
            },
        };

        private static GlobalSettings GS => BorrowedLightMod.GS;

        private static GameObject Screen(string name, out CanvasGroup group)
        {
            GameObject go = Hud.Canvas(name, 70, out group);
            group.alpha = 1f;
            return go;
        }

        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

        /// <summary>
        /// The poem's lines for this difficulty, coming up one after another. Over once the last has had its time; from there the
        /// player has the cocoon, and the poem stays up a while longer behind them (0.10.21, user), until
        /// <see cref="LetPoemGo"/> or its own end.
        /// </summary>
        /// <param name="each">Run every frame meanwhile.</param>
        public static IEnumerator Poem(string deity, int difficulty, Action each)
        {
            if (!poems.TryGetValue(deity, out string[] poem)) yield break;
            string[] lines = poem.Take(Mathf.Clamp(difficulty + 1, 1, poem.Length)).ToArray();
            float whole = 0f;   // when the last line has had its time
            var starts = new List<float>();
            for (int i = 0; i < lines.Length; i++) { starts.Add(whole); whole += LineTime(i); }
            float fade = Mathf.Max(0.05f, GS.IntroPoemFade), stay = Mathf.Max(0f, GS.IntroPoemStay);
            BorrowedLightMod.Instance.Log($"Intro: the {deity}'s poem, {lines.Length} line(s), {whole:0.#} s, and {stay:0.#} more");
            PoemUp = true;
            letGo = false;
            GameManager.instance.StartCoroutine(PoemOnScreen(deity, lines, starts, fade, whole + stay));
            float until = whole + fade;
            for (float t = 0f; t < until; t += Time.deltaTime)
            {
                if (!letGo && IntroSkip.Asked(deity)) { LetPoemGo(); until = t + LetGoTime; }
                each();
                yield return null;
            }
            IntroSkip.Done();
        }

        /// <summary>The poem is still on the screen.</summary>
        public static bool PoemUp { get; private set; }
        private static bool letGo;
        private const float LetGoTime = 0.4f;

        /// <summary>The player has moved on: the poem goes now, quickly.</summary>
        public static void LetPoemGo() => letGo = true;

        private static IEnumerator PoemOnScreen(string deity, string[] lines, List<float> starts, float fade, float goes)
        {
            GameObject go = Screen("BorrowedLight Intro Poem", out CanvasGroup group);
            const float step = 82f;
            var texts = new List<Text>();
            for (int i = 0; i < lines.Length; i++)
            {
                Text t = Hud.Label(go.transform, "Line", new Vector2(0.5f, 0.3f), new Vector2(0.5f, 0.5f), new Vector2(0f, ((lines.Length - 1) / 2f - i) * step), sizes[Mathf.Min(i, sizes.Length - 1)], TextAnchor.MiddleCenter);
                t.text = lines[i];
                t.font = Trajan(i > 0) ?? t.font;
                t.fontStyle = i > 1 ? FontStyle.BoldAndItalic : FontStyle.Italic;
                t.color = Color.clear;
                texts.Add(t);
            }
            float going = fade;
            for (float t = 0f; t < goes + going && go != null; t += Time.deltaTime)
            {
                if (letGo && t < goes) { goes = t; going = LetGoTime; }
                group.alpha = Hud.Playing() ? 1f : 0f;
                float gone = Ease((t - goes) / going);
                for (int i = 0; i < texts.Count; i++)
                {
                    Color c = shades.TryGetValue(deity, out Color[] own) ? own[Mathf.Min(i, own.Length - 1)] : Color.white;
                    c.a = Ease((t - starts[i]) / fade) * (1f - gone);
                    texts[i].color = c;
                }
                yield return null;
            }
            if (go != null) UnityEngine.Object.Destroy(go);
            PoemUp = false;
        }

        // 0.10.19 (user): each line says more than the one before it, and is heavier: larger, in the bold cut, then bolder still,
        // and in a stronger shade of the blessing's colour.
        private static readonly int[] sizes = { 40, 47, 56 };

        private static Font Trajan(bool bold) => Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(f => f != null && f.name.Contains(bold ? "TrajanPro-Bold" : "TrajanPro-Regular"));

        /// <summary>How long a line has before the next (or before they all go): <see cref="GlobalSettings.IntroPoemTimes"/>.</summary>
        private static float LineTime(int i)
        {
            string[] times = (GS.IntroPoemTimes ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            return i < times.Length && float.TryParse(times[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float s) ? Mathf.Max(0.2f, s) : 3f;
        }

        /// <summary>The credits, a block at a time in the same place, right of the middle: up out of nothing, and away again.</summary>
        /// <param name="stop">Asked every frame: the player has skipped the rest.</param>
        public static IEnumerator Credits(string deity, Action each, Func<bool> stop)
        {
            if (!credits.TryGetValue(deity, out var all)) yield break;
            GameObject go = Screen("BorrowedLight Intro Credits", out CanvasGroup group);
            const float fade = 0.9f, between = 0.5f;
            float time = Mathf.Max(fade, GS.IntroCreditsTime);
            BorrowedLightMod.Instance.Log($"Intro: the {deity}'s credits, {all.Length} block(s), {time:0.#} s each");
            foreach (var (did, who) in all)
            {
                var block = new GameObject("Block", typeof(RectTransform), typeof(CanvasGroup));
                block.transform.SetParent(go.transform, false);
                var at = (RectTransform)block.transform;
                at.anchorMin = at.anchorMax = new Vector2(0.67f, 0.5f);
                CanvasGroup shown = block.GetComponent<CanvasGroup>();
                const float small = 30f * 1.6f + 4f, large = 48f * 1.6f + 6f;
                float y = (small + large * who.Length) / 2f;
                void Line(string text, int size, Color colour, float high)
                {
                    Text t = Hud.Label(at, "Line", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, y), size, TextAnchor.MiddleCenter);
                    t.text = text;
                    t.color = colour;
                    y -= high;
                }
                Line(did, 30, new Color(0.62f, 0.76f, 0.88f), small);
                foreach (string name in who) Line(name, 48, Color.white, large);
                for (float t = 0f; t < time + fade + between && !stop(); t += Time.deltaTime)
                {
                    group.alpha = Hud.Playing() ? 1f : 0f;
                    shown.alpha = Ease(t / fade) * (1f - Ease((t - time) / fade));
                    each();
                    yield return null;
                }
                UnityEngine.Object.Destroy(block);
                if (stop()) break;
            }
            UnityEngine.Object.Destroy(go);
        }

        /// <summary>The room left in the middle of it: no words stay on the screen.</summary>
        public static void Clear()
        {
            PoemUp = false;
            foreach (string name in new[] { "BorrowedLight Intro Poem", "BorrowedLight Intro Credits", IntroSkip.Name, IntroPrompt.Name })
            {
                GameObject go = GameObject.Find(name);
                if (go != null) UnityEngine.Object.Destroy(go);
            }
        }
    }

    /// <summary>
    /// "(the nail's button) Hatch", at the foot of the screen, for a player who hasn't pressed anything for a while (0.10.21,
    /// user). The game's own picture of whatever button it's on, for the device in use, and it follows a change of either.
    /// </summary>
    internal static class IntroPrompt
    {
        internal const string Name = "BorrowedLight Intro Prompt";
        private static CanvasGroup group;
        private static RectTransform icon;
        private static Text words;
        private static float idle, looked;

        /// <summary>Every frame the player could be pressing it.</summary>
        /// <param name="waiting">Whether there's nothing else on the screen to wait for.</param>
        /// <param name="pressed">They just did.</param>
        public static void Tick(string text, bool waiting, bool pressed)
        {
            idle = pressed || !waiting ? 0f : idle + Time.deltaTime;
            bool wanted = idle >= Mathf.Max(0f, BorrowedLightMod.GS.IntroPromptAfter);
            if (group == null)
            {
                if (!wanted) return;
                GameObject go = Hud.Canvas(Name, 71, out group);
                icon = Run.Uncontrolled.Icon(go.transform, "Button", null, Size);
                words = Hud.Label(go.transform, "Words", new Vector2(0.5f, 0f), new Vector2(0f, 0.5f), Vector2.zero, Mathf.RoundToInt(Size * 0.62f), TextAnchor.MiddleLeft);
                words.text = text;
                icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0f);
                looked = -10f;
                BorrowedLightMod.Instance.Log($"Intro: \"{text}\" prompted");
            }
            if (Time.unscaledTime - looked > 0.3f) { looked = Time.unscaledTime; Lay(); }
            group.alpha = Hud.Playing() ? Mathf.MoveTowards(group.alpha, wanted ? 1f : 0f, Time.unscaledDeltaTime * (wanted ? 1.5f : 5f)) : 0f;
        }

        private static float Size => Mathf.Max(24f, BorrowedLightMod.GS.ShellCellPromptSize);

        private static void Lay()
        {
            ButtonSkin skin = null;
            try { skin = UIManager.instance.uiButtonSkins.GetButtonSkinFor(InputHandler.Instance.inputActions.attack); }
            catch (Exception) { }
            Run.Uncontrolled.SetIcon(icon, skin, Size);
            float gap = Size * 0.35f, whole = icon.sizeDelta.x + gap + words.preferredWidth, y = BorrowedLightMod.GS.ShellCellPromptY + Size / 2f;
            icon.anchoredPosition = new Vector2(-whole / 2f + icon.sizeDelta.x / 2f, y);
            words.rectTransform.anchoredPosition = new Vector2(-whole / 2f + icon.sizeDelta.x + gap, y);
        }

        public static void Done()
        {
            idle = 0f;
            if (group != null) UnityEngine.Object.Destroy(group.gameObject);
            group = null;
        }
    }

    /// <summary>
    /// A blessing's intro can be skipped once it has been seen to its end (0.10.18, user), in any save. As with the game's own
    /// cutscenes, the first press asks and the second one skips: a press by habit costs nothing.
    /// </summary>
    internal static class IntroSkip
    {
        internal const string Name = "BorrowedLight Intro Skip";
        private const float Patience = 2.5f;
        private static CanvasGroup prompt;
        private static float until;
        private static int pressedOn = -1;   // the frame of the last press: a press is one press, however often it's asked about

        public static bool Seen(string deity) => BorrowedLightMod.GS.IntrosSeen.Contains(deity);

        public static void SeenToTheEnd(string deity)
        {
            if (BorrowedLightMod.GS.IntrosSeen.Add(deity)) BorrowedLightMod.Instance.Log($"Intro: the {deity}'s seen to its end; it can be skipped from now on");
        }

        /// <summary>Called every frame: whether the player has just asked for the second time.</summary>
        public static bool Asked(string deity)
        {
            float left = until - Time.unscaledTime;
            if (prompt != null) prompt.alpha = Hud.Playing() ? Mathf.Clamp01(left / 0.4f) : 0f;
            HeroActions a = InputHandler.Instance?.inputActions;
            if (a == null || !Seen(deity) || !Hud.Playing()) return false;
            if (!(a.attack.WasPressed || a.jump.WasPressed || a.dash.WasPressed || a.cast.WasPressed || a.quickCast.WasPressed)) return false;
            if (pressedOn == Time.frameCount) return false;
            pressedOn = Time.frameCount;
            if (left > 0f)
            {
                BorrowedLightMod.Instance.Log("Intro: skipped");
                Done();
                return true;
            }
            if (prompt == null)
            {
                GameObject go = Hud.Canvas(Name, 71, out prompt);
                Hud.Label(go.transform, "Prompt", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-60f, 44f), 26, TextAnchor.LowerRight).text = "Press again to skip";
            }
            until = Time.unscaledTime + Patience;
            return false;
        }

        /// <summary>Nothing left to skip.</summary>
        public static void Done()
        {
            until = 0f;
            if (prompt != null) UnityEngine.Object.Destroy(prompt.gameObject);
            prompt = null;
        }
    }

    /// <summary>
    /// What makes a Knight held still look as if they fall (0.10.17): haze and thin streaks of wind rising past them at
    /// their falling speed, at every depth of the room, each coming round again from below; and lifeblood coming off them,
    /// which hangs in the air as they drop away from it, so it goes up. When the camera really moves, the haze stays where
    /// it is instead, so the two run into each other unseen.
    /// </summary>
    internal sealed class SkyFall
    {
        private sealed class Mote { public SpriteRenderer R; public float Alpha; }
        private sealed class Drip { public SpriteRenderer R; public float Age, Life, Size, Speed, Sway; }

        private readonly GameObject root = new GameObject("BorrowedLight Sky");
        private readonly List<Mote> haze = new List<Mote>(), wind = new List<Mote>();
        private readonly List<Drip> drips = new List<Drip>();
        private readonly Sprite drop;
        private readonly int topLayer;
        private float due;

        /// <summary>How fast the Knight falls, in units a second (the game's own fastest fall is about 20).</summary>
        public const float Speed = 24f;

        public SkyFall(int topLayer)
        {
            this.topLayer = topLayer;
            Sprite[] all = Resources.FindObjectsOfTypeAll<Sprite>();
            // The town's own haze, and the drops a lifeblood cocoon flings.
            Sprite cloud = all.FirstOrDefault(s => s != null && s.name == "light_effect_v02") ?? Soft();
            drop = all.FirstOrDefault(s => s != null && s.name == "spatter_blue") ?? Soft();
            for (int i = 0; i < 24; i++) haze.Add(Add("Haze", cloud, 0.10f + 0.12f * UnityEngine.Random.value));
            for (int i = 0; i < 34; i++) wind.Add(Add("Wind", Soft(), 0.10f + 0.22f * UnityEngine.Random.value));
            BorrowedLightMod.Instance.Log($"Intro: the sky has {cloud.name} for haze and {drop.name} for lifeblood");
        }

        private Mote Add(string name, Sprite sprite, float alpha)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            SpriteRenderer r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.color = Color.clear;
            return new Mote { R = r, Alpha = alpha };
        }

        private static float HalfHeight(Camera cam, float z) => (z - cam.transform.position.z) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);

        /// <summary>Everything set out over the view, as if the fall had been going on for a while.</summary>
        public void Spread(Camera cam)
        {
            foreach (Mote m in haze) { Shape(m, cam, true); Put(m, cam, UnityEngine.Random.Range(-1f, 1f)); }
            foreach (Mote m in wind) { Shape(m, cam, false); Put(m, cam, UnityEngine.Random.Range(-1f, 1f)); }
        }

        private static void Shape(Mote m, Camera cam, bool cloud)
        {
            Transform t = m.R.transform;
            Vector2 size = m.R.sprite.bounds.size;
            // Haze from just in front of the Knight to far behind; the wind close about them.
            float z = cloud ? (UnityEngine.Random.value < 0.15f ? UnityEngine.Random.Range(-14f, -8f) : UnityEngine.Random.Range(8f, 70f)) : UnityEngine.Random.Range(-10f, 6f);
            t.position = new Vector3(t.position.x, t.position.y, z);
            float half = HalfHeight(cam, z);
            float w = cloud ? half * UnityEngine.Random.Range(0.9f, 2.2f) : UnityEngine.Random.Range(0.03f, 0.07f);
            float h = cloud ? w * UnityEngine.Random.Range(0.45f, 0.8f) : UnityEngine.Random.Range(1.6f, 4.5f);
            t.localScale = new Vector3(w / Mathf.Max(0.01f, size.x), h / Mathf.Max(0.01f, size.y), 1f);
        }

        /// <summary>Somewhere across the view, at this height in it (-1 the foot, 1 the top).</summary>
        private static void Put(Mote m, Camera cam, float height)
        {
            Transform t = m.R.transform;
            float half = HalfHeight(cam, t.position.z), beyond = height <= -1f ? m.R.bounds.extents.y : 0f;
            // A little wider than the view: the camera pans aside for the credits and back.
            t.position = new Vector3(cam.transform.position.x + UnityEngine.Random.Range(-1.35f, 1.35f) * half * cam.aspect, cam.transform.position.y + height * half - beyond, t.position.z);
        }

        /// <param name="cameraSpeed">How fast the camera itself is going down.</param>
        /// <param name="shown">How much of the haze and the wind shows, 0 to 1.</param>
        public void Tick(Camera cam, float cameraSpeed, float shown, Vector3 knight)
        {
            if (cam == null || root == null) return;
            float rise = Mathf.Max(0f, Speed - cameraSpeed) * Time.deltaTime;
            foreach (List<Mote> set in new[] { haze, wind })
                foreach (Mote m in set)
                {
                    m.R.transform.position += new Vector3(0f, rise, 0f);
                    float half = HalfHeight(cam, m.R.transform.position.z), at = m.R.transform.position.y - cam.transform.position.y, ext = m.R.bounds.extents.y;
                    if (at - ext > half) { Shape(m, cam, set == haze); Put(m, cam, -1f); }
                    Color c = set == haze ? new Color(0.45f, 0.6f, 0.85f) : new Color(0.8f, 0.9f, 1f);
                    c.a = m.Alpha * shown;
                    m.R.color = c;
                }

            due -= Time.deltaTime;
            while (due <= 0f) { due += UnityEngine.Random.Range(0.1f, 0.24f); Bleed(knight); }
            for (int i = drips.Count - 1; i >= 0; i--)
            {
                Drip d = drips[i];
                d.Age += Time.deltaTime;
                if (d.Age >= d.Life) { UnityEngine.Object.Destroy(d.R.gameObject); drips.RemoveAt(i); continue; }
                // It leaves the Knight slowly and is snatched away upward, faster and faster, drawn out as it goes.
                d.Speed = Mathf.Min(Speed * 0.9f, d.Speed + 26f * Time.deltaTime);
                Transform t = d.R.transform;
                t.position += new Vector3(d.Sway * Time.deltaTime, (d.Speed - cameraSpeed) * Time.deltaTime, 0f);
                float left = 1f - d.Age / d.Life;
                float w = d.Size * Mathf.Sqrt(left);
                t.localScale = new Vector3(w, w * (1f + d.Speed / 7f), 1f);
            }
        }

        private void Bleed(Vector3 knight)
        {
            var go = new GameObject("Lifeblood");
            go.transform.SetParent(root.transform, false);
            SpriteRenderer r = go.AddComponent<SpriteRenderer>();
            r.sprite = drop;
            // Before the dark as well as the sky, like the Knight.
            r.sortingLayerID = topLayer;
            r.sortingOrder = 32190;
            go.transform.position = new Vector3(knight.x + UnityEngine.Random.Range(-0.45f, 0.45f), knight.y + UnityEngine.Random.Range(-0.7f, 0.5f), knight.z + UnityEngine.Random.Range(-0.02f, 0.02f));
            float size = (UnityEngine.Random.value < 0.15f ? UnityEngine.Random.Range(0.8f, 1.2f) : UnityEngine.Random.Range(0.3f, 0.7f)) * 0.36f / Mathf.Max(0.01f, drop.bounds.size.x);
            go.transform.localScale = Vector3.one * size;
            drips.Add(new Drip { R = r, Life = UnityEngine.Random.Range(0.5f, 1.1f), Size = size, Speed = UnityEngine.Random.Range(1f, 4f), Sway = UnityEngine.Random.Range(-0.5f, 0.5f) });
        }

        /// <summary>All of it moved along with the camera and the Knight, from the dark over the bench to the sky.</summary>
        public void Shift(Vector3 by)
        {
            foreach (Drip d in drips) d.R.transform.position += by;
        }

        public void Destroy() { if (root != null) UnityEngine.Object.Destroy(root); }

        private static Sprite soft;

        private static Sprite Soft()
        {
            if (soft != null) return soft;
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - (n - 1) / 2f, y - (n - 1) / 2f).magnitude / (n / 2f);
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, d));
                }
            tex.SetPixels(px);
            tex.Apply();
            soft = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n, 0, SpriteMeshType.FullRect);
            soft.name = "a soft dot";
            return soft;
        }
    }
}
