using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// The Hollow Knight lying flat after the knockout, in the Pure Vessel's frames ("GG_Hollow_Knight",
    /// "Battle Scene/HK Prime"; the same rig: both stand with their pivot 3.67 above the floor).
    ///
    /// 0.9.274: his atlas is 8192 × 8192, and 0.9.272–0.9.273 copied all of it to recolour a handful of
    /// frames (about 2 s of lag as the fight began). Now each frame needed is cut out on its own: its
    /// rectangle of the atlas is blitted into a small render texture and read back, turned upright from
    /// its tk2d quad (sprites can be stored rotated), recoloured toward the Hollow Knight's near-black (mask
    /// and outlines kept), and made a Unity Sprite with the quad's own pivot and size. After the knockout his
    /// own picture is hidden and a child sprite shows them: one bridging frame (ShellCellKnockoutBridge,
    /// "stun0003", the user's pick from the 0.9.273 screenshots) then "Stun Land" (stun0002 standing,
    /// stun0003, stun0004, stun0005, stun0006, stun0007 lying) at its 12 fps, held on the last.
    /// </summary>
    internal static class KnockoutPose
    {
        private const string Scene = "GG_Hollow_Knight", Path = "Battle Scene/HK Prime";
        internal static tk2dSpriteAnimation Library;
        private static readonly List<(Sprite sprite, float time)> frames = new List<(Sprite, float)>();
        private static bool prepared;

        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (Scene, Path) };

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            if (preloaded == null || !preloaded.TryGetValue(Scene, out var objs) || !objs.TryGetValue(Path, out GameObject pv) || pv == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Knockout: {Scene}/{Path} didn't load; the Hollow Knight lies in his own stun after a knockout");
                return;
            }
            UnityEngine.Object.DontDestroyOnLoad(pv);
            pv.SetActive(false);
            Library = pv.GetComponent<tk2dSpriteAnimator>()?.Library;
            BorrowedLightMod.Instance.Scout($"Knockout: the Pure Vessel's clips kept from {Scene}/{Path}: " +
                (Library != null ? string.Join(", ", Library.clips.Where(c => c != null).Select(c => $"{c.name} {c.frames?.Length ?? 0}f").ToArray()) : "no animator"));
        }

        /// <summary>The frames to show, in order, each with how long it stays (the last is held).</summary>
        private static List<(tk2dSpriteDefinition def, float time)> Wanted()
        {
            var list = new List<(tk2dSpriteDefinition, float)>();
            if (Library == null) return list;
            tk2dSpriteAnimationClip lie = Library.GetClipByName(BorrowedLightMod.GS.ShellCellKnockoutLie ?? "");
            tk2dSpriteAnimationClip lead = string.IsNullOrEmpty(BorrowedLightMod.GS.ShellCellKnockoutLead) ? null : Library.GetClipByName(BorrowedLightMod.GS.ShellCellKnockoutLead);
            tk2dSpriteCollectionData col = lie?.frames?.FirstOrDefault()?.spriteCollection;
            string bridge = BorrowedLightMod.GS.ShellCellKnockoutBridge;
            if (col != null && !string.IsNullOrEmpty(bridge))
            {
                tk2dSpriteDefinition b = col.spriteDefinitions.FirstOrDefault(d => d != null && d.name == bridge);
                if (b != null) list.Add((b, Mathf.Max(0.02f, BorrowedLightMod.GS.ShellCellKnockoutBridgeTime)));
            }
            foreach (tk2dSpriteAnimationClip clip in new[] { lead, lie })
            {
                if (clip?.frames == null) continue;
                float step = 1f / Mathf.Max(1f, clip.fps);
                foreach (tk2dSpriteAnimationFrame f in clip.frames)
                {
                    tk2dSpriteDefinition d = f?.spriteCollection?.spriteDefinitions != null && f.spriteId >= 0 && f.spriteId < f.spriteCollection.spriteDefinitions.Length ? f.spriteCollection.spriteDefinitions[f.spriteId] : null;
                    if (d != null) list.Add((d, step));
                }
            }
            return list;
        }

        /// <summary>Cuts out, turns upright and recolours each frame, one per rendered frame (run as the arena's fight starts).</summary>
        public static IEnumerator Prepare()
        {
            if (prepared || Library == null) yield break;
            prepared = true;
            frames.Clear();
            var started = DateTime.Now;
            var names = new List<string>();
            foreach (var (def, time) in Wanted())
            {
                Sprite s = null;
                try { s = Cut(def); } catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Knockout: couldn't cut {def.name}: {e.Message}"); }
                if (s != null) { frames.Add((s, time)); names.Add(def.name); }
                yield return null;
            }
            BorrowedLightMod.Instance.Log($"Knockout: the Pure Vessel's frames cut out{(BorrowedLightMod.GS.ShellCellKnockoutRecolour ? " and recoloured" : "")}: {string.Join(", ", names.ToArray())} " +
                $"in {(DateTime.Now - started).TotalMilliseconds:0} ms over {names.Count} frames");
        }

        private static Sprite Cut(tk2dSpriteDefinition def)
        {
            Texture tex = def.material != null ? def.material.mainTexture : null;
            if (tex == null || def.positions == null || def.uvs == null || def.positions.Length < 4 || def.uvs.Length < 4) return null;
            int tw = tex.width, th = tex.height;
            float u0 = def.uvs.Min(v => v.x), u1 = def.uvs.Max(v => v.x), v0 = def.uvs.Min(v => v.y), v1 = def.uvs.Max(v => v.y);
            int rx = Mathf.Clamp(Mathf.FloorToInt(u0 * tw), 0, tw - 1), ry = Mathf.Clamp(Mathf.FloorToInt(v0 * th), 0, th - 1);
            int rw = Mathf.Clamp(Mathf.CeilToInt(u1 * tw) - rx, 1, tw - rx), rh = Mathf.Clamp(Mathf.CeilToInt(v1 * th) - ry, 1, th - ry);

            // The atlas rectangle alone, into a small render texture, read back.
            RenderTexture rt = RenderTexture.GetTemporary(rw, rh, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            RenderTexture was = RenderTexture.active;
            Graphics.Blit(tex, rt, new Vector2(rw / (float)tw, rh / (float)th), new Vector2(rx / (float)tw, ry / (float)th));
            RenderTexture.active = rt;
            var block = new Texture2D(rw, rh, TextureFormat.RGBA32, false);
            block.ReadPixels(new Rect(0, 0, rw, rh), 0, 0, false);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            Color[] src = block.GetPixels();
            UnityEngine.Object.Destroy(block);

            // The quad: local positions to atlas uvs, an affine map from three of its corners.
            Vector2 p0 = def.positions[0], p1 = def.positions[1], p2 = def.positions[2];
            Vector2 q0 = def.uvs[0], q1 = def.uvs[1], q2 = def.uvs[2];
            float det = (p1.x - p0.x) * (p2.y - p0.y) - (p2.x - p0.x) * (p1.y - p0.y);
            if (Mathf.Abs(det) < 1e-6f) return null;
            Vector2 dx = ((q1 - q0) * (p2.y - p0.y) - (q2 - q0) * (p1.y - p0.y)) / det;   // d uv / d x
            Vector2 dy = ((q2 - q0) * (p1.x - p0.x) - (q1 - q0) * (p2.x - p0.x)) / det;   // d uv / d y
            float x0 = def.positions.Min(p => p.x), x1 = def.positions.Max(p => p.x), y0 = def.positions.Min(p => p.y), y1 = def.positions.Max(p => p.y);
            bool turned = def.flipped != tk2dSpriteDefinition.FlipMode.None;
            int ow = turned ? rh : rw, oh = turned ? rw : rh;
            var px = new Color[ow * oh];
            for (int oy = 0; oy < oh; oy++)
                for (int ox = 0; ox < ow; ox++)
                {
                    float lx = x0 + (ox + 0.5f) / ow * (x1 - x0), ly = y0 + (oy + 0.5f) / oh * (y1 - y0);
                    Vector2 uv = q0 + dx * (lx - p0.x) + dy * (ly - p0.y);
                    int sx = Mathf.Clamp(Mathf.FloorToInt(uv.x * tw) - rx, 0, rw - 1), sy = Mathf.Clamp(Mathf.FloorToInt(uv.y * th) - ry, 0, rh - 1);
                    px[oy * ow + ox] = src[sy * rw + sx];
                }
            if (BorrowedLightMod.GS.ShellCellKnockoutRecolour) RecolourFrame(px, ow, oh);
            var outTex = new Texture2D(ow, oh, TextureFormat.RGBA32, false) { name = def.name + " (BorrowedLight knockout)", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            outTex.SetPixels(px);
            outTex.Apply(false, true);
            Sprite s = Sprite.Create(outTex, new Rect(0, 0, ow, oh), new Vector2(-x0 / (x1 - x0), -y0 / (y1 - y0)), ow / (x1 - x0), 0, SpriteMeshType.FullRect);
            s.name = def.name;
            return s;
        }

        /// <summary>
        /// One frame's pixels: the mask kept (near-white, and the grey shading inside it: anything light enough
        /// with mostly white round it, 4 px), outlines kept (near black), everything else (his grey cloak and
        /// body) darkened to the Hollow Knight's near-black, a little warm, its shading kept in a narrow range.
        /// </summary>
        private static void RecolourFrame(Color[] px, int w, int h)
        {
            float white = BorrowedLightMod.GS.ShellCellKnockoutMaskWhite;
            var sum = new int[(w + 1) * (h + 1)];   // integral image of the near-white pixels
            for (int y = 0; y < h; y++)
            {
                int row = 0;
                for (int x = 0; x < w; x++)
                {
                    Color c = px[y * w + x];
                    float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                    if (c.a > 0.5f && (c.r + c.g + c.b) / 3f >= white && max - min <= 0.10f) row++;
                    sum[(y + 1) * (w + 1) + x + 1] = sum[y * (w + 1) + x + 1] + row;
                }
            }
            const int R = 4;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    Color c = px[i];
                    if (c.a < 0.02f) continue;
                    float l = (c.r + c.g + c.b) / 3f;
                    if (l < 0.06f) continue;                                         // outlines
                    int xa = Mathf.Max(0, x - R), xb = Mathf.Min(w, x + R + 1), ya = Mathf.Max(0, y - R), yb = Mathf.Min(h, y + R + 1);
                    int n = sum[yb * (w + 1) + xb] - sum[ya * (w + 1) + xb] - sum[yb * (w + 1) + xa] + sum[ya * (w + 1) + xa];
                    if (l > 0.3f && n * 2 >= (xb - xa) * (yb - ya)) continue;       // the mask and its shading
                    float d = 0.05f + Mathf.Pow(l, 1.3f) * Mathf.Max(0f, BorrowedLightMod.GS.ShellCellKnockoutShade);
                    px[i] = new Color(d * 1.06f, d * 1.0f, d * 0.86f, c.a);
                }
        }

        /// <summary>
        /// Shows the frames on the Hollow Knight in place of his own picture; false if none were made. Gives
        /// the world bounds of the last (lying) frame, to stand Hornet clear of him.
        /// </summary>
        public static bool Lie(GameObject hk, out string what, out UnityEngine.Bounds lying)
        {
            what = null; lying = default;
            if (hk == null || frames.Count == 0) return false;
            Renderer own = hk.GetComponent<Renderer>();
            tk2dSpriteAnimator anim = hk.GetComponent<tk2dSpriteAnimator>();
            if (anim != null) anim.Pause();
            var go = new GameObject("BorrowedLight Knockout Pose");
            go.transform.SetParent(hk.transform, false);
            tk2dBaseSprite tk = hk.GetComponent<tk2dBaseSprite>();
            if (tk != null) go.transform.localScale = new Vector3(Mathf.Abs(tk.scale.x), Mathf.Abs(tk.scale.y), 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            if (own != null) { sr.sortingLayerID = own.sortingLayerID; sr.sortingOrder = own.sortingOrder; own.enabled = false; }
            sr.sprite = frames[frames.Count - 1].sprite;
            lying = sr.bounds;
            sr.sprite = frames[0].sprite;
            Player pl = go.AddComponent<Player>();
            pl.sr = sr; pl.own = own;
            what = $"the Pure Vessel's {string.Join(", ", frames.Select(f => f.sprite.name).ToArray())}{(BorrowedLightMod.GS.ShellCellKnockoutRecolour ? ", recoloured" : "")}";
            return true;
        }

        private sealed class Player : MonoBehaviour
        {
            public SpriteRenderer sr;
            public Renderer own;
            private int at;
            private float t;
            private void Update()
            {
                // 0.9.276: drawn where his own picture is drawn now (0.9.275 copied it while the finisher's dark
                // had raised it, so he stayed over the foreground scenery).
                if (own != null && sr != null) { sr.sortingLayerID = own.sortingLayerID; sr.sortingOrder = own.sortingOrder; }
                if (sr == null || at >= frames.Count - 1) return;
                t += Time.deltaTime;
                while (at < frames.Count - 1 && t >= frames[at].time) { t -= frames[at].time; at++; sr.sprite = frames[at].sprite; }
            }
        }
    }
}
