using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// Heavy Carapace's punchline (0.9.135): a Knight carrying the full load (at the run's cap, 6
    /// lifeblood masks with the defaults: <see cref="GlobalSettings.CarapaceBenchMasks"/>) who sits
    /// on a bench breaks it. It collapses into the City of Tears' broken bench, with a heavy thud
    /// and a shake, and the Knight sits in the wreck, on the floor; so does anyone else who was
    /// sitting on the bench (0.9.136: Bretta on Dirtmouth's). Only a gag: resting, saving and the
    /// Bloodbank's refill go on as ever, and the bench is whole again when the room next loads.
    ///
    /// The broken bench's picture is the game's own, broken_bench_02 in Ruins2_07 (0.9.135's scout),
    /// loaded with the mod from 0.9.136 (<see cref="GlobalSettings.BrokenBenchScene"/> and
    /// <see cref="GlobalSettings.BrokenBenchPath"/> can name another); failing that, it's copied the
    /// first time the Knight enters a room holding it, and kept for the session. The bench scout logs
    /// every bench-named object in each room the first time (<see cref="GlobalSettings.ScoutBenches"/>),
    /// with its path, so the picture's room and path can be set.
    /// </summary>
    internal sealed class CarapaceBench : MonoBehaviour
    {
        private static GameObject template;   // the broken bench, switched off, kept for the session
        private static string templateFrom;
        private static readonly HashSet<string> scouted = new HashSet<string>();
        private static string brokenIn;        // the room whose bench gave way (whole again when it loads)
        private static CarapaceBench instance;

        /// <summary>0.9.245: the wreck lying in this room, if a bench broke here (the Pocket Bench pictures the Knight in it).</summary>
        public static GameObject WreckHere { get; private set; }

        private static float breakingUntil = -1f;

        /// <summary>0.9.245: a bench is about to give way (the Pocket Bench's trip waits for it).</summary>
        public static bool Breaking => Time.time < breakingUntil;

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Carapace Bench");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CarapaceBench>();
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) =>
            {
                LetGo("left the room");
                brokenIn = null;
                brokenBench = null;
                WreckHere = null;
                breakingUntil = -1f;
                held.Clear();
                wreckFloor = null;
                if (BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && instance != null) instance.StartCoroutine(Scout(to.name));
            };
            Modding.ModHooks.SetPlayerBoolHook += (name, value) =>
            {
                if (name == nameof(PlayerData.atBench) && value && instance != null) instance.Sat();
                return value;
            };
        }

        // The broken bench (0.9.136, from 0.9.135's scout): in a City room, at the top of the scene.
        private const string DefaultScene = "Ruins2_07", DefaultPath = "broken_bench_02";
        private static string BenchScene => string.IsNullOrEmpty(BorrowedLightMod.GS?.BrokenBenchScene) ? DefaultScene : BorrowedLightMod.GS.BrokenBenchScene;
        private static string BenchPath => string.IsNullOrEmpty(BorrowedLightMod.GS?.BrokenBenchPath) ? DefaultPath : BorrowedLightMod.GS.BrokenBenchPath;

        /// <summary>The broken bench, loaded with the mod.</summary>
        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (BenchScene, BenchPath) };

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            if (preloaded != null && preloaded.TryGetValue(BenchScene, out var objects) && objects.TryGetValue(BenchPath, out GameObject go) && go != null)
                template = Group(new List<GameObject> { go }, $"{BenchScene}/{BenchPath} (loaded with the mod)");
            else BorrowedLightMod.Instance.LogWarn($"Heavy Carapace: the broken bench {BenchScene}/{BenchPath} didn't load; it's copied when the Knight first enters a room with it");
        }

        // ---- The scout, and the broken bench's picture ----

        private static IEnumerator Scout(string scene)
        {
            yield return new WaitForSeconds(1f);
            if (GameManager.instance == null || GameManager.instance.sceneName != scene) yield break;
            List<Renderer> benches;
            try
            {
                UnityEngine.SceneManagement.Scene here = UnityEngine.SceneManagement.SceneManager.GetSceneByName(scene);
                benches = FindObjectsOfType<Renderer>(true)
                    .Where(r => r != null && r.gameObject.scene == here && r.gameObject.name.IndexOf("bench", StringComparison.OrdinalIgnoreCase) >= 0
                        && !r.gameObject.name.StartsWith("BorrowedLight"))
                    .ToList();
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Bench scout: {e.Message}"); yield break; }
            if (benches.Count == 0) yield break;
            if (scene == LoopChain.HubScene)
            {
                Renderer home = benches.FirstOrDefault(r => r.gameObject.name == "RestBench");
                if (home != null) Learn(ModelOf(home));
            }

            if (BorrowedLightMod.GS.ScoutBenches && scouted.Add(scene))
                BorrowedLightMod.Instance.Log($"Bench scout: in {scene}: " + string.Join("; ", benches.Select(r =>
                    $"{Path(r.transform)}{(r.gameObject.activeInHierarchy ? "" : " (off)")} at ({r.transform.position.x:0.0}, {r.transform.position.y:0.0}), " +
                    $"{r.bounds.size.x:0.0}x{r.bounds.size.y:0.0}{(r.GetComponentsInParent<PlayMakerFSM>(true).Any(f => f.FsmName == "Bench Control") ? ", a bench to sit on" : "")}").ToArray()));

            if (template != null) yield break;
            string[] words = (BorrowedLightMod.GS.BrokenBenchMatch ?? "").Split(',').Select(w => w.Trim()).Where(w => w.Length > 0).ToArray();
            List<GameObject> broken = benches
                .Where(r => r.gameObject.activeInHierarchy && words.Any(w => r.gameObject.name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0)
                    && !r.GetComponentsInParent<PlayMakerFSM>(true).Any(f => f.FsmName == "Bench Control"))
                .Select(r => r.gameObject).ToList();
            // Only the topmost of the pieces: a piece inside another is copied with it.
            broken = broken.Where(g => !broken.Any(o => o != g && g.transform.IsChildOf(o.transform))).ToList();
            if (broken.Count == 0) yield break;
            template = Group(broken, scene);
        }

        /// <summary>
        /// The broken bench's pieces, copied into one switched-off group kept for the session, laid
        /// out as they lie, around the middle of their bottom: switched on and stood there, it lies
        /// as it does in its own room. Stripped of everything but its pictures.
        /// </summary>
        private static GameObject Group(List<GameObject> pieces, string from)
        {
            Bounds all = new Bounds();
            bool any = false;
            foreach (GameObject p in pieces)
                foreach (Renderer r in p.GetComponentsInChildren<Renderer>(true))
                {
                    if (!any) { all = r.bounds; any = true; }
                    else all.Encapsulate(r.bounds);
                }
            Vector3 foot = any ? new Vector3(all.center.x, all.min.y, pieces[0].transform.position.z) : pieces[0].transform.position;

            var group = new GameObject("BorrowedLight Broken Bench");
            group.SetActive(false);
            DontDestroyOnLoad(group);
            foreach (GameObject p in pieces)
            {
                GameObject copy = Instantiate(p, group.transform);
                copy.transform.position = p.transform.position - foot;
                copy.transform.rotation = p.transform.rotation;
                copy.transform.localScale = p.transform.lossyScale;
                foreach (MonoBehaviour mb in copy.GetComponentsInChildren<MonoBehaviour>(true))
                    if (!(mb is tk2dBaseSprite) && !(mb is tk2dSpriteAnimator)) DestroyImmediate(mb);
                foreach (Collider2D c in copy.GetComponentsInChildren<Collider2D>(true)) DestroyImmediate(c);
                copy.SetActive(true);
            }
            templateFrom = from;
            BorrowedLightMod.Instance.Log($"Heavy Carapace: the broken bench kept from {from}: {string.Join(", ", pieces.Select(p => Path(p.transform)).ToArray())}, " +
                $"{(any ? $"{all.size.x:0.0}x{all.size.y:0.0}" : "no picture")}");
            return group;
        }

        /// <summary>
        /// A sitter's own piece of bench, gone with the bench (0.9.139): Bretta's figure carries the
        /// section of bench under her, which stayed when the main one broke. Inside a figure named for
        /// a bench, the still pictures (no animation of their own) are hidden; the sitter herself,
        /// the largest animated one, stays. Returns what was hidden, for the log.
        /// </summary>
        private static string Unbench(Transform sitter)
        {
            if (sitter.gameObject.name.IndexOf("Bench", StringComparison.OrdinalIgnoreCase) < 0) return "";
            List<Renderer> pics = sitter.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToList();
            Renderer figure = pics.Where(r => r.GetComponent<tk2dSpriteAnimator>() != null)
                .OrderByDescending(r => r.bounds.size.x * r.bounds.size.y).FirstOrDefault();
            if (figure == null) return $"; nothing hidden: no animated figure among {string.Join(", ", pics.Select(r => r.gameObject.name).ToArray())}";
            var hidden = new List<string>();
            foreach (Renderer r in pics)
                if (r != figure && r.GetComponent<tk2dSpriteAnimator>() == null) { r.enabled = false; hidden.Add(r.gameObject.name); }
            return $"; figure {figure.gameObject.name}, hidden {(hidden.Count == 0 ? "nothing" : string.Join(", ", hidden.ToArray()))}";
        }

        /// <summary>
        /// The Knight, sitting, put down to the floor (0.9.138): by their body's box, whose bottom is
        /// where they sit, not their picture's (it has room below the body, and changes frame to frame:
        /// 0.9.137 left them above the wreck, 0.43 down one time and 0.23 the next). Sitting again in
        /// the wreck, they're already there: nothing more.
        /// </summary>
        private static float HeroToFloor(HeroController hero, float? floor)
        {
            if (!floor.HasValue) return ToFloor(hero.transform, hero.GetComponent<Renderer>(), floor);
            float drop = Mathf.Clamp(hero.transform.position.y - SitY(hero, floor.Value), 0f, 1.5f);
            Put(hero, hero.transform.position.y - drop);
            return drop;
        }

        /// <summary>
        /// Where the Knight sits in the wreck: their body's box bottom on the floor, then
        /// <see cref="GlobalSettings.CarapaceBenchSitLower"/> further, since the sitting pose is drawn
        /// above the box's bottom (0.9.138's box alone left them perched on air). From the floor,
        /// not from where they are, so it's the same however high the bench put them.
        /// </summary>
        private static float SitY(HeroController hero, float floor)
        {
            float y = hero.transform.position.y;
            BoxCollider2D body = hero.GetComponent<BoxCollider2D>();
            float bottom = body != null
                ? hero.transform.TransformPoint(new Vector3(body.offset.x, body.offset.y - body.size.y / 2f, 0f)).y
                : (hero.GetComponent<Renderer>()?.bounds.min.y ?? y);
            return floor + (y - bottom) - (body != null ? BorrowedLightMod.GS.CarapaceBenchSitLower : 0f);
        }

        // ---- Keeping the Knight on the floor while they sit in the wreck (0.9.140, 0.9.141) ----

        // The wreck's floor and middle, while it lies in this room.
        private static float? wreckFloor;
        private static float wreckX;
        private static bool holding;
        private static int putBack;
        private static float putBackMost;
        private static string firstClip;
        private static bool firstAtBench;

        /// <summary>The Knight to this height: their body (whose position the physics writes back onto the transform) and their transform.</summary>
        private static void Put(HeroController hero, float y)
        {
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            Vector3 p = hero.transform.position;
            hero.transform.position = new Vector3(p.x, y, p.z);
            if (rb != null) { rb.position = new Vector2(p.x, y); rb.velocity = Vector2.zero; }
        }

        /// <summary>
        /// The Knight's playing clip is one of the bench's: sitting ("Sit", "Sit Lean"…), asleep
        /// ("Sitting Asleep"…) or waking from it (0.9.142: waking began at the old seat's height,
        /// the rest having ended as the wake started).
        /// </summary>
        private static bool SitClip(HeroController hero, out string clip)
        {
            tk2dSpriteAnimator anim = hero.GetComponent<tk2dSpriteAnimator>();
            clip = anim != null && anim.CurrentClip != null ? anim.CurrentClip.name : null;
            if (clip == null) return false;
            if (clip.StartsWith("Sit", StringComparison.Ordinal)) return true;
            string set = BorrowedLightMod.GS.CarapaceBenchHoldClips ?? "";
            if (set != holdSet) { holdSet = set; holdWords = set.Split(',').Select(w => w.Trim()).Where(w => w.Length > 0).ToArray(); }
            foreach (string w in holdWords)
                if (clip.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private static string holdSet;
        private static string[] holdWords = new string[0];

        // What the Knight plays around a sit in the wreck, and how high (0.9.142), for the log: from
        // the sit until a moment after they're let go.
        private static readonly List<string> trail = new List<string>();
        private static string trailLast;
        private static float trailUntil = -1f;

        private static void Trail(HeroController hero, string clip, bool held)
        {
            if (clip == trailLast || trail.Count >= 24) return;
            trailLast = clip;
            float up = wreckFloor.HasValue ? hero.transform.position.y - SitY(hero, wreckFloor.Value) : 0f;
            trail.Add($"{clip ?? "none"}{(held ? "" : " (let go)")} {up:+0.00;-0.00;0.00}");
        }

        /// <summary>
        /// Every frame the Knight sits at the wreck, before the frame is drawn: down onto the floor.
        /// 0.9.140 held them only from a moment after sitting, so they were seen on the old seat's
        /// height first and then cut to the floor; from 0.9.141 the first frame they sit (the sitting
        /// clip playing, or the bench's rest begun) is already on the floor. The bench's machine puts
        /// them back up to its seat again and again while they rest (0.9.140's log: hundreds of times);
        /// each is undone the same frame.
        /// </summary>
        private void LateUpdate()
        {
            if (!wreckFloor.HasValue || brokenIn == null) return;
            HeroController hero = HeroController.instance;
            if (hero == null || PlayerData.instance == null || GameManager.instance == null || GameManager.instance.sceneName != brokenIn) return;
            bool sitClip = SitClip(hero, out string clip);
            bool sitting = PlayerData.instance.atBench || sitClip;
            if (!sitting)
            {
                if (holding) { LetGo("stood up"); trailUntil = Time.unscaledTime + 1.5f; }
                if (trailUntil > 0f)
                {
                    Trail(hero, clip, false);
                    if (Time.unscaledTime > trailUntil)
                    {
                        BorrowedLightMod.Instance.Log($"Heavy Carapace: the Knight's clips around the sit (height above sitting on the floor): {string.Join(" > ", trail.ToArray())}");
                        trail.Clear();
                        trailLast = null;
                        trailUntil = -1f;
                    }
                }
                return;
            }
            if (Mathf.Abs(hero.transform.position.x - wreckX) > 3f) return;
            if (!holding)
            {
                holding = true;
                firstClip = clip ?? "none";
                firstAtBench = PlayerData.instance.atBench;
                trail.Clear();
                trailLast = null;
                trailUntil = -1f;
            }
            Trail(hero, clip, true);
            float y = SitY(hero, wreckFloor.Value);
            float over = hero.transform.position.y - y;
            if (over <= 0.01f) return;
            putBack++;
            putBackMost = Mathf.Max(putBackMost, over);
            Put(hero, y);
        }

        /// <summary>The hold ends; the log says how the sit began and how often the Knight was put back down.</summary>
        private static void LetGo(string why)
        {
            if (!holding) return;
            BorrowedLightMod.Instance.Log($"Heavy Carapace: sat in the wreck, on the floor from the first frame (clip {firstClip}, " +
                $"{(firstAtBench ? "resting already" : "before the rest began")}); put back down {putBack} time(s) (at most {putBackMost:0.00} up) until they {why}");
            holding = false;
            putBack = 0;
            putBackMost = 0f;
        }

        /// <summary>
        /// Someone sitting on the bench, put down on the floor under it: their picture's bottom on the
        /// floor (or <see cref="GlobalSettings.CarapaceBenchSitDrop"/> lower, if there's no floor to
        /// find), never more than 1.5 down. Returns how far they went.
        /// </summary>
        private static float ToFloor(Transform who, Renderer pic, float? floor)
        {
            float drop = floor.HasValue && pic != null ? pic.bounds.min.y - floor.Value - 0.02f : BorrowedLightMod.GS.CarapaceBenchSitDrop;
            if (!floor.HasValue) BorrowedLightMod.Instance.LogWarn($"Heavy Carapace: no floor found under {who.name}; dropped {drop:0.00}");
            drop = Mathf.Clamp(drop, 0f, 1.5f);
            who.position -= new Vector3(0f, drop, 0f);
            return drop;
        }

        private static string Path(Transform t) => t.parent == null ? t.name : $"{Path(t.parent)}/{t.name}";

        // ---- The bench giving way ----

        public static int Threshold => BorrowedLightMod.GS.CarapaceBenchMasks;

        private void Sat()
        {
            if (!Tithes.IsOn(Tithes.HeavyCarapace)) return;
            int n = HeavyCarapace.Masks;   // as they sit, before the Bloodbank's refill
            string scene = GameManager.instance?.sceneName;
            if (scene == null) return;
            // Its bench already broken in this room (0.9.137): resting still works, on the floor in the wreck.
            if (brokenIn == scene) { StartCoroutine(SitInWreck(scene)); return; }
            if (n < Threshold) return;
            StartCoroutine(GiveWay(scene, n));
        }

        private static PlayMakerFSM brokenBench;

        /// <summary>
        /// The bench's own picture (its seat): the renderer on the bench's object itself, else its
        /// smallest enabled one. 0.9.136 took all its pictures together, lights and glows among them,
        /// and the wreck went below the street, out of sight, with the floor not found.
        /// </summary>
        private static Renderer Seat(PlayMakerFSM bench)
        {
            Renderer own = bench.GetComponent<Renderer>();
            if (own != null) return own;
            return bench.GetComponentsInChildren<Renderer>().Where(r => r.enabled)
                .OrderBy(r => r.bounds.size.x * r.bounds.size.y).FirstOrDefault();
        }

        /// <summary>The bench's pictures that make the bench (its seat and what lies on it), not its lights.</summary>
        private static List<Renderer> BenchPictures(PlayMakerFSM bench, Bounds seat)
        {
            Bounds near = seat;
            near.Expand(new Vector3(1f, 1f, 100f));
            return bench.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.bounds.size.x <= seat.size.x * 1.6f + 0.5f && r.bounds.size.y <= seat.size.y * 1.6f + 0.5f
                    && near.Contains(new Vector3(r.bounds.center.x, r.bounds.center.y, near.center.z)))
                .ToList();
        }

        /// <summary>The floor under the Knight (the ray starts at their middle, clear of the bench), else under the seat.</summary>
        private static float? FloorUnder(HeroController hero, Bounds seat) =>
            Hub.FigureBuilder.FloorBelow(hero.transform.position, 10f) ?? Hub.FigureBuilder.FloorBelow(new Vector2(seat.center.x, seat.center.y), 6f);

        /// <summary>Sitting again on a bench already broken: down onto the floor in the wreck, nothing more.</summary>
        private IEnumerator SitInWreck(string scene)
        {
            // The Knight is held on the floor by LateUpdate from the frame they sit; here only the
            // bench's own pictures, kept hidden in case the sit showed them again.
            for (int i = 0; i < 2; i++)
            {
                if (brokenBench != null && GameManager.instance.sceneName == scene)
                {
                    Renderer seat = Seat(brokenBench);
                    if (seat != null) foreach (Renderer r in BenchPictures(brokenBench, seat.bounds)) r.enabled = false;
                }
                if (i == 0) yield return new WaitForSeconds(BorrowedLightMod.GS.CarapaceBenchDelay);
            }
        }

        // ---- Which benches break (0.9.143) ----

        private static readonly HashSet<string> held = new HashSet<string>();

        /// <summary>What a picture is drawn from: its sprite collection and sprite, its sprite, or its mesh and texture.</summary>
        private static string ModelOf(Renderer r)
        {
            if (r == null) return null;
            tk2dBaseSprite tk = r.GetComponent<tk2dBaseSprite>();
            if (tk != null && tk.Collection != null)
            {
                tk2dSpriteDefinition def = tk.CurrentSprite;
                return $"{tk.Collection.spriteCollectionName}/{(def != null ? def.name : tk.spriteId.ToString())}";
            }
            if (r is SpriteRenderer sr) return sr.sprite != null ? $"sprite/{sr.sprite.name}" : null;
            MeshFilter mf = r.GetComponent<MeshFilter>();
            string mesh = mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "?";
            string tex = r.sharedMaterial != null && r.sharedMaterial.mainTexture != null ? r.sharedMaterial.mainTexture.name : "?";
            return $"mesh/{mesh}/{tex}";
        }

        /// <summary>Dirtmouth's bench, as drawn: kept in the settings, so a run loaded away from Dirtmouth knows it.</summary>
        private static void Learn(string model)
        {
            if (string.IsNullOrEmpty(model) || BorrowedLightMod.GS.CarapaceBenchHomeModel == model) return;
            BorrowedLightMod.GS.CarapaceBenchHomeModel = model;
            BorrowedLightMod.Instance.Log($"Heavy Carapace: Dirtmouth's bench is drawn from {model}; benches drawn the same can give way");
        }

        /// <summary>The pictures of benches that break: <see cref="GlobalSettings.CarapaceBenchModels"/>, or (empty) Dirtmouth's.</summary>
        private static List<string> Allowed()
        {
            string set = BorrowedLightMod.GS.CarapaceBenchModels;
            if (string.IsNullOrEmpty(set)) set = BorrowedLightMod.GS.CarapaceBenchHomeModel ?? "";
            return set.Split(',').Select(w => w.Trim()).Where(w => w.Length > 0).ToList();
        }

        private IEnumerator GiveWay(string scene, int masks)
        {
            // 0.9.245: arriving by the Pocket Bench, the Knight sits down under the trip's cover; the bench
            // gives way once the screen clears, so it's seen.
            if (Blessings.PocketBench.Arriving)
            {
                while (Blessings.PocketBench.Arriving) yield return null;
                if (GameManager.instance == null || GameManager.instance.sceneName != scene || PlayerData.instance == null || !PlayerData.instance.atBench) yield break;
                // 0.9.248: already broken on arrival (the trip set out from a wreck): nothing more.
                if (brokenIn == scene) yield break;
            }
            HeroController hero = HeroController.instance;
            if (hero == null) yield break;
            // The bench sat on: the nearest with a bench's machine.
            PlayMakerFSM bench = FindObjectsOfType<PlayMakerFSM>()
                .Where(f => f.FsmName == "Bench Control")
                .OrderBy(f => Vector2.Distance(f.transform.position, hero.transform.position))
                .FirstOrDefault();
            if (bench == null || Vector2.Distance(bench.transform.position, hero.transform.position) > 5f)
            {
                BorrowedLightMod.Instance.Log("Heavy Carapace: sat with the full load, but no bench was found to give way");
                yield break;
            }
            // Only a bench drawn like Dirtmouth's (0.9.143): the broken bench is that bench, broken,
            // and looks out of place anywhere else (Mato's dojo, Leg Eater's room).
            string model = ModelOf(bench.GetComponent<Renderer>());
            if (scene == LoopChain.HubScene && bench.gameObject.name == "RestBench") Learn(model);
            List<string> allowed = Allowed();
            if (model == null || !allowed.Contains(model))
            {
                if (held.Add(scene))
                    BorrowedLightMod.Instance.Log($"Heavy Carapace: {bench.gameObject.name} in {scene} holds under {masks} masks: it isn't drawn like Dirtmouth's bench " +
                        $"(its picture: {model ?? "none of its own"}; benches that break: {(allowed.Count == 0 ? "not known yet, until Dirtmouth's bench is seen" : string.Join(", ", allowed.ToArray()))})");
                yield break;
            }
            if (template == null)
            {
                BorrowedLightMod.Instance.Log($"Heavy Carapace: {bench.gameObject.name} would give way under {masks} masks, but the broken bench isn't known yet " +
                    "(enter its City room once this session, or set BrokenBenchScene and BrokenBenchPath)");
                yield break;
            }
            brokenIn = scene;
            breakingUntil = Time.time + BorrowedLightMod.GS.CarapaceBenchDelay + 1f;
            // The Knight settles onto it first.
            yield return new WaitForSeconds(BorrowedLightMod.GS.CarapaceBenchDelay);
            if (GameManager.instance.sceneName != scene || bench == null) yield break;
            Collapse(bench, hero, scene, masks, false);
        }

        /// <summary>
        /// 0.9.248 (the user: the bench should stay broken): a Pocket Bench trip that set out from a
        /// wreck arrives at a wreck. Called under the trip's cover, with the Knight resting on the
        /// bench they arrived at: it's broken at once, with no crunch or shake, so the cut-out of the
        /// Knight in the wreck glides onto a wreck. Returns whether it broke.
        /// </summary>
        public static bool BreakOnArrival(string scene)
        {
            HeroController hero = HeroController.instance;
            if (instance == null || hero == null || template == null || GameManager.instance == null || GameManager.instance.sceneName != scene) return false;
            if (brokenIn == scene) return true;
            PlayMakerFSM bench = FindObjectsOfType<PlayMakerFSM>()
                .Where(f => f.FsmName == "Bench Control")
                .OrderBy(f => Vector2.Distance(f.transform.position, hero.transform.position))
                .FirstOrDefault();
            if (bench == null || Vector2.Distance(bench.transform.position, hero.transform.position) > 5f)
            {
                BorrowedLightMod.Instance.Log($"Heavy Carapace: arrived from a wreck, but no bench was found in {scene} to break");
                return false;
            }
            brokenIn = scene;
            instance.Collapse(bench, hero, scene, HeavyCarapace.Masks, true);
            return true;
        }

        /// <summary>The bench breaks under the Knight: its pictures swapped for the wreck, and everyone on it down into it.</summary>
        private void Collapse(PlayMakerFSM bench, HeroController hero, string scene, int masks, bool quiet)
        {
            Renderer seatPic = Seat(bench);
            Bounds was = seatPic != null ? seatPic.bounds : new Bounds(bench.transform.position, new Vector3(2.9f, 1.4f, 0f));
            List<Renderer> pictures = seatPic != null ? BenchPictures(bench, was).Where(r => r.enabled).ToList() : new List<Renderer>();
            float? floor = FloorUnder(hero, was);
            foreach (Renderer r in pictures) r.enabled = false;
            brokenBench = bench;

            GameObject wreck = Instantiate(template);
            wreck.name = "BorrowedLight Broken Bench (sat on)";
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(wreck, UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            wreck.transform.position = new Vector3(was.center.x, floor ?? was.min.y, seatPic != null ? seatPic.transform.position.z : bench.transform.position.z);
            wreck.SetActive(true);
            WreckHere = wreck;

            // A heavy crunch, and the room shakes (not when it arrives broken, under the trip's cover).
            if (!quiet)
            {
                HeroAudioController ac = hero.GetComponent<HeroAudioController>();
                AudioClip thud = ac != null && ac.hardLanding != null ? ac.hardLanding.clip : null;
                Sfx.PlayPitched(thud, 1f, 0.6f);
                Sfx.PlayPitched(thud, 0.8f, 0.45f);
                try { (typeof(GameCameras).GetField("cameraShakeFSM")?.GetValue(GameCameras.instance) as PlayMakerFSM)?.SendEvent("AverageShake"); }
                catch (Exception) { }
            }

            // Down into the wreck, sitting on the floor: the Knight, and anyone else who was sitting on
            // the bench (0.9.136: Bretta on Dirtmouth's, Quirrel on Queen's Station's), everyone
            // talkable whose picture was on the bench.
            float drop = HeroToFloor(hero, floor);
            if (floor.HasValue) { wreckFloor = floor; wreckX = was.center.x; }
            var others = new List<string>();
            // Who might be sitting: anyone talkable, and any figure named for a bench ("Bretta Bench").
            var sitters = new HashSet<Transform>();
            foreach (PlayMakerFSM f in FindObjectsOfType<PlayMakerFSM>())
                if (f != null && f.FsmName == "npc_control") sitters.Add(f.transform);
            foreach (tk2dSpriteAnimator a in FindObjectsOfType<tk2dSpriteAnimator>())
                if (a != null && a.gameObject.name.IndexOf("Bench", StringComparison.OrdinalIgnoreCase) >= 0) sitters.Add(a.transform);
            foreach (Transform t in sitters)
            {
                if (t == null || t.gameObject.scene.name != scene || t.IsChildOf(bench.transform) || t.IsChildOf(hero.transform)
                    || t.IsChildOf(wreck.transform) || t.gameObject.name.StartsWith("BorrowedLight")) continue;
                Renderer pic = t.GetComponent<Renderer>() ?? t.GetComponentInChildren<Renderer>();
                if (pic == null || !pic.enabled) continue;
                Bounds b = pic.bounds;
                // On the seat: over it, their feet off the floor (anyone standing on the street, like
                // Elderbug, stays put; 0.9.136 moved him with the floor not found). Without a floor,
                // only a figure named for a bench counts.
                // A figure named for a bench ("Bretta Bench") sits on it whatever its picture's reach
                // (0.9.138: Bretta's reaches near the floor, and 0.9.137 left her up there).
                bool named = t.gameObject.name.IndexOf("Bench", StringComparison.OrdinalIgnoreCase) >= 0;
                bool over = b.center.x > was.min.x - 0.3f && b.center.x < was.max.x + 0.3f;
                bool onIt = over && (named || (floor.HasValue && b.min.y > floor.Value + 0.3f && b.min.y < was.max.y + 0.3f));
                if (!onIt) continue;
                // Down as far as the Knight went: they sat at the same seat.
                t.position -= new Vector3(0f, drop, 0f);
                others.Add($"{t.gameObject.name} ({drop:0.00} down{Unbench(t)})");
            }
            BorrowedLightMod.Instance.Log($"Heavy Carapace: {bench.gameObject.name} {(quiet ? "arrived broken (the trip set out from a wreck), with" : "gave way under")} {masks} lifeblood masks in {scene} " +
                $"(the broken bench from {templateFrom}; {pictures.Count} picture{(pictures.Count == 1 ? "" : "s")} hidden; the Knight {drop:0.00} down" +
                $"{(others.Count > 0 ? "; with them " + string.Join(", ", others.ToArray()) : "")}; whole again when the room loads)");
            breakingUntil = -1f;
        }
    }
}
