using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// 0.9.285 (the user's design): a Shell run opens with the Knight hatching. Dirtmouth loads black but for
    /// a lifeblood cocoon on the ground where the bench is, with no music. Three presses of the nail (the
    /// Knight striking from inside) break it: it bursts as a cocoon does, flinging two lifeseeds that can be
    /// struck and collected as wild lifeblood, Dirtmouth comes into view, and the Knight rises from kneeling in
    /// front of the bench. Then the HUD and the music come back.
    ///
    /// The new save starts standing at the bench (ItemChanger's start at <see cref="GlobalSettings.ShellHatchSpot"/>),
    /// not sitting on it; once hatched, the respawn is Dirtmouth's bench as for every other run. Quitting before
    /// the cocoon breaks plays it again on loading. <c>LS.ShellHatchDue</c> marks a run that still has to hatch
    /// (only new Shell runs, so older saves never see it).
    /// </summary>
    internal static class ShellHatch
    {
        private static bool running;
        private static GameObject overlay, cocoon;

        private static GlobalSettings GS => BorrowedLightMod.GS;

        private static bool Due
        {
            get
            {
                LocalSettings ls = BorrowedLightMod.LS;
                return GS.ShellHatch && ls != null && ls.IsBorrowedLight && ls.Deity == "Shell" && ls.ShellHatchDue && ls.LoopsCompleted == 0 && !ls.LoopActive;
            }
        }

        /// <summary>Where the new save starts (the bench's spot), for ItemChanger's start.</summary>
        internal static Vector2 Spot
        {
            get
            {
                try
                {
                    float[] v = (GS.ShellHatchSpot ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(t => float.Parse(t, CultureInfo.InvariantCulture)).ToArray();
                    if (v.Length >= 2) return new Vector2(v[0], v[1]);
                }
                catch (Exception) { }
                return new Vector2(132.4f, 10.7f);
            }
        }

        /// <summary>Called on every room change: in Dirtmouth with a hatching due, the dark goes up at once, before the screen fades in.</summary>
        public static void OnRoomEntered(string scene)
        {
            if (scene != LoopChain.HubScene) { Blessings.ShellLifeblood.WildInTown = false; return; }
            if (!Due || running) return;
            running = true;
            BuildOverlay();
            QuietRoom();
            GameManager.instance.StartCoroutine(Hatch());
        }

        // ---------------------------------------------------------------- the dark

        private static readonly List<GameObject> hidden = new List<GameObject>();

        /// <summary>
        /// 0.9.287 (user): nothing shows through the dark: the area's title (the small "Dirtmouth" at the bottom
        /// left) isn't shown at all this time, and the bench's "Interact" reminder waits until the Knight has hatched.
        /// </summary>
        private static void QuietRoom()
        {
            hidden.Clear();
            var titles = new List<string>();
            foreach (AreaTitleController t in UnityEngine.Object.FindObjectsOfType<AreaTitleController>())
            {
                t.gameObject.SetActive(false);
                titles.Add(t.gameObject.name);
            }
            foreach (GameObject g in UnityEngine.Object.FindObjectsOfType<GameObject>().Where(o => o.name == "Interact Reminder" && o.activeSelf).ToList())
            {
                g.SetActive(false);
                hidden.Add(g);
            }
            BorrowedLightMod.Instance.Log($"Hatch: the area title left out ({(titles.Count > 0 ? string.Join(", ", titles) : "none found")}); {hidden.Count} interact reminder(s) held back");
        }

        private static int topLayer;

        private static void BuildOverlay()
        {
            SortingLayer[] layers = SortingLayer.layers;
            topLayer = layers.Length > 0 ? layers.OrderBy(l => l.value).Last().id : 0;
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            overlay = new GameObject("BorrowedLight Hatch Dark");
            UnityEngine.Object.DontDestroyOnLoad(overlay);
            SpriteRenderer sr = overlay.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            sr.color = Color.black;
            sr.sortingLayerID = topLayer;
            sr.sortingOrder = 32000;
            overlay.transform.localScale = new Vector3(160f, 160f, 1f);
            FollowCamera();
            BorrowedLightMod.Instance.Log($"Hatch: Dirtmouth goes dark (layer {SortingLayer.IDToName(topLayer)}, order 32000)");
        }

        private static void FollowCamera()
        {
            if (overlay == null) return;
            Camera cam = GameCameras.instance != null ? GameCameras.instance.mainCamera : Camera.main;
            if (cam == null) return;
            // 0.9.286 (user: Dirtmouth wasn't dark): in 0.9.285 it sat 6 units in front of the camera, inside its
            // near clipping distance, so it was never drawn. Now at the street's depth, just in front of the
            // Knight, as the Plancha's proven arena dark is; the top sorting layer draws it over everything.
            Vector3 c = cam.transform.position;
            overlay.transform.position = new Vector3(c.x, c.y, -0.6f);
        }

        // ---------------------------------------------------------------- the hatching

        private static IEnumerator Hatch()
        {
            float since = 0f;
            AudioSource[] music = MusicSources();
            Dictionary<AudioSource, float> volumes = music.ToDictionary(s => s, s => s.volume > 0.01f ? s.volume : 1f);

            // The Knight in place and the room ready.
            HeroController hero = null;
            while (since < 8f)
            {
                FollowCamera();
                Hush(music);
                hero = HeroController.instance;
                if (hero != null) Hold(hero);
                if (hero != null && !hero.cState.transitioning && GameManager.instance.gameState == GlobalEnums.GameState.PLAYING && since > 0.5f) break;
                since += Time.deltaTime;
                yield return null;
            }
            if (hero == null) { BorrowedLightMod.Instance.LogWarn("Hatch: no Knight after 8 s; left out"); Finish(null, music, volumes, false); yield break; }

            Hold(hero);
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            MeshRenderer knight = hero.GetComponent<MeshRenderer>();
            SlideHud("OUT");

            // The cocoon on the ground under the Knight.
            float floor = FigureBuilder.FloorBelow(new Vector2(hero.transform.position.x, hero.transform.position.y + 1f), 8f) ?? hero.transform.position.y - 0.6f;
            HealthCocoon hc = MakeCocoon(new Vector3(hero.transform.position.x, floor, 0.01f), ViewTop(0.01f));
            if (hc == null) { BorrowedLightMod.Instance.LogWarn("Hatch: no lifeblood cocoon kept (its preload didn't load); the Knight simply stands up"); }
            // 0.9.286 (user: the lifeseeds weren't banked): its lifeseeds count as wild from the moment it's made,
            // however it comes to break, until the Knight leaves Dirtmouth.
            Blessings.ShellLifeblood.WildInTown = true;

            // Three strikes from inside.
            // 0.9.287 (user): each strike pops, with the game's lifeseed/cocoon burst sound, smaller and higher.
            AudioClip swing = Blessings.ShellGrenade.BurstSound ?? SlashSound(hero);
            int hits = 0;
            int need = Mathf.Max(1, GS.ShellHatchHits);
            BorrowedLightMod.Instance.Log($"Hatch: waiting for {need} nail strike(s) (cocoon {(hc != null ? "made" : "missing")}, floor {floor:0.00}, swing sound {swing?.name ?? "none"})");
            bool brokenElse = false;
            // 0.9.295 (user: lifeseeds struck at once weren't banked): lifeblood can only be added once the HUD's masks
            // have all appeared. They're hurried along in the dark, and the cocoon doesn't break until they have
            // (a strike past the last still knocks on it), HudWait seconds at the most.
            float hudFor = 0f;
            bool hudSaid = false;
            while (hits < need || (hudFor < HudWait && !HudReady()))
            {
                hudFor += Time.deltaTime;
                HurryHud();
                if (!hudSaid && HudReady()) { hudSaid = true; BorrowedLightMod.Instance.Log($"Hatch: the HUD is ready for lifeblood after {hudFor:0.0}s in the dark"); }
                if (hc != null && Activated(hc)) { brokenElse = true; BorrowedLightMod.Instance.Log("Hatch: the cocoon broke by something else; on with the hatching"); break; }
                FollowCamera();
                Hush(music);
                Hold(hero);
                if (hc != null) HangFromTop(hc.gameObject.transform.root.gameObject);
                HeroActions a = InputHandler.Instance?.inputActions;
                if (a != null && a.attack.WasPressed && !GameManager.instance.isPaused)
                {
                    hits++;
                    if (swing != null) Sfx.PlayPitched(swing, GS.ShellHatchStrikeVolume, GS.ShellHatchStrikePitch * UnityEngine.Random.Range(0.95f, 1.05f));
                    if ((hits < need || (hudFor < HudWait && !HudReady())) && hc != null) { Struck(hc); GameManager.instance.StartCoroutine(Shake(hc.transform, 0.18f, 0.08f + 0.04f * Mathf.Min(hits, need))); }
                    BorrowedLightMod.Instance.Log($"Hatch: strike {hits} of {need}");
                }
                if (hc == null && hits == 0 && a != null && (a.jump.WasPressed || a.left.WasPressed || a.right.WasPressed)) hits = need;   // no cocoon: any press goes on
                yield return null;
            }

            if (!HudReady()) BorrowedLightMod.Instance.LogWarn($"Hatch: the HUD still wasn't ready for lifeblood after {hudFor:0.0}s; hatching anyway");

            // It bursts, and the Knight drops out of it (0.9.288, the user: they fall and flop to the ground).
            Vector3 drop = hero.transform.position;
            if (hc != null)
            {
                Renderer[] body = Pictures(hc.gameObject.transform.root.gameObject);
                if (body.Length > 0) drop = new Vector3(body.Average(r => r.bounds.center.x), body.Average(r => r.bounds.center.y), hero.transform.position.z);
            }
            if (hc != null && !brokenElse) Burst(hc);
            if (hc != null) GameManager.instance.StartCoroutine(SlowSeeds());
            Blessings.ShellLifeblood.WildInTown = true;
            hero.transform.position = drop;
            if (rb != null) { rb.isKinematic = false; rb.velocity = Vector2.zero; }
            hero.AffectedByGravity(true);
            if (knight != null) knight.enabled = true;
            if (hc != null) GameManager.instance.StartCoroutine(ClearSplat(cocoon));
            // 0.9.298 (user): the HUD and control come with the burst, not once they've landed and risen.
            bool early = GS.ShellHatchControlAtOnce;
            moved = false;
            if (early) SlideHud("IN");
            Blessings.FocusTakeover.Play(hero, "Collect Magical Fall", "Airborne");
            BorrowedLightMod.Instance.Log($"Hatch: the cocoon bursts; the Knight drops from {drop.y:0.0} to the floor at {floor:0.0}");

            // Dirtmouth comes into view as they fall; the music after.
            float fade = Mathf.Max(0.05f, GS.ShellHatchFade);
            SpriteRenderer dark = overlay != null ? overlay.GetComponent<SpriteRenderer>() : null;
            bool landed = false;
            float t0 = 0f;
            int frames = 0;
            for (; t0 < Mathf.Max(fade, 6f) && (!landed || t0 < fade); t0 += Time.deltaTime)
            {
                if (early)
                {
                    // A few frames on, so the strike that broke the cocoon isn't a slash too.
                    if (++frames == 3)
                    {
                        Safety.ControlRestore.Holding = false;
                        hero.cState.invulnerable = false;
                        hero.RegainControl();
                        BorrowedLightMod.Instance.Log("Hatch: the Knight is the player's from here, still falling");
                    }
                    else if (frames > 3) TakenOver(hero);
                    if (!landed) hero.ResetHardLandingTimer();
                }
                FollowCamera();
                Hush(music);
                if (dark != null) dark.color = new Color(0f, 0f, 0f, Mathf.Clamp01(1f - t0 / fade));
                if (!early && hero.acceptingInput) hero.RelinquishControl();
                if (rb != null && (!early || frames < 3)) rb.velocity = new Vector2(0f, rb.velocity.y);
                if (!landed && t0 > 0.15f && (hero.cState.onGround || hero.transform.position.y <= floor + 0.9f || (rb != null && rb.velocity.y > -0.05f && t0 > 0.5f)))
                {
                    landed = true;
                    if (!moved) GameManager.instance.StartCoroutine(Flop(hero, early));
                }
                yield return null;
            }
            if (overlay != null) UnityEngine.Object.Destroy(overlay);
            overlay = null;
            if (!landed) { landed = true; if (!moved) GameManager.instance.StartCoroutine(Flop(hero, early)); }
            while (flopping) { Hush(music); if (!early && hero.acceptingInput) hero.RelinquishControl(); yield return null; }
            if (early && !moved && !hero.cState.transitioning && PlayerData.instance != null && !PlayerData.instance.atBench) hero.StartAnimationControl();
            Finish(early ? null : hero, music, volumes, true);
        }

        private static bool flopping;

        // 0.9.298: once the player does anything, the hatching's poses end and the Knight moves as ever.
        private static bool moved;

        private static bool TakenOver(HeroController hero)
        {
            if (moved) return true;
            HeroActions a = InputHandler.Instance?.inputActions;
            bool resting = PlayerData.instance != null && PlayerData.instance.atBench;
            if (resting) { moved = true; return true; }   // a bench has them: its own poses
            if (a == null || GameManager.instance.isPaused) return false;
            if (!(a.left.IsPressed || a.right.IsPressed || a.up.IsPressed || a.down.IsPressed || a.jump.IsPressed || a.dash.IsPressed
                || a.attack.WasPressed || a.cast.IsPressed || a.quickCast.IsPressed || a.superDash.IsPressed || a.dreamNail.IsPressed || a.quickMap.IsPressed)) return false;
            moved = true;
            hero.StartAnimationControl();
            BorrowedLightMod.Instance.Log("Hatch: the player moved; the hatching's poses end there");
            return true;
        }

        /// <summary>
        /// 0.9.298 (user: bright pixels above the health bar): the cocoon's "Splat Effect" stops on a last picture of a
        /// pixel or two, and what's left of the cocoon hangs above the bench for as long as the room's up. Gone once it has played.
        /// </summary>
        private static IEnumerator ClearSplat(GameObject from)
        {
            yield return new WaitForSeconds(2f);
            if (from == null) yield break;
            var cleared = new List<string>();
            foreach (Renderer r in from.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r.GetComponentInParent<ScuttlerControl>() != null) continue;   // 0.9.299: a lifeseed's own effects are left to it
                bool speck = r.GetComponent<tk2dBaseSprite>() != null && Mathf.Max(r.bounds.size.x, r.bounds.size.y) < 0.3f;
                if (r.gameObject.name != "Splat Effect" && !speck) continue;
                cleared.Add(r.gameObject.name);
                r.enabled = false;
            }
            BorrowedLightMod.Instance.Log($"Hatch: the burst's leftovers cleared: {(cleared.Count > 0 ? string.Join(", ", cleared.Distinct().Take(6).ToArray()) + $" ({cleared.Count})" : "none found")}");
        }

        /// <summary>Flat on the floor and up again, as the Pale Plancha's miss: the landing, the turn (the clips draw the head on the other side), lying, rising.</summary>
        private static IEnumerator Flop(HeroController hero, bool early)
        {
            flopping = true;
            // 0.9.289 (user: lifeseeds struck before the HUD was back gave nothing): the HUD comes back as they land.
            SlideHud("IN");
            try { (typeof(GameCameras).GetField("cameraShakeFSM")?.GetValue(GameCameras.instance) as PlayMakerFSM)?.SendEvent("AverageShake"); } catch (Exception) { }
            try { hero.GetComponent<HeroAudioController>()?.PlaySound(GlobalEnums.HeroSounds.HARD_LANDING); } catch (Exception) { }
            float land = Blessings.FocusTakeover.Play(hero, "Collect Magical Land");
            for (float t = 0f; t < Mathf.Max(0.1f, land); t += Time.deltaTime) { if (early && TakenOver(hero)) { flopping = false; yield break; } yield return null; }
            if (hero.cState.facingRight) hero.FaceLeft(); else hero.FaceRight();
            Blessings.FocusTakeover.Play(hero, "Prostrate");
            for (float t = 0f; t < Mathf.Max(0f, GS.ShellHatchFloorTime); t += Time.deltaTime) { if (early && TakenOver(hero)) { flopping = false; yield break; } yield return null; }
            float rise = Blessings.FocusTakeover.Play(hero, GS.ShellHatchRiseClip, "Prostrate Rise", "Wake Up Ground");
            for (float t = 0f; t < Mathf.Max(0.2f, rise); t += Time.deltaTime) { if (early && TakenOver(hero)) { flopping = false; yield break; } yield return null; }
            BorrowedLightMod.Instance.Log($"Hatch: landed flat ({land:0.00}s), lay {GS.ShellHatchFloorTime:0.0}s, rose ({rise:0.00}s)");
            flopping = false;
        }

        private static void Finish(HeroController hero, AudioSource[] music, Dictionary<AudioSource, float> volumes, bool hatched)
        {
            if (overlay != null) UnityEngine.Object.Destroy(overlay);
            overlay = null;
            if (hero != null)
            {
                MeshRenderer knight = hero.GetComponent<MeshRenderer>();
                if (knight != null) knight.enabled = true;
                hero.cState.invulnerable = false;
                hero.StartAnimationControl();
                hero.RegainControl();
            }
            SlideHud("IN");
            foreach (GameObject g in hidden) if (g != null) g.SetActive(true);
            hidden.Clear();
            GameManager.instance.StartCoroutine(MusicBack(music, volumes));

            // From now on the run is like any other: its respawn is Dirtmouth's bench.
            PlayerData pd = PlayerData.instance;
            if (pd != null)
            {
                pd.respawnScene = LoopChain.HubScene;
                pd.respawnMarkerName = "RestBench";
                pd.respawnType = 1;
            }
            if (BorrowedLightMod.LS != null) BorrowedLightMod.LS.ShellHatchDue = false;
            Safety.ControlRestore.Holding = false;
            running = false;
            BorrowedLightMod.Instance.Log($"Hatch: {(hatched ? "done" : "skipped")}; the respawn is Dirtmouth's bench from now on");
        }

        // ---------------------------------------------------------------- the cocoon

        /// <summary>
        /// 0.9.287 (user: the remnant hung lower than before): only the cocoon's own drawn pieces (tk2d sprites)
        /// set its height; a glow or particle renderer reached well above them.
        /// </summary>
        private static Renderer[] Pictures(GameObject root)
        {
            Renderer[] all = root.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && r.gameObject.activeInHierarchy && !(r is ParticleSystemRenderer)).ToArray();
            Renderer[] tk = all.Where(r => r.GetComponent<tk2dBaseSprite>() != null).ToArray();
            return tk.Length > 0 ? tk : all;
        }

        private static void HangFromTop(GameObject root)
        {
            float? top = ViewTop(root.transform.position.z);
            Renderer[] rs = Pictures(root);
            if (!top.HasValue || rs.Length == 0) return;
            float highest = rs.Max(r => r.bounds.max.y);
            // 0.9.288 (user): its top at the top of what the Knight sees looking up (the camera rises ShellHatchLookUp then).
            float shift = top.Value + GS.ShellHatchLookUp + GS.ShellHatchTopOffset - highest;
            if (Mathf.Abs(shift) > 0.01f) root.transform.position += new Vector3(0f, shift, 0f);
        }

        /// <summary>0.9.287 (user): the hatching's two lifeseeds run at half speed (ShellHatchSeedSpeed).</summary>
        private static IEnumerator SlowSeeds()
        {
            yield return new WaitForSeconds(0.15f);
            float k = Mathf.Clamp(GS.ShellHatchSeedSpeed, 0.05f, 4f);
            var lines = new List<string>();
            // 0.9.288: the lifeseed's run is ScuttlerControl's (maxSpeed, acceleration), not its machines'; and
            // (the user) they stay about the bench, wandering between Sly's door and the Stag Station.
            float[] range = Range();
            foreach (ScuttlerControl sc in UnityEngine.Object.FindObjectsOfType<ScuttlerControl>().Where(o => o.gameObject.activeInHierarchy).ToList())
            {
                float max = Field<float>(sc, "maxSpeed"), acc = Field<float>(sc, "acceleration");
                SetField(sc, "maxSpeed", max * k);
                SetField(sc, "acceleration", acc * k);
                var leash = sc.gameObject.AddComponent<SeedLeash>();
                leash.Init(sc, range[0], range[1], max * k, Mathf.Max(1f, acc * k));
                lines.Add($"{sc.gameObject.name}: speed {max:0.#}->{max * k:0.#}, acceleration {acc:0.#}->{acc * k:0.#}");
            }
            BorrowedLightMod.Instance.Log($"Hatch: lifeseeds slowed: {(lines.Count > 0 ? string.Join(" | ", lines) : "none found")}");
        }

        private static float[] Range()
        {
            try
            {
                float[] v = (GS.ShellHatchSeedRange ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(t => float.Parse(t, CultureInfo.InvariantCulture)).ToArray();
                if (v.Length >= 2) return new[] { Mathf.Min(v[0], v[1]), Mathf.Max(v[0], v[1]) };
            }
            catch (Exception) { }
            return new[] { 121.5f, 142f };
        }

        private static T Field<T>(object o, string name)
        {
            object v = o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(o);
            return v is T t ? t : default(T);
        }

        private static void SetField(object o, string name, object value) =>
            o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(o, value);

        /// <summary>
        /// 0.9.288 (user): the hatching's lifeseeds stay about the bench. Once one has landed, its own run (away
        /// from the Knight, out of the room) is called off each time it starts, and it wanders instead: to a spot
        /// between Sly's door and the Stag Station, a pause, another spot. Struck, it heals as ever.
        /// </summary>
        private sealed class SeedLeash : MonoBehaviour
        {
            private ScuttlerControl sc;
            private Rigidbody2D body;
            private tk2dSpriteAnimator anim;
            private float min, max, speed, accel, target, pause;
            private bool moving, logged;
            private int seenBlue = -1;

            // 0.9.289 (user): a lifeseed struck while the HUD was away gave no mask (the HUD adds it, and wasn't
            // there to hear). Each one collected is checked a moment later and its mask given if it's missing.
            private static int baseBlue = -1, collected;
            private static float lastCollected;

            private static void Collected(int blueBefore)
            {
                lastCollected = Time.time;
                if (baseBlue < 0) { baseBlue = blueBefore; collected = 0; GameManager.instance.StartCoroutine(CheckMasks()); }
                collected++;
            }

            private static IEnumerator CheckMasks()
            {
                // 0.9.298: a lifeseed gives its mask 1.2 s after it's struck. Counted 1.2 s after the first one, a second struck
                // meanwhile looked short of its mask, was given it, and then gave its own too (3 banked from 2).
                while (Time.time - lastCollected < 2f) yield return null;
                for (float t = 0f; t < 12f && !HudReady(); t += Time.deltaTime) yield return null;   // 0.9.295: given before then, they'd be lost
                PlayerData pd = PlayerData.instance;
                int want = baseBlue + collected;
                if (pd != null && pd.healthBlue < want)
                {
                    int missing = want - pd.healthBlue;
                    for (int i = 0; i < missing; i++) { EventRegister.SendEvent("ADD BLUE HEALTH"); yield return new WaitForSeconds(0.08f); }
                    yield return new WaitForSeconds(0.4f);
                    if (pd.healthBlue < want) pd.healthBlue = want;
                    BorrowedLightMod.Instance.Log($"Hatch: {collected} lifeseed(s) collected but {missing} mask(s) missing; given (lifeblood now {pd.healthBlue})");
                }
                else BorrowedLightMod.Instance.Log($"Hatch: {collected} lifeseed(s) collected, their mask(s) given");
                baseBlue = -1;
            }

            public void Init(ScuttlerControl sc, float min, float max, float speed, float accel)
            {
                this.sc = sc; this.min = min; this.max = max; this.speed = Mathf.Max(0.5f, speed); this.accel = accel;
                body = sc.GetComponent<Rigidbody2D>();
                anim = sc.GetComponent<tk2dSpriteAnimator>();
                target = Mathf.Clamp(transform.position.x, min, max);
                pause = 0.5f;
            }

            private void Update()
            {
                if (sc == null || body == null || !Field<bool>(sc, "alive")) { if (sc != null && seenBlue >= 0) Collected(seenBlue); Destroy(this); return; }
                if (PlayerData.instance != null) seenBlue = PlayerData.instance.healthBlue;
                if (!Field<bool>(sc, "landed")) return;
                Coroutine run = Field<Coroutine>(sc, "runRoutine");
                if (run != null) { sc.StopCoroutine(run); SetField(sc, "runRoutine", null); }
                if (Field<Coroutine>(sc, "bounceRoutine") != null) return;
                if (!logged) { logged = true; BorrowedLightMod.Instance.Log($"Hatch: a lifeseed wanders between {min:0.0} and {max:0.0}"); }

                float x = transform.position.x;
                if (pause > 0f)
                {
                    pause -= Time.deltaTime;
                    body.velocity = new Vector2(Mathf.MoveTowards(body.velocity.x, 0f, accel * Time.deltaTime * 3f), body.velocity.y);
                    if (moving && Mathf.Abs(body.velocity.x) < 0.05f) { moving = false; anim?.Pause(); }
                    if (pause <= 0f) target = UnityEngine.Random.Range(min, max);
                    return;
                }
                float dir = Mathf.Sign(target - x);
                if (Mathf.Abs(target - x) < 0.3f) { pause = UnityEngine.Random.Range(0.6f, 2.2f); return; }
                if (!moving)
                {
                    moving = true;
                    if (anim != null) { anim.Resume(); string ra = Field<string>(sc, "runAnim"); if (!string.IsNullOrEmpty(ra)) anim.Play(ra); }
                }
                body.velocity = new Vector2(Mathf.MoveTowards(body.velocity.x, dir * speed, accel * Time.deltaTime), body.velocity.y);
                Vector3 sca = transform.localScale;
                transform.localScale = new Vector3(Mathf.Abs(sca.x) * dir, sca.y, sca.z);
            }
        }

        private static bool Activated(HealthCocoon hc)
        {
            try { return typeof(HealthCocoon).GetField("activated", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(hc) is bool b && b; }
            catch (Exception) { return false; }
        }

        /// <summary>The top of the camera's view at depth z (the camera is a perspective one).</summary>
        private static float? ViewTop(float z)
        {
            Camera cam = GameCameras.instance != null ? GameCameras.instance.mainCamera : Camera.main;
            if (cam == null || cam.orthographic) return null;
            return cam.transform.position.y + (z - cam.transform.position.z) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        }

        /// <summary>
        /// 0.9.286 (user): the Knight is held still and unseen every frame while it's dark. In 0.9.285 they were
        /// held once, and the game's own arrival (and the control watch) gave them back before the hatching.
        /// </summary>
        private static void Hold(HeroController hero)
        {
            Safety.ControlRestore.Holding = true;
            if (hero.acceptingInput) hero.RelinquishControl();
            hero.StopAnimationControl();
            hero.cState.invulnerable = true;
            MeshRenderer knight = hero.GetComponent<MeshRenderer>();
            if (knight != null && knight.enabled) knight.enabled = false;
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = new Vector2(0f, rb.velocity.y);
        }

        private static HealthCocoon MakeCocoon(Vector3 at, float? top)
        {
            GameObject template = Blessings.ShellGrenade.CocoonTemplate;
            if (template == null) return null;
            cocoon = UnityEngine.Object.Instantiate(template);
            cocoon.name = "BorrowedLight Hatch Cocoon";
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cocoon, UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            foreach (PersistentBoolItem p in cocoon.GetComponentsInChildren<PersistentBoolItem>(true)) UnityEngine.Object.DestroyImmediate(p);
            cocoon.transform.position = at;
            cocoon.SetActive(true);
            HealthCocoon hc = cocoon.GetComponent<HealthCocoon>() ?? cocoon.GetComponentInChildren<HealthCocoon>(true);
            // Only the three strikes break it: its own trigger switched off (Unity sends trigger messages to disabled scripts).
            foreach (Collider2D c in cocoon.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;
            // Sat on the floor, and in front of the dark.
            // 0.9.286 (user): it hangs, as in the Ancestral Mound: its top at the top of the view (so what's left
            // after the burst hangs from beyond the screen's edge, not in mid-air); sat on the floor without a camera.
            Renderer[] rs = Pictures(cocoon);
            BorrowedLightMod.Instance.Log("Hatch: the cocoon's pictures: " + string.Join("; ", cocoon.GetComponentsInChildren<Renderer>(true)
                .Select(r => $"{r.gameObject.name} ({r.GetType().Name}{(r.GetComponent<tk2dBaseSprite>() != null ? ", tk2d" : "")}{(r.enabled && r.gameObject.activeInHierarchy ? "" : ", off")}) y {r.bounds.min.y:0.00}..{r.bounds.max.y:0.00}")));
            if (rs.Length > 0)
            {
                if (top.HasValue)
                {
                    HangFromTop(cocoon);
                }
                else
                {
                    float bottom = rs.Min(r => r.bounds.min.y);
                    cocoon.transform.position += new Vector3(0f, at.y - bottom + GS.ShellHatchSink, 0f);
                }
            }
            foreach (Renderer r in cocoon.GetComponentsInChildren<Renderer>(true)) { r.sortingLayerID = topLayer; r.sortingOrder = 32001 + Mathf.Clamp(r.sortingOrder, -100, 100) + 100; }
            if (hc != null)
            {
                try { hc.SetScuttlerAmount(Mathf.Max(0, GS.ShellHatchSeeds)); }
                catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Hatch: couldn't set the cocoon's lifeseeds to {GS.ShellHatchSeeds}: {e.Message}"); }
            }
            BorrowedLightMod.Instance.Log($"Hatch: the cocoon at {cocoon.transform.position.x:0.0}, {cocoon.transform.position.y:0.00}, " +
                $"{(top.HasValue ? $"its top at the view's top ({top.Value:0.00})" : "on the floor (no camera)")} ({rs.Length} picture(s); its script {(hc != null ? "found" : "missing")})");
            return hc;
        }

        /// <summary>A strike from inside: the cocoon's own nail-hit sparks, drawn in front of the dark.</summary>
        private static void Struck(HealthCocoon hc)
        {
            try
            {
                var effects = typeof(HealthCocoon).GetField("slashEffects", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(hc) as GameObject[];
                var origin = typeof(HealthCocoon).GetField("effectOrigin", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(hc);
                Vector3 at = hc.transform.position + (origin is Vector3 o ? o : Vector3.zero);
                if (effects == null) return;
                foreach (GameObject e in effects)
                {
                    if (e == null) continue;
                    GameObject g = e.Spawn(at);
                    g.transform.eulerAngles = new Vector3(0f, 0f, UnityEngine.Random.Range(60f, 120f));
                    foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) { r.sortingLayerID = topLayer; r.sortingOrder = 32300; }
                }
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Hatch: the strike's sparks failed: {e.Message}"); }
        }

        /// <summary>The third strike: the cocoon breaks as the game breaks it (a spell's hit, which needs no nail), flinging its lifeseeds.</summary>
        private static void Burst(HealthCocoon hc)
        {
            var hitter = new GameObject("BorrowedLight Hatch Strike") { tag = "Hero Spell" };
            hitter.transform.position = hc.transform.position;
            BoxCollider2D box = hitter.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            try { hc.SendMessage("OnTriggerEnter2D", box, SendMessageOptions.DontRequireReceiver); }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Hatch: the cocoon didn't break: {e.Message}"); }
            UnityEngine.Object.Destroy(hitter);
        }

        private static IEnumerator Shake(Transform t, float time, float size)
        {
            if (t == null) yield break;
            Vector3 home = t.position;
            for (float s = 0f; s < time && t != null; s += Time.deltaTime)
            {
                t.position = home + new Vector3(UnityEngine.Random.Range(-size, size), UnityEngine.Random.Range(-size * 0.4f, size * 0.4f), 0f);
                yield return null;
            }
            if (t != null) t.position = home;
        }

        /// <summary>The Knight's own nail swing sound (Attacks/Slash).</summary>
        private static AudioClip SlashSound(HeroController hero)
        {
            Transform slash = hero.transform.Find("Attacks/Slash");
            AudioSource src = slash != null ? slash.GetComponent<AudioSource>() : null;
            return src != null ? src.clip : null;
        }

        // ---------------------------------------------------------------- HUD and music

        private static void SlideHud(string ev)
        {
            object cams = GameCameras.instance;
            GameObject canvas = cams?.GetType().GetField("hudCanvas")?.GetValue(cams) as GameObject;
            PlayMakerFSM slide = canvas != null ? canvas.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Slide Out") : null;
            if (slide != null) slide.SendEvent(ev);
        }

        // ---------------------------------------------------------------- the HUD's readiness (0.9.295)

        private const float HudWait = 6f;
        private static GameCameras hudOf;
        private static PlayMakerFSM blue;
        private static PlayMakerFSM[] masks = new PlayMakerFSM[0];

        private static void FindHud()
        {
            GameCameras gc = GameCameras.instance;
            if (gc == null || (hudOf == gc && blue != null)) return;
            hudOf = gc;
            PlayMakerFSM[] all = gc.GetComponentsInChildren<PlayMakerFSM>(true);
            blue = all.FirstOrDefault(f => f.FsmName == "Blue Health Control");
            masks = all.Where(f => f.FsmName == "health_display").ToArray();
        }

        /// <summary>The HUD takes "ADD BLUE HEALTH" only while its lifeblood machine is idle, which it isn't until the last mask has appeared.</summary>
        private static bool HudReady()
        {
            FindHud();
            return blue == null || blue.ActiveStateName == "Idle";
        }

        /// <summary>Masks waiting their turn to appear do so now (2.5 s and more each otherwise, 9.75 s on top in a save new to King's Pass).</summary>
        private static void HurryHud()
        {
            FindHud();
            foreach (PlayMakerFSM m in masks)
                if (m != null && m.gameObject.activeInHierarchy && (m.ActiveStateName == "Load Animation?" || m.ActiveStateName == "First Pause")) m.SendEvent("FINISHED");
        }

        private static AudioSource[] MusicSources() =>
            typeof(AudioManager).GetField("musicSources", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                ?.GetValue(GameManager.instance.AudioManager) as AudioSource[] ?? new AudioSource[0];

        private static void Hush(AudioSource[] music)
        {
            foreach (AudioSource s in music) if (s != null) s.volume = 0f;
        }

        private static IEnumerator MusicBack(AudioSource[] music, Dictionary<AudioSource, float> volumes)
        {
            float time = Mathf.Max(0.1f, GS.ShellHatchMusicFade);
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                foreach (AudioSource s in music) if (s != null) s.volume = volumes.TryGetValue(s, out float v) ? v * t / time : t / time;
                yield return null;
            }
            foreach (AudioSource s in music) if (s != null) s.volume = volumes.TryGetValue(s, out float v) ? v : 1f;
        }
    }
}
