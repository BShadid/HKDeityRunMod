using System.Linq;
using HutongGames.PlayMaker;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// The Grimm Troupe's main tent is the Brood's alone. The Brood starts with Grimmchild, which
    /// brings the Troupe to town with Grimm ready for his first fight, so a Brood run can fight
    /// Troupe Master Grimm from the start. Any other deity that takes Grimmchild from an offer
    /// brings the Troupe too, but finds the tent shut.
    /// </summary>
    internal static class GrimmTent
    {
        private const string Tent = "Grimm_Main_Tent";
        private const string TownDoor = "room_grimm";

        /// <summary>
        /// 0.9.299 (user: it came back to the Knight already grown): from his fall until he snaps his fingers in
        /// the talk after, Grimmchild keeps the level it had. Not saved: a run picked up again has it grown.
        /// </summary>
        internal static bool AwaitingSnap { get; private set; }

        /// <summary>
        /// Troupe Master Grimm only comes out for his fight while Grimmchild is level 2 (his tent's
        /// "Initial Scene" checks it: 1 for the first ritual, 2 for the battle, anything else and he
        /// stays away). A run's Grimmchild can reach 3 before the fight (loop 2's guardian), and then
        /// he never appeared (0.9.118's log: "Absent" at level 3). Until he's beaten, the tent now
        /// reads a Grimmchild past 2 as 2 (0.9.119).
        /// </summary>
        public static void OnRoomEntered(string scene)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            AwaitingSnap = false;   // the tent left without his snap: grown by the next room
            if (ls == null || !ls.IsBorrowedLight) return;
            // A save from before 0.9.120 that beat him: the game's own mark (set at the end of his talk
            // after the fight, so on entering any room it means a fight already won).
            if (!ls.TroupeMasterBeaten && PlayerData.instance.GetBool(nameof(PlayerData.killedGrimm)))
            {
                ls.TroupeMasterBeaten = true;
                BorrowedLightMod.Instance.Log("Grimm's tent: Troupe Master Grimm was beaten (from the save's mark)");
            }
            if (scene != Tent) return;
            try
            {
                PlayMakerFSM initial = UnityEngine.Object.FindObjectsOfType<PlayMakerFSM>()
                    .FirstOrDefault(f => f.FsmName == "Initial Scene" && f.gameObject.name == "Grimm Scene");
                FsmState check = initial?.FsmStates.FirstOrDefault(s => s.Name == "Check");
                if (check == null) { BorrowedLightMod.Instance.LogWarn("Grimm's tent: no \"Initial Scene\" check found"); return; }
                if (check.Actions.OfType<ReadyForBattle>().Any()) return;
                var actions = check.Actions.ToList();
                int at = actions.FindIndex(a => a is HutongGames.PlayMaker.Actions.IntCompare);
                if (at < 0) at = actions.Count;
                var mine = new ReadyForBattle();
                actions.Insert(at, mine);
                check.Actions = actions.ToArray();
                mine.Init(check);
            }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Grimm's tent: {e.Message}"); }
            try
            {
                PlayMakerFSM convo = UnityEngine.Object.FindObjectsOfType<PlayMakerFSM>()
                    .FirstOrDefault(f => f.FsmName == "Conversation Control" && f.gameObject.name == "Defeated NPC");
                FsmState appear = convo?.FsmStates.FirstOrDefault(s => s.Name == "Appear");
                if (appear == null) { BorrowedLightMod.Instance.LogWarn("Grimm's tent: no \"Appear\" for after his fight"); return; }
                if (appear.Actions.OfType<TroupeMasterFallen>().Any()) return;
                var actions = appear.Actions.ToList();
                var mine = new TroupeMasterFallen();
                mine.SnapFound = WaitForSnap(convo);
                actions.Insert(0, mine);
                appear.Actions = actions.ToArray();
                mine.Init(appear);
            }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Grimm's tent: {e.Message}"); }
        }

        /// <summary>
        /// His fall (0.9.121): his fight's arena ("Grimm_Main_Tent_boss") loads on top of the tent, and
        /// when he's beaten the tent's "Defeated NPC" gets "GRIMM DEFEATED" and he appears on the
        /// stage to bow ("Appear"). That's the moment Grimmchild grows. (The game itself marks him
        /// killed only at the very end of his talk after, and 0.9.120 watched an arena the mod never
        /// hears of: boss scenes on top of a room are taken as the room.)
        /// </summary>
        private sealed class TroupeMasterFallen : FsmStateAction
        {
            public bool SnapFound;

            public override void OnEnter()
            {
                LocalSettings ls = BorrowedLightMod.LS;
                if (ls != null && ls.IsBorrowedLight && !ls.TroupeMasterBeaten)
                {
                    ls.TroupeMasterBeaten = true;
                    AwaitingSnap = SnapFound && PlayerData.instance.GetBool(nameof(PlayerData.equippedCharm_40));
                    BorrowedLightMod.Instance.Log($"Grimm's tent: Troupe Master Grimm has fallen{(AwaitingSnap ? "; Grimmchild grows when he snaps his fingers" : "")}");
                    if (!AwaitingSnap) Guardians.GuardianRewards.TroupeMasterFell();
                }
                Finish();
            }
        }

        /// <summary>
        /// His talk after the fight: "Hand Out", "Click" (the snap), "Flame Ring", then "Level Up To 3", where the
        /// game writes the level and tells Grimmchild. Ours goes just ahead of the writing.
        /// </summary>
        private static bool WaitForSnap(PlayMakerFSM convo)
        {
            FsmState grow = convo.FsmStates.FirstOrDefault(s => s.Name == "Level Up To 3");
            if (grow == null) { BorrowedLightMod.Instance.LogWarn("Grimm's tent: no \"Level Up To 3\" in his talk; Grimmchild grows as he falls"); return false; }
            var actions = grow.Actions.ToList();
            int at = actions.FindIndex(a => a is HutongGames.PlayMaker.Actions.SetPlayerDataInt set && set.intName.Value == nameof(PlayerData.grimmChildLevel));
            if (at < 0) { BorrowedLightMod.Instance.LogWarn("Grimm's tent: his talk sets no level; Grimmchild grows as he falls"); return false; }
            var mine = new Snapped();
            actions.Insert(at, mine);
            grow.Actions = actions.ToArray();
            mine.Init(grow);
            return true;
        }

        private sealed class Snapped : FsmStateAction
        {
            public override void OnEnter()
            {
                if (AwaitingSnap)
                {
                    AwaitingSnap = false;
                    try { Guardians.GuardianRewards.TroupeMasterSnapped(); }
                    catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Grimm's tent: {e.Message}"); }
                }
                Finish();
            }
        }

        private sealed class ReadyForBattle : FsmStateAction
        {
            public override void OnEnter()
            {
                FsmInt level = Fsm.Variables.GetFsmInt("Grimmchild Level");
                if (level != null && level.Value > 2 && !PlayerData.instance.GetBool(nameof(PlayerData.killedGrimm)) && !BorrowedLightMod.LS.TroupeMasterBeaten)
                {
                    BorrowedLightMod.Instance.Log($"Grimm's tent: Grimmchild is level {level.Value}; read as 2, so Troupe Master Grimm comes out for his fight");
                    level.Value = 2;
                }
                Finish();
            }
        }

        public static void Hook()
        {
            On.GameManager.BeginSceneTransition += (orig, self, info) =>
            {
                try { Redirect(self.sceneName, info); }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Grimm's tent check failed: {e.Message}"); }
                orig(self, info);
            };
        }

        private static void Redirect(string from, GameManager.SceneLoadInfo info)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !ls.IsBorrowedLight || info.SceneName != Tent || from != LoopChain.HubScene) return;
            if (ls.Deity == "Brood") return;
            BorrowedLightMod.Instance.Log($"Grimm's tent is the Brood's; turned away (deity: {ls.Deity})");
            info.SceneName = LoopChain.HubScene;
            info.EntryGateName = TownDoor;
            Challenges.ChallengeRun.SayWhenSettled("The tent flap is tied shut.<br>Whoever is inside is waiting for someone else.");
        }
    }
}
