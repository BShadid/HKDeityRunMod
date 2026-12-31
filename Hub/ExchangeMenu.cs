using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Economy;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// The charm exchange's screen: your charms in a grid, pick the ones to give up, then Exchange.
    /// Arrows move, Jump chooses (or unchooses), Attack leaves. The Knight is held still while it's open.
    /// </summary>
    internal sealed class ExchangeMenu : MonoBehaviour
    {
        private static ExchangeMenu open;
        public static bool IsOpen => open != null;

        private CharmExchange.Kind kind;
        private List<int> charms;
        private readonly List<int> chosen = new List<int>();
        private int cursor;           // charms.Count is the Exchange button
        private const int Columns = 10;
        private const float Cell = 92f;

        private CanvasGroup group;
        private RectTransform panel;
        private readonly List<Image> frames = new List<Image>();
        private Image exchangeFrame;
        private Text title, info, detail, footer, exchangeLabel;
        private bool done;            // the trade is made: any button closes
        private float openedAt;

        public static void Open(CharmExchange.Kind kind)
        {
            if (open != null) return;
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            hero.RelinquishControl();
            hero.StopAnimationControl();
            hero.GetComponent<tk2dSpriteAnimator>()?.Play("Idle");
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = new Vector2(0f, rb.velocity.y);

            GameObject canvas = Hud.Canvas($"BorrowedLight Exchange ({kind})", 80, out CanvasGroup group);
            open = canvas.AddComponent<ExchangeMenu>();
            open.kind = kind;
            open.group = group;
            open.charms = kind == CharmExchange.Kind.Copy ? Blessings.CharmCopies.CanCopy() : CharmExchange.Depositable();
            open.openedAt = Time.unscaledTime;
            open.Build(canvas.transform);
            open.Refresh();
            BorrowedLightMod.Instance.Log($"Exchange ({kind}) opened: {open.charms.Count} charms to choose from, {PlayerData.instance.GetInt(nameof(PlayerData.geo))} Geo");
        }

        private void Build(Transform canvas)
        {
            int rows = Mathf.Max(1, Mathf.CeilToInt(charms.Count / (float)Columns));
            float width = Columns * Cell + 80f, height = 330f + rows * Cell;
            panel = Hud.Rect(canvas, "Panel", new Vector2((1920f - width) / 2f, -(1080f - height) / 2f), new Vector2(width, height), new Color(0.02f, 0.02f, 0.04f, 0.92f));

            title = Hud.Label(panel, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), 40, TextAnchor.UpperCenter);
            title.text = kind == CharmExchange.Kind.Copy ? "Copy a Charm" : kind == CharmExchange.Kind.Machine ? "Charm Exchange" : "Divine's Exchange";
            info = Hud.Label(panel, "Info", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), 24, TextAnchor.UpperCenter);
            info.supportRichText = true;

            float left = 40f, top = -130f;
            for (int i = 0; i < charms.Count; i++)
            {
                float x = left + (i % Columns) * Cell, y = top - (i / Columns) * Cell;
                RectTransform frame = Hud.Rect(panel, "Frame", new Vector2(x, y), new Vector2(Cell - 8f, Cell - 8f), new Color(1f, 1f, 1f, 0.08f));
                frames.Add(frame.GetComponent<Image>());
                Sprite icon = CharmExchange.Icon(charms[i]);
                if (icon != null)
                {
                    RectTransform pic = Hud.Rect(frame, "Icon", new Vector2(6f, -6f), new Vector2(Cell - 20f, Cell - 20f), Color.white);
                    Image img = pic.GetComponent<Image>();
                    img.sprite = icon;
                    img.preserveAspect = true;
                }
                else
                {
                    Text t = Hud.Label(frame, "Name", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, 14, TextAnchor.MiddleCenter);
                    t.text = CharmExchange.Name(charms[i]);
                }
            }

            float below = top - rows * Cell - 16f;
            detail = Hud.Label(panel, "Detail", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, below), 26, TextAnchor.UpperCenter);
            detail.supportRichText = true;
            RectTransform button = Hud.Rect(panel, "Exchange", new Vector2((width - 300f) / 2f, below - 56f), new Vector2(300f, 56f), new Color(1f, 1f, 1f, 0.1f));
            exchangeFrame = button.GetComponent<Image>();
            exchangeLabel = Hud.Label(button, "Label", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, 30, TextAnchor.MiddleCenter);
            footer = Hud.Label(panel, "Footer", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), 20, TextAnchor.LowerCenter);
            footer.text = "Arrows: move    Jump: choose    Attack: leave" + (Switchable ? (kind == CharmExchange.Kind.Copy ? "    Dream Nail: trade instead" : "    Dream Nail: copy a charm") : "");
            cursor = charms.Count > 0 ? 0 : charms.Count;
        }

        /// <summary>The machine with a Charm Token held: trading and copying, switched by Dream Nail (0.9.231).</summary>
        private bool Switchable => kind != CharmExchange.Kind.Divine && Blessings.CharmCopies.Tokens > 0 && !done;

        /// <summary>0.10.2: what it takes to wear under the blessing, and what it trades as.</summary>
        private static string Worth(int n) => $"notches {CharmWorth.Wear(n)}, trade value {CharmExchange.BaseCost(n)}";

        private void Refresh()
        {
            int need = CharmExchange.Inputs(kind);
            int fee = CharmExchange.Fee(kind);
            int geo = PlayerData.instance.GetInt(nameof(PlayerData.geo));
            bool copy = kind == CharmExchange.Kind.Copy;
            if (!done)
                info.text = copy
                    ? $"Spend a Charm Token to copy a charm you own. Worn together, the two double its effect.   Tokens: <color=#f0e6b4>{Blessings.CharmCopies.Tokens}</color>"
                    : $"Give {need} charm{(need > 1 ? "s" : "")} for one you don't have.   Fee: " +
                    $"<color={(geo >= fee ? "#f0e6b4" : "#ff7a6a")}>{fee} Geo</color> (you have {geo})";

            for (int i = 0; i < frames.Count; i++)
            {
                bool isChosen = chosen.Contains(charms[i]);
                bool here = cursor == i && !done;
                frames[i].color = isChosen ? new Color(1f, 0.82f, 0.35f, here ? 0.75f : 0.5f)
                                : here ? new Color(1f, 1f, 1f, 0.35f) : new Color(1f, 1f, 1f, 0.08f);
            }
            bool ready = chosen.Count == need;
            exchangeFrame.color = cursor == charms.Count && !done ? new Color(1f, 1f, 1f, ready ? 0.45f : 0.2f) : new Color(1f, 1f, 1f, ready ? 0.18f : 0.06f);
            exchangeLabel.text = done ? "Done" : copy ? "Copy" : "Exchange";
            exchangeLabel.color = ready || done ? Color.white : new Color(1f, 1f, 1f, 0.4f);

            if (done) return;
            if (copy)
            {
                if (cursor < charms.Count) detail.text = $"{CharmExchange.Name(charms[cursor])}: <color=#aaaaaa>{Blessings.CharmCopies.Effect(charms[cursor])}</color>";
                else if (charms.Count == 0) detail.text = "You own none of the charms a token can copy.";
                else if (!ready) detail.text = "Choose a charm to copy.";
                else detail.text = $"Copy {CharmExchange.Name(chosen[0])}: <color=#aaaaaa>{Blessings.CharmCopies.Effect(chosen[0])}</color>";
                return;
            }
            if (cursor < charms.Count)
            {
                int n = charms[cursor];
                bool equipped = PlayerData.instance.GetBool($"equippedCharm_{n}");
                detail.text = $"{CharmExchange.Name(n)}   <color=#aaaaaa>{Worth(n)}{(equipped ? ", worn" : "")}</color>";
            }
            else if (charms.Count < need) detail.text = $"You need {need} charm{(need > 1 ? "s" : "")} to trade.";
            else if (!ready) detail.text = $"Choose {need - chosen.Count} more.";
            else
            {
                float target = CharmExchange.Target(kind, chosen);
                int options = CharmExchange.Candidates(kind, chosen).Count;
                detail.text = options == 0 ? "There's nothing left to give you."
                    : $"{string.Join(" + ", chosen.Select(CharmExchange.Name))}: about a {target:0.#} in trade value";
            }
        }

        private void Update()
        {
            GameManager gm = GameManager.instance;
            bool paused = gm == null || gm.isPaused;
            group.alpha = paused ? 0f : 1f;
            if (paused || InputHandler.Instance == null) return;
            if (Time.unscaledTime - openedAt < 0.3f) return;   // the Up that opened it
            HeroActions a = InputHandler.Instance.inputActions;

            if (done)
            {
                if (a.jump.WasPressed || a.attack.WasPressed || a.menuSubmit.WasPressed) Close();
                return;
            }
            if (a.attack.WasPressed) { Close(); return; }
            if (Switchable && a.dreamNail.WasPressed)
            {
                // 0.9.231: the machine's two uses, trading and copying, one button apart.
                CharmExchange.Kind other = kind == CharmExchange.Kind.Copy ? CharmExchange.Kind.Machine : CharmExchange.Kind.Copy;
                Close();
                Open(other);
                return;
            }

            int last = charms.Count;   // the Exchange button
            int before = cursor;
            if (a.right.WasPressed) cursor = cursor >= last ? 0 : cursor + 1;
            if (a.left.WasPressed) cursor = cursor <= 0 ? last : cursor - 1;
            if (a.down.WasPressed) cursor = cursor + Columns < last ? cursor + Columns : last;
            if (a.up.WasPressed) cursor = cursor == last ? Mathf.Max(0, last - 1) : cursor - Columns >= 0 ? cursor - Columns : cursor;
            if (cursor != before) Refresh();

            if (a.jump.WasPressed || a.menuSubmit.WasPressed)
            {
                if (cursor < last)
                {
                    int n = charms[cursor];
                    if (chosen.Contains(n)) chosen.Remove(n);
                    else if (chosen.Count < CharmExchange.Inputs(kind)) chosen.Add(n);
                    else { chosen.RemoveAt(0); chosen.Add(n); }
                    // With enough chosen, the cursor goes to Exchange.
                    if (chosen.Count == CharmExchange.Inputs(kind)) cursor = last;
                }
                else if (chosen.Count == CharmExchange.Inputs(kind))
                {
                    if (kind == CharmExchange.Kind.Copy)
                    {
                        int pick = chosen[0];
                        if (Blessings.CharmCopies.Redeem(pick, out string whyNot))
                        {
                            done = true;
                            info.text = "Copied:";
                            detail.text = $"<size=34>{CharmExchange.Name(pick)} (Copy)</size>   <color=#aaaaaa>{Blessings.CharmCopies.Effect(pick)} Equip it at a bench.</color>";
                            ShowReceived(pick);
                        }
                        else detail.text = $"<color=#ff7a6a>{whyNot}</color>";
                    }
                    else if (CharmExchange.Trade(kind, new List<int>(chosen), out int got, out string why))
                    {
                        done = true;
                        info.text = "In exchange:";
                        detail.text = $"<size=34>{CharmExchange.Name(got)}</size>   <color=#aaaaaa>{Worth(got)}</color>";
                        ShowReceived(got);
                    }
                    else detail.text = $"<color=#ff7a6a>{why}</color>";
                }
                Refresh();
            }
        }

        /// <summary>After a trade, the grid gives way to the charm received.</summary>
        private void ShowReceived(int n)
        {
            foreach (Image f in frames) f.gameObject.SetActive(false);
            Sprite icon = CharmExchange.Icon(n);
            if (icon == null) return;
            RectTransform pic = Hud.Rect(panel, "Received", new Vector2(panel.sizeDelta.x / 2f - 70f, -130f), new Vector2(140f, 140f), Color.white);
            Image img = pic.GetComponent<Image>();
            img.sprite = icon;
            img.preserveAspect = true;
        }

        private void Close()
        {
            HeroController hero = HeroController.instance;
            if (hero != null)
            {
                hero.StartAnimationControl();
                hero.RegainControl();
            }
            open = null;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (open == this) open = null;
        }
    }

    /// <summary>
    /// A place to trade: Up within reach opens the exchange. A line at the bottom of the screen says
    /// so while the Knight is close.
    /// </summary>
    internal sealed class ExchangePoint : MonoBehaviour
    {
        public CharmExchange.Kind Kind;
        public string Prompt = "Up: use the charm exchange";
        private const float ReachX = 1.8f, ReachY = 2.5f;
        private bool near;

        private void Update()
        {
            HeroController hero = HeroController.instance;
            if (hero == null || ExchangeMenu.IsOpen) { SetNear(false); return; }
            Vector3 d = hero.transform.position - transform.position;
            bool close = Mathf.Abs(d.x) < ReachX && Mathf.Abs(d.y) < ReachY;
            SetNear(close);
            if (close && hero.CanInput() && InputHandler.Instance != null && InputHandler.Instance.inputActions.up.WasPressed)
            {
                SetNear(false);
                // 0.9.231: with a Charm Token held, the machine opens on copying (Dream Nail trades instead).
                ExchangeMenu.Open(Kind == CharmExchange.Kind.Machine && Blessings.CharmCopies.Tokens > 0 ? CharmExchange.Kind.Copy : Kind);
            }
        }

        private void SetNear(bool value)
        {
            if (value == near) return;
            near = value;
            if (near) ScreenNote.Show(Prompt); else ScreenNote.Hide();
        }

        private void OnDisable() => SetNear(false);
    }
}
