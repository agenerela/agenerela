namespace Agenerela
{
    /// <summary>
    /// Whether a call's prompt carries the one-line target rule
    /// (<see cref="DecideOptions.TargetRule"/>, #107): "Only these things are here: … If you are
    /// asked to act on anything else, choose action none and target no_target".
    /// </summary>
    /// <remarks>
    /// The rule was the grounding guard's fallback for a provider that reports no token
    /// probabilities. Request 012 measured it on its own (findings, 10 December 2026): it cost
    /// <c>claude-haiku-5-5</c> 7.7 points beyond noise in three runs, and changed nothing beyond
    /// noise on <c>claude-sonnet-5-5</c>, <c>qwen3.5:4b</c> or <c>qwen3.5:2b</c> without
    /// probabilities. So <see cref="Auto"/> no longer sends it, and <see cref="On"/> is how a game
    /// asks for it. Whichever is chosen, an agent with no targets sends no rule, since there is
    /// nothing to ground, and <see cref="DecisionTelemetry.TargetRuleSent"/> records what was sent.
    /// </remarks>
    public enum TargetRuleMode
    {
        /// <summary>
        /// The default: the framework's choice, which is not to send the rule, as <see cref="Off"/>.
        /// Before 10 December 2026, it sent it while <see cref="DecideOptions.CheckTarget"/> was on and the
        /// provider's <c>Capabilities.ReportsTokenProbabilities</c> was not true; request 012 measured
        /// that costing <c>claude-haiku-5-5</c> 7.7 points and helping no model beyond its flip rule.
        /// </summary>
        Auto = 0,

        /// <summary>
        /// Always sent, whatever <see cref="DecideOptions.CheckTarget"/> says and whether or not
        /// the provider reports probabilities. Beside the grounding guard it is unmeasured. On
        /// <c>qwen3.5:4b</c> without probabilities it stopped 2 of the set's 17 impossible requests
        /// and turned 13 game moments into <c>none</c>, a net of 1.4 points within noise.
        /// </summary>
        On = 1,

        /// <summary>
        /// Never sent, even with <see cref="DecideOptions.CheckTarget"/> on and no probabilities
        /// to read. The grounding guard is unchanged: it still runs where it has probabilities.
        /// </summary>
        Off = 2,
    }
}
