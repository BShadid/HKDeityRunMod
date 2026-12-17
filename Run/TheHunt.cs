using System;
using System.Linq;
using BorrowedLight.Blessings;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// The Hunt (0.9.90): past the descent's par time (4 minutes, `HuntPar`), a Shade comes out of
    /// the dark and follows the Knight room to room. It's the game's own Shade (the one every room's
    /// scene manager keeps, as the Brood's ally is made from), its machines and its health taken out:
    /// it can't be killed, only outrun. Touching the Knight hurts them (a mask, through the game's
    /// own damage, so invulnerability and Cracked Shell apply). It starts slower than the Knight runs
    /// and quickens the longer it chases, to a little faster. Reaching the guardian's room ends the
    /// hunt. The clock counts the descent's time in play, from the drop (paused time doesn't count).
    /// </summary>
    internal sealed class TheHunt : MonoBehaviour
    {
        public static float Clock;            // seconds of the descent so far, in play
        private static bool announced;        // the hunt's card, once a descent
        private static int clockLoop;
        private HuntShade shade;
        private string shadeScene;
        private float inRoom;                 // seconds in this room, so it comes a moment after the Knight
        private Vector3? entry;               // where the Knight came into the room: it follows in by the same way (0.9.93)

        private static TheHunt instance;

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight The Hunt");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<TheHunt>();
            // Any room loaded, the same one again included (the Dream Gate return, 0.9.92): the Shade
            // comes in again a moment later, as on entering it.
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) =>
            {
                if (instance == null) return;
                instance.Dismiss();
                instance.shadeScene = null;
            };
        }

        /// <summary>A descent begins: its clock starts.</summary>
        public static void OnLoopStart(int loop)
        {
            Clock = 0f;
            clockLoop = loop;
            announced = false;
        }

        public static float Par => BorrowedLightMod.GS.HuntPar;

        /// <summary>
        /// The Hunt's trial taken up mid-descent (0.9.191): the Shade comes now, whatever the clock says,
        /// once the trial's card has had a moment (HuntTrialDelay), not at four minutes.
        /// </summary>
        public static void StartSoon(float delay)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null) return;
            if (clockLoop != ls.LoopsCompleted + 1) OnLoopStart(ls.LoopsCompleted + 1);
            float was = Clock;
            Clock = Mathf.Max(Clock, Par - Mathf.Max(0f, delay));
            BorrowedLightMod.Instance.Log($"The Hunt: its trial taken at {was:0}s into the descent; the Shade comes in {Mathf.Max(0f, Par - Clock):0.0}s");
        }

        /// <summary>Is the Shade hunting now (or would be, in a room it can follow into)?</summary>
        public static bool Hunting => Tithes.IsOn(Tithes.Hunt) && Clock >= Par && !(BorrowedLightMod.LS?.GuardianDefeated ?? true);

        private void Update()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            HeroController hero = HeroController.instance;
            string scene = GameManager.instance?.sceneName;
            bool loop = ls != null && ls.IsBorrowedLight && ls.LoopActive && !ls.GuardianDefeated;
            if (!loop || hero == null || scene == null || scene == LoopChain.HubScene)
            {
                Dismiss();
                HuntShade.StopMusic();
                return;
            }
            if (clockLoop != ls.LoopsCompleted + 1) OnLoopStart(ls.LoopsCompleted + 1);   // a reloaded game: from 0
            Clock += Time.deltaTime;

            // Not in the guardian's room: reaching it ends the hunt.
            if (!Tithes.IsOn(Tithes.Hunt) || Clock < Par || scene == LoopChain.GuardianScene || Endless.InDream || Finale.InFight)
            {
                if (scene == LoopChain.GuardianScene && shade != null) BorrowedLightMod.Instance.Log("The Hunt: the guardian's room; the Shade falls back");
                Dismiss();
                HuntShade.StopMusic();
                return;
            }

            if (shadeScene != scene)
            {
                Dismiss();
                shadeScene = scene;
                inRoom = 0f;
                entry = null;
                if (announced) HuntShade.PlayMusic();   // its song carries on from room to room
            }
            // The Knight's first steady spot in the room, as they come through its door.
            if (entry == null && !hero.cState.transitioning && hero.acceptingInput) entry = hero.transform.position;
            inRoom += Time.deltaTime;
            if (shade == null && entry.HasValue && inRoom >= BorrowedLightMod.GS.HuntArriveDelay && !hero.cState.transitioning && !hero.cState.dead)
            {
                bool first = !announced;
                if (!announced)
                {
                    announced = true;
                    BorrowedLightMod.Instance.Log($"The Hunt: par ({Par:0}s) passed in loop {ls.LoopsCompleted + 1}; the Shade hunts");
                    FinaleCard.Show("THE HUNT", "SOMETHING FOLLOWS", "It can't be fought. Reach the guardian to be rid of it.");
                }
                shade = HuntShade.Make(scene, first, entry.Value);
                HuntShade.PlayMusic();
            }
            if (shade != null) shade.Chase = Clock - Par;
            HuntShade.FollowSong(shade != null ? (float?)Vector2.Distance(shade.transform.position, hero.transform.position) : null);
        }

        private void Dismiss()
        {
            if (shade != null) Destroy(shade.gameObject);
            shade = null;
        }
    }

    /// <summary>The hunting Shade in one room: the game's Shade, without its mind, after the Knight.</summary>
    internal sealed class HuntShade : MonoBehaviour
    {
        public float Chase;   // seconds the hunt has gone on: it quickens with them
        private tk2dSpriteAnimator anim;
        private AudioSource flySource;

        // Its sounds, from the game's Shade before its machines come out (0.9.92): the hollow_shade_fly
        // loop as it comes at the Knight, and its song (the music cue its machine plays as it gives
        // chase), with the snapshot that goes with it, if it has one.
        private static bool soundsLooked;
        private static AudioClip flyClip;
        private static MusicCue musicCue;
        private static UnityEngine.Audio.AudioMixerSnapshot musicSnapshot;
        private static AudioClip songClip;
        private static AudioSource songSource;

        private static void FindSounds(GameObject shade)
        {
            if (soundsLooked) return;
            soundsLooked = true;
            var values = ShadeAllyBody.FsmValues(shade).ToList();
            var clips = values.Select(v => v.value).OfType<AudioClip>().Where(c => c != null)
                .Concat(shade.GetComponentsInChildren<AudioSource>(true).Select(a => a.clip).Where(c => c != null)).Distinct().ToList();
            flyClip = clips.FirstOrDefault(c => c.name == "hollow_shade_fly") ?? clips.FirstOrDefault(c => c.name.Contains("shade_fly"));
            musicCue = values.Select(v => v.value).OfType<MusicCue>().FirstOrDefault(c => c != null)
                ?? Resources.FindObjectsOfTypeAll<MusicCue>().FirstOrDefault(c => c != null && c.name.IndexOf("Shade", StringComparison.OrdinalIgnoreCase) >= 0);
            // The snapshot its machine moves to as it gives chase: the one in its "Shade" state (0.9.92's
            // log: "Shade: Close"), the sound effect laid over the room as it comes (0.9.93).
            musicSnapshot = values.Where(v => v.value is UnityEngine.Audio.AudioMixerSnapshot && v.state == "Shade")
                .Select(v => (UnityEngine.Audio.AudioMixerSnapshot)v.value).FirstOrDefault(x => x != null)
                ?? values.Where(v => v.value is UnityEngine.Audio.AudioMixerSnapshot)
                .Select(v => (UnityEngine.Audio.AudioMixerSnapshot)v.value)
                .FirstOrDefault(x => x != null && x.name.IndexOf("Shade", StringComparison.OrdinalIgnoreCase) >= 0);
            // Its song isn't in its machines (0.9.92 found none): any loaded clip named for the Shade
            // that isn't one of its own sounds, the longest, is taken for it (all such logged).
            var shadeClips = Resources.FindObjectsOfTypeAll<AudioClip>()
                .Where(c => c != null && c.name.IndexOf("shade", StringComparison.OrdinalIgnoreCase) >= 0 && !clips.Contains(c)).Distinct().ToList();
            songClip = musicCue == null ? shadeClips.Where(c => c.length > 20f).OrderByDescending(c => c.length).FirstOrDefault() : null;
            BorrowedLightMod.Instance.Log($"The Hunt: other loaded clips named for the Shade: {(shadeClips.Count == 0 ? "none" : string.Join(", ", shadeClips.Select(c => $"{c.name} ({c.length:0}s)")))}; song clip {songClip?.name ?? "none"}");
            var snapshots = values.Where(v => v.value is UnityEngine.Audio.AudioMixerSnapshot).Select(v => $"{v.state}: {((UnityEngine.Object)v.value)?.name}").Distinct();
            BorrowedLightMod.Instance.Log($"The Hunt: the Shade's sounds: {string.Join(", ", clips.Select(c => c.name))}; fly loop {flyClip?.name ?? "none"}; " +
                $"song {musicCue?.name ?? "none"}; snapshots in its machines: {string.Join(", ", snapshots)}; used: {musicSnapshot?.name ?? "none"}");
        }

        /// <summary>The Shade's song (and its snapshot, if found): applied as it comes, and again in each room while it hunts.</summary>
        /// <summary>
        /// Its song's loudness follows how near it is (0.9.94): full within HuntSongNear units of the
        /// Knight, nothing from HuntSongFar, eased in between; silent while no Shade is in the room.
        /// Called each frame by the hunt; the change is smoothed so a Shade coming through a wall
        /// doesn't jump in. Scaled by the menu's music volume.
        /// </summary>
        public static void FollowSong(float? distance)
        {
            if (songSource == null || !songSource.isPlaying) return;
            GlobalSettings g = BorrowedLightMod.GS;
            float near = 0f;
            if (distance.HasValue)
            {
                float t = Mathf.InverseLerp(g.HuntSongFar, g.HuntSongNear, distance.Value);
                near = t * t * (3f - 2f * t);
            }
            var gs = GameManager.instance.gameSettings;
            float want = Mathf.Clamp01(gs.musicVolume / 10f * gs.masterVolume / 10f) * g.HuntSongVolume * near;
            songSource.volume = Mathf.MoveTowards(songSource.volume, want, Time.unscaledDeltaTime * 0.8f);
        }

        /// <summary>The hunt is over (the guardian's room, home, a new descent): its own song stops.</summary>
        public static void StopMusic()
        {
            if (songSource != null && songSource.isPlaying) songSource.Stop();
        }

        public static void PlayMusic()
        {
            try
            {
                if (musicCue != null) GameManager.instance.AudioManager.ApplyMusicCue(musicCue, 0f, 1f, false);
                // Not its "Close" snapshot any more (0.9.95): it raised the game's own Shade song,
                // at full and from the start in every room, under this one.
                if (songClip != null)
                {
                    // Its song on a source of its own, kept across rooms, at the music volume set in the menu.
                    if (songSource == null)
                    {
                        var go = new GameObject("BorrowedLight Hunt Song");
                        UnityEngine.Object.DontDestroyOnLoad(go);
                        songSource = go.AddComponent<AudioSource>();
                        songSource.loop = true;
                        songSource.spatialBlend = 0f;
                    }
                    if (songSource.clip != songClip) { songSource.clip = songClip; songSource.volume = 0f; }
                    if (!songSource.isPlaying) songSource.Play();
                }
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"The Hunt: its song: {e.Message}"); }
        }
        private Vector3 baseSize;
        private float hurtReady;
        private float bob;

        public static HuntShade Make(string scene, bool first, Vector3 entry)
        {
            GameObject prefab = ShadeAlly.FindPrefab();
            HeroController hero = HeroController.instance;
            if (prefab == null || hero == null)
            {
                BorrowedLightMod.Instance.LogWarn("The Hunt: the game's Shade wasn't found; nothing hunts here");
                return null;
            }
            var holder = new GameObject("BorrowedLight Hunt Holder");
            holder.SetActive(false);
            GameObject go = Instantiate(prefab, holder.transform);
            go.name = "BorrowedLight Shade (the Hunt)";
            FindSounds(go);
            ShadeAllyBody.Strip(go, "the hunting Shade");
            // Its parts (slash arcs, spells, particles) stay asleep: only its body is shown.
            foreach (Transform child in go.transform) child.gameObject.SetActive(false);

            // Out of the dark, by the way the Knight came in (0.9.93: 0.9.90-0.9.92 came in a set
            // distance behind wherever the Knight was by then, which could be mid-room): at the
            // door, pushed back out past it, away from where the Knight has gone since.
            Vector3 k = hero.transform.position;
            Vector3 away = entry - k;
            away.z = 0f;
            Vector3 outward = away.sqrMagnitude > 0.01f ? away.normalized : new Vector3(hero.cState.facingRight ? -1f : 1f, 0f, 0f);
            Vector3 at = entry + outward * BorrowedLightMod.GS.HuntArriveBeyond + new Vector3(0f, 1f, 0f);
            go.transform.SetParent(null);
            go.transform.position = new Vector3(at.x, at.y, k.z + 0.003f);
            Destroy(holder);

            var shade = go.AddComponent<HuntShade>();
            shade.baseSize = new Vector3(Mathf.Abs(go.transform.localScale.x), Mathf.Abs(go.transform.localScale.y), go.transform.localScale.z);
            shade.anim = go.GetComponent<tk2dSpriteAnimator>();
            if (shade.anim != null)
            {
                MeshRenderer mr = shade.anim.GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = true;
                tk2dBaseSprite sprite = shade.anim.GetComponent<tk2dBaseSprite>();
                if (sprite != null) sprite.color = new Color(sprite.color.r, sprite.color.g, sprite.color.b, 1f);
                tk2dSpriteAnimationClip fly = shade.anim.Library?.clips?.FirstOrDefault(c => c != null && c.name == "Fly")
                    ?? shade.anim.Library?.clips?.FirstOrDefault(c => c != null && c.name == "Idle");
                if (fly != null) shade.anim.Play(fly);
            }
            if (flyClip != null)
            {
                // Its own source if it has one (the game's mixer group with it), else a new one.
                shade.flySource = go.GetComponent<AudioSource>() ?? go.AddComponent<AudioSource>();
                if (shade.flySource.outputAudioMixerGroup == null) shade.flySource.outputAudioMixerGroup = Sfx.Mixer;   // the game's sound volume (0.9.127)
                shade.flySource.clip = flyClip;
                shade.flySource.loop = true;
                shade.flySource.playOnAwake = false;
                shade.flySource.volume = BorrowedLightMod.GS.HuntFlyVolume;
            }
            go.SetActive(true);
            shade.flySource?.Play();
            shade.hurtReady = Time.time + 1f;   // a moment to see it before it can touch
            try
            {
                // Full as it first comes in a descent, quieter in each room after (0.9.91).
                float volume = BorrowedLightMod.GS.HuntSoundVolume * (first ? 1f : BorrowedLightMod.GS.HuntSoundLater);
                if (ShadeAllyBody.KeptShake != null) hero.GetComponent<AudioSource>()?.PlayOneShot(ShadeAllyBody.KeptShake, volume);
            }
            catch (Exception) { }
            BorrowedLightMod.Instance.Log($"The Hunt: the Shade comes into {scene}");
            return shade;
        }

        private void Update()
        {
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            GlobalSettings gs = BorrowedLightMod.GS;
            float speed = Mathf.Min(gs.HuntTopSpeed, gs.HuntStartSpeed + Chase * gs.HuntQuicken);

            // After the Knight's middle, with a slow bob, straight through walls: it's a Shade.
            Vector3 target = hero.transform.position + new Vector3(0f, 0.3f, 0f);
            bob += Time.deltaTime;
            target.y += Mathf.Sin(bob * 2.2f) * 0.35f;
            Vector3 p = transform.position;
            Vector3 to = target - p;
            to.z = 0f;
            Vector3 step = Vector3.ClampMagnitude(to, speed * Time.deltaTime);
            transform.position = new Vector3(p.x + step.x, p.y + step.y, p.z);

            // Facing the Knight, flipped as the Brood's Shade is (ShadeAllyFacesLeft).
            if (Mathf.Abs(to.x) > 0.05f)
            {
                bool right = to.x > 0f;
                float sign = right == gs.ShadeAllyFacesLeft ? -1f : 1f;
                transform.localScale = new Vector3(sign * baseSize.x, baseSize.y, baseSize.z);
            }

            // Its touch: a hit through the game's own damage (invulnerability, Cracked Shell and all).
            if (Time.time >= hurtReady && to.magnitude < gs.HuntReach && !hero.cState.dead && !hero.cState.transitioning)
            {
                hurtReady = Time.time + 1f;
                try
                {
                    hero.TakeDamage(gameObject, to.x > 0f ? GlobalEnums.CollisionSide.right : GlobalEnums.CollisionSide.left, 1, 1);
                }
                catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"The Hunt: its touch failed: {e.Message}"); }
            }
        }
    }
}
