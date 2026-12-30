using System;
using System.Linq;
using HutongGames.PlayMaker.Actions;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// 0.9.295 (user): the charm screen keeps the game's own four rows, except in an Excess run.
    ///
    /// The charm copies are SFCore charms, registered at startup for every save, and SFCore makes room for
    /// them by squeezing the screen to six smaller rows and letting the cursor go down to them. Outside an
    /// Excess run no copy can be owned, so that room is only empty space. The rows, their size and the
    /// cursor's limits are put back as the game has them, and squeezed again (SFCore's own sums) for an Excess run.
    /// Another mod's custom charms need the room: with any registered, SFCore's rows are left alone.
    /// </summary>
    internal static class CharmScreenRows
    {
        private const int GameCharms = 40, PerRow = 10;
        private const float BoardScale = 1.112f, Top = -8.37f;   // the game's empty places; SFCore squeezes towards the first row
        private static readonly float[] RowX = { -7.92f, -7.01f, -7.92f, -7.01f };
        private static readonly float[] RowY = { -8.34f, -9.79f, -11.26f, -12.72f };

        private static GameCameras of;
        private static Transform boards, charms;
        private static PlayMakerFSM ui;
        private static bool? squeezed;      // null: as SFCore left it, not looked at yet
        private static bool othersLogged;

        /// <summary>As the inventory opens.</summary>
        public static void Refresh()
        {
            GameCameras gc = GameCameras.instance;
            if (gc == null || gc.hudCamera == null) return;
            if (of != gc || boards == null || charms == null || ui == null)
            {
                Transform pane = gc.hudCamera.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "Charms" && t.parent != null && t.parent.name == "Inventory");
                if (pane == null) return;
                of = gc;
                boards = pane.Find("Backboards");
                charms = pane.Find("Collected Charms");
                ui = pane.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "UI Charms");
                squeezed = null;
                if (boards == null || charms == null || ui == null) return;
            }
            int total = CustomCharms();
            int copies = CharmCopies.Copyable.Length;
            if (total > copies)
            {
                if (!othersLogged) BorrowedLightMod.Instance.Log($"Charm screen: {total - copies} custom charm(s) of other mods; SFCore's rows left as they are");
                othersLogged = true;
                return;
            }
            bool want = BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && BlessingRules.Current?.Id == "Excess";
            // SFCore may lay the screen out again (on loading a save): what's there is read, not remembered.
            Transform second = boards.Find("BB 11");
            bool isSqueezed = second != null && Mathf.Abs(second.localPosition.y - RowY[1]) > 0.05f;
            if (squeezed == want && isSqueezed == want) return;
            Lay(want, Mathf.CeilToInt((GameCharms + Mathf.Max(total, copies)) / (float)PerRow));
            squeezed = want;
            BorrowedLightMod.Instance.Log($"Charm screen: {(want ? "room for the copies (an Excess run)" : "the game's own four rows")}");
        }

        private static void Lay(bool squeeze, int rows)
        {
            float k = squeeze ? 4f / rows : 1f;
            for (int id = 1; id <= GameCharms; id++)
            {
                int row = (id - 1) / PerRow, at = (id - 1) % PerRow;
                float y = id <= 2 ? Top : RowY[row];   // the game's first two sit a hair lower
                var pos = new Vector2(RowX[row] + 1.5f * at, (y - Top) * k + Top);
                Transform board = boards.Find($"BB {id}");
                Put(board, pos, squeeze ? Mathf.Sqrt(k) : BoardScale);
                // 0.9.297 (user: the charms stood in the wrong places): the places aren't in the charms' order (place 1
                // is Wayward Compass, charm 2; place 5 is Shaman Stone, charm 19). Each place names the charm that stands on it.
                GameObject charm = board != null ? board.GetComponent<InvCharmBackboard>()?.charmObject : null;
                if (charm != null) Put(charm.transform, pos, squeeze ? Mathf.Sqrt(k) : 1f);
            }
            IntCompare down = Action<IntCompare>("Down");
            if (down != null) down.integer2.Value = ((squeeze ? rows : 4) - 1) * PerRow;
            IntClamp clamp = Action<IntClamp>("Update Cursor");
            if (clamp != null) clamp.maxValue.Value = (squeeze ? rows : 4) * PerRow;
        }

        private static void Put(Transform t, Vector2 at, float scale)
        {
            if (t == null) return;
            t.localPosition = new Vector3(at.x, at.y, t.localPosition.z);
            t.localScale = new Vector3(scale, scale, t.localScale.z);
        }

        private static T Action<T>(string state) where T : class =>
            ui.FsmStates.FirstOrDefault(s => s.Name == state)?.Actions.OfType<T>().FirstOrDefault();

        /// <summary>How many custom charms SFCore holds, ours included; ours alone if it can't be read.</summary>
        private static int CustomCharms()
        {
            try
            {
                Type helper = typeof(SFCore.EasyCharm).Assembly.GetTypes().FirstOrDefault(t => t.Name == "CharmHelper");
                var list = helper?.GetProperties((System.Reflection.BindingFlags)60).FirstOrDefault(p => p.Name == "CustomSprites")?.GetValue(null, null)
                    ?? helper?.GetFields((System.Reflection.BindingFlags)60).FirstOrDefault(f => f.Name.Contains("CustomSprites"))?.GetValue(null);
                if (list is System.Collections.ICollection c) return c.Count;
            }
            catch (Exception) { }
            return CharmCopies.Copyable.Length;
        }
    }
}
