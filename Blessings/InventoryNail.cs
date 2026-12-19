using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The nail on the inventory's Inventory page takes the same colour as the slashes (0.9.200):
    /// copper while Copper Nail is in force (whatever a skin does to the slashes), the Blade's pale
    /// gold as Untouched feats build, all gold at the Iai; otherwise the game's own white.
    ///
    /// The nail is found under the page ("Inv") once: an object named "Nail", else one with "nail"
    /// in its name drawing a picture with "nail" in its name. Every candidate is logged once
    /// (`Inventory nail: …`) in case the guess is wrong. Only the colour's red, green and blue are
    /// set, every frame while the page shows, so the inventory's own fading (its alpha) is kept.
    /// </summary>
    internal sealed class InventoryNail : MonoBehaviour
    {
        private Transform page;
        private SpriteRenderer sprite;
        private tk2dSprite tk;
        private bool searched, tinted;
        private float nextLook;

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Inventory Nail");
            DontDestroyOnLoad(go);
            go.AddComponent<InventoryNail>();
        }

        private static Color Wanted()
        {
            if (Run.CopperNail.InForce) return Run.CopperNail.Copper;
            return BladeFeats.NailColour;
        }

        private void LateUpdate()
        {
            if (page == null)
            {
                if (Time.unscaledTime < nextLook) return;
                nextLook = Time.unscaledTime + 2f;
                Find();
                if (page == null) return;
            }
            if (!page.gameObject.activeInHierarchy || (sprite == null && tk == null)) return;

            Color want = Wanted();
            bool white = want.r > 0.99f && want.g > 0.99f && want.b > 0.99f;
            if (white && !tinted) return;   // the game's own colour, never touched
            tinted = !white;
            if (sprite != null)
            {
                Color now = sprite.color;
                if (now.r != want.r || now.g != want.g || now.b != want.b) sprite.color = new Color(want.r, want.g, want.b, now.a);
            }
            else
            {
                Color now = tk.color;
                if (now.r != want.r || now.g != want.g || now.b != want.b) tk.color = new Color(want.r, want.g, want.b, now.a);
            }
        }

        private void Find()
        {
            if (GameCameras.instance == null) return;
            PlayMakerFSM control = GameCameras.instance.GetComponentsInChildren<PlayMakerFSM>(true).FirstOrDefault(f => f.FsmName == "Inventory Control");
            if (control == null) return;
            Transform inv = control.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Inv");
            if (inv == null) return;
            page = inv;
            sprite = null;
            tk = null;
            tinted = false;

            var candidates = inv.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.IndexOf("nail", StringComparison.OrdinalIgnoreCase) >= 0
                         && (t.GetComponent<SpriteRenderer>() != null || t.GetComponent<tk2dSprite>() != null)).ToList();
            string PictureOf(Transform t)
            {
                SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
                if (sr != null) return sr.sprite != null ? sr.sprite.name : "";
                tk2dSprite k = t.GetComponent<tk2dSprite>();
                return k != null && k.CurrentSprite != null ? k.CurrentSprite.name : "";
            }
            Transform chosen = candidates.FirstOrDefault(t => t.name == "Nail")
                ?? candidates.FirstOrDefault(t => PictureOf(t).IndexOf("nail", StringComparison.OrdinalIgnoreCase) >= 0
                                                && t.name.IndexOf("art", StringComparison.OrdinalIgnoreCase) < 0);
            if (chosen != null)
            {
                sprite = chosen.GetComponent<SpriteRenderer>();
                if (sprite == null) tk = chosen.GetComponent<tk2dSprite>();
            }
            if (!searched)
            {
                searched = true;
                BorrowedLightMod.Instance.Scout("Inventory nail: candidates " + (candidates.Count == 0 ? "none" :
                    string.Join(", ", candidates.Select(t => $"{Path(t, inv)} ({(t.GetComponent<SpriteRenderer>() != null ? "sprite" : "tk2d")} \"{PictureOf(t)}\")"))) +
                    $"; tinting {(chosen != null ? Path(chosen, inv) : "nothing")}");
            }
        }

        private static string Path(Transform t, Transform root) =>
            t == root || t.parent == null ? t.name : Path(t.parent, root) + "/" + t.name;
    }
}
