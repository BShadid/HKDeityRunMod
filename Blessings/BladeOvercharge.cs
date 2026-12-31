using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The second charge (0.9.160): how a trained nail art (a Blade training voucher spent in a dojo)
    /// is drawn. Keep holding the nail once the art is charged and the charge goes up again: the
    /// game's own charging swirl and its sound play a second time, then a second charged ring settles
    /// over the first, a little larger, with the game's flash, shake and "charged" sound, so the Knight
    /// wears a doubled, brighter halo. Let go then and the art comes out trained.
    ///
    /// Blade runs only, once any art is trained. The second charge takes twice as long as the first
    /// (<see cref="GlobalSettings.BladeOverchargeFactor"/>), at least <see cref="GlobalSettings.BladeOverchargeMin"/>,
    /// or <see cref="GlobalSettings.BladeOverchargeTime"/> if set. A trained art let go from it throws
    /// its teaching picture up behind the Knight, where they let go, which then fades (0.9.161). Which art comes out is only known on
    /// release (as in the game), so the second charge is there for all three; an untrained art let go
    /// from it comes out as usual. What training does to each art is still to come; for now an
    /// overcharged release of a trained art is logged and reported to <see cref="Released"/>.
    ///
    /// The pictures are copies of the Knight's own charge effects (HeroController's artChargeEffect,
    /// artChargedEffect and artChargedFlash), made beside them and gone when the charge ends.
    /// </summary>
    internal class BladeOvercharge : MonoBehaviour
    {
        private static BladeOvercharge instance;
        private static LocalSettings LS => BorrowedLightMod.LS;

        /// <summary>An overcharged art let go: Cyclone, Great or Dash, and whether it's trained.</summary>
        public static event Action<string, bool> Released;

        /// <summary>When the second charge was last let go (0.9.174): an art's first strike can land before the art is seen.</summary>
        public static float Level2ReleasedAt { get; private set; } = -10f;

        public static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("BorrowedLight Blade Overcharge");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BladeOvercharge>();
        }

        private static bool Allowed => LS != null && LS.IsBorrowedLight && BlessingRules.Current?.Id == "Blade" && LS.BladeArtsTrained.Count > 0;

        private HeroController hero;
        private GameObject chargeFx, chargedFx, flashFx;
        private AudioClip chargeClip, chargedClip;
        private FieldInfo chargeTimeField;
        private readonly Dictionary<string, GameObject> arts = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, bool> wasOn = new Dictionary<string, bool>();

        private float extra;           // held past the first charge
        private bool level2;           // the second charge is complete
        private bool swirlSounded;
        private GameObject swirl, ring, flash;
        private float releasedAt = -10f;
        private bool releasedLevel2;
        private Vector3 releasedPos;
        private bool releasedFacingRight;
        private int releasedLayer, releasedOrder;
        private bool loggedFirst;

        private void Find(HeroController h)
        {
            hero = h;
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type t = typeof(HeroController);
            T Get<T>(string name) where T : class => t.GetField(name, any)?.GetValue(h) as T;
            chargeFx = Get<GameObject>("artChargeEffect");
            chargedFx = Get<GameObject>("artChargedEffect");
            flashFx = Get<GameObject>("artChargedFlash");
            chargeClip = Get<AudioClip>("nailArtCharge");
            chargedClip = Get<AudioClip>("nailArtChargeComplete");
            chargeTimeField = t.GetField("nailChargeTime", any);
            arts.Clear();
            wasOn.Clear();
            var all = h.GetComponentsInChildren<Transform>(true);
            GameObject Named(string name) => all.FirstOrDefault(x => x.name == name)?.gameObject;
            arts["Cyclone"] = Named("Cyclone Slash");
            arts["Great"] = Named("Great Slash");
            arts["Dash"] = Named("Dash Slash");
            BorrowedLightMod.Instance.Scout("Blade overcharge: the Knight's charge effects: " +
                $"swirl {(chargeFx != null ? chargeFx.name : "missing")}, ring {(chargedFx != null ? chargedFx.name : "missing")}, " +
                $"flash {(flashFx != null ? flashFx.name : "missing")}; sounds {chargeClip?.name ?? "none"} / {chargedClip?.name ?? "none"}; " +
                $"arts {string.Join(", ", arts.Select(kv => kv.Key + (kv.Value != null ? "" : " missing")).ToArray())}");
        }

        private float SecondChargeTime
        {
            get
            {
                float set = BorrowedLightMod.GS.BladeOverchargeTime;
                if (set > 0f) return set;
                float first = chargeTimeField != null && hero != null ? (float)chargeTimeField.GetValue(hero) : 1.35f;
                // Twice as long as the first charge took (0.9.161): the second ring is earned.
                return Mathf.Max(BorrowedLightMod.GS.BladeOverchargeMin, first * Mathf.Max(0.1f, BorrowedLightMod.GS.BladeOverchargeFactor));
            }
        }

        private void LateUpdate()
        {
            HeroController h = HeroController.instance;
            if (h == null) { Clear(); return; }
            if (h != hero) Find(h);

            bool holding = h.cState.nailCharging;
            bool charged = chargedFx != null && chargedFx.activeSelf;
            if (Flickering(h, charged)) return;
            if (!Allowed || !holding || !charged)
            {
                // 0.9.179: broken off with the button still held (a mushroom's bounce, a recoil) is not a
                // release. Held as it was for a moment in case the charge comes straight back; if not, the
                // second charge is dropped quietly, never let go as if from the second ring.
                if ((extra > 0f || level2) && Allowed && AttackHeld())
                {
                    if (brokenAt < 0f) { brokenAt = Time.time; LogBroken(h, holding, charged); }
                    if (Time.time - brokenAt <= Mathf.Max(0f, BorrowedLightMod.GS.BladeOverchargeResume)) { WatchArts(); return; }
                    if (brokenLogs <= 6) BorrowedLightMod.Instance.Log($"Blade overcharge: the charge didn't come back within {BorrowedLightMod.GS.BladeOverchargeResume:0.00} s; the second charge is dropped (not let go)");
                    releasedLevel2 = false;
                    Clear();
                    WatchArts();
                    return;
                }
                if (extra > 0f || level2)
                {
                    releasedAt = Time.time;   // before the arts are looked at: one can come out this very frame
                    if (level2) Level2ReleasedAt = Time.time;
                    releasedLevel2 = level2;
                    releasedPos = h.transform.position;   // the backdrop stays here, not with the Knight
                    releasedFacingRight = h.cState.facingRight;
                    MeshRenderer body = h.GetComponent<MeshRenderer>();
                    releasedLayer = body != null ? body.sortingLayerID : 0;
                    releasedOrder = body != null ? body.sortingOrder : 0;
                }
                Clear();
                WatchArts();
                return;
            }
            if (brokenAt >= 0f)
            {
                if (brokenLogs <= 6) BorrowedLightMod.Instance.Log($"Blade overcharge: the charge came back after {Time.time - brokenAt:0.00} s; carried on where it was");
                brokenAt = -1f;
            }
            WatchArts();

            extra += Time.deltaTime;
            float need = SecondChargeTime;
            if (!level2 && extra < need)
            {
                if (swirl == null && chargeFx != null)
                {
                    swirl = Copy(chargeFx, 1f);
                    if (!swirlSounded && chargeClip != null) Sfx.Play(chargeClip, 1f);
                    swirlSounded = true;
                }
                return;
            }
            if (level2) return;

            // The second charge complete: the swirl gives way to a second ring over the first.
            level2 = true;
            if (swirl != null) { Destroy(swirl); swirl = null; }
            float grow = Mathf.Max(1f, BorrowedLightMod.GS.BladeOverchargeScale);
            if (chargedFx != null) ring = Copy(chargedFx, grow);
            if (flashFx != null && !LessFlashing.NailArtFlashesOff)   // 0.9.176: Less Flashing Lights respected
            {
                flash = Copy(flashFx, grow);
                Destroy(flash, 1.5f);
            }
            if (chargedClip != null) Sfx.PlayPitched(chargedClip, 1f, 0.85f);   // the same "charged", a touch deeper
            try { (typeof(GameCameras).GetField("cameraShakeFSM")?.GetValue(GameCameras.instance) as PlayMakerFSM)?.SendEvent("EnemyKillShake"); }
            catch (Exception) { }
            if (!loggedFirst)
                BorrowedLightMod.Instance.Log($"Blade overcharge: second charge complete after {need:0.00} s more (the first charge {(chargeTimeField != null ? ((float)chargeTimeField.GetValue(hero)).ToString("0.00") : "?")} s; " +
                    $"BladeOverchargeTime {BorrowedLightMod.GS.BladeOverchargeTime:0.##}, factor {BorrowedLightMod.GS.BladeOverchargeFactor:0.##}; ring {(ring != null ? "doubled" : "missing")}, x{grow:0.00})");
            loggedFirst = true;
        }

        /// <summary>A copy of one of the Knight's charge effects beside it, playing from its start.</summary>
        private static GameObject Copy(GameObject original, float grow)
        {
            GameObject c = Instantiate(original, original.transform.parent);
            c.name = original.name + " (Blade overcharge)";
            c.transform.localPosition = original.transform.localPosition + new Vector3(0f, 0f, -0.001f);
            c.transform.localRotation = original.transform.localRotation;
            c.transform.localScale = original.transform.localScale * grow;
            c.SetActive(true);
            foreach (tk2dSpriteAnimator a in c.GetComponentsInChildren<tk2dSpriteAnimator>(true))
                if (a.DefaultClip != null || a.CurrentClip != null) a.PlayFromFrame(0);
            foreach (ParticleSystem p in c.GetComponentsInChildren<ParticleSystem>(true)) p.Play();
            return c;
        }

        /// <summary>Which art came out, and whether it was let go from the second charge.</summary>
        private void WatchArts()
        {
            foreach (var kv in arts)
            {
                bool on = kv.Value != null && kv.Value.activeInHierarchy;
                bool before = wasOn.TryGetValue(kv.Key, out bool b) && b;
                wasOn[kv.Key] = on;
                if (!on || before) continue;
                if (!releasedLevel2 || Time.time - releasedAt > 0.5f) continue;
                releasedLevel2 = false;
                bool trained = LS != null && LS.BladeArtsTrained.Contains(kv.Key);
                BorrowedLightMod.Instance.Log($"Blade overcharge: {kv.Key} Slash let go from the second charge ({(trained ? "trained" : "not trained: as usual")})");
                try { Released?.Invoke(kv.Key, trained); }
                catch (Exception e) { BorrowedLightMod.Instance.LogError($"Blade overcharge: {e}"); }
                if (trained)
                {
                    // Dash Slash's is put up by the delayed cut (0.9.173): at its first foe, in step with the
                    // flash, or as the dash ends if it meets none.
                    // Great Slash's stays away while the Shade Stroke paints (0.10.15, user): a white crescent under black ink.
                    if (kv.Key == "Dash" || (kv.Key == "Great" && ShadeStroke.Painting)) { }
                    else Backdrop(kv.Key, releasedPos);   // returns the picture; not needed here
                }
            }
        }

        // ---- The backdrop (0.9.161) ----

        /// <summary>The picture each art is taught with (the game's own, as in its inventory), and the copy shipped with the mod if it isn't loaded.</summary>
        private static string Picture(string art) => art == "Cyclone" ? "_0001_charge_cyclone" : art == "Great" ? "_0002_charge_slash" : "charge_dash_slash";
        private static string Fallback(string art) => art == "Cyclone" ? "art_cyclone" : art == "Great" ? "art_great" : "art_dash";
        private static readonly Dictionary<string, Sprite> pictures = new Dictionary<string, Sprite>();
        private static ItemChanger.Internal.SpriteManager shipped;
        private static bool backdropLogged;

        private static Sprite PictureOf(string art, out float fit)
        {
            fit = 1f;
            string name = Picture(art);
            if (pictures.TryGetValue(name, out Sprite s) && s != null) { fit = s.name == name ? 1f : s.pixelsPerUnit / 64f; return s; }
            s = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(x => x != null && x.name == name);
            string from = "the game";
            if (s == null)
            {
                try
                {
                    shipped = shipped ?? new ItemChanger.Internal.SpriteManager(typeof(BorrowedLightMod).Assembly, "BorrowedLight.Resources.");
                    s = shipped.GetSprite(Fallback(art));
                    from = "the mod's copy";
                }
                catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Blade overcharge: no picture for {art}: {e.Message}"); }
            }
            if (s == null) return null;
            pictures[name] = s;
            fit = s.name == name ? 1f : s.pixelsPerUnit / 64f;   // the mod's copy drawn at the game's 64 px a unit
            BorrowedLightMod.Instance.Log($"Blade overcharge: {art} Slash's backdrop is {name} from {from} ({s.rect.width:0}x{s.rect.height:0} px)");
            return s;
        }

        /// <summary>
        /// The art's teaching picture behind the Knight where they let go (Dash Slash: where the dash
        /// ends), turned their way: in fast, a moment held, then swelling slightly as it fades. It
        /// stays put, not following the Knight.
        /// </summary>
        // How far the Knight still travels once the Dash Slash's cut starts (it starts mid-dash, about
        // 20 frames before the dash ends). Starts at BladeDashLead and learns from each dash.
        private static float dashLead = -1f;
        private static int dashesMeasured;

        /// <summary>
        /// Dash Slash's backdrop (0.9.164): up the moment the cut starts, at where the dash will end
        /// (the rest of the dash ahead, short of any wall), then eased onto where it did end, in case
        /// the guess was off (a wall, a slope, the dash cut short).
        /// </summary>
        /// <summary>Dash Slash's backdrop, now (for the delayed cut's moment): where the dash will end.</summary>
        public static void ShowDashBackdrop(GameObject slash)
        {
            if (instance != null) instance.StartCoroutine(instance.DashBackdrop(slash));
        }

        private System.Collections.IEnumerator DashBackdrop(GameObject slash)
        {
            HeroController h = HeroController.instance;
            if (h == null) yield break;
            if (dashLead < 0f) dashLead = Mathf.Max(0f, BorrowedLightMod.GS.BladeDashLead);
            float dir = releasedFacingRight ? 1f : -1f;
            Vector3 start = h.transform.position;
            float lead = dashLead;
            Collider2D body = h.GetComponent<Collider2D>();
            Vector2 from = body != null ? (Vector2)body.bounds.center : (Vector2)start;
            float half = body != null ? body.bounds.extents.x : 0.4f;
            RaycastHit2D wall = Physics2D.Raycast(from, new Vector2(dir, 0f), lead + half, 1 << 8);
            if (wall.collider != null) lead = Mathf.Max(0f, wall.distance - half);
            float guess = start.x + dir * lead;
            GameObject go = Backdrop("Dash", new Vector3(guess, start.y, start.z));

            // The dash ends: the cut over, or the Knight stopped (a second at most).
            Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
            float began = Time.time;
            yield return null;
            while (Time.time - began < 1f && slash != null && slash.activeInHierarchy && (rb == null || Mathf.Abs(rb.velocity.x) > 1f))
                yield return null;
            if (h == null) yield break;
            float landed = h.transform.position.x;
            float went = Mathf.Abs(landed - start.x);
            if (wall.collider == null && went > 0.05f)
            {
                dashLead = dashesMeasured == 0 ? went : Mathf.Lerp(dashLead, went, 0.5f);
                dashesMeasured++;
            }
            if (dashesMeasured <= 3)
                BorrowedLightMod.Instance.Log($"Blade overcharge: the Dash Slash went {went:0.00} more after its cut started (guessed {lead:0.00}{(wall.collider != null ? ", a wall ahead" : "")}); next guess {dashLead:0.00}");
            if (go == null) yield break;
            float off = landed - guess;
            if (Mathf.Abs(off) < 0.05f) yield break;
            Transform t = go.transform;
            float x0 = t.position.x;
            for (float e = 0f; e < 0.1f && t != null; e += Time.deltaTime)
            {
                t.position = new Vector3(x0 + off * Mathf.SmoothStep(0f, 1f, e / 0.1f), t.position.y, t.position.z);
                yield return null;
            }
            if (t != null) t.position = new Vector3(x0 + off, t.position.y, t.position.z);
        }

        private GameObject Backdrop(string art, Vector3 at)
        {
            Sprite pic = PictureOf(art, out float fit);
            if (pic == null) return null;
            var go = new GameObject($"BorrowedLight {art} Slash backdrop");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            // Just behind the Knight by depth, at the Knight's own sorting order (0.9.162). 0.9.161 put it
            // one order below the Knight, which in this game (where nearly everything shares order 0 and
            // is sorted by depth) drew it behind the whole room: never seen.
            go.transform.position = new Vector3(at.x, at.y + BorrowedLightMod.GS.BladeArtBackdropRaise, at.z + 0.01f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = pic;
            r.sortingLayerID = releasedLayer;
            r.sortingOrder = releasedOrder;
            // The game's pictures face left, as the Knight's own do; turned for a Knight facing right.
            bool flip = releasedFacingRight != BorrowedLightMod.GS.BladeArtBackdropFlip;
            float size = fit * Mathf.Max(0.05f, BorrowedLightMod.GS.BladeArtBackdropScale);
            // Dash Slash's picture has the Knight's figure off to one side (about 245 px right of its
            // middle, as drawn facing left): that figure, not the picture's middle, goes on the Knight.
            float anchor = art == "Dash" ? BorrowedLightMod.GS.BladeDashBackdropAnchor : 0f;
            if (anchor != 0f)
                go.transform.position += new Vector3((flip ? 1f : -1f) * anchor / pic.pixelsPerUnit * size, 0f, 0f);
            if (!backdropLogged)
                BorrowedLightMod.Instance.Log($"Blade overcharge: {art} Slash's backdrop at ({go.transform.position.x:0.0}, {go.transform.position.y:0.0}, {go.transform.position.z:0.000}), " +
                    $"layer {SortingLayer.IDToName(r.sortingLayerID)} order {r.sortingOrder}, {pic.bounds.size.x * size:0.0}x{pic.bounds.size.y * size:0.0} units, facing {(releasedFacingRight ? "right" : "left")}{(flip ? " (turned)" : "")}");
            backdropLogged = true;
            StartCoroutine(Fade(go.transform, r, size, flip));
            return go;
        }

        private static System.Collections.IEnumerator Fade(Transform t, SpriteRenderer r, float size, bool flip)
        {
            const float rise = 0.08f, hold = 0.22f, fade = 0.65f;
            float peak = Mathf.Clamp01(BorrowedLightMod.GS.BladeArtBackdropAlpha);
            for (float e = 0f; e < rise + hold + fade; e += Time.deltaTime)
            {
                if (t == null) yield break;
                float a = e < rise ? e / rise : e < rise + hold ? 1f : 1f - (e - rise - hold) / fade;
                float grow = e < rise + hold ? Mathf.Lerp(0.92f, 1f, Mathf.Clamp01(e / rise)) : 1f + 0.15f * ((e - rise - hold) / fade);
                t.localScale = new Vector3((flip ? -1f : 1f) * size * grow, size * grow, 1f);
                r.color = new Color(1f, 1f, 1f, peak * Mathf.SmoothStep(0f, 1f, a));
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        private float brokenAt = -1f;
        private int brokenLogs;

        // ---- The charge flickering (0.9.185) ----
        // With attack held and the charge full, the game turns the charged ring off whenever the Knight
        // can't charge (attacking, recoiling) and straight back on the next frame it can, with its
        // flash and its "charged" sound each time: thirty a second when something flips every frame.
        // Seen by the ring flicking on and off BladeFlickerFlips (8) times inside half a second; the
        // game's charge is then emptied (it builds again from nothing, once) and what the Knight was
        // doing is logged, for the cause.

        private bool ringWas;
        private int flips, flickerLogs;
        private float flipsFrom = -10f, flickerQuietUntil = -10f;

        private bool Flickering(HeroController h, bool charged)
        {
            if (charged == ringWas) return false;
            ringWas = charged;
            if (LS == null || !LS.IsBorrowedLight || !AttackHeld() || Time.time < flickerQuietUntil) return false;
            if (Time.time - flipsFrom > 0.5f) { flipsFrom = Time.time; flips = 0; }
            if (++flips < Mathf.Max(3, BorrowedLightMod.GS.BladeFlickerFlips)) return false;
            flickerLogs++;
            if (flickerLogs <= 4 || flickerLogs % 10 == 0)
                BorrowedLightMod.Instance.Log($"Blade overcharge: the game's charge was flickering ({flips} flips in {Time.time - flipsFrom:0.00} s, #{flickerLogs}); emptied. {Safety.GravityGuard.Describe(h)}");
            try { typeof(HeroController).GetField("nailChargeTimer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.SetValue(h, 0f); }
            catch (Exception) { }
            h.cState.nailCharging = false;
            if (chargedFx != null) chargedFx.SetActive(false);
            if (chargeFx != null) chargeFx.SetActive(false);
            AudioSource source = h.GetComponent<AudioSource>();
            if (source != null) source.Stop();
            releasedLevel2 = false;
            Clear();
            ringWas = false;
            flips = 0;
            flickerQuietUntil = Time.time + 0.3f;
            return true;
        }

        private static bool AttackHeld()
        {
            try { return InputHandler.Instance != null && InputHandler.Instance.inputActions != null && InputHandler.Instance.inputActions.attack.IsPressed; }
            catch (Exception) { return false; }
        }

        /// <summary>What the Knight was doing when the charge broke off under a held button (the first few, then every 20th).</summary>
        private void LogBroken(HeroController h, bool holding, bool charged)
        {
            brokenLogs++;
            if (brokenLogs > 6 && brokenLogs % 20 != 0) return;
            object timer = typeof(HeroController).GetField("nailChargeTimer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(h);
            BorrowedLightMod.Instance.Log($"Blade overcharge: the charge broke off with the button held (#{brokenLogs}): " +
                $"charging {holding}, game's ring {(charged ? "on" : "off")}, charge timer {timer ?? "?"}; " +
                $"bouncing {h.cState.bouncing}, shroom bouncing {h.cState.shroomBouncing}, recoiling {h.cState.recoiling}, attacking {h.cState.attacking}, " +
                $"control given up {h.controlReqlinquished}, on the ground {h.cState.onGround}; {(level2 ? "at the second ring" : $"{extra:0.00} s into the second charge")}");
        }

        private void Clear()
        {
            brokenAt = -1f;
            extra = 0f;
            level2 = false;
            swirlSounded = false;
            if (swirl != null) { Destroy(swirl); swirl = null; }
            if (ring != null) { Destroy(ring); ring = null; }
        }
    }
}
