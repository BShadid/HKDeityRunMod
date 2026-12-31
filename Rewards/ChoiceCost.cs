using ItemChanger;

namespace BorrowedLight.Rewards
{
    /// <summary>
    /// A free "cost" on each cache option. Its only job is to make ItemChanger show the Yes/No
    /// prompt with the item's name before giving it, so the player can look at every option and
    /// decline before choosing. Saying No leaves the option where it is.
    /// </summary>
    public record ChoiceCost : Cost
    {
        /// <summary>Shown in the prompt instead of the default, e.g. a deity's rules at the shrine.</summary>
        public string text;

        /// <summary>The cache this option came out of, so the prompt can say how many picks are left (0.9.24). Null in older saves.</summary>
        public string cacheId;

        public override bool CanPay() => true;
        public override void OnPay() { }
        private static float lastAsked;

        public override string GetCostText()
        {
            // 0.9.220: the prompt logged as it's asked for (once a second at most), to see how far a pickup got.
            if (UnityEngine.Time.unscaledTime - lastAsked > 1f)
            {
                lastAsked = UnityEngine.Time.unscaledTime;
                BorrowedLight.BorrowedLightMod.Instance.Log($"Choice: the Yes/No prompt asked for{(cacheId != null ? $" ({cacheId})" : "")} in {GameManager.instance?.sceneName}");
            }
            if (text != null) return text;
            // At most 40 letters: ItemChanger cuts a cost's text there (0.10.2: the Excess's line was cut short).
            int left = cacheId == null ? 1 : Caches.PicksLeft(cacheId);
            // The Excess takes two: the first pick leaves the others where they are.
            if (left > 1) return left == 2 ? "Take this one? Then one more." : $"Take this one? Then {left - 1} more.";
            return "Take this one? The others will fade.";
        }
        public override bool HasPayEffects() => false;
    }
}
