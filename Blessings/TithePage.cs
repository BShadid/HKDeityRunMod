using System;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Run;
using MenuChanger;
using MenuChanger.MenuElements;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Tithes menu (0.9.80), opened from the blessing menu: a toggle for each tithe, for the
    /// next run. A tithe not yet found shows locked, with a hint at where its tablet lies. The list
    /// is every built tithe for any run; the blessings' own come with the blessing menu's Devout
    /// switch instead (pass 3). Choices are kept in the global settings, so the next run's menu
    /// starts as the last one was left.
    /// </summary>
    internal sealed class TithePage
    {
        private const float RowTop = 240f, RowStep = 64f;   // 0.9.233: seven rows (Uncontrolled) clear the description at -250

        public readonly MenuPage Page;
        private readonly Func<string> deity;   // the blessing in focus on the blessing menu
        private readonly List<(TitheDef Def, SmallButton Button)> rows = new List<(TitheDef, SmallButton)>();
        private readonly MenuLabel about, total;
        private GameObject lastSelected;

        public TithePage(MenuPage parent, Func<string> deity)
        {
            this.deity = deity;
            Page = new MenuPage("Borrowed Light Tithes", parent);

            Label("TITHES", 52, new Vector2(0f, 420f), 1200f);
            Label("Harder runs, by choice. Each is found on a tablet in some descent:\ntake up its trial and clear the descent.",
                26, new Vector2(0f, 330f), 1400f).Text.color = new Color(0.75f, 0.75f, 0.8f);

            foreach (TitheDef t in Tithes.Menu())
            {
                var b = new SmallButton(Page, t.Name);
                TitheDef def = t;
                b.OnClick += () => Toggle(def);
                rows.Add((t, b));
            }

            about = Label("", 30, new Vector2(0f, -250f), 1300f);
            total = Label("", 30, new Vector2(0f, -330f), 1200f);
            total.Text.color = new Color(1f, 0.82f, 0.35f);
            Page.backButton.MoveTo(new Vector2(-740f, -440f));   // bottom left, as on the blessing page (0.9.169)

            Page.BeforeHide += () => Run.Hitches.MenuPage(null);
            Page.AfterShow += () =>
            {
                Run.Hitches.MenuPage("the Tithes page");
                Lay();
                SmallButton first = Visible().FirstOrDefault().Button;
                (first?.Button ?? Page.backButton.Button).Select();
            };
            Page.self.AddComponent<Watcher>().Owner = this;
        }

        public static HashSet<string> Chosen => BorrowedLightMod.GS.ChosenTithes;

        /// <summary>
        /// The tithes this run would start with: those chosen and found on the menu, and with Devout
        /// on, the blessing's own if it has been found.
        /// </summary>
        public static HashSet<string> ForRun(string deityId)
        {
            var ids = new HashSet<string>(Tithes.Menu().Where(t => Tithes.Found(t.Id) && Chosen.Contains(t.Id)).Select(t => t.Id));
            TitheDef own = Tithes.DevoutFor(deityId);
            if (own != null) ids.Add(own.Id);
            return ids;
        }

        /// <summary>"Tithes", or "Tithes (2)" with the weight switched on, for the blessing menu's button.</summary>
        public static string ButtonText(string deityId)
        {
            int w = Tithes.Weight(ForRun(deityId));
            return w > 0 ? $"Tithes ({w})" : "Tithes";
        }

        private IEnumerable<(TitheDef Def, SmallButton Button)> Visible() => rows;

        private void Toggle(TitheDef t)
        {
            if (!Tithes.Found(t.Id)) return;   // the hint says where to look
            if (!Chosen.Remove(t.Id)) Chosen.Add(t.Id);
            BorrowedLightMod.Instance.Log($"Tithes menu: {t.Name} {(Chosen.Contains(t.Id) ? "on" : "off")}");
            Refresh();
        }

        /// <summary>Places the rows for the blessing in focus and links them for a controller.</summary>
        private void Lay()
        {
            var shown = Visible().ToList();
            foreach (var (_, b) in rows) b.GameObject.SetActive(false);
            for (int i = 0; i < shown.Count; i++)
            {
                SmallButton b = shown[i].Button;
                b.GameObject.SetActive(true);
                b.MoveTo(new Vector2(0f, RowTop - i * RowStep));
                b.SetNeighbor(Neighbor.Up, i > 0 ? shown[i - 1].Button : Page.backButton);
                b.SetNeighbor(Neighbor.Down, i < shown.Count - 1 ? shown[i + 1].Button : Page.backButton);
            }
            if (shown.Count > 0)
            {
                Page.backButton.SetNeighbor(Neighbor.Up, shown[shown.Count - 1].Button);
                Page.backButton.SetNeighbor(Neighbor.Down, shown[0].Button);
            }
            lastSelected = null;
            Refresh();
        }

        private void Refresh()
        {
            Color gold = new Color(1f, 0.82f, 0.35f), plain = Color.white, dim = new Color(0.55f, 0.55f, 0.6f);
            foreach (var (t, b) in rows)
            {
                bool found = Tithes.Found(t.Id), on = found && Chosen.Contains(t.Id);
                b.Text.text = !found ? "Locked" : $"{t.Name}: {(on ? "On" : "Off")}";
                b.Text.color = !found ? dim : on ? gold : plain;
            }
            int w = Tithes.Weight(ForRun(deity()));
            TitheDef own = Tithes.DevoutFor(deity());
            total.Text.text = w > 0 ? $"Weight {w}: {Tithes.Names(ForRun(deity()))}{(own != null ? $" ({own.Name} by Devout)" : "")}" : "No tithes: the run as it comes";
            Describe(EventSystem.current?.currentSelectedGameObject);
        }

        /// <summary>The line under the list: what the selected tithe does, or where a locked one is found.</summary>
        private void Describe(GameObject selected)
        {
            var row = rows.FirstOrDefault(r => r.Button.GameObject == selected);
            if (row.Def == null) { about.Text.text = ""; return; }
            TitheDef t = row.Def;
            about.Text.text = Tithes.Found(t.Id)
                ? $"<b>{t.Name}</b> (weight {t.Weight}): {t.Text}"
                : $"Not yet found. {t.Hint}";
        }

        private void Tick()
        {
            GameObject now = EventSystem.current?.currentSelectedGameObject;
            if (now == lastSelected) return;
            lastSelected = now;
            Describe(now);
        }

        private MenuLabel Label(string text, int size, Vector2 at, float width)
        {
            var label = new MenuLabel(Page, text, new Vector2(width, size * 3.2f));
            label.GameObject.transform.localPosition = at;
            label.GameObject.transform.localScale = Vector3.one;   // MenuChanger's labels come at 0.7
            label.Text.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            label.Text.fontSize = size;
            label.Text.alignment = TextAnchor.MiddleCenter;
            label.Text.supportRichText = true;
            label.Text.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.Text.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        private sealed class Watcher : MonoBehaviour
        {
            public TithePage Owner;
            private void Update() => Owner?.Tick();
        }
    }
}
