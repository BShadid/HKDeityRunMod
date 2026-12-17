using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// Deep Cut, reworked (0.9.151): the wounds are the enemy's, not the Knight's. Each nail hit that
    /// lands on a foe that bleeds cuts it: its own meter of 100 fills by
    /// <see cref="GlobalSettings.BladeWoundPerHit"/> for a hit worth the nail's damage (more for a
    /// harder one) and drains faster the deeper it is (see DrainAt). The deeper its wounds, the harder
    /// the nail hits that foe, up to 60% of the nail's damage (see Max). Other foes take the nail as usual, so
    /// the bonus is for keeping up the assault on one, not for mowing down many (that's the Brood's).
    ///
    /// The look (0.9.152): one claw mark over the foe's head, the game's own
    /// "brumm_shield_pieces_0001_Layer-5" (or whichever picture <see cref="GlobalSettings.BladeWoundSprite"/>
    /// names), pulsing red: larger, deeper red, bolder and quicker to pulse as the wounds deepen,
    /// with a glow behind it once they're deep. Set the setting to "tally" (or if the picture isn't
    /// loaded) for 0.9.151's tally scratches instead: one stroke per point, in fives, the newest
    /// fading as its wound closes. The first wound of a session logs the loaded pictures named like
    /// scratches or marks, to choose from.
    /// </summary>
    internal sealed class DeepCutWounds : MonoBehaviour
    {
        private sealed class Wound
        {
            public float Blood;
            public Renderer Body;
            public GameObject Marks;
            public readonly List<SpriteRenderer> Strokes = new List<SpriteRenderer>();
            public int Shown = -1;
            public SpriteRenderer Claw, Glow;
            public float Phase;
            public Collider2D Box;
        }

        private static DeepCutWounds instance;
        private static readonly Dictionary<HealthManager, Wound> wounds = new Dictionary<HealthManager, Wound>();
        private static readonly List<HealthManager> gone = new List<HealthManager>();
        private static Sprite stroke, claw;
        private static bool scouted, clawLogged;
        private static string clawMissingIn;
        public const string DefaultClaw = "brumm_shield_pieces_0001_Layer-5";

        private static readonly Color Cut = new Color(0.78f, 0.06f, 0.06f, 1f);
        private static readonly Color Edge = new Color(0.05f, 0.0f, 0.0f, 0.9f);
        private const float StrokeW = 0.07f, StrokeH = 0.42f, Spacing = 0.14f, GroupGap = 0.24f;

        public static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("BorrowedLight Deep Cut Wounds");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<DeepCutWounds>();
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) => Clear();
        }

        /// <summary>
        /// The most the wounds add (0.9.158): BladeWoundMaxShare (60%) of the nail's damage, not a flat
        /// +9, so the nail's upgrades still matter: +3 on the old nail (5), +5, +7, +10, +12 on Pure Nail.
        /// </summary>
        internal static int Max
        {
            get
            {
                int nail = PlayerData.instance != null ? PlayerData.instance.nailDamage : 5;
                return Mathf.Max(1, Mathf.FloorToInt(nail * Mathf.Max(0f, BorrowedLightMod.GS.BladeWoundMaxShare) + 0.0001f));
            }
        }

        /// <summary>
        /// The meter's mark for the full bonus: one hit short of 100 (0.9.158). The bonus is read at the
        /// moment a hit lands, after the meter has drained since the last; at 100 exactly the full bonus
        /// would never be there when it counted. With this, a meter topped up by every hit stays full.
        /// </summary>
        private static float Full => Mathf.Clamp(100f - BorrowedLightMod.GS.BladeWoundPerHit, 10f, 100f);

        private static int Steps(float blood) => Mathf.Clamp(Mathf.FloorToInt(blood / Full * Max + 0.0001f), 0, Max);

        /// <summary>
        /// How fast a wound closes, a second: BladeWoundDrain (4) when shallow, up to BladeWoundDrain +
        /// BladeWoundDrainDeep (20) when full, at 12 a hit (0.9.159, tuned in play from 0.9.158's 8/28 at
        /// 10 a hit). A full wound holds at about two hits a second of steady pressure; a looser pace
        /// holds most of it.
        /// </summary>
        private static float DrainAt(float blood) =>
            Mathf.Max(0f, BorrowedLightMod.GS.BladeWoundDrain) + Mathf.Max(0f, BorrowedLightMod.GS.BladeWoundDrainDeep) * Mathf.Clamp01(blood / 100f);

        /// <summary>The bonus the nail does to this foe now.</summary>
        // The deeper cut's sound (0.9.157): the game's enemy_damage, played again under its own hit,
        // pitched down and so slowed: a heavier thud the deeper the wounds, a sound of the foe's, not
        // the Knight's (hero_damage would read as the Knight being hit). BladeWoundSound names another.
        private static AudioClip thud;
        private static string thudMissingIn;
        private static float lastThud;

        /// <summary>A nail hit made harder by this foe's wounds: the thud, lower and louder as they deepen.</summary>
        public static void Thud(int woundDamage)
        {
            if (woundDamage <= 0 || Time.time - lastThud < 0.06f) return;   // one a swing, not one a foe under a cyclone
            AudioClip clip = ThudClip();
            if (clip == null) return;
            lastThud = Time.time;
            float f = Mathf.Clamp01((float)woundDamage / Max);
            Sfx.PlayPitched(clip, Mathf.Lerp(0.55f, 1f, f) * Mathf.Max(0f, BorrowedLightMod.GS.BladeWoundSoundVolume), Mathf.Lerp(0.85f, 0.55f, f));
        }

        private static AudioClip ThudClip()
        {
            string named = BorrowedLightMod.GS.BladeWoundSound;
            if (string.IsNullOrEmpty(named)) named = "enemy_damage";
            if (thud != null && thud.name == named) return thud;
            string room = GameManager.instance != null ? GameManager.instance.sceneName : "";
            if (thudMissingIn == room) return null;
            thud = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == named);
            if (thud == null) { thudMissingIn = room; BorrowedLightMod.Instance.LogWarn($"Deep Cut: the sound {named} isn't loaded in {room}"); }
            else BorrowedLightMod.Instance.Log($"Deep Cut: the deeper cuts sound as {named} ({thud.length:0.00}s), pitched 0.85 down to 0.55");
            return thud;
        }

        public static int DamageFor(HealthManager foe) =>
            foe != null && wounds.TryGetValue(foe, out Wound w) ? Steps(w.Blood) : 0;

        /// <summary>A cut: this much more on the foe's own meter.</summary>
        public static void Add(HealthManager foe, float blood)
        {
            if (foe == null || blood <= 0f) return;
            if (!wounds.TryGetValue(foe, out Wound w))
            {
                w = new Wound { Body = BodyOf(foe), Box = foe.GetComponent<Collider2D>() };
                wounds[foe] = w;
                Scout();
            }
            int before = Steps(w.Blood);
            w.Blood = Mathf.Min(100f, w.Blood + blood);
            if (Steps(w.Blood) == Max && before < Max)
                BorrowedLightMod.Instance.Log($"Deep Cut: {foe.name} is cut to the bone (+{Max} nail damage on it)");
        }

        public static void Clear()
        {
            foreach (Wound w in wounds.Values) if (w.Marks != null) Destroy(w.Marks);
            wounds.Clear();
        }

        private void Update()
        {
            if (wounds.Count == 0) return;
            bool on = BladeFavors.BloodActive;
            gone.Clear();
            foreach (var kv in wounds)
            {
                HealthManager foe = kv.Key;
                Wound w = kv.Value;
                if (!on || foe == null || !foe.gameObject.activeInHierarchy || foe.hp <= 0) { gone.Add(foe); continue; }
                w.Blood = Mathf.Max(0f, w.Blood - DrainAt(w.Blood) * Time.deltaTime);
                if (w.Blood <= 0f) { gone.Add(foe); continue; }
                Draw(foe, w);
            }
            foreach (HealthManager foe in gone)
            {
                if (wounds.TryGetValue(foe, out Wound w) && w.Marks != null) Destroy(w.Marks);
                wounds.Remove(foe);
            }
        }

        // ---- The scratches ----

        /// <summary>The foe's picture: its own renderer, else its largest child's.</summary>
        private static Renderer BodyOf(HealthManager foe)
        {
            Renderer own = foe.GetComponent<Renderer>();
            if (own != null) return own;
            return foe.GetComponentsInChildren<Renderer>()
                .Where(r => r is MeshRenderer || r is SpriteRenderer)
                .OrderByDescending(r => r.bounds.size.x * r.bounds.size.y).FirstOrDefault();
        }

        private static void Draw(HealthManager foe, Wound w)
        {
            int steps = Steps(w.Blood);
            if (w.Marks == null)
            {
                w.Marks = new GameObject($"BorrowedLight Wounds ({foe.name})");
                w.Shown = -1;
                w.Strokes.Clear();
                w.Claw = w.Glow = null;
                w.Phase = Random.value * 6.28f;
            }
            // Over its hitbox (0.9.154), not its picture: a picture's frame is often much taller than
            // the foe drawn in it, which put the mark far above some foes.
            Bounds b = w.Box != null && w.Box.enabled ? w.Box.bounds
                : w.Body != null ? w.Body.bounds : new Bounds(foe.transform.position, Vector3.one);
            w.Marks.transform.position = new Vector3(b.center.x, b.max.y + 0.15f, foe.transform.position.z - 0.01f);
            Sprite c = ClawSprite();
            if (c != null) { DrawClaw(w, c, steps); return; }
            if (steps != w.Shown)
            {
                Build(w, steps);
                w.Shown = steps;
            }
            // The newest stroke fades as its wound closes toward the step below.
            if (steps > 0 && w.Strokes.Count >= steps * 2)
            {
                float within = w.Blood / 100f * Max - steps;   // 0..1 toward the next step
                float a = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(within * 2f));
                SetAlpha(w.Strokes[steps * 2 - 1], Cut, a);
                SetAlpha(w.Strokes[steps * 2 - 2], Edge, a * 0.9f);
            }
        }

        private static void SetAlpha(SpriteRenderer r, Color c, float a) { c.a *= a; r.color = c; }

        // 0.9.156: vivid, not the washed pink to dark red of before; drawn as flat colour (Solid), so
        // these are the colours seen, not tints over the picture's own grey.
        private static readonly Color ClawLight = new Color(1f, 0.22f, 0.12f, 1f);
        private static readonly Color ClawDeep = new Color(0.9f, 0f, 0.04f, 1f);
        private static readonly Color ClawHot = new Color(1f, 0.75f, 0.55f, 1f);   // the peak of each throb, once deep
        private static Material solid;
        private static bool solidLogged;

        /// <summary>A material that draws a picture's shape in the renderer's colour alone (Unity's own
        /// text shader), so the claw is the red it's given rather than red over grey. Null if missing.</summary>
        private static Material Solid()
        {
            if (solid == null && !solidLogged)
            {
                Shader sh = Shader.Find("GUI/Text Shader");
                if (sh != null) solid = new Material(sh);
                BorrowedLightMod.Instance.Log(sh != null ? "Deep Cut: the claw drawn in flat colour (GUI/Text Shader)"
                    : "Deep Cut: no GUI/Text Shader; the claw tinted over its picture instead");
                solidLogged = true;
            }
            return solid;
        }
        // How tall the mark is drawn. 0.9.153 sized the picture's whole rectangle (8 tall; mostly empty
        // around the mark); from 0.9.154 the mark's own shape (the picture's outline, where the game
        // trimmed it) is BladeWoundMarkHeight tall, or the rectangle BladeWoundHeight if it isn't trimmed.
        private static float MarkHeight => shapeTrimmed ? Mathf.Max(0.1f, BorrowedLightMod.GS.BladeWoundMarkHeight) : Mathf.Max(0.1f, BorrowedLightMod.GS.BladeWoundHeight);
        private static Bounds? shape;
        private static bool shapeTrimmed;

        /// <summary>The drawn part of the picture, from its outline's points (its whole rectangle when it has no trimmed outline).</summary>
        private static Bounds Shape(Sprite sprite)
        {
            if (shape.HasValue) return shape.Value;
            Vector2[] v = sprite.vertices;
            Bounds b = sprite.bounds;
            if (v != null && v.Length > 0)
            {
                Vector2 min = v[0], max = v[0];
                foreach (Vector2 p in v) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
                b = new Bounds((min + max) / 2f, max - min);
            }
            shapeTrimmed = b.size.y < sprite.bounds.size.y * 0.9f;
            shape = b;
            BorrowedLightMod.Instance.Log($"Deep Cut: the claw's drawn part is {b.size.x:0.00}x{b.size.y:0.00} of its {sprite.bounds.size.x:0.00}x{sprite.bounds.size.y:0.00} picture " +
                $"({v?.Length ?? 0} outline points{(shapeTrimmed ? "" : "; not trimmed, sized by the whole picture")}); drawn {MarkHeight:0.##} tall");
            return b;
        }

        /// <summary>
        /// One claw mark, pulsing: the deeper the wounds (0 to full), the larger (0.75x to 1.3x), the
        /// deeper red, the bolder, the quicker and wider the pulse, and the brighter the glow behind.
        /// </summary>
        private static void DrawClaw(Wound w, Sprite sprite, int steps)
        {
            if (w.Strokes.Count > 0)   // tallies drawn before the picture was found
            {
                foreach (SpriteRenderer r in w.Strokes) if (r != null) Destroy(r.gameObject);
                w.Strokes.Clear();
                w.Shown = -1;
            }
            if (w.Claw == null)
            {
                int layer = w.Body != null ? w.Body.sortingLayerID : 0;
                int order = (w.Body != null ? w.Body.sortingOrder : 0) + 50;
                w.Glow = Mark(w.Marks.transform, "Glow", sprite, layer, order);
                w.Claw = Mark(w.Marks.transform, "Claw", sprite, layer, order + 1);
            }
            bool shown = steps > 0;
            w.Claw.enabled = w.Glow.enabled = shown;
            if (!shown) return;
            float f = Mathf.Clamp01((float)steps / Mathf.Max(1, Max) * 0.85f + Mathf.Clamp01(w.Blood / 100f) * 0.15f);
            // A throb, not a sway (0.9.156: the old pulse was 0.4 to 1.4 a second and a few percent wide,
            // too faint to see in a fight): a sharp beat 1.5 to 4 times a second, the mark swelling up to
            // a third larger and flaring hot at each beat, the glow flaring with it.
            float pulse = Mathf.Max(0f, BorrowedLightMod.GS.BladeWoundPulse);
            float hz = Mathf.Lerp(1.5f, 4f, f);
            float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.time * hz * 2f * Mathf.PI + w.Phase), 3f) * pulse;
            float size = Mathf.Lerp(0.85f, 1.35f, f) * (1f + Mathf.Lerp(0.12f, 0.32f, f) * beat);
            // Sized and placed by the mark itself, not its picture's mostly empty rectangle: its bottom
            // just above the foe, its middle over the foe's.
            Bounds shape = Shape(sprite);
            float fit = MarkHeight / Mathf.Max(0.001f, shape.size.y);
            float k = fit * size;
            w.Claw.transform.localScale = Vector3.one * k;
            w.Claw.transform.localPosition = new Vector3(-shape.center.x * k, (shape.size.y / 2f - shape.center.y) * k, 0f);
            float g = k * Mathf.Lerp(1.25f, 1.6f, f) * (1f + 0.15f * beat);
            w.Glow.transform.localScale = Vector3.one * g;
            w.Glow.transform.localPosition = new Vector3(-shape.center.x * g, shape.size.y / 2f * k - shape.center.y * g, 0f);   // centred on the claw
            Color col = Color.Lerp(ClawLight, ClawDeep, f);
            col = Color.Lerp(col, ClawHot, Mathf.Clamp01(beat * Mathf.Lerp(0.35f, 0.8f, f)));
            col.a = 1f;
            w.Claw.color = col;
            Color glow = new Color(1f, Mathf.Lerp(0.1f, 0.3f, Mathf.Clamp01(beat)), 0.05f, Mathf.Clamp01(Mathf.Lerp(0.25f, 0.4f, f) + Mathf.Lerp(0.15f, 0.3f, f) * beat));
            w.Glow.color = glow;
        }

        private static SpriteRenderer Mark(Transform parent, string name, Sprite sprite, int layer, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingLayerID = layer;
            r.sortingOrder = order;
            Material m = Solid();
            if (m != null) r.sharedMaterial = m;
            return r;
        }

        /// <summary>
        /// The claw mark's picture, found among the loaded ones by name (kept once found, so it stays
        /// through rooms that don't load it). Not found: looked for again in the next room that has a
        /// wound; "tally" in the setting: none, for the tally scratches.
        /// </summary>
        private static Sprite ClawSprite()
        {
            if (claw != null) return claw;
            string named = BorrowedLightMod.GS.BladeWoundSprite;
            if (string.IsNullOrEmpty(named)) named = DefaultClaw;
            if (named == "tally") return null;
            string room = GameManager.instance != null ? GameManager.instance.sceneName : "";
            if (clawMissingIn == room) return null;
            claw = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(sp => sp.name == named);
            if (claw == null)
            {
                clawMissingIn = room;
                if (!clawLogged) BorrowedLightMod.Instance.LogWarn($"Deep Cut: {named} isn't loaded in {room}; tally scratches until it is");
                clawLogged = true;
            }
            else BorrowedLightMod.Instance.Log($"Deep Cut: wounds drawn as {named} (found in {room}): rect {claw.rect.width:0}x{claw.rect.height:0} px, " +
                $"{claw.pixelsPerUnit:0.#} px a unit, bounds {claw.bounds.size.x:0.00}x{claw.bounds.size.y:0.00}, pivot ({claw.pivot.x:0}, {claw.pivot.y:0})");
            return claw;
        }

        /// <summary>The strokes for this many points: tallies of five, the fifth across the four.</summary>
        private static void Build(Wound w, int steps)
        {
            foreach (SpriteRenderer r in w.Strokes) if (r != null) Destroy(r.gameObject);
            w.Strokes.Clear();
            if (steps <= 0) return;
            int sortLayer = w.Body != null ? w.Body.sortingLayerID : 0;
            int sortOrder = (w.Body != null ? w.Body.sortingOrder : 0) + 50;

            float width = 0f;
            var places = new List<(float x, float angle, float length)>();
            for (int i = 0; i < steps; i++)
            {
                int g = i / 5, k = i % 5;
                float gx = g * (4 * Spacing + GroupGap);
                if (k < 4)
                {
                    float tilt = (i * 37 % 11 - 5) * 1.6f;   // a little uneven, as if scratched
                    places.Add((gx + k * Spacing, tilt, StrokeH));
                    width = Mathf.Max(width, gx + k * Spacing);
                }
                else places.Add((gx + 1.5f * Spacing, -62f, StrokeH * 1.35f));   // the fifth, across
            }
            float half = width / 2f;
            foreach (var p in places)
            {
                w.Strokes.Add(Stroke(w.Marks.transform, p.x - half, p.angle, p.length * 1.0f + 0.06f, StrokeW + 0.05f, Edge, sortLayer, sortOrder));
                w.Strokes.Add(Stroke(w.Marks.transform, p.x - half, p.angle, p.length, StrokeW, Cut, sortLayer, sortOrder + 1));
            }
        }

        private static SpriteRenderer Stroke(Transform parent, float x, float angle, float length, float thickness, Color color, int layer, int order)
        {
            var go = new GameObject("Stroke");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, 0f, 0f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = StrokeSprite();
            Vector2 size = r.sprite.bounds.size;
            go.transform.localScale = new Vector3(thickness / Mathf.Max(0.001f, size.x), length / Mathf.Max(0.001f, size.y), 1f);
            r.color = color;
            r.sortingLayerID = layer;
            r.sortingOrder = order;
            return r;
        }

        /// <summary>The stroke's picture: the game's, if one is named in the settings; else a plain bar.</summary>
        private static Sprite StrokeSprite()
        {
            if (stroke != null) return stroke;
            string named = BorrowedLightMod.GS.BladeWoundSprite;
            if (!string.IsNullOrEmpty(named) && named != "tally" && named != DefaultClaw)
            {
                stroke = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(s => s.name == named);
                BorrowedLightMod.Instance.Log(stroke != null ? $"Deep Cut: scratches drawn with {named}" : $"Deep Cut: no picture named {named}; plain strokes");
            }
            if (stroke == null)
                stroke = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                    new Vector2(0.5f, 0.5f), Texture2D.whiteTexture.width);
            return stroke;
        }

        /// <summary>Once a session: the loaded pictures named like scratches, claws, tallies or marks.</summary>
        private static void Scout()
        {
            if (scouted || !BorrowedLightMod.GS.ScoutWoundSprites) return;
            scouted = true;
            string[] words = { "scratch", "claw", "tally", "mark", "crack", "cut", "slash", "strike", "scar" };
            var names = Resources.FindObjectsOfTypeAll<Sprite>()
                .Select(s => s.name).Where(n => words.Any(w => n.ToLowerInvariant().Contains(w)))
                .Distinct().OrderBy(n => n).Take(80).ToList();
            BorrowedLightMod.Instance.Log($"Deep Cut: pictures loaded that could be the scratches ({names.Count}; set BladeWoundSprite to one): {string.Join(", ", names.ToArray())}");
        }
    }
}
