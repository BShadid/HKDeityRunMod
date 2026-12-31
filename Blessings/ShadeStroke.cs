using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// Trained Great Slash: the Shade Stroke (the user's name and look, 0.10.14; Sheo teaches it, and he paints). Let go
    /// from the second charge, the Knight bursts into ink and the world stops (0.10.15, the user's: "brush strokes quickly
    /// being made 1-by-1 on the screen while the game was frozen, then all the hits would land at once as the game
    /// unfreezes"). Unseen, they paint a brush stroke across every foe within reach, one after another; the ink gathers and
    /// the Knight stands where they stood; then the clock runs, every cut lands in the same moment, and the strokes break
    /// into drops. The ink is the Knight's own void, black where Sheo's paint is bright, and it's over everything in the
    /// room, but for the room's own drifting particles (<see cref="RaiseParticles"/>). A guardian takes up to three strokes
    /// in a row, other foes one each, round again until they're spent.
    ///
    /// The strokes are Sheo's own, cut from his Godhome fight and turned to ink (Resources/ink_*.png: six pictures side by
    /// side, two of the brush on its way, one whole, three of it drying). His brush's sounds are borrowed from there too.
    ///
    /// Reach (0.9.184, it was a circle of 21 all round): the way the Knight faces, like the Great
    /// Slash itself, <see cref="GlobalSettings.ShadeStrokeAhead"/> (13) ahead,
    /// <see cref="GlobalSettings.ShadeStrokeBehind"/> (1.5) behind for a foe on top of them,
    /// <see cref="GlobalSettings.ShadeStrokeHeight"/> (4.5) up and down, measured to the nearest
    /// part of the foe; on screen (<see cref="GlobalSettings.ShadeStrokeOnScreen"/>); and in sight:
    /// a clear line from the Knight's middle or head to the foe's middle, top or nearest part; <see cref="GlobalSettings.ShadeStrokeCuts"/> (6) cuts in all, going round
    /// the foes again if there are fewer, painted <see cref="GlobalSettings.ShadeStrokePace"/> (0.09 s)
    /// apart and held whole for <see cref="GlobalSettings.ShadeStrokeHold"/> (0.2 s) before they land, each worth
    /// the nail's damage times <see cref="GlobalSettings.ShadeStrokeDamage"/>
    /// (1). They're nail cuts, so Deep Cut wounds and their bonus count. With no foe in reach, the
    /// Great Slash is as usual, white flash, backdrop and all; painting, it has neither, so the ink stands out (0.10.15).
    /// </summary>
    internal class ShadeStroke : MonoBehaviour
    {
        private static ShadeStroke instance;

        private static GameObject source;

        public static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("BorrowedLight Shade Stroke");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ShadeStroke>();
            source = go;
            BladeOvercharge.Released += (art, trained) => { if (art == "Great" && trained) instance.Begin(); };
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) => instance.Abort();
        }

        private bool running;
        private HeroController hero;
        private MeshRenderer body;
        private float clock = 1f;      // the game's pace, to be given back
        private bool frozen;

        /// <summary>The world is stopped, or the strokes are landing: the art's own flash and backdrop stay away.</summary>
        internal static bool Painting => instance != null && instance.running;

        private static AudioClip cutClip;
        private static bool looked;

        private void Begin()
        {
            if (running) return;
            HeroController h = HeroController.instance;
            if (h == null) return;
            Vector2 at = Centre(h.gameObject);
            string scene = GameManager.instance != null ? GameManager.instance.sceneName : "";
            var foes = InReach(h, at, scene, out string skipped);
            if (skipped.Length > 0) BorrowedLightMod.Instance.Log($"Blade: Shade Stroke left out {skipped}");
            if (foes.Count == 0)
            {
                BorrowedLightMod.Instance.Log("Blade: trained Great Slash with no foe in reach: as usual");
                return;
            }
            StartCoroutine(Run(h, foes));
        }

        /// <summary>
        /// The foes the Shade Stroke takes (0.9.184), nearest first: ahead the way the Knight faces, in
        /// the band, on screen, in sight. Foes near enough to wonder about but left out are named with why.
        /// </summary>
        private static List<HealthManager> InReach(HeroController h, Vector2 at, string scene, out string skipped)
        {
            GlobalSettings gs = BorrowedLightMod.GS;
            float facing = h.cState.facingRight ? 1f : -1f;
            float ahead = Mathf.Max(1f, gs.ShadeStrokeAhead);
            float behind = Mathf.Max(0f, gs.ShadeStrokeBehind);
            float high = Mathf.Max(0.5f, gs.ShadeStrokeHeight);
            Camera cam = GameCameras.instance != null && GameCameras.instance.mainCamera != null ? GameCameras.instance.mainCamera : Camera.main;
            Vector2 head = at + Vector2.up * 0.6f;
            var taken = new List<KeyValuePair<HealthManager, float>>();
            var left = new List<string>();
            foreach (HealthManager f in FindObjectsOfType<HealthManager>())
            {
                if (f == null || f.isDead || f.hp <= 0 || !f.gameObject.activeInHierarchy || !Live(f.gameObject, scene)) continue;
                Bounds b = BoundsOf(f.gameObject);
                Vector2 c = b.center;
                Vector2 near = b.ClosestPoint(new Vector3(at.x, at.y, b.center.z));
                float dx = (near.x - at.x) * facing, dy = near.y - at.y;
                if (Vector2.Distance(at, near) > 30f) continue;   // not worth naming
                string why = null;
                if (dx < -behind) why = "behind";
                else if (dx > ahead) why = $"too far ({dx:0.#})";
                else if (Mathf.Abs(dy) > high) why = $"too far {(dy > 0 ? "up" : "down")} ({Mathf.Abs(dy):0.#})";
                else if (gs.ShadeStrokeOnScreen && cam != null && !OnScreen(cam, near)) why = "off screen";
                else
                {
                    Vector2 top = new Vector2(c.x, b.max.y - b.extents.y * 0.25f);
                    bool seen = false;
                    foreach (Vector2 from in new[] { at, head })
                    {
                        foreach (Vector2 to in new[] { c, top, near })
                            if (Physics2D.Linecast(from, to, 1 << 8).collider == null) { seen = true; break; }
                        if (seen) break;
                    }
                    if (!seen) why = "behind terrain";
                }
                if (why == null) taken.Add(new KeyValuePair<HealthManager, float>(f, Vector2.Distance(at, near)));
                else if (left.Count < 6) left.Add($"{Clean(f.name)} ({why})");
            }
            skipped = string.Join(", ", left);
            return taken.OrderBy(x => x.Value).Select(x => x.Key).ToList();
        }

        private static bool OnScreen(Camera cam, Vector2 p)
        {
            Vector3 v = cam.WorldToViewportPoint(new Vector3(p.x, p.y, 0f));
            return v.z > 0f && v.x >= -0.02f && v.x <= 1.02f && v.y >= -0.02f && v.y <= 1.02f;
        }

        private static Bounds BoundsOf(GameObject go)
        {
            Collider2D col = go.GetComponent<Collider2D>();
            return col != null ? col.bounds : new Bounds(go.transform.position, Vector3.one);
        }

        /// <summary>
        /// In this room, its boss scene included (0.9.168): guardians such as the Mantis Lords live in
        /// "Fungus2_15_boss", loaded beside the room, and the room-only check left them out ("no foe in reach").
        /// </summary>
        internal static bool Live(GameObject go, string scene) =>
            SceneObjects.IsLive(go, scene) || (go.scene.isLoaded && go.scene.name.StartsWith(scene + "_"));

        /// <summary>
        /// Who takes which stroke, settled before the first is painted, since nobody falls until they all land: a guardian
        /// up to ShadeStrokeBossCuts in a row (0.9.168), any other foe one at a time, round again until the cuts are spent.
        /// A foe with enough coming to fell it is passed over, as it was when it fell between two cuts.
        /// </summary>
        private static List<HealthManager> Plan(List<HealthManager> foes, int damage)
        {
            int cuts = Mathf.Max(1, BorrowedLightMod.GS.ShadeStrokeCuts), bossCuts = Mathf.Max(1, BorrowedLightMod.GS.ShadeStrokeBossCuts);
            var left = foes.ToDictionary(f => f, f => f.hp);
            var plan = new List<HealthManager>();
            while (plan.Count < cuts)
            {
                bool any = false;
                foreach (HealthManager f in foes)
                    for (int i = 0; i < (Guardians.GuardianTracker.IsBoss(f) ? bossCuts : 1) && left[f] > 0 && plan.Count < cuts; i++)
                    {
                        plan.Add(f);
                        left[f] -= damage;
                        any = true;
                    }
                if (!any) break;
            }
            return plan;
        }

        private IEnumerator Run(HeroController h, List<HealthManager> foes)
        {
            running = true;
            hero = h;
            Look(h);
            Vector3 stood = Centre(h.gameObject);
            int nail = PlayerData.instance != null ? PlayerData.instance.nailDamage : 5;
            int damage = Mathf.Max(1, Mathf.RoundToInt(nail * Mathf.Max(0.1f, BorrowedLightMod.GS.ShadeStrokeDamage)));
            List<HealthManager> plan = Plan(foes, damage);

            // The world stops, and the Knight's gone in a burst of ink: unseen and untouchable. With the clock at 0 nothing
            // moves, so they needn't be held up or have their gravity taken, as they were for 1.2 s until 0.10.15.
            clock = Time.timeScale > 0.9f ? Time.timeScale : 1f;   // never kept from the middle of a hit-stop
            frozen = true;
            Time.timeScale = 0f;
            h.cState.invulnerable = true;
            body = h.GetComponent<MeshRenderer>();
            if (body != null) body.enabled = false;
            Transform[] parts = h.GetComponentsInChildren<Transform>(true);
            // The art's own white: the flash as it's let go (Crystal Heart's, nine units across) and the slash itself.
            Transform white = parts.FirstOrDefault(t => t.name == "SD Sharp Flash");
            if (white != null) white.gameObject.SetActive(false);
            Transform slash = parts.FirstOrDefault(t => t.name == "Great Slash");
            if (slash != null) StartCoroutine(HideSlash(slash.gameObject));
            // The slash counts frames, not time, to the moment it cuts: left running, it would cut and be done while the
            // world stood still, and touch nothing. It starts over as the clock does.
            PlayMakerFSM counter = slash != null ? slash.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Control Collider") : null;
            if (counter != null) counter.enabled = false;
            RaiseParticles();
            StartCoroutine(Splash(stood, false, 0.24f));
            Sound(blobs.Count > 0 ? blobs[0] : null, 0.7f, 0.85f);
            yield return Still(0.1f);

            float pace = Mathf.Max(0.03f, BorrowedLightMod.GS.ShadeStrokePace), hold = Mathf.Max(0.05f, BorrowedLightMod.GS.ShadeStrokeHold);
            for (int i = 0; i < plan.Count; i++)
            {
                if (plan[i] != null) StartCoroutine(Stroke(plan[i], i, Centre(plan[i].gameObject).x >= stood.x));
                BrushSound(i);
                if (i < plan.Count - 1) yield return Still(pace);
            }
            StartCoroutine(Splash(stood, true, hold));
            yield return Still(hold);

            // The clock runs, and it all lands at once.
            Restore();
            if (counter != null) counter.enabled = true;
            Sound(gather, 0.8f, 1f);
            Sound(cutClip, 1f, 1f);
            Shake();
            foreach (HealthManager foe in plan)
            {
                if (foe == null || foe.isDead || foe.hp <= 0) continue;
                try
                {
                    Ready(foe);
                    foe.Hit(new HitInstance
                    {
                        Source = source,
                        AttackType = AttackTypes.Nail,
                        DamageDealt = damage,
                        Multiplier = 1f,
                        MagnitudeMultiplier = 0.3f,
                        Direction = Centre(foe.gameObject).x >= stood.x ? 0f : 180f,
                        IgnoreInvulnerable = false,
                    });
                }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Blade: a stroke on {Clean(foe.name)}: {e}"); }
            }
            // The Great Slash's own cut comes a few frames on. As before 0.10.15, the nearest foe is still reeling and takes only the strokes.
            foreach (HealthManager foe in foes.Skip(1)) if (foe != null && !foe.isDead) Ready(foe);
            BorrowedLightMod.Instance.Log($"Blade: trained Great Slash: {plan.Count} strokes of {damage}, landing together: {string.Join(", ", plan.Select(f => f != null ? Clean(f.name) : "?").ToArray())}");
            running = false;
            StartCoroutine(LowerParticles());
            yield return new WaitForSeconds(0.25f);   // a moment's grace on reappearing
            if (h != null) h.cState.invulnerable = false;
        }

        private static void Shake()
        {
            try { GameCameras.instance.cameraShakeFSM.SendEvent("EnemyKillShake"); }
            catch (System.Exception) { }
        }

        private static readonly FieldInfo evasion = typeof(HealthManager).GetField("evasionByHitRemaining", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        /// <summary>A foe just struck can't be struck again for 0.2 s: with every stroke in one moment, only the first would count.</summary>
        private static void Ready(HealthManager foe) => evasion?.SetValue(foe, 0f);

        private static bool Paused() => GameManager.instance != null && GameManager.instance.gameState == GlobalEnums.GameState.PAUSED;

        /// <summary>Real time passing with the world stopped, and the pause menu's not counted.</summary>
        private static IEnumerator Still(float seconds)
        {
            for (float t = 0f; t < seconds; )
            {
                yield return null;
                if (Paused()) continue;
                if (instance.frozen) Time.timeScale = 0f;   // a hit-stop already under way, or a pause just over, would have set it running
                t += Time.unscaledDeltaTime;
            }
            while (Paused()) yield return null;   // never set the game running under its pause menu
        }

        /// <summary>The white slash kept out of sight until it's over; it still cuts grass, and whoever the strokes left out.</summary>
        private static IEnumerator HideSlash(GameObject slash)
        {
            List<Renderer> hidden = slash.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToList();
            foreach (Renderer r in hidden) r.enabled = false;
            for (float t = 0f; t < 3f && slash != null && slash.activeInHierarchy; t += Time.deltaTime) yield return null;
            foreach (Renderer r in hidden) if (r != null) r.enabled = true;
        }

        /// <summary>The clock and the Knight as they were. The Great Slash's own machine finishes the art, control and all.</summary>
        private void Restore()
        {
            if (!frozen) return;
            frozen = false;
            Time.timeScale = clock;
            if (body != null) body.enabled = true;
        }

        private void Abort()
        {
            WipeInk();
            if (particles.Count > 0) SetParticlesBack();
            if (!running) return;
            StopAllCoroutines();
            Restore();
            running = false;
            Transform slash = hero != null ? hero.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Great Slash") : null;
            if (slash != null)
            {
                foreach (Renderer r in slash.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                foreach (PlayMakerFSM f in slash.GetComponents<PlayMakerFSM>()) f.enabled = true;
            }
            if (hero != null) hero.cState.invulnerable = false;
        }

        // ---- The look ----

        private const string PainterScene = "GG_Painter", PainterPath = "Battle Scene/Sheo Boss";
        private static AudioClip swipe, gather;                                    // his brush coming down; the big brush's stroke
        private static readonly List<AudioClip> blobs = new List<AudioClip>();     // paint landing

        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (PainterScene, PainterPath) };

        /// <summary>Sheo's brush, by ear: his arena is the only place with these sounds. They're kept, and he's let go.</summary>
        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            if (preloaded == null || !preloaded.TryGetValue(PainterScene, out var objects) || !objects.TryGetValue(PainterPath, out GameObject sheo) || sheo == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Blade: no Sheo preloaded from {PainterScene}; the Shade Stroke cuts with the nail's sound");
                return;
            }
            foreach (AudioClip c in Resources.FindObjectsOfTypeAll<AudioClip>().Where(c => c != null).OrderBy(c => c.name))
            {
                if (c.name == "paintmaster_downward_swipe") swipe = c;
                else if (c.name == "paintmaster_big_brush_slash_impact") gather = c;
                else if (c.name.StartsWith("paint_blob_impact") && !blobs.Contains(c)) blobs.Add(c);
            }
            Destroy(sheo);
        }

        private static void Look(HeroController h)
        {
            if (looked) return;
            looked = true;
            cutClip = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name.ToLowerInvariant().Contains("great_slash"))
                ?? Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == "hero_sword_1");
            int found = Enumerable.Range(0, Strokes).Count(i => Pictures("ink_stroke" + (i + 1)) != null);
            BorrowedLightMod.Instance.Log($"Blade: the Shade Stroke has {found} of {Strokes} strokes, {(Pictures("ink_splash") != null ? "its splash" : "no splash")}, " +
                $"{(swipe != null ? "Sheo's brush" : "no brush")}, {blobs.Count} sounds of paint; under them {cutClip?.name ?? "nothing"}");
        }

        private static void Sound(AudioClip clip, float volume, float pitch)
        {
            if (clip != null) Sfx.PlayPitched(clip, volume * BorrowedLightMod.GS.ShadeStrokeVolume, pitch);
        }

        /// <summary>One stroke: his brush and its paint, a little higher each time. The nail's bite waits for the landing.</summary>
        private static void BrushSound(int i)
        {
            float up = 1f + 0.06f * i;
            if (swipe != null) Sound(swipe, 0.9f, 1.15f * up);
            if (blobs.Count > 0) Sound(blobs[i % blobs.Count], 0.6f, up);
            if (swipe == null) Sound(cutClip, 0.6f, up);
        }

        private const int Strokes = 4, Frames = 6;
        // The middle of each stroke's ink, not of its picture: a crescent goes across the foe, not round under it.
        private static readonly Vector2[] middles = { new Vector2(0.36f, 0.41f), new Vector2(0.39f, 0.67f), new Vector2(0.67f, 0.4f), new Vector2(0.51f, 0.56f) };
        private static readonly float[] turns = { -14f, 24f, 28f, -30f, 48f, -58f };   // each cut its own way
        private static readonly bool[] over = { false, false, true, false, true, true };
        private const float StrokeSpan = 330f / 64f;   // how long a stroke is at its own size, in the room's units

        private static readonly Dictionary<string, Sprite[]> pictures = new Dictionary<string, Sprite[]>();

        /// <summary>The six pictures of a strip, or null.</summary>
        private static Sprite[] Pictures(string name)
        {
            if (pictures.TryGetValue(name, out Sprite[] had) && (had == null || had[0] != null)) return had;
            Sprite[] cut = null;
            try
            {
                using (System.IO.Stream s = typeof(ShadeStroke).Assembly.GetManifestResourceStream($"BorrowedLight.Resources.{name}.png"))
                {
                    var bytes = new byte[s.Length];
                    int got = 0;
                    while (got < bytes.Length) { int n = s.Read(bytes, got, bytes.Length - got); if (n <= 0) break; got += n; }
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                    tex.LoadImage(bytes, true);
                    float w = tex.width / (float)Frames;
                    int stroke = name.StartsWith("ink_stroke") ? name[name.Length - 1] - '1' : -1;
                    Vector2 middle = stroke >= 0 && stroke < middles.Length ? middles[stroke] : new Vector2(0.5f, 0.5f);
                    cut = Enumerable.Range(0, Frames).Select(i => Sprite.Create(tex, new Rect(i * w, 0f, w, tex.height), middle, 64f, 0, SpriteMeshType.FullRect)).ToArray();
                }
            }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Blade: the Shade Stroke's {name} wasn't found: {e.Message}"); }
            pictures[name] = cut;
            return cut;
        }

        private static readonly List<GameObject> wet = new List<GameObject>();   // ink on screen, to be gone with the room

        private const int InkOrder = 31000;
        private static int TopLayer => SortingLayer.layers.Length > 0 ? SortingLayer.layers.OrderBy(l => l.value).Last().id : 0;

        // The room's drifting particles (the Fungal Wastes' spores, the Ash's flakes) that pass before the Knight: they
        // pass before the ink too (user). The game sorts them by depth alone, so they're lifted over it while it's there.
        private static readonly List<System.Action> particles = new List<System.Action>();

        private static void RaiseParticles()
        {
            if (particles.Count > 0) return;   // still up from the last one
            SceneParticlesController all = GameCameras.instance != null ? GameCameras.instance.sceneParticles : null;
            if (all == null) return;
            float knight = HeroController.instance != null ? HeroController.instance.transform.position.z : 0f;
            foreach (ParticleSystemRenderer r in all.GetComponentsInChildren<ParticleSystemRenderer>(false))
            {
                if (r.transform.position.z > knight - 1f) continue;   // behind the Knight, or level with them
                ParticleSystemRenderer it = r;
                int layer = r.sortingLayerID, order = r.sortingOrder;
                particles.Add(() => { if (it != null) { it.sortingLayerID = layer; it.sortingOrder = order; } });
                r.sortingLayerID = TopLayer;
                r.sortingOrder = InkOrder + 100;
            }
            if (particlesLogged) return;
            particlesLogged = true;
            BorrowedLightMod.Instance.Log($"Blade: the ink on layer {SortingLayer.IDToName(TopLayer)}, order {InkOrder}, with {particles.Count} of the room's particles over it");
        }

        private static bool particlesLogged;

        private static void SetParticlesBack()
        {
            foreach (System.Action back in particles) back();
            particles.Clear();
        }

        /// <summary>Back among the room's things once the last of the ink is gone.</summary>
        private IEnumerator LowerParticles()
        {
            while (running || wet.Any(w => w != null)) yield return null;
            SetParticlesBack();
        }

        private static SpriteRenderer Ink(string name, Vector3 at, float before)
        {
            var go = new GameObject("BorrowedLight Ink " + name);
            var r = go.AddComponent<SpriteRenderer>();
            HeroController h = HeroController.instance;
            r.sortingLayerID = TopLayer;   // 0.10.15 (user): over everything, whatever stands nearer
            r.sortingOrder = InkOrder;
            go.transform.position = new Vector3(at.x, at.y, (h != null ? h.transform.position.z : 0f) - before);
            wet.RemoveAll(w => w == null);
            wet.Add(go);
            return r;
        }

        /// <summary>
        /// A stroke across a foe: the brush passes, and the ink stays wet while the world stands still; once the cuts have
        /// landed it goes where the foe goes for a moment, then breaks into drops.
        /// Sized to the foe; each of the four strokes in turn, turned and flipped so that no two in a row look alike.
        /// </summary>
        private IEnumerator Stroke(HealthManager foe, int i, bool rightward)
        {
            Sprite[] p = Pictures("ink_stroke" + (i % Strokes + 1));
            if (p == null) yield break;
            Vector3 at = Centre(foe.gameObject);
            Vector2 size = BoundsOf(foe.gameObject).size;
            SpriteRenderer r = Ink("Stroke", at, 0.1f + 0.002f * i);
            float scale = Mathf.Clamp(Mathf.Max(size.x, size.y) * 1.3f, 3.4f, 8.5f) / StrokeSpan;
            r.transform.localScale = new Vector3(rightward ? scale : -scale, over[i % over.Length] ? -scale : scale, 1f);
            r.transform.rotation = Quaternion.Euler(0f, 0f, (rightward ? 1f : -1f) * turns[i % turns.Length] + UnityEngine.Random.Range(-8f, 8f));
            for (int f = 0; f < 2; f++)
            {
                r.sprite = p[f];
                yield return Still(0.03f);
                if (r == null) yield break;
            }
            r.sprite = p[2];
            while (frozen) yield return null;
            float[] times = { 0f, 0f, 0.12f, 0.07f, 0.07f, 0.09f };
            for (int f = 2; f < Frames; f++)
            {
                if (r == null) yield break;
                r.sprite = p[f];
                for (float t = 0f; t < times[f]; t += Time.deltaTime)
                {
                    if (r == null) yield break;
                    if (foe != null && !foe.isDead && foe.gameObject.activeInHierarchy)
                    {
                        Vector3 c = Centre(foe.gameObject);
                        r.transform.position = new Vector3(c.x, c.y, r.transform.position.z);
                    }
                    if (f == Frames - 1) r.color = new Color(1f, 1f, 1f, 1f - t / times[f]);
                    yield return null;
                }
            }
            if (r != null) Destroy(r.gameObject);
        }

        /// <summary>The Knight gone to ink, flying up and out; or, backward, the ink coming together again.</summary>
        private static IEnumerator Splash(Vector3 at, bool gathering, float time)
        {
            Sprite[] p = Pictures("ink_splash");
            if (p == null) yield break;
            var halves = new[] { Ink("Splash", at + new Vector3(-0.15f, 0.75f, 0f), 0.09f), Ink("Splash", at + new Vector3(0.1f, -0.55f, 0f), 0.092f) };
            halves[0].transform.localScale = new Vector3(0.62f, -0.62f, 1f);
            halves[1].transform.localScale = new Vector3(-0.5f, 0.45f, 1f);
            for (float t = 0f; t < time; t += Paused() ? 0f : Time.unscaledDeltaTime)
            {
                int f = Mathf.Min(Frames - 1, (int)(t / time * Frames));
                foreach (SpriteRenderer r in halves) if (r != null) r.sprite = p[gathering ? Frames - 1 - f : f];
                yield return null;
            }
            foreach (SpriteRenderer r in halves) if (r != null) Destroy(r.gameObject);
        }

        private static void WipeInk()
        {
            foreach (GameObject w in wet) if (w != null) Destroy(w);
            wet.Clear();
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
