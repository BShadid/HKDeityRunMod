using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Blessings;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// Copper Nail (0.9.197), the Sage's own tithe: the nail is recast in copper. It swings
    /// <see cref="GlobalSettings.CopperNailSlow"/> (20%) slower, the hit's damage untouched, so the
    /// Sage leans on spells rather than the nail. It calls no lightning of its own: Stormblade's
    /// lightning arts stay the only lightning, and the copper is why the nail carries it.
    ///
    /// The swing is slowed the way the Blade's parries speed it up (BladeFavors): the Knight's
    /// attack cooldown and duration, Quick Slash's too, are lengthened, and the swing's own
    /// animations (the Knight's and the slash effects') play slower by the same share, so a swing
    /// isn't cut short or started over. The nail arts, driven by their own machine, are untouched.
    ///
    /// The slash effects (the four swings and the three arts) are tinted copper
    /// (<see cref="GlobalSettings.CopperNailColor"/>) while the tithe is on; a slash already
    /// coloured by something else (Fury of the Fallen, say) is left as it is. The tint is laid over
    /// the slash's own picture, so over a Custom Knight skin whose slashes are drawn in colours of
    /// their own it recoloured them whole (0.9.198, a light pastel skin): from 0.9.199 such slashes
    /// are found by their colours (SkinColoured) and left as the skin draws them. With <see cref="GlobalSettings.CopperNailOverSkins"/>
    /// (off by default; on the mod's options page) the copper wins: the slashes are drawn from a
    /// colourless copy of their texture (each pixel's brightest channel, its alpha kept), made once
    /// a texture and kept for the session, so only the tint's copper shows.
    ///
    /// In force wherever the tithe is: all run when chosen (Dirtmouth too: it's the nail), or the
    /// rest of the descent during its trial. Everything is put back when it isn't.
    /// </summary>
    internal static class CopperNail
    {
        private static HeroController timedHero;
        private static float baseCooldown, baseCooldownQuick, baseDuration, baseDurationQuick;
        private static bool applied;
        private static float appliedSlow;

        private static HeroController tintedHero;
        private static readonly List<tk2dSprite> slashes = new List<tk2dSprite>();
        private static bool loggedTint;

        public static bool InForce => Tithes.IsOn(Tithes.CopperNail);

        /// <summary>How much longer each swing takes: 0.2 is 20% slower.</summary>
        public static float Slow => Mathf.Clamp(BorrowedLightMod.GS.CopperNailSlow, 0f, 2f);

        /// <summary>The Blessing page's line (0.9.202), while the tithe is in force.</summary>
        public static string Summary() =>
            InForce ? $"Copper Nail: the nail swings {Slow * 100:0}% slower, its hits as hard" : null;

        public static void Hook()
        {
            Modding.ModHooks.HeroUpdateHook += OnHeroUpdate;
            var go = new GameObject("BorrowedLight Copper Nail");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Look>();
        }

        /// <summary>The copper look, set after the frame's animations have changed the slashes' pictures.</summary>
        private sealed class Look : MonoBehaviour
        {
            private void LateUpdate()
            {
                HeroController hero = HeroController.instance;
                if (hero == null) return;
                bool on = InForce;
                bool over = on && BorrowedLightMod.GS.CopperNailOverSkins;
                Tint(hero, on, over);
                OverSkins(over);
            }
        }

        private static void OnHeroUpdate()
        {
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            bool on = InForce;
            if (on || applied) Timings(hero, on);
        }

        // ---- The slower swing ----

        private static void Timings(HeroController hero, bool on)
        {
            if (timedHero != hero)
            {
                // A new Knight starts at the game's own timings, but the swing animations are shared
                // by every Knight: if the last one was slowed, set them back first.
                if (applied) BladeFavors.ScaleSlashAnimations(hero, 1f);
                timedHero = hero;
                baseCooldown = hero.ATTACK_COOLDOWN_TIME;
                baseCooldownQuick = hero.ATTACK_COOLDOWN_TIME_CH;
                baseDuration = hero.ATTACK_DURATION;
                baseDurationQuick = hero.ATTACK_DURATION_CH;
                applied = false;
                appliedSlow = 0f;
            }

            float slow = on ? Slow : 0f;
            if (applied == on && Mathf.Approximately(slow, appliedSlow)) return;
            applied = on;
            appliedSlow = slow;

            float k = 1f + slow;
            hero.ATTACK_COOLDOWN_TIME = baseCooldown * k;
            hero.ATTACK_COOLDOWN_TIME_CH = baseCooldownQuick * k;
            hero.ATTACK_DURATION = baseDuration * k;
            hero.ATTACK_DURATION_CH = baseDurationQuick * k;
            BladeFavors.ScaleSlashAnimations(hero, 1f / k);

            BorrowedLightMod.Instance.Log(on
                ? $"Copper Nail: the nail swings {slow * 100:0}% slower (cooldown {baseCooldown:0.###} -> {hero.ATTACK_COOLDOWN_TIME:0.###}, with Quick Slash {baseCooldownQuick:0.###} -> {hero.ATTACK_COOLDOWN_TIME_CH:0.###}; swing {baseDuration:0.###} -> {hero.ATTACK_DURATION:0.###})"
                : "Copper Nail: off; the nail swings at its own speed again");
        }

        // ---- The copper slashes ----

        private static Color copper = Color.clear;

        internal static Color Copper
        {
            get
            {
                if (copper.a > 0f) return copper;
                if (!ColorUtility.TryParseHtmlString("#" + (BorrowedLightMod.GS.CopperNailColor ?? "").TrimStart('#'), out copper))
                    copper = new Color(0.96f, 0.6f, 0.37f, 1f);
                copper.a = 1f;
                return copper;
            }
        }

        private static bool Near(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.02f && Mathf.Abs(a.g - b.g) < 0.02f && Mathf.Abs(a.b - b.b) < 0.02f;

        private static void Tint(HeroController hero, bool on, bool overSkins)
        {
            if (tintedHero != hero) FindSlashes(hero);
            Color c = Copper;
            foreach (tk2dSprite s in slashes)
            {
                if (s == null) continue;
                Color now = s.color;
                // A slash a skin draws in colours of its own keeps them, unless the copper is to win
                // over skins (0.9.199: the tint laid over a light, colourful skin recoloured it whole).
                bool copper = on && (overSkins || !SkinColoured(s));
                if (copper)
                {
                    // Only a plain white slash: one coloured by something else keeps its colour.
                    if (Near(now, Color.white)) s.color = new Color(c.r, c.g, c.b, now.a);
                }
                else if (Near(now, c)) s.color = new Color(1f, 1f, 1f, now.a);
            }
            if (on && !loggedTint)
            {
                loggedTint = true;
                BorrowedLightMod.Instance.Log($"Copper Nail: {slashes.Count} slash picture(s) tinted copper (#{ColorUtility.ToHtmlStringRGB(c)}): " +
                    string.Join(", ", slashes.Where(s => s != null).Select(s => s.gameObject.name).Distinct()));
            }
        }

        // ---- A skin's own colours (0.9.199) ----

        private static readonly Dictionary<Texture, bool> coloured = new Dictionary<Texture, bool>();

        /// <summary>
        /// Does this slash's texture draw slashes in colours of their own (a Custom Knight skin's)?
        /// The game's own slashes are white and grey. Measured once a texture, over the pictures the
        /// slash's animations use from it: coloured if more than <see cref="GlobalSettings.CopperSkinColouredPart"/>
        /// of their visible pixels are clearly coloured.
        /// </summary>
        private static bool SkinColoured(tk2dSprite s)
        {
            MeshRenderer r = s.GetComponent<MeshRenderer>();
            Material m = r != null ? r.sharedMaterial : null;
            if (m != null && plain.ContainsValue(m) && swapped.TryGetValue(r, out Material own)) m = own;   // drawn from our copy: judge the original
            Texture tex = m != null ? m.mainTexture : null;
            if (tex == null) return false;
            if (coloured.TryGetValue(tex, out bool known)) return known;
            bool result = false;
            try { result = Measure(tex); }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Copper Nail: couldn't look at \"{tex.name}\"'s colours ({e.Message}); taken as the game's own"); }
            coloured[tex] = result;
            return result;
        }

        private static System.Reflection.FieldInfo animNameField;

        /// <summary>
        /// 0.9.201: only the slash effects' own pictures are looked at: the clips the four swings'
        /// NailSlash plays (its animName, and any variant of it). 0.9.200 took every clip with
        /// "Slash" in its name from the Knight's whole library, the Knight's own swinging body
        /// among them, whose blue-grey cloak read as 15% coloured on the game's own skin. A pixel
        /// now counts as coloured only if bright and clearly so (its channels apart by more than a
        /// quarter of the brightest); the game's slashes are white with a faint blue.
        /// </summary>
        private static bool Measure(Texture tex)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            if (animNameField == null)
                animNameField = typeof(NailSlash).GetField("animName", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var rects = new List<RectInt>();
            var seen = new HashSet<int>();
            var clipNames = new HashSet<string>();
            foreach (tk2dSprite s in slashes)
            {
                if (s == null) continue;
                NailSlash slash = s.GetComponent<NailSlash>();
                tk2dSpriteAnimator a = s.GetComponent<tk2dSpriteAnimator>();
                string anim = slash != null ? animNameField?.GetValue(slash) as string : null;
                if (string.IsNullOrEmpty(anim) || a == null || a.Library == null || a.Library.clips == null) continue;
                foreach (tk2dSpriteAnimationClip clip in a.Library.clips)
                {
                    if (clip == null || clip.frames == null || clip.name == null || !clip.name.StartsWith(anim)) continue;
                    clipNames.Add(clip.name);
                    foreach (tk2dSpriteAnimationFrame f in clip.frames)
                    {
                        var defsOf = f.spriteCollection != null ? f.spriteCollection.spriteDefinitions : null;
                        if (defsOf == null || f.spriteId < 0 || f.spriteId >= defsOf.Length) continue;
                        tk2dSpriteDefinition d = defsOf[f.spriteId];
                        if (d == null || d.uvs == null || d.uvs.Length == 0 || d.material == null || d.material.mainTexture != tex) continue;
                        if (!seen.Add(d.GetHashCode())) continue;
                        float u0 = d.uvs.Min(v => v.x), u1 = d.uvs.Max(v => v.x), v0 = d.uvs.Min(v => v.y), v1 = d.uvs.Max(v => v.y);
                        int x0 = Mathf.Clamp(Mathf.FloorToInt(u0 * tex.width), 0, tex.width - 1), x1 = Mathf.Clamp(Mathf.CeilToInt(u1 * tex.width), x0 + 1, tex.width);
                        int y0 = Mathf.Clamp(Mathf.FloorToInt(v0 * tex.height), 0, tex.height - 1), y1 = Mathf.Clamp(Mathf.CeilToInt(v1 * tex.height), y0 + 1, tex.height);
                        rects.Add(new RectInt(x0, y0, x1 - x0, y1 - y0));
                    }
                }
            }
            if (rects.Count == 0)
            {
                BorrowedLightMod.Instance.Log($"Copper Nail: no slash effect pictures found in \"{tex.name}\"; taken as the game's own");
                return false;
            }

            // Only those parts are read back, each on its own (the whole atlas took 0.8 s).
            long visible = 0, vivid = 0;
            RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture before = RenderTexture.active;
            try
            {
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                foreach (RectInt rc in rects)
                {
                    var part = new Texture2D(rc.width, rc.height, TextureFormat.RGBA32, false);
                    part.ReadPixels(new Rect(rc.x, rc.y, rc.width, rc.height), 0, 0);
                    Color32[] px = part.GetPixels32();
                    Object.Destroy(part);
                    int step = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(px.Length / 4000f)));   // about 4000 samples a picture at most
                    for (int y = 0; y < rc.height; y += step)
                        for (int x = 0; x < rc.width; x += step)
                        {
                            Color32 c = px[y * rc.width + x];
                            if (c.a < 80) continue;
                            visible++;
                            int max = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                            if (max > 100 && (max - min) > max * 0.25f) vivid++;
                        }
                }
            }
            finally
            {
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(rt);
            }
            float share = visible > 0 ? vivid / (float)visible : 0f;
            bool result = share > BorrowedLightMod.GS.CopperSkinColouredPart;
            BorrowedLightMod.Instance.Log($"Copper Nail: the slashes in \"{tex.name}\" ({rects.Count} picture(s) of {string.Join(", ", clipNames.OrderBy(n => n))}) are {share * 100:0}% coloured: " +
                (result ? "a skin's own colours, left as they are (\"Copper Nail over skins\" makes them copper)" : "the game's own white, tinted copper") + $" ({clock.ElapsedMilliseconds} ms)");
            return result;
        }

        // ---- Over a skin's own colours (CopperNailOverSkins) ----

        private static readonly Dictionary<Texture, Material> plain = new Dictionary<Texture, Material>();   // a texture -> a material drawing its colourless copy
        private static readonly Dictionary<MeshRenderer, Material> swapped = new Dictionary<MeshRenderer, Material>();   // a slash -> the material it had

        private static void OverSkins(bool on)
        {
            if (!on)
            {
                if (swapped.Count == 0) return;
                foreach (var kv in swapped)
                    if (kv.Key != null && plain.ContainsValue(kv.Key.sharedMaterial)) kv.Key.sharedMaterial = kv.Value;
                swapped.Clear();
                BorrowedLightMod.Instance.Log("Copper Nail: the slashes are drawn from their own textures again");
                return;
            }
            foreach (tk2dSprite s in slashes)
            {
                if (s == null) continue;
                MeshRenderer r = s.GetComponent<MeshRenderer>();
                if (r == null) continue;
                Material now = r.sharedMaterial;
                if (now == null) continue;
                if (plain.ContainsValue(now))
                {
                    // Ours. If the material it stands in for now draws another texture (a skin
                    // chosen mid-session), make the copy again from that one.
                    if (swapped.TryGetValue(r, out Material own) && own != null && own.mainTexture != null
                        && (!plain.TryGetValue(own.mainTexture, out Material mine) || mine != now))
                        r.sharedMaterial = Plain(own);
                    continue;
                }
                Material copy = Plain(now);
                if (copy == null) continue;
                swapped[r] = now;
                r.sharedMaterial = copy;
            }
        }

        /// <summary>A copy of the material drawing a colourless copy of its texture (made once a texture).</summary>
        private static Material Plain(Material from)
        {
            Texture tex = from.mainTexture;
            if (tex == null) return null;
            if (plain.TryGetValue(tex, out Material made)) return made;
            Material m = null;
            try
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                Texture2D grey = Colourless(tex);
                m = new Material(from) { name = from.name + " (copper)", mainTexture = grey };
                BorrowedLightMod.Instance.Log($"Copper Nail: a colourless copy of \"{tex.name}\" ({tex.width}x{tex.height}) made for the slashes in {clock.ElapsedMilliseconds} ms, so the copper shows over a skin's colours");
            }
            catch (System.Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"Copper Nail: couldn't copy \"{tex.name}\" for the slashes ({e.Message}); the tint stays laid over it");
            }
            plain[tex] = m;
            return m;
        }

        /// <summary>The texture read back through a render texture (it needn't be readable), each pixel turned to its brightest channel.</summary>
        private static Texture2D Colourless(Texture src)
        {
            Texture2D copy = ReadBack(src);
            Color32[] px = copy.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                Color32 c = px[i];
                byte v = c.r > c.g ? (c.r > c.b ? c.r : c.b) : (c.g > c.b ? c.g : c.b);
                px[i] = new Color32(v, v, v, c.a);
            }
            copy.SetPixels32(px);
            copy.filterMode = src.filterMode;
            copy.wrapMode = src.wrapMode;
            copy.name = src.name + " (colourless)";
            copy.Apply(false, true);
            return copy;
        }

        /// <summary>A readable copy of a texture, read back through a render texture (it needn't be readable itself).</summary>
        private static Texture2D ReadBack(Texture src)
        {
            RenderTexture rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture before = RenderTexture.active;
            Texture2D copy;
            try
            {
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                copy = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            }
            finally
            {
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(rt);
            }
            return copy;
        }

        private static void FindSlashes(HeroController hero)
        {
            tintedHero = hero;
            slashes.Clear();
            swapped.Clear();   // a new Knight's slashes start on their own materials
            Transform attacks = hero.transform.Find("Attacks");
            if (attacks == null) return;
            foreach (Transform t in attacks)
                if (t.name.Contains("Slash"))
                    slashes.AddRange(t.GetComponentsInChildren<tk2dSprite>(true));
            if (InForce || BorrowedLightMod.GS.DevMode)
                BorrowedLightMod.Instance.Scout("Copper Nail: the slash pictures and their colours: " + (slashes.Count == 0 ? "none found under Attacks" :
                    string.Join(", ", slashes.Select(s => $"{s.gameObject.name} #{ColorUtility.ToHtmlStringRGBA(s.color)}"))));
        }
    }
}
