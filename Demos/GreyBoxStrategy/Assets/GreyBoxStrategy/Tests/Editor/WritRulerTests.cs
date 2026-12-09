using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Agenerela;
using Agenerela.Providers;
using NUnit.Framework;

namespace GreyBoxStrategy.Tests
{
    /// <summary>Rules v2 slice R1b: model rulers for the writs turn, the court and the marshal.</summary>
    public sealed class WritRulerTests
    {
        // A fake model that answers each decision the way a scripted player would, by asking one about
        // the very request the seat is deciding.
        private static ILLMProvider LikeScript(Func<WritRuler> seat, Temperament temperament, List<ScriptedRequest> seen = null)
        {
            var script = new ScriptedPlayer(temperament);
            return new ScriptedProvider
            {
                Callback = req =>
                {
                    seen?.Add(req);
                    var m = script.Decide(seat().Asking);
                    return m.Action == Actions.None
                        ? ScriptedReply.Decide(ActionRegistry.None)
                        : ScriptedReply.Decide(m.Action, m.Target ?? TargetRegistry.NoTarget, $"{m}.");
                },
            };
        }

        private static async Task<WritModelRecord> PlayFakes(GameSetup setup, List<ScriptedRequest> seen = null)
        {
            var seats = new Dictionary<string, WritRuler>();
            return await Await.NotCancelled(WritModelRunner.PlayAsync(setup, Enumerable.Repeat(ModelGameRunner.Model, 5).ToList(),
                (w, id) => seats[id] = new WritRuler(w, id, LikeScript(() => seats[id], Temperament.Expansionist, seen)), "fake"));
        }

        [Test]
        public async Task FakeModels_PlayExactlyTheGameTheScriptsPlay()
        {
            var setup = GameSetup.Writs(5);
            setup.TurnCap = 40;
            var viaAgents = await PlayFakes(setup);
            var map = setup.BuildMap();
            var direct = GameRunner.Play(setup.Seed, map.Countries.ToDictionary(c => c.Id, c => (IPlayer)new ScriptedPlayer(Temperament.Expansionist)), map, setup.BuildRules(map));

            Assert.That(viaAgents.Record.Reports.SelectMany(r => r.Resolution), Is.EqualTo(direct.Reports.SelectMany(r => r.Resolution)));
            Assert.That(viaAgents.Record.Game.World.ControlSignature(), Is.EqualTo(direct.Game.World.ControlSignature()));
            Assert.That(viaAgents.Decisions.Count, Is.GreaterThan(100));
            Assert.That(viaAgents.Decisions.All(d => d.Offered), Is.True, "every answer was one of the offered moves");
            Assert.That(viaAgents.Decisions.Any(d => d.Moment == Moment.Army), Is.True, "the marshal ordered armies");
            Assert.That(viaAgents.Decisions.Any(d => d.Moment == Moment.Envoy), Is.True, "the court answered treaties");
            Assert.That(viaAgents.Decisions.Where(d => d.Moment == Moment.Army).All(d => d.Round != null), Is.True, "each army order names its army");
        }

        [Test]
        public async Task UnitTypes_FakeModelsPlayTheScriptsGame_RecruitingByType_AndReadingTheMix()
        {
            var seen = new List<ScriptedRequest>();
            var setup = GameSetup.Writs(5);
            setup.TurnCap = 40;
            setup.Numbers = GameRules.Standard;
            setup.Numbers.UnitTypes = true;
            var viaAgents = await PlayFakes(setup, seen);
            var map = setup.BuildMap();
            var direct = GameRunner.Play(setup.Seed, map.Countries.ToDictionary(c => c.Id, c => (IPlayer)new ScriptedPlayer(Temperament.Expansionist)), map, setup.BuildRules(map));
            Assert.That(viaAgents.Record.Reports.SelectMany(r => r.Resolution), Is.EqualTo(direct.Reports.SelectMany(r => r.Resolution)),
                "the court can give every recruit order the scripts give");
            Assert.That(viaAgents.Decisions.All(d => d.Offered), Is.True);
            var recruits = viaAgents.Decisions.Where(d => Actions.RecruitTypes.Contains(d.Action)).Select(d => d.Action).Distinct().ToList();
            Assert.That(recruits, Is.Not.Empty, "recruit orders by type");
            Assert.That(viaAgents.Decisions.Any(d => d.Action == Actions.Recruit), Is.False);

            var court = seen.Where(r => r.Label == "Court").Select(r => r.Request.Observations).ToList();
            var army = seen.Where(r => r.Label == "Army").Select(Read).ToList();
            Assert.That(court.Any(o => System.Text.RegularExpressions.Regex.IsMatch(o, @"Our armies: \w+ \d+ \(\d+ (pikes|riders|bows)")), Is.True, "our armies with their mix");
            Assert.That(court.Any(o => o.Contains(", mostly ") || o.Contains(", mixed,")), Is.True, "a rival's armies by what they mostly are");
            Assert.That(court.Any(o => o.Contains("recruit pikes")), Is.True, "the moves line names the recruit orders");
            Assert.That(army.FirstOrDefault(o => !System.Text.RegularExpressions.Regex.IsMatch(o, @"\d+ soldiers \(\d+ (pikes|riders|bows)")), Is.Null, "an army reads its own mix");

            var offSeen = new List<ScriptedRequest>();
            var off = GameSetup.Writs(5);
            off.TurnCap = 12;
            off.Numbers = GameRules.Standard;
            off.Numbers.UnitTypes = false;
            await PlayFakes(off, offSeen);
            Assert.That(offSeen.All(r => !Read(r).Contains(" pikes") && !r.Request.Observations.Contains("mostly ")), Is.True, "off: no word of types");
        }

        [Test]
        public async Task CountersLine_TheCourtReadsIt_TheMarshalDoesNot_AndOffNobodyDoes()
        {
            async Task<List<ScriptedRequest>> Play(bool on)
            {
                var seen = new List<ScriptedRequest>();
                var setup = GameSetup.Writs(5);
                setup.TurnCap = 12;
                setup.Numbers = TestGames.WritsTurn(); // the writs turn: the test counts the marshal's calls under writs
                setup.Numbers.UnitTypes = true;
                setup.Numbers.CountersLine = on;
                await PlayFakes(setup, seen);
                return seen;
            }
            const string Rule = "Pikes beat riders, riders beat bows, and bows beat pikes";
            var seenOn = await Play(true);
            Assert.That(seenOn.Where(r => r.Label == "Court").All(r => r.Request.Observations.Contains(Rule)), Is.True, "every court call");
            Assert.That(seenOn.Where(r => r.Label == "Army").Any(r => r.Request.Observations.Contains(Rule)), Is.False, "not the marshal");
            Assert.That((await Play(false)).Any(r => r.Request.Observations.Contains(Rule)), Is.False, "off");
        }

        [Test]
        public async Task LandTraditions_TheCourtReadsItsLine_TheMarshalDoesNot_AndOffNobodyDoes()
        {
            async Task<List<ScriptedRequest>> Play(bool on)
            {
                var seen = new List<ScriptedRequest>();
                var setup = GameSetup.Writs(5);
                setup.TurnCap = 12;
                setup.Numbers = GameRules.Standard;
                setup.Numbers.LandTraditions = on;
                await PlayFakes(setup, seen);
                return seen;
            }
            const string Line = "Our land makes our ";
            var seenOn = await Play(true);
            Assert.That(seenOn.Where(r => r.Label == "Court").Any(r => r.Request.Observations.Contains(Line)), Is.True, "the court");
            Assert.That(seenOn.Where(r => r.Label == "Army").Any(r => r.Request.Observations.Contains(Line)), Is.False, "not the marshal");
            Assert.That((await Play(false)).Any(r => r.Request.Observations.Contains(Line)), Is.False, "off");
        }

        [Test]
        public async Task TheCourtAndTheMarshal_ReadLocalFacts_AndTheirOwnMovesLine()
        {
            var seen = new List<ScriptedRequest>();
            var setup = GameSetup.Writs(2);
            setup.TurnCap = 12;
            setup.Numbers = TestGames.WritsTurn(); // the court reads its writs
            await PlayFakes(setup, seen);

            var court = seen.Where(r => r.Label == "Court").ToList();
            var army = seen.Where(r => r.Label == "Army").ToList();
            Assert.That(court, Is.Not.Empty);
            Assert.That(army, Is.Not.Empty);
            Assert.That(court.All(r => r.Request.Observations.Contains("Writs: ")), Is.True);
            Assert.That(court.Any(r => r.Request.Observations.Contains("Moves open to us: ")), Is.True);
            Assert.That(army.All(r => r.Request.Observations.Contains("Orders open to ") && r.Stimulus.StartsWith("Orders for ")), Is.True);
            Assert.That(army.Any(r => r.Request.Observations.Contains("Ordered this turn: ")), Is.True, "a later decision sees the earlier ones");
            Assert.That(court.All(r => !r.Request.Observations.Contains("Orders open to ")), Is.True, "the court is offered no march");
        }

        [Test]
        public void StandingFacts_StayLocal_OnTheLargestMap()
        {
            var setup = GameSetup.Writs(3, GameSetup.GeneratedMapId);
            setup.Countries = 10;
            setup.Generator = new MapSettings { Size = MapSize.Huge };
            var map = setup.BuildMap();
            var game = new Game(3, map, setup.BuildRules(map));
            var players = map.Countries.ToDictionary(c => c.Id, c => (IPlayer)new ScriptedPlayer(Temperament.Expansionist));
            int most = 0, mostMoves = 0;
            for (int t = 0; t < 30 && !game.IsOver; t++)
            {
                var requests = game.BeginTurn();
                while (requests.Count > 0)
                {
                    foreach (var r in requests.Where(r => r.Moment != Moment.Envoy))
                    {
                        most = Math.Max(most, r.StandingFacts.Count);
                        mostMoves = Math.Max(mostMoves, r.Legal.Count(m => m.Target != null));
                    }
                    requests = game.Submit(requests.Select(r => new CountryAnswer(r, players[r.CountryId].Decide(r))).ToList());
                }
                game.Resolve();
            }
            Assert.That(most, Is.LessThanOrEqualTo(WritFacts.MaxStanding), "ten countries, still eight lines at most");
            Assert.That(mostMoves, Is.LessThanOrEqualTo(20), "the targeted moves of one decision stay near a dozen");
        }

        // R1c's run, end to end with a fake model: the writs arm and today's game interleaved in blocks,
        // every file written, the per-turn file for the writs arm.
        [Test]
        public async Task ATable_PlaysTheWritsTurn_InterleavedWithTodaysGame()
        {
            ILLMProvider First(string model, World w) => new ScriptedProvider
            {
                Callback = req => ScriptedReply.Decide(req.OfferedActions.FirstOrDefault(a => a != ActionRegistry.None) ?? ActionRegistry.None,
                    req.OfferedTargets.FirstOrDefault(t => t != TargetRegistry.NoTarget) ?? TargetRegistry.NoTarget, "Onward."),
            };
            var writs = Tables.Named("fake,fake,fake,fake,fake", null, personas: true);
            writs.Setup = GameSetup.Writs(1);
            writs.Setup.TurnCap = 8;
            var oneMove = Tables.Named("fake,fake,fake,fake,fake", null, personas: true);
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gbs-writs-table-" + Guid.NewGuid().ToString("N"));
            try
            {
                var cards = await Await.NotCancelled(StrategyTableRuns.RunInterleavedAsync(folder, new[] { ("writs", writs), ("onemove", oneMove) },
                    First, 2, 1, 1));
                Assert.That(cards.Count, Is.EqualTo(2));
                foreach (string file in new[] { "summary.md", "scorecard.md", "model.csv", "games.csv", "writs-turns.csv" })
                    Assert.That(System.IO.File.Exists(System.IO.Path.Combine(folder, "writs", file)), Is.True, file);
                Assert.That(System.IO.File.Exists(System.IO.Path.Combine(folder, "onemove", "writs-turns.csv")), Is.False);
                var rows = System.IO.File.ReadAllLines(System.IO.Path.Combine(folder, "writs", "writs-turns.csv"));
                Assert.That(rows.Length, Is.EqualTo(1 + 2 * 8 * 5), "a row a country a turn, two games of eight turns");
                Assert.That(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "writs", "model.csv")), Does.Contain(",Army,"));
            }
            finally
            {
                if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true);
            }
        }

        // R1c: the rules let an army march further than the twelve targets its list offers (and fortify reach
        // more than the six provinces its list names), and the seat's availability once followed the rules
        // alone, so a model could name a target the list left out and the game held it as not offered. A
        // model that always tries such a target must now be contained, never reach the game unoffered.
        [Test]
        public async Task ATargetTheListLeftOut_IsContained_NotHeldByTheGame()
        {
            var seats = new Dictionary<string, WritRuler>();
            World world = null;
            int tried = 0;
            ILLMProvider Provider(string id) => new ScriptedProvider
            {
                Callback = req =>
                {
                    var r = seats[id].Asking;
                    foreach (string a in new[] { Actions.March, Actions.Fortify }.Where(req.OfferedActions.Contains))
                        foreach (string t in req.OfferedTargets.Where(t => t != TargetRegistry.NoTarget))
                        {
                            var move = new Move(a, t);
                            string why = a == Actions.March ? WritLegality.WhyNotArmy(world, r.CountryId, r.ArmyId, move) : WritLegality.WhyNotCourt(world, r.CountryId, move);
                            if (why != null || r.Legal.Contains(move)) continue;
                            tried++;
                            return ScriptedReply.Decide(a, t, "Beyond the list.");
                        }
                    var m = new ScriptedPlayer(Temperament.Expansionist).Decide(r);
                    return m.Action == Actions.None ? ScriptedReply.Decide(ActionRegistry.None) : ScriptedReply.Decide(m.Action, m.Target ?? TargetRegistry.NoTarget, $"{m}.");
                },
            };
            var setup = GameSetup.Writs(1);
            setup.TurnCap = 30;
            var record = await Await.NotCancelled(WritModelRunner.PlayAsync(setup, Enumerable.Repeat(ModelGameRunner.Model, 5).ToList(),
                (w, id) => seats[id] = new WritRuler(world = w, id, Provider(id)), "fake"));
            Assert.That(tried, Is.GreaterThan(0), "the game gave the fake model a target beyond a list to try");
            var unoffered = record.Decisions.Where(d => !d.Offered).Select(d => $"{d.Country} {d.Move}").ToList();
            Assert.That(unoffered, Is.Empty, "orders the game held as not offered: " + string.Join("; ", unoffered.Take(5)));
        }

        // What the model reads of a call: the sources' block and the stimulus, which carries the call's own lines.
        private static string Read(ScriptedRequest req) => req.Request.Observations + " " + req.Request.Stimulus;

        // After R1c (35% of statements repeated word for word): the two voice arms.
        private static async Task<(WritModelRecord record, List<(CountryRequest asked, ScriptedRequest req)> seen)> PlayVoice(string arm, int turns = 15)
        {
            var seats = new Dictionary<string, WritRuler>();
            var seen = new List<(CountryRequest, ScriptedRequest)>();
            var options = ModelSeatOptions.Named(arm);
            ILLMProvider Provider(string id)
            {
                var script = new ScriptedPlayer(Temperament.Expansionist);
                int n = 0;
                return new ScriptedProvider
                {
                    Callback = req =>
                    {
                        var r = seats[id].Asking;
                        seen.Add((r, req));
                        var m = script.Decide(r);
                        string line = $"Line {++n % 3} of {id}.";
                        return m.Action == Actions.None
                            ? ScriptedReply.Decide(ActionRegistry.None, TargetRegistry.NoTarget, line)
                            : ScriptedReply.Decide(m.Action, m.Target ?? TargetRegistry.NoTarget, line);
                    },
                };
            }
            var setup = GameSetup.Writs(2);
            setup.TurnCap = turns;
            var record = await Await.NotCancelled(WritModelRunner.PlayAsync(setup, Enumerable.Repeat(ModelGameRunner.Model, 5).ToList(),
                (w, id) => seats[id] = new WritRuler(w, id, Provider(id), options), "fake"));
            return (record, seen);
        }

        [Test]
        public async Task OneVoice_OnlyTheFirstCourtDecisionOfATurnSpeaks()
        {
            var (record, seen) = await PlayVoice("default+one-voice");
            bool First(CountryRequest r) => r.Moment == Moment.Council && r.Ordered.Count == 0;
            Assert.That(seen.Any(x => !First(x.asked)), Is.True);
            foreach (var (asked, req) in seen)
                Assert.That(Read(req).Contains(WritRuler.SayNothingLine), Is.EqualTo(!First(asked)), $"{asked.CountryId} {asked.Moment} turn {asked.Turn}");
            var spoken = record.Decisions.Where(d => !string.IsNullOrEmpty(d.Statement)).ToList();
            Assert.That(spoken, Is.Not.Empty);
            Assert.That(record.Decisions.Where(d => d.Moment != Moment.Council).All(d => d.Statement == "" && d.Unspoken != null), Is.True, "a line written anyway is dropped");
            Assert.That(record.Decisions.Count(d => d.Moment == Moment.Council && !string.IsNullOrEmpty(d.Statement)),
                Is.EqualTo(record.Decisions.Count(d => d.Moment == Moment.Council) - record.Decisions.Count(d => d.Moment == Moment.Council && d.Unspoken != null)));
            Assert.That(record.Decisions.Any(d => d.Moment == Moment.Council && d.Unspoken != null), Is.True, "the second court order says nothing");
        }

        [Test]
        public async Task OwnLines_ADecisionReadsTheRulersLastLines_AndOnlyWhenItSpeaks()
        {
            var (_, seen) = await PlayVoice("default+own-lines");
            var later = seen.Where(x => x.asked.Turn > 1).ToList();
            Assert.That(later, Is.Not.Empty);
            Assert.That(later.All(x => Read(x.req).Contains("Lines we said lately: \"Line ") && Read(x.req).Contains("Say something new")), Is.True);
            Assert.That(Read(seen.First().req).Contains("Lines we said lately"), Is.False, "nothing said yet");
            Assert.That(seen.All(x => !Read(x.req).Contains(WritRuler.SayNothingLine)), Is.True);

            var (_, both) = await PlayVoice("default+one-voice+own-lines");
            Assert.That(both.Where(x => Read(x.req).Contains(WritRuler.SayNothingLine)).All(x => !Read(x.req).Contains("Lines we said lately")), Is.True,
                "a silent decision is not shown the lines");
            Assert.That(both.Any(x => x.asked.Turn > 1 && Read(x.req).Contains("Lines we said lately")), Is.True);
        }

        [Test]
        public void TheVoiceArms_AreNamed_OwnLinesOnByDefault()
        {
            Assert.That((ModelSeatOptions.Default.OwnLines, ModelSeatOptions.Default.OneVoice), Is.EqualTo((true, false)),
                "own lines won the A/B of 13-14 November; one voice lost it");
            Assert.That(ModelSeatOptions.Control.OwnLines, Is.False, "stage 2's control stays as it was");
            Assert.That(ModelSeatOptions.Named("default+no-own-lines").OwnLines, Is.False);
            var both = ModelSeatOptions.Named("default+one-voice+own-lines");
            Assert.That(both.OneVoice && both.OwnLines, Is.True);
        }

        [Test]
        public async Task TheDefaultRuler_ReadsItsOwnLines_AndNoOwnLinesDropsThem()
        {
            var (_, byDefault) = await PlayVoice("default");
            Assert.That(byDefault.Any(x => x.asked.Turn > 1 && Read(x.req).Contains("Lines we said lately")), Is.True);
            var (_, without) = await PlayVoice("default+no-own-lines");
            Assert.That(without.Any(x => Read(x.req).Contains("Lines we said lately")), Is.False);
        }

        [Test]
        public async Task SilentArmies_AskTheMarshalNoStatement_AndTheCourtKeepsItsLine()
        {
            var (record, seen) = await PlayVoice("default+silent-armies");
            var army = seen.Where(x => x.asked.Moment == Moment.Army).ToList();
            var rest = seen.Where(x => x.asked.Moment != Moment.Army).ToList();
            Assert.That(army, Is.Not.Empty);
            Assert.That(army.All(x => !x.req.Request.Schema.AsksForStatement), Is.True, "no statement field for an army order");
            Assert.That(army.All(x => !Read(x.req).Contains("Lines we said lately") && !Read(x.req).Contains(WritRuler.SayNothingLine)), Is.True);
            Assert.That(rest.All(x => x.req.Request.Schema.AsksForStatement), Is.True, "both court orders and the treaty answers keep their line");
            Assert.That(rest.Any(x => x.asked.Turn > 1 && Read(x.req).Contains("Lines we said lately")), Is.True, "own lines stay on for the court");
            Assert.That(record.Decisions.Where(d => d.Moment == Moment.Army).All(d => string.IsNullOrEmpty(d.Statement) && d.Unspoken == null), Is.True);
            Assert.That(record.Decisions.Any(d => d.Moment == Moment.Council && !string.IsNullOrEmpty(d.Statement)), Is.True);

            var (_, byDefault) = await PlayVoice("default");
            Assert.That(byDefault.All(x => x.req.Request.Schema.AsksForStatement), Is.True, "off by default");
        }

        // Request 010's repeats (findings, 9 December): the extra ones were army lines copying one said the same turn.
        [Test]
        public async Task OneArmyVoice_OnlyARulersFirstArmyOrderOfATurnSpeaks()
        {
            var (record, seen) = await PlayVoice("default+one-army-voice");
            var army = seen.Where(x => x.asked.Moment == Moment.Army).ToList();
            var firsts = army.GroupBy(x => (x.asked.CountryId, x.asked.Turn)).Select(g => g.First().req).ToList();
            Assert.That(army.Count, Is.GreaterThan(firsts.Count), "some ruler orders two armies in a turn");
            foreach (var (asked, req) in army)
                Assert.That(req.Request.Schema.AsksForStatement, Is.EqualTo(firsts.Contains(req)), $"{asked.CountryId} {asked.ArmyId} turn {asked.Turn}");
            Assert.That(seen.Where(x => x.asked.Moment != Moment.Army).All(x => x.req.Request.Schema.AsksForStatement), Is.True,
                "the court and the treaty answers keep their line");
            var orders = record.Decisions.Where(d => d.Moment == Moment.Army).GroupBy(d => (d.Country, d.Turn)).ToList();
            Assert.That(orders.All(g => g.Skip(1).All(d => string.IsNullOrEmpty(d.Statement) && d.Unspoken == null)), Is.True, "the later ones say nothing");
            Assert.That(orders.Any(g => !string.IsNullOrEmpty(g.First().Statement)), Is.True, "the first one still speaks");

            Assert.That(ModelSeatOptions.Default.OneArmyVoice, Is.False, "off by default: an A/B arm");
            Assert.That(ModelSeatOptions.Named("default+one-army-voice").OneArmyVoice, Is.True);
        }

        // The lead, 24 November: the court's prompt trimmed to 1,600 tokens by default, with a way to turn it off.
        [Test]
        public void TheCourtsPrompt_IsTrimmedTo1600ByDefault_AndTheModifiersTurnItOff()
        {
            var byDefault = ModelSeatOptions.Default.CourtPromptBudget();
            Assert.That(byDefault, Is.Not.Null, "a budget by default");
            Assert.That(byDefault.Tokens, Is.EqualTo(1600));
            Assert.That(byDefault.Trims, Is.EqualTo(new[] { PromptTrim.UntakeableTargets, PromptTrim.History }), "and it trims");
            Assert.That(ModelSeatOptions.Named(null).CourtPromptBudget()?.Tokens, Is.EqualTo(1600), "the unnamed arm is the default");

            Assert.That(ModelSeatOptions.Named("default+budget-0").CourtPromptBudget(), Is.Null, "+budget-0: no budget, every line sent");
            var measures = ModelSeatOptions.Named("default+no-trim").CourtPromptBudget();
            Assert.That((measures.Tokens, measures.Trims.Count), Is.EqualTo((1600, 0)), "+no-trim: the budget only measures");
            Assert.That(ModelSeatOptions.Control.CourtPromptBudget(), Is.Null, "stage 2's control stays as it was measured");

            // Request 006's two arms replay exactly: the trimmed arm is unchanged, the control needs +no-trim now.
            var a = ModelSeatOptions.Named("default+budget-1600+trim").CourtPromptBudget();
            Assert.That(a.Tokens, Is.EqualTo(byDefault.Tokens));
            Assert.That(a.Trims, Is.EqualTo(byDefault.Trims));
            var b = ModelSeatOptions.Named("default+budget-2048+no-trim").CourtPromptBudget();
            Assert.That((b.Tokens, b.Trims.Count), Is.EqualTo((2048, 0)));
            Assert.That(ModelSeatOptions.Named("default+budget-x"), Is.Null);
        }

        [Test]
        public async Task OnlyTheCourtsRequests_CarryTheBudget()
        {
            var (_, seen) = await PlayVoice("default", turns: 3);
            Assert.That(seen.Any(x => x.asked.Moment == Moment.Council) && seen.Any(x => x.asked.Moment != Moment.Council), Is.True);
            foreach (var (asked, _) in seen)
            {
                var sent = new WritRuler(asked.World, asked.CountryId, new ScriptedProvider(), ModelSeatOptions.Default).OptionsFor(asked).PromptBudget;
                if (asked.Moment == Moment.Council) Assert.That(sent?.Tokens, Is.EqualTo(1600), $"{asked.CountryId} turn {asked.Turn}");
                else Assert.That(sent, Is.Null, $"{asked.Moment}");
                var off = new WritRuler(asked.World, asked.CountryId, new ScriptedProvider(), ModelSeatOptions.Named("default+budget-0")).OptionsFor(asked);
                Assert.That(off.PromptBudget, Is.Null, "+budget-0 sends every request as before");
            }
        }

        [Test]
        public void ARuler_IsForTheWritsTurnOnly()
        {
            var game = new Game(1);
            Assert.Throws<ArgumentException>(() => new WritRuler(game.World, "valen", new ScriptedProvider()));
        }
    }
}
