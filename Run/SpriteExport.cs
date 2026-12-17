using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// Writes a tk2d animation library's frames out as PNG files (0.9.116), so the sprites can be
    /// looked at before they're used: Troupe Master Grimm's and Grimmchild's, for the nursery and
    /// the uppies. Into the mod's folder, Scouting/&lt;library&gt;/: one PNG per distinct frame
    /// (upright from 0.9.120; a frame stored turned in its atlas was written turned) and index.txt, each animation
    /// with its speed, how it repeats and its frames in order. Once per library per session.
    /// </summary>
    internal static class SpriteExport
    {
        private static readonly HashSet<string> done = new HashSet<string>();
        private static readonly Dictionary<Texture, Texture2D> readable = new Dictionary<Texture, Texture2D>();

        public static string Folder => Path.Combine(Path.GetDirectoryName(typeof(BorrowedLightMod).Assembly.Location) ?? ".", "Scouting");

        public static void Export(tk2dSpriteAnimation library, string why)
        {
            if (library == null || !done.Add(library.name)) return;
            try
            {
                string dir = Path.Combine(Folder, Safe(library.name));
                Directory.CreateDirectory(dir);
                var index = new List<string> { $"{library.name} ({why})", "" };
                var written = new HashSet<string>();
                foreach (tk2dSpriteAnimationClip clip in library.clips.Where(c => c != null && !string.IsNullOrEmpty(c.name)))
                {
                    var names = new List<string>();
                    foreach (tk2dSpriteAnimationFrame f in clip.frames ?? new tk2dSpriteAnimationFrame[0])
                    {
                        tk2dSpriteDefinition def = f?.spriteCollection?.spriteDefinitions != null && f.spriteId >= 0 && f.spriteId < f.spriteCollection.spriteDefinitions.Length
                            ? f.spriteCollection.spriteDefinitions[f.spriteId] : null;
                        if (def == null) { names.Add("?"); continue; }
                        string file = Safe(def.name) + ".png";
                        names.Add(file + (f.triggerEvent ? $" (event {f.eventInfo})" : ""));
                        if (written.Add(file)) Write(def, Path.Combine(dir, file));
                    }
                    index.Add($"{clip.name}: {clip.fps:0.#} fps, {clip.wrapMode}{(clip.wrapMode == tk2dSpriteAnimationClip.WrapMode.LoopSection ? $" from frame {clip.loopStart}" : "")}, {names.Count} frames");
                    for (int i = 0; i < names.Count; i++) index.Add($"  {i}: {names[i]}");
                }
                File.WriteAllLines(Path.Combine(dir, "index.txt"), index.ToArray());
                BorrowedLightMod.Instance.Log($"Sprites: {library.name}'s {written.Count} frames written to {dir} ({why})");
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Sprites: couldn't write out {library.name}: {e.Message}"); }
        }

        /// <summary>One frame: its rectangle cut from a readable copy of its atlas.</summary>
        private static void Write(tk2dSpriteDefinition def, string path)
        {
            Texture tex = def.material != null ? def.material.mainTexture : null;
            if (tex == null || def.uvs == null || def.uvs.Length == 0) return;
            Texture2D atlas = Readable(tex);
            float u0 = def.uvs.Min(v => v.x), u1 = def.uvs.Max(v => v.x), v0 = def.uvs.Min(v => v.y), v1 = def.uvs.Max(v => v.y);
            int x = Mathf.Clamp(Mathf.FloorToInt(u0 * atlas.width), 0, atlas.width - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(v0 * atlas.height), 0, atlas.height - 1);
            int w = Mathf.Clamp(Mathf.CeilToInt(u1 * atlas.width) - x, 1, atlas.width - x);
            int h = Mathf.Clamp(Mathf.CeilToInt(v1 * atlas.height) - y, 1, atlas.height - y);
            Color[] px = atlas.GetPixels(x, y, w, h);
            Texture2D frame;
            if (def.flipped != tk2dSpriteDefinition.FlipMode.None)
            {
                // Stored turned in the atlas (0.9.116 wrote them so, "_turned"): put upright, which
                // is a plain transpose with Unity's rows counted from the bottom (0.9.120).
                var upright = new Color[px.Length];
                for (int oy = 0; oy < w; oy++)
                    for (int ox = 0; ox < h; ox++)
                        upright[oy * h + ox] = px[ox * w + oy];
                frame = new Texture2D(h, w, TextureFormat.RGBA32, false);
                frame.SetPixels(upright);
            }
            else
            {
                frame = new Texture2D(w, h, TextureFormat.RGBA32, false);
                frame.SetPixels(px);
            }
            frame.Apply();
            File.WriteAllBytes(path, frame.EncodeToPNG());
            UnityEngine.Object.Destroy(frame);
        }

        /// <summary>The game's atlases can't be read directly: drawn once into a copy that can.</summary>
        private static Texture2D Readable(Texture tex)
        {
            if (readable.TryGetValue(tex, out Texture2D copy) && copy != null) return copy;
            RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture before = RenderTexture.active;
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
            copy.Apply();
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(rt);
            readable[tex] = copy;
            return copy;
        }

        /// <summary>Lets go of the atlas copies (they're big).</summary>
        public static void Forget()
        {
            foreach (Texture2D t in readable.Values) if (t != null) UnityEngine.Object.Destroy(t);
            readable.Clear();
        }

        private static string Safe(string name) => new string((name ?? "unnamed").Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray());
    }
}
