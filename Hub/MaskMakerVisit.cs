using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Generation;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// The Mask Maker on the way down (0.9.259). On a Shell
    /// run, a descent that starts with the Knight carrying PlanchaMasks (6) lifeblood masks opens a way
    /// to his own room, Room_Mask_Maker, off a free exit of a side branch's room (0.9.262, the user's
    /// tweak: a copy of him was too wide to stand anywhere else; 0.9.260 put the copy at a branch's end,
    /// where it sank into the floor). The way is worked out with the layout (LoopLayout.MaskMakerLink)
    /// and opened here (MaskMakerOpen); he keeps coming back in each such descent until the move is
    /// claimed. Talking to him (the real one, at home) is a gift: the Pale Plancha
    /// (<see cref="LocalSettings.PlanchaOwned"/>), with a big item card. His lines are placeholders
    /// (the user's ask) until they're written.
    /// </summary>
    internal static class MaskMakerVisit
    {
        public const string Id = "MaskMaker";
        public const string Room = "Room_Mask_Maker";
        public const string RoomDoor = "Room_Mask_Maker[right1]";
        public const string NpcName = "Maskmaker NPC";
        public static readonly Npc Figure = new Npc { Id = Id, Name = "the Mask Maker", Scene = Room, Paths = new[] { NpcName } };
        public static GameObject Template => ShellScouts.MaskMaker;

        /// <summary>When a loop starts: is the way to the Mask Maker's room open in it.</summary>
        public static void Schedule(int loop, LoopLayout layout, int runSeed)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            ls.MaskMakerByLoop.Remove(loop);
            layout.MaskMakerOpen = false;
            if (ls.PlanchaOwned || Blessings.BlessingRules.Current?.Id != "Shell") return;
            int carried = PlayerData.instance != null ? PlayerData.instance.healthBlue : 0;
            int need = Mathf.Max(1, BorrowedLightMod.GS.PlanchaMasks);
            if (carried < need && !BorrowedLightMod.GS.TestMaskMaker)
            {
                BorrowedLightMod.Instance.Log($"  The Mask Maker isn't met this descent ({carried} lifeblood carried at the drop, {need} wanted)");
                return;
            }
            if (layout.MaskMakerLink == null)
            {
                BorrowedLightMod.Instance.Log($"  The Mask Maker isn't met in loop {loop}: no room of it could lead to his (laid out before 0.9.262, or no free exit faced his door); he'll come in the next descent that qualifies");
                return;
            }
            layout.MaskMakerOpen = true;
            ls.MaskMakerByLoop[loop] = new RescueSpot { Id = Id, Scene = Room, Gate = "right1" };
            string from = layout.MaskMakerLink.Exit;
            string fromScene = from.Substring(0, from.IndexOf('['));
            bool offBranch = (layout.Branches ?? new List<Branch>()).Any(b => b.Links.Any(l => l.Entry.StartsWith(fromScene + "[")));
            BorrowedLightMod.Instance.Log($"  The Mask Maker waits in his own room, through {from} -> {layout.MaskMakerLink.Entry} " +
                $"({(offBranch ? "off a side branch" : "off the main path, a side branch of its own")}; {carried} lifeblood carried at the drop)");
        }

        public static void OnRoomEntered(string scene)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !ls.IsBorrowedLight || !ls.LoopActive || scene != Room) return;
            if (!ls.MaskMakerByLoop.ContainsKey(ls.LoopsCompleted + 1) || ls.PlanchaOwned) return;
            GameObject fig = UnityEngine.SceneManagement.SceneManager.GetSceneByName(scene).GetRootGameObjects().FirstOrDefault(g => g.name == NpcName);
            if (fig == null) { BorrowedLightMod.Instance.LogWarn("Mask Maker: his figure wasn't found in his own room"); return; }
            if (fig.GetComponent<TalkWatcher>() != null) return;
            MakeTalkable(fig, ls.MaskMakerByLoop[ls.LoopsCompleted + 1]);
            BorrowedLightMod.Instance.Log("Mask Maker: at home, ready to talk (his own figure)");
        }

        public static void MakeTalkable(GameObject fig, RescueSpot spot)
        {
            bool given = false;
            Talk.Make(fig, "Mask Maker", () =>
            {
                if (given || BorrowedLightMod.LS.PlanchaOwned)
                    return "[placeholder] Wear it well, little vessel. The crowd loves a heavy fall.";
                return "[placeholder] Ah... a heavy one. All that lifeblood hanging off you, and still you fly.<page>" +
                       "I make faces for those who've lost theirs. Yours, I think, wants a stage.<page>" +
                       "Here. A gift. Wear it, climb high, and fall like you mean it.";
            }, () =>
            {
                if (given || BorrowedLightMod.LS.PlanchaOwned) return;
                given = true;
                Give();
            }, once: false, replace: true);
        }

        /// <summary>The Pale Plancha, owned from now on, with the game's big item card telling how it's done.</summary>
        internal static void Give()
        {
            BorrowedLightMod.LS.PlanchaOwned = true;
            BorrowedLightMod.Instance.Log("Mask Maker: the Pale Plancha given");
            try
            {
                Sprite mask = Blessings.PlanchaHud.MaskSprite();
                var ui = new ItemChanger.UIDefs.BigUIDef
                {
                    name = new ItemChanger.BoxedString("Pale Plancha"),
                    shopDesc = new ItemChanger.BoxedString(""),
                    sprite = new Blessings.HeldSprite { Held = mask },
                    bigSprite = new Blessings.HeldSprite { Held = mask },
                    take = new ItemChanger.BoxedString("The Mask Maker gives"),
                    descOne = new ItemChanger.BoxedString("In the air, hold Super Dash and Down. Let go once charged to dive."),
                    descTwo = new ItemChanger.BoxedString($"Needs {BorrowedLightMod.GS.PlanchaMasks} lifeblood masks and spends {BorrowedLightMod.GS.PlanchaCost}. Land on a foe to stun it."),
                };
                foreach (System.Reflection.FieldInfo f in ui.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public))
                    if (f.FieldType == typeof(ItemChanger.IString) && f.GetValue(ui) == null) f.SetValue(ui, new ItemChanger.BoxedString(""));
                Safety.ControlRestore.Holding = true;
                System.Action pause = Safety.ControlRestore.NoPause();
                ui.SendMessage(ItemChanger.MessageType.Big, () => { Safety.ControlRestore.Holding = false; pause(); });
            }
            catch (System.Exception e)
            {
                Safety.ControlRestore.Holding = false;
                BorrowedLightMod.Instance.LogWarn($"Mask Maker: couldn't show the Plancha's card: {e.Message}");
            }
        }
    }
}
