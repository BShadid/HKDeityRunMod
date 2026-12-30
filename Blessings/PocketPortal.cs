using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The pocket bench's looks (0.9.242): the round window onto the other end of the trip, and the
    /// two-layer fade that carries the Knight through it. See <see cref="PocketBench"/> for the trip.
    ///
    /// The window is a picture of the other bench's surroundings, taken with the game's own camera
    /// (so its colour grading is the room's), cut round and set in the world just behind the bench:
    /// the room stays as it is outside the circle. The picture is centred on that bench, so its own
    /// bench sits right behind the one standing here.
    /// </summary>
    internal sealed class PocketPortal : MonoBehaviour
    {
        // ---- Taking a picture of a bench's surroundings ----

        /// <summary>
        /// At the end of this frame: the main camera, moved for one render to centre on
        /// <paramref name="center"/>, renders the room into a texture without the Knight (or
        /// <paramref name="hide"/>); a square of <paramref name="diameter"/> world units around the
        /// centre is cut out round. The screen itself isn't touched.
        /// </summary>
        public static IEnumerator Capture(Vector3 center, float diameter, IEnumerable<GameObject> hide, Action<Sprite> done, string what)
        {
            yield return new WaitForEndOfFrame();
            Sprite sprite = null;
            Camera cam = GameCameras.instance != null ? GameCameras.instance.mainCamera : null;
            if (cam == null) { BorrowedLightMod.Instance.LogWarn($"Pocket bench: no main camera to picture {what} with"); done(null); yield break; }

            var off = new List<Renderer>();
            void HideAll(GameObject go)
            {
                if (go == null) return;
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                    if (r.enabled) { r.enabled = false; off.Add(r); }
            }
            HideAll(HeroController.instance != null ? HeroController.instance.gameObject : null);
            // Whatever rides on the camera (its fade among them): it would be pictured over the room.
            HideAll(GameCameras.instance.cameraFadeFSM != null ? GameCameras.instance.cameraFadeFSM.gameObject : null);
            foreach (Transform child in cam.transform) HideAll(child.gameObject);
            if (hide != null) foreach (GameObject go in hide) HideAll(go);

            Transform ct = cam.transform;
            Vector3 was = ct.position;
            RenderTexture oldTarget = cam.targetTexture, oldActive = RenderTexture.active;
            RenderTexture rt = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            try
            {
                ct.position = new Vector3(center.x, center.y, was.z);
                cam.targetTexture = rt;
                // 0.9.289 (user: the window's Dirtmouth wasn't always centred on the bench): the camera's projection
                // is set as it renders (tk2dCamera resets it each time), so the bench is found on the picture after
                // the render, with the projection actually used, not before it.
                cam.Render();
                Vector3 mid = cam.WorldToScreenPoint(center);
                Vector3 left = cam.WorldToScreenPoint(center - new Vector3(diameter / 2f, 0f, 0f));
                Vector3 right = cam.WorldToScreenPoint(center + new Vector3(diameter / 2f, 0f, 0f));
                int size = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(right.x - left.x)), 16, Mathf.Min(rt.width, rt.height));
                BorrowedLightMod.Instance.Log($"Pocket bench: {what} at ({mid.x:0}, {mid.y:0}) on a {rt.width}x{rt.height} picture (its middle {rt.width / 2}, {rt.height / 2})");
                RenderTexture.active = rt;
                int x0 = Mathf.Clamp(Mathf.RoundToInt(mid.x - size / 2f), 0, rt.width - size);
                int y0 = Mathf.Clamp(Mathf.RoundToInt(mid.y - size / 2f), 0, rt.height - size);
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "BorrowedLight Pocket View" };
                tex.ReadPixels(new Rect(x0, y0, size, size), 0, 0, false);
                CutRound(tex);
                sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / diameter);
                BorrowedLightMod.Instance.Log($"Pocket bench: pictured {what}: {size}x{size} px for {diameter:0.0} units round ({center.x:0.0}, {center.y:0.0}), " +
                    $"the camera {(cam.orthographic ? "flat" : $"at {center.z - was.z:0.0} units, fov {cam.fieldOfView:0.#}")}");
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Pocket bench: couldn't picture {what}: {e.Message}"); }
            finally
            {
                cam.targetTexture = oldTarget;
                RenderTexture.active = oldActive;
                ct.position = was;
                RenderTexture.ReleaseTemporary(rt);
                foreach (Renderer r in off) if (r != null) r.enabled = true;
            }
            done(sprite);
        }

        /// <summary>
        /// (0.9.243) The Knight sitting on <paramref name="bench"/> and nothing else, cut out: a spare camera
        /// with the main camera's settings, centred on <paramref name="center"/>, sees only those two (moved
        /// for one render to an unused layer: the bench's own picture, not its lights or glow, and the
        /// Knight's body, not their effects). It renders twice, over black and over white, and the
        /// difference gives each pixel's coverage, whatever the sprites' shaders write to alpha.
        /// The square is <paramref name="diameter"/> world units, the circle's.
        /// </summary>
        public static IEnumerator CaptureSitter(Vector3 center, float diameter, GameObject bench, GameObject wreck, Action<Texture2D> done)
        {
            yield return new WaitForEndOfFrame();
            Camera main = GameCameras.instance != null ? GameCameras.instance.mainCamera : null;
            HeroController hero = HeroController.instance;
            if (main == null || hero == null || bench == null) { done(null); yield break; }
            const int Layer = 31;
            // 0.9.245: under Heavy Carapace's full load the bench may lie broken: the wreck (every piece) comes too.
            var moved = new List<(GameObject go, int layer)> { (hero.gameObject, hero.gameObject.layer), (bench, bench.layer) };
            if (wreck != null) foreach (Transform t in wreck.GetComponentsInChildren<Transform>(true)) moved.Add((t.gameObject, t.gameObject.layer));
            GameObject camGo = null;
            RenderTexture oldActive = RenderTexture.active;
            RenderTexture rt = RenderTexture.GetTemporary(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
            Texture2D result = null;
            try
            {
                camGo = new GameObject("BorrowedLight Sitter Camera");
                Camera cam = camGo.AddComponent<Camera>();
                cam.CopyFrom(main);
                cam.enabled = false;
                cam.transform.SetPositionAndRotation(new Vector3(center.x, center.y, main.transform.position.z), main.transform.rotation);
                cam.cullingMask = 1 << Layer;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.targetTexture = rt;
                foreach (var m in moved) m.go.layer = Layer;

                Vector3 mid = cam.WorldToScreenPoint(center);
                Vector3 left = cam.WorldToScreenPoint(center - new Vector3(diameter / 2f, 0f, 0f));
                Vector3 right = cam.WorldToScreenPoint(center + new Vector3(diameter / 2f, 0f, 0f));
                int size = Mathf.Clamp(Mathf.RoundToInt(Mathf.Abs(right.x - left.x)), 16, Mathf.Min(rt.width, rt.height));
                int x0 = Mathf.Clamp(Mathf.RoundToInt(mid.x - size / 2f), 0, rt.width - size);
                int y0 = Mathf.Clamp(Mathf.RoundToInt(mid.y - size / 2f), 0, rt.height - size);

                Color32[] Shot(Color bg)
                {
                    cam.backgroundColor = bg;
                    cam.Render();
                    RenderTexture.active = rt;
                    var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
                    t.ReadPixels(new Rect(x0, y0, size, size), 0, 0, false);
                    Color32[] px = t.GetPixels32();
                    Destroy(t);
                    return px;
                }
                Color32[] onBlack = Shot(new Color(0f, 0f, 0f, 1f)), onWhite = Shot(new Color(1f, 1f, 1f, 1f));
                var outPx = new Color32[onBlack.Length];
                int seen = 0;
                for (int i = 0; i < outPx.Length; i++)
                {
                    Color32 b = onBlack[i], w = onWhite[i];
                    // over black: c*a; over white: c*a + (1 - a). So a = 1 - (white - black).
                    float a = 1f - ((w.r - b.r) + (w.g - b.g) + (w.b - b.b)) / (3f * 255f);
                    a = Mathf.Clamp01(a);
                    if (a < 0.004f) { outPx[i] = new Color32(0, 0, 0, 0); continue; }
                    seen++;
                    outPx[i] = new Color32((byte)Mathf.Min(255, b.r / a), (byte)Mathf.Min(255, b.g / a), (byte)Mathf.Min(255, b.b / a), (byte)(a * 255f));
                }
                result = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "BorrowedLight Pocket Sitter" };
                result.SetPixels32(outPx);
                result.Apply(false);
                BorrowedLightMod.Instance.Log($"Pocket bench: the Knight on {bench.name}{(wreck != null ? " (broken)" : "")} cut out: {size}x{size} px, {seen * 100 / Mathf.Max(1, outPx.Length)}% of it drawn");
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Pocket bench: couldn't cut out the Knight on the bench: {e.Message}"); }
            finally
            {
                foreach (var m in moved) if (m.go != null) m.go.layer = m.layer;
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(rt);
                if (camGo != null) Destroy(camGo);
            }
            done(result);
        }

        /// <summary>Round, with a soft edge and a faint pale rim, like light through the opening.</summary>
        private static void CutRound(Texture2D tex)
        {
            int n = tex.width;
            Color32[] px = tex.GetPixels32();
            float r = n / 2f, feather = Mathf.Max(1.5f, n / 160f), rim = Mathf.Max(3f, n / 45f);
            var pale = new Color(1f, 0.97f, 0.88f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = r - Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));   // inside the edge, in pixels
                    int i = y * n + x;
                    if (d <= 0f) { px[i] = new Color32(0, 0, 0, 0); continue; }
                    Color c = px[i];
                    float glow = Mathf.Clamp01(1f - d / rim) * 0.55f;
                    c = Color.Lerp(c, pale, glow);
                    c.a = Mathf.Clamp01(d / feather);
                    px[i] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(false);
        }

        /// <summary>A plain pale disc, for when there's no picture to show.</summary>
        private static Sprite blank;
        private static Sprite Blank()
        {
            if (blank != null) return blank;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(235, 230, 215, 150);
            tex.SetPixels32(px);
            CutRound(tex);
            blank = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return blank;
        }

        // ---- The window in the world ----

        private SpriteRenderer sr;
        private float target = 1f, from = 1f, start, length;
        private Action after;

        /// <summary>
        /// A round window of <paramref name="diameter"/> units centred on <paramref name="center"/>,
        /// drawn at depth <paramref name="z"/> (just behind the bench), showing <paramref name="view"/>.
        /// grow: it opens from nothing.
        /// </summary>
        public static PocketPortal Make(Vector3 center, float z, float diameter, Sprite view, bool grow)
        {
            var go = new GameObject("BorrowedLight Pocket Portal");
            go.transform.position = new Vector3(center.x, center.y, z);
            var p = go.AddComponent<PocketPortal>();
            p.sr = go.AddComponent<SpriteRenderer>();
            p.SetView(view, diameter);
            if (grow) p.Scale(0f, 1f, 0.45f, null);
            return p;
        }

        public void SetView(Sprite view, float diameter)
        {
            sr.sprite = view != null ? view : Blank();
            float w = sr.sprite.bounds.size.x;
            transform.localScale = Vector3.one * (w > 0f ? diameter / w : 1f) * target;
            baseScale = w > 0f ? diameter / w : 1f;
        }

        private float baseScale = 1f;

        /// <summary>Closes behind the Knight, then is gone.</summary>
        public void Close(float seconds) => Scale(1f, 0f, seconds, () => Destroy(gameObject));

        private void Scale(float a, float b, float seconds, Action then)
        {
            from = a; target = b; start = Time.time; length = Mathf.Max(0.01f, seconds); after = then;
            transform.localScale = Vector3.one * baseScale * a;
        }

        private void Update()
        {
            if (after == null && Mathf.Approximately(transform.localScale.x, baseScale * target)) return;
            float t = Mathf.Clamp01((Time.time - start) / length);
            float e = target > from ? 1f - (1f - t) * (1f - t) : t * t;   // eases out opening, in closing
            transform.localScale = Vector3.one * baseScale * Mathf.Lerp(from, target, e);
            if (t >= 1f && after != null) { Action a = after; after = null; a(); }
        }
    }

    /// <summary>
    /// The trip's fade (0.9.242), drawn over everything: outside the circle the screen goes through
    /// black, inside it through white, with the Knight sitting on their bench in front of the white
    /// (0.9.243: a cut-out picture, so the white never hides them). While the room loads the circle
    /// holds still; once the Knight is in the new room it glides across to their new bench (0.9.243;
    /// 0.9.242 jumped there).
    /// </summary>
    internal sealed class PocketFade : MonoBehaviour
    {
        private const int TexSize = 256;
        private const float HoleFraction = 200f / 256f;   // the circle's diameter in its texture: every edge pixel stays solid

        private enum Mode { Track, Frozen, Glide }

        private static PocketFade instance;
        private RawImage outside, inside, sitter;
        private Func<Vector3> centerOf;
        private float worldDiameter;
        private Vector2 center, glideFrom;
        private float diameterPx, glideFromD, glideStart, glideLength;
        private bool placed;
        private Mode mode = Mode.Track;

        private static PocketFade Get()
        {
            if (instance != null) return instance;
            var go = new GameObject("BorrowedLight Pocket Fade");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31000;
            instance = go.AddComponent<PocketFade>();

            instance.outside = MakeImage(go.transform, "Outside", Disc(true));
            RectTransform o = instance.outside.rectTransform;
            o.anchorMin = Vector2.zero; o.anchorMax = Vector2.one; o.offsetMin = o.offsetMax = Vector2.zero;
            instance.outside.color = new Color(0f, 0f, 0f, 0f);

            instance.inside = MakeImage(go.transform, "Inside", Disc(false));
            instance.sitter = MakeImage(go.transform, "Sitter", null);
            foreach (RawImage img in new[] { instance.inside, instance.sitter })
            {
                RectTransform r = img.rectTransform;
                r.anchorMin = r.anchorMax = Vector2.zero;
                r.pivot = new Vector2(0.5f, 0.5f);
            }
            instance.inside.color = new Color(1f, 1f, 1f, 0f);
            instance.sitter.color = new Color(1f, 1f, 1f, 0f);
            return instance;
        }

        private static RawImage MakeImage(Transform parent, string name, Texture2D tex)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>The circle (inside: white where the circle is) or its surround (outside: solid around a hole), sharing one edge.</summary>
        private static Texture2D Disc(bool hole)
        {
            var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[TexSize * TexSize];
            float r = TexSize * HoleFraction / 2f, c = TexSize / 2f;
            for (int y = 0; y < TexSize; y++)
                for (int x = 0; x < TexSize; x++)
                {
                    float d = r - Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c));
                    float a = Mathf.Clamp01(d / 2f + 0.5f);   // two pixels of soft edge
                    if (hole) a = 1f - a;
                    px[y * TexSize + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            return tex;
        }

        /// <summary>The circle sits on this point (a bench's middle), <paramref name="diameter"/> world units across, and follows it.</summary>
        public static void Follow(Func<Vector3> point, float diameter)
        {
            PocketFade f = Get();
            f.centerOf = point;
            f.worldDiameter = diameter;
            f.mode = Mode.Track;
        }

        /// <summary>The Knight on their bench, cut out: shown in front of the white, the size of the circle (null: none).</summary>
        public static void SetSitter(Texture2D picture)
        {
            PocketFade f = Get();
            if (f.sitter.texture is Texture2D old && old != null && old != picture) Destroy(old);
            f.sitter.texture = picture;
            f.sitter.enabled = picture != null;
        }

        /// <summary>Both layers to opaque (black outside, white inside) over this long; then the circle holds still for the load.</summary>
        public static IEnumerator Cover(float seconds)
        {
            PocketFade f = Get();
            f.placed = false;
            f.mode = Mode.Track;
            yield return f.Run(0f, 1f, seconds);
            f.mode = Mode.Frozen;
        }

        /// <summary>The circle (still covering) glides from where it holds to this point over this long, then follows it.</summary>
        public static IEnumerator Glide(Func<Vector3> point, float diameter, float seconds)
        {
            PocketFade f = Get();
            f.centerOf = point;
            f.worldDiameter = diameter;
            f.glideFrom = f.center;
            f.glideFromD = f.diameterPx;
            f.glideStart = Time.unscaledTime;
            f.glideLength = Mathf.Max(0.01f, seconds);
            f.mode = Mode.Glide;
            while (f.mode == Mode.Glide) yield return null;
        }

        /// <summary>Both layers clear again.</summary>
        public static IEnumerator Reveal(float seconds) { yield return Get().Run(1f, 0f, seconds); }

        /// <summary>Gone at once (a load, a failed trip).</summary>
        public static void Clear()
        {
            if (instance == null) return;
            instance.outside.color = new Color(0f, 0f, 0f, 0f);
            instance.inside.color = new Color(1f, 1f, 1f, 0f);
            instance.sitter.color = new Color(1f, 1f, 1f, 0f);
            instance.mode = Mode.Track;
        }

        private IEnumerator Run(float a, float b, float seconds)
        {
            seconds = Mathf.Max(0.05f, seconds);
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                Set(Mathf.SmoothStep(a, b, t / seconds));
                yield return null;
            }
            Set(b);
        }

        private void Set(float e)
        {
            outside.color = new Color(0f, 0f, 0f, e);
            inside.color = new Color(1f, 1f, 1f, e);
            sitter.color = new Color(1f, 1f, 1f, e);
        }

        /// <summary>Where the followed point is on screen now, and the circle's size there; false if it can't be seen.</summary>
        private bool Target(out Vector2 at, out float d)
        {
            at = center; d = diameterPx;
            Camera cam = GameCameras.instance != null ? GameCameras.instance.mainCamera : null;
            if (cam == null || centerOf == null) return false;
            try
            {
                Vector3 w = centerOf();
                Vector3 s = cam.WorldToScreenPoint(w);
                Vector3 s2 = cam.WorldToScreenPoint(w + new Vector3(worldDiameter / 2f, 0f, 0f));
                if (s.z <= 0f) return false;
                at = new Vector2(s.x, s.y);
                d = Mathf.Max(8f, Mathf.Abs(s2.x - s.x) * 2f);
                return true;
            }
            catch (Exception) { return false; }   // the bench went with its room
        }

        private void LateUpdate()
        {
            if (outside == null || (outside.color.a <= 0f && inside.color.a <= 0f)) return;
            if (mode != Mode.Frozen && Target(out Vector2 at, out float d))
            {
                if (mode == Mode.Glide && placed)
                {
                    float t = Mathf.Clamp01((Time.unscaledTime - glideStart) / glideLength);
                    float e = Mathf.SmoothStep(0f, 1f, t);
                    center = Vector2.Lerp(glideFrom, at, e);
                    diameterPx = Mathf.Lerp(glideFromD, d, e);
                    if (t >= 1f) mode = Mode.Track;
                }
                else { center = at; diameterPx = d; if (mode == Mode.Glide) mode = Mode.Track; }
                placed = true;
            }
            else if (mode == Mode.Glide && Time.unscaledTime - glideStart > glideLength + 2f) mode = Mode.Track;   // never seen: don't hold the trip
            if (!placed) { center = new Vector2(Screen.width / 2f, Screen.height / 2f); diameterPx = Screen.height / 3f; placed = true; }

            // Outside: the hole's texture stretched over the whole screen; Clamp carries its solid edge out.
            float du = HoleFraction / Mathf.Max(1f, diameterPx);
            outside.uvRect = new Rect(0.5f - center.x * du, 0.5f - center.y * du, Screen.width * du, Screen.height * du);
            RectTransform i = inside.rectTransform;
            i.anchoredPosition = center;
            i.sizeDelta = Vector2.one * diameterPx / HoleFraction;
            RectTransform k = sitter.rectTransform;
            k.anchoredPosition = center;
            k.sizeDelta = Vector2.one * diameterPx;   // the cut-out is the circle's square
        }
    }
}
