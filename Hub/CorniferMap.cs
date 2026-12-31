using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Generation;
using BorrowedLight.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// Cornifer's map (0.9.213). A letter Iselda has read for a descent comes with his map of it:
    /// in that descent, Quick Map has the Knight hold the map out, as with the game's own quick map,
    /// and shows the loop's rooms as he drew them, with the Knight's place marked.
    ///
    /// Each room is drawn from the game's map (Game_Map, the object named for the scene, and every
    /// drawing under it: some rooms are in several pieces), at its real size. A loop strings rooms
    /// from all over, so they're laid out anew, one after another, each joined to the one before at
    /// the gates the Knight passes through (MapLayout).
    ///
    /// 0.9.214: joins line up. A room goes with its gate straight across from the gate it's reached
    /// by, touching it if there's room, else further out along the same line (a straight line drawn
    /// between); only if that line is blocked is it put aside (a bent join). Loop generation scores
    /// each layout this way and keeps the cleanest of several tries (BorrowedLightMod.GenerateLayout), so
    /// most maps read as one connected map. A gate's place on its room comes from where the Knight
    /// has actually seen it (GS.GateSpots, learned in every room entered), or else from where it leads
    /// in the base game.
    /// </summary>
    internal sealed class CorniferMap : MonoBehaviour
    {
        private static CorniferMap instance;
        private CanvasGroup group;
        private RectTransform board;
        private RectTransform knight;
        private int builtFor = -1;
        private string builtKey;
        private MapLayout map;
        private float scale = 1f;

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Cornifer Map");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<CorniferMap>();
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) => { if (instance != null) instance.StartCoroutine(instance.LearnGates(to.name)); };
            Modding.ModHooks.AfterTakeDamageHook += (hazard, damage) =>
            {
                if (damage > 0 && instance != null && instance.state != State.Closed) instance.PutAway(true, "the Knight was hit");
                return damage;
            };
        }

        /// <summary>This descent's letter was read: Cornifer's map of it is in hand.</summary>
        public static bool Have
        {
            get
            {
                LocalSettings ls = BorrowedLightMod.LS;
                // 0.9.217: kept for every descent once a letter's been read (its level: LS.MapTier).
                return ls != null && ls.IsBorrowedLight && ls.LoopActive && ls.Layout != null && ls.MapTier > 0;
            }
        }

        // ---------------------------------------------------------------- holding the map out

        private enum State { Closed, Open, Closing }
        private State state = State.Closed;
        private Coroutine anim;

        /// <summary>The map is held out (Quick Map held down): the Knight is the map's, not stuck.</summary>
        internal static bool InHand => instance != null && instance.state == State.Open;

        private void Update()
        {
            HeroController hero = HeroController.instance;
            HeroActions a = InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;
            if (state == State.Closed)
            {
                if (Have && a != null && a.quickMap.WasPressed && CanTakeOut(hero)) TakeOut(hero);
            }
            else if (state == State.Open)
            {
                if (hero == null || a == null || !a.quickMap.IsPressed || !Have || hero.cState.transitioning || hero.cState.dead)
                    PutAway(hero == null || hero.cState.transitioning || hero.cState.dead, "let go");
                else if (!hero.cState.onGround) PutAway(true, "off the ground");
                else Walk(hero, a);
            }

            if (group == null) return;
            bool show = state == State.Open && board != null && Hud.Playing();
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * (show ? 6f : 10f));
            if (group.alpha > 0f) PlaceKnight();
        }

        private bool walking;

        /// <summary>0.9.215: as with the game's quick map, the Knight walks with the map held out.</summary>
        private void Walk(HeroController hero, HeroActions a)
        {
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            if (rb == null) return;
            float x = a.right.IsPressed && !a.left.IsPressed ? 1f : a.left.IsPressed && !a.right.IsPressed ? -1f : 0f;
            rb.velocity = new Vector2(x * hero.WALK_SPEED, rb.velocity.y);
            if (x > 0f && !hero.cState.facingRight) hero.FaceRight();
            else if (x < 0f && hero.cState.facingRight) hero.FaceLeft();
            if (anim != null) return;   // still taking it out
            bool now = x != 0f;
            if (now == walking) return;
            walking = now;
            string clip = Clip(hero, now ? "walk" : "idle");
            tk2dSpriteAnimator an = hero.GetComponent<tk2dSpriteAnimator>();
            if (clip != null && an != null) an.Play(clip);
        }

        private static bool CanTakeOut(HeroController hero) =>
            hero != null && Hud.Playing() && hero.acceptingInput && hero.cState.onGround && !hero.cState.transitioning
            && !hero.cState.dead && !hero.cState.attacking && !hero.cState.dashing && !hero.cState.recoiling;

        private void TakeOut(HeroController hero)
        {
            if (!Built()) Build();
            if (board == null) return;
            state = State.Open;
            hero.RelinquishControl();
            hero.StopAnimationControl();
            if (hero.GetComponent<Rigidbody2D>() is Rigidbody2D rb) rb.velocity = new Vector2(0f, rb.velocity.y);
            if (anim != null) StopCoroutine(anim);
            walking = false;
            anim = StartCoroutine(Opening(hero));
        }

        private void PutAway(bool now, string why)
        {
            HeroController hero = HeroController.instance;
            if (state == State.Closed) return;
            if (anim != null) { StopCoroutine(anim); anim = null; }
            if (now || hero == null) { state = State.Closed; Release(hero); return; }
            state = State.Closing;
            anim = StartCoroutine(Away(hero));
        }

        private IEnumerator Opening(HeroController hero)
        {
            yield return Play(hero, Clip(hero, "open"), Clip(hero, "idle"));
            anim = null;
        }

        private IEnumerator Away(HeroController hero)
        {
            yield return Play(hero, Clip(hero, "away"), null);
            state = State.Closed;
            Release(hero);
        }

        private static void Release(HeroController hero)
        {
            if (hero == null) return;
            hero.StartAnimationControl();
            hero.RegainControl();
        }

        /// <summary>
        /// 0.9.222: the first descent with Cornifer's map, a reminder of how to look at it (the map
        /// isn't there in the first descent, and can't be opened in Dirtmouth). Shown once a run, for
        /// eight seconds, the button named as bound.
        /// </summary>
        internal static IEnumerator Remind()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || ls.MapHintShown) yield break;
            ls.MapHintShown = true;
            yield return new WaitForSeconds(1.5f);
            string button = "Quick Map";
            try
            {
                string bound = InputHandler.Instance?.inputActions?.quickMap?.Bindings?.FirstOrDefault()?.Name;
                if (!string.IsNullOrEmpty(bound)) button = $"Quick Map ({bound})";
            }
            catch (System.Exception) { }
            string line = $"Hold {button} on the ground for Cornifer's map";
            ScreenNote.Show(line);
            yield return new WaitForSeconds(8f);
            ScreenNote.Hide();
        }

        /// <summary>The name of the pose with the map held (null: none).</summary>
        internal static string HeldClip(HeroController hero) => Clip(hero, "idle");

        /// <summary>The Knight puts it away again, and stands (0.10.15).</summary>
        internal static IEnumerator PutAway(HeroController hero) => Play(hero, Clip(hero, "away"), "Idle");

        /// <summary>The Knight takes out the map and holds it (0.9.221: also as the training voucher is shown to a Nailmaster).</summary>
        internal static IEnumerator HoldOut(HeroController hero) => Play(hero, Clip(hero, "open"), Clip(hero, "idle"));

        private static IEnumerator Play(HeroController hero, string first, string then)
        {
            tk2dSpriteAnimator an = hero != null ? hero.GetComponent<tk2dSpriteAnimator>() : null;
            if (an == null) yield break;
            if (first != null)
            {
                tk2dSpriteAnimationClip c = an.GetClipByName(first);
                if (c != null)
                {
                    an.Play(c);
                    yield return new WaitForSeconds(Mathf.Clamp(c.frames.Length / Mathf.Max(1f, c.fps), 0.05f, 0.6f));
                }
            }
            if (then != null) an.Play(then);
        }

        private static readonly Dictionary<string, string> clips = new Dictionary<string, string>();

        /// <summary>The Knight's own quick-map clips ("Map Open", "Map Idle", "Map Away" or near names).</summary>
        private static string Clip(HeroController hero, string which)
        {
            if (clips.TryGetValue(which, out string known)) return known;
            tk2dSpriteAnimator an = hero.GetComponent<tk2dSpriteAnimator>();
            var names = an?.Library?.clips?.Where(c => c != null && !string.IsNullOrEmpty(c.name)).Select(c => c.name).ToList() ?? new List<string>();
            // The standing quick map's own clips by name first; never the bench's ("Sit Map Open", 0.9.215).
            var mapClips = names.Where(n => n.ToLower().Contains("map") && !n.ToLower().Contains("sit")).ToList();
            string exact = which == "open" ? "Map Open" : which == "idle" ? "Map Idle" : which == "walk" ? "Map Walk" : "Map Away";
            string[] words = which == "open" ? new[] { "open", "up", "start" } : which == "idle" ? new[] { "idle", "stand" } : which == "walk" ? new[] { "walk" } : new[] { "away", "down", "end", "close" };
            string found = names.Contains(exact) ? exact : mapClips.FirstOrDefault(n => words.Any(w => n.ToLower().Contains(w)));
            if (found == null && which == "idle") found = names.Contains("Idle") ? "Idle" : null;
            if (found == null && which == "walk") found = names.Contains("Walk") ? "Walk" : null;
            clips[which] = found;
            if (clips.Count == 4)
                BorrowedLightMod.Instance.Log($"Cornifer's map: the Knight's map clips: open {clips["open"] ?? "none"}, idle {clips["idle"] ?? "none"}, walk {clips["walk"] ?? "none"}, away {clips["away"] ?? "none"}");
            return found;
        }

        // ---------------------------------------------------------------- learning where gates are

        private IEnumerator LearnGates(string scene)
        {
            yield return new WaitForSeconds(1f);
            GameManager gm = GameManager.instance;
            if (gm == null || gm.sceneName != scene || !RandoDataLoader.Load().GatesByScene.ContainsKey(scene)) yield break;
            float w = gm.sceneWidth, h = gm.sceneHeight;
            if (w < 1f || h < 1f) yield break;
            var spots = BorrowedLightMod.GS.GateSpots;
            int added = 0;
            foreach (TransitionPoint tp in FindObjectsOfType<TransitionPoint>())
            {
                if (tp == null || tp.gameObject.scene.name != scene) continue;
                string key = $"{scene}[{tp.name}]";
                if (spots.ContainsKey(key)) continue;
                Vector3 p = tp.transform.position;
                spots[key] = new[] { Mathf.Clamp01(p.x / w), Mathf.Clamp01(p.y / h) };
                added++;
            }
            if (added > 0) BorrowedLightMod.Instance.Log($"Cornifer's map: learned where {added} gate(s) of {scene} are ({spots.Count} known)");
        }

        // ---------------------------------------------------------------- drawing

        /// <summary>How clean a loop's map comes out (0: every join straight and touching); -1 if the game's map isn't there.</summary>
        public static int Score(LoopLayout layout, out string summary)
        {
            summary = "";
            if (MapLayout.Root() == null) return -1;
            var m = new MapLayout(layout);
            summary = m.Summary;
            return m.Score;
        }

        private bool Built()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            return board != null && builtFor == ls.LoopsCompleted + 1 && builtKey == MapLayout.Key(ls.Layout) + "|" + ls.MapTier + "|" + MapLayout.Grubs;
        }

        private void Build()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (MapLayout.Root() == null) return;   // the game's map isn't there yet
            try { map = new MapLayout(ls.Layout); }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Cornifer's map: couldn't lay it out: {e}"); return; }
            BorrowedLightMod.Instance.Log($"Cornifer's map: {map.Drawn.Count} rooms drawn; {map.Summary}");

            if (group != null) Destroy(group.gameObject);
            GameObject canvas = Hud.Canvas("BorrowedLight Cornifer's Map", 60, out group);
            var shade = new GameObject("Shade", typeof(RectTransform), typeof(Image));
            shade.transform.SetParent(canvas.transform, false);
            var sr = shade.GetComponent<RectTransform>();
            sr.anchorMin = Vector2.zero; sr.anchorMax = Vector2.one; sr.offsetMin = sr.offsetMax = Vector2.zero;
            shade.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.05f, 0.88f);

            var boardGo = new GameObject("Board", typeof(RectTransform));
            boardGo.transform.SetParent(canvas.transform, false);
            board = boardGo.GetComponent<RectTransform>();
            board.anchorMin = board.anchorMax = new Vector2(0.5f, 0.48f);
            board.sizeDelta = Vector2.zero;

            Rect b = map.Bounds;
            scale = Mathf.Min(1640f / Mathf.Max(0.1f, b.width), 800f / Mathf.Max(0.1f, b.height));

            foreach (var (p, q) in map.Lines) Line(p, q);
            foreach (MapLayout.Placed d in map.Drawn.Values) Room(d);

            // 0.9.217: the map's level. 2: benches, 3: the lost figure, 4: lifeblood cocoons.
            int tier = ls.MapTier;
            var shownPins = new List<string>();
            foreach (MapLayout.Placed d in map.Drawn.Values)
                foreach (MapLayout.Part pin in d.Pic.Pins)
                {
                    // 0.9.221: the Collector's Map adds the grubs, at any level (not a level of its own).
                    bool show = pin.Kind == "bench" && tier >= 2 || pin.Kind == "cocoon" && tier >= 4 || pin.Kind == "grub" && MapLayout.Grubs;
                    if (!show) continue;
                    Box(pin.Kind, new Rect(d.At.min + pin.At.min, pin.At.size), pin.Color, pin.Sprite, false, false);
                    shownPins.Add($"{pin.Kind} in {d.Pic.Scene}");
                }
            int loopNow = ls.LoopsCompleted + 1;
            if (tier >= 3 && ls.RescueByLoop.TryGetValue(loopNow, out RescueSpot lost) && !ls.Rescued.Contains(lost.Id)
                && map.Drawn.TryGetValue(lost.Scene, out MapLayout.Placed lr))
            {
                Text t = Hud.Label(board, "Lost", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Px(lr.At.center), 22, TextAnchor.MiddleCenter);
                t.text = NpcRoster.Get(lost.Id)?.Name ?? lost.Id;
                t.color = new Color(0.75f, 0.9f, 1f);
                shownPins.Add($"{lost.Id} in {lost.Scene}");
            }
            BorrowedLightMod.Instance.Log($"Cornifer's map: level {tier}; marked: {(shownPins.Count > 0 ? string.Join(", ", shownPins.ToArray()) : "nothing yet")}");

            if (map.Drawn.TryGetValue(map.GuardianScene ?? "", out MapLayout.Placed g))
            {
                Text t = Hud.Label(board, "Guardian", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), Px(new Vector2(g.At.center.x, g.At.yMin)) - new Vector2(0f, 6f), 24, TextAnchor.UpperCenter);
                t.text = GuardianPool.Get(ls.Layout.GuardianId)?.Name ?? "a guardian";
                t.color = new Color(1f, 0.82f, 0.6f);
            }
            if (map.Drawn.TryGetValue(map.StartScene ?? "", out MapLayout.Placed w))
            {
                Text t = Hud.Label(board, "Well", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Px(new Vector2(w.At.center.x, w.At.yMax)) + new Vector2(0f, 6f), 22, TextAnchor.LowerCenter);
                t.text = "The well";
            }

            Text title = Hud.Label(canvas.transform, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), 34, TextAnchor.UpperCenter);
            title.text = $"Cornifer's map: descent {ls.LoopsCompleted + 1}";

            var k = new GameObject("Knight", typeof(RectTransform), typeof(Image));
            k.transform.SetParent(board, false);
            knight = k.GetComponent<RectTransform>();
            knight.sizeDelta = new Vector2(40f, 40f);
            Image ki = k.GetComponent<Image>();
            if (MapLayout.Compass != null) { ki.sprite = MapLayout.Compass; ki.preserveAspect = true; }
            else { knight.sizeDelta = new Vector2(16f, 16f); knight.localRotation = Quaternion.Euler(0f, 0f, 45f); ki.color = new Color(1f, 0.95f, 0.7f); }

            builtFor = ls.LoopsCompleted + 1;
            builtKey = MapLayout.Key(ls.Layout) + "|" + ls.MapTier + "|" + MapLayout.Grubs;
        }

        private Vector2 Px(Vector2 mapPoint) => (mapPoint - map.Bounds.center) * scale;

        private void Room(MapLayout.Placed d)
        {
            if (d.Pic.Parts.Count == 0)
            {
                // Not on the game's map: a plain box.
                Box(d.Pic.Scene, d.At, new Color(0.75f, 0.8f, 0.85f, d.Faint ? 0.15f : 0.3f), null, false, false);
                return;
            }
            foreach (MapLayout.Part part in d.Pic.Parts)
                Box(d.Pic.Scene, new Rect(d.At.min + part.At.min, part.At.size), WithAlpha(part.Color, d.Faint ? 0.45f : 1f), part.Sprite, part.FlipX, part.FlipY);
        }

        private void Box(string name, Rect r, Color color, Sprite sprite, bool flipX, bool flipY)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(board, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = Px(r.center);
            rt.sizeDelta = r.size * scale;
            rt.localScale = new Vector3(flipX ? -1f : 1f, flipY ? -1f : 1f, 1f);
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
        }

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

        private void Line(Vector2 a, Vector2 b)
        {
            Vector2 pa = Px(a), pb = Px(b);
            var go = new GameObject("Line", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(board, false);
            var rt = go.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = pa;
            rt.sizeDelta = new Vector2((pb - pa).magnitude, 3f);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(pb.y - pa.y, pb.x - pa.x) * Mathf.Rad2Deg);
            go.GetComponent<Image>().color = new Color(0.85f, 0.85f, 0.75f, 0.6f);
        }

        /// <summary>The Knight on the map: their place in the room, as a share of the room's size.</summary>
        private void PlaceKnight()
        {
            if (knight == null || map == null) return;
            GameManager gm = GameManager.instance;
            HeroController hero = HeroController.instance;
            if (gm == null || hero == null || !map.Drawn.TryGetValue(gm.sceneName, out MapLayout.Placed d)) { knight.gameObject.SetActive(false); return; }
            knight.gameObject.SetActive(true);
            float w = Mathf.Max(1f, gm.sceneWidth), h = Mathf.Max(1f, gm.sceneHeight);
            Vector2 share = new Vector2(Mathf.Clamp01(hero.transform.position.x / w), Mathf.Clamp01(hero.transform.position.y / h));
            knight.anchoredPosition = Px(d.At.min + Vector2.Scale(share, d.At.size));
        }
    }

    /// <summary>
    /// A loop laid out as Cornifer would draw it: each room placed against the one before at the
    /// gates passed through, and how clean that came out (MapLayout.Score).
    /// </summary>
    internal sealed class MapLayout
    {
        // 0.9.229: rooms are measured by their drawn lines, not their pictures' clear borders, so these are small.
        private const float Gap = 0.05f;      // between joined rooms, in map units (more than Margin, or no join could touch)
        private const float Margin = 0.03f;   // rooms closer than this count as overlapping
        private const float Step = 0.4f;      // how far a crowded room is moved each try

        internal sealed class Part { public Sprite Sprite; public Rect At; public Color Color = Color.white; public bool FlipX, FlipY; public string Kind; }

        internal sealed class Pic
        {
            public string Scene;
            public Rect? Real;                 // where the world map has it (map units), or null if it isn't on the map
            public Vector2 Size = new Vector2(3f, 2f);
            public List<Part> Parts = new List<Part>();   // its drawings, from Real's lower left corner
            public List<Part> Pins = new List<Part>();    // the game map's pins in it (benches, cocoons), shown by the map's level
        }

        internal sealed class Placed { public Pic Pic; public Rect At; public bool Faint; }

        public readonly Dictionary<string, Placed> Drawn = new Dictionary<string, Placed>();
        public readonly List<(Vector2, Vector2)> Lines = new List<(Vector2, Vector2)>();
        public Rect Bounds;
        public int Score;
        public string Summary;
        public string StartScene, GuardianScene;

        public static string Key(LoopLayout l) => l == null ? "" : string.Join(";", l.AllLinks().Select(x => x.Exit + ">" + x.Entry).ToArray());

        public MapLayout(LoopLayout layout)
        {
            var straight = new List<string>();
            var bent = new List<string>();
            var doors = new List<string>();
            var missing = new List<string>();

            StartScene = SceneOf(layout.MainPath.Count > 0 ? layout.MainPath[0].Exit : "Crossroads_01");
            GuardianScene = layout.MainPath.Count > 0 ? SceneOf(layout.MainPath.Last().Entry) : null;
            Pic first = PicOf(StartScene);
            Drawn[StartScene] = new Placed { Pic = first, At = new Rect(Vector2.zero, first.Size) };

            var links = layout.MainPath.Select(l => (l, false))
                .Concat(layout.Branches.SelectMany(b => b.Links).Select(l => (l, true)))
                .Concat((layout.SideRooms ?? new List<ChainLink>()).Select(l => (l, true)));
            foreach (var (link, faint) in links)
            {
                string from = SceneOf(link.Exit), to = SceneOf(link.Entry);
                if (!Drawn.TryGetValue(from, out Placed a)) continue;
                Vector2 p = a.At.min + GatePoint(link.Exit, out string outDir);
                Vector2 q = GatePoint(link.Entry, out _);
                if (Drawn.TryGetValue(to, out Placed again)) { Lines.Add((p, again.At.min + q)); continue; }

                Pic b = PicOf(to);
                if (b.Real == null) missing.Add(to);
                Rect at = Place(a.At, p, q, b.Size, Dir(outDir), out Join join);
                Drawn[to] = new Placed { Pic = b, At = at, Faint = faint };
                if (join != Join.Touching) Lines.Add((p, at.min + q));
                if (join == Join.Straight) straight.Add(to);
                else if (join == Join.Bent) bent.Add(to);
                else if (join == Join.Door) doors.Add(to);
            }

            Bounds = Drawn.Values.Select(d => d.At).Aggregate((x, y) => Rect.MinMaxRect(Mathf.Min(x.xMin, y.xMin), Mathf.Min(x.yMin, y.yMin), Mathf.Max(x.xMax, y.xMax), Mathf.Max(x.yMax, y.yMax)));
            // Bent joins break the picture; a straight gap or a door's line hardly does.
            Score = bent.Count * 10 + straight.Count + doors.Count;
            Summary = $"{Drawn.Count - 1 - straight.Count - bent.Count - doors.Count} joins touching" +
                (straight.Count > 0 ? $", {straight.Count} straight across a gap ({string.Join(", ", straight.ToArray())})" : "") +
                (bent.Count > 0 ? $", {bent.Count} bent ({string.Join(", ", bent.ToArray())})" : "") +
                (doors.Count > 0 ? $", {doors.Count} through doors ({string.Join(", ", doors.ToArray())})" : "") +
                (missing.Count > 0 ? $"; not on the game's map (a plain box): {string.Join(", ", missing.ToArray())}" : "");
        }

        private enum Join { Touching, Straight, Bent, Door }

        private bool Free(Rect r) => Drawn.Values.All(d => !Inflate(d.At, Margin).Overlaps(r));
        private static Rect Inflate(Rect r, float m) => Rect.MinMaxRect(r.xMin - m, r.yMin - m, r.xMax + m, r.yMax + m);

        /// <summary>Where the next room goes: its gate straight across from the last one's, as near as it fits.</summary>
        private Rect Place(Rect from, Vector2 p, Vector2 q, Vector2 size, Vector2 dir, out Join join)
        {
            if (dir != Vector2.zero)
            {
                Vector2 ideal = p + dir * Gap - q;
                var r = new Rect(ideal, size);
                if (Free(r)) { join = Join.Touching; return r; }
                // Further out along the same line: the gates still face each other.
                for (int k = 1; k <= 40; k++)
                {
                    r = new Rect(ideal + dir * (Step * k), size);
                    if (Free(r)) { join = Join.Straight; return r; }
                }
                join = Join.Bent;
                Vector2 side = new Vector2(-dir.y, dir.x);
                for (int k = 1; k <= 30; k++)
                    foreach (float s in new[] { 1f, -1f, 2f, -2f })
                    {
                        r = new Rect(ideal + dir * (Step * k) + side * (Step * s * k * 0.5f), size);
                        if (Free(r)) return r;
                    }
                return new Rect(ideal + dir * (Step * 41), size);
            }
            // A door: beside its room, wherever there's space, level with the door.
            join = Join.Door;
            for (int k = 0; k <= 30; k++)
            {
                float out_ = Gap + Step * k;
                var tries = new[]
                {
                    new Rect(new Vector2(from.xMax + out_, p.y - q.y), size),
                    new Rect(new Vector2(from.xMin - out_ - size.x, p.y - q.y), size),
                    new Rect(new Vector2(p.x - q.x, from.yMin - out_ - size.y), size),
                    new Rect(new Vector2(p.x - q.x, from.yMax + out_), size),
                };
                foreach (Rect r in tries) if (Free(r)) return r;
            }
            return new Rect(new Vector2(from.xMax + Step * 31, p.y - q.y), size);
        }

        // ---------------------------------------------------------------- the rooms' pictures

        private static readonly Dictionary<string, Pic> pics = new Dictionary<string, Pic>();
        private static Transform mapRoot;
        private static readonly Dictionary<string, Transform> byName = new Dictionary<string, Transform>();
        public static Sprite Compass;

        public static Transform Root()
        {
            if (mapRoot != null) return mapRoot;
            GameObject gm = GameManager.instance != null ? GameManager.instance.gameMap : null;
            if (gm == null) return null;
            mapRoot = gm.transform;
            pics.Clear();
            byName.Clear();
            foreach (Transform t in mapRoot.GetComponentsInChildren<Transform>(true))
                if (!byName.ContainsKey(t.name) && t.GetComponentInChildren<SpriteRenderer>(true) != null) byName[t.name] = t;
            // 0.9.216: the Knight's own map icon, the one the Wayward Compass shows ("Map_Knight_Pin_Compass_…").
            if (Compass == null)
            {
                var knights = Resources.FindObjectsOfTypeAll<Sprite>().Where(x => x != null && x.name.StartsWith("Map_Knight_Pin_Compass_"))
                    .GroupBy(x => x.name).Select(g => g.First()).OrderBy(x => x.name).ToList();
                Compass = knights.FirstOrDefault();
                BorrowedLightMod.Instance.Log(knights.Count > 0
                    ? $"Cornifer's map: the Knight's map icons: {string.Join(", ", knights.Select(x => x.name).ToArray())}; using {Compass.name}"
                    : "Cornifer's map: no Map_Knight_Pin_Compass_ icon loaded; the Knight is a plain mark");
            }
            return mapRoot;
        }

        private static readonly HashSet<string> partsLogged = new HashSet<string>();

        private static Pic PicOf(string scene)
        {
            if (pics.TryGetValue(scene, out Pic p)) return p;
            p = new Pic { Scene = scene };
            pics[scene] = p;
            Transform root = Root();
            if (root == null || !byName.TryGetValue(scene, out Transform t) || t == null) return p;

            // Every drawing under the room's object, not another room's.
            var scenes = RandoDataLoader.Load().GatesByScene;
            var found = new List<(Sprite s, Rect r, Color c, bool fx, bool fy)>();
            var drawn = new List<Rect>();   // 0.9.229: each piece's lines, without its picture's clear border
            var pins = new List<(string kind, Sprite s, Rect r, Color c)>();
            foreach (SpriteRenderer sr in t.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.transform != t && Under(sr.transform, t, scenes, scene)) continue;
                if (!IsDrawing(sr))
                {
                    string kind = PinKind(sr.name);
                    if (kind != null && sr.sprite != null)
                    {
                        Vector3 plo = root.InverseTransformPoint(sr.transform.TransformPoint(sr.sprite.bounds.min));
                        Vector3 phi = root.InverseTransformPoint(sr.transform.TransformPoint(sr.sprite.bounds.max));
                        pins.Add((kind, sr.sprite, Rect.MinMaxRect(Mathf.Min(plo.x, phi.x), Mathf.Min(plo.y, phi.y), Mathf.Max(plo.x, phi.x), Mathf.Max(plo.y, phi.y)), sr.color));
                    }
                    continue;
                }
                Sprite sprite = FullDrawing(sr, scene);
                if (sprite == null) continue;
                Vector3 lo = root.InverseTransformPoint(sr.transform.TransformPoint(sprite.bounds.min));
                Vector3 hi = root.InverseTransformPoint(sr.transform.TransformPoint(sprite.bounds.max));
                Rect whole = Rect.MinMaxRect(Mathf.Min(lo.x, hi.x), Mathf.Min(lo.y, hi.y), Mathf.Max(lo.x, hi.x), Mathf.Max(lo.y, hi.y));
                found.Add((sprite, whole, sr.color, hi.x < lo.x, hi.y < lo.y));
                drawn.Add(LinesOf(sprite, sr.transform, root) ?? whole);
            }
            // 0.9.215: only the room's own drawings. Its object also holds the map's pins (benches, stags,
            // dream trees), the arrows at an area's edge and pop-up boards, which aren't the room.
            if (found.Count == 0) return p;
            // The room's size is its lines' (0.9.229): the pictures' clear borders left gaps between joined rooms.
            Rect all = drawn.Aggregate((x, y) => Rect.MinMaxRect(Mathf.Min(x.xMin, y.xMin), Mathf.Min(x.yMin, y.yMin), Mathf.Max(x.xMax, y.xMax), Mathf.Max(x.yMax, y.yMax)));
            p.Real = all;
            p.Size = all.size;
            foreach (var f in found)
                p.Parts.Add(new Part { Sprite = f.s, At = new Rect(f.r.min - all.min, f.r.size), Color = f.c, FlipX = f.fx, FlipY = f.fy });
            foreach (var pin in pins)
                p.Pins.Add(new Part { Kind = pin.kind, Sprite = pin.s, At = new Rect(pin.r.min - all.min, pin.r.size), Color = pin.c });
            if (found.Count > 1 && partsLogged.Add(scene))
                BorrowedLightMod.Instance.Log($"Cornifer's map: {scene} is drawn in {found.Count} pieces: {string.Join(", ", found.Select(f => f.s.name).ToArray())}");
            return p;
        }

        private static Dictionary<string, Sprite> plainByName;
        private static readonly HashSet<string> sketchLogged = new HashSet<string>();

        /// <summary>
        /// A piece's fully drawn picture, never Cornifer's sketch (0.9.229): a RoughMapRoom's fullSprite,
        /// or for a "…_Cornifer" sketch the picture of the same name without it. Logged once a room.
        /// </summary>
        private static Sprite FullDrawing(SpriteRenderer sr, string scene)
        {
            Sprite sprite = sr.sprite;
            Component rough = sr.GetComponent("RoughMapRoom");
            if (rough != null && rough.GetType().GetField("fullSprite")?.GetValue(rough) is Sprite full && full != null) return full;
            if (sprite == null || !sprite.name.EndsWith("_Cornifer")) return sprite;
            if (plainByName == null)
            {
                plainByName = new Dictionary<string, Sprite>();
                foreach (Sprite x in Resources.FindObjectsOfTypeAll<Sprite>())
                    if (x != null && !plainByName.ContainsKey(x.name)) plainByName[x.name] = x;
            }
            string plain = sprite.name.Substring(0, sprite.name.Length - "_Cornifer".Length);
            bool got = plainByName.TryGetValue(plain, out Sprite p) || plainByName.TryGetValue(plain.Replace("__", "_"), out p);
            if (sketchLogged.Add(scene))
                BorrowedLightMod.Instance.Log($"Cornifer's map: {scene}'s piece {sr.name} is a sketch ({sprite.name}) with no RoughMapRoom; {(got ? "drawn as " + p.name : "no full picture found, the sketch it is")}");
            return got ? p : sprite;
        }

        /// <summary>Where a picture's lines are (its mesh's corners: the clear border is cut away), in the map's units.</summary>
        private static Rect? LinesOf(Sprite sprite, Transform t, Transform root)
        {
            Vector2[] v;
            try { v = sprite.vertices; } catch { return null; }
            if (v == null || v.Length < 3) return null;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (Vector2 c in v)
            {
                Vector3 w = root.InverseTransformPoint(t.TransformPoint(c));
                x0 = Mathf.Min(x0, w.x); y0 = Mathf.Min(y0, w.y); x1 = Mathf.Max(x1, w.x); y1 = Mathf.Max(y1, w.y);
            }
            return x1 > x0 && y1 > y0 ? Rect.MinMaxRect(x0, y0, x1, y1) : (Rect?)null;
        }

        /// <summary>The Collector's Map is owned (0.9.221): grubs are pinned on Cornifer's map too.</summary>
        internal static bool Grubs => PlayerData.instance != null && PlayerData.instance.GetBool(nameof(PlayerData.hasPinGrub));

        private static readonly HashSet<string> otherPins = new HashSet<string>();

        /// <summary>Which of the game map's pins this is, of those the map's levels show (0.9.217; grubs 0.9.221).</summary>
        private static string PinKind(string name)
        {
            string n = name.ToLower();
            if (n.StartsWith("pin_bench")) return "bench";
            if (n.StartsWith("pin_blue_health")) return "cocoon";
            if (n.Contains("grub")) return "grub";
            // Any other pin's name, once, to find the grubs' if they're named otherwise.
            if (n.StartsWith("pin") && otherPins.Add(n))
                BorrowedLightMod.Instance.Log($"Cornifer's map: another pin on the game map: {name}");
            return null;
        }

        /// <summary>A room's drawing (one with a RoughMapRoom, or not named as a pin, arrow or board).</summary>
        private static bool IsDrawing(SpriteRenderer sr)
        {
            if (sr.GetComponent("RoughMapRoom") != null) return true;
            string n = sr.name.ToLower();
            return !(n.StartsWith("pin") || n.Contains("arrow") || n.Contains("pop_up") || n.Contains("backboard") || n.Contains("icon"));
        }

        /// <summary>Whether a drawing belongs to another room nested under this one.</summary>
        private static bool Under(Transform x, Transform room, Dictionary<string, List<GateInfo>> scenes, string scene)
        {
            for (Transform up = x; up != null && up != room; up = up.parent)
                if (up.name != scene && scenes.ContainsKey(up.name)) return true;
            return false;
        }

        /// <summary>Where a gate sits on its room's picture, from the picture's lower left corner.</summary>
        private static Vector2 GatePoint(string gateName, out string direction)
        {
            LogicData data = RandoDataLoader.Load();
            direction = "Door";
            string scene = SceneOf(gateName);
            Pic p = PicOf(scene);
            Rect r = p.Real ?? new Rect(Vector2.zero, p.Size);
            if (!data.Gates.TryGetValue(gateName, out GateInfo g)) return r.size / 2f;
            direction = g.Direction ?? "Door";

            // Seen in play: its place in the room, as a share of the room's size.
            Vector2? seen = null;
            if (BorrowedLightMod.GS.GateSpots.TryGetValue(gateName, out float[] s) && s != null && s.Length == 2)
                seen = new Vector2(r.xMin + s[0] * r.width, r.yMin + s[1] * r.height);

            Rect? n = p.Real != null && g.VanillaTarget != null ? PicOf(SceneOf(g.VanillaTarget)).Real : null;
            Vector2 at;
            switch (direction)
            {
                case "Left": at = new Vector2(r.xMin, seen?.y ?? Along(r.yMin, r.yMax, n?.yMin, n?.yMax)); break;
                case "Right": at = new Vector2(r.xMax, seen?.y ?? Along(r.yMin, r.yMax, n?.yMin, n?.yMax)); break;
                case "Top": at = new Vector2(seen?.x ?? Along(r.xMin, r.xMax, n?.xMin, n?.xMax), r.yMax); break;
                case "Bot": at = new Vector2(seen?.x ?? Along(r.xMin, r.xMax, n?.xMin, n?.xMax), r.yMin); break;
                default: at = seen ?? (n.HasValue ? new Vector2(Mathf.Clamp(n.Value.center.x, r.xMin, r.xMax), Mathf.Clamp(n.Value.center.y, r.yMin, r.yMax)) : r.center); break;
            }
            return at - r.min;
        }

        /// <summary>The middle of the stretch two ranges share, or the near end of ours if they don't meet.</summary>
        private static float Along(float a0, float a1, float? b0, float? b1)
        {
            if (!b0.HasValue || !b1.HasValue) return (a0 + a1) / 2f;
            float lo = Mathf.Max(a0, b0.Value), hi = Mathf.Min(a1, b1.Value);
            return lo <= hi ? (lo + hi) / 2f : Mathf.Clamp((b0.Value + b1.Value) / 2f, a0, a1);
        }

        private static string SceneOf(string gateName)
        {
            int i = gateName.IndexOf('[');
            return i > 0 ? gateName.Substring(0, i) : gateName;
        }

        private static Vector2 Dir(string direction)
        {
            switch (direction)
            {
                case "Left": return Vector2.left;
                case "Right": return Vector2.right;
                case "Top": return Vector2.up;
                case "Bot": return Vector2.down;
                default: return Vector2.zero;
            }
        }
    }
}
