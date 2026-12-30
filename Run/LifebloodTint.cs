using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Blessings;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// 0.9.291 (the user's lifeblood exchange): the Shell's lifeblood masks on the HUD tinted by kind,
    /// left to right: from charms (<see cref="GlobalSettings.ShellTintFromCharms"/>), from the Bloodbank
    /// (<see cref="GlobalSettings.ShellTintFromBank"/>), then wild, not yet banked
    /// (<see cref="GlobalSettings.ShellTintWild"/>, breathing gently). Their colour is set back to white
    /// when the Shell isn't being played.
    ///
    /// 0.9.298 (user: wild masks sometimes in another shade): each mask goes by its own number, as the HUD gave
    /// it (<see cref="LifebloodBar.Masks"/>). It went by its place among whatever looked like lifeblood, and the
    /// HUD's spare "Joni Health" picture could take one of the places. New masks are coloured as they appear.
    ///
    /// 0.10.1 (user: some skins redraw the lifeblood mask, and the shades can't be told apart): a Custom Knight skin's
    /// HUD picture is put on the material the whole HUD shares. The HUD's sprite collection still holds the game's own
    /// picture, so these masks alone are handed that one, over the material's (<see cref="GlobalSettings.ShellMasksOverSkins"/>).
    /// The rest of the HUD keeps the skin.
    /// </summary>
    internal sealed class LifebloodTint : MonoBehaviour
    {
        private readonly List<KeyValuePair<int, Transform>> masks = new List<KeyValuePair<int, Transform>>();
        private readonly HashSet<tk2dBaseSprite> tinted = new HashSet<tk2dBaseSprite>();
        private float nextLook;
        private int seenBlue = -1, lookAgain;
        private bool logged;
        private static MaterialPropertyBlock block;
        private static readonly int MainTex = Shader.PropertyToID("_MainTex");
        private readonly HashSet<Renderer> plain = new HashSet<Renderer>();
        private bool loggedSkin;

        private static Color Hex(string hex, Color fallback) =>
            ColorUtility.TryParseHtmlString("#" + (hex ?? "").TrimStart('#'), out Color c) ? c : fallback;

        private void LateUpdate()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || !ShellLifeblood.IsShell) { Untint(); seenBlue = -1; return; }
            if (pd.healthBlue <= 0) { seenBlue = -1; return; }   // the last one breaks in the shade it had
            // Looked for again a few times a second, and at once (and for the next frames) when the count changes.
            if (pd.healthBlue != seenBlue) { seenBlue = pd.healthBlue; lookAgain = 3; }
            if (lookAgain > 0 || Time.unscaledTime >= nextLook)
            {
                if (lookAgain > 0) lookAgain--;
                nextLook = Time.unscaledTime + 0.25f;
                LifebloodBar.Masks(masks);
                tinted.RemoveWhere(s => s == null);
                plain.RemoveWhere(r => r == null);
                foreach (var m in masks) OwnPicture(m.Value);
                if (!logged && masks.Count > 0)
                {
                    logged = true;
                    BorrowedLightMod.Instance.Log($"Lifeblood tint: {masks.Count} mask(s) found for {pd.healthBlue} carried (charms {ShellLifeblood.CharmMasks(pd)}, wild {ShellLifeblood.WildHeld}): {string.Join(", ", masks.Select(m => $"{m.Value.name} {m.Key}").ToArray())}");
                }
            }
            if (masks.Count == 0) return;

            int charm = ShellLifeblood.CharmMasks(pd), firstWild = pd.healthBlue - ShellLifeblood.WildHeld + 1;
            Color cCharm = Hex(BorrowedLightMod.GS.ShellTintFromCharms, new Color(0.6f, 0.47f, 1f));
            Color cBank = Hex(BorrowedLightMod.GS.ShellTintFromBank, new Color(0.7f, 0.76f, 0.9f));
            Color cWild = Hex(BorrowedLightMod.GS.ShellTintWild, new Color(0.5f, 1f, 0.8f));
            // The wild ones breathe towards the game's own blue (0.9.296: no longer the bank's shade, which changed).
            cWild = Color.Lerp(Color.white, cWild, 1f - BorrowedLightMod.GS.ShellTintWildPulse * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f)));
            foreach (var m in masks)
            {
                if (m.Value == null || m.Key > pd.healthBlue) continue;   // one that's breaking keeps the shade it had
                tk2dBaseSprite sprite = m.Value.GetComponent<tk2dBaseSprite>();
                if (sprite == null) continue;
                SetColor(sprite, m.Key >= firstWild ? cWild : m.Key <= charm ? cCharm : cBank);
                tinted.Add(sprite);
            }
        }

        private static void SetColor(tk2dBaseSprite s, Color c)
        {
            c.a = s.color.a;
            if (s.color != c) s.color = c;
        }

        /// <summary>A mask, and the shimmer over it, in the game's own picture while a skin's is on the HUD.</summary>
        private void OwnPicture(Transform mask)
        {
            foreach (tk2dSprite s in mask.GetComponentsInChildren<tk2dSprite>(true))
            {
                Renderer r = s.GetComponent<Renderer>();
                tk2dSpriteDefinition def = s.GetCurrentSpriteDef();
                Texture[] own = s.Collection != null ? s.Collection.textures : null;
                if (r == null || def == null || def.material == null || own == null || def.materialId < 0 || def.materialId >= own.Length) continue;
                Texture game = own[def.materialId];
                bool skinned = BorrowedLightMod.GS.ShellMasksOverSkins && game != null && def.material.mainTexture != game;
                if (skinned == plain.Contains(r)) continue;
                if (!skinned) { r.SetPropertyBlock(null); plain.Remove(r); continue; }
                if (block == null) block = new MaterialPropertyBlock();
                block.Clear();
                block.SetTexture(MainTex, game);
                r.SetPropertyBlock(block);
                plain.Add(r);
                if (loggedSkin) continue;
                loggedSkin = true;
                BorrowedLightMod.Instance.Log("Lifeblood tint: a skin has its own HUD picture; the lifeblood masks keep the game's, so their shades can be told apart");
            }
        }

        private void Untint()
        {
            foreach (Renderer r in plain) if (r != null) r.SetPropertyBlock(null);
            plain.Clear();
            if (tinted.Count == 0) return;
            foreach (tk2dBaseSprite s in tinted) if (s != null) SetColor(s, Color.white);
            tinted.Clear();
            masks.Clear();
        }
    }
}
