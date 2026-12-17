namespace BorrowedLight.Safety
{
    /// <summary>
    /// Some rooms change scene without a door: lifts (the one above King's Station rides up to
    /// Resting Grounds), and other scripted moves. Rewiring only sees doors, so these led off the
    /// loop. During a loop, a scene change from a loop room to a room that isn't part of it is turned
    /// around: the room reloads and the Knight comes back in by the door they entered.
    ///
    /// Left alone: dying or respawning at a bench, Dream Gate and dream fights (Dream_ rooms),
    /// Godhome (GG_), the menus, and anything outside a loop. Off with GS.BlockOffPathTransitions
    /// (for teleporting with DebugMod or Benchwarp while testing).
    /// </summary>
    internal static class OffPathGuard
    {
        public static void Hook()
        {
            On.GameManager.BeginSceneTransition += (orig, self, info) =>
            {
                try { Redirect(self, info); }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Off-path check failed: {e.Message}"); }
                orig(self, info);
            };
        }

        private static void Redirect(GameManager gm, GameManager.SceneLoadInfo info)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !ls.IsBorrowedLight || !ls.LoopActive) return;

            string from = gm.sceneName;
            string to = info.SceneName;
            if (string.IsNullOrEmpty(to) || to == from) return;
            if (Rewiring.DoorWay(from, to, info.EntryGateName, out Gate door))
            {
                BorrowedLightMod.Instance.Log($"Doors: {from}'s door to {to}[{info.EntryGateName}] leads on in the loop, to {door}");
                info.SceneName = door.Scene;
                info.EntryGateName = door.Name;
                return;
            }
            if (!BorrowedLightMod.GS.BlockOffPathTransitions) return;
            if (!LoopChain.IsChainScene(from)) return;            // already somewhere else: not ours to judge
            if (LoopChain.IsChainScene(to) || to == LoopChain.HubScene) return;
            if (to.StartsWith("Dream_") || to.StartsWith("GG_") || to.StartsWith("Menu_") || to.StartsWith("Quit_") || to.StartsWith("Cinematic_")) return;
            HeroController hero = HeroController.SilentInstance;
            if (hero == null || hero.cState.dead || PlayerData.instance.GetInt(nameof(PlayerData.health)) <= 0) return;
            if (to == PlayerData.instance.GetString(nameof(PlayerData.respawnScene)) && hero.cState.hazardDeath) return;

            string gate = Rewiring.CurrentScene == from ? Rewiring.CurrentReturnGate : null;
            if (string.IsNullOrEmpty(gate))
            {
                BorrowedLightMod.Instance.LogWarn($"Off-path: {from} -> {to}[{info.EntryGateName}] isn't part of the loop, but there's no door to send the Knight back through");
                return;
            }
            BorrowedLightMod.Instance.Log($"Off-path: {from} -> {to}[{info.EntryGateName}] isn't part of the loop; back into {from}[{gate}]");
            info.SceneName = from;
            info.EntryGateName = gate;
        }
    }
}
