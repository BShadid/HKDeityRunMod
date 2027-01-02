using System;
using System.Collections.Generic;
using BorrowedLight.Run;
using MenuChanger;
using MenuChanger.MenuElements;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The difficulty (0.10.12, the user's design), on the left of the blessing menu, across from the Tithes:
    /// Follower, Devout, Zealot, on a line with three stops. It does two things at once: it's what the next run is started
    /// at, and it picks which wins the cards show (BestWin). Left and right move it while it's selected; a press goes to
    /// the next, round again from the last; the mouse can click a stop.
    /// </summary>
    internal sealed class DifficultySlider
    {
        /// <summary>What players read. The first was "Normal" until 0.10.13, then "Pilgrim"; "Follower" is the user's. The code still calls it Normal.</summary>
        public static readonly string[] Names = { "Follower", "Devout", "Zealot" };
        private static readonly Color[] colours = { Color.white, new Color(1f, 0.82f, 0.35f), new Color(0.88f, 0.32f, 0.29f) };
        private const float StopStep = 60f, TrackY = 40f, LabelY = 72f;

        public readonly SmallButton Button;   // the difficulty's name
        private readonly GameObject track;
        private readonly Image knob;
        private readonly Action changed;
        private readonly Func<bool> blocked;
        private float refusedAt = -10f;

        /// <param name="blocked">Whether something is open over the page, so nothing on it can be changed.</param>
        public DifficultySlider(MenuPage page, MenuLabel label, Vector2 at, Action changed, Func<bool> blocked)
        {
            this.changed = changed;
            this.blocked = blocked;
            label.Text.text = "Difficulty";
            label.Text.color = new Color(0.66f, 0.66f, 0.69f);
            label.GameObject.transform.localPosition = at + new Vector2(0f, LabelY);

            Button = new SmallButton(page, Names[0]);
            Button.MoveTo(at);
            Button.OnClick += () => { Pressed = true; Set((Tithes.Difficulty + 1) % Names.Length); };

            track = new GameObject("Difficulty Track", typeof(RectTransform));
            track.transform.SetParent(page.self.transform, false);
            track.transform.localPosition = at + new Vector2(0f, TrackY);
            WonFrame.NewImage("Line", track.transform, null, new Vector2(2f * StopStep, 2f)).color = new Color(0.8f, 0.82f, 0.86f, 0.8f);
            for (int i = 0; i < Names.Length; i++)
            {
                var where = new Vector2((i - 1) * StopStep, 0f);
                Image dot = WonFrame.NewImage("Stop", track.transform, Disc(), new Vector2(10f, 10f));
                dot.rectTransform.localPosition = where;
                dot.color = new Color(0.8f, 0.82f, 0.86f);
                // 0.11.2: it takes the pointer from the start, never by switching raycastTarget on. That puts a picture on the
                // pointer's list at once, even on a page that's hidden; if the page was then never opened (a save loaded
                // straight away), the picture was destroyed still on it, and the mouse broke in every menu after.
                Image area = new GameObject("Click Area", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                area.transform.SetParent(track.transform, false);
                area.rectTransform.sizeDelta = new Vector2(StopStep, 30f);
                area.rectTransform.localPosition = where;
                area.color = Color.clear;
                int stop = i;
                area.gameObject.AddComponent<Click>().OnClicked = () => Set(stop);
            }
            knob = WonFrame.NewImage("Knob", track.transform, Disc(), new Vector2(22f, 22f));
        }

        /// <summary>Just pressed: the menu lets go of a pressed button, and the page gives it the selection back.</summary>
        public bool Pressed { get; set; }

        public bool Selected => EventSystem.current != null && EventSystem.current.currentSelectedGameObject == Button.GameObject;

        private void Set(int difficulty)
        {
            if (blocked() || difficulty < 0 || difficulty >= Names.Length || difficulty == Tithes.Difficulty) return;
            BorrowedLightMod.GS.RunDifficulty = difficulty;
            BorrowedLightMod.Instance.Log($"Blessing menu: difficulty {Names[difficulty]}");
            try { UIManager.instance?.uiAudioPlayer?.PlaySlider(); } catch (Exception) { }
            changed();
        }

        /// <summary>The run can't be started at this difficulty: the slider says so with a shake; the panel says why.</summary>
        public void Refuse() => refusedAt = Time.unscaledTime;

        /// <summary>The name and colour of the difficulty as it stands.</summary>
        public void Refresh()
        {
            Button.Text.text = Names[Tithes.Difficulty];
            Button.Text.color = knob.color = colours[Tithes.Difficulty];
        }

        /// <summary>Every frame: left and right while it's selected, and the knob sliding to its stop.</summary>
        public void Tick()
        {
            HeroActions a = InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;
            if (a != null && Selected)
            {
                if (a.left.WasPressed) Set(Tithes.Difficulty - 1);
                else if (a.right.WasPressed) Set(Tithes.Difficulty + 1);
            }
            float since = Time.unscaledTime - refusedAt;
            float shake = since < 0.4f ? Mathf.Sin(since * 50f) * 6f * (1f - since / 0.4f) : 0f;
            Vector3 p = knob.rectTransform.localPosition;
            knob.rectTransform.localPosition = new Vector3(Mathf.Lerp(p.x, (Tithes.Difficulty - 1) * StopStep, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime)) + shake, 0f, 0f);
        }

        private static Sprite disc;

        internal static Sprite Disc()
        {
            if (disc != null) return disc;
            const int n = 64;
            const float c = (n - 1) / 2f;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(n / 2f - 1f - Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c))));
            tex.SetPixels(px);
            tex.Apply();
            disc = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            return disc;
        }

        private sealed class Click : MonoBehaviour, IPointerClickHandler
        {
            public Action OnClicked;
            public void OnPointerClick(PointerEventData eventData) => OnClicked?.Invoke();
        }
    }
}
