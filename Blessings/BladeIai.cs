using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// Trained Dash Slash (0.9.170; reworked 0.9.172): the delayed cut. Let go from the second charge,
    /// the moment the dash's cut starts, the first foe in its path is chosen; then, all at once, the
    /// screen flashes white, the nail art's sound plays, the art's backdrop goes up (BladeOvercharge)
    /// and the web-escape strike appears on that foe. Through the beat (<see cref="GlobalSettings.BladeIaiDelay"/>)
    /// the foe is held still; then the cut lands on it alone: the nail's damage times
    /// <see cref="GlobalSettings.BladeIaiDamage"/> (4), a nail cut (Deep Cut counts), with a shake.
    /// No foe in the path: none of this, only the usual Dash Slash and its backdrop.
    /// </summary>
    internal class BladeIai : MonoBehaviour
    {
        private static BladeIai instance;
        private static GameObject source;

        public static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("BorrowedLight Blade Iai");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BladeIai>();
            source = go;
            HookHits();
            BladeOvercharge.Released += (art, trained) => { if (art == "Dash" && trained) instance.Begin(); };
        }

        private bool running;

        // 0.9.173: the foe is the first the Dash Slash itself strikes (0.9.172 guessed from the path when
        // the cut started, and found none). That strike is held back: nothing shows on the foe till the
        // cut lands, and then it lands with the Dash Slash's own damage added.
        private GameObject armedSlash;
        private float armedUntil;
        private HealthManager target;
        private int heldDamage;

        public static void HookHits() => On.HealthManager.Hit += OnHit;

        private static void OnHit(On.HealthManager.orig_Hit orig, HealthManager self, HitInstance hit)
        {
            BladeIai me = instance;
            // 0.9.174: a foe right beside the Knight is struck the very frame the slash appears, before
            // it's seen and the watch begins ("struck no foe" while foes fell): a Dash Slash strike just
            // after a second charge is let go arms it there and then.
            if (me != null && me.armedSlash == null && hit.Source != null && Time.time - BladeOvercharge.Level2ReleasedAt < 0.6f && TrainedDash())
            {
                GameObject slash = DashSlash();
                if (slash != null && hit.Source.transform.IsChildOf(slash.transform)) me.Arm(slash);
            }
            if (me != null && me.armedSlash != null && Time.time <= me.armedUntil && hit.Source != null
                && hit.Source.transform.IsChildOf(me.armedSlash.transform) && self != null && !self.isDead)
            {
                if (me.target == null)
                {
                    me.target = self;
                    me.heldDamage = Mathf.RoundToInt(hit.DamageDealt * Mathf.Max(0f, hit.Multiplier));
                    me.StartCoroutine(me.Cut(self));
                    return;   // held back
                }
                if (me.target == self) return;   // the same foe, struck again by the same slash: still held
            }
            orig(self, hit);
        }

        private static bool TrainedDash() =>
            BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && BorrowedLightMod.LS.BladeArtsTrained.Contains("Dash");

        private static GameObject DashSlash() =>
            HeroController.instance?.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Dash Slash")?.gameObject;

        private void Begin()
        {
            GameObject slash = DashSlash();
            if (slash == null) { BladeOvercharge.ShowDashBackdrop(null); return; }
            Arm(slash);
        }

        /// <summary>Watch this slash's strikes (once a slash: the early strike and the art being seen both call it).</summary>
        private void Arm(GameObject slash)
        {
            if (running) return;
            HeroController h = HeroController.instance;
            if (h == null) return;
            running = true;
            target = null;
            armedSlash = slash;
            armedUntil = Time.time + 1.2f;
            // 0.9.182: with no foe ahead, the backdrop goes up now, as the slash starts (its timing before the
            // delayed cut); with one, it waits for the cut, to land with the flash.
            backdropUp = false;
            if (!FoeAhead(h))
            {
                BladeOvercharge.ShowDashBackdrop(slash);
                backdropUp = true;
            }
            StartCoroutine(Watch(h, slash));
        }

        private bool backdropUp;

        /// <summary>A live foe along the dash's way, short of any wall (BladeIaiPathReach).</summary>
        private static bool FoeAhead(HeroController h)
        {
            Collider2D body = h.GetComponent<Collider2D>();
            if (body == null) return true;
            Vector2 dir = h.cState.facingRight ? Vector2.right : Vector2.left;
            Vector2 size = new Vector2(0.5f, body.bounds.size.y);
            float reach = Mathf.Max(1f, BorrowedLightMod.GS.BladeIaiPathReach);
            RaycastHit2D wall = Physics2D.BoxCast(body.bounds.center, size, 0f, dir, reach, 1 << 8);
            if (wall.collider != null) reach = wall.distance;
            string scene = GameManager.instance != null ? GameManager.instance.sceneName : "";
            foreach (RaycastHit2D hit in Physics2D.BoxCastAll(body.bounds.center, size, 0f, dir, reach))
            {
                HealthManager hm = hit.collider != null ? hit.collider.GetComponentInParent<HealthManager>() : null;
                if (hm != null && !hm.isDead && hm.hp > 0 && BladeEviscerate.Live(hm.gameObject, scene)) return true;
            }
            return false;
        }

        /// <summary>While the Dash Slash cuts, the first foe it strikes starts the delayed cut; none, and the backdrop goes up as the dash ends.</summary>
        private IEnumerator Watch(HeroController h, GameObject slash)
        {
            float began = Time.time;
            yield return null;
            // Through the whole slash: the first strike starts the cut, and later ones on that foe stay held.
            while (Time.time - began < 1.2f && slash != null && slash.activeInHierarchy) yield return null;
            armedUntil = Time.time + 0.05f;   // a last frame for a strike landing as it closes
            yield return new WaitForSeconds(0.05f);
            armedSlash = null;
            if (target == null)
            {
                if (!backdropUp) BladeOvercharge.ShowDashBackdrop(slash);   // a foe looked to be there, but nothing was struck
                backdropUp = true;
                BorrowedLightMod.Instance.Log("Blade: trained Dash Slash: it struck no foe, no delayed cut");
                running = false;
            }
        }

        /// <summary>
        /// The moment (the Dash Slash's first strike): the flash, the hit-stop, the nail art's sound, the
        /// backdrop and the web-escape strike on that foe, all at once. Through the beat the foe is held
        /// still; then the cut lands on it alone, the Dash Slash's held strike with it.
        /// </summary>
        private IEnumerator Cut(HealthManager foe)
        {
            HeroController h = HeroController.instance;
            bool facingRight = h == null || h.cState.facingRight;
            int nail = PlayerData.instance != null ? PlayerData.instance.nailDamage : 5;
            int cut = Mathf.Max(1, Mathf.RoundToInt(nail * Mathf.Max(0.1f, BorrowedLightMod.GS.BladeIaiDamage)));
            int damage = cut + heldDamage;
            bool finisher = BladeFinisher.Due(foe, damage);   // 0.9.187: a guardian's last blow
            if (h != null) Through(h, foe, facingRight, finisher ? Mathf.Max(0f, BorrowedLightMod.GS.BladeFinisherPast) : 0f);   // 0.9.175: out the other side of it, as the cut is made; 0.9.189: well past it for the finisher
            Look();
            if (!finisher)
            {
                Flash();
                Freeze();
                if (cutClip != null) Sfx.PlayPitched(cutClip, 1f, 0.9f);
            }
            if (!backdropUp) BladeOvercharge.ShowDashBackdrop(armedSlash);
            backdropUp = true;
            GameObject strike = Strike(foe, facingRight, finisher ? Mathf.Max(0.1f, BorrowedLightMod.GS.BladeFinisherStrikeScale) : 1f);   // 0.9.190: bigger for the finisher
            if (strike != null) StartCoroutine(StrikeShow(strike));

            if (finisher)
            {
                string who = Clean(foe.name);
                yield return BladeFinisher.Play(this, foe, strike, cutClip, () => Land(foe, damage, facingRight));
                BorrowedLightMod.Instance.Log($"Blade: trained Dash Slash: the finisher on {who}: {cut} + the Dash Slash's held {heldDamage}");
                target = null;
                running = false;
                yield break;
            }

            float beat = Mathf.Max(0f, BorrowedLightMod.GS.BladeIaiDelay);
            Vector3 held = foe.transform.position;
            Rigidbody2D rb = foe.GetComponent<Rigidbody2D>();
            tk2dSpriteAnimator anim = foe.GetComponent<tk2dSpriteAnimator>();
            bool wasPlaying = anim != null && anim.Playing;
            if (wasPlaying) anim.Pause();
            for (float t = 0f; t < beat; t += Time.deltaTime)
            {
                if (foe == null || foe.isDead) break;
                foe.transform.position = held;
                if (rb != null) { rb.velocity = Vector2.zero; rb.angularVelocity = 0f; }
                yield return null;
            }
            if (anim != null && wasPlaying) anim.Resume();

            string name = foe != null ? Clean(foe.name) : "?";
            Land(foe, damage, facingRight);
            BorrowedLightMod.Instance.Log($"Blade: trained Dash Slash: the delayed cut on {name}: {cut} + the Dash Slash's held {heldDamage}, after a beat of {beat:0.00}s");
            target = null;
            running = false;
        }

        /// <summary>The cut lands: the nail's damage times BladeIaiDamage, with the Dash Slash's held strike, and a shake.</summary>
        private static void Land(HealthManager foe, int damage, bool facingRight)
        {
            if (foe == null || foe.isDead || foe.hp <= 0) return;
            foe.Hit(new HitInstance
            {
                Source = source,
                AttackType = AttackTypes.Nail,
                DamageDealt = damage,
                Multiplier = 1f,
                MagnitudeMultiplier = 1f,
                Direction = facingRight ? 0f : 180f,
                IgnoreInvulnerable = false,
            });
            Shake();
        }

        /// <summary>
        /// The Knight is put just past the foe's far side, the way they were going (0.9.175), so the cut
        /// reads as made in passing. Not into a wall: if the space there is solid, the nearest clear spot
        /// short of it on the far side, or nowhere (the Knight stays) if there's none. A moment's grace
        /// on arriving, in case another foe stands there.
        /// </summary>
        private void Through(HeroController h, HealthManager foe, bool facingRight, float farther = 0f)
        {
            Collider2D body = h.GetComponent<Collider2D>();
            if (body == null) return;
            Bounds kb = body.bounds;
            Bounds fb = BoundsOf(foe);
            float dir = facingRight ? 1f : -1f;
            float gap = Mathf.Max(0f, BorrowedLightMod.GS.BladeIaiThroughGap);
            float edge = facingRight ? fb.max.x : fb.min.x;
            Vector2 size = new Vector2(kb.size.x * 0.95f, kb.size.y * 0.95f);
            Vector3 offset = h.transform.position - kb.center;   // where the body sits on the Knight
            // 0.9.189: the farthest clear spot first, down to just past it (the finisher wants the Knight well clear).
            var tries = new List<float>();
            for (float e = farther; e > 0.01f; e -= 0.5f) tries.Add(e);
            for (float e = 0f; e <= 1.5f; e += 0.25f) tries.Add(e);
            foreach (float extra in tries)
            {
                float cx = edge + dir * (kb.extents.x + gap + extra);
                Vector2 centre = new Vector2(cx, kb.center.y);
                if (Physics2D.OverlapBox(centre, size, 0f, 1 << 8) != null) continue;
                if (Physics2D.Linecast(kb.center, centre, 1 << 8).collider != null) continue;   // a wall between: a nearer spot, or stay
                Vector3 to = new Vector3(centre.x, centre.y, kb.center.z) + offset;
                to.z = h.transform.position.z;
                h.transform.position = to;
                Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
                if (rb != null) rb.position = to;
                StartCoroutine(Grace(h));
                BorrowedLightMod.Instance.Log($"Blade: the delayed cut: the Knight through {Clean(foe.name)}, to x {to.x:0.0}");
                return;
            }
            BorrowedLightMod.Instance.Log($"Blade: the delayed cut: no room past {Clean(foe.name)}; the Knight stays");
        }

        private static IEnumerator Grace(HeroController h)
        {
            bool was = h.cState.invulnerable;
            h.cState.invulnerable = true;
            yield return new WaitForSeconds(0.3f);
            if (h != null && !was) h.cState.invulnerable = false;
        }

        private static Bounds BoundsOf(HealthManager f)
        {
            Collider2D col = f.GetComponent<Collider2D>();
            Bounds b = col != null ? col.bounds : new Bounds(f.transform.position, Vector3.one);
            b.center = new Vector3(b.center.x, b.center.y, 0f);
            return b;
        }

        /// <summary>The web-escape strike over the foe, sized to it, turned the Knight's way; fades once the cut lands.</summary>
        private GameObject Strike(HealthManager foe, bool facingRight, float more = 1f)
        {
            Bounds b = BoundsOf(foe);
            var go = new GameObject("BorrowedLight Delayed Cut");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            go.transform.position = new Vector3(b.center.x, b.center.y, foe.transform.position.z - 0.05f);
            Renderer r;
            if (cutId >= 0) { tk2dSprite.AddComponent(go, cutCollection, cutId); r = go.GetComponent<Renderer>(); }
            else
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = cutSprite ?? WhiteLine();
                r = sr;
            }
            float native = Mathf.Max(0.05f, r.bounds.size.x);
            float want = Mathf.Max(b.size.x * 1.6f, Mathf.Max(0.5f, BorrowedLightMod.GS.BladeIaiStrikeWidth))
                * Mathf.Max(0.1f, BorrowedLightMod.GS.BladeIaiStrikeScale)    // 0.9.176: twice the 0.9.175 size
                * Mathf.Max(0.1f, BorrowedLightMod.GS.BladeIaiStrikeSize)     // 0.9.177: twice that again
                * more;
            float k = want / native;
            go.transform.localScale = cutId < 0 && cutSprite == null
                ? new Vector3(k, 0.12f / Mathf.Max(0.01f, r.bounds.size.y), 1f)
                : new Vector3(facingRight ? k : -k, k, 1f);
            MeshRenderer body = HeroController.instance != null ? HeroController.instance.GetComponent<MeshRenderer>() : null;
            if (body != null) { r.sortingLayerID = body.sortingLayerID; r.sortingOrder = body.sortingOrder + 1; }
            // 0.9.176: the picture's own middle on the foe's middle (its pivot sat low, so the cut ran under the foe).
            Vector3 want0 = new Vector3(b.center.x, b.center.y + BorrowedLightMod.GS.BladeIaiStrikeRaise, go.transform.position.z);
            Vector3 drawn = r.bounds.center;
            // 0.9.177: and lifted by a share of its own height, so the cut sits over the foe, not under it.
            float lift = r.bounds.size.y * BorrowedLightMod.GS.BladeIaiStrikeLift;
            go.transform.position += new Vector3(want0.x - drawn.x, want0.y - drawn.y + lift, 0f);
            return go;
        }

        /// <summary>
        /// The strike's time on screen (0.9.177): up with the flash and held through it, then fading over
        /// <see cref="GlobalSettings.BladeIaiStrikeLinger"/> once the flash is gone, so the Knight drawn in
        /// it isn't left standing over the frozen foe. On unscaled time, like the flash, through the hit-stop.
        /// (0.9.176's larger copy behind the foe is gone; only this one, on top.)
        /// </summary>
        private IEnumerator StrikeShow(GameObject strike)
        {
            float hold = FlashHold + FlashFadeTime;
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime)
            {
                if (strike == null) yield break;
                yield return null;
            }
            if (strike != null) yield return FadeAny(strike, Mathf.Max(0.02f, BorrowedLightMod.GS.BladeIaiStrikeLinger));
        }

        private static IEnumerator FadeAny(GameObject go, float time)
        {
            tk2dBaseSprite tk = go.GetComponent<tk2dBaseSprite>();
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                if (go == null) yield break;
                float a = 1f - t / time;
                if (tk != null) { Color c = tk.color; c.a = a; tk.color = c; }
                if (sr != null) { Color c = sr.color; c.a = a; sr.color = c; }
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        // ---- The look and sound ----

        // ---- The web-escape slash (0.9.171): the Beast's Den's webbed Knight, loaded with the mod ----
        // CustomKnight skins it as "Webbed" from Deepnest_Spider_Town's RestBench Spider/Webbed Knight;
        // its animations hold the escape's last, widest strike.
        private const string WebScene = "Deepnest_Spider_Town", WebPath = "RestBench Spider/Webbed Knight";

        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (WebScene, WebPath) };

        private static tk2dSpriteAnimation webLibrary;

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            if (preloaded != null && preloaded.TryGetValue(WebScene, out var objects) && objects.TryGetValue(WebPath, out GameObject go) && go != null)
                webLibrary = go.GetComponent<tk2dSpriteAnimator>()?.Library ?? go.GetComponentInChildren<tk2dSpriteAnimator>(true)?.Library;
            BorrowedLightMod.Instance.Log(webLibrary != null
                ? $"Blade: the webbed Knight's animations kept ({webLibrary.name}): " + string.Join(", ", webLibrary.clips.Where(c => c != null && c.frames != null).Select(c => $"{c.name} {c.frames.Length}f").ToArray())
                : $"Blade: the webbed Knight ({WebScene}/{WebPath}) didn't load; the delayed cut looks for its picture by name");
        }

        /// <summary>
        /// The web escape's strike: BladeIaiFrame ("clip:frame") if set, else the widest frame of all
        /// the webbed Knight's animations (the strike's streak makes it the widest).
        /// </summary>
        private static bool WebFrame(out tk2dSpriteCollectionData collection, out int id, out string what)
        {
            collection = null; id = -1; what = null;
            if (webLibrary == null) return false;
            string wanted = BorrowedLightMod.GS.BladeIaiFrame;
            float widest = -1f;
            foreach (tk2dSpriteAnimationClip c in webLibrary.clips)
            {
                if (c?.frames == null) continue;
                for (int i = 0; i < c.frames.Length; i++)
                {
                    tk2dSpriteAnimationFrame f = c.frames[i];
                    if (f?.spriteCollection?.spriteDefinitions == null || f.spriteId < 0 || f.spriteId >= f.spriteCollection.spriteDefinitions.Length) continue;
                    bool pick;
                    if (!string.IsNullOrEmpty(wanted)) pick = wanted == $"{c.name}:{i}";
                    else
                    {
                        Vector3 size = f.spriteCollection.spriteDefinitions[f.spriteId].boundsData[1];
                        pick = size.x > widest;
                        if (pick) widest = size.x;
                    }
                    if (!pick) continue;
                    collection = f.spriteCollection; id = f.spriteId; what = $"{c.name}:{i} ({f.spriteCollection.spriteDefinitions[f.spriteId].name})";
                    if (!string.IsNullOrEmpty(wanted)) return true;
                }
            }
            return collection != null;
        }

        private static bool looked;
        private static tk2dSpriteCollectionData cutCollection;
        private static int cutId = -1;
        private static Sprite cutSprite;
        private static AudioClip cutClip;

        private static void Look()
        {
            if (looked && (cutId >= 0 || cutSprite != null)) return;   // found; else looked for again each time
            looked = true;
            string wanted = BorrowedLightMod.GS.BladeIaiSprite;
            bool Fits(string n)
            {
                if (string.IsNullOrEmpty(n)) return false;
                string l = n.ToLowerInvariant();
                return (l.Contains("web") || l.Contains("spider")) && (l.Contains("slash") || l.Contains("cut") || l.Contains("strike") || l.Contains("break") || l.Contains("escape"));
            }
            var seen = new List<string>();
            if (WebFrame(out tk2dSpriteCollectionData wc, out int wid, out string what))
            {
                cutCollection = wc; cutId = wid;
                seen.Add("the webbed Knight's " + what);
            }
            else foreach (tk2dSpriteCollectionData c in Resources.FindObjectsOfTypeAll<tk2dSpriteCollectionData>())
            {
                if (c == null || c.spriteDefinitions == null) continue;
                for (int i = 0; i < c.spriteDefinitions.Length; i++)
                {
                    string n = c.spriteDefinitions[i]?.name;
                    if (string.IsNullOrEmpty(n)) continue;
                    bool exact = !string.IsNullOrEmpty(wanted) && n == wanted;
                    if (!exact && !Fits(n)) continue;
                    if (seen.Count < 40) seen.Add($"{c.name}/{n}");
                    if (exact || (cutId < 0 && string.IsNullOrEmpty(wanted))) { cutCollection = c; cutId = i; }
                }
            }
            foreach (Sprite s in Resources.FindObjectsOfTypeAll<Sprite>())
            {
                if (s == null) continue;
                bool exact = !string.IsNullOrEmpty(wanted) && s.name == wanted;
                if (!exact && !Fits(s.name)) continue;
                if (seen.Count < 40) seen.Add(s.name);
                if (exact || (cutId < 0 && cutSprite == null && string.IsNullOrEmpty(wanted))) cutSprite = s;
            }
            var clips = Resources.FindObjectsOfTypeAll<AudioClip>();
            cutClip = clips.FirstOrDefault(c => c != null && c.name.ToLowerInvariant().Contains("dash_slash"))   // the nail art's own sound (0.9.172)
                ?? clips.FirstOrDefault(c => c != null && Fits(c.name))
                ?? clips.FirstOrDefault(c => c != null && c.name.ToLowerInvariant().Contains("great_slash"));
            string drawn = cutId >= 0 ? $"{cutCollection.name}/{cutCollection.spriteDefinitions[cutId].name}" : cutSprite != null ? cutSprite.name : "a plain white line";
            BorrowedLightMod.Instance.Log($"Blade: the delayed cut draws as {drawn}, sounds as {cutClip?.name ?? "nothing"}; " +
                $"pictures loaded that could be the web-escape slash ({seen.Count}; set BladeIaiSprite to one): {(seen.Count > 0 ? string.Join(", ", seen.ToArray()) : "none")}");
        }

        private static Sprite white;
        private static Sprite WhiteLine()
        {
            if (white != null) return white;
            var tex = new Texture2D(4, 4);
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return white;
        }

        // ---- The flash, the stop, the shake ----

        private static CanvasGroup flash;
        private const float FlashHold = 0.06f, FlashFadeTime = 0.3f;
        private static bool calmLogged;

        private void Flash()
        {
            // 0.9.176: none with Less Flashing Lights' "Remove CDash flashes" on (taken to cover every nail art).
            if (LessFlashing.NailArtFlashesOff || BorrowedLightMod.GS.BladeIaiFlash <= 0f)
            {
                if (!calmLogged) BorrowedLightMod.Instance.Log("Blade: the delayed cut's white flash is left out (Less Flashing Lights, or BladeIaiFlash 0)");
                calmLogged = true;
                return;
            }
            if (flash == null)
            {
                GameObject canvas = Hud.Canvas("BorrowedLight Delayed Cut Flash", 300, out flash);
                var img = new GameObject("White", typeof(RectTransform), typeof(Image));
                img.transform.SetParent(canvas.transform, false);
                var rt = img.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                img.GetComponent<Image>().color = Color.white;
            }
            StartCoroutine(FlashFade());
        }

        private static IEnumerator FlashFade()
        {
            float peak = Mathf.Clamp01(BorrowedLightMod.GS.BladeIaiFlash);
            flash.alpha = peak;
            yield return new WaitForSecondsRealtime(FlashHold);
            for (float t = 0f; t < FlashFadeTime; t += Time.unscaledDeltaTime)
            {
                flash.alpha = peak * (1f - t / FlashFadeTime);
                yield return null;
            }
            flash.alpha = 0f;
        }

        /// <summary>The game's own hit-stop, as on a heavy blow (GameManager.FreezeMoment), if it has one.</summary>
        private static void Freeze()
        {
            try
            {
                MethodInfo m = typeof(GameManager).GetMethod("FreezeMoment", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(int) }, null);
                m?.Invoke(GameManager.instance, new object[] { 1 });
            }
            catch (Exception) { }
        }

        private static void Shake()
        {
            try { (typeof(GameCameras).GetField("cameraShakeFSM")?.GetValue(GameCameras.instance) as PlayMakerFSM)?.SendEvent("BigShake"); }
            catch (Exception) { }
        }

        private static Vector3 Centre(GameObject go)
        {
            Collider2D col = go.GetComponent<Collider2D>();
            return col != null ? col.bounds.center : go.transform.position;
        }

        private static string Clean(string name)
        {
            int i = name.IndexOf(" (");
            return i > 0 ? name.Substring(0, i) : name;
        }
    }
}
