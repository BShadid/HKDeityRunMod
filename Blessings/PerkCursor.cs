using System;
using System.Linq;
using HutongGames.PlayMaker;
using ItemChanger.Extensions;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>One step put into a machine of the game's: does something, and may name the event to leave by at once.</summary>
    internal sealed class FsmStep : FsmStateAction
    {
        private readonly Func<string> step;
        public FsmStep(Func<string> step) { this.step = step; }

        public override void OnEnter()
        {
            string leave = null;
            try { leave = step(); }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"A step in \"{State?.Name}\": {e.Message}"); }
            if (leave != null) { Fsm.Event(leave); return; }
            Finish();
        }

        /// <summary>Puts a step in front of a state's own, in a machine that is already running.</summary>
        public static bool First(PlayMakerFSM fsm, string state, Func<string> step)
        {
            FsmState at = fsm == null ? null : fsm.FsmStates.FirstOrDefault(s => s.Name == state);
            if (at == null) { BorrowedLightMod.Instance.LogWarn($"No state \"{state}\" in {(fsm == null ? "a missing machine" : fsm.FsmName)}"); return false; }
            var mine = new FsmStep(step);
            at.Actions = new FsmStateAction[] { mine }.Concat(at.Actions).ToArray();
            mine.Init(at);
            return true;
        }
    }

    /// <summary>
    /// The cursor on the Blessing page (0.11.32, user): each perk can be stood on, up and down between them, with the page's arrows
    /// to either side as on the game's own pages. Pressing a perk does nothing yet. The page opens on its first perk, or on the one
    /// a challenge has just unlocked.
    ///
    /// SFCore leaves the page only its two arrows. The perks are states added between them in the page's own machine, and the cursor
    /// is the page's own too: it goes round whatever object it's handed, by that object's box.
    /// </summary>
    internal sealed class PerkCursor : MonoBehaviour
    {
        private const string Perk = "BorrowedLight Perk";
        private GameObject[] rows;
        private Func<int> count, first;
        private Func<int, Rect> box;
        private PlayMakerFSM page, pointer, buttons;
        private Transform cursor;
        private SpriteRenderer glow;
        private bool wired, failed;
        private int at;
        private Rect shown;

        /// <param name="rows">An object at each perk's icon.</param>
        /// <param name="count">How many perks are listed now.</param>
        /// <param name="box">What the cursor goes round for a perk, seen from its object.</param>
        /// <param name="first">The perk to start on, asked each time the page opens.</param>
        public void Init(GameObject[] rows, Func<int> count, Func<int, Rect> box, Func<int> first)
        {
            this.rows = rows; this.count = count; this.box = box; this.first = first;
            foreach (GameObject row in rows) row.AddComponent<BoxCollider2D>().isTrigger = true;
        }

        private void Update()
        {
            if (!wired && !failed) Wire();
            if (!wired || page.ActiveStateName != Perk || at >= count()) return;
            // A perk's words can change under the cursor (one is unlocking): it goes round the new ones.
            Rect now = box(at);
            if (Mathf.Abs(now.width - shown.width) > 0.05f || Mathf.Abs(now.height - shown.height) > 0.05f) Point();
        }

        private void Wire()
        {
            try
            {
                PlayMakerFSM[] all = GetComponents<PlayMakerFSM>();
                // By what it does, not by its name: SFCore renames it ("Empty UI"; 0.11.32 looked for the game's "UI Inventory").
                page = all.FirstOrDefault(f => f.FsmStates.Any(s => s.Name == "L Arrow") && f.FsmStates.Any(s => s.Name == "R Arrow"));
                pointer = all.FirstOrDefault(f => f.FsmName == "Update Cursor");
                buttons = all.FirstOrDefault(f => f.FsmName == "Button Control");
                cursor = transform.Find("Cursor");
                glow = cursor != null ? cursor.Find("Back/Glow")?.GetComponent<SpriteRenderer>() : null;
                if (page != null && string.IsNullOrEmpty(page.ActiveStateName)) return;   // not started yet
                FsmState left = State("L Arrow"), right = State("R Arrow"), opening = State("Init Heart Piece");
                if (left == null || right == null || opening == null || pointer == null || cursor == null)
                {
                    failed = true;
                    BorrowedLightMod.Instance.LogWarn("Blessing page: its cursor can't be led to the perks" +
                        $" (left {left != null}, right {right != null}, opening {opening != null}, pointer {pointer != null}, cursor {cursor != null}; the page's machines: {string.Join(", ", all.Select(f => $"{f.FsmName} ({f.FsmStates.Length} states)").ToArray())})");
                    return;
                }

                FsmState perk = page.AddState(Perk), up = page.AddState(Perk + " Up"), down = page.AddState(Perk + " Down");
                FsmState fromLeft = page.AddState(Perk + " From L"), fromRight = page.AddState(Perk + " From R");
                perk.AddLastAction(new FsmStep(() => { Point(); return null; }));
                up.AddLastAction(new FsmStep(() => { at = Mathf.Max(0, at - 1); return null; }));
                down.AddLastAction(new FsmStep(() => { at = Mathf.Min(count() - 1, at + 1); return null; }));
                // With no perks (Go Alone) it's arrow to arrow, as it was.
                fromLeft.AddLastAction(new FsmStep(() => count() > 0 ? null : "CANCEL"));
                fromRight.AddLastAction(new FsmStep(() => count() > 0 ? null : "CANCEL"));
                perk.AddTransition("UI UP", up);
                perk.AddTransition("UI DOWN", down);
                perk.AddTransition("UI LEFT", left);
                perk.AddTransition("UI RIGHT", right);
                up.AddTransition("FINISHED", perk);
                down.AddTransition("FINISHED", perk);
                fromLeft.AddTransition("FINISHED", perk);
                fromLeft.AddTransition("CANCEL", right);
                fromRight.AddTransition("FINISHED", perk);
                fromRight.AddTransition("CANCEL", left);
                Lead(left, "UI RIGHT", fromLeft);
                Lead(right, "UI LEFT", fromRight);
                opening.AddLastAction(new FsmStep(() => { Open(); return null; }));
                Lead(opening, "FINISHED", fromRight);
                wired = true;
                BorrowedLightMod.Instance.Log($"Blessing page: the cursor can be led to the perks (the page's machine, \"{page.FsmName}\", is in \"{page.ActiveStateName}\")");
                if (page.ActiveStateName == "L Arrow") { Open(); page.SetState(fromRight.Name); }   // the page was quicker
            }
            catch (Exception e)
            {
                failed = true;
                BorrowedLightMod.Instance.LogError($"Blessing page: leading the cursor to the perks: {e}");
            }
        }

        private FsmState State(string name) => page == null ? null : page.FsmStates.FirstOrDefault(s => s.Name == name);

        private static void Lead(FsmState from, string by, FsmState to)
        {
            FsmTransition way = from.Transitions.FirstOrDefault(t => t.EventName == by);
            if (way != null) way.SetToState(to); else from.AddTransition(by, to);
        }

        /// <summary>The page opens: the cursor is put on its first perk, rather than sent there.</summary>
        private void Open()
        {
            if (count() <= 0) return;
            at = Mathf.Clamp(first(), 0, count() - 1);
            Vector3 p = rows[at].transform.position;
            cursor.position = new Vector3(p.x, p.y, p.z - 0.3f);
            BorrowedLightMod.Instance.Log($"Blessing page: the cursor starts on perk {at + 1} of {count()}");
        }

        private void Point()
        {
            at = Mathf.Clamp(at, 0, Mathf.Max(0, count() - 1));
            shown = box(at);
            BoxCollider2D round = rows[at].GetComponent<BoxCollider2D>();
            round.size = shown.size;
            round.offset = shown.center;
            if (glow != null) glow.sortingOrder = 0;   // the arrows lift it to 10
            FsmString item = buttons != null ? buttons.FsmVariables.FindFsmString("Current Item Name") : null;
            if (item != null) item.Value = "NONE";
            pointer.FsmVariables.FindFsmGameObject("Item").Value = rows[at];
            pointer.SendEvent("UPDATE CURSOR");
        }
    }
}
