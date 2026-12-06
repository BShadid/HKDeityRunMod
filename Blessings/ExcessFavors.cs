using UnityEngine;

namespace DeityRun.Blessings
{
    /// <summary>
    /// The Excess's right favor (0.9.23): the further over the notch limit, the harder everything
    /// the Knight hits takes it. +ExcessDamagePerNotch (10%) for each notch over, so with one free
    /// notch and Kingsoul (5) worn last, 4 over is +40%.
    ///
    /// Counts the Knight's own hits (nail, nail arts, spells, Grubberfly's beams, Sharp Shadow)
    /// and what the Knight's charms send out: anything hitting from an object named "Knight …"
    /// (hatchlings, Spore Shroom's and Defender's Crest's clouds), weaverlings, Grimmchild's
    /// fireballs and the Dreamshield. An enemy's hit on another enemy never counts.
    /// </summary>
    internal static class ExcessFavors
    {
        private static int lastOver = -1;

        public static bool RightActive =>
            DeityRunMod.LS != null && DeityRunMod.LS.IsDeityRun && BlessingRules.Current?.Id == "Excess"
            && (DeityRunMod.LS.RightFavor || DeityRunMod.GS.TestRightFavor);

        public static void Hook()
        {
            On.HealthManager.Hit += OnHit;
        }

        /// <summary>Notches worn beyond the Knight's notches; 0 when not overcharmed.</summary>
        public static int NotchesOver
        {
            get
            {
                PlayerData pd = PlayerData.instance;
                if (pd == null || !pd.GetBool(nameof(PlayerData.overcharmed))) return 0;
                return Mathf.Max(0, pd.GetInt(nameof(PlayerData.charmSlotsFilled)) - pd.GetInt(nameof(PlayerData.charmSlots)));
            }
        }

        /// <summary>The bonus as a fraction (0.3 = +30%).</summary>
        public static float Bonus
        {
            get
            {
                float bonus = NotchesOver * Mathf.Max(0f, DeityRunMod.GS.ExcessDamagePerNotch);
                float max = DeityRunMod.GS.ExcessDamageMax;
                return max > 0f ? Mathf.Min(bonus, max) : bonus;
            }
        }

        private static void OnHit(On.HealthManager.orig_Hit orig, HealthManager self, HitInstance hit)
        {
            try
            {
                if (RightActive && hit.DamageDealt > 0 && FromKnight(hit))
                {
                    int over = NotchesOver;
                    if (over != lastOver)
                    {
                        lastOver = over;
                        DeityRunMod.Instance.Log(over > 0
                            ? $"Excess: {over} notch{(over == 1 ? "" : "es")} over the limit, +{Bonus * 100f:0}% damage"
                            : "Excess: not overcharmed, no extra damage");
                    }
                    float bonus = Bonus;
                    if (bonus > 0f) hit.DamageDealt = Mathf.CeilToInt(hit.DamageDealt * (1f + bonus) - 0.0001f);
                }
            }
            catch (System.Exception e)
            {
                DeityRunMod.Instance.LogError($"Excess: {e.Message}");
            }
            orig(self, hit);
        }

        private static bool FromKnight(HitInstance hit)
        {
            switch (hit.AttackType)
            {
                case AttackTypes.Nail:
                case AttackTypes.Spell:
                case AttackTypes.NailBeam:
                case AttackTypes.SharpShadow:
                    return true;
            }
            GameObject source = hit.Source;
            if (source == null) return false;
            if (source.GetComponentInParent<HealthManager>() != null) return false;   // an enemy's own
            HeroController hero = HeroController.instance;
            if (hero != null && source.transform.IsChildOf(hero.transform)) return true;
            string name = source.name;
            return name.StartsWith("Knight ") || name.Contains("Weaverling") || name.Contains("Grimmball")
                || name.Contains("Grimmchild") || name.Contains("Orbit Shield") || name.Contains("Dream Shield");
        }
    }
}
