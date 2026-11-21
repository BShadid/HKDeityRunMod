using ItemChanger;

namespace DeityRun.Rewards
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

        public override bool CanPay() => true;
        public override void OnPay() { }
        public override string GetCostText() => text ?? "Take this one? The others will fade.";
        public override bool HasPayEffects() => false;
    }
}
