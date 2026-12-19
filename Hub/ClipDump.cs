using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// Dev (0.9.254): draws chosen Knight clips frame by frame into PNG strips in the mod's own folder
    /// (Mods/BorrowedLight/clips/&lt;clip&gt;.png, one 160 px cell a frame, in order, the same spot so
    /// motion shows), so the Plancha's transitions can be pieced together from what the frames really
    /// look like. Draws only clips with no picture yet if <see cref="GlobalSettings.KnightClipDump"/>.
    /// </summary>
    internal static class ClipDump
    {
        private static bool done;

        private static readonly string[] Clips =
        {
            "Quake Antic", "Quake Fall", "Quake Land", "Collect Magical Fall", "Collect Magical Land", "Prostrate", "Prostrate Rise",
            "ToProne", "GetUpToIdle", "Wake Up Ground", "HardLand", "Super Hard Land", "Land", "Collect Magical 1", "Collect Magical 2",
            "Collect Magical 3", "Collect Magical 3b", "Collect Normal 1", "Collect Normal 2", "Collect Normal 3", "Collect StandToIdle",
            "Collect SD 1", "Collect SD 1 Back", "Collect SD 2", "Collect SD 3", "Collect SD 4", "Collect Heart Piece", "Collect Heart Piece End",
            "Collect Shadow", "Collect Acid", "Fall", "Airborne", "Double Jump", "Idle Wind", "Recoil", "Stun", "Dreamer Land", "Dreamer Lift",
            "DJ Get Land", "Dash Down", "Dash Down Land", "Spike Death Antic", "Hazard Respawn", "Wake", "Respawn Wake", "Wall Slide",
            "SD Air Brake", "Challenge Start", "Roar Lock", "Enter", "Surface In", "NA Charge", "DN Charge", "DG Set Charge", "Focus",
            // 0.9.255: more to look at for a held pose whose cloak moves
            "Idle", "Idle Hurt", "Lantern Idle", "Walljump", "SD Charge Ground", "SD Wall Charge", "SD Dash", "Shadow Dash", "Map Idle",
            "Look At King", "LookUp", "Sit Idle", "Surface Idle", "Focus Get", "Collect Magical 3b",
        };

        public static void Maybe(HeroController hero)
        {
            if (done || hero == null || !BorrowedLightMod.GS.KnightClipDump) return;
            done = true;
            string dir = Path.Combine(Path.GetDirectoryName(typeof(ClipDump).Assembly.Location) ?? ".", "clips");
            // 0.9.255: draws whichever of the clips have no picture yet (0.9.254 stopped at "Collect SD 4").
            tk2dSpriteAnimator anim0 = hero.GetComponent<tk2dSpriteAnimator>();
            // 0.9.256: a picture that came out blank (0.9.255's ran on past a room change, which took its
            // sprite away) is drawn again: well under 400 bytes a frame means nothing was drawn.
            bool Drawn(string n)
            {
                string f = Path.Combine(dir, FileName(n));
                if (!File.Exists(f)) return false;
                int frames = anim0 != null && anim0.Library != null ? anim0.Library.GetClipByName(n)?.frames?.Length ?? 1 : 1;
                return new FileInfo(f).Length >= 400L * frames;
            }
            string[] missing = Clips.Distinct().Where(n => !Drawn(n)).ToArray();
            if (missing.Length == 0) { BorrowedLightMod.Instance.Log($"Clip dump: every clip is already drawn in {dir}"); return; }
            tk2dSpriteAnimator anim = hero.GetComponent<tk2dSpriteAnimator>();
            if (anim == null || anim.Library == null) return;
            GameManager.instance.StartCoroutine(Run(anim.Library, dir, missing));
        }

        private static string FileName(string clip) => string.Join("_", clip.Split(Path.GetInvalidFileNameChars())) + ".png";

        private static IEnumerator Run(tk2dSpriteAnimation lib, string dir, string[] which)
        {
            Directory.CreateDirectory(dir);
            const int cell = 160;
            const int layer = 31;
            var rt = new RenderTexture(cell, cell, 16, RenderTextureFormat.ARGB32);
            var camGo = new GameObject("BorrowedLight Clip Dump Camera");
            Object.DontDestroyOnLoad(camGo);
            Camera cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = 2.4f;
            cam.cullingMask = 1 << layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.25f, 0.3f, 0.45f, 1f);   // a dim blue, so white and black both read
            cam.targetTexture = rt;
            Vector3 spot = new Vector3(-20000f, -20000f, 0f);
            camGo.transform.position = spot + new Vector3(0f, 0f, -10f);
            var spriteGo = new GameObject("BorrowedLight Clip Dump Sprite") { layer = layer };
            Object.DontDestroyOnLoad(spriteGo);
            spriteGo.transform.position = spot;
            tk2dSprite sprite = spriteGo.AddComponent<tk2dSprite>();
            var lines = new System.Collections.Generic.List<string>();
            int written = 0;
            foreach (string name in which)
            {
                tk2dSpriteAnimationClip clip = lib.GetClipByName(name);
                if (clip == null || clip.frames == null || clip.frames.Length == 0) { lines.Add($"{name}: not in the library"); continue; }
                int n = clip.frames.Length;
                var strip = new Texture2D(cell * n, cell, TextureFormat.RGBA32, false);
                int blank = 0;
                for (int i = 0; i < n; i++)
                {
                    // 0.9.255: a frame with no picture (0.9.254 stopped on one) is left blank.
                    try
                    {
                        tk2dSpriteAnimationFrame f = clip.frames[i];
                        if (f == null || f.spriteCollection == null) { blank++; continue; }
                        sprite.SetSprite(f.spriteCollection, f.spriteId);
                        cam.Render();
                        RenderTexture.active = rt;
                        strip.ReadPixels(new Rect(0, 0, cell, cell), i * cell, 0);
                    }
                    catch { blank++; }
                    finally { RenderTexture.active = null; }
                }
                strip.Apply();
                if (blank == n) { lines.Add($"{name}: nothing drawn, left for next time"); Object.Destroy(strip); yield return null; continue; }
                try
                {
                    File.WriteAllBytes(Path.Combine(dir, FileName(name)), strip.EncodeToPNG());
                    written++;
                }
                catch (System.Exception e) { lines.Add($"{name}: couldn't write ({e.Message})"); }
                Object.Destroy(strip);
                lines.Add($"{name}: {n} frames at {clip.fps:0} fps, {clip.wrapMode}{(clip.loopStart > 0 ? $" from {clip.loopStart}" : "")}{(blank > 0 ? $", {blank} blank" : "")}");
                yield return null;
            }
            Object.Destroy(spriteGo);
            Object.Destroy(camGo);
            rt.Release();
            try { File.AppendAllText(Path.Combine(dir, "index.txt"), string.Join("\n", lines.ToArray()) + "\n"); } catch { }
            BorrowedLightMod.Instance.Log($"Clip dump: {written} Knight clips drawn to {dir} ({string.Join("; ", lines.Where(l => l.Contains("not in") || l.Contains("couldn't")).ToArray())})");
        }
    }
}
