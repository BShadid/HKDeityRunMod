using System;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Run;
using ItemChanger;
using ItemChanger.Internal;
using ItemChanger.UIDefs;
using MenuChanger;
using MenuChanger.Extensions;
using MenuChanger.MenuElements;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The blessing menu, after choosing Borrowed Light on the play mode menu: a row of deity cards with
    /// the one in focus in the center. Left and right slide every card one slot over, wrapping
    /// around, to bring the next deity to the center. Confirming the centered card starts the run
    /// with that blessing; Go Alone, bottom right, starts it with none. The logo below the row,
    /// selected or hovered, shows what a Borrowed Light run is. Under the row, a details panel tells what the
    /// focused deity changes (0.9.50; see ShowDetails).
    ///
    /// Seven slots are drawn, from three left of center to three right. Each shows the deity that
    /// many places from the focus, so with six deities the same card can show at both edges.
    /// Cycling hands every slot its neighbour's deity and then slides the row from one slot over
    /// back to rest, so it reads as the cards moving.
    /// </summary>
    internal sealed class DeitySelectPage
    {
        private const int SideSlots = 3;
        private const float Spacing = 310f;       // between card centers
        // 0.9.50: the row moved up to make room for the details panel under it.
        // 0.9.51: the cards at 0.8 of their drawn size (they were mostly empty), leaving the
        // panel room to breathe and clear of the logo.
        private const float CardW = 224f, CardH = 352f;
        private const float CardY = 222f;         // card center
        private const float TitleY = 445f;
        private const float FlavorY = 20f;
        // 0.10.11: 350 tall, was 320: the Shell's five lines with Devout on ran into the challenges.
        private const float DetailsY = -197f;     // the details panel's center
        private const float DetailsW = 1240f, DetailsH = 350f;
        private const float LogoY = -445f;
        private const float LogoScale = 0.55f;    // of the BigButton's own size
        // 0.10.13 (user): the difficulty and the Tithes a line's height clear of Back and Go Alone (they were at -370). That puts
        // them beside the details panel, so both columns are further out (they were at 740): the selection arrows crossed its edge.
        private const float ColumnX = 772f, ChoicesY = -300f;
        private const float SideAlpha = 0.4f;
        private const float SideScale = 0.92f;
        private const float SlideSharpness = 14f; // higher: snappier slide

        public readonly MenuPage Page;
        private readonly Action<string> start;
        private readonly SpriteManager sprites;
        private readonly List<Deity> deities = DeityTable.Cards;
        private readonly List<Slot> slots = new List<Slot>();
        private readonly SmallButton focusButton;     // the centered card's title: selectable, confirms
        private readonly BigButton about;             // the logo: select or hover it to read what a Borrowed Light run is
        private readonly SmallButton goAlone;
        private readonly SmallButton tithesButton;    // above Go Alone: opens the Tithes menu (0.9.80)
        private readonly DifficultySlider slider;     // above Back: the run's difficulty, and whose wins the cards show (0.10.12)
        private readonly WonFrame goneAlone;          // round Go Alone once it's been won
        private readonly TithePage tithePage;
        private readonly BumperTease tease;           // hold a bumper and see (0.10.15)
        private GameObject aboutPanel;
        private CanvasGroup focusGroup;
        private float aboutAlpha;                     // fades the panel in and the cards out
        private Behaviour modList;                    // the Modding API's version list, hidden on this page
        private int focus;
        private float offset;                         // slide still to go, in canvas units

        private sealed class Slot
        {
            public int K;                             // places from the center: -3..3
            public GameObject Root;
            public RectTransform Rt;
            public CanvasGroup Group;
            public Image Frame, Icon, Lock;
            public MenuLabel Title, Flavor;
            public WonFrame Won;                      // the box: won at the difficulty on the slider (0.10.12)
            public List<TitheMarks.Mark> Marks = new List<TitheMarks.Mark>();   // that win's tithes (0.10.9)
        }

        public DeitySelectPage(MenuPage modeMenu, SpriteManager sprites, Action<string> start)
        {
            this.sprites = sprites;
            this.start = start;
            Page = new MenuPage("Borrowed Light Blessing", modeMenu);

            for (int k = -SideSlots; k <= SideSlots; k++) slots.Add(MakeSlot(k));

            focusButton = new SmallButton(Page, "");
            focusButton.MoveTo(new Vector2(0f, TitleY));
            focusButton.OnClick += ConfirmFocus;

            // The logo: not a control, but the way to read what a Borrowed Light run is.
            about = new BigButton(Page, sprites.GetSprite("logo"));
            about.MoveTo(new Vector2(0f, LogoY));
            about.GameObject.transform.localScale *= LogoScale;
            // With the mouse (0.9.55; see MouseAbout): hovering the logo opens the panel, clicking
            // the logo toggles it, holding the click keeps it open until let go, and the pointer
            // leaving the area round the panel and the logo closes it. A controller works by
            // selection, as before.
            var press = about.GameObject.AddComponent<LogoPointer>();
            press.Entered = () => { mouseMode = true; if (!mouseOpen) OpenByMouse(); };
            press.Pressed = () =>
            {
                mouseMode = true;
                wasOpenAtPress = mouseOpen;
                pressedAt = Time.unscaledTime;
                held = true;
                if (!mouseOpen) OpenByMouse();
            };
            press.Released = () =>
            {
                if (!held) return;
                held = false;
                bool long_ = Time.unscaledTime - pressedAt >= HoldSeconds;
                // A hold closes on letting go, wherever the pointer is. A click toggles.
                if (long_ || wasOpenAtPress) CloseByMouse(long_ ? "hold let go" : "clicked");
            };
            BuildDetailsPanel();
            BuildAboutPanel();

            goAlone = new SmallButton(Page, "Go Alone");
            goAlone.MoveTo(new Vector2(ColumnX, -440f));
            goAlone.OnClick += () => { if (!Reading && breakingSince < 0f) start("Alone"); };
            goneAlone = new WonFrame(Page.self.transform, new Vector2(ColumnX, -438f), new Vector2(184f, 54f), 5f);

            Page.backButton.MoveTo(new Vector2(-ColumnX, -440f));

            // Tithes (0.9.80): harder runs, by choice. Above Go Alone, with the run's other choices.
            tithePage = new TithePage(Page, () => DeityAt(0).Id);
            tithesButton = new SmallButton(Page, "Tithes");
            tithesButton.MoveTo(new Vector2(ColumnX, ChoicesY));
            tithesButton.OnClick += () => toTithes = true;
            tithesButton.AddHideAndShowEvent(Page, tithePage.Page);

            // The difficulty (0.10.12, user): on the left, across from the Tithes, above Back. It was a
            // switch for Devout alone, above the Tithes. Shown from the start since 0.10.14: a locked one can be forced.
            slider = new DifficultySlider(Page, Label(Page.self.transform, new Vector2(300f, 34f), 22, Vector2.zero), new Vector2(-ColumnX, ChoicesY), Refresh, () => Reading || breakingSince >= 0f);

            // Navigation by hand: left and right on the centered card cycle the row (see Tick),
            // so it has no left or right neighbour. Down from it is the logo.
            focusButton.SetNeighbor(Neighbor.Down, about);
            focusButton.SetNeighbor(Neighbor.Up, about);
            about.SetNeighbor(Neighbor.Up, focusButton);
            about.SetNeighbor(Neighbor.Down, focusButton);
            about.SetNeighbor(Neighbor.Left, Page.backButton);
            about.SetNeighbor(Neighbor.Right, goAlone);
            goAlone.SetNeighbor(Neighbor.Up, tithesButton);
            tithesButton.SetNeighbor(Neighbor.Down, goAlone);
            tithesButton.SetNeighbor(Neighbor.Up, focusButton);
            tithesButton.SetNeighbor(Neighbor.Left, about);
            tithesButton.SetNeighbor(Neighbor.Right, Page.backButton);
            // Left and right move the slider while it's selected (DifficultySlider.Tick), so it has no neighbour there either.
            slider.Button.SetNeighbor(Neighbor.Up, focusButton);
            slider.Button.SetNeighbor(Neighbor.Down, Page.backButton);
            goAlone.SetNeighbor(Neighbor.Down, focusButton);
            goAlone.SetNeighbor(Neighbor.Left, about);
            goAlone.SetNeighbor(Neighbor.Right, Page.backButton);
            Page.backButton.SetNeighbor(Neighbor.Up, slider.Button);
            Page.backButton.SetNeighbor(Neighbor.Down, focusButton);
            Page.backButton.SetNeighbor(Neighbor.Right, about);
            Page.backButton.SetNeighbor(Neighbor.Left, goAlone);

            // 0.9.298 (user: audio stutters here): the menu picks Back as the page shows and we pick another at once: two
            // selection sounds on top of the button's own. What we or the menu pick, not the player, makes none.
            Page.BeforeShow += () => { Page.backButton.Button.DontPlaySelectSound = true; };
            Page.AfterShow += () =>
            {
                Run.Hitches.MenuPage("the blessing menu");
                offset = 0f;
                aboutAlpha = 0f;
                Tithes.Forced = null;
                mouseOpen = false;
                held = false;
                aboutAway = false;
                Refresh();
                Layout();
                // 0.9.295 (user): a new run's page opens on the logo, so what a Borrowed Light run is shows first;
                // back from the Tithes, on the cards. The mouse takes over once it moves (MouseAbout).
                bool back = toTithes;
                toTithes = false;
                mouseMode = false;
                lastMouse = MousePosition();
                if (back) Pick(focusButton.Button);
                else { Pick(about.Button); openOnLogo = Time.unscaledTime + 0.25f; }
                ShowModList(false);
            };
            Page.BeforeHide += () => { breakingSince = -1f; tease.Leave(); if (flash != null) flash.color = Color.clear; ShowModList(true); Run.Hitches.MenuPage(null); };

            Carousel carousel = Page.self.AddComponent<Carousel>();
            carousel.Owner = this;
            tease = new BumperTease(Page.self.transform, carousel, Label(Page.self.transform, new Vector2(300f, 90f), 22, new Vector2(-ColumnX, 480f)), new Vector2(0f, CardY), new Vector2(CardW, CardH));
            Refresh();
            Layout();
        }

        private Slot MakeSlot(int k)
        {
            var s = new Slot { K = k };
            s.Root = new GameObject($"Deity Card {k}");
            s.Root.transform.SetParent(Page.self.transform, false);
            s.Rt = s.Root.AddComponent<RectTransform>();
            s.Rt.sizeDelta = new Vector2(CardW, CardH);
            s.Group = s.Root.AddComponent<CanvasGroup>();

            s.Frame = NewImage("Frame", s.Root.transform, "card", new Vector2(CardW, CardH));
            // Clicking a side card brings it to the center; clicking the centered card confirms it.
            s.Root.AddComponent<CardClick>().OnClicked = () =>
            {
                if (Reading) return;   // the About panel is open over the cards
                if (s.K == 0) ConfirmFocus(); else Cycle(s.K);
            };

            s.Icon = NewImage("Icon", s.Root.transform, null, new Vector2(136f, 136f));
            s.Icon.preserveAspect = true;
            s.Icon.raycastTarget = false;
            s.Lock = NewImage("Lock", s.Root.transform, "lock", new Vector2(72f, 88f));
            s.Lock.raycastTarget = false;

            s.Won = new WonFrame(s.Root.transform, Vector2.zero, new Vector2(CardW - 12f, CardH - 12f), -11f);   // over the dots, and 5 outside the card
            for (int i = 0; i < 7; i++) s.Marks.Add(new TitheMarks.Mark(s.Root.transform, 38f));
            s.Title = Label(s.Root.transform, new Vector2(300f, 60f), 34, new Vector2(0f, TitleY - CardY));
            s.Flavor = Label(s.Root.transform, new Vector2(300f, 60f), 26, new Vector2(0f, FlavorY - CardY));
            return s;
        }

        private MenuLabel Label(Transform parent, Vector2 size, int fontSize, Vector2 at)
        {
            var label = new MenuLabel(Page, "", size);
            label.GameObject.transform.SetParent(parent, false);
            label.GameObject.transform.localPosition = at;
            label.GameObject.transform.localScale = Vector3.one;   // MenuChanger's labels come at 0.7
            // Position by the center: MenuChanger's text boxes hang from their top edge.
            label.Text.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            label.Text.fontSize = fontSize;
            label.Text.alignment = TextAnchor.MiddleCenter;
            label.Text.supportRichText = true;
            label.Text.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.Text.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        private Image NewImage(string name, Transform parent, string sprite, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            if (sprite != null) img.sprite = sprites.GetSprite(sprite);
            img.rectTransform.sizeDelta = size;
            return img;
        }

        /// <summary>What a Borrowed Light run is, for a player about to pick a blessing. No spoilers.</summary>
        private const string AboutTitle = "BORROWED LIGHT";
        private const string AboutText =
            "Hallownest has been rearranged. Each time you drop down the well in Dirtmouth, its rooms join into " +
            "a path you have never walked, ending at a guardian who bars the way home.\n\n" +
            "Every descent hides a new ability somewhere along the way. Passages you can't yet cross keep " +
            "their rewards for those who come back for them.\n\n" +
            "Charms are found, offered and chosen as you go, and your blessing decides which come cheap and " +
            "which come dear. Build around it, or in spite of it.\n\n" +
            "Some of Hallownest's folk are lost down there. Find them on your travels and send them home: " +
            "back in Dirtmouth, they will help you in return.\n\n" +
            "Rest in Dirtmouth between descents. You have one life.";

        /// <summary>The way out of a softlock (0.9.56), at the foot of the About text.</summary>
        private const string AboutFootnote =
            "Stuck? Hold Dream Nail + Up to re-enter the room the way you came in (not in a guardian's arena), " +
            "or Save and Quit to wake in Dirtmouth and start the descent over.";

        private const float AboutY = -77f;    // the panel's center: its foot just above the logo (0.9.60: 610 tall, was 520 at -122)
        private CanvasGroup aboutGroup;
        private Vector2 lastMouse;

        // ---- The About panel with the mouse (0.9.55) ----

        private const float HoldSeconds = 0.35f;   // a press at least this long is a hold, not a click
        // The area the pointer may roam with the panel open, in the page's units: from the bottom of
        // the screen up to just over the panel's top, a little wider than it each side.
        private const float ZoneHalfWidth = 632f, ZoneTop = 340f;
        private bool toTithes;           // the Tithes page was opened from here (0.9.295)
        private float openOnLogo;        // until then, the menu's own first choice (Back) is moved to the logo (0.9.295)
        private bool mouseMode;          // the mouse was the last thing used; a controller press clears it
        private bool mouseOpen;          // the panel is open by the mouse
        private bool held, wasOpenAtPress;
        private float pressedAt;
        // The triggers put the description away with the cursor still on the logo (0.10.15): it stays away until the
        // cursor has left the logo, or the mouse asks for it.
        private bool aboutAway;

        private void OpenByMouse() { mouseOpen = true; aboutAway = false; }

        private void CloseByMouse(string why)
        {
            mouseOpen = false;
            held = false;
            if (AboutSelected) focusButton.Button.Select();   // nothing behind it stays blocked
        }

        /// <summary>The pointer is in the area round the panel and the logo.</summary>
        private bool PointerInZone()
        {
            RectTransform page = Page.self.transform as RectTransform;
            if (page == null) return true;
            Canvas canvas = page.GetComponentInParent<Canvas>();
            Camera cam = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(page, MousePosition(), cam, out Vector2 at)) return true;
            return Mathf.Abs(at.x) <= ZoneHalfWidth && at.y <= ZoneTop;
        }

        /// <summary>The mouse's side of the panel: which device is in use, and the area it may roam.</summary>
        private void MouseAbout()
        {
            Vector2 mouse = MousePosition();
            if (mouse != lastMouse)
            {
                lastMouse = mouse;
                if (!mouseMode)
                {
                    // Taking up the mouse: the panel stays as it was if the pointer is in the area.
                    mouseMode = true;
                    mouseOpen = AboutSelected && !aboutAway && PointerInZone();
                    if (!mouseOpen && AboutSelected) focusButton.Button.Select();   // 0.9.295: the page opens on the logo
                }
            }
            HeroActions a = InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;
            if (a != null && (a.up.WasPressed || a.down.WasPressed || a.left.WasPressed || a.right.WasPressed))
            {
                // A controller (or the keyboard): back to selection, as it always worked.
                mouseMode = false;
                mouseOpen = false;
                held = false;
            }
            if (mouseMode && mouseOpen && !held && !PointerInZone()) CloseByMouse("left the area");
        }

        /// <summary>The panel is wanted open: by the mouse in mouse mode, by selection otherwise.</summary>
        private bool AboutWanted => mouseMode ? mouseOpen : AboutSelected && !aboutAway;

        /// <summary>
        /// Where the mouse is, through the UI's own input module (the project doesn't reference
        /// Unity's input module, where Input lives; 0.9.54 didn't build).
        /// </summary>
        private static Vector2 MousePosition()
        {
            BaseInputModule module = EventSystem.current != null ? EventSystem.current.currentInputModule : null;
            return module != null && module.input != null ? module.input.mousePosition : Vector2.zero;
        }

        private void BuildAboutPanel()
        {
            aboutPanel = new GameObject("About Borrowed Light");
            aboutPanel.transform.SetParent(Page.self.transform, false);
            // Just above the logo it opens from (0.9.54; it stood over the cards before).
            aboutPanel.AddComponent<RectTransform>().localPosition = new Vector2(0f, AboutY);
            CanvasGroup group = aboutGroup = aboutPanel.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 0f;

            Image back = NewImage("Panel", aboutPanel.transform, "about_panel", new Vector2(1040f, 610f));
            back.raycastTarget = false;
            MenuLabel title = Label(aboutPanel.transform, new Vector2(960f, 60f), 40, new Vector2(0f, 250f));
            title.Text.text = AboutTitle;
            MenuLabel body = Label(aboutPanel.transform, new Vector2(920f, 430f), 27, new Vector2(0f, -5f));
            body.Text.text = AboutText;
            MenuLabel foot = Label(aboutPanel.transform, new Vector2(920f, 60f), 22, new Vector2(0f, -250f));
            foot.Text.text = AboutFootnote;
            foot.Text.color = new Color(0.66f, 0.66f, 0.69f);
        }

        // ---- The details panel (0.9.50) ----
        //
        // Under the row, for the focused deity (or Go Alone, while its button is selected): which
        // charms it makes cheaper and dearer, as rows of the charms' own icons with the new cost
        // under each; what else it does; and what its two challenges can earn, in a few words.
        // The cards themselves keep only their name, icon and motto.

        private const int MaxIcons = 16;
        private const float IconSize = 46f, IconStep = 58f;
        private static readonly Color Weak = new Color(0.88f, 0.32f, 0.29f);
        private const string WeakHex = "#e0524a";

        private sealed class IconRow
        {
            public MenuLabel Heading;
            public readonly List<Image> Icons = new List<Image>();
            public readonly List<MenuLabel> Costs = new List<MenuLabel>();
            public GameObject Root;
        }

        private GameObject detailsPanel;
        private CanvasGroup detailsGroup;
        private IconRow cheaper, dearer;
        private MenuLabel detailsText, leftFavor, rightFavor;
        private readonly List<TitheMarks.Mark> aloneMarks = new List<TitheMarks.Mark>();   // Go Alone has no card: its marks are in the panel
        private bool showingAlone;

        private void BuildDetailsPanel()
        {
            detailsPanel = new GameObject("Deity Details");
            detailsPanel.transform.SetParent(Page.self.transform, false);
            detailsPanel.AddComponent<RectTransform>().localPosition = new Vector2(0f, DetailsY);
            detailsGroup = detailsPanel.AddComponent<CanvasGroup>();
            detailsGroup.blocksRaycasts = false;

            // A dark plate with a thin pale frame, like the rules boxes the cards had.
            Image plate = NewImage("Plate", detailsPanel.transform, null, new Vector2(DetailsW, DetailsH));
            plate.color = new Color(0.05f, 0.05f, 0.07f, 0.72f);
            plate.raycastTarget = false;
            foreach (var (at, size) in new[]
            {
                (new Vector2(0f, DetailsH / 2f), new Vector2(DetailsW, 2f)), (new Vector2(0f, -DetailsH / 2f), new Vector2(DetailsW, 2f)),
                (new Vector2(-DetailsW / 2f, 0f), new Vector2(2f, DetailsH)), (new Vector2(DetailsW / 2f, 0f), new Vector2(2f, DetailsH)),
            })
            {
                Image edge = NewImage("Edge", detailsPanel.transform, null, size);
                edge.color = new Color(0.85f, 0.85f, 0.88f, 0.55f);
                edge.raycastTarget = false;
                edge.rectTransform.localPosition = at;
            }

            // Cheaper on the left half, Dearer on the right, each a heading over its icons.
            cheaper = MakeRow("Cheaper", Color.white, -DetailsW / 4f);
            dearer = MakeRow("Dearer", Weak, DetailsW / 4f);
            Image divider = NewImage("Divider", detailsPanel.transform, null, new Vector2(2f, 110f));
            divider.color = new Color(0.85f, 0.85f, 0.88f, 0.25f);
            divider.raycastTarget = false;
            divider.rectTransform.localPosition = new Vector2(0f, RowsY);
            rowsDivider = divider.gameObject;
            // No text smaller than the randomizer's own menu (about 21): 0.9.51's 15-19 was too small.
            detailsText = Label(detailsPanel.transform, new Vector2(DetailsW - 60f, 70f), 22, Vector2.zero);
            for (int i = 0; i < 7; i++) aloneMarks.Add(new TitheMarks.Mark(detailsPanel.transform, 46f));
            leftFavor = Label(detailsPanel.transform, new Vector2(DetailsW / 2f - 12f, 60f), 22, Vector2.zero);
            rightFavor = Label(detailsPanel.transform, new Vector2(DetailsW / 2f - 12f, 60f), 22, Vector2.zero);
        }

        private const float RowsY = DetailsH / 2f - 70f;   // the icon rows' middle
        private const float ColumnW = DetailsW / 2f - 40f;
        private GameObject rowsDivider;

        private IconRow MakeRow(string heading, Color colour, float x)
        {
            var row = new IconRow { Root = new GameObject($"{heading} Row") };
            row.Root.transform.SetParent(detailsPanel.transform, false);
            row.Root.AddComponent<RectTransform>().localPosition = new Vector2(x, RowsY);
            row.Heading = Label(row.Root.transform, new Vector2(200f, 34f), 22, new Vector2(0f, 38f));
            row.Heading.Text.text = heading;
            row.Heading.Text.color = colour;
            for (int i = 0; i < MaxIcons; i++)
            {
                Image icon = NewImage("Charm", row.Root.transform, null, new Vector2(IconSize, IconSize));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.rectTransform.localPosition = new Vector2(0f, 0f);
                row.Icons.Add(icon);
                MenuLabel cost = Label(row.Root.transform, new Vector2(IconStep, 26f), 20, new Vector2(0f, -36f));
                cost.Text.color = colour;
                row.Costs.Add(cost);
            }
            return row;
        }

        /// <summary>Fills a row with charms and their costs (old -> new); hides it when there are none.</summary>
        private static void FillRow(IconRow row, List<(string Item, int From, int To)> charms)
        {
            row.Root.SetActive(charms.Count > 0);
            // Centred in its half; closer together and smaller when there are many (The Many's 14).
            float step = Mathf.Min(IconStep, ColumnW / Mathf.Max(1, charms.Count));
            float size = Mathf.Min(IconSize, step - 6f);
            float left = -step * (charms.Count - 1) / 2f;
            for (int i = 0; i < MaxIcons; i++)
            {
                bool shown = i < charms.Count;
                row.Icons[i].gameObject.SetActive(shown);
                row.Costs[i].GameObject.SetActive(shown);
                if (!shown) continue;
                float x = left + i * step;
                row.Icons[i].rectTransform.localPosition = new Vector2(x, 0f);
                row.Icons[i].rectTransform.sizeDelta = new Vector2(size, size);
                row.Costs[i].GameObject.transform.localPosition = new Vector2(x, -36f);
                row.Icons[i].sprite = CharmSprite(charms[i].Item);
                row.Costs[i].Text.text = $"{charms[i].From}\u2192{charms[i].To}";
            }
        }

        private void ShowDetails(Deity d)
        {
            if (detailsPanel == null || d == null) return;
            showingAlone = d.Id == "Alone";
            BestWin aloneWin = showingAlone ? BestWin.Of("Alone", BestWin.Normal) : null;
            TitheMarks.Lay(aloneMarks, aloneWin?.Tithes ?? new List<TitheDef>(), new Vector2(-26f * ((aloneWin?.Tithes.Count ?? 1) - 1), -DetailsH / 2f + 38f), new Vector2(52f, 0f));

            if (d.IsLocked)
            {
                FillRow(cheaper, new List<(string, int, int)>());
                FillRow(dearer, new List<(string, int, int)>());
                rowsDivider.SetActive(false);
                Place(detailsText, 20f, "Finish a run to unlock this deity.");
                Place(leftFavor, -80f, "");
                Place(rightFavor, -80f, "");
                return;
            }

            // Each charm's cost under this deity, against the base game's (before any favor).
            var down = new List<(string, int, int)>();
            var up = new List<(string, int, int)>();
            if (!showingAlone)
                foreach (var c in DeityTable.BaseCharms)
                {
                    int now = DeityTable.Cost(d, c.Number, c.Cost, false);
                    if (now < c.Cost) down.Add((c.Item, c.Cost, now));
                    else if (now > c.Cost) up.Add((c.Item, c.Cost, now));
                }

            FillRow(cheaper, down);
            FillRow(dearer, up);
            bool rows = down.Count > 0 || up.Count > 0;
            rowsDivider.SetActive(down.Count > 0 && up.Count > 0);
            // The effects sit between the rows and the challenges (or at the top, with no rows).
            float y = rows ? RowsY - 64f : DetailsH / 2f - 24f;

            var lines = new List<string>();
            if (DeityTable.Details.TryGetValue(d.Id, out var more))
            {
                lines.AddRange(more.Good);
                lines.AddRange(more.Bad.Select(b => $"<color={WeakHex}>{b}</color>"));
            }
            string difficulty = DifficultyLine(d.Id);
            if (difficulty != null) lines.Add(difficulty);
            string text = string.Join("\n", lines.ToArray());
            int count = lines.Count;
            // Four lines over the icon rows (the Shell or the Excess, Devout): a little closer, clear of the challenges.
            float textH = (rows && count >= 4 ? 26f : 28f) * Mathf.Max(1, count);
            detailsText.Text.rectTransform.sizeDelta = new Vector2(DetailsW - 60f, textH);
            Place(detailsText, y - textH / 2f, text);

            // The two challenges, side by side along the bottom.
            float favorY = -DetailsH / 2f + 38f;
            if (showingAlone)
            {
                // Go Alone has no card to mark: its best win is told here, and frames its button (0.10.10).
                bool withTithes = aloneWin != null && aloneWin.Tithes.Count > 0;
                Place(leftFavor, withTithes ? favorY + 36f : favorY, aloneWin == null ? "" : $"<color=#e8c860>Won alone{(withTithes ? ", with" : "")}</color>");
                Place(rightFavor, favorY, "");
            }
            else
            {
                // In a few words (0.9.52): how to use them is told once they're earned.
                // Left is the medium course (practice allowed), right the hard one (death is real).
                Place(leftFavor, favorY, $"<color=#a8a8b0>Medium challenge reward</color>\n{Named(d.LeftName, d.LeftShort ?? d.LeftFavor)}", -DetailsW / 4f);
                Place(rightFavor, favorY, $"<color=#a8a8b0>Hard challenge reward</color>\n{Named(d.RightExtraName != null ? $"{d.RightName} + {d.RightExtraName}" : d.RightName, d.RightShort ?? d.RightFavor)}", DetailsW / 4f);
            }
        }

        /// <summary>
        /// At Devout, the blessing's own tithe as one more downside, in red. A blessing that can't be played at the
        /// difficulty chosen says so in grey, and why.
        /// </summary>
        private static string DifficultyLine(string deityId)
        {
            int difficulty = Tithes.Difficulty;
            if (difficulty == BestWin.Normal) return null;
            const string grey = "<color=#8c8c99>";
            string back = " Set the difficulty to " + DifficultySlider.Names[0] + " to start.</color>";
            if (deityId == "Alone") return $"{grey}Go Alone has no difficulties.</color>";
            if (BorrowedLightMod.GS.UnlockAllDifficulties)
            {
                // Testing (0.10.19): it starts, and this says what it starts with.
                TitheDef has = Tithes.DevoutFor(deityId);
                string name = DifficultySlider.Names[difficulty];
                if (has == null) return $"{grey}{name}, unlocked for testing: nothing of it is built for this blessing yet.</color>";
                if (difficulty == BestWin.Zealot) return $"{grey}{name}, unlocked for testing: it plays as Devout ({has.Name}) for now.</color>";
            }
            if (difficulty == BestWin.Zealot) return $"{grey}Zealot is still to come.{back}";
            TitheDef own = Tithes.OwnFor(deityId);
            if (own == null || !own.Built) return $"{grey}Devout is still to come for this blessing.{back}";
            if (!Tithes.Found(own.Id)) return $"{grey}Devout: locked. {own.Hint}{back}";
            return $"<color={WeakHex}><b>Devout: {own.Name}</b>: {own.Text}</color>";
        }

        private static string Named(string name, string text) => string.IsNullOrEmpty(name) ? text : $"<b>{name}</b>: {text}";

        private static void Place(MenuLabel label, float y, string text, float x = 0f)
        {
            label.GameObject.transform.localPosition = new Vector2(x, y);
            label.Text.text = text ?? "";
        }

        /// <summary>The Modding API's list of installed mods, top left: hidden while this page is up.</summary>
        private void ShowModList(bool show)
        {
            try
            {
                if (modList == null)
                {
                    foreach (MonoBehaviour mb in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>())
                        if (mb.GetType().Name == "ModVersionDraw") { modList = mb; break; }
                }
                if (modList != null) modList.enabled = show;
            }
            catch (Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"Couldn't {(show ? "show" : "hide")} the mod list: {e.Message}");
            }
        }

        private Deity DeityAt(int k)
        {
            int n = deities.Count;
            return deities[((focus + k) % n + n) % n];
        }

        /// <summary>
        /// 0.10.13 (user: their fingers went for the triggers by themselves): LT and RT slide the cards from anywhere on
        /// the page, and leave the cursor where it is, wherever that is (0.10.15, user: it went from the logo to the cards).
        /// The description is over the cards, so it's put away; the cursor stays on the logo.
        /// They're the controller's own triggers, whatever the player has bound to them.
        /// </summary>
        private void Triggers()
        {
            InControl.InputDevice pad = InControl.InputManager.ActiveDevice;   // the one last used
            if (pad == null) return;
            int steps = pad.LeftTrigger.WasPressed ? -1 : pad.RightTrigger.WasPressed ? 1 : 0;
            if (steps == 0) return;
            if (AboutWanted)
            {
                aboutAway = true;
                mouseOpen = held = false;
            }
            Cycle(steps, false);
        }

        /// <summary>Moves the focus by steps (negative: left), then slides the row into place.</summary>
        /// <param name="select">The cards take the cursor.</param>
        public void Cycle(int steps, bool select = true)
        {
            if (steps == 0 || breakingSince >= 0f) return;
            Run.Hitches.Did("sliding the cards");
            focus += steps;
            // Every slot now shows the deity |steps| places along; start the row that far back and slide it home.
            offset += steps * Spacing;
            Refresh();
            if (select) focusButton.Button.Select();
        }

        /// <summary>The About panel is open, or still fading: nothing behind it can be chosen.</summary>
        private bool Reading => aboutAlpha > 0.01f || AboutWanted;

        private bool AboutSelected =>
            EventSystem.current != null && EventSystem.current.currentSelectedGameObject == about.GameObject;

        private void ConfirmFocus()
        {
            if (Reading || breakingSince >= 0f) return;
            Deity d = DeityAt(0);
            if (d.IsLocked) return;   // the padlock says why
            if (!Tithes.CanStart(d.Id)) { slider.Refuse(); Force(d.Id); return; }   // the panel says why (0.10.12)
            start(d.Id);
        }

        // ---- Forcing a locked difficulty (0.10.14, user: as the game lets you overcharm) ----
        //
        // Confirming a locked card shakes it, harder each time. Kept at, it gives way: a flash, and the run begins with a
        // tithe that hasn't been found. A pause, or another card or difficulty, and it's as firm as ever.

        private const int ForcePresses = 6;
        private const float ForcePatience = 1.2f;     // seconds between presses
        private const float BreakTime = 0.75f;        // from giving way to the run
        private string forcing;
        private int presses;
        private float pressedLast = -10f, breakingSince = -1f;
        private Image flash;

        private void Force(string deity)
        {
            if (!Tithes.CanForce(deity)) return;
            string what = deity + Tithes.Difficulty;
            presses = what == forcing && Time.unscaledTime - pressedLast < ForcePatience ? presses + 1 : 1;
            forcing = what;
            pressedLast = Time.unscaledTime;
            if (presses < ForcePresses) return;
            presses = 0;
            breakingSince = Time.unscaledTime;
            BorrowedLightMod.Instance.Log($"Blessing menu: {DifficultySlider.Names[Tithes.Difficulty]} forced for {deity}, its tithe not found");
            try { UIManager.instance?.uiAudioPlayer?.PlayStartGame(); } catch (Exception) { }
        }

        /// <summary>Every frame: the card shaking, and the flash as it gives way.</summary>
        private void Struggle()
        {
            Slot s = slots.First(x => x.K == 0);
            float now = Time.unscaledTime;
            bool breaking = breakingSince >= 0f;
            float since = now - pressedLast;
            float hard = breaking ? 16f * (1f - (now - breakingSince) / BreakTime) : since < 0.35f ? (3f + 2f * presses) * (1f - since / 0.35f) : 0f;
            if (hard > 0f) s.Rt.localPosition = new Vector2(offset + Mathf.Sin(now * 70f) * hard, CardY + Mathf.Sin(now * 53f) * hard * 0.4f);
            else if (shaken) Layout();
            shaken = hard > 0f;
            if (!breaking) return;
            if (flash == null) flash = WonFrame.NewImage("Flash", s.Root.transform, null, new Vector2(CardW, CardH));
            float t = (now - breakingSince) / BreakTime;
            flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - t));
            if (t < 1f) return;
            breakingSince = -1f;
            Tithes.Forced = DeityAt(0).Id;
            start(DeityAt(0).Id);
        }

        private bool shaken;

        /// <summary>Puts each slot's deity on its card.</summary>
        private void Refresh()
        {
            foreach (Slot s in slots)
            {
                Deity d = DeityAt(s.K);
                bool locked = d.IsLocked;
                s.Title.Text.text = s.K == 0 ? "" : d.Name.ToUpperInvariant();   // the focus button shows the centered name
                s.Flavor.Text.text = locked ? "Locked" : d.Flavor;
                s.Lock.gameObject.SetActive(locked);
                s.Icon.gameObject.SetActive(!locked);
                if (!locked) s.Icon.sprite = CharmSprite(d.SpriteCharm);
                BestWin win = locked ? null : BestWin.Of(d.Id, Tithes.Difficulty);
                s.Won.Show(win != null);
                // Down the right side, from the top, clear of the card (0.10.11), or not at all (the mod's options).
                TitheMarks.Lay(s.Marks, win != null && BorrowedLightMod.GS.CardTitheMarks ? win.Tithes : new List<TitheDef>(), new Vector2(CardW / 2f + 31f, CardH / 2f - 19f), new Vector2(0f, -45f));
            }
            Deity center = DeityAt(0);
            focusButton.Text.text = center.Name.ToUpperInvariant();
            if (tithesButton != null) tithesButton.Text.text = TithePage.ButtonText(center.Id);
            slider.Refresh();
            goneAlone.Show(BestWin.Of("Alone", BestWin.Normal) != null);
            ShowDetails(showingAlone ? DeityTable.Get("Alone") : center);
            Layout();   // a card that can't be started at this difficulty is fainter
        }

        private static readonly Dictionary<string, Sprite> charmSprites = new Dictionary<string, Sprite>();

        private static Sprite CharmSprite(string item)
        {
            if (charmSprites.TryGetValue(item, out Sprite cached)) return cached;
            Sprite sprite = null;
            try { sprite = (Finder.GetItem(item)?.UIDef as MsgUIDef)?.sprite?.Value; }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"No icon for {item}: {e.Message}"); }
            charmSprites[item] = sprite;
            return sprite;
        }

        /// <summary>Places, scales and fades each slot by how far it is from the center.</summary>
        private void Layout()
        {
            if (focusGroup == null) focusGroup = focusButton.GameObject.AddComponent<CanvasGroup>();
            focusGroup.alpha = 1f - 0.85f * aboutAlpha;
            foreach (Slot s in slots)
            {
                float x = s.K * Spacing + offset;
                float t = Mathf.Clamp01(Mathf.Abs(x) / Spacing);
                s.Rt.localPosition = new Vector2(x, CardY);
                s.Root.transform.localScale = Vector3.one * Mathf.Lerp(1f, SideScale, t);
                s.Group.alpha = Mathf.Lerp(1f, SideAlpha, t) * (DeityAt(s.K).IsLocked || !Tithes.CanStart(DeityAt(s.K).Id) ? 0.7f : 1f) * (1f - 0.85f * aboutAlpha);
                s.Frame.sprite = sprites.GetSprite(t < 0.5f ? "card_focus" : "card");
            }
        }

        /// <summary>Selects a button for the player, without the selection sound (the flag clears itself as it's selected).</summary>
        private static void Pick(MenuButton button)
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == button.gameObject) return;
            button.DontPlaySelectSound = true;
            button.Select();
        }

        private bool wasWanted;

        private void Tick()
        {
            if (!Page.isShowing) return;
            slider.Tick();
            if (aboutAway && EventSystem.current != null && !AboutSelected) aboutAway = false;
            Triggers();
            tease.Tick(breakingSince < 0f);
            Struggle();

            if (Time.unscaledTime < openOnLogo && EventSystem.current != null)
            {
                GameObject chosen = EventSystem.current.currentSelectedGameObject;
                if (chosen == null || chosen == Page.backButton.GameObject) Pick(about.Button);
            }

            // Left and right on the centered card cycle the row.
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == focusButton.GameObject)
            {
                var actions = InputHandler.Instance?.inputActions;
                if (actions != null)
                {
                    if (actions.left.WasPressed) Cycle(-1);
                    else if (actions.right.WasPressed) Cycle(1);
                }
            }

            // Go Alone selected: the panel tells what going alone means; back on the cards, the focused deity.
            bool alone = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == goAlone.GameObject;
            if (alone != showingAlone) ShowDetails(alone ? DeityTable.Get("Alone") : DeityAt(0));

            MouseAbout();

            // 0.9.297 (user: A on the logo closed the description and left nothing to move from): a menu button lets
            // go of the selection when it's pressed, for the page it opens. One that opens none (the logo, a locked
            // deity) left nothing selected, and a controller can't move from nothing. The cards take it, unless the mouse is in use.
            if (!mouseMode && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null) Pick(slider.Pressed ? slider.Button.Button : focusButton.Button);
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null && !slider.Selected) slider.Pressed = false;

            // The logo selected (a controller), or the mouse's rules (MouseAbout): what a Borrowed Light run is.
            if (AboutWanted != wasWanted) { wasWanted = !wasWanted; Run.Hitches.Did(wasWanted ? "the description opening" : "the description closing"); }
            float target = AboutWanted ? 1f : 0f;
            if (aboutAlpha != target)
            {
                aboutAlpha = Mathf.MoveTowards(aboutAlpha, target, Time.unscaledDeltaTime * 6f);
                aboutGroup.alpha = aboutAlpha;
                if (detailsGroup != null) detailsGroup.alpha = 1f - aboutAlpha;
                Layout();
            }

            if (offset != 0f)
            {
                offset *= Mathf.Exp(-SlideSharpness * Time.unscaledDeltaTime);
                if (Mathf.Abs(offset) < 0.5f) offset = 0f;
                Layout();
            }
        }

        /// <summary>Runs the page every frame: input and the slide.</summary>
        private sealed class Carousel : MonoBehaviour
        {
            public DeitySelectPage Owner;
            private void Update() => Owner?.Tick();
        }

        /// <summary>The pointer on the logo: entering, pressing and letting go (see the constructor).</summary>
        private sealed class LogoPointer : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, IPointerUpHandler
        {
            public Action Entered, Pressed, Released;
            public void OnPointerEnter(PointerEventData eventData) => Entered?.Invoke();
            public void OnPointerDown(PointerEventData eventData) => Pressed?.Invoke();
            public void OnPointerUp(PointerEventData eventData) => Released?.Invoke();
        }

        /// <summary>Mouse clicks on a card (see MakeSlot).</summary>
        private sealed class CardClick : MonoBehaviour, IPointerClickHandler
        {
            public Action OnClicked;
            public void OnPointerClick(PointerEventData eventData) => OnClicked?.Invoke();
        }
    }
}
