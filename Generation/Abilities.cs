using System.Collections.Generic;
using ItemChanger;
using ItemChanger.Modules;

namespace BorrowedLight.Generation
{
    /// <summary>Translates what the Knight has into the Randomizer's logic terms.</summary>
    public static class Abilities
    {
        /// <summary>What every Knight can do from the start.</summary>
        private static readonly string[] Innate =
        {
            "LEFTSLASH", "RIGHTSLASH", "UPSLASH", "DOWNSLASH", "FOCUS", "SWIM", "ROOMRANDO",
            // Lifts need an Elevator Pass, as in a randomizer run with the pass randomized, and a
            // Borrowed Light never gives one: the logic then counts no lift as a way through a room.
            "RANDOMELEVATORS",
        };

        public static Dictionary<string, int> Current()
        {
            var items = new Dictionary<string, int>();
            foreach (string t in Innate) items[t] = 1;

            PlayerData pd = PlayerData.instance;

            // Dash counts 2 with Shade Cloak: the logic checks LEFTDASH>1 for shadow dashes.
            int dash = pd.GetBool("hasDash") ? (pd.GetBool("hasShadowDash") ? 2 : 1) : 0;
            items["LEFTDASH"] = dash;
            items["RIGHTDASH"] = dash;

            // Split Claw: each half is tracked by ItemChanger's SplitClaw module. Full Mantis Claw gives both.
            bool fullClaw = pd.GetBool("hasWalljump");
            SplitClaw split = null;
            try { split = ItemChangerMod.Modules.Get<SplitClaw>(); }
            catch { /* no ItemChanger profile on this save */ }
            items["LEFTCLAW"] = fullClaw || (split != null && split.hasWalljumpLeft) ? 1 : 0;
            items["RIGHTCLAW"] = fullClaw || (split != null && split.hasWalljumpRight) ? 1 : 0;

            int superdash = pd.GetBool("hasSuperDash") ? 1 : 0;
            items["LEFTSUPERDASH"] = superdash;
            items["RIGHTSUPERDASH"] = superdash;

            items["WINGS"] = pd.GetBool("hasDoubleJump") ? 1 : 0;
            items["ACID"] = pd.GetBool("hasAcidArmour") ? 1 : 0;
            items["LANTERN"] = pd.GetBool("hasLantern") ? 1 : 0;
            items["DREAMNAIL"] = pd.GetBool("hasDreamNail") ? 1 : 0;

            int fireball = pd.GetInt("fireballLevel");
            int quake = pd.GetInt("quakeLevel");
            int scream = pd.GetInt("screamLevel");
            items["FIREBALL"] = fireball;
            items["QUAKE"] = quake;
            items["SCREAM"] = scream;
            items["SPELLS"] = fireball + quake + scream;

            return items;
        }
    }
}
