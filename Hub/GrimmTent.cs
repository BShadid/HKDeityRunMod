namespace DeityRun.Hub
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

        public static void Hook()
        {
            On.GameManager.BeginSceneTransition += (orig, self, info) =>
            {
                try { Redirect(self.sceneName, info); }
                catch (System.Exception e) { DeityRunMod.Instance.LogError($"Grimm's tent check failed: {e.Message}"); }
                orig(self, info);
            };
        }

        private static void Redirect(string from, GameManager.SceneLoadInfo info)
        {
            LocalSettings ls = DeityRunMod.LS;
            if (ls == null || !ls.IsDeityRun || info.SceneName != Tent || from != LoopChain.HubScene) return;
            if (ls.Deity == "Brood") return;
            DeityRunMod.Instance.Log($"Grimm's tent is the Brood's; turned away (deity: {ls.Deity})");
            info.SceneName = LoopChain.HubScene;
            info.EntryGateName = TownDoor;
            Challenges.ChallengeRun.SayWhenSettled("The tent flap is tied shut.<br>Whoever is inside is waiting for someone else.");
        }
    }
}
