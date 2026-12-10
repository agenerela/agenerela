namespace Agenerela
{
    /// <summary>
    /// Whether a call's prompt carries the one-line target rule
    /// (<see cref="DecideOptions.TargetRule"/>, #107): "Only these things are here: … If you are
    /// asked to act on anything else, choose action none and target no_target".
    /// </summary>
    /// <remarks>
    /// The rule is the grounding guard's fallback for a provider that reports no token
    /// probabilities, so <see cref="Auto"/> sends it only there. <see cref="On"/> and
    /// <see cref="Off"/> exist so the rule can be measured apart from
    /// <see cref="DecideOptions.CheckTarget"/>: on 9 December 2026 it cost
    /// <c>claude-haiku-5-5</c> about 6 points beyond noise and changed nothing on
    /// <c>claude-sonnet-5-5</c> (findings). Whichever is chosen, an agent with no targets sends no
    /// rule, since there is nothing to ground, and
    /// <see cref="DecisionTelemetry.TargetRuleSent"/> records what was sent.
    /// </remarks>
    public enum TargetRuleMode
    {
        /// <summary>
        /// The default, and what every request was before this switch: the rule is sent while
        /// <see cref="DecideOptions.CheckTarget"/> is on and the provider's
        /// <c>Capabilities.ReportsTokenProbabilities</c> is not true, so never beside
        /// <see cref="TargetGroundingGuard"/>'s reading.
        /// </summary>
        Auto = 0,

        /// <summary>
        /// Always sent, whatever <see cref="DecideOptions.CheckTarget"/> says and whether or not
        /// the provider reports probabilities. Beside the grounding guard it is unmeasured.
        /// </summary>
        On = 1,

        /// <summary>
        /// Never sent, even with <see cref="DecideOptions.CheckTarget"/> on and no probabilities
        /// to read. The grounding guard is unchanged: it still runs where it has probabilities.
        /// </summary>
        Off = 2,
    }
}
