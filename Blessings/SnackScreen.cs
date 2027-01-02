using System;
using System.Linq;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using BorrowedLight.Run;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// What sets Midnight Snack's charm screen apart from a bench's (0.11.32, user): the other pages can't be turned to, and it says
    /// what a snack doesn't do. All of it only while <see cref="MidnightSnack.Open"/>; at a bench nothing here has a say.
    /// </summary>
    internal static class SnackScreen
    {
        private static PlayMakerFSM done;

        /// <summary>What a charm doesn't do until the next rest, in place of its trade value; null for most.</summary>
        public static string Caveat(int charm)
        {
            if (!MidnightSnack.Open) return null;
            switch (charm)
            {
                case 5: return "Snack: its cracks stay until you rest.";            // Baldur Shell: only a rest makes it whole
                case 8:                                                              // Lifeblood Heart
                case 9: return "Snack: no new lifeblood until you rest.";           // Lifeblood Core
                case 23: return "Snack: its masks start empty.";                    // Fragile and Unbreakable Heart
                case 27: return "Snack: no added health until you rest.";           // Joni's Blessing
                default: return null;
            }
        }

        private const string Words = "A snack, not a rest: changing charms here mends no masks, and lifeblood charms give nothing new until you next sit at a bench.";

        public static void Install()
        {
            try
            {
                PlayMakerFSM inventory = Hud.Inventory;
                Transform charms = inventory != null ? inventory.transform.Find("Charms") : null;
                PlayMakerFSM ui = charms != null ? charms.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "UI Charms") : null;
                if (ui == null) { BorrowedLightMod.Instance.LogWarn("Midnight Snack: no charm screen to keep to"); return; }
                if (done == ui) return;
                done = ui;
                // The shoulder buttons, and whatever else turns the page: back to the open screen, as the game does when it may not be left.
                bool kept = FsmStep.First(inventory, "Set R Increment", () => MidnightSnack.Open ? "CANCEL" : null)
                    & FsmStep.First(inventory, "Set L Increment", () => MidnightSnack.Open ? "CANCEL" : null);
                // Off the end of a row of charms is the arrow to the next page, unseen here: the cursor stays on the charm it's on.
                kept &= Edge(ui, "Left") & Edge(ui, "Right");
                FsmInt worn = ui.FsmVariables.FindFsmInt("Current Item Number");
                kept &= worn != null && FsmStep.First(ui, "Move Left", () => MidnightSnack.Open && worn.Value <= 1 ? "FINISHED" : null);
                if (charms.GetComponent<Note>() == null) charms.gameObject.AddComponent<Note>();
                BorrowedLightMod.Instance.Log($"Midnight Snack: the charm screen is kept to ({(kept ? "pages and edges" : "not all of it, see above")})");
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Midnight Snack: keeping to the charm screen: {e}"); }
        }

        /// <summary>The state names the ends of the rows itself, in the first thing it does.</summary>
        private static bool Edge(PlayMakerFSM ui, string state)
        {
            IntSwitch ends = ui.FsmStates.FirstOrDefault(s => s.Name == state)?.Actions.OfType<IntSwitch>().FirstOrDefault();
            if (ends == null) { BorrowedLightMod.Instance.LogWarn($"Midnight Snack: \"{state}\" names no ends of rows"); return false; }
            return FsmStep.First(ui, state, () => MidnightSnack.Open && ends.compareTo.Any(c => c.Value == ends.intVariable.Value) ? "FINISHED" : null);
        }

        /// <summary>The line under the charms, in the screen's own lettering.</summary>
        private sealed class Note : MonoBehaviour
        {
            private BlessingPane.GameText text;
            private float alpha;
            private bool tried;

            private void OnDisable() { alpha = 0f; if (text != null) text.Alpha = 0f; }

            private void Update()
            {
                bool show = MidnightSnack.Open && Hud.InventoryShowing();
                if (!show && alpha <= 0f) return;
                if (text == null) { if (tried) return; Build(); if (text == null) return; }
                alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 4f);
                text.Alpha = alpha;
            }

            private void Build()
            {
                tried = true;
                Transform own = transform.Find("Text Desc"), boards = transform.Find("Backboards"), first = boards != null ? boards.Find("BB 1") : null;
                if (own == null || first == null) { BorrowedLightMod.Instance.LogWarn("Midnight Snack: no place for the note on the charm screen"); return; }
                GameObject copy = Instantiate(own.gameObject, transform);
                copy.name = "BorrowedLight Snack Note";
                copy.SetActive(true);   // the screen may have its own words put away as it opens
                foreach (Renderer r in copy.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                text = new BlessingPane.GameText(copy);
                text.SetRichText(true);
                text.ScaleFont(0.72f);
                // Placed by the collection: from its first charm across, and under its last row (1920x1080).
                float px = BlessingPane.UnitsPerPixel(gameObject);
                Vector3 top = transform.InverseTransformPoint(first.position);
                float low = boards.Cast<Transform>().Where(b => b.gameObject.activeInHierarchy && b.name.StartsWith("BB ")).Min(b => transform.InverseTransformPoint(b.position).y);
                float y = Mathf.Max(low - 90f * px, top.y - 312f * px);
                text.LeftOn(new Vector3(top.x + 92f * px, y, own.localPosition.z), 800f * px);
                string line = $"<color=#c9b98a>{Words}</color>";
                text.Text = line;
                text.MiddleAt(y, line);
            }
        }
    }
}
