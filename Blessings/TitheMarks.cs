using System;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Run;
using ItemChanger;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The tithes' marks (0.10.9, the user's idea: like the stake stickers on Balatro's jokers). Each tithe for any
    /// blessing has a small round mark. On the blessing menu those of a card's best win stand beside it (BestWin: one run, not
    /// several added up; 0.10.10); on the Tithes page each has its mark beside its name, bright if it's one of
    /// the focused card's. A blessing's own tithe has none: that's the difficulty, which CardHonours shows. A tithe on only for its
    /// trial in one descent doesn't count.
    /// </summary>
    internal static class TitheMarks
    {
        /// <summary>A tithe's picture: one of ItemChanger's, which are there on the title menu; its tint; how much to enlarge it, for the clear space round it.</summary>
        private sealed class Look
        {
            public string Sprite;
            public Color Tint = Color.white;
            public float Scale = 1f;
        }

        private static readonly Dictionary<string, Look> looks = new Dictionary<string, Look>
        {
            { Tithes.CrackedShell, new Look { Sprite = "ShopIcons.MaskShard", Scale = 1.38f } },
            { Tithes.Brittle, new Look { Sprite = "Charms.23_B", Scale = 1.18f } },                                            // Fragile Heart, broken
            { Tithes.Infected, new Look { Sprite = "ShopIcons.RancidEgg", Tint = new Color(1f, 0.59f, 0.24f) } },
            { Tithes.AscendedDreams, new Look { Sprite = "ShopIcons.Godfinder", Scale = 1.1f } },
            { Tithes.Quota, new Look { Sprite = "ShopIcons.Geo", Scale = 1.17f } },
            { Tithes.Hunt, new Look { Sprite = "ShopIcons.Fireball2", Scale = 1.04f } },                                       // Shade Soul
            { Tithes.Uncontrolled, new Look { Sprite = "ShopIcons.CycloneSlash", Scale = 1.21f } },
        };

        private static Sprite plate;

        /// <summary>The round plate behind each picture: dark, with a pale rim. Made once.</summary>
        private static Sprite Plate()
        {
            if (plate != null) return plate;
            const int n = 128;
            const float outer = n / 2f - 1f, rim = 7f, c = (n - 1) / 2f;
            Color inside = new Color(0.08f, 0.082f, 0.106f), edge = new Color(0.8f, 0.815f, 0.85f);
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    Color p = Color.Lerp(inside, edge, Mathf.Clamp01(r - (outer - rim) + 0.5f));
                    p.a = Mathf.Clamp01(outer - r + 0.5f);
                    px[y * n + x] = p;
                }
            tex.SetPixels(px);
            tex.Apply();
            plate = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            return plate;
        }

        private static readonly Dictionary<string, Sprite> pictures = new Dictionary<string, Sprite>();

        private static Sprite Picture(string id)
        {
            if (pictures.TryGetValue(id, out Sprite had) && had != null) return had;
            Sprite s = null;
            try { if (looks.TryGetValue(id, out Look look)) s = new ItemChangerSprite(look.Sprite).Value; }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"No mark for the tithe {id}: {e.Message}"); }
            pictures[id] = s;
            return s;
        }

        /// <summary>One mark on a page: hidden until it's given a tithe.</summary>
        internal sealed class Mark
        {
            private readonly GameObject root;
            private readonly Image picture;
            private readonly CanvasGroup group;
            private readonly float size;

            public Mark(Transform parent, float size)
            {
                this.size = size;
                root = new GameObject("Tithe Mark", typeof(RectTransform), typeof(CanvasGroup));
                root.transform.SetParent(parent, false);
                group = root.GetComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                group.interactable = false;
                Image back = Add("Plate");
                back.sprite = Plate();
                back.rectTransform.sizeDelta = new Vector2(size, size);
                picture = Add("Picture");
                picture.preserveAspect = true;
                root.SetActive(false);
            }

            private Image Add(string name)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(root.transform, false);
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                return img;
            }

            public void Hide() => root.SetActive(false);

            public void Show(string tithe, Vector2 at, bool bright = true)
            {
                Sprite s = Picture(tithe);
                if (s == null) { Hide(); return; }
                Look look = looks[tithe];
                picture.sprite = s;
                picture.color = look.Tint;
                picture.rectTransform.sizeDelta = Vector2.one * (size * 0.72f * look.Scale);
                root.transform.localPosition = at;
                group.alpha = bright ? 1f : 0.3f;
                root.SetActive(true);
            }
        }

        /// <summary>Lays marks out in a line, from the first one's place on by a step.</summary>
        public static void Lay(List<Mark> marks, List<TitheDef> won, Vector2 first, Vector2 step)
        {
            for (int i = 0; i < marks.Count; i++)
                if (i < won.Count) marks[i].Show(won[i].Id, first + step * i);
                else marks[i].Hide();
        }
    }
}
