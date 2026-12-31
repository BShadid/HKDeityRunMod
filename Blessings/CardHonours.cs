using System;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Run;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// A blessing's best win at one difficulty (the user's rules, 0.10.10 and 0.10.12): the blessing menu's slider picks
    /// the difficulty, and a card shows the best run won at exactly that one. It's one run, never several added up, so
    /// whoever wins with everything on at once has more to show than whoever won piece by piece: the most tithes, then
    /// the later run.
    /// </summary>
    internal sealed class BestWin
    {
        public const int Normal = 0, Devout = 1, Zealot = 2;

        public List<TitheDef> Tithes = new List<TitheDef>();   // the ones for any blessing; its own is the difficulty

        /// <summary>The best run won with this blessing at this difficulty, or null. Go Alone ("Alone") has only the one.</summary>
        public static BestWin Of(string deity, int difficulty)
        {
            if (deity == "Alone") difficulty = Normal;
            if (BorrowedLightMod.GS.TestWins > 0) return Pretend(deity, difficulty);
            BestWin best = null;
            foreach (RunRecord r in BorrowedLightMod.GS.RunHistory)
            {
                if (r == null || !r.Won || (r.Deity ?? "Alone") != deity) continue;
                List<string> ids = IdsOf(r);
                if (Math.Max(r.Difficulty, Run.Tithes.DifficultyOf(ids, deity)) != difficulty) continue;
                List<TitheDef> on = Run.Tithes.Menu().Where(t => ids.Contains(t.Id)).ToList();
                if (best == null || on.Count >= best.Tithes.Count) best = new BestWin { Tithes = on };
            }
            return best;
        }

        /// <summary>The tithes a run in the record had on: by id, or by name for runs recorded before 0.10.9.</summary>
        private static List<string> IdsOf(RunRecord r)
        {
            if (r.TitheIds != null && r.TitheIds.Count > 0) return r.TitheIds;
            if (string.IsNullOrEmpty(r.Tithes)) return new List<string>();
            return r.Tithes.Split(',').Select(n => Run.Tithes.All.FirstOrDefault(t => t.Name == n.Trim())?.Id).Where(id => id != null).ToList();
        }

        /// <summary>Dev mode's "Show wins": made-up wins, to look at the menu with. Nothing is recorded.</summary>
        private static BestWin Pretend(string deity, int difficulty)
        {
            List<TitheDef> all = Run.Tithes.Menu();
            BestWin With(int tithes) => new BestWin { Tithes = all.Take(tithes).ToList() };
            if (BorrowedLightMod.GS.TestWins == 1) return With(0);
            if (BorrowedLightMod.GS.TestWins == 2) return With(all.Count);
            switch (deity)   // a mix: fewer the harder it gets
            {
                case "Blade": return With(new[] { 2, 4, all.Count }[difficulty]);
                case "Sage": return difficulty == Devout ? With(0) : null;
                case "Shell": return difficulty < Zealot ? With(difficulty == Normal ? 5 : 2) : null;
                case "Brood": return difficulty < Zealot ? With(3) : null;
                case "Excess": return difficulty == Normal ? With(1) : null;
                case "Alone": return With(4);
                default: return null;
            }
        }
    }

    /// <summary>
    /// The box round what's been won (0.10.10; from 0.10.12 the only sign of a win, by the user's choice): a card's dotted
    /// border closes into a solid line, with a finer one round it, clear of the card and its art. Go Alone's button gets
    /// one too.
    /// </summary>
    internal sealed class WonFrame
    {
        private static readonly Color Pale = new Color(0.93f, 0.94f, 0.97f);
        private readonly GameObject root;

        /// <param name="gap">How far inside the first line the finer one is; below 0, outside it.</param>
        public WonFrame(Transform parent, Vector2 at, Vector2 size, float gap)
        {
            root = new GameObject("Won Frame", typeof(RectTransform));
            root.transform.SetParent(parent, false);
            root.transform.localPosition = at;
            Rect(size, 2.4f);
            Rect(size - Vector2.one * 2f * gap, 1.2f);
            root.SetActive(false);
        }

        public void Show(bool shown) => root.SetActive(shown);

        private void Rect(Vector2 size, float w)
        {
            foreach (int side in new[] { -1, 1 })
            {
                Image across = NewImage("Line", root.transform, null, new Vector2(size.x + w, w));
                across.rectTransform.localPosition = new Vector2(0f, side * size.y / 2f);
                Image down = NewImage("Line", root.transform, null, new Vector2(w, size.y - w));
                down.rectTransform.localPosition = new Vector2(side * size.x / 2f, 0f);
                across.color = down.color = Pale;
            }
        }

        internal static Image NewImage(string name, Transform parent, Sprite sprite, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            img.rectTransform.sizeDelta = size;
            return img;
        }
    }
}
