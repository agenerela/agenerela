using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Agenerela;
using Agenerela.Providers;
using GreyBoxStrategy.Replay;
using UnityEngine;

namespace GreyBoxStrategy.Realm
{
    /// <summary>
    /// Rule mode without a scene: you rule one country, four model rulers with personas the
    /// others. Each turn the model seats decide in one <c>DecisionRound</c> on the council's
    /// snapshot while the game waits for your order; a peace offer to you waits for your answer;
    /// then the turn resolves. The screen plays the resolution back from <see cref="BuildReplay"/>, as
    /// it plays a recorded game.
    /// </summary>
    /// <remarks>
    /// <para>Your seat is offered exactly the moves a model seat is offered on the same state:
    /// <see cref="Legality.CouncilMoves"/>, the same function the game re-checks every move with.
    /// An order that is not on the list is refused by <see cref="Order"/>.</para>
    /// <para>The model seats' decisions go to the framework's <c>DecisionLog</c>, yours into the
    /// recording beside them, so the replay is built from both by the same code as any game.</para>
    /// </remarks>
    public sealed class RuleSession
    {
        /// <summary>
        /// Your orders for one writs turn (rules v2, R1), given at once: the court's order, an order for each
        /// army that gets a writ, and a second court order when a writ is left. The rules ask for them round by
        /// round; the session answers each round from this plan, and holds where it has nothing.
        /// </summary>
        public sealed class WritsPlan
        {
            public Move Court = Move.Hold;
            public readonly Dictionary<string, Move> Armies = new Dictionary<string, Move>(StringComparer.Ordinal);
            public Move Court2 = Move.Hold;
            /// <summary>
            /// Free orders (<see cref="GameRules.FreeOrders"/>): every court order, in order. When it has any, the court's
            /// requests take these one by one and then none; <see cref="Court"/> and <see cref="Court2"/> are not read.
            /// </summary>
            public readonly List<Move> Courts = new List<Move>();
            internal bool CourtTaken;
            internal int CourtsTaken;
            /// <summary>The armies whose orders the rules asked for and this plan answered, this turn.</summary>
            internal readonly HashSet<string> Asked = new HashSet<string>(StringComparer.Ordinal);

            /// <summary>The advisor's whole advice as a plan: its court order and every army's, as "Take the advice" fills it.</summary>
            public static WritsPlan From(Advice advice)
            {
                var plan = new WritsPlan { Court = advice?.Court ?? Move.Hold };
                if (advice != null) foreach (var kv in advice.Armies) plan.Armies[kv.Key] = kv.Value;
                // Free orders: every court order the advisor proposed, in order (empty on the writs turn).
                if (advice != null) plan.Courts.AddRange(advice.Courts);
                return plan;
            }

            /// <summary>The order for a request of yours: the first court request takes <see cref="Court"/>, the next <see cref="Court2"/>.</summary>
            public Move For(CountryRequest r)
            {
                Move m;
                if (r.Moment == Moment.Army)
                {
                    m = r.ArmyId != null && Armies.TryGetValue(r.ArmyId, out var a) ? a : Move.Hold;
                    if (r.ArmyId != null) Asked.Add(r.ArmyId);
                }
                else if (Courts.Count > 0) m = CourtsTaken < Courts.Count ? Courts[CourtsTaken++] ?? Move.Hold : Move.Hold;
                else if (!CourtTaken) { CourtTaken = true; m = Court ?? Move.Hold; }
                else m = Court2 ?? Move.Hold;
                // Only what the rules offer on this request lands; anything else holds, as for a model.
                return r.Legal.FirstOrDefault(x => x.Equals(m)) ?? r.Legal.FirstOrDefault(x => x.Action == Actions.None) ?? Move.Hold;
            }
        }

        /// <summary>
        /// The card the model seats use. A game a person plays takes it before the first council and
        /// holds it until the game ends or is left (the lead's decision, 12 November).
        /// </summary>
        public interface ICardLock
        {
            /// <summary>Who holds the card while the game waits for it, or null.</summary>
            string WaitingFor { get; }
            Awaitable Acquire(CancellationToken ct);
            Awaitable Release();
        }

        public enum Waiting { Nothing, Card, Orders, Envoy, Models, Storyteller, Choice }

        /// <summary>
        /// This writs turn's planned army orders that could not be given, each "army_id: why": a recall the rules refused,
        /// or an army the rules never asked for. Empty when every order was given. Cleared when the next plan is given.
        /// </summary>
        public IReadOnlyList<string> PlanRefusals => planRefusals;
        private readonly List<string> planRefusals = new List<string>();

        /// <summary>How long one round of the rulers' decisions may take before the game stops and says so.</summary>
        public TimeSpan RoundTimeout { get; set; } = TimeSpan.FromSeconds(150);

        public const string YourModel = "you";
        /// <summary>Free orders: the court orders your court may give a turn, as good as no limit: gold decides.</summary>
        public const int YourCourtOrders = 1000;

        /// <summary>Free orders: how many model rulers are still deciding this council (the screen's "2 rulers still deciding").</summary>
        public int RulersDeciding => rulersDeciding.Count;
        /// <summary>Free orders: the model rulers still deciding this council, by country id.</summary>
        public IReadOnlyCollection<string> RulersStillDeciding => rulersDeciding.ToList();
        /// <summary>Free orders: seconds the last End turn waited after your orders were in, treaty answers included.</summary>
        public double EndTurnWaitSeconds { get; private set; }
        /// <summary>Free orders: of <see cref="EndTurnWaitSeconds"/>, the seconds spent on treaty answers.</summary>
        public double TreatyWaitSeconds { get; private set; }
        private readonly HashSet<string> rulersDeciding = new HashSet<string>(StringComparer.Ordinal);

        private readonly TableDefinition table;
        private readonly Func<string, World, ILLMProvider> providerFor;
        private readonly ICardLock cardLock;
        private readonly CancellationTokenSource cancel = new CancellationTokenSource();
        private readonly List<RecordedDecision> yours = new List<RecordedDecision>();
        private readonly Dictionary<string, CountryAgent> seats = new Dictionary<string, CountryAgent>(StringComparer.Ordinal);
        private AwaitableCompletionSource<Move> pending;
        private Exception failure;
        private readonly List<string> devQueue = new List<string>();
        private readonly List<DevEdit> devApplied = new List<DevEdit>();
        // Your merges and splits (#20), as the recording keeps them.
        private readonly List<GreyBoxStrategy.Replay.RecordedArmyOrder> armyOrders = new List<GreyBoxStrategy.Replay.RecordedArmyOrder>();
        private DecisionLog log;
        private readonly string arm;
        private readonly StoryRules story;
        private Storyteller teller;
        // The writs turn: a WritRuler for each model seat, every decision recorded as the game asked it.
        private readonly Dictionary<string, WritRuler> writSeats = new Dictionary<string, WritRuler>(StringComparer.Ordinal);
        private readonly WritsRecorder recorder;
        private AwaitableCompletionSource<WritsPlan> pendingPlan;
        private readonly MapDefinition map;

        /// <summary>True for the writs turn: armies, a court and a marshal for each model ruler, your orders as one plan a turn.</summary>
        public bool Writs => Game.Rules.Turn == TurnStyle.Writs;

        // ---- the advisor (the lead's answer 29: optional, on by default, turned off or on in game) ----

        private Advisor advisor;
        private CancellationTokenSource adviceCancel;
        private readonly List<RecordedDecision> adviceKept = new List<RecordedDecision>();
        private readonly HashSet<int> adviceKeptTurns = new HashSet<int>();

        /// <summary>
        /// Whether your advisor proposes each turn's plan, on the writs turn. Set before the game or during it; the
        /// next turn follows it. Off: no call is made.
        /// </summary>
        public bool AdvisorOn { get; set; }
        /// <summary>
        /// The ruler you described in New game → Rule, as a persona for the advisor on your seat, so its counsel and its
        /// words are in your ruler's character; null keeps your country's own one-line personality. Set before the game.
        /// </summary>
        public Persona YourPersona { get; set; }
        /// <summary>Your ruler and banner as you described them (cleaned), kept in the recording so its replay paints them; null when not described.</summary>
        public string YourRuler { get; set; }
        public string YourBanner { get; set; }
        /// <summary>This turn's advice, once it is in; null while the advisor thinks, when it is off, or when it failed.</summary>
        public Advice Advice { get; private set; }
        /// <summary>True while the advisor is deciding this turn's advice.</summary>
        public bool AdvisorThinking { get; private set; }
        /// <summary>Why the advisor gave no advice this turn, or null.</summary>
        public string AdvisorError { get; private set; }
        /// <summary>How many decisions the advisor asked for over the game: 0 when it was never on.</summary>
        public int AdvisorCalls => advisor?.Calls ?? 0;
        /// <summary>The advisor's agents, as the decision log names them; null before the game starts.</summary>
        public string AdvisorCourtId => advisor?.CourtAgentId;

        /// <summary>
        /// An advice decision as the inspector shows any ruler's: its log record where one pairs, marked as advice and
        /// never a move of yours.
        /// </summary>
        public RecordedDecision AdviceDecision(AdviceItem item)
        {
            if (item == null) return null;
            var r = item.Request;
            string moment = r.Moment == Moment.Army ? RecordedDecision.ArmyMoment : "council";
            Newtonsoft.Json.Linq.JObject raw = null;
            foreach (string line in Lines())
            {
                if (string.IsNullOrWhiteSpace(line) || !line.Contains(item.AgentId)) continue;
                try
                {
                    var o = Newtonsoft.Json.Linq.JObject.Parse(line);
                    if ((string)o["stage"] == "Decided" && (string)o["agentId"] == item.AgentId && (string)o["stimulus"] == item.Stimulus) raw = o;
                }
                catch (Newtonsoft.Json.JsonException) { }
            }
            RecordedDecision d;
            if (raw != null) { raw["turn"] = r.Turn; raw["moment"] = moment; d = GreyBoxStrategy.Replay.Recording.FromLogRecord(raw); }
            else d = new RecordedDecision { Observations = string.Join("\n", r.StandingFacts), StimulusTurn = string.Join("\n", r.TurnFacts), Stimulus = item.Stimulus };
            d.AgentId = item.AgentId; d.Turn = r.Turn; d.Moment = moment; d.ArmyId = r.ArmyId;
            d.Action = item.Move.Action; d.Target = item.Move.Target ?? RecordedDecision.NoTarget;
            d.Statement = item.Record?.Statement ?? d.Statement ?? "";
            d.ModelAction = item.Record?.ModelAction ?? d.ModelAction;
            d.ModelTarget = item.Record?.ModelTarget ?? d.ModelTarget;
            d.ModelName = Model + " · advice";
            d.OfferedMoves = r.Legal.Select(x => x.ToString()).ToList();
            d.OfferedActions = r.Legal.Select(x => x.Action).Distinct().ToList();
            return d;
        }

        // Starts this turn's advice beside the rulers' decisions; it lands in Advice when done. Never awaited by the turn.
        private async void Advise(CountryRequest court)
        {
            if (advisor == null || !AdvisorOn) return;
            adviceCancel?.Cancel();
            var mine = adviceCancel = CancellationTokenSource.CreateLinkedTokenSource(cancel.Token);
            Advice = null; AdvisorError = null; AdvisorThinking = true;
            try
            {
                var advice = await advisor.AdviseAsync(court, mine.Token);
                if (!mine.IsCancellationRequested) Advice = advice;
            }
            catch (OperationCanceledException) { }
            catch (Exception e) { if (!mine.IsCancellationRequested) AdvisorError = e.Message; Debug.LogWarning("Painted Realm: the advisor: " + e.Message); }
            finally { if (adviceCancel == mine) AdvisorThinking = false; }
        }

        private void EndAdvice()
        {
            adviceCancel?.Cancel();
            adviceCancel = null;
            AdvisorThinking = false;
            Advice = null;
            AdvisorError = null;
        }

        /// <param name="map">The map, or null for the Classic board.</param>
        /// <param name="rules">The rules, or null for today's one-move game; the writs turn's (<see cref="GameSetup.Writs"/>) for rule mode on it.</param>
        public RuleSession(string you, string model, string arm, int seed, string logPath, Func<string, World, ILLMProvider> providerFor, ICardLock cardLock = null,
            MapDefinition map = null, GameRules rules = null)
        {
            You = you;
            Model = model;
            Seed = seed;
            LogPath = logPath;
            this.providerFor = providerFor;
            this.cardLock = cardLock;
            table = Tables.Named("personas", model, null, arm, true);
            map = map ?? MapDefinition.Standard();
            this.map = map;
            if (map.Countries.All(c => c.Id != you)) throw new ArgumentException($"No country '{you}'.", nameof(you));
            // Free orders: your court follows gold alone; the model courts keep MaxCourtOrders, their pacing.
            if (rules != null && rules.FreeOrders)
            {
                rules = rules.Clone();
                rules.CourtOrdersOverride[you] = YourCourtOrders;
            }
            Game = new Game(seed, map, rules);
            recorder = new WritsRecorder(seed);
            this.arm = arm;
            // A storyteller game: its rules from the arm, and no random table beside it.
            if (table.Options.Storyteller)
            {
                story = table.Options.StoryRules();
                Game.EventTable = false;
                Game.Story = story;
            }
            for (int i = 0; i < map.Countries.Count; i++)
            {
                string id = map.Countries[i].Id;
                Players[id] = id == you
                    ? new RecordedPlayer { Model = YourModel, Persona = null }
                    : new RecordedPlayer { Model = table.SeatFor(i % 5, 0).Model, Persona = table.PersonaFor(i % 5, 0)?.Id };
            }
        }

        public string You { get; }
        public string Model { get; }
        public int Seed { get; }
        public string LogPath { get; }
        /// <summary>The size past which the decision log would roll over, once the game has started; it never does.</summary>
        public long LogFileCap => log?.MaxFileBytes ?? 0;
        public Game Game { get; }
        public Dictionary<string, RecordedPlayer> Players { get; } = new Dictionary<string, RecordedPlayer>(StringComparer.Ordinal);

        public bool Started { get; private set; }
        public bool Finished { get; private set; }
        public bool Stopped { get; private set; }
        public string Error { get; private set; }
        public GameResult Result => Game.Result;

        /// <summary>What the game waits on now.</summary>
        public Waiting WaitingFor { get; private set; }
        /// <summary>Your council request while the game waits for your order: its <c>Legal</c> moves are your choices.</summary>
        public CountryRequest Orders { get; private set; }
        /// <summary>Your envoy request while a peace offer waits for your answer.</summary>
        public CountryRequest Offer { get; private set; }
        /// <summary>The storyteller's dilemma waiting for your choice, before the upkeep it lands at; null otherwise.</summary>
        public EventChoice Choice { get; private set; }
        /// <summary>The request behind <see cref="Choice"/>: its legal moves are the options.</summary>
        public CountryRequest ChoiceRequest { get; private set; }
        /// <summary>True when the game has a storyteller.</summary>
        public bool HasStoryteller => story != null;
        /// <summary>The storyteller, once the game runs; null without one.</summary>
        public Storyteller Teller => teller;
        /// <summary>What the offering ruler said with its offer.</summary>
        public string OfferStatement { get; private set; }
        /// <summary>True while the model seats are deciding; they decide while you choose, so it can turn false before your order is in.</summary>
        public bool ModelsThinking { get; private set; }
        /// <summary>Who holds the RTX 5080 while the game waits for it, or null.</summary>
        public string WaitingForCard => cardLock?.WaitingFor;
        /// <summary>True from when this game has the card until it lets it go.</summary>
        public bool HoldsCard { get; private set; }
        /// <summary>When the current wait began: for the card, or for the rulers' round (UTC).</summary>
        public DateTime WaitingSince { get; private set; } = DateTime.UtcNow;
        /// <summary>True once the dev menu has touched this game, or it was played with stand-in rulers: never a measured game.</summary>
        public bool Dev { get; set; }
        /// <summary>Dev edits waiting for the start of the next turn.</summary>
        public IReadOnlyList<string> DevQueued => devQueue;
        /// <summary>Dev edits applied so far, each with the turn it started.</summary>
        public IReadOnlyList<DevEdit> DevApplied => devApplied;

        /// <summary>
        /// Queues a dev edit (<see cref="DevEdits"/>) for the start of the next turn, so the game and
        /// its replay change at the same point. Null when queued, else why not. Marks the game dev.
        /// </summary>
        public string QueueDev(string command)
        {
            string why = DevEdits.WhyNot(Game, command);
            if (why != null) return why;
            devQueue.Add(command);
            Dev = true;
            return null;
        }

        /// <summary>Turns resolved so far: the screen plays a turn only once it has.</summary>
        public int Resolved { get; private set; }

        public string Status => !Started ? "not started" : Error != null ? "error: " + Error : Finished ? (Stopped ? "stopped" : "finished") : WaitingFor.ToString();

        /// <summary>Your order for this turn. It must be one of <see cref="Orders"/>' legal moves.</summary>
        public void Order(Move move)
        {
            if (WaitingFor != Waiting.Orders || Orders == null) throw new InvalidOperationException("The game is not waiting for your order.");
            if (move == null || !Orders.Legal.Contains(move))
                throw new ArgumentException($"{move} is not offered to {You} this turn: {Legality.WhyNot(Orders.World, You, move ?? Move.Hold) ?? "not on the list"}.");
            var p = pending; pending = null;
            p.SetResult(Orders.Legal.First(m => m.Equals(move)));
        }

        /// <summary>
        /// The writs turn: your orders for this turn, while <see cref="WaitingFor"/> is <see cref="Waiting.Orders"/>.
        /// Every order must be one the rules offer now: the court's on <see cref="Orders"/>, an army's from
        /// <see cref="WritLegality.ArmyMoves"/>. Any of your armies may have one, whether or not it has woken: the
        /// court recalls it (<see cref="Game.Recall"/>), and it spends a writ. At most <see cref="Game.ArmyWrits"/>
        /// armies a turn; a plan with more is refused with the reason.
        /// </summary>
        public void Plan(WritsPlan plan)
        {
            if (!Writs) throw new InvalidOperationException("Plan is the writs turn's; the one-move game takes Order.");
            if (WaitingFor != Waiting.Orders || pendingPlan == null || Orders == null) throw new InvalidOperationException("The game is not waiting for your orders.");
            var w = Orders.World;
            if (plan.Court != null && !Orders.Legal.Contains(plan.Court))
                throw new ArgumentException($"{plan.Court} is not offered to your court: {WritLegality.WhyNotCourt(w, You, plan.Court) ?? "not on the list"}.");
            int armyWrits = Game.ArmyWrits(You);
            if (plan.Armies.Count > armyWrits)
                throw new ArgumentException($"{plan.Armies.Count} army orders, but this turn's writs give orders to {armyWrits} {(armyWrits == 1 ? "army" : "armies")}: one writ is the court's.");
            foreach (var kv in plan.Armies)
            {
                if (!(w.FindArmy(kv.Key) is Army mine) || mine.Owner != You)
                    throw new ArgumentException($"{kv.Key} is not one of your armies.");
                if (!WritLegality.ArmyMoves(w, You, kv.Key).Contains(kv.Value))
                    throw new ArgumentException($"{kv.Key} cannot {kv.Value}: {WritLegality.WhyNotArmy(w, You, kv.Key, kv.Value) ?? "not on the list"}.");
            }
            KeepAdvice();
            var p = pendingPlan; pendingPlan = null;
            p.SetResult(plan);
        }

        // The advice as it stood when your orders were given, kept once a turn for the recording (taken or not).
        private void KeepAdvice()
        {
            var advice = Advice;
            if (advice == null || advice.Items.Count == 0 || adviceKeptTurns.Contains(advice.Turn)) return;
            adviceKeptTurns.Add(advice.Turn);
            foreach (var item in advice.Items)
            {
                var d = AdviceDecision(item);
                if (d != null) adviceKept.Add(d);
            }
        }

        // Merge and split (#20): while the writs turn waits for your orders, before they are given.
        private string OrdersOpen() =>
            !Writs ? "armies merge and split only on the writs turn"
            : WaitingFor != Waiting.Orders || pendingPlan == null ? "the game is not waiting for your orders" : null;

        /// <summary>
        /// Whether your armies can merge now: null, or why not. Two or more of your armies in one province, none
        /// marching, at most <see cref="GameRules.ArmyMax"/> soldiers together (<see cref="ArmyOrders"/>).
        /// </summary>
        public string CanMerge(IReadOnlyList<string> armyIds) => OrdersOpen() ?? Game.CanMerge(You, armyIds);

        /// <summary>Whether your army can split <paramref name="soldiers"/> (1 to its size − 1) off as a new army now: null, or why not.</summary>
        public string CanSplit(string armyId, int soldiers) => OrdersOpen() ?? Game.CanSplit(You, armyId, soldiers);

        /// <summary>
        /// Merges your armies into the senior general's army (longest in command, then the larger, then the lower id), at
        /// once and for no writ; the other generals are dismissed.
        /// Null, or why not and nothing changed. Give it before <see cref="Plan"/>: the plan then orders the merged army.
        /// Recorded, so the replay gives it again.
        /// </summary>
        public string Merge(IReadOnlyList<string> armyIds)
        {
            if (CanMerge(armyIds) is string why) return why;
            var ids = armyIds.Distinct(StringComparer.Ordinal).ToList();
            why = Game.Merge(You, ids);
            if (why == null) armyOrders.Add(new GreyBoxStrategy.Replay.RecordedArmyOrder { Turn = Game.World.Turn, Kind = ArmyOrderRecord.MergeKind, Country = You, Armies = ids });
            return why;
        }

        /// <summary>
        /// Splits <paramref name="soldiers"/> off your army as a new army in the same province, at once and for no writ;
        /// the new army gets a general of its own, as a newly raised army does, and holds. Null, or why not. Its id is the last of
        /// <see cref="Game.ArmyOrdersGiven"/>' <see cref="ArmyOrderRecord.Others"/>. Recorded, so the replay gives it again.
        /// </summary>
        public string Split(string armyId, int soldiers)
        {
            if (CanSplit(armyId, soldiers) is string why) return why;
            why = Game.Split(You, armyId, soldiers);
            if (why == null) armyOrders.Add(new GreyBoxStrategy.Replay.RecordedArmyOrder { Turn = Game.World.Turn, Kind = ArmyOrderRecord.SplitKind, Country = You, Armies = { armyId }, Soldiers = soldiers });
            return why;
        }

        /// <summary>Your answer to the peace offer.</summary>
        public void Answer(bool accept)
        {
            if (WaitingFor != Waiting.Envoy || Offer == null) throw new InvalidOperationException("No peace offer waits for your answer.");
            var p = pending; pending = null;
            p.SetResult(new Move(accept ? Actions.AcceptPeace : Actions.RefusePeace));
        }

        /// <summary>Your answer to the storyteller's dilemma: one of <see cref="Choice"/>'s options.</summary>
        public void Choose(string optionId)
        {
            if (WaitingFor != Waiting.Choice || ChoiceRequest == null) throw new InvalidOperationException("No choice waits for your answer.");
            var move = ChoiceRequest.Legal.FirstOrDefault(m => m.Action == optionId)
                       ?? throw new ArgumentException($"{optionId} is not one of the options: {string.Join(", ", ChoiceRequest.Legal.Select(m => m.Action))}.");
            var p = pending; pending = null;
            p.SetResult(move);
        }

        public void Stop()
        {
            cancel.Cancel();
            var p = pending; pending = null;
            p?.SetCanceled();
            var q = pendingPlan; pendingPlan = null;
            q?.SetCanceled();
        }

        /// <summary>Plays the game to its end, or until <see cref="Stop"/>.</summary>
        public async Awaitable RunAsync()
        {
            Started = true;
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            log = DecisionLog.Start(LogPath, includePrompt: true);
            // The recording is built from this file, so it never rolls over: past the framework's 16 MiB cap (about
            // turn 40 of a writs game, prompts included) the early turns went to the rollover file, out of the
            // recording, and the replay could not rebuild the game.
            log.MaxFileBytes = long.MaxValue;
            try
            {
                var providers = new Dictionary<string, ILLMProvider>(StringComparer.Ordinal);
                for (int i = 0; i < map.Countries.Count; i++)
                {
                    string id = map.Countries[i].Id;
                    if (id == You) continue;
                    string model = table.SeatFor(i % 5, 0).Model;
                    if (!providers.TryGetValue(model, out var provider)) providers[model] = provider = providerFor(model, Game.World);
                    if (Writs)
                    {
                        // A court and a marshal for each model ruler, as the writs turn's measured runs have them.
                        var ruler = new WritRuler(Game.World, id, provider, table.Options, table.PersonaFor(i % 5, 0)) { Seed = Seed };
                        writSeats[id] = ruler;
                        Game.Gates[id] = ruler;
                        continue;
                    }
                    var seat = new CountryAgent(Game.World, id, provider, table.Options, table.PersonaFor(i, 0)) { Seed = Seed };
                    seats[id] = seat;
                    Game.Gates[id] = seat;
                }
                // The advisor sits on your seat with the session's model, through the same provider and queue.
                if (Writs)
                {
                    if (!providers.TryGetValue(Model, out var advisorProvider)) providers[Model] = advisorProvider = providerFor(Model, Game.World);
                    advisor = new Advisor(Game.World, You, advisorProvider, table.Options, YourPersona);
                }
                // The storyteller tells on the session's model, through the same provider and queue.
                if (story != null)
                {
                    if (!providers.TryGetValue(Model, out var tellerProvider)) providers[Model] = tellerProvider = providerFor(Model, Game.World);
                    teller = new Storyteller(Game, tellerProvider, table.Options);
                }

                if (cardLock != null)
                {
                    WaitingFor = Waiting.Card;
                    WaitingSince = DateTime.UtcNow;
                    await cardLock.Acquire(cancel.Token);
                    HoldsCard = true;
                    WaitingFor = Waiting.Nothing;
                }

                while (!Game.IsOver)
                {
                    cancel.Token.ThrowIfCancellationRequested();
                    if (Writs) await PlayWritsTurn();
                    else await PlayTurn();
                }
            }
            catch (OperationCanceledException) { Stopped = true; }
            catch (TimeoutException e) { Error = e.Message; Debug.LogWarning("Painted Realm: " + e.Message); }
            catch (Exception e) { Error = e.Message; Debug.LogException(e); }
            finally
            {
                WaitingFor = Waiting.Nothing;
                ModelsThinking = false;
                log.Flush(TimeSpan.FromSeconds(5));
                log.Dispose();
                // Every way out lets the card go: the end, Stop, a timeout, an exception.
                if (HoldsCard)
                {
                    HoldsCard = false;
                    try { await cardLock.Release(); }
                    catch (Exception e) { Debug.LogWarning("Painted Realm: releasing the RTX 5080: " + e.Message); }
                }
                Finished = true;
            }
        }

        private async Awaitable PlayTurn()
        {
            var rounds = new List<DecisionRound>();
            foreach (string command in devQueue)
            {
                string why = DevEdits.Apply(Game, command);
                if (why == null) devApplied.Add(new DevEdit { Turn = Game.NextTurn, Command = command });
                else Debug.LogWarning($"Painted Realm: dev edit '{command}' did not apply: {why}");
            }
            devQueue.Clear();
            if (story != null)
            {
                // The storyteller decides on the state the last turn left, unless the dev menu set this upkeep's event.
                if (!devApplied.Any(d => d.Turn == Game.NextTurn && DevEdits.QueuesEvent(d.Command))) await Tell();
                if (Game.PendingChoices.Count > 0) await Choices(rounds);
            }
            var council = Game.BeginTurn();
            if (story == null) DevEdits.AfterBeginTurn(Game);
            int turn = Game.World.Turn;
            var mine = council.FirstOrDefault(r => r.CountryId == You);

            // The model seats decide at once, on the council's snapshot, while you choose.
            ModelsThinking = true;
            WaitingSince = DateTime.UtcNow;
            var models = Decide(council.Where(r => seats.ContainsKey(r.CountryId)).ToList(), $"seed-{Seed}-turn-{turn}-council", rounds);
            var answers = new List<CountryAnswer>();
            if (mine != null)
            {
                var move = await Ask(Waiting.Orders, () => Orders = mine);
                Orders = null;
                answers.Add(new CountryAnswer(mine, move));
                Record(mine, move);
            }
            WaitingFor = Waiting.Models;
            answers.AddRange(await models);

            var envoys = Game.SubmitCouncil(answers);
            // Several rulers may offer you peace in one turn: each envoy waits for its own answer.
            var myOffers = envoys.Where(r => r.CountryId == You).ToList();
            var replies = new List<CountryAnswer>();
            ModelsThinking = envoys.Any(r => seats.ContainsKey(r.CountryId));
            if (ModelsThinking) WaitingSince = DateTime.UtcNow;
            var modelReplies = Decide(envoys.Where(r => seats.ContainsKey(r.CountryId)).ToList(), $"seed-{Seed}-turn-{turn}-envoys", rounds);
            foreach (var myOffer in myOffers)
            {
                OfferStatement = seats.TryGetValue(myOffer.OfferedBy, out var by)
                    ? by.Decisions.LastOrDefault(d => d.Turn == turn && d.Moment == Moment.Council)?.Statement : null;
                var move = await Ask(Waiting.Envoy, () => Offer = myOffer);
                Offer = null; OfferStatement = null;
                replies.Add(new CountryAnswer(myOffer, move));
                Record(myOffer, move);
            }
            WaitingFor = Waiting.Models;
            replies.AddRange(await modelReplies);

            var report = Game.Resolve(replies);
            foreach (var round in rounds) round.End();
            foreach (var seat in seats.Values) seat.Learn(report);
            foreach (var seat in seats.Values) seat.EndTurn();
            WaitingFor = Waiting.Nothing;
            Resolved++;
        }

        // ---- the writs turn ----

        // Rounds of requests until every order is in, then the treaty answers, then the turn lands. Your requests
        // are answered from one plan you give at the first, while the model rulers decide theirs.
        private async Awaitable PlayWritsTurn()
        {
            if (Game.Rules.FreeOrders) { await PlayFreeTurn(); return; }
            ApplyDev();
            if (story != null)
            {
                if (!devApplied.Any(d => d.Turn == Game.NextTurn && DevEdits.QueuesEvent(d.Command))) await Tell();
                if (Game.PendingChoices.Count > 0) await WritsChoices();
            }
            var requests = Game.BeginTurn();
            if (story == null) DevEdits.AfterBeginTurn(Game);
            WritsPlan plan = null;
            while (requests.Count > 0)
            {
                var theirs = requests.Where(r => writSeats.ContainsKey(r.CountryId)).ToList();
                ModelsThinking = theirs.Count > 0;
                if (ModelsThinking) WaitingSince = DateTime.UtcNow;
                var models = DecideWrits(theirs);
                var answers = new List<CountryAnswer>();
                foreach (var r in requests.Where(r => r.CountryId == You))
                {
                    Move move;
                    if (r.Moment == Moment.Envoy)
                    {
                        // A treaty term put to you: its card waits for your answer.
                        OfferStatement = writSeats.TryGetValue(r.OfferedBy, out var by)
                            ? by.Decisions.LastOrDefault(d => d.Turn == r.Turn && Actions.IsTerm(d.Action))?.Statement : null;
                        move = await Ask(Waiting.Envoy, () => Offer = r);
                        Offer = null; OfferStatement = null;
                    }
                    else
                    {
                        if (plan == null)
                        {
                            // The advisor is asked as your turn opens, beside the rulers, never before them.
                            Advise(r);
                            plan = await AskPlan(r);
                            EndAdvice();
                            // Every army the plan orders is asked, first and in the plan's order, woken or not.
                            planRefusals.Clear();
                            foreach (string id in plan.Armies.Keys)
                                if (Game.Recall(You, id) is string why) planRefusals.Add($"{id}: {why}");
                        }
                        move = plan.For(r);
                    }
                    answers.Add(new CountryAnswer(r, move));
                    recorder.Person(r, move, YourModel);
                }
                WaitingFor = Waiting.Models;
                answers.AddRange(await models);
                requests = Game.Submit(answers);
            }
            // A planned order the rules never asked for is said, never dropped.
            if (plan != null)
                foreach (string id in plan.Armies.Keys.Where(id => !plan.Asked.Contains(id) && !PlanRefusals.Any(x => x.StartsWith(id + ":", StringComparison.Ordinal))))
                    planRefusals.Add($"{id}: the rules did not ask for its orders this turn");
            var report = Game.Resolve();
            foreach (var seat in writSeats.Values) seat.Learn(report);
            foreach (var seat in writSeats.Values) seat.EndTurn();
            WaitingFor = Waiting.Nothing;
            Resolved++;
        }

        // Free orders: the model rulers decide from the moment the council opens, while you plan; End turn waits only for
        // what is left, then the treaty answers, then the turn lands.
        private async Awaitable PlayFreeTurn()
        {
            ApplyDev();
            if (story != null)
            {
                if (!devApplied.Any(d => d.Turn == Game.NextTurn && DevEdits.QueuesEvent(d.Command))) await Tell();
                if (Game.PendingChoices.Count > 0) await WritsChoices();
            }
            var requests = Game.BeginTurn();
            if (story == null) DevEdits.AfterBeginTurn(Game);
            var models = DecideFreely(requests.Where(r => writSeats.ContainsKey(r.CountryId)).ToList());

            WritsPlan plan = null;
            var mine = requests.FirstOrDefault(r => r.CountryId == You);
            if (mine != null)
            {
                Advise(mine);
                plan = await AskPlan(mine);
                EndAdvice();
                planRefusals.Clear();
                foreach (string id in plan.Armies.Keys)
                    if (Game.Recall(You, id) is string why) planRefusals.Add($"{id}: {why}");
                for (var r = mine; r != null;)
                {
                    var move = plan.For(r);
                    recorder.Person(r, move, YourModel);
                    r = Game.Answer(new CountryAnswer(r, move));
                }
                foreach (var m in plan.Courts.Skip(plan.CourtsTaken))
                    planRefusals.Add($"court: {m} was not given; the court's orders ended before it");
            }
            var endTurn = DateTime.UtcNow;
            WaitingFor = Waiting.Models;
            WaitingSince = endTurn;
            await models;

            // Treaty terms ordered this turn, put to the other side: the rulers' in one call each, yours on a card.
            var treatyStart = DateTime.UtcNow;
            var envoys = Game.TreatyRequests.ToList();
            var answers = new List<CountryAnswer>();
            answers.AddRange(await DecideWrits(envoys.Where(r => writSeats.ContainsKey(r.CountryId)).ToList()));
            foreach (var r in envoys.Where(r => r.CountryId == You))
            {
                OfferStatement = writSeats.TryGetValue(r.OfferedBy, out var by)
                    ? by.Decisions.LastOrDefault(d => d.Turn == r.Turn && Actions.IsTerm(d.Action))?.Statement : null;
                var move = await Ask(Waiting.Envoy, () => Offer = r);
                Offer = null; OfferStatement = null;
                answers.Add(new CountryAnswer(r, move));
                recorder.Person(r, move, YourModel);
            }
            if (envoys.Count > 0) Game.Submit(answers);
            TreatyWaitSeconds = (DateTime.UtcNow - treatyStart).TotalSeconds;
            EndTurnWaitSeconds = (DateTime.UtcNow - endTurn).TotalSeconds;

            if (plan != null)
                foreach (string id in plan.Armies.Keys.Where(id => !plan.Asked.Contains(id) && !PlanRefusals.Any(x => x.StartsWith(id + ":", StringComparison.Ordinal))))
                    planRefusals.Add($"{id}: the rules did not ask for its orders this turn");
            var report = Game.Resolve();
            foreach (var seat in writSeats.Values) seat.Learn(report);
            foreach (var seat in writSeats.Values) seat.EndTurn();
            WaitingFor = Waiting.Nothing;
            Resolved++;
        }

        // Free orders: each model ruler's requests one after another, the rulers taken in turn by country id, each answer
        // giving that ruler's next request; done when none is left.
        private async Awaitable DecideFreely(List<CountryRequest> first)
        {
            var open = first.OrderBy(r => r.CountryId, StringComparer.Ordinal).ToList();
            rulersDeciding.Clear();
            foreach (var r in open) rulersDeciding.Add(r.CountryId);
            ModelsThinking = open.Count > 0;
            while (open.Count > 0)
            {
                var next = new List<CountryRequest>();
                foreach (var r in open)
                {
                    var answer = (await DecideWrits(new List<CountryRequest> { r }))[0];
                    var following = Game.Answer(answer);
                    if (following != null) next.Add(following);
                    else rulersDeciding.Remove(r.CountryId);
                }
                open = next;
            }
            ModelsThinking = false;
        }

        private async Awaitable<WritsPlan> AskPlan(CountryRequest court)
        {
            if (failure != null) throw failure;
            pendingPlan = new AwaitableCompletionSource<WritsPlan>();
            var awaitable = pendingPlan.Awaitable;
            Orders = court;
            WaitingSince = DateTime.UtcNow;
            WaitingFor = Waiting.Orders;
            var plan = await awaitable;
            Orders = null;
            return plan;
        }

        // A dilemma on the writs turn: the model rulers' courts choose while you choose.
        private async Awaitable WritsChoices()
        {
            var asks = Game.ChoiceRequests();
            var models = DecideWrits(asks.Where(r => writSeats.ContainsKey(r.CountryId)).ToList());
            var mine = asks.FirstOrDefault(r => r.CountryId == You);
            if (mine != null)
            {
                var choice = Game.PendingChoices.First(c => c.Country == You && c.Chosen == null);
                var move = await Ask(Waiting.Choice, () => { Choice = choice; ChoiceRequest = mine; });
                Choice = null; ChoiceRequest = null;
                string why = Game.Choose(You, move.Action, "person");
                if (why != null) Debug.LogWarning("Painted Realm: your choice did not land: " + why);
                recorder.Person(mine, move, YourModel);
            }
            WaitingFor = Waiting.Models;
            Game.SubmitChoices(await models);
            WaitingFor = Waiting.Nothing;
        }

        // The model rulers' requests, one ruler's back to back, each within the round timeout.
        private async Awaitable<List<CountryAnswer>> DecideWrits(List<CountryRequest> requests)
        {
            try
            {
                var answers = new List<CountryAnswer>();
                foreach (var r in requests.OrderBy(r => r.CountryId, StringComparer.Ordinal))
                {
                    var seat = writSeats[r.CountryId];
                    string stimulus = seat.StimulusFor(r);
                    int before = seat.Decisions.Count;
                    CountryAnswer answer;
                    using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel.Token))
                    using (OnMainThreadAfter(RoundTimeout, timeout))
                    {
                        try { answer = await seat.DecideAsync(r, timeout.Token); }
                        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
                        {
                            throw new TimeoutException($"{r.CountryId}'s {(r.Moment == Moment.Army ? "marshal" : "court")} did not answer within {RoundTimeout.TotalSeconds:0} seconds on turn {r.Turn}. " +
                                "The server may be busy with another client's requests, or unreachable. Go back to the menu and try again when the card is free.");
                        }
                    }
                    answers.Add(answer);
                    recorder.Model(r, answer, stimulus, seat.Decisions.Count > before ? seat.Decisions[seat.Decisions.Count - 1] : null, Players[r.CountryId].Model);
                }
                ModelsThinking = false;
                return answers;
            }
            catch (Exception e) when (!(e is OperationCanceledException))
            {
                Fail(e);
                throw;
            }
        }

        private void ApplyDev()
        {
            foreach (string command in devQueue)
            {
                string why = DevEdits.Apply(Game, command);
                if (why == null) devApplied.Add(new DevEdit { Turn = Game.NextTurn, Command = command });
                else Debug.LogWarning($"Painted Realm: dev edit '{command}' did not apply: {why}");
            }
            devQueue.Clear();
        }

        // The storyteller's call, with the rulers' timeout: it never sits silent either.
        private async Awaitable Tell()
        {
            WaitingFor = Waiting.Storyteller;
            WaitingSince = DateTime.UtcNow;
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel.Token))
            using (OnMainThreadAfter(RoundTimeout, timeout))
            {
                try { await teller.TellAsync(timeout.Token); }
                catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
                {
                    throw new TimeoutException($"The storyteller did not answer within {RoundTimeout.TotalSeconds:0} seconds before turn {Game.NextTurn}. " +
                        "The server may be busy with another client's requests, or unreachable. Go back to the menu and try again when the card is free.");
                }
            }
            WaitingFor = Waiting.Nothing;
        }

        // A dilemma: the model seats it reaches choose in a round of their own while you choose, before the upkeep.
        private async Awaitable Choices(List<DecisionRound> rounds)
        {
            int turn = Game.NextTurn;
            var asks = Game.ChoiceRequests();
            var theirs = asks.Where(r => seats.ContainsKey(r.CountryId)).ToList();
            ModelsThinking = theirs.Count > 0;
            if (ModelsThinking) WaitingSince = DateTime.UtcNow;
            var models = Decide(theirs, $"seed-{Seed}-turn-{turn}-choices", rounds);
            var mine = asks.FirstOrDefault(r => r.CountryId == You);
            if (mine != null)
            {
                var choice = Game.PendingChoices.First(c => c.Country == You && c.Chosen == null);
                var move = await Ask(Waiting.Choice, () => { Choice = choice; ChoiceRequest = mine; });
                Choice = null; ChoiceRequest = null;
                string why = Game.Choose(You, move.Action, "person");
                if (why != null) Debug.LogWarning("Painted Realm: your choice did not land: " + why);
                Record(mine, move);
            }
            WaitingFor = Waiting.Models;
            Game.SubmitChoices(await models);
            WaitingFor = Waiting.Nothing;
        }

        private async Awaitable<Move> Ask(Waiting what, Action show)
        {
            if (failure != null) throw failure;
            pending = new AwaitableCompletionSource<Move>();
            var awaitable = pending.Awaitable;
            show();
            WaitingFor = what;
            return await awaitable;
        }

        // The model seats' requests, in rounds: a seat asked twice (two offers of peace) goes in a
        // second round, as ModelGameRunner does. A round that takes longer than RoundTimeout stops
        // the game with a message, even while it waits for your order, so it never sits silent.
        private async Awaitable<List<CountryAnswer>> Decide(List<CountryRequest> requests, string id, List<DecisionRound> rounds)
        {
            try
            {
                var answers = new List<CountryAnswer>();
                var layers = requests.GroupBy(r => r.CountryId)
                    .SelectMany(g => g.Select((r, k) => (r, k)))
                    .GroupBy(x => x.k).OrderBy(g => g.Key)
                    .Select(g => g.Select(x => x.r).ToList()).ToList();
                for (int k = 0; k < layers.Count; k++)
                {
                    var layer = layers[k];
                    DecisionRound round;
                    using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel.Token))
                    using (OnMainThreadAfter(RoundTimeout, timeout))
                    {
                        try
                        {
                            round = await DecisionRound.DecideAsync(layer.Select(r => seats[r.CountryId].CallFor(r)),
                                layers.Count == 1 ? id : $"{id}-{k + 1}", timeout.Token);
                        }
                        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
                        {
                            throw new TimeoutException($"The rulers did not answer within {RoundTimeout.TotalSeconds:0} seconds on turn {requests[0].Turn}. " +
                                "The server may be busy with another client's requests, or unreachable. Go back to the menu and try again when the card is free.");
                        }
                    }
                    rounds.Add(round);
                    foreach (var r in layer) answers.Add(seats[r.CountryId].Take(r, round));
                }
                ModelsThinking = false; // they have decided, whether or not you have
                return answers;
            }
            catch (Exception e) when (!(e is OperationCanceledException))
            {
                Fail(e);
                throw;
            }
        }

        // A failure while the game waits for you ends the wait, so the game stops and says why.
        private void Fail(Exception e)
        {
            failure = e;
            var p = pending; pending = null;
            p?.SetException(e);
            var q = pendingPlan; pendingPlan = null;
            q?.SetException(e);
        }

        // Cancels after a delay, on the main thread: a timer's own thread would resume the round's
        // awaits off the main thread.
        private static IDisposable OnMainThreadAfter(TimeSpan delay, CancellationTokenSource cts)
        {
            var context = SynchronizationContext.Current;
            if (context == null) { cts.CancelAfter(delay); return new CancellationTokenSource(); }
            return new Timer(_ => context.Post(__ => { try { cts.Cancel(); } catch (ObjectDisposedException) { } }, null),
                null, delay, Timeout.InfiniteTimeSpan);
        }

        private void Record(CountryRequest request, Move move)
        {
            string moment = request.Moment == Moment.Envoy ? "envoys" : request.Moment == Moment.Choice ? RecordedDecision.ChoiceMoment : "council";
            yours.Add(new RecordedDecision
            {
                AgentId = You,
                Turn = request.Turn,
                Moment = moment,
                ChainId = $"seed-{Seed}-turn-{request.Turn}-{moment}",
                Action = move.Action,
                Target = move.Target ?? RecordedDecision.NoTarget,
                ModelAction = move.Action,
                ModelTarget = move.Target ?? RecordedDecision.NoTarget,
                ModelName = YourModel,
                Statement = "",
                Observations = string.Join("\n", request.StandingFacts),
                StimulusTurn = string.Join("\n", request.TurnFacts),
            });
        }

        /// <summary>Every line the log has written so far; read while it is still being written.</summary>
        public IEnumerable<string> Lines()
        {
            if (LogPath == null || !File.Exists(LogPath)) return Array.Empty<string>();
            if (!Finished) log?.Flush(TimeSpan.FromMilliseconds(200));
            using (var fs = new FileStream(LogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var r = new StreamReader(fs))
                return r.ReadToEnd().Split('\n');
        }

        /// <summary>The game so far: the model seats' decisions from the log, yours beside them.</summary>
        public GreyBoxStrategy.Replay.Recording BuildRecording()
        {
            if (Writs)
            {
                // The writs turn: every ruler's decision as the game asked it, yours beside them; the storyteller's from the log.
                var lines = Lines().ToList();
                var w = new GreyBoxStrategy.Replay.Recording { Seed = Seed, Title = $"You rule {Cap(You)}, the writs turn, seed {Seed}", Source = "rule", Players = Players };
                if (story != null)
                    w.Decisions.AddRange(GreyBoxStrategy.Replay.Recording.FromDecisionLog(lines, Seed, Players).Decisions.Where(d => d.IsStory || d.IsTitle));
                w.Decisions.AddRange(recorder.Decisions(lines));
                w.DevEdits.AddRange(devApplied);
                w.FreeOrders = Game.Rules.FreeOrders;
                w.SiegesEndWithTheirArmies = Game.Rules.Sieges && Game.Rules.SiegesEndWithTheirArmies;
                w.ArmyOrders.AddRange(armyOrders);
                w.Advice.AddRange(adviceKept);
                w.YourRuler = YourRuler; w.YourBanner = YourBanner;
                w.Dev = Dev;
                if (story != null) w.StoryArm = arm;
                return w;
            }
            var rec = GreyBoxStrategy.Replay.Recording.FromDecisionLog(Lines(), Seed, Players, $"You rule {Cap(You)}, seed {Seed}");
            rec.Source = "rule";
            rec.Decisions.AddRange(yours);
            rec.DevEdits.AddRange(devApplied);
            rec.Dev = Dev;
            if (story != null) rec.StoryArm = arm;
            return rec;
        }

        /// <summary>The turns that have resolved, as the screen plays them.</summary>
        public ReplayGame BuildReplay()
        {
            var g = ReplayBuilder.Build(BuildRecording(), map, Game.Rules, partial: true);
            // A turn whose decisions are all in but which has not resolved yet would play without
            // the refusals Agent.Execute writes when the moves land: keep only resolved turns.
            if (g.Turns.Count > Resolved) g.Turns.RemoveRange(Resolved, g.Turns.Count - Resolved);
            if (Resolved < g.Turns.Count || !Game.IsOver) g.Result = null;
            return g;
        }

        private static string Cap(string id) => string.IsNullOrEmpty(id) ? "" : char.ToUpperInvariant(id[0]) + id.Substring(1);
    }
}
