using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using Agenerela.Providers;
using UnityEngine;

namespace Agenerela
{
    /// <summary>
    /// The brain: one agent's identity, actions, targets and state, and the pipeline that asks a
    /// model for its next decision. Plain C#, not a <c>MonoBehaviour</c>, so a faction or a colony
    /// owns one in code with no GameObject involved.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Deciding and executing are two calls on purpose (hard rule 5). <see cref="DecideAsync"/> asks
    /// the provider, passes its answer through the guards (build plan §2.5), and returns what is
    /// left. <see cref="Execute"/> checks that choice again, on its own, against the agent as it is
    /// at that moment, and only then runs the game's code. The provider is untrusted (§2.4), and
    /// the world can change while the model thinks.
    /// </para>
    /// <para>
    /// The developer decides when to call <see cref="DecideAsync"/> and what to pass: a player's
    /// line, a report each turn, a timer, a perception event. The framework never classifies the
    /// call (DR-008).
    /// </para>
    /// </remarks>
    public sealed class Agent
    {
        // The guards Execute runs again: legality, and whether the target is a kind the action
        // takes, are what can change between deciding and acting. Grounding judged the reply, which
        // Execute does not have.
        private static readonly SchemaLegalityGuard Legality = new SchemaLegalityGuard();
        private static readonly TargetCategoryGuard Categories = new TargetCategoryGuard();

        // The built-in guards, in the order §2.5 fixes. They run before Guards and are never in it.
        // The category guard comes after grounding, so declaring categories never changes what
        // grounding reads or records (DR-020).
        private static readonly TargetAvailabilityGuard PerTarget = new TargetAvailabilityGuard();
        private static readonly IDecisionGuard[] BuiltInGuards = { Legality, new TargetGroundingGuard(), Categories, PerTarget };
        private static readonly IDecisionGuard[] ExecuteGuards = { Legality, Categories, PerTarget };

        // Read once by each decision, which keeps it to the end. Its queue and health are found by
        // the instance, so every agent given it shares them (DR-013, DR-015).
        private ILLMProvider provider;

        // This agent's own turns, one at a time, used only by calls made while Backlog is set (G5).
        private readonly RequestScheduler turns = new RequestScheduler();

        // Decisions under way: from preparing the request until the result is returned.
        private int deciding;

        // Cancelled by Reset, then replaced (#190, G12). Every call is linked to the one current when
        // it was made, so a reset cancels this agent's calls and no one else's, wherever they wait.
        private CancellationTokenSource resets = new CancellationTokenSource();

        // Cancelled by the next Reset: how an optional helper (Proposals, LV #16) learns of one
        // without a public event. Read on the main thread, as Reset is called.
        internal CancellationToken ResetToken => resets.Token;

        // True while Reset runs, its cancellation callbacks included, so a helper can refuse to hold
        // anything then, whichever helper's callback the game's code runs from (Codex, #236 round 2).
        internal bool IsResetting { get; private set; }

        // Where Bind finds definitions: the profile, read when Bind is called, or the list a
        // code-only agent was given. Exactly one is set.
        private readonly AgentProfile profile;
        private readonly List<ActionDefinition> definitions;

        /// <summary>
        /// An agent built from a profile, the asset a developer creates first (#15). It keeps the
        /// profile's identity object, so editing that identity's fields changes every agent built
        /// from the profile, but assigning the profile a different identity later does not. The
        /// idle example is read from the profile on every call, unless <see cref="IdleExampleStimulus"/>
        /// is set. Its actions are registered with <see cref="Bind"/>.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="profile"/> or <paramref name="provider"/> is null.</exception>
        /// <exception cref="ArgumentException">The profile has no identity.</exception>
        public Agent(AgentProfile profile, ILLMProvider provider)
            : this(provider)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            if (profile.Identity == null)
            {
                throw new ArgumentException($"Profile '{profile.name}' has no identity.", nameof(profile));
            }

            this.profile = profile;
            Identity = profile.Identity;
            RequirePairedSchemaFor(provider, Definitions());
        }

        // A profile's agent that reads another identity instead of the profile's, so EvalRunner can
        // give one arm knowledge without changing the shared asset (#190, Living Vale #14).
        // Everything else, the idle example included, is still read from the profile.
        internal Agent(AgentProfile profile, AgentIdentity identity, ILLMProvider provider)
            : this(profile, provider)
        {
            Identity = identity ?? throw new ArgumentNullException(nameof(identity));
        }

        /// <summary>
        /// An agent built in code, with no asset (DR-011). <paramref name="actions"/> are the actions
        /// it can ever take, the code equivalent of a profile's list; <see cref="Bind"/> registers
        /// them. It has no idle example unless <see cref="IdleExampleStimulus"/> is set or a call
        /// passes one in <see cref="DecideOptions.IdleExampleStimulus"/>.
        /// </summary>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">An entry of <paramref name="actions"/> is null.</exception>
        public Agent(AgentIdentity identity, IReadOnlyList<ActionDefinition> actions, ILLMProvider provider)
            : this(provider)
        {
            if (identity == null)
            {
                throw new ArgumentNullException(nameof(identity));
            }

            if (actions == null)
            {
                throw new ArgumentNullException(nameof(actions));
            }

            // The list is copied, the definitions are not: like ActionRegistry, the agent reads the
            // developer's own objects.
            definitions = new List<ActionDefinition>(actions.Count);
            for (int i = 0; i < actions.Count; i++)
            {
                if (actions[i] == null)
                {
                    throw new ArgumentException($"actions[{i}] is null.", nameof(actions));
                }

                definitions.Add(actions[i]);
            }

            Identity = identity;
            RequirePairedSchemaFor(provider, definitions);
        }

        private Agent(ILLMProvider provider)
        {
            if (provider == null)
            {
                throw new ArgumentNullException(nameof(provider));
            }

            this.provider = provider;
            Actions = new ActionRegistry();
            // Read at each registration, so it is the provider of that moment.
            Actions.Accepting = definition => RequirePairedSchemaFor(this.provider, new[] { definition });
            Targets = new TargetRegistry();
            TargetSources = new List<ITargetSource>();
            ObservationSources = new List<IObservationSource>();
            State = new Dictionary<string, object>();
            Memory = new RollingHistory();
        }

        /// <summary>Who this agent is. The model reads it on every call.</summary>
        public AgentIdentity Identity { get; }

        /// <summary>
        /// A stable id for this agent, chosen by the game, such as <c>"npc_mara"</c>, or null for none,
        /// the default. The model never sees it. It names this agent where a display name cannot:
        /// two agents may share a name, or be built from one profile and so share one
        /// <see cref="AgentIdentity"/>. Read as each decision is asked, so a change applies from the
        /// next one (#190, Living Vale #21).
        /// </summary>
        /// <remarks>
        /// <see cref="Providers.ScriptedProvider"/> matches its scripts by this id before the name,
        /// and reports it in <see cref="Providers.ScriptedRequest.AgentId"/>. Nothing checks that ids
        /// are unique. Extension point, not now: a serialized <c>Id</c> field on <c>AgentBehaviour</c>,
        /// when a scene needs one without code; until then, set <c>behaviour.Agent.Id</c>.
        /// </remarks>
        public string Id { get; set; }

        /// <summary>
        /// The stimulus of this agent's idle example, the one answered with <c>none</c>, for every
        /// call that does not pass its own in <see cref="DecideOptions.IdleExampleStimulus"/>. Null by
        /// default, which uses the profile's <see cref="AgentProfile.IdleExampleStimulus"/>, so an agent
        /// built in code has none (#190, Living Vale #13). Empty leaves the example out. Read on every
        /// call, as the profile's is.
        /// </summary>
        /// <remarks>
        /// <see cref="AgentProfile.DefaultIdleExampleStimulus"/> gives a code-built agent the example a
        /// new profile has. It stays off by default because turning it on moves what a code-built
        /// agent sends, and whether an idle example helps is still unmeasured (build plan §2.3, #151).
        /// </remarks>
        public string IdleExampleStimulus { get; set; }

        /// <summary>
        /// What the agent says in its idle example, for every call that does not pass its own in
        /// <see cref="DecideOptions.IdleExampleStatement"/> (#190, G14). Null by default, which uses the
        /// profile's <see cref="AgentProfile.IdleExampleStatement"/>, but only when the idle stimulus is
        /// the profile's too: a statement never comes from further down than its stimulus. Empty gives
        /// no statement. Read on every call.
        /// </summary>
        public string IdleExampleStatement { get; set; }

        /// <summary>
        /// The provider this agent asks. Setting it switches the backend or the model the agent
        /// decides with (DR-019), and keeps everything else: its memory, actions, targets, sources,
        /// guards and state. Each decision reads it once, when it starts, so one under way finishes
        /// on the provider it began with. Set it on the main thread.
        /// </summary>
        /// <remarks>
        /// Its queue and <see cref="ProviderHealth"/> are the new provider's, shared with every agent
        /// given that instance. To switch models on Ollama, build an <see cref="OllamaProvider"/> for
        /// the new model once and give it to every agent moving, warm it up first through
        /// <see cref="IModelLifecycle.WarmUpAsync"/>, and unload the old one after.
        /// </remarks>
        /// <exception cref="ArgumentNullException">Set to null.</exception>
        public ILLMProvider Provider
        {
            get => provider;
            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(value));
                }

                // Before it replaces the old one, so a refused provider leaves the agent as it was.
                RequirePairedSchemaFor(value, Definitions());
                RequirePairedSchemaFor(value, Actions.Definitions);
                provider = value;
            }
        }

        // An action that declares a parameter is sent only in a paired schema (DR-023), so an agent
        // on a provider that cannot take one refuses the action here, at setup, with the fix in the
        // message, rather than failing at the first decision.
        private void RequirePairedSchemaFor(ILLMProvider candidate, IEnumerable<ActionDefinition> actions)
        {
            if (candidate.Capabilities == null || candidate.Capabilities.SupportsPairedSchema)
            {
                return;
            }

            foreach (var definition in actions)
            {
                if (definition != null && definition.DeclaresParameters)
                {
                    throw new InvalidOperationException(
                        $"{Who()}: the action '{definition.Id}' declares a parameter, which is sent only in a paired schema, " +
                        $"and the provider '{candidate.Name}' says it cannot take one (ProviderCapabilities.SupportsPairedSchema). " +
                        "Give the agent a provider that can, or remove the parameter.");
                }
            }
        }

        /// <summary>
        /// What happens to a call made while this agent is already deciding (#190, G5). Null, the
        /// default, starts every call at once, and they decide side by side. A
        /// <see cref="DecisionBacklog"/> makes the agent decide one call at a time, the others
        /// waiting within its capacity: <see cref="DecisionBacklog.LatestWins"/>,
        /// <see cref="DecisionBacklog.DropOldest"/> or <see cref="DecisionBacklog.QueueWithCap"/>.
        /// Read when each call is made.
        /// </summary>
        /// <remarks>
        /// A call the backlog drops or refuses returns a result with no decision, whose telemetry's
        /// <see cref="DecisionTelemetry.ErrorKind"/> is <see cref="PipelineErrorKind.Superseded"/>
        /// or <see cref="PipelineErrorKind.BacklogFull"/>. Nothing is sent and nothing is logged.
        /// The time a call waited for its turn is in <see cref="DecisionTelemetry.BacklogWaitSeconds"/>.
        /// </remarks>
        public DecisionBacklog Backlog { get; set; }

        /// <summary>
        /// Whether a decision of this agent is under way: being prepared, waiting in the provider's
        /// queue, with the provider, or being judged. Calls waiting in its <see cref="Backlog"/> are
        /// not under way yet; <see cref="Waiting"/> counts them.
        /// </summary>
        public bool IsDeciding => Volatile.Read(ref deciding) > 0;

        /// <summary>How many calls wait in this agent's <see cref="Backlog"/> for their turn.</summary>
        public int Waiting => turns.Queued;

        /// <summary>
        /// The actions this agent can take, each bound to the code that runs it (#6). Filled by
        /// <see cref="Bind"/>, or directly through <see cref="ActionRegistry.Register"/> and
        /// <see cref="ActionRegistry.RegisterMethods"/>.
        /// </summary>
        public ActionRegistry Actions { get; }

        /// <summary>
        /// Targets registered by hand. Every decision starts from these, then adds what each of
        /// <see cref="TargetSources"/> finds, so this registry itself is never changed by a source.
        /// </summary>
        public TargetRegistry Targets { get; }

        /// <summary>
        /// Where the rest of the targets come from, asked in order on every decision (DR-014): a
        /// <c>ProximityTargetSource</c> for a scene agent, an <see cref="ExplicitTargetSource"/> or the
        /// developer's own for one with no scene. Empty by default.
        /// </summary>
        /// <remarks>
        /// An id offered for two different objects, by <see cref="Targets"/> and a source or by two
        /// sources, makes the decision a <see cref="DecisionOutcome.PipelineError"/>: two objects
        /// answering to one id cannot both be offered (DR-014). The same object offered twice is one
        /// target, as the first offer registered it (DR-020): the built-in sources skip it, and a
        /// source of the developer's does the same through <see cref="TargetRegistry.Offer"/>.
        /// </remarks>
        public List<ITargetSource> TargetSources { get; }

        /// <summary>
        /// The only target categories this agent is ever offered, whichever source finds them (#190
        /// G3, DR-020): a guard given <c>place</c>, <c>person</c> and <c>creature</c> is never offered
        /// the market's wares. Empty by default, which offers every target, as before.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Applied on every decision, and at <see cref="Execute"/>'s re-check, after
        /// <see cref="Targets"/> and every one of <see cref="TargetSources"/> have added theirs: a
        /// target whose <see cref="TargetRegistry.CategoryOf"/> is not listed, or which has no
        /// category, is left out, as a <c>Targetable</c> outside a proximity source's radius is. It is
        /// not recorded as dropped. Categories compare ordinally, and a blank entry is ignored.
        /// </para>
        /// <para>
        /// A source's own cap is applied before this, so a proximity source capped at 8 that finds 3
        /// wares leaves 5. Give the source the same categories, or let <c>AgentBehaviour</c> copy them
        /// to its proximity source, which it does when that source names none.
        /// </para>
        /// </remarks>
        public List<string> TargetCategories { get; } = new List<string>();

        /// <summary>
        /// Where the agent's own observations come from, asked in order on every decision after
        /// the targets are resolved (DR-012, §2.8): a <c>ProximityObservationSource</c> for a scene
        /// agent, or the developer's own <see cref="IObservationSource"/>. Empty by default, so an
        /// agent knows only what each call passes in <see cref="DecideOptions.Observations"/>.
        /// </summary>
        /// <remarks>
        /// Their lines are sent before the call's own, in list order, within
        /// <see cref="MaxObservations"/>. Nothing is kept between decisions. A source that throws,
        /// or a null entry, makes the decision a <see cref="DecisionOutcome.PipelineError"/>.
        /// <see cref="Execute"/> never asks them: observations are an input to deciding, not to
        /// acting.
        /// </remarks>
        public List<IObservationSource> ObservationSources { get; }

        /// <summary>
        /// The most observation lines one request carries, 8 by default (build plan §2.8). The
        /// call's own <see cref="DecideOptions.Observations"/> are always sent whole, and count
        /// against it; <see cref="ObservationSources"/> fill what is left, in order, and their lines
        /// past it are recorded in <see cref="DecisionTelemetry.ObservationsDropped"/>.
        /// </summary>
        /// <remarks>
        /// Observations are the last thing the model reads, and the measured good prompt was 143
        /// tokens against a 332-token baseline (Appendix A): an unbounded gatherer is the easiest
        /// way to lose that while it looks like a model problem. Blank lines take no place. 0 means
        /// the sources add nothing. Read once per decision, when it starts.
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">Set below 0.</exception>
        public int MaxObservations
        {
            get => maxObservations;
            set
            {
                if (value < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "MaxObservations cannot be negative.");
                }

                maxObservations = value;
            }
        }

        private int maxObservations = 8;

        /// <summary>
        /// How long this agent's prompts may grow, and what may be left out to keep them under it
        /// (#151, <see cref="Agenerela.PromptBudget"/>). Null by default: no budget, and every request
        /// is what it was before budgets existed. A call's own <see cref="DecideOptions.PromptBudget"/>
        /// replaces it for that call; <see cref="Agenerela.PromptBudget.None"/> there turns it off.
        /// </summary>
        /// <remarks>
        /// Read once per decision, when its request is prepared. The first decision that goes over
        /// logs a warning; every one records it in <see cref="DecisionTelemetry.OverBudget"/>.
        /// </remarks>
        public PromptBudget PromptBudget { get; set; }

        // Whether this agent has warned of a prompt over its budget: once, so a game whose prompts
        // run long is told without its console filling (#151).
        private bool warnedOverBudget;

        /// <summary>
        /// The game's own facts about this agent, such as <c>State["isFollowing"] = true</c>. Copied
        /// into <see cref="AgentContext.State"/> for each decision, where the handlers' availability
        /// checks read it. It never reaches the model, which reads the observations instead:
        /// <see cref="DecideOptions.Observations"/> and the lines of <see cref="ObservationSources"/>.
        /// </summary>
        public Dictionary<string, object> State { get; }

        /// <summary>
        /// What this agent remembers between decisions (build plan §2.9): a new
        /// <see cref="RollingHistory"/> of its own by default, the last six exchanges within its
        /// token budget. Null means no memory: no history is sent and nothing is remembered.
        /// </summary>
        /// <remarks>
        /// Each agent has its own, never one on <see cref="AgentProfile"/>, because agents built from
        /// one profile never share their memories (§2.9, rule 2). Read once per decision, when it
        /// starts, so replacing it while a decision is in flight leaves that decision with the one
        /// it recalled from. Giving two agents the same instance makes them share it.
        /// </remarks>
        public IMemoryStrategy Memory { get; set; }

        /// <summary>
        /// When <see cref="Memory"/> records a decision (DR-018). <see cref="Agenerela.MemoryCommit.OnDecide"/>,
        /// the default, remembers it as <see cref="DecideAsync"/> returns it, as memory always has.
        /// <see cref="Agenerela.MemoryCommit.OnExecute"/> holds it on the result until the game settles it:
        /// <see cref="Execute(DecisionResult)"/> remembers a decision it carries out, and
        /// <see cref="Commit"/> and <see cref="Discard"/> settle one by hand.
        /// </summary>
        /// <remarks>
        /// <para>
        /// For a game that may drop a reply after it arrives: a conversation that timed out, was
        /// cancelled or moved to another speaker. Under <see cref="Agenerela.MemoryCommit.OnDecide"/> the
        /// agent would remember a line nobody saw. A decision never settled is never remembered, and
        /// needs no clean-up: it is held on its own result, not on the agent.
        /// </para>
        /// <para>
        /// Read once per decision, when it starts, as <see cref="Memory"/> is, and the held decision
        /// goes into the memory it recalled from. It is remembered as it would have been on deciding,
        /// with the same context and request, but in the order decisions are settled, not the order
        /// they were made. A decision <see cref="Execute(DecisionResult)"/> refuses, or whose handler
        /// reports <see cref="ExecutionStatus.Failed"/>, is left waiting, for the game to
        /// <see cref="Commit"/>, say because the agent's line was still shown, or to
        /// <see cref="Discard"/>.
        /// </para>
        /// <para>
        /// <b>Extension point: the Memory research area (#119).</b> This works with any
        /// <see cref="IMemoryStrategy"/>: a strategy only ever sees <see cref="IMemoryStrategy.Remember"/>,
        /// called later.
        /// </para>
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException">Set to a value the enum does not define.</exception>
        public MemoryCommit MemoryCommit
        {
            get => memoryCommit;
            set
            {
                if (value != MemoryCommit.OnDecide && value != MemoryCommit.OnExecute)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "MemoryCommit is OnDecide or OnExecute.");
                }

                memoryCommit = value;
            }
        }

        private MemoryCommit memoryCommit = MemoryCommit.OnDecide;

        // What a held decision names as the agent that made it: a token, never the agent itself,
        // so a result the game keeps after settling it keeps no agent alive.
        private readonly object holder = new object();

        /// <summary>
        /// The game's own rules over every decision (build plan §2.5, item 3), such as a cooldown
        /// or line of sight: guards that run after the built-in ones, in list order, inside
        /// <see cref="DecideAsync"/>. Empty by default. A <see cref="DelegateGuard"/> makes one
        /// from a lambda.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The built-in guards, <see cref="SchemaLegalityGuard"/>, the grounding guard and
        /// <see cref="TargetCategoryGuard"/>, are never in this list and cannot be removed; <see cref="DecideOptions.CheckTarget"/> turns
        /// grounding off for one call. Once a guard has stopped a decision, the rest are skipped.
        /// </para>
        /// <para>
        /// <see cref="Execute"/> never runs these again. A rule that must still hold at the moment
        /// of acting belongs in the handler or its <see cref="IActionHandler.IsAvailable"/>.
        /// </para>
        /// <para>
        /// A guard that throws, or a null entry, does not refuse the decision: it makes it a
        /// <see cref="DecisionOutcome.PipelineError"/> of kind
        /// <see cref="PipelineErrorKind.GuardFailed"/>, naming the guard. Read when the guards run,
        /// after the reply.
        /// </para>
        /// </remarks>
        public List<IDecisionGuard> Guards { get; } = new List<IDecisionGuard>();

        /// <summary>
        /// What the agent says when a guard stops a decision (build plan §2.5): the developer's own
        /// line, made from the verdict, which names the guard and its reason, and the decision's
        /// context. Null by default. Runs on the main thread, read each time a guard fires.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Its return value becomes the statement of the <see cref="ActionRegistry.None"/> decision.
        /// A null return gives no line: the statement stays empty, or the model is asked for one
        /// when the call set <see cref="DecideOptions.AskForRefusalLine"/>. An empty string is a
        /// line, saying nothing, so no request follows it.
        /// </para>
        /// <para>
        /// A callback that throws is logged as a warning and treated as a null return. The decision
        /// still stands.
        /// </para>
        /// </remarks>
        public Func<GuardVerdict, AgentContext, string> RefusalStatement { get; set; }

        /// <summary>
        /// Registers the action <paramref name="actionId"/>, as the profile defines it, with the game
        /// code that runs it, so the developer never fetches the definition from the asset by hand.
        /// An action the profile lists but nobody binds is never offered: nothing could run it.
        /// </summary>
        /// <remarks>
        /// Throws as <see cref="ActionRegistry.Register"/> does for a null handler, an id already
        /// registered, or the reserved <see cref="ActionRegistry.None"/>. An action the profile does
        /// not list can still be registered through <see cref="Actions"/>.
        /// </remarks>
        /// <exception cref="ArgumentException">
        /// The profile, or a code-only agent's action list, has no action with this id, or has two.
        /// </exception>
        public void Bind(string actionId, IActionHandler handler)
        {
            ActionDefinition match = null;

            foreach (var definition in Definitions())
            {
                if (definition == null || !string.Equals(definition.Id, actionId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (match != null)
                {
                    throw new ArgumentException($"{Source()} defines action '{actionId}' twice.", nameof(actionId));
                }

                match = definition;
            }

            if (match == null)
            {
                throw new ArgumentException(
                    $"{Source()} has no action '{actionId}'. Add it there, or register it through Actions.",
                    nameof(actionId));
            }

            Actions.Register(match, handler);
        }

        /// <summary>
        /// Asks the provider what this agent should do about <paramref name="stimulus"/>, and returns
        /// its answer with the telemetry of the request. Decides only: nothing runs until
        /// <see cref="Execute"/>.
        /// </summary>
        /// <param name="stimulus">
        /// What the agent is responding to, sent verbatim and labelled with
        /// <see cref="DecideOptions.StimulusLabel"/>. Null is sent as empty, as
        /// <see cref="AgentContext"/> treats it.
        /// </param>
        /// <param name="options">Null uses the defaults.</param>
        /// <param name="ct">
        /// Cancels the decision. While it waits in the provider's queue, it leaves the queue and is
        /// never sent; once sent, the provider is given a token this one's cancellation cancels, and
        /// stops its request. A decision cancelled at any point has no result. <see cref="Reset"/>
        /// cancels it the same way.
        /// </param>
        /// <returns>
        /// The decision, or, when there is none to be had, a result whose
        /// <see cref="DecisionResult.Decision"/> is null and whose telemetry's
        /// <see cref="DecisionTelemetry.Outcome"/> is <see cref="DecisionOutcome.PipelineError"/>,
        /// with the reason logged as a warning. That covers anything failing while the request is
        /// prepared, such as a target source offering an id twice, an observation source or an
        /// availability check that throws; a provider that throws; a reply that is empty, is not
        /// one JSON object, or lacks a field the schema asked for; and a guard that throws, or a
        /// null entry in <see cref="Guards"/>. A reply naming an action or target the request did
        /// not offer is still a decision, which the guards reject (see <c>DecisionParser</c> and
        /// <see cref="SchemaLegalityGuard"/>). The telemetry says which of these it was in
        /// <see cref="DecisionTelemetry.ErrorKind"/>, from the <see cref="ProviderException.Kind"/>
        /// when a provider threw one, and holds the warning in
        /// <see cref="DecisionTelemetry.ErrorMessage"/> (#87). Every result whose request was sent
        /// carries it in <see cref="DecisionResult.Request"/>, and the model's reply, when one
        /// arrived, in <see cref="DecisionResult.Reply"/>, pipeline errors included (#142).
        /// </returns>
        /// <exception cref="ArgumentException">
        /// <see cref="DecideOptions.StimulusLabel"/> is null, empty or whitespace, or
        /// <see cref="DecideOptions.MaxListedTargets"/> is negative, or
        /// <see cref="DecideOptions.TargetGroundingThreshold"/> is outside 0 to 1, or
        /// <see cref="DecideOptions.TargetRule"/> is not a defined value. Thrown by the call itself, before
        /// anything is sent: it is a mistake in the calling code, not an event.
        /// </exception>
        /// <exception cref="OperationCanceledException">
        /// Thrown when the result is awaited, if <paramref name="ct"/> was cancelled before the reply
        /// was read, with <paramref name="ct"/> as its token; or if the agent was <see cref="Reset"/>
        /// before the decision was returned, with a token of the agent's own.
        /// </exception>
        /// <remarks>
        /// <para>
        /// The pipeline, in order: a context from the identity, a copy of <see cref="State"/>, the
        /// targets resolved now, the stimulus and the observations, those of
        /// <see cref="ObservationSources"/> first and the call's own last, within
        /// <see cref="MaxObservations"/> (#91); the schema from the actions
        /// available now (#7, #8); the examples (#10); the request (#16); the provider's queue
        /// (#89); the provider (#12); the parse; the guards (#106). Telemetry records the latency of
        /// the provider's request on a monotonic clock, from the send and not the enqueue; the
        /// priority, the time spent queued and how many requests were ahead; the provider's name,
        /// the framework version, the token counts the provider reported, and the target ids each
        /// <see cref="IReportsDroppedTargets"/> source left out, in source order (#81); the
        /// observation lines left out, by the cap or by a source's own (#91); each action and target
        /// pair a per-target check rejected, with its reason (#190 LV #19); and the exchanges of
        /// history sent, left out and forgotten (#90).
        /// </para>
        /// <para>
        /// The guards (build plan §2.5) run on every decision, never on a pipeline error: first
        /// <see cref="SchemaLegalityGuard"/>, then the grounding guard (#105), then
        /// <see cref="TargetCategoryGuard"/> (DR-020), then <see cref="TargetAvailabilityGuard"/> (#190 LV #19), then <see cref="Guards"/>, the developer's (#108). The first that does not pass stops them,
        /// and the result's <see cref="DecisionResult.Decision"/> becomes <see cref="ActionRegistry.None"/> with
        /// <see cref="TargetRegistry.NoTarget"/>. The model's own answer stays on
        /// <see cref="DecisionResult.ModelDecision"/>, the verdict on
        /// <see cref="DecisionResult.Verdict"/>, and the guard's name, the verdict's kind and its
        /// reason in <see cref="DecisionTelemetry.GuardsFired"/>,
        /// <see cref="DecisionTelemetry.Verdict"/> and <see cref="DecisionTelemetry.GuardReason"/>.
        /// A <see cref="GuardVerdict.Reject"/>, the provider breaking the contract, is logged as a
        /// warning; a <see cref="GuardVerdict.RewriteToNone"/>, a contained refusal, is not.
        /// </para>
        /// <para>
        /// A stopped decision's statement is never the model's (#109). It is
        /// <see cref="RefusalStatement"/>'s line when that gives one; otherwise, with
        /// <see cref="DecideOptions.AskForRefusalLine"/>, what the model answers to one more short
        /// request, sent through the same queue at the call's priority; otherwise empty. That request
        /// runs no guard and cannot change the action. If it fails, a warning is logged, the kind goes
        /// in <see cref="DecisionTelemetry.RefusalLineError"/>, and the decision stands with an empty
        /// statement. Cancelling during it cancels the decision, as at any other point.
        /// </para>
        /// <para>
        /// <see cref="Memory"/> is recalled while the request is prepared, into
        /// <see cref="DecisionRequest.History"/>, and so fails as preparing it does, including on a
        /// history that is not whole exchanges. The decision is remembered just before it is
        /// returned, as the guards left it, never as the model answered: whitespace or extra fields
        /// in the reply are not remembered, and neither is an action a guard stopped, nor its
        /// statement: the history holds the line actually said, or an empty one. A pipeline
        /// error or a cancelled call remembers nothing; a <see cref="ActionRegistry.None"/>
        /// decision is remembered, because it happened. If remembering throws, the warning is
        /// logged and the decision still returned. Remembering happens on the main thread, even
        /// when the provider answered on another. All of this is under
        /// <see cref="Agenerela.MemoryCommit.OnDecide"/>, the default; under
        /// <see cref="Agenerela.MemoryCommit.OnExecute"/> the same decision waits on its result until the game
        /// settles it (<see cref="MemoryCommit"/>, DR-018).
        /// </para>
        /// <para>
        /// <see cref="DecideOptions.Correlation"/> is on every context this call makes and on the
        /// result, pipeline errors included, and never reaches the provider. So is
        /// <see cref="DecideOptions.Chain"/>, recorded in the telemetry instead (#190, G4).
        /// </para>
        /// <para>
        /// Every result returned is raised on <see cref="DecisionFeed.Recorded"/> just before it is,
        /// pipeline errors included; a cancelled call is not (#166). <see cref="Preview"/> shows the
        /// request this would send, without sending it.
        /// </para>
        /// <para>
        /// Every agent given the same provider instance shares one queue, which sends at most one
        /// request at a time: player-facing ones first, then background ones, each in the order
        /// they were made (<see cref="DecideOptions.Priority"/>, DR-015). Agents on different
        /// provider instances never wait on each other. A failed request frees its place like an
        /// answered one, and nothing is retried.
        /// </para>
        /// <para>
        /// Every request's outcome is reported to the provider's <see cref="ProviderHealth"/>: a
        /// reply marks it up, a provider failure down. With its <see cref="ProviderHealth.BackOff"/>
        /// on, a background request whose turn comes while it is down, before the retry time, is not
        /// sent, and its result has no decision, as <see cref="PipelineErrorKind.ProviderDown"/>.
        /// With a <see cref="Backlog"/>, a call made while the agent is deciding waits for its turn
        /// before any of this, or is dropped or refused, as <see cref="PipelineErrorKind.Superseded"/>
        /// or <see cref="PipelineErrorKind.BacklogFull"/>. None of the three is logged (#190).
        /// </para>
        /// </remarks>
        public Awaitable<DecisionResult> DecideAsync(string stimulus, DecideOptions options = null, CancellationToken ct = default)
        {
            options = Begin(options, out var observations, out string idleExample);
            return Call(Backlog, stimulus, options, idleExample, observations, ct);
        }

        /// <summary>
        /// What <see cref="DecideAsync"/> would send next for <paramref name="stimulus"/>, worked out
        /// now and not sent (#166): the actions offered and those left out, the targets and
        /// observations per source with what each left out, the history, and the request itself.
        /// </summary>
        /// <param name="stimulus">As for <see cref="DecideAsync"/>. Null is previewed as empty.</param>
        /// <param name="options">As for <see cref="DecideAsync"/>. Null uses the defaults.</param>
        /// <returns>
        /// The preview. When preparing the request fails, as a source that throws makes it, its
        /// <see cref="AgentPreview.Request"/> is null and <see cref="AgentPreview.Error"/> holds what
        /// a decision would log, which a preview does not.
        /// </returns>
        /// <exception cref="ArgumentException">The options are a mistake, as for <see cref="DecideAsync"/>.</exception>
        /// <remarks>
        /// <para>
        /// It runs the code <see cref="DecideAsync"/> runs to prepare a request, so the request is the
        /// one a decision made now with the same stimulus and options would send, field for field. It
        /// never calls the provider, never waits in a queue, never touches
        /// <see cref="ProviderHealth"/> or <see cref="Backlog"/>, and never remembers anything.
        /// </para>
        /// <para>
        /// Everything a decision asks still runs, once: every target source, every observation
        /// source, every availability check, and <see cref="IMemoryStrategy.Recall"/>. A source that
        /// costs something, such as one that searches the scene, costs it again for each preview, and
        /// a stateful strategy or source sees the call. Take a preview on the main thread.
        /// </para>
        /// </remarks>
        public AgentPreview Preview(string stimulus = null, DecideOptions options = null)
        {
            options = Begin(options, out var observations, out string idleExample);

            var provider = this.provider;
            var telemetry = Telemetry(provider, options);
            var preview = new AgentPreview(stimulus, observations);
            try
            {
                preview.Request = Prepare(provider, Memory, stimulus, options, idleExample, observations, telemetry, preview, out _, out _);
            }
            catch (Exception e)
            {
                preview.Fail(PipelineErrorKind.RequestPreparation, $"{Who()} could not decide. {PreparationFailed(e)}");
            }

            return preview;
        }

        // A call's inputs, shared by DecideAsync and Preview: the options copied and checked, the
        // call's own observations, and its idle example.
        private DecideOptions Begin(DecideOptions options, out IReadOnlyList<string> observations, out string idleExample)
        {
            // Copied now, so changing the options after the call changes nothing, including what
            // the guards read from them.
            options = options == null ? new DecideOptions() : options.Copy();

            if (options.Choices != null)
            {
                // Built once here only to check them, so a bad list throws at the call (DR-022).
                ChoiceRegistry(options.Choices);
            }

            // Checked here, outside the async body, so the mistake throws at the call rather than
            // becoming a PipelineError.
            if (string.IsNullOrWhiteSpace(options.StimulusLabel))
            {
                throw new ArgumentException(
                    "DecideOptions.StimulusLabel is empty. It labels the stimulus; the default is \"Player\".",
                    nameof(options));
            }

            if (options.MaxListedTargets < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), options.MaxListedTargets,
                    "DecideOptions.MaxListedTargets cannot be negative. 0 lists no targets.");
            }

            if (options.Temperature.HasValue && (!(options.Temperature.Value >= 0f) || float.IsInfinity(options.Temperature.Value)))
            {
                throw new ArgumentOutOfRangeException(nameof(options), options.Temperature,
                    "DecideOptions.Temperature must be 0 or above. Null uses the provider's own.");
            }

            if (options.MaxReplyTokens.HasValue && options.MaxReplyTokens.Value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), options.MaxReplyTokens,
                    "DecideOptions.MaxReplyTokens must be above 0. Null caps nothing.");
            }

            if (!(options.TargetGroundingThreshold >= 0f && options.TargetGroundingThreshold <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(options), options.TargetGroundingThreshold,
                    "DecideOptions.TargetGroundingThreshold must be from 0 to 1. The default is 0.8; 0 never stops a decision.");
            }

            if (!Enum.IsDefined(typeof(LegalTargetListing), options.LegalTargets))
            {
                throw new ArgumentOutOfRangeException(nameof(options), options.LegalTargets,
                    "DecideOptions.LegalTargets is not one of Off, PerTarget or ObservationLine.");
            }

            if (!Enum.IsDefined(typeof(StatementRulesWording), options.StatementRulesWording))
            {
                throw new ArgumentOutOfRangeException(nameof(options), options.StatementRulesWording,
                    "DecideOptions.StatementRulesWording is not one of YourStatement, HowItShouldRead or InYourOwnWords.");
            }

            if (!Enum.IsDefined(typeof(TargetRuleMode), options.TargetRule))
            {
                throw new ArgumentOutOfRangeException(nameof(options), options.TargetRule,
                    "DecideOptions.TargetRule is not one of Auto, On or Off.");
            }

            // Null is the default name (DR-008); any other must be a field the reply can hold.
            options.StatementFieldName = options.StatementFieldName ?? DecisionSchema.StatementFieldName;
            string nameProblem = DecisionSchema.StatementNameProblem(options.StatementFieldName);
            if (nameProblem != null)
            {
                throw new ArgumentException($"DecideOptions.StatementFieldName: {nameProblem}", nameof(options));
            }

            // A list of the context's own, apart from the options' copy a guard may read. Blank
            // lines are not something the agent knows, so they take no place under the cap.
            // The optional lines after the rest, as more of the call's own, so a budget's trim takes
            // them from the end (#151).
            var lines = NotBlank(options.Observations);
            lines.AddRange(NotBlank(options.OptionalObservations));
            observations = new ReadOnlyCollection<string>(lines);
            idleExample = options.IdleExampleStimulus ?? IdleExampleStimulus ?? (profile != null ? profile.IdleExampleStimulus : null);

            // Its statement is looked up the same way, but never from further down than the stimulus
            // came from, so a profile's is never attached to a line the call or the agent supplied
            // (#190, G14). Kept on the call's own copy of the options, which Decide reads.
            if (options.IdleExampleStimulus == null)
            {
                options.IdleExampleStatement = options.IdleExampleStatement ?? IdleExampleStatement;
                if (IdleExampleStimulus == null && profile != null)
                {
                    options.IdleExampleStatement = options.IdleExampleStatement ?? profile.IdleExampleStatement;
                }
            }

            return options;
        }

        /// <summary>
        /// Carries out a decision: checks it again against the agent as it is now, then runs the
        /// bound handler. Returns whether the decision was carried out. The overload with an
        /// <see cref="ActionResult"/> also says what that did.
        /// </summary>
        /// <returns>
        /// True when the handler ran, or when the decision was <see cref="ActionRegistry.None"/>,
        /// which runs no handler: a decision a guard rewrote to <c>none</c> included. False, with no
        /// handler run, for a result with no decision (a pipeline error, already logged), for one a
        /// guard rejected inside <see cref="DecideAsync"/> (already logged), and for a decision the
        /// check refuses, logged as a warning saying why. False too when the handler ran and
        /// reported <see cref="ExecutionStatus.Failed"/> (DR-018), which only a handler that reports
        /// a result can, so a handler written before it never makes this false.
        /// </returns>
        /// <remarks>
        /// <para>
        /// The check (hard rule 5) is <see cref="SchemaLegalityGuard"/>, run again against the agent
        /// as it is right now: the action is registered; the target is registered, or is
        /// <see cref="TargetRegistry.NoTarget"/>; an action that needs a target got a real one; and
        /// the action is available, recomputed here rather than taken from the request it was
        /// chosen from. The targets are resolved again for it, so one a source no longer offers is
        /// refused. <see cref="TargetCategoryGuard"/> runs again after it (DR-020), then
        /// <see cref="TargetAvailabilityGuard"/>, which asks a per-target check
        /// (<see cref="ITargetAvailability"/>) again and refuses a pair gone stale with the check's
        /// reason in the <see cref="ActionResult"/> (#190 LV #19). No other guard
        /// runs again: grounding judged the reply, which this call does not have. A refusal is added to the result's telemetry, as
        /// <c>"SchemaLegalityGuard@Execute"</c> in <see cref="DecisionTelemetry.GuardsFired"/>, with
        /// <see cref="DecisionTelemetry.Verdict"/> and <see cref="DecisionTelemetry.GuardReason"/>;
        /// <see cref="DecisionResult.Verdict"/> stays what <see cref="DecideAsync"/> made it.
        /// </para>
        /// <para>
        /// A refusal returns false rather than throwing: the provider is untrusted, so an answer to
        /// refuse is an expected event, not a mistake in the calling code. Exceptions thrown by the
        /// developer's own code, a handler, an availability check or a target source, propagate.
        /// The handler gets a context built now, holding the current state and targets and the
        /// decision's <see cref="DecisionResult.Correlation"/>; it has no stimulus or observations,
        /// which were the inputs to deciding, not to acting.
        /// </para>
        /// <para>
        /// <b>Extension point: the Guards research area (#138).</b> The re-check here is the one place
        /// a rule is checked at the moment of acting. A guard that must hold then, rather than when
        /// the model answered, would run beside it; until one does, such a rule belongs in the
        /// handler, which can now say so with <see cref="ActionResult.Failed"/>.
        /// </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
        public bool Execute(DecisionResult result)
        {
            return Execute(result, out _);
        }

        /// <summary>
        /// Carries out a decision as <see cref="Execute(DecisionResult)"/> does, and says what that did
        /// (DR-018): whether a handler ran, whether it did what was asked, why not, and what it made.
        /// </summary>
        /// <param name="result">The decision, as <see cref="DecideAsync"/> returned it.</param>
        /// <param name="outcome">
        /// <see cref="ExecutionStatus.Done"/> or <see cref="ExecutionStatus.Failed"/> as the handler
        /// reported it, through <see cref="IActionHandlerWithResult"/>, a
        /// <see cref="DelegateActionHandler.WithResult"/> function or an <c>[AgentAction]</c> method
        /// returning <see cref="ActionResult"/>; <see cref="ExecutionStatus.Done"/> for any other
        /// handler that returns. <see cref="ExecutionStatus.NoAction"/> for <c>none</c>, and
        /// <see cref="ExecutionStatus.Refused"/>, with the reason, whenever
        /// <see cref="Execute(DecisionResult)"/> would return false without running a handler.
        /// </param>
        /// <returns><paramref name="outcome"/>'s <see cref="ActionResult.Succeeded"/>, which is what <see cref="Execute(DecisionResult)"/> returns.</returns>
        /// <remarks>
        /// <para>
        /// Everything <see cref="Execute(DecisionResult)"/> says holds here: the re-check, what is
        /// logged, the context the handler gets, and that exceptions propagate. A handler that
        /// throws leaves no outcome, since the call throws, and records nothing.
        /// </para>
        /// <para>
        /// The status and reason are written to the result's telemetry, in
        /// <see cref="DecisionTelemetry.Execution"/> and <see cref="DecisionTelemetry.ExecutionReason"/>,
        /// each call replacing the last's; the payload is not, being the game's own object. A
        /// <see cref="ExecutionStatus.Failed"/> is the game's own answer, so it is not logged.
        /// </para>
        /// <para>
        /// Under <see cref="Agenerela.MemoryCommit.OnExecute"/>, a decision this agent made and this call carries
        /// out is remembered now, once, however often it is executed. One it does not carry out
        /// stays waiting for <see cref="Commit"/> or <see cref="Discard"/>. A memory that throws is
        /// logged as a warning, and the decision still counts as carried out.
        /// </para>
        /// <para>
        /// Each call that returns, refusals included, is raised on <see cref="DecisionFeed.Recorded"/>
        /// as <see cref="DecisionStage.Executed"/>, with <paramref name="outcome"/> (#166). One whose
        /// handler throws is not.
        /// </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
        public bool Execute(DecisionResult result, out ActionResult outcome)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            outcome = CarryOut(result);
            result.Telemetry.Execution = outcome.Status;
            result.Telemetry.ExecutionReason = outcome.Reason;

            // What came of it, should the game commit it anyway (#216 item 3), unless the game said:
            // a failure's reason, replaced by a later failure's and dropped when a retry succeeds.
            // Only for this agent's own decision, still waiting.
            var held = result.Pending;
            if (held != null && !held.Settled && held.Owner == holder && (held.Outcome == null || held.OutcomeFromExecute))
            {
                held.Outcome = outcome.Succeeded ? null : outcome.Reason;
                held.OutcomeFromExecute = held.Outcome != null;
            }

            if (outcome.Succeeded)
            {
                Settle(result, remember: true);
            }

            // Last, so a subscriber reads the telemetry and memory as this call left them (#166).
            DecisionFeed.RaiseExecuted(this, result, outcome);
            return outcome.Succeeded;
        }

        /// <summary>
        /// Remembers a decision held back by <see cref="Agenerela.MemoryCommit.OnExecute"/>, as it would have
        /// been remembered on deciding. For a decision the game acted on without
        /// <see cref="Execute(DecisionResult)"/> carrying it out: a line shown although the handler
        /// failed, say. Returns whether it was waiting; false when it was already settled, was
        /// dropped by a <see cref="Reset"/> since, or was never held, because it was made under
        /// <see cref="Agenerela.MemoryCommit.OnDecide"/>, with no memory, or is a pipeline error.
        /// </summary>
        /// <remarks>
        /// A memory that throws is logged as a warning, and the decision is settled all the same, so
        /// it is never remembered twice.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="result"/> was decided by another agent.</exception>
        public bool Commit(DecisionResult result)
        {
            CheckOwnHeld(result);
            return Settle(result, remember: true);
        }

        /// <summary>
        /// Settles a decision held back by <see cref="Agenerela.MemoryCommit.OnExecute"/> without remembering it,
        /// so that a later <see cref="Execute(DecisionResult)"/> or <see cref="Commit"/> does not
        /// either: a reply the game drops as stale. Returns whether it was waiting, as
        /// <see cref="Commit"/> does.
        /// </summary>
        /// <remarks>
        /// Not needed for a result the game simply drops: one never settled is never remembered.
        /// This is for one that might still reach <see cref="Execute(DecisionResult)"/>.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="result"/> was decided by another agent.</exception>
        public bool Discard(DecisionResult result)
        {
            CheckOwnHeld(result);
            return Settle(result, remember: false);
        }

        /// <summary>
        /// Says what came of a decision this agent made, in the game's own words, for a memory that
        /// keeps outcomes (<see cref="IRemembersOutcomes"/>, #216 item 3): <c>"took fenmark from orsk
        /// (34 against 21); lost 6"</c>. Replaces an outcome set before; null or blank clears it.
        /// Returns whether a memory holds the decision, or will once it is settled.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Any time after <see cref="DecideAsync"/> returns, for as long as the memory holds the
        /// decision, because an outcome is often known only after the handler has run, or later in
        /// the turn: a battle resolves after every move has landed. A decision still held by
        /// <see cref="Agenerela.MemoryCommit.OnExecute"/> keeps the line until it is remembered, and
        /// hands it over then; a later call amends it in the memory. One already remembered, under
        /// <see cref="Agenerela.MemoryCommit.OnDecide"/> or once settled, is amended in
        /// <see cref="Memory"/> as it is now.
        /// </para>
        /// <para>
        /// False, changing nothing, for a result with no decision, one discarded or dropped by a
        /// <see cref="Reset"/>, one the memory has forgotten, and whenever <see cref="Memory"/> does
        /// not implement <see cref="IRemembersOutcomes"/>. <see cref="RollingHistory"/> does, and sends
        /// the line only when its <see cref="RollingHistory.Remembers"/> is
        /// <see cref="RememberedDecision.MoveAndOutcome"/>, so setting one changes no prompt by default.
        /// </para>
        /// <para>
        /// When <see cref="Execute(DecisionResult, out ActionResult)"/> does not carry a held decision
        /// out, the refusal's or failure's <see cref="ActionResult.Reason"/> becomes its outcome,
        /// unless the game set one, so a game that commits it anyway remembers why it failed. A later
        /// failure replaces that reason, and a retry that succeeds drops it; the game's own line stays. A
        /// memory that throws is logged as a warning, and the call returns false.
        /// </para>
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="result"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="result"/> is held for another agent.</exception>
        public bool SetOutcome(DecisionResult result, string outcome)
        {
            CheckOwnHeld(result);
            if (result.Decision == null)
            {
                return false;
            }

            string line = string.IsNullOrWhiteSpace(outcome) ? null : outcome;
            var pending = result.Pending;
            if (pending != null && !pending.Settled)
            {
                if (pending.Reset.IsCancellationRequested || !(pending.Memory is IRemembersOutcomes))
                {
                    return false;
                }

                pending.Outcome = line;
                pending.OutcomeFromExecute = false;
                return true;
            }

            return Amend(Memory, result, line);
        }

        /// <summary>
        /// Starts this agent afresh without destroying it (#190, G12): cancels every decision it has
        /// under way or waiting, drops each decision held for <see cref="Agenerela.MemoryCommit.OnExecute"/>,
        /// and clears <see cref="Memory"/>. Other agents' decisions, on the same provider or not, are
        /// never touched.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <b>Cancelling.</b> Every call made before the reset ends cancelled: awaiting it throws
        /// <see cref="OperationCanceledException"/>, as if the caller had cancelled it. The
        /// exception's token is the agent's own rather than the caller's, so a caller tells a reset
        /// from its own cancellation by its own token not being cancelled. A call waiting in
        /// <see cref="Backlog"/> or in the provider's queue leaves it at once and is never sent,
        /// and the requests behind it move up. One with the provider is stopped through the token
        /// the provider was given, as a caller's cancellation stops it, so it ends when the provider
        /// honours that; Ollama aborts the request at once. Until it ends, <see cref="IsDeciding"/>
        /// stays true, and with a <see cref="Backlog"/> the next call waits for it. A call made after
        /// the reset is not cancelled, even one made by a cancelled caller resuming before
        /// <see cref="Reset"/> returns.
        /// </para>
        /// <para>
        /// <b>Held decisions.</b> A decision held for <see cref="Agenerela.MemoryCommit.OnExecute"/>
        /// before the reset is never remembered: <see cref="Commit"/> and <see cref="Discard"/>
        /// return false for it, as for one already settled. <see cref="Execute(DecisionResult)"/>
        /// still carries it out, re-check and all, as it would any decision, and remembers nothing.
        /// </para>
        /// <para>
        /// <b>Memory.</b> Cleared through <see cref="IClearableMemory"/>, which
        /// <see cref="RollingHistory"/> implements. A strategy without it keeps what it holds, and a
        /// warning says so: implement the interface, or give <see cref="Memory"/> a new instance after
        /// the reset. A memory two agents share is cleared for both. Null has nothing to clear.
        /// </para>
        /// <para>
        /// Everything else stays as it is: the identity, provider, actions, targets, sources, guards,
        /// <see cref="State"/>, <see cref="Backlog"/> and <see cref="MemoryCommit"/>, and the
        /// provider's queue and health. Call it on the main thread, as <see cref="DecideAsync"/> is
        /// called.
        /// </para>
        /// </remarks>
        /// <exception cref="Exception">
        /// Whatever the memory's <see cref="IClearableMemory.Clear"/> throws. The decisions are
        /// cancelled and dropped all the same.
        /// </exception>
        public void Reset()
        {
            // Replaced before the old one is cancelled: cancelling resumes cancelled callers right
            // here, and a call one of them makes now belongs to the agent after the reset.
            var ending = resets;
            resets = new CancellationTokenSource();

            bool outer = IsResetting;
            IsResetting = true;
            try
            {
                // Before cancelling, so such a call already recalls the empty memory.
                ClearMemory();
            }
            finally
            {
                try
                {
                    // Never disposed: a call linked to it may still be unwinding, and with no timer or
                    // wait handle there is nothing for disposing to free.
                    ending.Cancel();
                }
                finally
                {
                    IsResetting = outer;
                }
            }
        }

        private void ClearMemory()
        {
            var memory = Memory;
            if (memory == null)
            {
                return;
            }

            if (memory is IClearableMemory clearable)
            {
                clearable.Clear();
                return;
            }

            Debug.LogWarning(
                $"{Who()} was reset, but its memory, a {memory.GetType().Name}, still holds what it remembered: " +
                "it does not implement IClearableMemory. Implement it, or give Agent.Memory a new instance after Reset.");
        }

        // What Execute does with one result, without the bookkeeping around it.
        private ActionResult CarryOut(DecisionResult result)
        {
            var decision = result.Decision;
            if (decision == null || result.Telemetry.Outcome == DecisionOutcome.PipelineError)
            {
                return ActionResult.Refused("There is no decision to carry out: deciding failed with a pipeline error.");
            }

            // Its Decision is none, but the provider broke the contract, and DecideAsync said so.
            if (result.Verdict.HasValue && result.Verdict.Value.Kind == GuardVerdictKind.Reject)
            {
                var rejected = result.Verdict.Value;
                return ActionResult.Refused($"{rejected.Guard} rejected the model's answer inside DecideAsync: {rejected.Reason}");
            }

            if (decision.ActionId == ActionRegistry.None)
            {
                return ActionResult.NoAction();
            }

            // A choice the call offered: the game acts on the id, and there is no handler (DR-022).
            if (result.FromChoices)
            {
                return ActionResult.Done();
            }

            var verdict = Recheck(result, "@Execute", out var ctx);
            if (verdict.Kind != GuardVerdictKind.Pass)
            {
                Refuse(decision, verdict.Reason);
                return ActionResult.Refused(verdict.Reason, verdict.AvailabilityReason);
            }

            ctx.Actions.TryGet(decision.ActionId, out _, out var handler);
            if (handler is IActionHandlerWithResult reporting)
            {
                return ActionResult.FromHandler(reporting.ExecuteWithResult(ctx, decision));
            }

            handler.Execute(ctx, decision);
            return ActionResult.Done();
        }

        // Execute's re-check of a real decision, against the agent as it is now, with no handler run:
        // the verdict, recorded in the result's telemetry under suffix, and the context it built.
        // Proposals.Hold asks it too (#244 item 6), so a card is never made for a decision Execute
        // would already refuse. Throws what the developer's availability checks and target sources throw.
        internal GuardVerdict Recheck(DecisionResult result, string suffix, out AgentContext ctx)
        {
            // No dropped targets to fill: this Collect overwrites a source's Dropped, but the result
            // already holds its own copy from the decision.
            ctx = Snapshot("", Array.Empty<string>(), dropped: null, result.Correlation);

            // The choices were the call's, not the agent's, so there is nothing of now to check them against (DR-022).
            if (result.FromChoices)
            {
                return GuardVerdict.Pass;
            }

            // No request and no reply: only the agent as it is now. The options are the defaults
            // with the call's correlation, and no guard that runs here reads them.
            // Availability is asked once, by the first guard that needs it, and the input keeps the
            // answer, so the legality check and the per-target guard read the same one.
            var input = new GuardInput(ctx, null, null, result.Decision, new DecideOptions { Correlation = result.Correlation }, result.Telemetry);
            return GuardPipeline.Run(ExecuteGuards, input, suffix);
        }

        internal void CheckOwnHeld(DecisionResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (result.Pending != null && result.Pending.Owner != holder)
            {
                throw new ArgumentException(
                    $"This decision was made by {result.Pending.OwnerName}, so only that agent can settle it.",
                    nameof(result));
            }
        }

        // The decision a result holds back from this agent's memory, remembered or dropped, once.
        // Nothing for a result held for another agent: Execute may carry out another agent's
        // decision, but its memory is that agent's to settle. One held across a reset of this agent
        // was dropped by it (G12): settled here unremembered, and no longer waiting.
        private bool Settle(DecisionResult result, bool remember)
        {
            var pending = result.Pending;
            if (pending == null || pending.Settled || pending.Owner != holder)
            {
                return false;
            }

            var memory = pending.Memory;
            var ctx = pending.Context;
            var request = pending.Request;
            bool dropped = pending.Reset.IsCancellationRequested;

            // Before remembering, so a memory that settles it again from inside Remember cannot
            // remember it twice.
            pending.Settle();

            if (remember && !dropped)
            {
                Remember(memory, ctx, request, result);
                if (pending.Outcome != null)
                {
                    Amend(memory, result, pending.Outcome);
                }
            }

            return !dropped;
        }

        // An outcome into the memory that holds the decision, if it keeps outcomes (#216 item 3).
        private bool Amend(IMemoryStrategy memory, DecisionResult result, string outcome)
        {
            if (!(memory is IRemembersOutcomes outcomes))
            {
                return false;
            }

            try
            {
                return outcomes.SetOutcome(result, outcome);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{Who()}'s memory could not keep a decision's outcome. {e.GetType().Name}: {e.Message}");
                return false;
            }
        }

        // The decision was made; a memory that cannot record it does not undo it.
        private void Remember(IMemoryStrategy memory, AgentContext ctx, DecisionRequest request, DecisionResult result)
        {
            try
            {
                memory.Remember(ctx, request, result);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{Who()} decided, but its memory could not remember it. {e.GetType().Name}: {e.Message}");
            }
        }

        // One call as its caller sees it (G12). The caller's token and the agent's reset are linked
        // into the one token the rest of the call uses, so the queues and the provider stop it for
        // either, as they always stopped it for the caller's. A cancellation then names the caller's
        // own token when the caller cancelled, as it always did, and the reset's when a reset did.
        private async Awaitable<DecisionResult> Call(
            DecisionBacklog backlog, string stimulus, DecideOptions call, string idleExample,
            IReadOnlyList<string> observations, CancellationToken caller)
        {
            caller.ThrowIfCancellationRequested();

            var reset = resets.Token;
            var linked = caller.CanBeCanceled ? CancellationTokenSource.CreateLinkedTokenSource(caller, reset) : null;
            try
            {
                var result = await InTurn(backlog, stimulus, call, idleExample, observations, linked?.Token ?? reset, reset);

                // Ending a call hands its backlog turn to the next, which may run on the spot and
                // reset the agent from a guard before this result reaches the caller: then this call
                // is a reset one too, and must not hand back a decision from before it.
                reset.ThrowIfCancellationRequested();

                // Here, where every result passes and no cancelled call does (#166).
                DecisionFeed.RaiseDecided(this, result);
                return result;
            }
            catch (OperationCanceledException e) when (!caller.IsCancellationRequested && reset.IsCancellationRequested)
            {
                throw new OperationCanceledException($"{Who()} was reset, which cancelled this decision.", e, reset);
            }
            catch (OperationCanceledException e) when (caller.IsCancellationRequested && e.CancellationToken != caller)
            {
                throw new OperationCanceledException(e.Message, e, caller);
            }
            finally
            {
                // Only once the call has ended, so the provider is done with the token.
                linked?.Dispose();
            }
        }

        // A reset cancels the call's token in a callback, and while Reset runs, another call that
        // ends can hand this one a turn before that callback comes. So each place where a call is
        // about to go further checks the reset itself too, and a reset call is never sent.
        private static void ThrowIfCancelled(CancellationToken ct, CancellationToken reset)
        {
            ct.ThrowIfCancellationRequested();
            reset.ThrowIfCancellationRequested();
        }

        // One call: with a backlog, its turn among this agent's calls first (G5), then the decision.
        // Counted as under way from the start of the decision to its result.
        private async Awaitable<DecisionResult> InTurn(
            DecisionBacklog backlog, string stimulus, DecideOptions call, string idleExample,
            IReadOnlyList<string> observations, CancellationToken ct, CancellationToken reset)
        {
            ct.ThrowIfCancellationRequested();

            RequestScheduler.Ticket turn = null;
            float waitedSeconds = 0f;
            if (backlog != null)
            {
                var waited = System.Diagnostics.Stopwatch.StartNew();
                turn = turns.Enqueue(call.Priority, ct, backlog.Capacity, backlog.WhenFull);
                if (turn == null)
                {
                    return NotSent(Telemetry(provider, call), PipelineErrorKind.BacklogFull,
                        $"{Who()} did not decide: it was deciding already, and its backlog ({backlog}) was full.", call.Correlation);
                }

                // A call whose turn came at once never waited, and records 0, not the time to queue it.
                bool waits = turn.IsQueued;

                try
                {
                    // Cancelled while waiting, the call ends here, as in the provider's queue.
                    await turn.Ready;
                }
                catch (SupersededException)
                {
                    turn.Dispose();
                    var dropped = Telemetry(provider, call);
                    dropped.BacklogWaitSeconds = (float)waited.Elapsed.TotalSeconds;
                    return NotSent(dropped, PipelineErrorKind.Superseded,
                        $"{Who()} did not decide: a newer call took this one's place in its backlog ({backlog}).", call.Correlation);
                }
                catch
                {
                    turn.Dispose();
                    throw;
                }

                // The turn comes on whichever thread ended the decision before it.
                await Awaitable.MainThreadAsync();
                waitedSeconds = waits ? (float)waited.Elapsed.TotalSeconds : 0f;
            }

            Interlocked.Increment(ref deciding);
            try
            {
                // Its turn came just as the caller cancelled, or the agent was reset: still never prepared.
                ThrowIfCancelled(ct, reset);
                return await Decide(stimulus, call, idleExample, observations, waitedSeconds, ct, reset);
            }
            finally
            {
                Interlocked.Decrement(ref deciding);

                // The next call's turn, which may run it right here.
                turn?.Dispose();
            }
        }

        private async Awaitable<DecisionResult> Decide(
            string stimulus, DecideOptions call, string idleExample, IReadOnlyList<string> observations,
            float backlogWaitSeconds, CancellationToken ct, CancellationToken reset)
        {
            ct.ThrowIfCancellationRequested();

            // Once, so the whole decision, its refusal line included, is on one provider even if
            // Provider is set meanwhile (DR-019).
            var provider = this.provider;
            var priority = call.Priority;
            var memory = Memory;
            var commit = MemoryCommit;
            var telemetry = Telemetry(provider, call);
            telemetry.BacklogWaitSeconds = backlogWaitSeconds;

            AgentContext ctx;
            AvailabilityAnswer availability;
            DecisionRequest request;
            try
            {
                request = Prepare(provider, memory, stimulus, call, idleExample, observations, telemetry, null, out ctx, out availability);
            }
            catch (Exception e)
            {
                return Failed(telemetry, PipelineErrorKind.RequestPreparation, PreparationFailed(e), call.Correlation);
            }

            var sent = await Send(provider, request, priority, ct, reset);
            telemetry.QueuedAhead = sent.QueuedAhead;
            telemetry.QueueWaitSeconds = sent.QueueWaitSeconds;
            telemetry.LatencySeconds = sent.Seconds;
            RecordRetries(telemetry, sent);

            if (sent.HeldBack != null)
            {
                return NotSent(telemetry, PipelineErrorKind.ProviderDown, $"{Who()} did not decide. {sent.HeldBack}", call.Correlation);
            }

            if (sent.Failure != null)
            {
                return Failed(telemetry, KindOf(sent.Failure), $"The provider failed. {sent.Failure.GetType().Name}: {sent.Failure.Message}", call.Correlation, request);
            }

            var reply = sent.Reply;
            if (reply == null)
            {
                return Failed(telemetry, PipelineErrorKind.ProviderFailed, "The provider returned no result.", call.Correlation, request);
            }

            telemetry.Model = reply.Model ?? "";
            telemetry.PromptTokens = reply.PromptTokens;
            telemetry.CompletionTokens = reply.CompletionTokens;
            JudgeBudget(telemetry);

            if (!DecisionParser.TryParse(reply.Text, request.Schema, out var decision, out string problem, out bool orderLost))
            {
                return Failed(telemetry, PipelineErrorKind.UnreadableReply, $"{problem} The reply was: {Excerpt(reply.Text)}", call.Correlation, request, reply);
            }

            // Before the guards, so neither they nor a handler see a target the action never takes
            // (#244 item 2). The model's own answer stays in ModelDecision.
            telemetry.OrderLost = orderLost;
            var answered = decision;
            decision = DropStrayTarget(decision, ctx, request, telemetry);
            decision = DefaultArguments(decision, ctx, request, telemetry);

            var result = Guard(new GuardInput(ctx, request, reply, decision, call, telemetry) { AvailabilityAnswer = availability }, answered);
            if (result.Decision != null)
            {
                foreach (var argument in result.Decision.Arguments)
                {
                    telemetry.Arguments[argument.Key] = argument.Value;
                }
            }

            if (result.Verdict.HasValue)
            {
                result = await SayWhatWasStopped(provider, result, ctx, request, call, ct, reset);
            }

            // A reset from inside this decision, by a guard or RefusalStatement, cancels it as any
            // other reset does, so it is never remembered into the memory just cleared (G12).
            reset.ThrowIfCancellationRequested();

            result.FromChoices = call.Choices != null;

            // After the guards and the line, so what is remembered is what the agent will do and
            // say (§2.9, rule 1). A guard that failed left no decision, and a pipeline error
            // remembers nothing. Under OnExecute it waits on the result for the game to settle it
            // (DR-018), with what remembering it now would have used.
            if (memory != null && result.Decision != null)
            {
                if (commit == MemoryCommit.OnExecute)
                {
                    result.Pending = new PendingMemory(holder, Who(), memory, ctx, request, reset);
                }
                else
                {
                    Remember(memory, ctx, request, result);
                }
            }

            return result;
        }

        // The request a decision sends, and the one Preview shows: one method, so the two cannot
        // drift (#166). Telemetry gets what a decision records of preparing it. With seen, a preview
        // also gets what each part offered and left out, gathered as it goes, so a failure keeps
        // what came before it. Throws what failing to prepare it throws.
        private DecisionRequest Prepare(
            ILLMProvider provider, IMemoryStrategy memory, string stimulus, DecideOptions call, string idleExample,
            IReadOnlyList<string> observations, DecisionTelemetry telemetry, AgentPreview seen, out AgentContext ctx,
            out AvailabilityAnswer availability)
        {
            ctx = Observe(Snapshot(stimulus, observations, telemetry.TargetsDropped, call.Correlation, seen), telemetry.ObservationsDropped, seen);
            if (call.Choices != null)
            {
                // The call's choices in place of the agent's actions, and no targets (DR-022).
                ctx = new AgentContext(ctx.Identity, ctx.Stimulus, ctx.Observations, ctx.State, new TargetRegistry(),
                    ChoiceRegistry(call.Choices), ctx.Correlation);
                foreach (var choice in call.Choices)
                {
                    if (choice.Available.IsAvailable)
                    {
                        telemetry.ChoicesOffered.Add(choice.Id);
                    }
                    else
                    {
                        telemetry.ChoicesUnavailable.Add(new UnavailableChoice(choice.Id, choice.Available.Reason));
                    }
                }
            }

            if (seen != null)
            {
                seen.Context = ctx;
            }

            var options = new PromptOptions
            {
                StimulusLabel = call.StimulusLabel,
                IdleExampleStimulus = idleExample,
                TargetRule = WantsTargetRule(call, provider),
                // A choice's words reach a local model only through the list (DR-022).
                ListActionsAndTargets = call.ListActionsAndTargets || call.Choices != null,
                MaxListedTargets = call.MaxListedTargets,
                LegalTargets = call.LegalTargets,
                StatementRulesWording = call.StatementRulesWording,
                ClaimRule = call.StimulusIsClaim,
                CounterExamples = call.CounterExamples,
                AddedExamples = call.AddedExamples == null ? null : new List<FewShotExample>(call.AddedExamples),
                IdleExampleStatement = call.IdleExampleStatement,
                // A call that asks for no statement shows none in its examples either (#266).
                ExampleStatements = call.ExampleStatements && call.AskForStatement,
                StatementFieldName = call.StatementFieldName,
                ExampleTargetFallback = call.ExampleTargetFallback,
                ExampleObservations = call.ExampleObservations,
                Stimulus = stimulus,
                // Observe keeps the call's own lines last in ctx, after every source's.
                ObservationPlacement = call.ObservationPlacement,
                CallObservationCount = observations.Count,
            };

            // Asked once, so the action enum, the pairs, the examples, the telemetry and the
            // per-target guard come from one answer even when an availability check is not a pure
            // function of the context, such as a cooldown.
            availability = ActionAvailability.Evaluate(ctx);
            telemetry.TargetsUnavailable.AddRange(availability.Unavailable);
            telemetry.ValuesUnavailable.AddRange(availability.UnavailableValues);
            var offered = availability.Offered;
            var available = offered;
            bool paired = call.PairTargetsWithActions;
            var takeable = DecisionSchema.Takeable(available, ctx.Targets, availability);

            // An action with a parameter is offered only in the paired schema, and its values reach
            // a local model only through the prompt's list, as a choice's words do (DR-023). Decided
            // here once, from the actions pairing can offer, and passed to the schema: an action
            // with a parameter and no target it can take now is left out, never given an empty branch.
            bool parameters = DecisionSchema.DeclaresParameters(takeable);
            if (parameters)
            {
                paired = true;
                options.ListActionsAndTargets = true;
            }

            if (paired || call.LegalTargets != LegalTargetListing.Off || DecisionSchema.DeclaresParameters(offered))
            {
                // No example for an action the paired schema cannot offer (DR-020), and none offered
                // at all when the prompt names the pairs and it has no legal target (#151).
                available = takeable;
            }

            seen?.SetActions(ctx, call.Choices != null ? ctx.Actions.Definitions : Definitions(), availability, available);

            // A safety net behind the checks at setup, and the only check for a call that asks for
            // pairing itself: a provider that says it cannot take a paired schema is never sent one.
            if (paired && provider.Capabilities != null && !provider.Capabilities.SupportsPairedSchema &&
                (ctx.Targets.Count > 0 || parameters))
            {
                throw new InvalidOperationException(
                    $"The provider '{provider.Name}' says it cannot take a paired schema (ProviderCapabilities.SupportsPairedSchema), " +
                    "and this call needs one: it asked for PairTargetsWithActions, or offers an action that declares a parameter.");
            }

            // A parameter named like the statement would be two fields of one name in the reply.
            if (call.StatementFieldName != DecisionSchema.StatementFieldName)
            {
                foreach (var definition in available)
                {
                    if (!definition.DeclaresParameters) continue;
                    foreach (var parameter in definition.Parameters)
                    {
                        if (parameter.Name == call.StatementFieldName)
                        {
                            throw new InvalidOperationException(
                                $"DecideOptions.StatementFieldName is '{call.StatementFieldName}', which action '{definition.Id}' " +
                                "declares as a parameter. Name the statement otherwise for this call.");
                        }
                    }
                }
            }

            var schema = DecisionSchema.Build(ctx, available, paired, availability, call.AskForStatement, call.StatementFieldName);
            string fewShot = FewShotBuilder.Build(available, ctx.Targets, options, availability);

            var history = Recall(memory, ctx, telemetry);
            if (seen != null)
            {
                seen.Memory = memory;
                // A copy, as the request's is: a strategy may hand out the list it keeps, and add to
                // it on remembering.
                seen.History = history == null ? null : new ReadOnlyCollection<string>(new List<string>(history));
                seen.HistoryTurnsDropped = telemetry.HistoryTurnsDropped;
                seen.HistoryTurnsForgotten = telemetry.HistoryTurnsForgotten;
            }

            var request = Fit(BudgetFor(call), call, ctx, schema, fewShot, history, options, availability, telemetry, out ctx, out history);
            if (seen != null && telemetry.PromptTrims.Count > 0)
            {
                seen.Context = ctx;
                seen.History = history == null ? null : new ReadOnlyCollection<string>(new List<string>(history));
                seen.HistoryTurnsDropped = telemetry.HistoryTurnsDropped;
            }

            seen?.SetUnlisted(telemetry.TargetsUnlisted);
            request.AgentId = Id;
            request.Temperature = call.Temperature;
            request.Seed = call.Seed;
            request.MaxReplyTokens = call.MaxReplyTokens;
            telemetry.TargetRuleSent = PromptBuilder.SendsTargetRule(schema, options);
            return request;
        }

        // Whether the prompt asks for the target rule (#107). Auto is the rule as it was before the
        // switch: the guard's fallback, sent only where the guard has no probabilities to read.
        // PromptBuilder still adds no line when the schema has no target field.
        private static bool WantsTargetRule(DecideOptions call, ILLMProvider provider)
        {
            switch (call.TargetRule)
            {
                case TargetRuleMode.On:
                    return true;
                case TargetRuleMode.Off:
                    return false;
                default:
                    return call.CheckTarget && provider.Capabilities?.ReportsTokenProbabilities != true;
            }
        }

        // The budget a call is measured against: its own, else the agent's; null for none, None included.
        private PromptBudget BudgetFor(DecideOptions call)
        {
            var budget = call.PromptBudget ?? PromptBudget;
            return budget != null && budget.IsSet ? budget : null;
        }

        // The request, built, then trimmed to the budget as its trims allow, in their order, one step
        // at a time while the estimate is over (#151). Each trim that left something out is recorded,
        // with what it left out, in the fields that already say so. Without a budget, or under it, the
        // request is built once, as it always was. The context and history come back as the request
        // has them, so the guards, memory and a preview see what was sent.
        private static DecisionRequest Fit(
            PromptBudget budget, DecideOptions call, AgentContext ctx, DecisionSchema schema, string fewShot,
            IReadOnlyList<string> history, PromptOptions options, AvailabilityAnswer availability, DecisionTelemetry telemetry,
            out AgentContext sentCtx, out IReadOnlyList<string> sentHistory)
        {
            DecisionRequest Build(AgentContext c, IReadOnlyList<string> h)
            {
                // Each build lists afresh, so what was unlisted is this request's alone.
                telemetry.TargetsUnlisted.Clear();
                return PromptBuilder.Build(c, schema, fewShot, h, options, availability, telemetry.TargetsUnlisted);
            }

            var request = Build(ctx, history);
            float perToken = budget?.CharsPerToken ?? PromptBudget.DefaultCharsPerToken;
            telemetry.PromptBudget = budget?.Tokens ?? 0;

            if (budget != null)
            {
                bool Over() => PromptBudget.Estimate(request, perToken) > budget.Tokens;

                foreach (var trim in budget.Trims)
                {
                    if (!Over()) break;

                    int left = 0;
                    switch (trim)
                    {
                        case PromptTrim.OptionalObservations:
                        {
                            // The call's optional lines are the last of its own, so the last of the context's.
                            int optional = Math.Min(NotBlank(call.OptionalObservations).Count,
                                Math.Min(options.CallObservationCount, ctx.Observations.Count));
                            while (optional > 0 && Over())
                            {
                                var lines = new List<string>(ctx.Observations);
                                telemetry.ObservationsDropped.Add(lines[lines.Count - 1]);
                                lines.RemoveAt(lines.Count - 1);
                                ctx = new AgentContext(ctx.Identity, ctx.Stimulus, new ReadOnlyCollection<string>(lines),
                                    ctx.State, ctx.Targets, ctx.Actions, ctx.Correlation);
                                options.CallObservationCount--;
                                optional--;
                                left++;
                                request = Build(ctx, history);
                            }

                            if (left > 0) telemetry.PromptTrims.Add($"{trim}: {left} {(left == 1 ? "line" : "lines")}");
                            break;
                        }

                        case PromptTrim.UntakeableTargets:
                        {
                            // Only the flat list names untakeable targets; the legal pairs never do.
                            if (!options.ListActionsAndTargets || options.LegalTargets == LegalTargetListing.PerTarget) break;

                            int before = telemetry.TargetsUnlisted.Count;
                            options.ListTakeableTargetsOnly = true;
                            request = Build(ctx, history);
                            left = telemetry.TargetsUnlisted.Count - before;
                            if (left > 0) telemetry.PromptTrims.Add($"{trim}: {left} {(left == 1 ? "target" : "targets")}");
                            break;
                        }

                        case PromptTrim.History:
                        {
                            while (history != null && history.Count >= 2 && Over())
                            {
                                var kept = new List<string>(history);
                                kept.RemoveRange(0, 2);
                                history = kept;
                                telemetry.HistoryTurnsSent--;
                                telemetry.HistoryTurnsDropped++;
                                left++;
                                request = Build(ctx, history);
                            }

                            if (left > 0) telemetry.PromptTrims.Add($"{trim}: {left} {(left == 1 ? "exchange" : "exchanges")}");
                            break;
                        }
                    }
                }
            }

            telemetry.PromptCharacters = PromptBudget.Characters(request);
            telemetry.PromptTokensEstimated = PromptBudget.Estimate(request, perToken);
            telemetry.OverBudget = budget != null && telemetry.PromptTokensEstimated > budget.Tokens;
            sentCtx = ctx;
            sentHistory = history;
            return request;
        }

        // Once the provider has counted the prompt, its count decides; else the estimate stands. The
        // first decision over the budget warns (#151).
        private void JudgeBudget(DecisionTelemetry telemetry)
        {
            if (telemetry.PromptBudget <= 0)
            {
                return;
            }

            if (telemetry.PromptTokens > 0)
            {
                telemetry.OverBudget = telemetry.PromptTokens > telemetry.PromptBudget;
            }

            if (telemetry.OverBudget && !warnedOverBudget)
            {
                warnedOverBudget = true;
                int tokens = telemetry.PromptTokens > 0 ? telemetry.PromptTokens : telemetry.PromptTokensEstimated;
                string how = telemetry.PromptTokens > 0 ? "as the provider counted it" : "estimated";
                string trims = telemetry.PromptTrims.Count > 0 ? $" after trimming ({string.Join("; ", telemetry.PromptTrims)})" : "";
                Debug.LogWarning($"{Who()}: its prompt was {tokens} tokens, {how}, over its budget of {telemetry.PromptBudget}{trims}. " +
                                 "Later decisions over it are recorded in DecisionTelemetry.OverBudget, without a warning.");
            }
        }

        private static string PreparationFailed(Exception e)
        {
            return $"Preparing the request failed. {e.GetType().Name}: {e.Message}";
        }

        // The guards over one parsed decision: the built-in ones, then Guards. A decision none of
        // them stopped is returned as it is; one they stopped becomes none, beside the model's own.
        // A guard that throws is the developer's code failing, not a refusal: a pipeline error.
        private DecisionResult Guard(GuardInput input, AgentDecision answered)
        {
            string running = null;
            GuardVerdict verdict;
            AgentDecision decision;

            // A copy, so a guard that edits the list while it runs cannot break the loop, and the
            // order recorded is the order run (#172).
            var developer = Guards.ToArray();
            RecordGuardOrder(input.Telemetry, developer);
            try
            {
                // The decision as the guards left it: its statement replaced, if a guard replaced it (#266 item 4).
                verdict = GuardPipeline.Run(AllGuards(developer, name => running = name), input, "", out decision);
            }
            catch (Exception e)
            {
                return Failed(input.Telemetry, PipelineErrorKind.GuardFailed,
                    $"The guard {running} failed. {e.GetType().Name}: {e.Message}", input.Context.Correlation, input.Request, input.Reply);
            }

            if (verdict.Kind == GuardVerdictKind.Pass)
            {
                return new DecisionResult(decision, input.Telemetry, answered, null, input.Request, input.Reply, input.Context.Correlation);
            }

            if (verdict.Kind == GuardVerdictKind.Reject)
            {
                // Once, here: Execute returns false for it without saying so again.
                Debug.LogWarning($"{Who()} will do nothing: {verdict.Guard} rejected '{decision.ActionId}' on '{decision.TargetId}': {verdict.Reason}");
            }

            // Empty, never the model's: it no longer matches what the agent does (#109).
            var none = new AgentDecision(ActionRegistry.None, TargetRegistry.NoTarget, "");
            return new DecisionResult(none, input.Telemetry, answered, verdict, input.Request, input.Reply, input.Context.Correlation);
        }

        // A target named for a registered action that takes none (ActionDefinition.TakesNoTarget)
        // becomes no_target, and telemetry says which was dropped (#244 item 2). Only under a flat
        // schema, whose one target enum lets the model name any target with any action: a paired
        // schema forbade it, so one that comes anyway broke the contract, and SchemaLegalityGuard
        // rejects it as it rejects any pair the grammar forbade.
        private static AgentDecision DropStrayTarget(AgentDecision decision, AgentContext ctx, DecisionRequest request, DecisionTelemetry telemetry)
        {
            if (decision.TargetId == TargetRegistry.NoTarget || request.Schema?.Pairs != null ||
                !ctx.Actions.TryGet(decision.ActionId, out var definition, out _) || !definition.TakesNoTarget)
            {
                return decision;
            }

            telemetry.TargetIgnored = decision.TargetId;
            return decision.WithTarget(TargetRegistry.NoTarget);
        }

        // A parameter the model left out takes its declared default when that default is offered
        // now, and telemetry says which did (DR-023). Only a missing value: one the model wrote is
        // kept as written, offered or not, and one left out with no default stays out, both for
        // SchemaLegalityGuard to judge. The model's own answer stays in ModelDecision.
        private static AgentDecision DefaultArguments(AgentDecision decision, AgentContext ctx, DecisionRequest request, DecisionTelemetry telemetry)
        {
            var asked = DecisionSchema.ParametersOf(request.Schema, decision.ActionId);
            if (asked.Count == 0 || !ctx.Actions.TryGet(decision.ActionId, out var definition, out _))
            {
                return decision;
            }

            List<KeyValuePair<string, string>> arguments = null;
            foreach (var field in asked)
            {
                bool has = decision.TryGetArgument(field.Name, out string value);
                var parameter = definition.ParameterNamed(field.Name);
                if (!has && parameter != null && parameter.HasDefault && (field.AllowedValues == null || Contains(field.AllowedValues, parameter.Default)))
                {
                    value = parameter.Default;
                    has = true;
                    telemetry.ArgumentsDefaulted.Add(field.Name);
                    arguments = arguments ?? new List<KeyValuePair<string, string>>();
                }

                if (has)
                {
                    (arguments = arguments ?? new List<KeyValuePair<string, string>>()).Add(new KeyValuePair<string, string>(field.Name, value));
                }
            }

            return telemetry.ArgumentsDefaulted.Count == 0
                ? decision
                : new AgentDecision(decision.ActionId, decision.TargetId, decision.Statement, arguments);
        }

        private static bool Contains(IReadOnlyList<string> values, string value)
        {
            foreach (string candidate in values)
            {
                if (string.Equals(candidate, value, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        // The stopped decision with what the agent says about it: the developer's line, else the
        // model's when the call asked for one, else as it came, empty. Its request and reply stay
        // the decision's own, never the refusal line's.
        private async Awaitable<DecisionResult> SayWhatWasStopped(
            ILLMProvider provider, DecisionResult stopped, AgentContext ctx, DecisionRequest request, DecideOptions call,
            CancellationToken ct, CancellationToken reset)
        {
            var verdict = stopped.Verdict.Value;

            // A call that asked for no statement gets none here either (#266).
            if (!call.AskForStatement)
            {
                return stopped;
            }

            string line = DevelopersLine(verdict, ctx);
            if (line == null && call.AskForRefusalLine)
            {
                line = await ModelsLine(provider, verdict, ctx, request, call.Priority, stopped.Telemetry, ct, reset);
            }

            if (line == null)
            {
                return stopped;
            }

            var none = new AgentDecision(ActionRegistry.None, TargetRegistry.NoTarget, line);
            return new DecisionResult(none, stopped.Telemetry, stopped.ModelDecision, verdict, stopped.Request, stopped.Reply, stopped.Correlation);
        }

        // RefusalStatement's answer, or null. One that throws is the developer's code failing, but
        // the decision has already been made, so it costs only the line.
        private string DevelopersLine(GuardVerdict verdict, AgentContext ctx)
        {
            var refusalStatement = RefusalStatement;
            if (refusalStatement == null)
            {
                return null;
            }

            try
            {
                return refusalStatement(verdict, ctx);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{Who()} has no line for what {verdict.Guard} stopped: RefusalStatement failed. {e.GetType().Name}: {e.Message}");
                return null;
            }
        }

        // The second request (#109), or null when it gives no line. Its numbers go in fields of
        // their own, so the decision's still mean the decision alone.
        private async Awaitable<string> ModelsLine(
            ILLMProvider provider, GuardVerdict verdict, AgentContext ctx, DecisionRequest decided,
            DecisionPriority priority, DecisionTelemetry telemetry, CancellationToken ct, CancellationToken reset)
        {
            var sent = await Send(provider, PromptBuilder.BuildRefusalLine(decided, ctx, verdict), priority, ct, reset);
            telemetry.RefusalLineSeconds = sent.Seconds;

            if (sent.HeldBack != null)
            {
                // Held back, as the decision would have been: nothing to warn about (#190).
                telemetry.RefusalLineError = PipelineErrorKind.ProviderDown;
                return null;
            }

            if (sent.Failure != null)
            {
                return NoLine(telemetry, KindOf(sent.Failure), $"The provider failed. {sent.Failure.GetType().Name}: {sent.Failure.Message}");
            }

            var reply = sent.Reply;
            if (reply == null)
            {
                return NoLine(telemetry, PipelineErrorKind.ProviderFailed, "The provider returned no result.");
            }

            telemetry.RefusalLinePromptTokens = reply.PromptTokens;
            telemetry.RefusalLineCompletionTokens = reply.CompletionTokens;

            if (!DecisionParser.TryParseStatement(reply.Text, decided.Schema?.StatementName, out string line, out string problem))
            {
                return NoLine(telemetry, PipelineErrorKind.UnreadableReply, $"{problem} The reply was: {Excerpt(reply.Text)}");
            }

            return line;
        }

        private string NoLine(DecisionTelemetry telemetry, PipelineErrorKind kind, string reason)
        {
            telemetry.RefusalLineError = kind;
            Debug.LogWarning($"{Who()} still decided, but has no refusal line. {reason}");
            return null;
        }

        // One request through the provider's queue, shared with every agent on this provider
        // instance (DR-015), ending back on the main thread. A provider's failure is returned for
        // the caller to judge; only cancellation throws. Disposing the ticket frees the slot for the
        // next request, whether the provider answered, failed, was cancelled or was held back. The
        // outcome is reported to the provider's health, which may hold a background request back.
        private async Awaitable<SentRequest> Send(
            ILLMProvider provider, DecisionRequest request, DecisionPriority priority, CancellationToken ct,
            CancellationToken reset)
        {
            var sent = new SentRequest();
            var health = ProviderHealth.For(provider);

            var waited = System.Diagnostics.Stopwatch.StartNew();
            using (var ticket = RequestScheduler.For(provider).Enqueue(priority, ct))
            {
                sent.QueuedAhead = ticket.QueuedAhead;

                // Cancelled while queued, the decision ends here and never reaches the provider.
                await ticket.Ready;

                // The turn comes on whichever thread freed the slot, such as the worker thread a
                // provider of the developer's own answered on, and this code resumes there. Every
                // provider call starts on the main thread, where one built on UnityWebRequest or
                // LLMUnity has to be called. Free when already there. The cancelled path needs no
                // hop: Unity brings the caller of an Awaitable started on the main thread back to it.
                await Awaitable.MainThreadAsync();

                // Its turn came just as the caller cancelled, or the agent was reset: still never sent.
                ThrowIfCancelled(ct, reset);

                // Enqueue to send, the wait for the main thread included, and the latency from the
                // send, so the two cover the whole call between them: Seconds is the provider's time
                // alone and a long queue shows in QueueWaitSeconds instead.
                sent.QueueWaitSeconds = (float)waited.Elapsed.TotalSeconds;

                // Checked at its turn, not when it joined, so a request queued before the provider
                // went down is held back too. Its slot goes straight to the next request.
                if (health.HoldsBack(priority, out string heldBack))
                {
                    sent.HeldBack = heldBack;
                    return sent;
                }

                var clock = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    sent.Reply = await provider.RequestAsync(request, ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception) when (ct.IsCancellationRequested)
                {
                    // A provider that reports the caller's cancellation as some other exception, as an
                    // aborted web request tends to, still ends the call cancelled rather than counting
                    // as a failure.
                    throw new OperationCanceledException(ct);
                }
                catch (Exception e)
                {
                    sent.Failure = e;
                }

                sent.Seconds = (float)clock.Elapsed.TotalSeconds;

                // Recorded before the slot is freed, so the request it goes to is judged by this
                // outcome, on whichever thread the provider answered. Changed waits for the main
                // thread, below.
                sent.HealthChanged = Record(health, sent);
            }

            // Back on the main thread, as for the send: a provider that answered on a worker thread
            // resumed this code there, and the guards and the memory after it are no more
            // thread-safe than the rest of the agent. Free when already there.
            await Awaitable.MainThreadAsync();

            // On the main thread, where a game's handler can touch the scene. Before the check
            // below: a reply arrived, or the provider failed, whatever the caller did meanwhile.
            if (sent.HealthChanged)
            {
                health.RaiseChanged();
            }

            // Also for a provider that finished without noticing the cancellation.
            ct.ThrowIfCancellationRequested();

            return sent;
        }

        // What one sent request says about its provider: any reply means it answered, and a
        // failure is the provider's, since nothing but the provider ran (#190, G1). True when that
        // changed the provider's health.
        private static bool Record(ProviderHealth health, SentRequest sent)
        {
            if (sent.Reply != null)
            {
                return health.RecordReply();
            }

            if (sent.Failure is ProviderException failure)
            {
                return health.RecordFailure(KindOf(failure), failure.Message);
            }

            if (sent.Failure != null)
            {
                return health.RecordFailure(PipelineErrorKind.ProviderFailed, $"{sent.Failure.GetType().Name}: {sent.Failure.Message}");
            }

            return health.RecordFailure(PipelineErrorKind.ProviderFailed, "The provider returned no result.");
        }

        private sealed class SentRequest
        {
            public int QueuedAhead;
            public float QueueWaitSeconds;
            public float Seconds;
            public ProviderResult Reply;
            public Exception Failure;

            // Why ProviderHealth held it back unsent, or null when it was sent.
            public string HeldBack;

            // Whether its outcome changed the provider's health, so Changed is owed.
            public bool HealthChanged;
        }

        // Each guard in the order they run, telling running how to name it just before it does, so
        // a guard that throws is named in the warning.
        private static IEnumerable<IDecisionGuard> AllGuards(IDecisionGuard[] guards, Action<string> running)
        {
            foreach (var guard in BuiltInGuards)
            {
                running($"'{NameOf(guard)}'");
                yield return guard;
            }

            for (int i = 0; i < guards.Length; i++)
            {
                var guard = guards[i];
                if (guard == null)
                {
                    running($"Guards[{i}]");
                    throw new InvalidOperationException($"Guards[{i}] is null.");
                }

                running($"'{NameOf(guard)}' (Guards[{i}])");
                yield return guard;
            }
        }

        // Every guard this decision's pipeline holds, in the order they run, named as GuardsFired
        // names them, so a tool can say which passed and which never ran (#172). A null entry is
        // recorded as "Guards[i]", which is how the pipeline error it causes names it.
        private static void RecordGuardOrder(DecisionTelemetry telemetry, IDecisionGuard[] developer)
        {
            var order = telemetry.GuardOrder;
            order.Clear();
            foreach (var guard in BuiltInGuards)
            {
                order.Add(NameOf(guard));
            }

            for (int i = 0; i < developer.Length; i++)
            {
                order.Add(developer[i] == null ? $"Guards[{i}]" : NameOf(developer[i]));
            }
        }

        // As telemetry records it, or by its type when its Name is blank or itself throws.
        private static string NameOf(IDecisionGuard guard)
        {
            string name;
            try
            {
                name = guard.Name;
            }
            catch (Exception)
            {
                name = null;
            }

            return string.IsNullOrWhiteSpace(name) ? guard.GetType().Name : name;
        }

        // The history for one request, as DecisionRequest.History encodes it: whole exchanges of
        // two entries, none null, or the request is not sent. Counted into the telemetry here.
        private static IReadOnlyList<string> Recall(IMemoryStrategy memory, AgentContext ctx, DecisionTelemetry telemetry)
        {
            if (memory == null)
            {
                return null;
            }

            var history = memory.Recall(ctx) ?? Array.Empty<string>();

            if (history.Count % 2 != 0)
            {
                throw new InvalidOperationException(
                    $"Memory recalled {history.Count} entries. History is whole exchanges, a stimulus then a decision, so the count must be even.");
            }

            for (int i = 0; i < history.Count; i++)
            {
                if (history[i] == null)
                {
                    throw new InvalidOperationException($"Memory recalled a null entry at {i}.");
                }
            }

            telemetry.HistoryTurnsSent = history.Count / 2;
            if (memory is IReportsDroppedTurns reports)
            {
                telemetry.HistoryTurnsDropped = reports.Dropped;
                telemetry.HistoryTurnsForgotten = reports.Forgotten;
            }

            return history;
        }

        // One decision's view of the agent. State is copied, so a context is what the agent knew at
        // one instant. Targets are resolved afresh: the hand-registered ones, then each source's, in
        // order (DR-014). What a source reports dropping is copied into dropped, when given, right
        // after its Collect and before the next source runs, since its list lasts only until then.
        // A preview, when seen is given, gets each source's own share (#166).
        // The registry a choice call offers (DR-022): one action per choice, taking no target, whose
        // availability is the choice's own and whose handler does nothing. ActionRegistry's checks are
        // the choices' checks, reworded for the option they came from.
        private static ActionRegistry ChoiceRegistry(IList<Choice> choices)
        {
            if (choices.Count == 0)
            {
                throw new ArgumentException(
                    "DecideOptions.Choices is empty: there is nothing to choose. Leave it null to offer the agent's actions.", "options");
            }

            var registry = new ActionRegistry();
            for (int i = 0; i < choices.Count; i++)
            {
                var choice = choices[i];
                if (choice == null)
                {
                    throw new ArgumentException($"DecideOptions.Choices[{i}] is null.", "options");
                }

                if (string.IsNullOrWhiteSpace(choice.Description))
                {
                    throw new ArgumentException(
                        $"DecideOptions.Choices[{i}] ('{choice.Id}') has no description: it is all a local model reads of it.", "options");
                }

                try
                {
                    registry.Register(new ActionDefinition { Id = choice.Id, Description = choice.Description, TakesNoTarget = true },
                        new ChoiceHandler(choice.Available.IsAvailable));
                }
                catch (Exception e) when (e is ArgumentException || e is InvalidOperationException)
                {
                    throw new ArgumentException($"DecideOptions.Choices[{i}] ('{choice.Id}') cannot be offered: {e.Message}", "options", e);
                }
            }

            return registry;
        }

        // A choice's handler: available as the call said, and nothing to run (DR-022).
        private sealed class ChoiceHandler : IActionHandler
        {
            private readonly bool available;

            public ChoiceHandler(bool available)
            {
                this.available = available;
            }

            public bool IsAvailable(AgentContext ctx) => available;

            public void Execute(AgentContext ctx, AgentDecision decision)
            {
            }
        }

        private AgentContext Snapshot(string stimulus, IReadOnlyList<string> observations, List<string> dropped, object correlation,
            AgentPreview seen = null)
        {
            var targets = new TargetRegistry();
            var state = new Dictionary<string, object>(State, State.Comparer);
            var ctx = new AgentContext(Identity, stimulus, observations, state, targets, Actions, correlation);

            foreach (string id in Targets.Ids)
            {
                Targets.TryGet(id, out object target);
                targets.Register(id, target, Targets.CategoryOf(id));
            }

            seen?.AddRegisteredTargets(targets.Ids);

            for (int i = 0; i < TargetSources.Count; i++)
            {
                var source = TargetSources[i];
                if (source == null)
                {
                    throw new InvalidOperationException($"TargetSources[{i}] is null.");
                }

                var before = seen != null ? new HashSet<string>(targets.Ids, StringComparer.Ordinal) : null;

                // Handed the context whose registry it is filling, so it sees what came before it.
                source.Collect(ctx, targets);

                var reports = source as IReportsDroppedTargets;
                if (dropped != null && reports != null && reports.Dropped != null)
                {
                    dropped.AddRange(reports.Dropped);
                }

                if (seen != null)
                {
                    var added = new List<string>();
                    foreach (string id in targets.Ids)
                    {
                        if (!before.Contains(id))
                        {
                            added.Add(id);
                        }
                    }

                    seen.AddTargetSource(source, added, reports?.Dropped);
                }
            }

            KeepAllowedCategories(targets, seen);
            return ctx;
        }

        // TargetCategories over the resolved set: with any listed, only targets in one of them stay.
        private void KeepAllowedCategories(TargetRegistry targets, AgentPreview seen)
        {
            HashSet<string> allowed = null;
            foreach (string category in TargetCategories)
            {
                if (!string.IsNullOrWhiteSpace(category))
                {
                    (allowed ??= new HashSet<string>(StringComparer.Ordinal)).Add(category);
                }
            }

            if (allowed == null)
            {
                return;
            }

            // A copy: Ids is a live view of the registry being changed.
            foreach (string id in new List<string>(targets.Ids))
            {
                string category = targets.CategoryOf(id);
                if (category == null || !allowed.Contains(category))
                {
                    targets.Unregister(id);
                    seen?.AddLeftOutByCategory(id);
                }
            }
        }

        // The decision's context with its observations complete: each source's lines, in source
        // order, then the call's own, which ctx already holds. The call's lines are always sent and
        // count against the cap, and the sources fill what is left. What a source returns past it
        // goes into dropped, then what the source reports its own cap left out, so the list is
        // every unsent line in the order the sources ranked them. Each source is read in full and
        // its report copied before the next one runs, since its list lasts only until then.
        // A preview, when seen is given, gets each source's own share (#166).
        private AgentContext Observe(AgentContext ctx, List<string> dropped, AgentPreview seen = null)
        {
            int room = Math.Max(0, MaxObservations - ctx.Observations.Count);
            var lines = new List<string>();

            for (int i = 0; i < ObservationSources.Count; i++)
            {
                var source = ObservationSources[i];
                if (source == null)
                {
                    throw new InvalidOperationException($"ObservationSources[{i}] is null.");
                }

                var sent = seen != null ? new List<string>() : null;
                var lost = seen != null ? new List<string>() : null;

                // Handed ctx, whose observations are the call's own: a source never sees another's
                // lines, so none depends on the order of the others.
                foreach (string line in NotBlank(source.Observe(ctx)))
                {
                    if (lines.Count < room)
                    {
                        lines.Add(line);
                        sent?.Add(line);
                    }
                    else
                    {
                        dropped.Add(line);
                        lost?.Add(line);
                    }
                }

                if (source is IReportsDroppedObservations reports)
                {
                    var reported = NotBlank(reports.Dropped);
                    dropped.AddRange(reported);
                    lost?.AddRange(reported);
                }

                seen?.AddObservationSource(source, sent, lost);
            }

            if (lines.Count == 0)
            {
                return ctx;
            }

            lines.AddRange(ctx.Observations);

            // The same state and targets, so everything after this reads one snapshot.
            return new AgentContext(ctx.Identity, ctx.Stimulus, new ReadOnlyCollection<string>(lines),
                ctx.State, ctx.Targets, ctx.Actions, ctx.Correlation);
        }

        // The lines that say something, in order. Enumerated here, in full, so a lazy source runs,
        // and throws, while its decision is being prepared.
        private static List<string> NotBlank(IEnumerable<string> lines)
        {
            var kept = new List<string>();

            if (lines == null)
            {
                return kept;
            }

            foreach (string line in lines)
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    kept.Add(line);
                }
            }

            return kept;
        }

        private IEnumerable<ActionDefinition> Definitions()
        {
            if (profile == null)
            {
                foreach (var definition in definitions)
                {
                    yield return definition;
                }

                yield break;
            }

            // An empty slot in the profile defines nothing; the profile warns about it already.
            foreach (var asset in profile.Actions)
            {
                if (asset != null)
                {
                    yield return asset.Action;
                }
            }
        }

        // A new decision's telemetry, with what is known before anything else happens.
        // The call's chain is recorded here, so every result carries it, pipeline errors included (#190, G4).
        private static DecisionTelemetry Telemetry(ILLMProvider provider, DecideOptions call)
        {
            return new DecisionTelemetry
            {
                ProviderName = provider.Name ?? "",
                ProviderConfig = ProviderConfig.NameOf(provider),
                FrameworkVersion = AgenerelaInfo.Version,
                Priority = call.Priority,
                StatementAsked = call.AskForStatement,
                ChainId = call.Chain?.Id,
                ChainHop = call.Chain?.Hop ?? 0,
                ChainSource = call.Chain?.SourceAgentId,
            };
        }

        // A call refused before it was made, by a rule outside the agent: a relay past its chain's
        // cap (#190, G4). Recorded and raised on the feed as the backlog's refusals are, never sent
        // and logged nowhere. The options are checked as DecideAsync checks them.
        internal DecisionResult Refuse(DecideOptions options, PipelineErrorKind kind, string message)
        {
            options = Begin(options, out _, out _);
            var result = NotSent(Telemetry(provider, options), kind, $"{Who()} did not decide. {message}", options.Correlation);
            DecisionFeed.RaiseDecided(this, result);
            return result;
        }

        // A decision that ended before its request was sent, by a rule the game switched on: the
        // provider's back-off or the agent's backlog (#190). Recorded as a pipeline error, so a game
        // reads it where it reads any decision that did not happen, but logged nowhere: it is what
        // the rule is for, and the telemetry holds the reason. It carries the call's correlation, as
        // every result DecideAsync returns does (DR-018).
        private static DecisionResult NotSent(DecisionTelemetry telemetry, PipelineErrorKind kind, string message, object correlation)
        {
            telemetry.Outcome = DecisionOutcome.PipelineError;
            telemetry.ErrorKind = kind;
            telemetry.ErrorMessage = message;
            return new DecisionResult(null, telemetry, null, null, null, null, correlation);
        }

        // With the request when it was sent, and the reply when one arrived (#142).
        private DecisionResult Failed(
            DecisionTelemetry telemetry, PipelineErrorKind kind, string reason, object correlation,
            DecisionRequest request = null, ProviderResult reply = null)
        {
            string message = $"{Who()} could not decide. {reason}";
            telemetry.Outcome = DecisionOutcome.PipelineError;
            telemetry.ErrorKind = kind;
            telemetry.ErrorMessage = message;
            Debug.LogWarning(message);
            return new DecisionResult(null, telemetry, null, null, request, reply, correlation);
        }

        // The provider's retries, from its result or its exception, kept out of the latency, so a
        // request that waited for a busy server is not read as a slow model (DR-026).
        private static void RecordRetries(DecisionTelemetry telemetry, SentRequest sent)
        {
            int retries = sent.Reply?.Retries ?? (sent.Failure as ProviderException)?.Retries ?? 0;
            float waited = sent.Reply?.RetryWaitSeconds ?? (sent.Failure as ProviderException)?.RetryWaitSeconds ?? 0f;
            if (retries <= 0)
            {
                return;
            }

            waited = Mathf.Clamp(waited, 0f, telemetry.LatencySeconds);
            telemetry.Retries = retries;
            telemetry.RetryWaitSeconds = waited;
            telemetry.LatencySeconds -= waited;
        }

        // A provider says why it failed by throwing a ProviderException, whose kind maps one to
        // one. Any other exception says only that the provider failed.
        private static PipelineErrorKind KindOf(Exception e)
        {
            if (!(e is ProviderException failure))
            {
                return PipelineErrorKind.ProviderFailed;
            }

            switch (failure.Kind)
            {
                case ProviderErrorKind.Unreachable:
                    return PipelineErrorKind.ProviderUnreachable;
                case ProviderErrorKind.ModelNotFound:
                    return PipelineErrorKind.ModelNotFound;
                case ProviderErrorKind.Timeout:
                    return PipelineErrorKind.ProviderTimeout;
                case ProviderErrorKind.Rejected:
                    return PipelineErrorKind.ProviderRejected;
                case ProviderErrorKind.ServerError:
                    return PipelineErrorKind.ProviderServerError;
                case ProviderErrorKind.MalformedResponse:
                    return PipelineErrorKind.ProviderMalformedResponse;
                case ProviderErrorKind.RateLimited:
                    return PipelineErrorKind.ProviderRateLimited;
                default:
                    // A kind added to ProviderErrorKind before it has one here.
                    return PipelineErrorKind.ProviderFailed;
            }
        }

        private void Refuse(AgentDecision decision, string reason)
        {
            Debug.LogWarning($"{Who()} did not execute '{decision.ActionId}' on '{decision.TargetId}': {reason}");
        }

        private string Who()
        {
            return string.IsNullOrWhiteSpace(Identity.Name) ? "Agent" : $"Agent '{Identity.Name}'";
        }

        private string Source()
        {
            return profile != null ? $"Profile '{profile.name}'" : "This agent's action list";
        }

        // The reply as the warning quotes it: enough to see what went wrong, never a whole essay.
        private static string Excerpt(string text)
        {
            const int Longest = 200;

            if (text == null)
            {
                return "null";
            }

            return text.Length <= Longest ? $"\"{text}\"" : $"\"{text.Substring(0, Longest)}...\"";
        }
    }
}
