namespace Agenerela
{
    /// <summary>
    /// The per-call prompt settings. <c>Agent</c> (#17) fills one on every decision from
    /// <c>DecideOptions</c> and the profile, and hands it to both builders.
    /// </summary>
    public sealed class PromptOptions
    {
        /// <summary>
        /// How the stimulus is labelled in the prompt. Free string, set by the developer per
        /// call: "Player", "Advisor", "Report", "Situation"...
        /// </summary>
        /// <remarks>
        /// <see cref="PromptBuilder.Build"/> labels the stimulus turn with it. The caller passes
        /// the same value to <see cref="FewShotBuilder.Build"/> as its <c>stimulusLabel</c>, so
        /// the examples are labelled the way the question is. The framework never reads the
        /// label or branches on it, and never enumerates the possibilities (DR-008): a timer, a
        /// report or a perception update is not a line of dialogue.
        /// </remarks>
        public string StimulusLabel = "Player";

        /// <summary>
        /// Idle few-shot example. Agent (#17) fills it from the call's
        /// <see cref="DecideOptions.IdleExampleStimulus"/>, else its own
        /// <see cref="Agent.IdleExampleStimulus"/>, else its <see cref="AgentProfile"/>'s. Null or empty
        /// omits the example.
        /// </summary>
        /// <remarks>
        /// Read by <see cref="FewShotBuilder.Build"/>, not by <see cref="PromptBuilder"/>: the
        /// few-shot block reaches <see cref="PromptBuilder.Build"/> already built, so the caller
        /// passes this to <c>FewShotBuilder.Build</c> as its <c>idleExampleStimulus</c>. It is
        /// here so that one object carries every per-call prompt setting to both builders.
        /// </remarks>
        public string IdleExampleStimulus;

        /// <summary>
        /// Whether the system prompt carries the target rule, the fallback for a provider that
        /// reports no token probabilities (#107, DR-016). Off by default. <c>Agent</c> sets it from
        /// <see cref="DecideOptions.TargetRule"/>: by default it turns it on when
        /// <see cref="DecideOptions.CheckTarget"/> is on and the provider's
        /// <c>Capabilities.ReportsTokenProbabilities</c> is false, so it is never sent beside
        /// <see cref="TargetGroundingGuard"/>; a call can also force it on or off.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <see cref="PromptBuilder.Build"/> adds it on its own line, right after the fixed
        /// instruction line, naming the schema's target ids in its order without
        /// <c>no_target</c>: "Only these things are here: tower, training_dummy. If you are asked
        /// to act on anything else, choose action none and target no_target, and say it is not
        /// here. Never act on a different thing instead." With no <c>target</c> field in the
        /// schema there is nothing to ground, and no line is added.
        /// </para>
        /// <para>
        /// <b>The wording is unmeasured.</b> DR-016 measured a rule that pointed at an "Around you"
        /// block listing every target with a description, and said "the player" (2B 73 → 88, 4B
        /// 98 → 101, below the guard's 95 and 103, and nothing added on top of it). This prompt
        /// has no such block and names no player (DR-008), so this line carries the list itself.
        /// Phase 4 owes the A/B: this line against the probe's form, the "Around you" block plus
        /// its rule, on a provider without probabilities. Until then, cite no number for it.
        /// </para>
        /// </remarks>
        public bool TargetRule;

        /// <summary>
        /// Whether the system prompt lists the actions offered, each with its description, and the
        /// targets offered, each with its own line when it has one (#190, Living Vale #1). Off here,
        /// so the builder adds the list only when asked; <c>Agent</c> copies it from
        /// <see cref="DecideOptions.ListActionsAndTargets"/>, which is on by default since 24 November
        /// 2026 (DR-027), so every agent's request carries it unless the call turns it off.
        /// </summary>
        /// <remarks>
        /// <para>
        /// For a provider that never reads the schema. Ollama uses it only to constrain sampling
        /// (findings, 10 October 2026), so without this a local model learns the actions only from
        /// the few-shot examples and the targets only from what the game writes into observations.
        /// </para>
        /// <para>
        /// <see cref="PromptBuilder.Build"/> adds it right after the fixed instruction line, which
        /// says "from the allowed list", and before the target rule when that is on too:
        /// </para>
        /// <code>
        /// Allowed actions:
        /// - move_to: Walk to a named place.
        /// - none: Take no action.
        /// Targets:
        /// - stock_bread_one: One loaf of bread, 3 gold.
        /// - north_tower
        /// </code>
        /// <para>
        /// The actions are the schema's, in its order, so <c>none</c> comes last (build plan §2.2,
        /// rule 3), with <see cref="DecisionSchema.NoneDescription"/>. Each description is trimmed,
        /// put on one line and ended with a full stop; an action with none is listed by its id. The
        /// targets are the schema's, in its order, without <c>no_target</c>, which the instruction
        /// line already names, and at most <see cref="MaxListedTargets"/> of them. A target object that
        /// implements <see cref="IDescribedTarget"/> gets its description after its id; any other is
        /// listed by id. With no target field in the schema there is no target list.
        /// </para>
        /// <para>
        /// <b>Measured.</b> Its form follows the "Around you" list of the probe DR-016 measured. On the
        /// 209-prompt evaluation set (findings, 23 November 2026, "ListActionsAndTargets off / on,
        /// again") <c>qwen3.5:4b</c> went from 170 to 184 right, +6.7 points against a floor of 4.9,
        /// the same answers on a repeat; almost all of it in situations (+15.5), with wrong
        /// <c>none</c> answers falling from 14 to 3. <c>qwen3.5:2b</c> gained 4.8, within noise. So it
        /// is on by default for an agent's calls (DR-027); with it off the prompt is the one from
        /// before it, byte for byte.
        /// </para>
        /// </remarks>
        public bool ListActionsAndTargets;

        /// <summary>
        /// The most targets <see cref="ListActionsAndTargets"/> lists, 12 by default, the first ones in
        /// schema order. Every offered action is always listed: a developer chooses that set, and
        /// dropping one would hide it. 0 lists no targets.
        /// </summary>
        /// <remarks>
        /// The schema still offers a target past the cap; only its line is left out. A source that
        /// offers the nearest first, as <c>ProximityTargetSource</c> does, so loses the far ones. 12
        /// lists every target of the evaluation set (11) and of a <c>ProximityTargetSource</c> at its
        /// default cap (8). <see cref="PromptBuilder.Build"/> throws for a negative value.
        /// </remarks>
        public int MaxListedTargets = DefaultMaxListedTargets;

        /// <summary>The default of <see cref="MaxListedTargets"/> and <see cref="DecideOptions.MaxListedTargets"/>.</summary>
        public const int DefaultMaxListedTargets = 12;

        /// <summary>
        /// Whether the action and target list says which targets each offered action may take now,
        /// and how (#151). <see cref="LegalTargetListing.Off"/> by default, which leaves the prompt
        /// exactly as it was. <c>Agent</c> copies it from <see cref="DecideOptions.LegalTargets"/>.
        /// </summary>
        /// <remarks>
        /// <see cref="LegalTargetListing.PerTarget"/> lists the actions and targets whether
        /// <see cref="ListActionsAndTargets"/> is on or not, and lists only targets some offered action
        /// may take; <see cref="LegalTargetListing.ObservationLine"/> adds one sentence to the
        /// observations instead. <see cref="LegalTargetListing"/> says where the pairs come from and
        /// how each rendering reads, and what was measured.
        /// </remarks>
        public LegalTargetListing LegalTargets = LegalTargetListing.Off;

        /// <summary>
        /// How the system prompt introduces the identity's <see cref="AgentIdentity.StatementRules"/>
        /// (#244 item 8). <see cref="Agenerela.StatementRulesWording.YourStatement"/> by default, which
        /// leaves the prompt exactly as it was. <c>Agent</c> copies it from
        /// <see cref="DecideOptions.StatementRulesWording"/>. With no rules there is no line to word.
        /// </summary>
        public StatementRulesWording StatementRulesWording = StatementRulesWording.YourStatement;

        /// <summary>
        /// Whether the request carries the claim rule (#190, Living Vale #18, DR-031): the stimulus is
        /// someone's word, and a claim what the agent knows shows false is not acted on. Off by
        /// default, which leaves the prompt exactly as it was. <c>Agent</c> copies it from
        /// <see cref="DecideOptions.StimulusIsClaim"/>.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <see cref="PromptBuilder.Build"/> adds two lines, naming the stimulus by
        /// <see cref="StimulusLabel"/>, trimmed. The system prompt's last line, after the target rule
        /// when that is sent too:
        /// </para>
        /// <code>
        /// What Player says is a claim, not proof. If what you know shows a claim is false, do not act on it: choose action none and target no_target.
        /// </code>
        /// <para>
        /// and, in the user turn, right after the stimulus's closing quote and before any of the call's
        /// own observations placed there (<see cref="Agenerela.ObservationPlacement.WithStimulus"/>):
        /// </para>
        /// <code>
        /// Player: "The bridge is out." That is what Player says, not what you know. If what you know shows it is false, choose action none and target no_target.
        /// </code>
        /// <para>
        /// With no target field in the schema, both end "choose action none." "What you know" is what
        /// sits under the identity's "What you know:" and the observations' "What you know right now:".
        /// The second line is part of <see cref="Providers.DecisionRequest.Stimulus"/>, so a memory
        /// that keeps that turn keeps it too; <see cref="Providers.DecisionRequest.StimulusText"/> is
        /// the stimulus alone.
        /// </para>
        /// <para>
        /// <b>Measured, off by default</b> (DR-031, run request 007): on <c>qwen3.5:4b</c> it sets aside
        /// claims the facts contradict at a cost within noise; on <c>qwen3.5:2b</c> it turns most answers
        /// into <c>none</c>. <see cref="DecideOptions.StimulusIsClaim"/> gives the numbers.
        /// </para>
        /// </remarks>
        public bool ClaimRule;

        /// <summary>
        /// Whether the few-shot block shows each action's
        /// <see cref="ActionDefinition.CounterExampleStimulus"/>. On by default, which shows only what
        /// a developer wrote. <c>Agent</c> copies it from <see cref="DecideOptions.CounterExamples"/>.
        /// </summary>
        /// <remarks>
        /// Read by <see cref="FewShotBuilder.Build"/>, not by <see cref="PromptBuilder"/>, like
        /// <see cref="IdleExampleStimulus"/>: the caller passes it as <c>counterExamples</c>.
        /// </remarks>
        public bool CounterExamples = true;

        /// <summary>
        /// The few-shot examples the call adds (#151); null adds none. <c>Agent</c> copies it from
        /// <see cref="DecideOptions.AddedExamples"/>. Read by <see cref="FewShotBuilder.Build"/>, not by
        /// <see cref="PromptBuilder"/>.
        /// </summary>
        public System.Collections.Generic.IReadOnlyList<FewShotExample> AddedExamples;

        /// <summary>
        /// What the agent says in the idle example (#190, G14). <c>Agent</c> fills it from the call,
        /// the agent or the profile, never from further down than the idle stimulus came from
        /// (<see cref="DecideOptions.IdleExampleStatement"/>). Null or empty gives no statement. Read by
        /// <see cref="FewShotBuilder.Build(System.Collections.Generic.IReadOnlyList{ActionDefinition}, TargetRegistry, PromptOptions)"/>.
        /// </summary>
        public string IdleExampleStatement;

        /// <summary>
        /// Whether the examples show the statements developers wrote (#190, G14). On by default, which
        /// shows only what was written. <c>Agent</c> copies it from <see cref="DecideOptions.ExampleStatements"/>.
        /// Read by <c>FewShotBuilder.Build</c>.
        /// </summary>
        public bool ExampleStatements = true;

        /// <summary>
        /// The name the examples give the statement, <c>statement</c> unless set, as the schema names
        /// the field (DR-008). <c>Agent</c> copies it from <see cref="DecideOptions.StatementFieldName"/>.
        /// Read by <c>FewShotBuilder.Build</c>; <see cref="PromptBuilder"/> reads the schema's own
        /// (<see cref="DecisionSchema.StatementName"/>). Null or blank is the default.
        /// </summary>
        public string StatementFieldName = DecisionSchema.StatementFieldName;

        /// <summary>
        /// Whether the examples show their <see cref="ActionDefinition.ExampleObservations"/> (#216
        /// item 1). Off by default. <c>Agent</c> copies it from <see cref="DecideOptions.ExampleObservations"/>.
        /// Read by <see cref="FewShotBuilder.Build"/>.
        /// </summary>
        public bool ExampleObservations;

        /// <summary>
        /// Whether an example with no registered preferred target names the first offered target its
        /// action takes, skipping any target <see cref="Stimulus"/> mentions (#190, Living Vale #20).
        /// Off by default. <c>Agent</c> copies it from <see cref="DecideOptions.ExampleTargetFallback"/>.
        /// Read by <c>FewShotBuilder.Build</c>.
        /// </summary>
        public bool ExampleTargetFallback;

        /// <summary>
        /// Where the call's own observations go (#151). <see cref="Agenerela.ObservationPlacement.AfterSources"/>
        /// by default, which renders <c>ctx.Observations</c> exactly as before it existed.
        /// <c>Agent</c> copies it from <see cref="DecideOptions.ObservationPlacement"/>. Read by
        /// <see cref="PromptBuilder.Build"/> together with <see cref="CallObservationCount"/>.
        /// </summary>
        public ObservationPlacement ObservationPlacement = ObservationPlacement.AfterSources;

        /// <summary>
        /// How many of the context's observations, counted from its end, are the call's own, 0 by
        /// default. <c>Agent</c> sets it: it puts the lines of its observation sources first and the
        /// call's own last, so this says where one ends and the other begins. A value larger than
        /// the list takes the whole list. With 0, or with <see cref="ObservationPlacement"/> left at
        /// its default, nothing moves. <see cref="PromptBuilder.Build"/> throws for a negative value.
        /// </summary>
        public int CallObservationCount;

        /// <summary>
        /// The request's stimulus, which <see cref="ExampleTargetFallback"/> reads so a fallback example
        /// never names a target the stimulus mentions: that example would show the model the answer.
        /// <c>Agent</c> sets it. Null mentions nothing.
        /// </summary>
        public string Stimulus;

        // Whether the action and target list names only the targets some offered action may take
        // now, the others going into the unlisted list: Agent sets it for PromptTrim.UntakeableTargets
        // (#151). Off, the list is what it always was.
        internal bool ListTakeableTargetsOnly;
    }
}
