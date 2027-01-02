using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Challenges;
using BorrowedLight.Generation;
using BorrowedLight.Run;
using Modding;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// Midnight Snack (0.11.29, user), what the Excess's medium course awards: a bell. Once a descent, Dream Nail + Down on the
    /// ground rings it, wherever the Knight is but for a guardian's room. A Royal Retainer comes in a flash of white, and the charm
    /// screen opens as it does at a bench. Meanwhile the room is held still (<see cref="StillWorld"/>), nothing in it can be hurt or
    /// hurt the Knight, and its music waits while "Safety" plays (user). Then both go on from where they were.
    ///
    /// The charm screen asks the game whether the Knight is at a bench, so for the length of the visit the answer is yes, and only
    /// the asking is changed. Changing a charm at a bench also fills every mask, which a bench has just done anyway; here it doesn't
    /// (<see cref="Keep"/>): it's a snack, not a rest.
    /// </summary>
    internal sealed class MidnightSnack : MonoBehaviour
    {
        private static MidnightSnack instance;
        private static GlobalSettings GS => BorrowedLightMod.GS;
        private static LocalSettings LS => BorrowedLightMod.LS;
        private static void Log(string s) => BorrowedLightMod.Instance.Log("Midnight Snack: " + s);

        /// <summary>The charm screen may be used where the Knight stands.</summary>
        public static bool Open { get; private set; }
        /// <summary>From the bell to the Retainer's leaving.</summary>
        public static bool Serving { get; private set; }

        private static int Loop => LS.LoopsCompleted + 1;

        public static bool Owned => LS != null && LS.IsBorrowedLight && BlessingRules.Current?.Id == "Excess" && BlessingRules.LeftFavor;
        public static bool Left => Owned && LS.SnackLoop != Loop;

        public static void Clear(LocalSettings ls) { if (ls != null) ls.SnackLoop = 0; }

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Midnight Snack");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MidnightSnack>();
            go.AddComponent<MidnightSnackHud>();
            ModHooks.GetPlayerBoolHook += (name, orig) => Open && name == nameof(PlayerData.atBench) || orig;
            On.HeroController.CharmUpdate += Keep;
            On.HeroController.MaxHealth += (orig, self) => { if (!Open && !LentCharms.Keeping) orig(self); };
            On.HealthManager.Hit += (orig, self, hit) => { if (!Serving) orig(self, hit); };
            On.HealthManager.ApplyExtraDamage += (orig, self, amount) => { if (!Serving) orig(self, amount); };
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) => { if (Serving) instance.Over("the room changed"); };
        }

        /// <summary>Charms change; masks don't come back. Under Joni's Blessing they change colour, and no more than that.</summary>
        private static void Keep(On.HeroController.orig_CharmUpdate orig, HeroController self)
        {
            PlayerData pd = PlayerData.instance;
            if (!Open && !LentCharms.Keeping || pd == null) { orig(self); return; }
            int health = pd.health, blue = pd.healthBlue, all = health + blue;
            bool joni = pd.joniHealthBlue > 0;
            orig(self);
            bool now = pd.joniHealthBlue > 0;
            pd.health = Mathf.Clamp(joni && !now ? all : health, 1, pd.maxHealth);
            pd.healthBlue = now && !joni ? Mathf.Max(0, all - pd.health) : joni && !now ? 0 : blue;
        }

        /// <summary>A descent's room, and not one where a guardian waits.</summary>
        internal static bool RoomAllows
        {
            get
            {
                string scene = GameManager.instance?.sceneName;
                return scene != null && LoopChain.IsChainScene(scene) && scene != LoopChain.GuardianScene;
            }
        }

        private static bool Allowed(out string why)
        {
            why = null;
            if (!LS.LoopActive || LS.PocketVisit) why = "not in a descent";
            else if (LS.SnackLoop == Loop) why = "already rung this descent";
            else if (!RoomAllows) why = GameManager.instance?.sceneName == LoopChain.GuardianScene ? "a guardian's room" : "not a descent's room";
            else if (!Retainer.Ready) why = "there's nobody to come";
            return why == null;
        }

        private void Update()
        {
            if (!Owned || Serving) return;
            HeroController hero = HeroController.instance;
            HeroActions input = InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;
            if (hero == null || input == null || GameManager.instance == null || GameManager.instance.isPaused || !Hud.Playing()) return;
            if (!(input.dreamNail.WasPressed && input.down.IsPressed)) return;
            if (!hero.acceptingInput || !hero.cState.onGround || hero.cState.transitioning || hero.cState.dead || hero.cState.recoiling) return;
            if (!Allowed(out string why))
            {
                Log($"the bell stays quiet ({why})");
                if (LS.LoopActive) MidnightSnackHud.Refuse();
                return;
            }
            StartCoroutine(Serve(hero));
        }

        private StillWorld still;
        private Retainer waiter;
        private AudioSource song;
        private readonly List<AudioSource> waiting = new List<AudioSource>();
        private Action pause;

        internal static void Ring(float pitch = 1f, float volume = 0.9f)
        {
            if (Hub.ShellScouts.BellHit != null) Sfx.PlayPitched(Hub.ShellScouts.BellHit, volume, pitch);
        }

        private IEnumerator Serve(HeroController hero)
        {
            Serving = true;
            string room = GameManager.instance.sceneName;
            pause = Safety.ControlRestore.NoPause();
            hero.RelinquishControl();
            hero.StopAnimationControl();
            hero.GetComponent<tk2dSpriteAnimator>()?.Play("Idle");
            Rigidbody2D body = hero.GetComponent<Rigidbody2D>();
            if (body != null) body.velocity = Vector2.zero;
            hero.cState.invulnerable = true;
            still = StillWorld.Hold();
            Ring(Mathf.Clamp(GS.SnackBellPitch, 0.5f, 3f));
            ChangeTheMusic();
            Log($"rung in {room} (descent {Loop})");
            // The Knight turns to where the Retainer will stand (0.11.33, user), which is behind them where there's no room in front.
            bool right = hero.cState.facingRight;
            Vector3 at = Beside(hero, ref right);
            if (right != hero.cState.facingRight)
            {
                if (right) hero.FaceRight(); else hero.FaceLeft();
                tk2dSpriteAnimator looks = hero.GetComponent<tk2dSpriteAnimator>();
                if (looks != null && looks.GetClipByName("Turn") != null) looks.Play("Turn");
                Log($"the Knight turns {(right ? "right" : "left")}, to the Retainer");
            }
            yield return new WaitForSeconds(0.45f);
            hero.GetComponent<tk2dSpriteAnimator>()?.Play("Idle");

            waiter = Retainer.Make(null, Random.Range(0, 2), at.x, at.y, !right, hero.transform.position.z + 0.02f);
            waiter?.Flash();
            yield return new WaitForSeconds(0.35f);
            waiter?.Bow(0.35f);
            Retainer.Speak();
            yield return new WaitForSeconds(0.9f);

            ExcessFavors.InstallOnCharmScreen();
            SnackScreen.Install();
            PlayMakerFSM screen = Hud.Inventory;
            Open = true;
            if (screen != null && screen.ActiveStateName == "Closed") screen.SendEvent("BUTTON PRESSED");
            yield return null;
            yield return null;
            // 0.11.31 (user: no menu): the QoL mod has a check of its own in place of the game's, and reads the save's own "at a
            // bench", not the answer given here. The step it refuses at is passed over: everything it asks has been seen to.
            if (screen != null && screen.ActiveStateName == "Closed")
            {
                Log("the charm screen was refused; opened past the check");
                screen.SetState("Single Pane?");
            }
            float asked = Time.unscaledTime;
            while (!Hud.InventoryShowing() && Time.unscaledTime - asked < 1f) yield return null;
            if (!Hud.InventoryShowing())
            {
                BorrowedLightMod.Instance.LogWarn($"Midnight Snack: the charm screen didn't open ({(screen != null ? screen.ActiveStateName : "no machine")}); the bell can be rung again");
            }
            else
            {
                LS.SnackLoop = Loop;
                while (Hud.InventoryShowing()) yield return null;
            }
            Open = false;
            PlayerData.instance.disablePause = true;   // the inventory hands pausing back as it closes; not yet
            yield return new WaitForSeconds(0.1f);
            waiter?.Bow(0.15f);
            yield return new WaitForSeconds(0.75f);
            Over(null);
        }

        /// <summary>A place on the same floor for somebody to stand, before the Knight if there's room, behind if not.</summary>
        private static Vector3 Beside(HeroController hero, ref bool right)
        {
            Vector2 middle = (Vector2)hero.transform.position + Vector2.down * 0.5f;
            float own = Hub.FigureBuilder.FloorBelow(middle, 3f) ?? hero.transform.position.y - 1.4f;
            foreach (bool side in new[] { right, !right })
            {
                float dir = side ? 1f : -1f;
                if (Physics2D.Raycast(middle, Vector2.right * dir, 3.1f, 1 << 8).collider != null) continue;
                float? floor = Hub.FigureBuilder.FloorBelow(middle + Vector2.right * dir * 2.3f, 3f);
                if (!floor.HasValue || Mathf.Abs(floor.Value - own) > 0.8f) continue;
                right = side;
                return new Vector3(hero.transform.position.x + dir * 2.3f, floor.Value, 0f);
            }
            return new Vector3(hero.transform.position.x + (right ? 1.2f : -1.2f), own, 0f);
        }

        /// <summary>However it ends, everything is put back.</summary>
        private void Over(string cut)
        {
            if (cut != null) { StopAllCoroutines(); Log($"cut short: {cut}"); }
            Open = false;
            if (waiter != null) { if (cut == null) waiter.Vanish(); else Destroy(waiter.gameObject); }
            waiter = null;
            MusicBack(cut != null);
            if (still != null) still.LetGo();
            still = null;
            pause?.Invoke();
            pause = null;
            Serving = false;
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            if (cut == null)
            {
                hero.RegainControl();
                hero.StartAnimationControl();
                StartCoroutine(Grace(hero));
                PlayerData pd = PlayerData.instance;
                Log($"served: {pd.equippedCharms.Count} charms worn, {pd.charmSlotsFilled} of {pd.charmSlots} notches; {pd.health} masks and {pd.healthBlue} lifeblood");
            }
            else hero.cState.invulnerable = false;
        }

        private static IEnumerator Grace(HeroController hero)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, GS.SnackGrace));
            if (hero != null && !hero.cState.recoiling) hero.cState.invulnerable = false;
        }

        // ---- The music (user: whatever is playing waits, and "Safety" plays for the length of the visit) ----

        private static bool IsMusic(AudioSource s)
        {
            if (s.name == "BorrowedLight Hunt Song") return true;
            string mixer = s.outputAudioMixerGroup != null && s.outputAudioMixerGroup.audioMixer != null ? s.outputAudioMixerGroup.audioMixer.name : "";
            return mixer.StartsWith("Music") || mixer == "ShadeMixer";
        }

        // Each crosses over the other in SnackMusicFade (0.11.31, user: no abrupt cuts).
        private readonly List<float> loudness = new List<float>();
        private float songLoudness;
        private Coroutine fading;

        private IEnumerator Cross(bool toSong)
        {
            float over = Mathf.Max(0.01f, GS.SnackMusicFade);
            if (!toSong) foreach (AudioSource s in waiting) if (s != null) { s.volume = 0f; s.UnPause(); }
            for (float t = 0f; t < over; t += Time.unscaledDeltaTime) { Mix(toSong ? t / over : 1f - t / over); yield return null; }
            Settle(toSong);
            fading = null;
        }

        /// <param name="k">0: the room's music. 1: "Safety".</param>
        private void Mix(float k)
        {
            if (song != null) song.volume = songLoudness * k;
            for (int i = 0; i < waiting.Count; i++) if (waiting[i] != null) waiting[i].volume = loudness[i] * (1f - k);
        }

        private void Settle(bool toSong)
        {
            if (toSong)
            {
                if (song != null) song.volume = songLoudness;
                for (int i = 0; i < waiting.Count; i++) if (waiting[i] != null) { waiting[i].Pause(); waiting[i].volume = loudness[i]; }
                return;
            }
            if (song != null) song.Stop();
            for (int i = 0; i < waiting.Count; i++) if (waiting[i] != null) { waiting[i].UnPause(); waiting[i].volume = loudness[i]; }
            waiting.Clear();
            loudness.Clear();
        }

        private void ChangeTheMusic()
        {
            if (fading != null) { StopCoroutine(fading); fading = null; Settle(false); }
            waiting.Clear();
            loudness.Clear();
            songLoudness = 0f;
            foreach (AudioSource s in FindObjectsOfType<AudioSource>().Where(s => s.isPlaying && IsMusic(s))) { waiting.Add(s); loudness.Add(s.volume); }
            StartSong();
            fading = StartCoroutine(Cross(true));
        }

        private void StartSong()
        {
            AudioClip safety = TownMusic.Song;
            if (safety == null || !GS.SnackMusic) return;
            if (song == null)
            {
                song = gameObject.AddComponent<AudioSource>();
                song.loop = true;
                song.spatialBlend = 0f;
            }
            GameSettings settings = GameManager.instance.gameSettings;
            song.clip = safety;
            song.time = 0f;
            song.volume = 0f;
            songLoudness = Mathf.Clamp01(settings.musicVolume / 10f * settings.masterVolume / 10f * GS.SnackMusicVolume);
            song.Play();
            Log($"\"{safety.name}\" plays; {waiting.Count} waiting{(waiting.Count > 0 ? $" ({string.Join(", ", waiting.Where(s => s.clip != null && s.volume > 0.01f).Select(s => s.clip.name).Distinct().ToArray())})" : "")}");
        }

        private void MusicBack(bool atOnce)
        {
            if (fading != null) { StopCoroutine(fading); fading = null; }
            if (atOnce) Settle(false); else fading = StartCoroutine(Cross(false));
        }
    }

    /// <summary>
    /// The bell on the HUD (0.11.29, user): the Royal Retainer's round picture from the Hunter's Journal, border and all, as the
    /// game has it. Bright while the bell can be rung, grey once it has been this descent, and grey wherever it can't be: in a
    /// guardian's fight above all. The bell itself hangs at its lower right corner until it's rung (0.11.30, user).
    /// </summary>
    internal sealed class MidnightSnackHud : MonoBehaviour
    {
        private const string Picture = "bestiary_white_servant_s";
        internal const string PerkName = "Midnight Snack";
        private static MidnightSnackHud instance;
        private static Sprite picture;
        private static float lookAgain;
        private CanvasGroup group;
        private Image icon, bell;
        private float shake;

        internal static Sprite Icon
        {
            get
            {
                if (picture != null || Time.unscaledTime < lookAgain) return picture;
                lookAgain = Time.unscaledTime + 5f;   // it comes with the game's menus, so it's there from the first save on
                picture = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(s => s != null && s.name == Picture);
                return picture;
            }
        }

        private void Awake() => instance = this;

        /// <summary>Rung to no purpose.</summary>
        public static void Refuse() { if (instance != null) instance.shake = 1f; }

        private void Update()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            bool show = MidnightSnack.Owned && ls.LoopActive;
            if (group == null)
            {
                if (!show || !Hud.Playing() || Icon == null) return;
                GameObject canvas = Hud.Canvas("BorrowedLight Midnight Snack HUD", 50, out group);
                var go = new GameObject("Retainer", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(canvas.transform, false);
                icon = go.GetComponent<Image>();
                icon.sprite = Icon;
                icon.preserveAspect = true;
                icon.useSpriteMesh = true;
                icon.raycastTarget = false;
                icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 1f);
                icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                Hang(go.transform);
            }
            group.alpha = Hud.Visibility(group.alpha, show);
            if (group.alpha <= 0f) return;
            GlobalSettings gs = BorrowedLightMod.GS;
            float size = Mathf.Max(16f, gs.SnackHudSize);
            shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 2.5f);
            icon.rectTransform.sizeDelta = new Vector2(size, size);
            icon.rectTransform.anchoredPosition = new Vector2(gs.ShellShieldHudLeft + 39f + Mathf.Sin(shake * 40f) * 6f * shake, gs.ShellShieldHudTop - gs.SnackHudDrop - size / 2f);
            bool left = MidnightSnack.Left, can = left && MidnightSnack.RoomAllows;
            icon.color = can ? Color.white : new Color(0.5f, 0.5f, 0.55f, 0.55f);
            if (bell == null) return;
            bell.enabled = left;
            bell.color = can ? Color.white : new Color(0.5f, 0.5f, 0.55f, 0.8f);
            float tall = Mathf.Max(8f, gs.SnackBellSize);
            bool side = turned;
            bell.rectTransform.sizeDelta = side ? new Vector2(tall, tall * shape) : new Vector2(tall * shape, tall);
            bell.rectTransform.anchoredPosition = new Vector2(size * 0.36f, -size * 0.5f + tall * 0.42f);
        }

        private float shape = 0.67f;   // the bell's width next to its height
        private bool turned;           // it lies on its side in the game's sheet

        /// <summary>The station bell's own picture, which the bell is.</summary>
        private void Hang(Transform on)
        {
            tk2dSpriteAnimator moves = Hub.ShellScouts.Bell != null ? Hub.ShellScouts.Bell.transform.Find("Bell")?.GetComponent<tk2dSpriteAnimator>() : null;
            TkUi.Frame f = moves != null && moves.Library != null ? TkUi.Frames(moves.Library.GetClipByName("Bell_idle")).FirstOrDefault() : null;
            if (f == null) { BorrowedLightMod.Instance.LogWarn("Midnight Snack: no picture of the bell for the HUD"); return; }
            var go = new GameObject("Bell", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(on, false);
            bell = go.GetComponent<Image>();
            bell.sprite = f.Sprite;
            bell.raycastTarget = false;
            bell.rectTransform.anchorMin = bell.rectTransform.anchorMax = bell.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bell.rectTransform.localRotation = Quaternion.Euler(0f, 0f, f.Turn);
            bell.rectTransform.localScale = f.Scale;   // 0.11.33 (user): it hung upside down
            turned = Mathf.Abs(Mathf.Abs(f.Turn) - 90f) < 1f;
            float w = f.Sprite.rect.width, h = f.Sprite.rect.height;
            shape = turned ? h / w : w / h;
        }
    }
}
