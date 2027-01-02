using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight
{
    /// <summary>
    /// (0.9.230) A tk2d animation's frames as UI sprites, so the HUD (a UI canvas) can show the game's
    /// animated effects: each frame's atlas region becomes a Sprite, turned upright where the atlas
    /// holds it on its side. <see cref="TkUiAnim"/> plays a clip on a UI Image.
    /// </summary>
    internal static class TkUi
    {
        internal sealed class Frame
        {
            public Sprite Sprite;
            public float Turn;
            /// <summary>The atlas holds most pictures that lie on their side mirrored as well: turned upright, they'd stand on their
            /// heads. Scaling by this first puts them right (0.11.33; <see cref="TkUiAnim"/>'s sparks go without).</summary>
            public Vector3 Scale = Vector3.one;
        }

        private static readonly Dictionary<string, List<Frame>> clips = new Dictionary<string, List<Frame>>();

        public static List<Frame> Frames(tk2dSpriteAnimationClip clip)
        {
            if (clip == null || clip.frames == null) return new List<Frame>();
            string key = clip.name + "#" + clip.GetHashCode();
            if (clips.TryGetValue(key, out var have)) return have;
            var list = new List<Frame>();
            foreach (tk2dSpriteAnimationFrame f in clip.frames)
            {
                Frame fr = null;
                try { fr = Of(f.spriteCollection, f.spriteId); } catch (System.Exception) { }
                if (fr != null) list.Add(fr);
            }
            clips[key] = list;
            return list;
        }

        private static Frame Of(tk2dSpriteCollectionData coll, int id)
        {
            if (coll == null || coll.spriteDefinitions == null || id < 0 || id >= coll.spriteDefinitions.Length) return null;
            tk2dSpriteDefinition def = coll.spriteDefinitions[id];
            Texture2D tex = (def.materialInst != null ? def.materialInst.mainTexture : def.material != null ? def.material.mainTexture : null) as Texture2D;
            if (tex == null || def.uvs == null || def.uvs.Length < 3 || def.positions == null || def.positions.Length != def.uvs.Length) return null;
            float u0 = def.uvs.Min(v => v.x), u1 = def.uvs.Max(v => v.x), v0 = def.uvs.Min(v => v.y), v1 = def.uvs.Max(v => v.y);
            var rect = new Rect(u0 * tex.width, v0 * tex.height, (u1 - u0) * tex.width, (v1 - v0) * tex.height);
            if (rect.width < 1f || rect.height < 1f) return null;
            Sprite s = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            s.name = def.name;
            // Which way the picture's own x axis runs in the atlas: bottom-left corner to bottom-right.
            int bl = 0, br = 0;
            for (int i = 1; i < def.positions.Length; i++)
            {
                Vector3 p = def.positions[i];
                if (p.x + p.y < def.positions[bl].x + def.positions[bl].y) bl = i;
                if (p.x - p.y > def.positions[br].x - def.positions[br].y) br = i;
            }
            Vector2 d = def.uvs[br] - def.uvs[bl];
            float turn = Mathf.Abs(d.x) >= Mathf.Abs(d.y) ? (d.x >= 0 ? 0f : 180f) : (d.y > 0 ? -90f : 90f);
            int tl = 0;
            for (int i = 1; i < def.positions.Length; i++)
                if (def.positions[i].y - def.positions[i].x > def.positions[tl].y - def.positions[tl].x) tl = i;
            Vector2 up = Quaternion.Euler(0f, 0f, turn) * (Vector3)(def.uvs[tl] - def.uvs[bl]);
            bool side = Mathf.Abs(d.x) < Mathf.Abs(d.y);
            return new Frame { Sprite = s, Turn = turn, Scale = up.y >= 0f ? Vector3.one : side ? new Vector3(-1f, 1f, 1f) : new Vector3(1f, -1f, 1f) };
        }
    }

    /// <summary>(0.9.230) A tk2d clip played on a UI Image, looping, at the clip's own speed.</summary>
    internal sealed class TkUiAnim : MonoBehaviour
    {
        public List<TkUi.Frame> Frames;
        public float Fps = 12f;
        public bool Playing = true;
        private Image image;
        private float t;
        private int shown = -1;

        private void Awake() => image = GetComponent<Image>();

        public void ShowFrame(int i)
        {
            if (image == null) image = GetComponent<Image>();
            if (Frames == null || Frames.Count == 0 || image == null) return;
            i = ((i % Frames.Count) + Frames.Count) % Frames.Count;
            if (i == shown) return;
            shown = i;
            image.sprite = Frames[i].Sprite;
            transform.localRotation = Quaternion.Euler(0f, 0f, Frames[i].Turn);
        }

        private void Update()
        {
            if (!Playing || Frames == null || Frames.Count == 0) return;
            t += Time.unscaledDeltaTime;
            ShowFrame(Mathf.FloorToInt(t * Mathf.Max(1f, Fps)));
        }
    }
}
