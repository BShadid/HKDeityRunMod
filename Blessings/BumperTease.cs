using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using MenuChanger.MenuElements;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The dumb idea (0.10.15, the user's): hold one bumper on the blessing menu and it builds up to something. The edge
    /// of the screen glows, motes are drawn to the card in the middle, a hum climbs, the page trembles, and the other edge
    /// starts to beckon. Press the other bumper, and it takes a screenshot. That's all it does.
    ///
    /// The picture is of the menu as it is, with none of the build-up in it, and goes to "Borrowed Light" in the player's
    /// Pictures. Let go of the bumper without pressing the other and it all dies away. Nothing in the mod says it's there.
    /// </summary>
    internal sealed class BumperTease
    {
        private const float Build = 2.6f;       // seconds of holding until it can't get any more promising
        private const float Before = 0.12f;     // a tap alone shows nothing
        private const int Motes = 30;

        private readonly Transform page;
        private readonly MonoBehaviour host;
        private readonly MenuLabel note;
        private readonly Vector2 middle;
        private readonly Vector2 card;
        private readonly Image left, right;
        private readonly List<Image> motes = new List<Image>();
        private readonly GameObject root;
        private AudioSource hum;
        private Vector3 rest;                   // where the page sits when it isn't trembling
        private InControl.InputDevice rumbling;
        private int side;                       // the bumper held: -1 left, 1 right, 0 neither
        private float held, shown, noteUntil;
        private bool spent;                     // a picture was just taken: both bumpers up before it starts again

        public BumperTease(Transform page, MonoBehaviour host, MenuLabel note, Vector2 middle, Vector2 card)
        {
            this.page = page;
            this.host = host;
            this.note = note;
            this.middle = middle;
            this.card = card;
            note.Text.color = Color.clear;
            root = new GameObject("Something", typeof(RectTransform));
            root.transform.SetParent(page, false);
            left = Edge(-1);
            right = Edge(1);
            for (int i = 0; i < Motes; i++)
            {
                Image m = WonFrame.NewImage("Mote", root.transform, DifficultySlider.Disc(), Vector2.one * (5f + 5f * Chance(i, 3)));
                m.color = Color.clear;
                motes.Add(m);
            }
            root.SetActive(false);
        }

        private Image Edge(int which)
        {
            Image e = WonFrame.NewImage("Edge", root.transform, Glow(), new Vector2(460f, 1300f));
            e.rectTransform.localPosition = new Vector2(which * 760f, 0f);
            e.rectTransform.localScale = new Vector3(-which, 1f, 1f);   // the picture is bright on its left
            e.color = Color.clear;
            return e;
        }

        /// <summary>Every frame the page is up.</summary>
        public void Tick(bool allowed)
        {
            if (noteUntil > 0f)
            {
                note.Text.color = new Color(0.66f, 0.66f, 0.69f, Mathf.Clamp01(noteUntil - Time.unscaledTime));
                if (Time.unscaledTime > noteUntil) noteUntil = 0f;
            }

            InControl.InputDevice pad = InControl.InputManager.ActiveDevice;   // the one last used
            bool l = allowed && pad != null && pad.LeftBumper.IsPressed, r = allowed && pad != null && pad.RightBumper.IsPressed;
            if (!l && !r) spent = false;
            if (spent) l = r = false;

            if (l && r && side != 0)
            {
                spent = true;
                Stop();
                host.StartCoroutine(Picture());
                return;
            }
            if (l != r)
            {
                int which = l ? -1 : 1;
                if (side != which) { side = which; held = 0f; }
                held += Time.unscaledDeltaTime;
            }
            else if (!l) held = 0f;

            float target = side != 0 && held > Before ? Mathf.Clamp01((held - Before) / Build) : 0f;
            // It climbs as it's held, and falls away fast once it isn't.
            shown = target > 0f ? Mathf.Max(shown - Time.unscaledDeltaTime * 3f, target) : Mathf.MoveTowards(shown, 0f, Time.unscaledDeltaTime * 3f);
            if (shown <= 0f)
            {
                if (root.activeSelf) Stop();
                if (held <= 0f) side = 0;
                return;
            }
            Show(pad);
        }

        private float phase;

        private void Show(InControl.InputDevice pad)
        {
            if (!root.activeSelf)
            {
                root.SetActive(true);
                root.transform.SetAsLastSibling();
                rest = page.localPosition;
                phase = 0f;
            }
            float k = shown, now = Time.unscaledTime;
            // A heartbeat that quickens.
            phase += Time.unscaledDeltaTime * Mathf.Lerp(1.2f, 4.5f, k * k);
            float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(phase * Mathf.PI * 2f), 2f);

            Color light = Color.Lerp(new Color(0.78f, 0.86f, 1f), new Color(1f, 0.86f, 0.5f), k);
            float strong = k * (0.45f + 0.35f * beat), beckon = Mathf.Clamp01((k - 0.45f) / 0.55f) * (0.12f + 0.4f * (1f - beat));
            left.color = Tint(light, side < 0 ? strong : beckon);
            right.color = Tint(light, side < 0 ? beckon : strong);

            for (int i = 0; i < Motes; i++)
            {
                // Each comes in from the held side's half of the screen, round and down onto the card's edge, over and over.
                float t = Mathf.Repeat(now * Mathf.Lerp(0.18f, 0.6f, k) * (0.7f + 0.6f * Chance(i, 1)) + Chance(i, 2), 1f);
                float angle = (Chance(i, 4) * 2f - 1f) * 1.9f + (side < 0 ? Mathf.PI : 0f) + t * 1.4f * side;
                float far = Mathf.Lerp(820f, 1f, t * t);
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                motes[i].rectTransform.localPosition = middle + new Vector2(way.x * (card.x * 0.62f + far), way.y * (card.y * 0.58f + far * 0.6f));
                motes[i].color = Tint(light, i < Motes * (0.2f + 0.8f * k) ? Mathf.Sin(t * Mathf.PI) * (0.35f + 0.6f * k) : 0f);
            }

            float shake = k * k * 6f;
            page.localPosition = rest + new Vector3(Mathf.Sin(now * 61f), Mathf.Sin(now * 47f + 1f), 0f) * shake;

            if (hum == null) hum = Hum();
            if (hum != null)
            {
                if (!hum.isPlaying) hum.Play();
                hum.volume = 0.5f * k * (0.75f + 0.25f * beat);
                hum.pitch = Mathf.Lerp(0.8f, 2f, k * k);
            }
            if (pad != null && !VibrationManager.IsMuted)
            {
                try { pad.Vibrate(k * k * 0.5f * (0.5f + 0.5f * beat)); rumbling = pad; }
                catch (Exception) { }
            }
        }

        /// <summary>All of it gone at once, the page back where it sits.</summary>
        public void Stop()
        {
            if (root.activeSelf) page.localPosition = rest;
            root.SetActive(false);
            side = 0;
            held = shown = 0f;
            if (hum != null) hum.Stop();
            try { rumbling?.StopVibration(); } catch (Exception) { }
            rumbling = null;
        }

        /// <summary>The page is going: nothing left behind, not the note either.</summary>
        public void Leave()
        {
            Stop();
            noteUntil = 0f;
            note.Text.color = Color.clear;
        }

        // ---- And then ----

        private IEnumerator Picture()
        {
            noteUntil = 0f;
            note.Text.color = Color.clear;
            yield return null;                          // a frame drawn with none of it on screen
            yield return new WaitForEndOfFrame();
            string said, joke = "";
            try
            {
                var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0f, 0f, Screen.width, Screen.height), 0, 0);
                tex.Apply();
                byte[] png = tex.EncodeToPNG();
                UnityEngine.Object.Destroy(tex);
                string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                string folder = Path.Combine(string.IsNullOrEmpty(pictures) ? Application.persistentDataPath : pictures, "Borrowed Light");
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, $"Borrowed Light {DateTime.Now:yyyy-MM-dd HH.mm.ss}.png"), png);
                said = $"Screenshot saved.\n{(string.IsNullOrEmpty(pictures) ? "The save folder" : "Pictures")} > Borrowed Light";
                joke = "That was the whole joke.";
                BorrowedLightMod.Instance.Log($"Blessing menu: a screenshot, {Screen.width}x{Screen.height}, {png.Length / 1024} KB");   // not where: logs get shared
            }
            catch (Exception e)
            {
                said = "Screenshot failed.";
                BorrowedLightMod.Instance.LogWarn($"Blessing menu: no screenshot: {e.GetType().Name}");
            }
            if (hum == null) hum = Hum();
            hum.volume = 0.8f;
            hum.pitch = 1f;
            hum.PlayOneShot(Shutter());
            // 0.10.16 (user): so nobody thinks they broke off something real by pressing it. It comes a moment later, in a line
            // that was there all along unseen, so the two above don't shift.
            const float pause = 1.4f;
            note.Text.text = joke == "" ? said : $"{said}\n<color=#00000000>{joke}</color>";
            noteUntil = Time.unscaledTime + 7f;
            if (joke == "") yield break;
            float mine = noteUntil;
            yield return new WaitForSecondsRealtime(pause);
            if (noteUntil == mine) note.Text.text = $"{said}\n{joke}";
        }

        // ---- What it's made of ----

        private static Color Tint(Color c, float alpha) => new Color(c.r, c.g, c.b, Mathf.Clamp01(alpha));

        /// <summary>A number from 0 to 1 that's always the same for the same mote.</summary>
        private static float Chance(int i, int which) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + which * 78.233f) * 43758.5453f, 1f);

        private static Sprite glow;

        private static Sprite Glow()
        {
            if (glow != null) return glow;
            const int w = 64, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float across = 1f - x / (w - 1f), up = Mathf.Sin(Mathf.PI * (y + 0.5f) / h);
                    px[y * w + x] = new Color(1f, 1f, 1f, across * across * across * Mathf.Sqrt(up));
                }
            tex.SetPixels(px);
            tex.Apply();
            glow = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            return glow;
        }

        private const int Rate = 22050;
        private static AudioClip humClip, shutter;

        /// <summary>A low drone, two seconds round: whole turns of each note in it, so it loops without a click.</summary>
        private AudioSource Hum()
        {
            if (humClip == null)
            {
                var d = new float[Rate * 2];
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)Rate, a = Mathf.PI * 2f * t;
                    d[i] = 0.3f * Mathf.Sin(a * 55f) + 0.22f * Mathf.Sin(a * 55.5f) + 0.2f * Mathf.Sin(a * 82.5f) + 0.13f * Mathf.Sin(a * 110f)
                        + 0.08f * Mathf.Sin(a * 165.5f) + 0.05f * Mathf.Sin(a * 220f);
                }
                humClip = AudioClip.Create("BorrowedLight Hum", d.Length, 1, Rate, false);
                humClip.SetData(d, 0);
            }
            AudioSource s = host.gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.loop = true;
            s.clip = humClip;
            // The menu's own sounds' mixer, so the player's sound volume holds here too.
            object player = UIManager.instance != null ? UIManager.instance.uiAudioPlayer : null;
            var menu = player?.GetType().GetField("audioSource", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(player) as AudioSource;
            if (menu != null) s.outputAudioMixerGroup = menu.outputAudioMixerGroup;
            return s;
        }

        /// <summary>A camera's two clicks.</summary>
        private static AudioClip Shutter()
        {
            if (shutter != null) return shutter;
            var d = new float[Rate / 5];
            var rng = new System.Random(4);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, second = t - 0.085f;
                float loud = Mathf.Exp(-t * 160f) + (second > 0f ? 0.7f * Mathf.Exp(-second * 110f) : 0f);
                d[i] = 0.6f * loud * (float)(rng.NextDouble() * 2.0 - 1.0);
            }
            shutter = AudioClip.Create("BorrowedLight Shutter", d.Length, 1, Rate, false);
            shutter.SetData(d, 0);
            return shutter;
        }
    }
}
