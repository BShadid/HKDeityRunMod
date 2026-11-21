using System;
using System.Collections.Generic;
using ItemChanger;
using ItemChanger.Internal;
using ItemChanger.UIDefs;
using MenuChanger;
using MenuChanger.MenuElements;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DeityRun.Blessings
{
    /// <summary>
    /// The blessing menu, after choosing Deity Run on the play mode menu: a row of deity cards with
    /// the one in focus in the center. Left and right slide every card one slot over, wrapping
    /// around, to bring the next deity to the center. Confirming the centered card starts the run
    /// with that blessing; Go Alone, bottom right, starts it with none. The logo below the row,
    /// selected or hovered, shows what a Deity Run is.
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
        private const float CardY = 95f;          // card center
        private const float TitleY = 375f;
        private const float FlavorY = -205f;
        private const float RulesY = -290f;
        private const float LogoY = -440f;
        private const float LogoScale = 0.55f;    // of the BigButton's own size
        private const float SideAlpha = 0.4f;
        private const float SideScale = 0.92f;
        private const float SlideSharpness = 14f; // higher: snappier slide

        public readonly MenuPage Page;
        private readonly Action<string> start;
        private readonly SpriteManager sprites;
        private readonly List<Deity> deities = DeityTable.Cards;
        private readonly List<Slot> slots = new List<Slot>();
        private readonly SmallButton focusButton;     // the centered card's title: selectable, confirms
        private readonly BigButton about;             // the logo: select or hover it to read what a Deity Run is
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
            public Image Frame, Icon, Lock, RulesBox;
            public MenuLabel Title, Flavor, Rules;
        }

        public DeitySelectPage(MenuPage modeMenu, SpriteManager sprites, Action<string> start)
        {
            this.sprites = sprites;
            this.start = start;
            Page = new MenuPage("Deity Run Blessing", modeMenu);

            for (int k = -SideSlots; k <= SideSlots; k++) slots.Add(MakeSlot(k));

            focusButton = new SmallButton(Page, "");
            focusButton.MoveTo(new Vector2(0f, TitleY));
            focusButton.OnClick += ConfirmFocus;

            // The logo: not a control, but the way to read what a Deity Run is.
            about = new BigButton(Page, sprites.GetSprite("logo"));
            about.MoveTo(new Vector2(0f, LogoY));
            about.GameObject.transform.localScale *= LogoScale;
            // With the mouse, moving off the logo closes the panel, as moving off it with a controller does.
            about.GameObject.AddComponent<HoverExit>().OnExit = () =>
            {
                if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == about.GameObject)
                    focusButton.Button.Select();
            };
            BuildAboutPanel();

            var goAlone = new SmallButton(Page, "Go Alone");
            goAlone.MoveTo(new Vector2(740f, -440f));
            goAlone.OnClick += () => { if (!Reading) start("Alone"); };

            Page.backButton.MoveTo(new Vector2(-740f, -440f));

            // Navigation by hand: left and right on the centered card cycle the row (see Tick),
            // so it has no left or right neighbour. Down from it is the logo.
            focusButton.SetNeighbor(Neighbor.Down, about);
            focusButton.SetNeighbor(Neighbor.Up, about);
            about.SetNeighbor(Neighbor.Up, focusButton);
            about.SetNeighbor(Neighbor.Down, focusButton);
            about.SetNeighbor(Neighbor.Left, Page.backButton);
            about.SetNeighbor(Neighbor.Right, goAlone);
            goAlone.SetNeighbor(Neighbor.Up, focusButton);
            goAlone.SetNeighbor(Neighbor.Down, focusButton);
            goAlone.SetNeighbor(Neighbor.Left, about);
            goAlone.SetNeighbor(Neighbor.Right, Page.backButton);
            Page.backButton.SetNeighbor(Neighbor.Up, focusButton);
            Page.backButton.SetNeighbor(Neighbor.Down, focusButton);
            Page.backButton.SetNeighbor(Neighbor.Right, about);
            Page.backButton.SetNeighbor(Neighbor.Left, goAlone);

            Page.AfterShow += () =>
            {
                offset = 0f;
                aboutAlpha = 0f;
                Refresh();
                Layout();
                focusButton.Button.Select();
                ShowModList(false);
            };
            Page.BeforeHide += () => ShowModList(true);

            Page.self.AddComponent<Carousel>().Owner = this;
            Refresh();
            Layout();
        }

        private Slot MakeSlot(int k)
        {
            var s = new Slot { K = k };
            s.Root = new GameObject($"Deity Card {k}");
            s.Root.transform.SetParent(Page.self.transform, false);
            s.Rt = s.Root.AddComponent<RectTransform>();
            s.Rt.sizeDelta = new Vector2(280f, 440f);
            s.Group = s.Root.AddComponent<CanvasGroup>();

            s.Frame = NewImage("Frame", s.Root.transform, "card", new Vector2(280f, 440f));
            // Clicking a side card brings it to the center; clicking the centered card confirms it.
            s.Root.AddComponent<CardClick>().OnClicked = () =>
            {
                if (Reading) return;   // the About panel is open over the cards
                if (s.K == 0) ConfirmFocus(); else Cycle(s.K);
            };

            s.Icon = NewImage("Icon", s.Root.transform, null, new Vector2(170f, 170f));
            s.Icon.preserveAspect = true;
            s.Icon.raycastTarget = false;
            s.Lock = NewImage("Lock", s.Root.transform, "lock", new Vector2(90f, 110f));
            s.Lock.raycastTarget = false;

            s.Title = Label(s.Root.transform, new Vector2(300f, 60f), 34, new Vector2(0f, TitleY - CardY));
            s.Flavor = Label(s.Root.transform, new Vector2(300f, 60f), 26, new Vector2(0f, FlavorY - CardY));
            s.RulesBox = NewImage("Rules Box", s.Root.transform, "rules_box", new Vector2(300f, 90f));
            s.RulesBox.rectTransform.localPosition = new Vector2(0f, RulesY - CardY);
            s.RulesBox.raycastTarget = false;
            s.Rules = Label(s.Root.transform, new Vector2(290f, 84f), 22, new Vector2(0f, RulesY - CardY));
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

        /// <summary>What a Deity Run is, for a player about to pick a blessing. No spoilers.</summary>
        private const string AboutTitle = "DEITY RUN";
        private const string AboutText =
            "Hallownest has been rearranged. Each time you drop down the well in Dirtmouth, its rooms join into " +
            "a path you have never walked, ending at a guardian who bars the way home.\n\n" +
            "Every descent hides a new ability somewhere along the way. Passages you can't yet cross keep " +
            "their rewards for those who come back for them.\n\n" +
            "Charms are found, offered and chosen as you go, and your blessing decides which come cheap and " +
            "which come dear. Build around it, or in spite of it.\n\n" +
            "Rest in Dirtmouth between descents. You have one life.";

        private void BuildAboutPanel()
        {
            aboutPanel = new GameObject("About Deity Run");
            aboutPanel.transform.SetParent(Page.self.transform, false);
            aboutPanel.AddComponent<RectTransform>().localPosition = new Vector2(0f, CardY);
            CanvasGroup group = aboutPanel.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.alpha = 0f;

            Image back = NewImage("Panel", aboutPanel.transform, "about_panel", new Vector2(1040f, 520f));
            back.raycastTarget = false;
            MenuLabel title = Label(aboutPanel.transform, new Vector2(960f, 60f), 40, new Vector2(0f, 205f));
            title.Text.text = AboutTitle;
            MenuLabel body = Label(aboutPanel.transform, new Vector2(920f, 380f), 27, new Vector2(0f, -25f));
            body.Text.text = AboutText;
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
                DeityRunMod.Instance.LogWarn($"Couldn't {(show ? "show" : "hide")} the mod list: {e.Message}");
            }
        }

        private Deity DeityAt(int k)
        {
            int n = deities.Count;
            return deities[((focus + k) % n + n) % n];
        }

        /// <summary>Moves the focus by steps (negative: left), then slides the row into place.</summary>
        public void Cycle(int steps)
        {
            if (steps == 0) return;
            focus += steps;
            // Every slot now shows the deity |steps| places along; start the row that far back and slide it home.
            offset += steps * Spacing;
            Refresh();
            focusButton.Button.Select();
        }

        /// <summary>The About panel is open, or still fading: nothing behind it can be chosen.</summary>
        private bool Reading => aboutAlpha > 0.01f || AboutSelected;

        private bool AboutSelected =>
            EventSystem.current != null && EventSystem.current.currentSelectedGameObject == about.GameObject;

        private void ConfirmFocus()
        {
            if (Reading) return;
            Deity d = DeityAt(0);
            if (d.IsLocked) return;   // the padlock says why
            start(d.Id);
        }

        /// <summary>Puts each slot's deity on its card.</summary>
        private void Refresh()
        {
            foreach (Slot s in slots)
            {
                Deity d = DeityAt(s.K);
                bool locked = d.IsLocked;
                s.Title.Text.text = s.K == 0 ? "" : d.Name.ToUpperInvariant();   // the focus button shows the centered name
                s.Flavor.Text.text = locked ? "Locked" : d.Flavor;
                s.Rules.Text.text = locked
                    ? "Finish a run to unlock"
                    : $"{d.Plus}\n<color=#e0524a>{d.Minus}</color>";
                s.Lock.gameObject.SetActive(locked);
                s.Icon.gameObject.SetActive(!locked);
                if (!locked) s.Icon.sprite = CharmSprite(d.SpriteCharm);
            }
            Deity center = DeityAt(0);
            focusButton.Text.text = center.Name.ToUpperInvariant();
        }

        private static readonly Dictionary<string, Sprite> charmSprites = new Dictionary<string, Sprite>();

        private static Sprite CharmSprite(string item)
        {
            if (charmSprites.TryGetValue(item, out Sprite cached)) return cached;
            Sprite sprite = null;
            try { sprite = (Finder.GetItem(item)?.UIDef as MsgUIDef)?.sprite?.Value; }
            catch (Exception e) { DeityRunMod.Instance.LogWarn($"No icon for {item}: {e.Message}"); }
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
                s.Group.alpha = Mathf.Lerp(1f, SideAlpha, t) * (DeityAt(s.K).IsLocked ? 0.7f : 1f) * (1f - 0.85f * aboutAlpha);
                s.Frame.sprite = sprites.GetSprite(t < 0.5f ? "card_focus" : "card");
            }
        }

        private void Tick()
        {
            if (!Page.isShowing) return;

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

            // Selecting the logo (moving down to it, or hovering it) shows what a Deity Run is.
            float target = AboutSelected ? 1f : 0f;
            if (aboutAlpha != target)
            {
                aboutAlpha = Mathf.MoveTowards(aboutAlpha, target, Time.unscaledDeltaTime * 6f);
                aboutPanel.GetComponent<CanvasGroup>().alpha = aboutAlpha;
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

        /// <summary>The mouse leaving the logo (see the constructor).</summary>
        private sealed class HoverExit : MonoBehaviour, IPointerExitHandler
        {
            public Action OnExit;
            public void OnPointerExit(PointerEventData eventData) => OnExit?.Invoke();
        }

        /// <summary>Mouse clicks on a card (see MakeSlot).</summary>
        private sealed class CardClick : MonoBehaviour, IPointerClickHandler
        {
            public Action OnClicked;
            public void OnPointerClick(PointerEventData eventData) => OnClicked?.Invoke();
        }
    }
}
