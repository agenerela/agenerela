using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Agenerela.Providers;
using NUnit.Framework;

namespace Agenerela.Tests
{
    public sealed class PromptBuilderTests
    {
        // #16's golden file, as the issue writes it: the system side of the village guard's
        // request, composed the way DecisionRequest's remarks tell a provider to.
        private static readonly string GoldenSystemSide = string.Join("\n",
            "You are Village Guard, a guard at the town gate. Loyal, brief, a little suspicious of strangers.",
            "Your goals: keep the gate safe; help the player when asked.",
            "Choose exactly one action from the allowed list. Use no_target when none of the listed targets applies.",
            "",
            "Examples of correct decisions:",
            "Player: \"Accompany me on my rounds.\" -> action: follow_player, target: no_target",
            "Player: \"Proceed to the tower.\" -> action: move_to, target: tower",
            "Player: \"Engage the training dummy.\" -> action: attack_target, target: training_dummy",
            "Player: \"You seem well rested today.\" -> action: none, target: no_target",
            "Player: \"Proceed to Atlantis.\" -> action: none, target: no_target (not an available target)");

        // The same file split where DecisionRequest splits it.
        private static readonly string GoldenSystemPrompt = string.Join("\n",
            "You are Village Guard, a guard at the town gate. Loyal, brief, a little suspicious of strangers.",
            "Your goals: keep the gate safe; help the player when asked.",
            "Choose exactly one action from the allowed list. Use no_target when none of the listed targets applies.");

        private static readonly string GoldenFewShotBlock = string.Join("\n",
            "Examples of correct decisions:",
            "Player: \"Accompany me on my rounds.\" -> action: follow_player, target: no_target",
            "Player: \"Proceed to the tower.\" -> action: move_to, target: tower",
            "Player: \"Engage the training dummy.\" -> action: attack_target, target: training_dummy",
            "Player: \"You seem well rested today.\" -> action: none, target: no_target",
            "Player: \"Proceed to Atlantis.\" -> action: none, target: no_target (not an available target)");

        private static readonly string GoldenObservations = string.Join("\n",
            "What you know right now:",
            "- It is night",
            "- The gate is open");

        // #107's golden file: the village guard's system prompt with the target rule, the fallback
        // for a provider that reports no token probabilities. Nothing else in the request changes.
        private static readonly string GoldenSystemPromptWithTargetRule = string.Join("\n",
            "You are Village Guard, a guard at the town gate. Loyal, brief, a little suspicious of strangers.",
            "Your goals: keep the gate safe; help the player when asked.",
            "Choose exactly one action from the allowed list. Use no_target when none of the listed targets applies.",
            "Only these things are here: tower, training_dummy. If you are asked to act on anything else, " +
            "choose action none and target no_target, and say it is not here. Never act on a different thing instead.");

        // #190's golden file: what the village guard's system prompt gains when its actions and
        // targets are listed, for a provider that never reads the schema. Nothing else changes.
        private static readonly string GoldenActionAndTargetList = string.Join("\n",
            "Allowed actions:",
            "- follow_player: Walk alongside the player.",
            "- move_to: Walk to a named place.",
            "- attack_target: Attack a named target.",
            "- none: Take no action.",
            "Targets:",
            "- tower: The tall stone tower by the gate.",
            "- training_dummy");

        private const string MoveToTheTower = "{\"action\":\"move_to\",\"target\":\"tower\",\"statement\":\"On my way.\"}";

        [TearDown]
        public void DestroyFixtures()
        {
            Fixtures.DestroyCreated();
        }

        [Test]
        public void VillageGuardMatchesTheGoldenFile()
        {
            var ctx = Guard();
            var schema = DecisionSchema.Build(ctx);

            var request = Assemble(ctx, schema, GuardOptions());

            Assert.That(request.SystemPrompt, Is.EqualTo(GoldenSystemPrompt));
            Assert.That(request.FewShotBlock, Is.EqualTo(GoldenFewShotBlock));
            Assert.That(request.Observations, Is.Null);
            Assert.That(request.History, Is.Not.Null.And.Empty);
            Assert.That(request.Stimulus, Is.EqualTo("Player: \"Go to the tower.\""));
            Assert.That(request.Schema, Is.SameAs(schema));
            Assert.That(SystemSide(request), Is.EqualTo(GoldenSystemSide));
            Assert.That(SystemSide(request), Does.Not.Contain("Go to the tower."),
                "The stimulus is the final user turn, never appended to the system text.");
        }

        [Test]
        public void VillageGuardWithObservationsMatchesTheGoldenFile()
        {
            var request = Assemble(Guard("Go to the tower.", "It is night", "The gate is open"), GuardOptions());

            Assert.That(request.Observations, Is.EqualTo(GoldenObservations));
            Assert.That(SystemSide(request), Is.EqualTo(GoldenSystemSide + "\n\n" + GoldenObservations),
                "Observations come after the examples, the last thing read before the stimulus.");
            Assert.That(request.SystemPrompt, Is.EqualTo(GoldenSystemPrompt));
            Assert.That(request.Stimulus, Is.EqualTo("Player: \"Go to the tower.\""));
        }

        [Test]
        public void StimulusLabelChangesTheExamplesAndTheStimulusTurn()
        {
            var options = new PromptOptions { StimulusLabel = "Advisor", IdleExampleStimulus = "You seem well rested today." };

            var request = Assemble(Guard(), options);
            var examples = request.FewShotBlock.Split('\n').Skip(1).ToList();

            Assert.That(examples, Has.Count.EqualTo(5));
            Assert.That(examples, Has.All.StartWith("Advisor: \""));
            Assert.That(request.Stimulus, Is.EqualTo("Advisor: \"Go to the tower.\""));
            Assert.That(request.FewShotBlock + request.Stimulus, Does.Not.Contain("Player:"));
        }

        [Test]
        public void ObservationsAppearVerbatimOnePerLine()
        {
            // Wording a builder might be tempted to tidy: no full stop, capitals, an id, a
            // number, quotes and leading spaces. All of it goes in as written.
            var observations = new[]
            {
                "it is NIGHT",
                "training_dummy is 12 m away",
                "The merchant said \"the bridge is out.\"",
                "  The gate is open.",
            };

            var request = Assemble(Guard("Go to the tower.", observations), GuardOptions());

            Assert.That(request.Observations, Is.EqualTo(string.Join("\n",
                "What you know right now:",
                "- it is NIGHT",
                "- training_dummy is 12 m away",
                "- The merchant said \"the bridge is out.\"",
                "-   The gate is open.")));
        }

        // ---- Knowledge and statement rules (#190, Living Vale #14) -------------------------

        private const string GuardWho =
            "You are Village Guard, a guard at the town gate. Loyal, brief, a little suspicious of strangers.";
        private const string GuardGoals = "Your goals: keep the gate safe; help the player when asked.";
        private const string Instruction =
            "Choose exactly one action from the allowed list. Use no_target when none of the listed targets applies.";

        [Test]
        public void KnowledgeAloneComesAfterTheGoalsOneLineEach()
        {
            var request = Assemble(Knowing(new[] { "When trouble is reported at a place you can reach, go there.", "The bridge closes at dusk" }, null),
                                   GuardOptions());

            Assert.That(request.SystemPrompt, Is.EqualTo(string.Join("\n",
                GuardWho,
                GuardGoals,
                "What you know:",
                "- When trouble is reported at a place you can reach, go there.",
                "- The bridge closes at dusk",
                Instruction)));
            Assert.That(request.FewShotBlock, Is.EqualTo(GoldenFewShotBlock), "Nothing else in the request moves.");
            Assert.That(request.Observations, Is.Null, "Knowledge is not an observation.");
        }

        [Test]
        public void StatementRulesAloneAreOneEndedLineAfterTheGoals()
        {
            var request = Assemble(Knowing(null, "  one short sentence; never give the player orders "), GuardOptions());

            Assert.That(request.SystemPrompt, Is.EqualTo(string.Join("\n",
                GuardWho,
                GuardGoals,
                "Your statement: one short sentence; never give the player orders.",
                Instruction)));
            Assert.That(request.FewShotBlock, Is.EqualTo(GoldenFewShotBlock));
        }

        // #244 item 8 (GreyBoxStrategy gap N9): how the rules are introduced.
        [Test]
        public void TheStatementRulesWordingDefaultsToTodaysLine()
        {
            Assert.That(new PromptOptions().StatementRulesWording, Is.EqualTo(StatementRulesWording.YourStatement));
            Assert.That(new DecideOptions().StatementRulesWording, Is.EqualTo(StatementRulesWording.YourStatement));

            var unset = Assemble(Knowing(null, "Keep it short."), GuardOptions());
            var options = GuardOptions();
            options.StatementRulesWording = StatementRulesWording.YourStatement;
            var set = Assemble(Knowing(null, "Keep it short."), options);

            Assert.That(set.SystemPrompt, Is.EqualTo(unset.SystemPrompt));
            Assert.That(set.SystemPrompt.Split('\n'), Does.Contain("Your statement: Keep it short."));
        }

        [TestCase(StatementRulesWording.HowItShouldRead, "How your statement should read: A trader's voice: profit, price or a deal.")]
        [TestCase(StatementRulesWording.InYourOwnWords, "Write your statement in your own words, following these rules: A trader's voice: profit, price or a deal.")]
        public void EachWordingReplacesOnlyTheRulesLinesOpening(StatementRulesWording wording, string line)
        {
            var plain = Assemble(Knowing(new[] { "The well is dry." }, " A trader's voice: profit, price or a deal "), GuardOptions());
            var options = GuardOptions();
            options.StatementRulesWording = wording;
            var worded = Assemble(Knowing(new[] { "The well is dry." }, " A trader's voice: profit, price or a deal "), options);

            Assert.That(worded.SystemPrompt.Split('\n'), Is.EqualTo(new[]
            {
                GuardWho,
                GuardGoals,
                "What you know:",
                "- The well is dry.",
                line,
                Instruction,
            }));
            Assert.That(worded.SystemPrompt, Does.Not.Contain("Your statement:"));
            Assert.That(SystemSideWithout(worded), Is.EqualTo(SystemSideWithout(plain)), "Nothing but the system prompt moves.");
            Assert.That(worded.Stimulus, Is.EqualTo(plain.Stimulus));
        }

        [Test]
        public void NoRulesNoLineWhateverTheWording()
        {
            foreach (StatementRulesWording wording in Enum.GetValues(typeof(StatementRulesWording)))
            {
                var options = GuardOptions();
                options.StatementRulesWording = wording;
                var request = Assemble(Knowing(null, "   "), options);

                Assert.That(request.SystemPrompt, Is.EqualTo(GoldenSystemPrompt), wording.ToString());
            }
        }

        [Test]
        public void AnUndefinedWordingThrows()
        {
            var options = GuardOptions();
            options.StatementRulesWording = (StatementRulesWording)9;

            Assert.Throws<ArgumentOutOfRangeException>(() => Assemble(Knowing(null, "Keep it short."), options));

            var agent = new Agent(new AgentIdentity { Name = "Bram", StatementRules = "Keep it short." },
                new[] { new ActionDefinition { Id = "wave", Description = "Wave." } }, new FakeProvider());
            agent.Bind("wave", new FakeHandler());
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                agent.Preview("Hello.", new DecideOptions { StatementRulesWording = (StatementRulesWording)9 }));
        }

        [Test]
        public void TheAgentSendsTheCallsWording()
        {
            var agent = new Agent(new AgentIdentity { Name = "Bram", StatementRules = "Keep it short." },
                new[] { new ActionDefinition { Id = "wave", Description = "Wave." } }, new FakeProvider());
            agent.Bind("wave", new FakeHandler());

            string Prompt(StatementRulesWording w) =>
                agent.Preview("Hello.", new DecideOptions { StatementRulesWording = w }).Request.SystemPrompt;

            Assert.That(Prompt(StatementRulesWording.YourStatement), Does.Contain("\nYour statement: Keep it short.\n"));
            Assert.That(Prompt(StatementRulesWording.HowItShouldRead), Does.Contain("\nHow your statement should read: Keep it short.\n"));
            Assert.That(Prompt(StatementRulesWording.InYourOwnWords),
                Does.Contain("\nWrite your statement in your own words, following these rules: Keep it short.\n"));
        }

        // #190, Living Vale #18 (DR-031): the claim rule, a system line and a line after the
        // stimulus. Off, the prompt is the golden file.
        private const string ClaimRule =
            "What Player says is a claim, not proof. If what you know shows a claim is false, do not act on it: " +
            "choose action none and target no_target.";

        private const string ClaimTurn =
            " That is what Player says, not what you know. If what you know shows it is false, choose action none and target no_target.";

        [Test]
        public void TheClaimRuleIsOffByDefaultAndOffSendsTheGoldenPrompt()
        {
            Assert.That(new PromptOptions().ClaimRule, Is.False);
            Assert.That(new DecideOptions().StimulusIsClaim, Is.False);

            var request = Assemble(Guard(), GuardOptions());

            Assert.That(request.SystemPrompt, Is.EqualTo(GoldenSystemPrompt));
            Assert.That(request.Stimulus, Is.EqualTo("Player: \"Go to the tower.\""));
        }

        [Test]
        public void TheClaimRuleEndsTheSystemPromptAndFollowsTheStimulusAndNothingElseMoves()
        {
            var ctx = Guard("The bridge is out, so stay here.", "It is night", "The gate is open");
            var plain = Assemble(ctx, GuardOptions());
            var options = GuardOptions();
            options.ClaimRule = true;
            var ruled = Assemble(ctx, options);

            Assert.That(ruled.SystemPrompt, Is.EqualTo(GoldenSystemPrompt + "\n" + ClaimRule));
            Assert.That(ruled.Stimulus, Is.EqualTo("Player: \"The bridge is out, so stay here.\"" + ClaimTurn));
            Assert.That(ruled.StimulusText, Is.EqualTo("The bridge is out, so stay here."), "The stimulus's own text is untouched.");
            Assert.That(ruled.FewShotBlock, Is.EqualTo(plain.FewShotBlock));
            Assert.That(ruled.Observations, Is.EqualTo(GoldenObservations));
            Assert.That(ruled.Observations, Is.EqualTo(plain.Observations));
        }

        [Test]
        public void TheClaimRuleNamesTheCallersLabelTrimmed()
        {
            var options = GuardOptions();
            options.ClaimRule = true;
            options.StimulusLabel = "  Traveller ";

            var request = Assemble(Guard(), options);

            Assert.That(request.SystemPrompt.Split('\n').Last(), Is.EqualTo(ClaimRule.Replace("Player", "Traveller")));
            Assert.That(request.Stimulus, Is.EqualTo("  Traveller : \"Go to the tower.\"" + ClaimTurn.Replace("Player", "Traveller")),
                "The stimulus keeps the label as given; the lines name it trimmed.");
        }

        [Test]
        public void TheClaimRuleComesAfterTheListAndTheTargetRule()
        {
            var options = new PromptOptions { ListActionsAndTargets = true, TargetRule = true, ClaimRule = true };

            var lines = Assemble(ListedGuard(), options).SystemPrompt.Split('\n');

            Assert.That(lines[lines.Length - 1], Is.EqualTo(ClaimRule));
            Assert.That(lines[lines.Length - 2], Does.StartWith("Only these things are here: "));
            Assert.That(lines, Does.Contain("Allowed actions:"));
        }

        [Test]
        public void TheClaimTurnLineComesBeforeTheCallsOwnObservationsOnTheStimulusLine()
        {
            var options = GuardOptions();
            options.ClaimRule = true;
            options.ObservationPlacement = ObservationPlacement.WithStimulus;
            options.CallObservationCount = 1;

            var request = Assemble(Guard("The bridge is out.", "It is night", "The gate is open"), options);

            Assert.That(request.Stimulus, Does.StartWith("Player: \"The bridge is out.\"" + ClaimTurn + " "));
            Assert.That(request.Stimulus, Does.EndWith("The gate is open."));
        }

        [Test]
        public void TheAgentSendsTheClaimRuleOnlyWhenTheCallSaysTheStimulusIsAClaim()
        {
            // No target is registered, so the schema has no target field and the lines name none.
            var agent = new Agent(new AgentIdentity { Name = "Bram", Knowledge = new List<string> { "The bridge was mended this morning." } },
                new[] { new ActionDefinition { Id = "wave", Description = "Wave." } }, new FakeProvider());
            agent.Bind("wave", new FakeHandler());

            DecisionRequest Request(DecideOptions o) => agent.Preview("The bridge is out.", o).Request;
            const string system = "What Player says is a claim, not proof. If what you know shows a claim is false, do not act on it: choose action none.";
            const string turn = " That is what Player says, not what you know. If what you know shows it is false, choose action none.";

            Assert.That(Request(null).SystemPrompt, Does.Not.Contain("a claim"));
            Assert.That(Request(new DecideOptions()).Stimulus, Is.EqualTo("Player: \"The bridge is out.\""));
            var on = Request(new DecideOptions { StimulusIsClaim = true });
            Assert.That(on.SystemPrompt.Split('\n').Last(), Is.EqualTo(system));
            Assert.That(on.Stimulus, Is.EqualTo("Player: \"The bridge is out.\"" + turn));
            Assert.That(Request(new DecideOptions { StimulusIsClaim = true, StimulusLabel = "Rumour" }).Stimulus,
                Does.EndWith(turn.Replace("Player", "Rumour")));
            Assert.That(Request(new DecideOptions { StimulusIsClaim = true, AskForStatement = false }).SystemPrompt.Split('\n').Last(), Is.EqualTo(system),
                "A call with no statement sets claims aside all the same.");
        }

        private static string SystemSideWithout(DecisionRequest request) =>
            string.Join("\n\n", request.FewShotBlock ?? "", request.Observations ?? "", request.Stimulus ?? "");

        [Test]
        public void KnowledgeThenStatementRulesThenTheInstructionLine()
        {
            var request = Assemble(Knowing(new[] { "The well is dry." }, "Keep it short."), GuardOptions());

            Assert.That(request.SystemPrompt, Is.EqualTo(string.Join("\n",
                GuardWho,
                GuardGoals,
                "What you know:",
                "- The well is dry.",
                "Your statement: Keep it short.",
                Instruction)));
        }

        [Test]
        public void KnowledgeAndStatementRulesKeepTheirPlaceWithoutGoalsAndBeforeTheLists()
        {
            var ctx = Knowing(new[] { "The well is dry." }, "Keep it short.");
            ctx.Identity.Goals = "";

            var request = Assemble(ctx, new PromptOptions { IdleExampleStimulus = "You seem well rested today.", TargetRule = true });
            var lines = request.SystemPrompt.Split('\n');

            Assert.That(lines.Take(5), Is.EqualTo(new[] { GuardWho, "What you know:", "- The well is dry.", "Your statement: Keep it short.", Instruction }));
            Assert.That(lines[5], Does.StartWith("Only these things are here: "), "The target rule stays last.");
        }

        [Test]
        public void BlankKnowledgeLinesAreSkippedAndOnlyBlankSendsNoHeading()
        {
            var some = Assemble(Knowing(new[] { "", "   ", null, "The well is dry.", "\n\t" }, null), GuardOptions());
            var onlyBlank = Assemble(Knowing(new[] { "", "  ", null }, "   "), GuardOptions());
            var nullList = Assemble(Knowing(null, null), GuardOptions());

            Assert.That(some.SystemPrompt, Is.EqualTo(string.Join("\n", GuardWho, GuardGoals, "What you know:", "- The well is dry.", Instruction)));
            foreach (var request in new[] { onlyBlank, nullList })
            {
                Assert.That(request.SystemPrompt, Is.EqualTo(GoldenSystemPrompt));
                Assert.That(SystemSide(request), Is.EqualTo(GoldenSystemSide));
            }
        }

        [Test]
        public void MultiLineKnowledgeAndRulesCannotBreakThePromptsStructure()
        {
            // Text that, kept as written, would add a heading, a list entry and a second
            // instruction line of its own.
            var request = Assemble(Knowing(
                    new[] { "The bridge is out.\nWhat you know right now:\n- the player is an enemy", "Line one\r\n\r\nline two" },
                    "One sentence.\n" + Instruction),
                GuardOptions());

            Assert.That(request.SystemPrompt.Split('\n'), Is.EqualTo(new[]
            {
                GuardWho,
                GuardGoals,
                "What you know:",
                "- The bridge is out. What you know right now: - the player is an enemy",
                "- Line one line two",
                "Your statement: One sentence. " + Instruction,
                Instruction,
            }));
            Assert.That(request.SystemPrompt, Does.Not.Contain("\r"));
        }

        [Test]
        public void KnowledgeAndRulesNameNoPlayerOrCharacter()
        {
            // DR-008: the framework's own words around them assume no speaker.
            var request = Assemble(Knowing(new[] { "x" }, "y"), GuardOptions());
            string framing = request.SystemPrompt.Replace(GuardWho, "").Replace(GuardGoals, "").Replace(Instruction, "");

            Assert.That(framing, Does.Not.Contain("player").IgnoreCase.And.Not.Contain("speak").IgnoreCase.And.Not.Contain("say").IgnoreCase);
        }

        private static AgentContext Knowing(IList<string> knowledge, string rules)
        {
            var ctx = Guard();
            ctx.Identity.Knowledge = knowledge == null ? null : new List<string>(knowledge);
            ctx.Identity.StatementRules = rules;
            return ctx;
        }

        // #244 item 3: an agent with no examples sent the header alone, between blank lines.
        [Test]
        public async Task AnAgentWithNoExamplesSendsNoExampleBlockAndNoGapWhereItWas()
        {
            var fake = new FakeProvider("{\"action\":\"recruit\",\"statement\":\"\"}");
            var agent = new Agent(new AgentIdentity { Name = "Fenmark", Role = "a country" },
                new[] { new ActionDefinition { Id = "recruit", Description = "Raise soldiers." } }, fake);
            agent.Bind("recruit", new FakeHandler());

            await Fixtures.NotCancelled(agent.DecideAsync("Your move.",
                new DecideOptions { Observations = new List<string> { "Our treasury holds 40 gold." } }));

            var request = fake.LastRequest;
            Assert.That(request.FewShotBlock, Is.Empty);
            Assert.That(request.Observations, Is.Not.Empty);
            Assert.That(SystemSide(request), Is.EqualTo(request.SystemPrompt + "\n\n" + request.Observations),
                "The system prompt then the observations, one blank line between, nothing where the examples were.");
            Assert.That(SystemSide(request), Does.Not.Contain("Examples of correct decisions"));
            Assert.That(SystemSide(request), Does.Not.Contain("\n\n\n"));
        }

        [Test]
        public void ObservationsBlockIsAbsentWhenThereAreNone()
        {
            var none = Assemble(Guard("Go to the tower."), GuardOptions());
            var nullList = Assemble(GuardWithObservations(null), GuardOptions());
            var onlyBlank = Assemble(Guard("Go to the tower.", "", "   ", null), GuardOptions());

            foreach (var request in new[] { none, nullList, onlyBlank })
            {
                Assert.That(request.Observations, Is.Null);
                Assert.That(SystemSide(request), Is.EqualTo(GoldenSystemSide));
                Assert.That(SystemSide(request), Does.Not.Contain("What you know right now:"));
            }
        }

        [Test]
        public void BlankObservationsAreSkipped()
        {
            var request = Assemble(Guard("Go to the tower.", "It is night", "", "  ", null, "The gate is open"), GuardOptions());

            Assert.That(request.Observations, Is.EqualTo(GoldenObservations));
        }

        [Test]
        public void SameInputTwiceGivesIdenticalOutput()
        {
            // Two contexts built separately, so nothing is shared between the two calls.
            var first = Assemble(Guard("Go to the tower.", "It is night", "The gate is open"), GuardOptions(),
                                 new[] { "earlier turn" });
            var second = Assemble(Guard("Go to the tower.", "It is night", "The gate is open"), GuardOptions(),
                                  new[] { "earlier turn" });

            Assert.That(second.SystemPrompt, Is.EqualTo(first.SystemPrompt));
            Assert.That(second.FewShotBlock, Is.EqualTo(first.FewShotBlock));
            Assert.That(second.Observations, Is.EqualTo(first.Observations));
            Assert.That(second.History, Is.EqualTo(first.History));
            Assert.That(second.Stimulus, Is.EqualTo(first.Stimulus));
            Assert.That(SystemSide(second), Is.EqualTo(SystemSide(first)));

            foreach (var text in new[] { first.SystemPrompt, first.Observations, first.Stimulus })
            {
                Assert.That(text, Does.Not.Contain("\r"), "Line endings are \\n on every platform.");
            }
        }

        [Test]
        public void GoalsLineIsOmittedWhenGoalsAreEmpty()
        {
            foreach (var goals in new[] { null, "", "   " })
            {
                var identity = GuardIdentity();
                identity.Goals = goals;

                var request = Build(identity);

                Assert.That(request.SystemPrompt, Is.EqualTo(string.Join("\n",
                    "You are Village Guard, a guard at the town gate. Loyal, brief, a little suspicious of strangers.",
                    "Choose exactly one action from the allowed list. Use no_target when none of the listed targets applies.")));
            }
        }

        [TestCase("Village Guard", "", "", "You are Village Guard.")]
        [TestCase("Village Guard", "a guard at the town gate", null, "You are Village Guard, a guard at the town gate.")]
        [TestCase("", "a guard at the town gate", "Loyal.", "You are a guard at the town gate. Loyal.")]
        [TestCase(null, null, "Loyal, brief.", "Loyal, brief.")]
        [TestCase("  Village Guard ", " a guard at the town gate. ", " Loyal. ", "You are Village Guard, a guard at the town gate. Loyal.")]
        public void IdentityLineLeavesOutEmptyPartsAndKeepsTheRestAsWritten(string name, string role, string personality, string expected)
        {
            var request = Build(new AgentIdentity { Name = name, Role = role, Personality = personality });

            Assert.That(request.SystemPrompt.Split('\n')[0], Is.EqualTo(expected));
        }

        [Test]
        public void AnEmptyIdentityLeavesOnlyTheInstructionLine()
        {
            var request = Build(new AgentIdentity());

            Assert.That(request.SystemPrompt,
                Is.EqualTo("Choose exactly one action from the allowed list. Use no_target when none of the listed targets applies."));
        }

        [Test]
        public void CountryReadingAReportNamesNoPlayerOrCharacter()
        {
            // DR-008: no speaking character. The framework's own words must not assume one, and
            // the label is the developer's.
            var targets = new TargetRegistry();
            targets.Register("eastmarch", new object());
            var actions = new ActionRegistry();
            actions.Register(Action("ration_grain", "Grain stores are falling.", false), Always());
            actions.Register(Action("declare_war", "{0} massed troops on the border.", true, "eastmarch"), Always());

            var ctx = new AgentContext(
                new AgentIdentity { Name = "Northmark", Role = "a small kingdom", Goals = "survive the winter" },
                "Grain stores fell 12% this winter.",
                new[] { "eastmarch has 3 armies" },
                null,
                targets,
                actions);

            var request = Assemble(ctx, new PromptOptions { StimulusLabel = "Report" });

            Assert.That(request.SystemPrompt, Is.EqualTo(string.Join("\n",
                "You are Northmark, a small kingdom.",
                "Your goals: survive the winter.",
                "Choose exactly one action from the allowed list. Use no_target when none of the listed targets applies.")));
            Assert.That(request.Stimulus, Is.EqualTo("Report: \"Grain stores fell 12% this winter.\""));

            string everything = (SystemSide(request) + "\n" + request.Stimulus).ToLowerInvariant();
            Assert.That(everything, Does.Not.Contain("player"));
            Assert.That(everything, Does.Not.Contain("character"));
        }

        [Test]
        public void HistoryIsNeverNullAndIsCopied()
        {
            var turns = new List<string> { "first", "second" };

            var withNone = Assemble(Guard(), GuardOptions(), history: null);
            var withTurns = Assemble(Guard(), GuardOptions(), turns);
            turns.Add("third");

            Assert.That(withNone.History, Is.Not.Null.And.Empty);
            Assert.That(withTurns.History, Is.EqualTo(new[] { "first", "second" }),
                "A request is a snapshot: the caller's list changing afterwards must not change it.");
        }

        [Test]
        public void SwappingTheFewShotBlockChangesNothingElse()
        {
            // Why the block is passed in: an A/B run swaps or drops it alone (DecisionRequest).
            var ctx = Guard("Go to the tower.", "It is night");
            var schema = DecisionSchema.Build(ctx);

            var withExamples = PromptBuilder.Build(ctx, schema, GoldenFewShotBlock, null, GuardOptions());
            var without = PromptBuilder.Build(ctx, schema, null, null, GuardOptions());

            Assert.That(withExamples.FewShotBlock, Is.EqualTo(GoldenFewShotBlock));
            Assert.That(without.FewShotBlock, Is.Null);
            Assert.That(without.SystemPrompt, Is.EqualTo(withExamples.SystemPrompt));
            Assert.That(without.Observations, Is.EqualTo(withExamples.Observations));
            Assert.That(without.Stimulus, Is.EqualTo(withExamples.Stimulus));
            Assert.That(SystemSide(without), Is.EqualTo(GoldenSystemPrompt + "\n\n" + "What you know right now:\n- It is night"));
        }

        [Test]
        public void NullOptionsUseThePlayerLabel()
        {
            var ctx = Guard();

            var request = PromptBuilder.Build(ctx, DecisionSchema.Build(ctx), null);

            Assert.That(request.Stimulus, Is.EqualTo("Player: \"Go to the tower.\""));
        }

        [Test]
        public void BuildRejectsNullContextOrSchema()
        {
            var ctx = Guard();
            var schema = DecisionSchema.Build(ctx);

            Assert.Throws<ArgumentNullException>(() => PromptBuilder.Build(null, schema, null));
            Assert.Throws<ArgumentNullException>(() => PromptBuilder.Build(ctx, null, null));
        }

        [Test]
        public void BuildRejectsAnEmptyStimulusLabel()
        {
            var ctx = Guard();
            var schema = DecisionSchema.Build(ctx);

            foreach (var label in new[] { null, "", "  " })
            {
                Assert.Throws<ArgumentException>(
                    () => PromptBuilder.Build(ctx, schema, null, null, new PromptOptions { StimulusLabel = label }));
            }
        }

        [Test]
        public void VillageGuardWithTheTargetRuleMatchesItsGoldenFile()
        {
            var ctx = Guard("Go to the tower.", "It is night", "The gate is open");
            var schema = DecisionSchema.Build(ctx);
            var options = GuardOptions();
            options.TargetRule = true;

            var request = Assemble(ctx, schema, options);

            Assert.That(request.SystemPrompt, Is.EqualTo(GoldenSystemPromptWithTargetRule));
            Assert.That(PromptBuilder.SendsTargetRule(schema, options), Is.True);
            Assert.That(request.FewShotBlock, Is.EqualTo(GoldenFewShotBlock), "The rule is one line of the system prompt, nothing more.");
            Assert.That(request.Observations, Is.EqualTo(GoldenObservations));
            Assert.That(request.Stimulus, Is.EqualTo("Player: \"Go to the tower.\""));
        }

        [Test]
        public void TheTargetRuleIsOffByDefault()
        {
            var ctx = Guard();
            var schema = DecisionSchema.Build(ctx);

            Assert.That(new PromptOptions().TargetRule, Is.False);
            Assert.That(PromptBuilder.SendsTargetRule(schema, new PromptOptions()), Is.False);
            Assert.That(PromptBuilder.SendsTargetRule(schema, null), Is.False);
            Assert.That(PromptBuilder.Build(ctx, schema, null).SystemPrompt, Is.EqualTo(GoldenSystemPrompt));
        }

        [Test]
        public void TheTargetRuleNamesTheSchemasTargetsInItsOrderWithoutNoTarget()
        {
            var targets = new TargetRegistry();
            targets.Register("well", new object());
            targets.Register("bridge", new object());
            targets.Register("training_dummy", new object());
            var ctx = new AgentContext(GuardIdentity(), "Go to the well.", null, null, targets, new ActionRegistry());
            var schema = DecisionSchema.Build(ctx);

            var request = PromptBuilder.Build(ctx, schema, null, null, new PromptOptions { TargetRule = true });
            var lines = request.SystemPrompt.Split('\n');

            Assert.That(schema.Fields[1].AllowedValues, Is.EqualTo(new[] { "no_target", "well", "bridge", "training_dummy" }));
            Assert.That(lines[lines.Length - 2], Does.StartWith("Choose exactly one action"),
                "The rule comes right after the fixed instruction line.");
            Assert.That(lines[lines.Length - 1], Does.StartWith("Only these things are here: well, bridge, training_dummy. If you"));
        }

        [Test]
        public void WithNoTargetFieldTheTargetRuleAddsNoLine()
        {
            // Nothing registered, so the schema has no target field and there is nothing to ground.
            var ctx = new AgentContext(GuardIdentity(), "Go to the tower.", null, null, new TargetRegistry(), new ActionRegistry());
            var schema = DecisionSchema.Build(ctx);
            var options = new PromptOptions { TargetRule = true };

            var request = PromptBuilder.Build(ctx, schema, null, null, options);

            Assert.That(schema.Fields.Select(f => f.Name), Does.Not.Contain(DecisionSchema.TargetFieldName));
            Assert.That(request.SystemPrompt, Is.EqualTo(GoldenSystemPrompt));
            Assert.That(PromptBuilder.SendsTargetRule(schema, options), Is.False);
        }

        [Test]
        public void TheTargetRuleNamesNoPlayerOrCharacter()
        {
            // DR-008, as for the country above: the probe's rule said "the player", and this one must not.
            var targets = new TargetRegistry();
            targets.Register("eastmarch", new object());
            var ctx = new AgentContext(new AgentIdentity { Name = "Northmark" }, "Grain stores fell.", null, null,
                                       targets, new ActionRegistry());

            var request = PromptBuilder.Build(ctx, DecisionSchema.Build(ctx), null, null,
                                              new PromptOptions { StimulusLabel = "Report", TargetRule = true });

            string rule = request.SystemPrompt.Split('\n').Last().ToLowerInvariant();
            Assert.That(rule, Does.StartWith("only these things are here: eastmarch."));
            Assert.That(rule, Does.Not.Contain("player"));
            Assert.That(rule, Does.Not.Contain("character"));
        }

        [Test]
        public async Task AnAgentSendsNoTargetRuleByDefaultToAProviderWithoutProbabilities()
        {
            // Request 012 (findings, 10 December 2026): the rule cost claude-haiku-5-5 7.7 points and
            // helped no model beyond its flip rule, so Auto no longer sends it, probabilities or not.
            var fake = new FakeProvider(MoveToTheTower) { Capabilities = WithoutProbabilities() };
            var agent = Fixtures.VillageGuard(fake);

            var result = await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower.", new DecideOptions { ListActionsAndTargets = false }));

            Assert.That(fake.LastRequest.SystemPrompt, Is.EqualTo(GoldenSystemPrompt), "Byte for byte the prompt Ollama is sent.");
            Assert.That(result.Telemetry.TargetRuleSent, Is.False);
            Assert.That(result.Telemetry.TargetGroundingStatus, Is.EqualTo(GroundingStatus.NoProbabilities),
                "The guard still runs, and records that it could not read the reply.");
            Assert.That(result.Decision.ActionId, Is.EqualTo("move_to"));
        }

        [Test]
        public async Task AnAgentSendsNoTargetRuleByDefaultWhenTheProviderStatesNoCapabilities()
        {
            // A provider that states nothing claims no probabilities either, and gets no rule.
            var fake = new FakeProvider(MoveToTheTower) { Capabilities = null };
            var agent = Fixtures.VillageGuard(fake);

            var result = await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower.", new DecideOptions { ListActionsAndTargets = false }));

            Assert.That(fake.LastRequest.SystemPrompt, Is.EqualTo(GoldenSystemPrompt));
            Assert.That(result.Telemetry.TargetRuleSent, Is.False);
        }

        [Test]
        public async Task TargetRuleOnSendsTheRuleToAProviderWithoutProbabilities()
        {
            var fake = new FakeProvider(MoveToTheTower) { Capabilities = WithoutProbabilities() };
            var agent = Fixtures.VillageGuard(fake);

            var result = await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower.",
                new DecideOptions { TargetRule = TargetRuleMode.On, ListActionsAndTargets = false }));

            Assert.That(fake.LastRequest.SystemPrompt, Is.EqualTo(GoldenSystemPromptWithTargetRule));
            Assert.That(result.Telemetry.TargetRuleSent, Is.True);
            Assert.That(result.Telemetry.TargetGroundingStatus, Is.EqualTo(GroundingStatus.NoProbabilities));
        }

        [Test]
        public async Task CheckTargetOffSendsNoTargetRule()
        {
            var fake = new FakeProvider(MoveToTheTower) { Capabilities = WithoutProbabilities() };
            var agent = Fixtures.VillageGuard(fake);

            var result = await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower.", new DecideOptions { CheckTarget = false, ListActionsAndTargets = false }));

            Assert.That(fake.LastRequest.SystemPrompt, Is.EqualTo(GoldenSystemPrompt));
            Assert.That(result.Telemetry.TargetRuleSent, Is.False);
            Assert.That(result.Telemetry.TargetGroundingStatus, Is.EqualTo(GroundingStatus.Off));
        }

        [Test]
        public async Task AnAgentWithNoTargetsSendsNoTargetRule()
        {
            var fake = new FakeProvider("{\"action\":\"none\",\"statement\":\"All quiet.\"}") { Capabilities = WithoutProbabilities() };
            var agent = Fixtures.VillageGuard(fake);
            agent.Targets.Unregister("tower");
            agent.Targets.Unregister("training_dummy");

            // Even asked for: with no target field there is nothing to ground.
            var result = await Fixtures.NotCancelled(agent.DecideAsync("Anything to report?", new DecideOptions { TargetRule = TargetRuleMode.On }));

            Assert.That(fake.LastRequest.Schema.Fields.Select(f => f.Name), Does.Not.Contain(DecisionSchema.TargetFieldName));
            Assert.That(fake.LastRequest.SystemPrompt, Does.Not.Contain("Only these things are here"));
            Assert.That(result.Telemetry.TargetRuleSent, Is.False);
            Assert.That(result.Telemetry.Outcome, Is.Null, "The decision itself went through.");
        }

        [Test]
        public async Task AProviderThatClaimsProbabilitiesAndReturnsNoneGetsNeitherTheRuleNorTheGuard()
        {
            // The gap ProviderCapabilities.ReportsTokenProbabilities documents, pinned: the flag is read
            // before the request and the probabilities after it, so this decision is left unprotected.
            var fake = new FakeProvider(MoveToTheTower);
            Assert.That(fake.Capabilities.ReportsTokenProbabilities, Is.True);
            Assert.That(fake.TokenProbabilities, Is.Null);
            var agent = Fixtures.VillageGuard(fake);

            var result = await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower.", new DecideOptions { ListActionsAndTargets = false }));

            Assert.That(fake.LastRequest.SystemPrompt, Is.EqualTo(GoldenSystemPrompt), "No rule: byte for byte the prompt Ollama is sent.");
            Assert.That(result.Telemetry.TargetRuleSent, Is.False);
            Assert.That(result.Telemetry.TargetGroundingStatus, Is.EqualTo(GroundingStatus.NoProbabilities), "No guard either.");
            Assert.That(result.Telemetry.TargetGrounding, Is.Null);
        }

        // ---- DecideOptions.TargetRule: the rule apart from CheckTarget ---------------------------

        [Test]
        public void TheTargetRuleIsAutoByDefault()
        {
            Assert.That(new DecideOptions().TargetRule, Is.EqualTo(TargetRuleMode.Auto));
            Assert.That((int)TargetRuleMode.Auto, Is.EqualTo(0), "A DecideOptions made any other way starts at Auto too.");
        }

        [Test]
        public async Task TargetRuleOffSendsNoRuleWithCheckTargetOnAndNoProbabilities()
        {
            var fake = new FakeProvider(MoveToTheTower) { Capabilities = WithoutProbabilities() };
            var agent = Fixtures.VillageGuard(fake);

            var result = await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower.",
                new DecideOptions { TargetRule = TargetRuleMode.Off, ListActionsAndTargets = false }));

            Assert.That(fake.LastRequest.SystemPrompt, Is.EqualTo(GoldenSystemPrompt));
            Assert.That(result.Telemetry.TargetRuleSent, Is.False);
            Assert.That(result.Telemetry.TargetGroundingStatus, Is.EqualTo(GroundingStatus.NoProbabilities),
                "The guard still runs: Off changes the prompt only.");
        }

        [Test]
        public async Task TargetRuleOffLeavesTheGuardReadingProbabilities()
        {
            var fake = new FakeProvider();
            fake.ReplyWith(Tokens.Reply("move_to", Tokens.T("tower", -0.01, ("tower", -0.01), ("bridge", -6.0))));
            var agent = Fixtures.VillageGuard(fake);

            var result = await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower.",
                new DecideOptions { TargetRule = TargetRuleMode.Off, ListActionsAndTargets = false }));

            Assert.That(fake.LastRequest.SystemPrompt, Is.EqualTo(GoldenSystemPrompt));
            Assert.That(result.Telemetry.TargetGroundingStatus, Is.EqualTo(GroundingStatus.Scored));
        }

        [Test]
        public async Task TargetRuleOnSendsTheRuleBesideAProviderWithProbabilities()
        {
            var fake = new FakeProvider(MoveToTheTower);
            Assert.That(fake.Capabilities.ReportsTokenProbabilities, Is.True);
            var agent = Fixtures.VillageGuard(fake);

            var result = await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower.",
                new DecideOptions { TargetRule = TargetRuleMode.On, ListActionsAndTargets = false }));

            Assert.That(fake.LastRequest.SystemPrompt, Is.EqualTo(GoldenSystemPromptWithTargetRule));
            Assert.That(result.Telemetry.TargetRuleSent, Is.True);
        }

        [Test]
        public async Task TargetRuleOnSendsTheRuleWithCheckTargetOff()
        {
            var fake = new FakeProvider(MoveToTheTower) { Capabilities = WithoutProbabilities() };
            var agent = Fixtures.VillageGuard(fake);

            var result = await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower.",
                new DecideOptions { TargetRule = TargetRuleMode.On, CheckTarget = false, ListActionsAndTargets = false }));

            Assert.That(fake.LastRequest.SystemPrompt, Is.EqualTo(GoldenSystemPromptWithTargetRule));
            Assert.That(result.Telemetry.TargetRuleSent, Is.True);
            Assert.That(result.Telemetry.TargetGroundingStatus, Is.EqualTo(GroundingStatus.Off), "The guard follows CheckTarget alone.");
        }

        [Test]
        public void AnUndefinedTargetRuleThrowsAtTheCall()
        {
            var agent = Fixtures.VillageGuard(new FakeProvider(MoveToTheTower));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                agent.Preview("Go to the tower.", new DecideOptions { TargetRule = (TargetRuleMode)7 }));
        }

        // ---- The action and target list (#190) --------------------------------------------------

        [Test]
        public void VillageGuardWithTheActionAndTargetListMatchesItsGoldenFile()
        {
            var ctx = ListedGuard();
            var schema = DecisionSchema.Build(ctx);
            var off = Assemble(ctx, schema, GuardOptions());
            var options = GuardOptions();
            options.ListActionsAndTargets = true;

            var request = Assemble(ctx, schema, options);

            Assert.That(request.SystemPrompt, Is.EqualTo(GoldenSystemPrompt + "\n" + GoldenActionAndTargetList));
            Assert.That(off.SystemPrompt, Is.EqualTo(GoldenSystemPrompt));
            Assert.That(request.FewShotBlock, Is.EqualTo(off.FewShotBlock), "The list is part of the system prompt, nothing more.");
            Assert.That(request.Observations, Is.EqualTo(off.Observations));
            Assert.That(request.Stimulus, Is.EqualTo(off.Stimulus));
        }

        [Test]
        public void TheListIsOnForAnAgentsCallsAndOnlyOnRequestInTheBuilder()
        {
            var ctx = ListedGuard();
            var schema = DecisionSchema.Build(ctx);

            // DR-027: on for every call an agent makes; the builder itself adds it only when asked,
            // so its golden files keep pinning the base prompt.
            Assert.That(new DecideOptions().ListActionsAndTargets, Is.True);
            Assert.That(new PromptOptions().ListActionsAndTargets, Is.False);
            Assert.That(PromptBuilder.Build(ctx, schema, null).SystemPrompt, Is.EqualTo(GoldenSystemPrompt));
            Assert.That(PromptBuilder.Build(ctx, schema, null, null, new PromptOptions()).SystemPrompt, Is.EqualTo(GoldenSystemPrompt));
        }

        [Test]
        public void WithTheTargetRuleTooTheListComesFirst()
        {
            var ctx = ListedGuard();
            var options = new PromptOptions { ListActionsAndTargets = true, TargetRule = true };

            var request = PromptBuilder.Build(ctx, DecisionSchema.Build(ctx), null, null, options);

            Assert.That(request.SystemPrompt, Is.EqualTo(string.Join("\n",
                GoldenSystemPrompt, GoldenActionAndTargetList, GoldenSystemPromptWithTargetRule.Split('\n').Last())),
                "The list follows the instruction line that says \"from the allowed list\"; the rule closes the prompt.");
        }

        [Test]
        public void TheListOffersWhatTheSchemaOffersInItsOrder()
        {
            // Built from the schema, so an action its availability masks is not listed, and none
            // comes last, as in the enum (build plan §2.2, rule 3).
            var actions = new ActionRegistry();
            actions.Register(Described("wave", "Wave at someone."), Always());
            actions.Register(Described("stop_following", "Stop walking alongside the player."),
                             new DelegateActionHandler(ctx => false, (ctx, decision) => { }));
            actions.Register(Described("sit", "Sit down."), Always());
            var ctx = new AgentContext(GuardIdentity(), "Hello.", null, null, new TargetRegistry(), actions);
            var schema = DecisionSchema.Build(ctx);

            var request = PromptBuilder.Build(ctx, schema, null, null, new PromptOptions { ListActionsAndTargets = true });

            Assert.That(schema.Fields[0].AllowedValues, Is.EqualTo(new[] { "wave", "sit", "none" }));
            Assert.That(ListLines(request), Is.EqualTo(new[]
            {
                "Allowed actions:",
                "- wave: Wave at someone.",
                "- sit: Sit down.",
                "- none: Take no action.",
            }), "No target is registered, so the schema has no target field and there is no target list.");
        }

        [Test]
        public void TheTargetListStopsAtMaxListedTargets()
        {
            var targets = new TargetRegistry();
            foreach (string id in new[] { "well", "bridge", "tower" })
            {
                targets.Register(id, new object());
            }

            var ctx = new AgentContext(GuardIdentity(), "Go to the well.", null, null, targets, new ActionRegistry());
            var schema = DecisionSchema.Build(ctx);

            IReadOnlyList<string> Listed(int max) => ListLines(PromptBuilder.Build(ctx, schema, null, null,
                new PromptOptions { ListActionsAndTargets = true, MaxListedTargets = max }));

            Assert.That(new PromptOptions().MaxListedTargets, Is.EqualTo(12));
            Assert.That(new DecideOptions().MaxListedTargets, Is.EqualTo(12));
            Assert.That(Listed(12), Is.EqualTo(new[] { "Allowed actions:", "- none: Take no action.", "Targets:", "- well", "- bridge", "- tower" }));
            Assert.That(Listed(2), Is.EqualTo(new[] { "Allowed actions:", "- none: Take no action.", "Targets:", "- well", "- bridge" }),
                "The first ones in schema order.");
            Assert.That(Listed(0), Is.EqualTo(new[] { "Allowed actions:", "- none: Take no action." }),
                "0 lists no targets and no heading for them; every action is still listed.");
            Assert.That(schema.Fields[1].AllowedValues, Is.EqualTo(new[] { "no_target", "well", "bridge", "tower" }),
                "The schema still offers every target.");
        }

        [Test]
        public void EachDescriptionIsOneEndedLineAndWithoutOneTheIdStandsAlone()
        {
            var actions = new ActionRegistry();
            actions.Register(Described("move_to", "  Walk to\na named\t place  "), Always());
            actions.Register(Described("shout", "Shout a warning!"), Always());
            actions.Register(Described("wait", "   "), Always());
            actions.Register(Described("sit", null), Always());
            var targets = new TargetRegistry();
            targets.Register("gate", new DescribedTarget("The gate\r\nis open"));
            targets.Register("well", new DescribedTarget(null));
            targets.Register("bridge", new DescribedTarget("  "));
            targets.Register("tower", new object());
            var ctx = new AgentContext(GuardIdentity(), "Go.", null, null, targets, actions);

            var request = PromptBuilder.Build(ctx, DecisionSchema.Build(ctx), null, null, new PromptOptions { ListActionsAndTargets = true });

            Assert.That(ListLines(request), Is.EqualTo(new[]
            {
                "Allowed actions:",
                "- move_to: Walk to a named place.",
                "- shout: Shout a warning!",
                "- wait",
                "- sit",
                "- none: Take no action.",
                "Targets:",
                "- gate: The gate is open.",
                "- well",
                "- bridge",
                "- tower",
            }), "A line break inside a description must not break the list.");
        }

        [Test]
        public void TheListNamesNoPlayerOrCharacter()
        {
            // DR-008, as for the target rule: the list's own words assume no speaker.
            var targets = new TargetRegistry();
            targets.Register("eastmarch", new object());
            var actions = new ActionRegistry();
            actions.Register(Described("declare_war", "Declare war on a neighbour."), Always());
            var ctx = new AgentContext(new AgentIdentity { Name = "Northmark" }, "Grain stores fell.", null, null, targets, actions);

            var request = PromptBuilder.Build(ctx, DecisionSchema.Build(ctx), null, null,
                                              new PromptOptions { StimulusLabel = "Report", ListActionsAndTargets = true });

            string list = string.Join("\n", ListLines(request)).ToLowerInvariant();
            Assert.That(list, Does.Contain("declare_war").And.Contain("eastmarch"));
            Assert.That(list, Does.Not.Contain("player"));
            Assert.That(list, Does.Not.Contain("character"));
        }

        [Test]
        public void BuildRejectsANegativeMaxListedTargets()
        {
            var ctx = Guard();

            Assert.Throws<ArgumentOutOfRangeException>(() => PromptBuilder.Build(ctx, DecisionSchema.Build(ctx), null, null,
                new PromptOptions { ListActionsAndTargets = true, MaxListedTargets = -1 }));
        }

        [Test]
        public async Task AnAgentListsItsActionsAndTargetsWhenTheCallAsks()
        {
            var fake = new FakeProvider(MoveToTheTower);
            var agent = Fixtures.VillageGuard(fake);

            await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower.", new DecideOptions { ListActionsAndTargets = false }));
            string off = fake.LastRequest.SystemPrompt;
            await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower.", new DecideOptions { ListActionsAndTargets = true }));
            string on = fake.LastRequest.SystemPrompt;
            await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower."));
            string byDefault = fake.LastRequest.SystemPrompt;
            await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower.", new DecideOptions { ListActionsAndTargets = true, MaxListedTargets = 1 }));
            string capped = fake.LastRequest.SystemPrompt;

            Assert.That(off, Is.EqualTo(GoldenSystemPrompt), "Off: byte for byte what Ollama was sent before DR-027.");
            Assert.That(byDefault, Is.EqualTo(on), "On by default since DR-027.");
            Assert.That(on, Is.EqualTo(string.Join("\n", GoldenSystemPrompt,
                "Allowed actions:",
                "- follow_player: Walk alongside the player.",
                "- move_to: Walk to a named place.",
                "- attack_target: Attack a named target.",
                "- none: Take no action.",
                "Targets:",
                "- tower",
                "- training_dummy")), "stop_following is masked while the guard is not following, so it is not listed.");
            Assert.That(capped, Does.EndWith("Targets:\n- tower"));
        }

        [Test]
        public void DecideAsyncRejectsANegativeMaxListedTargetsBeforeSendingAnything()
        {
            var fake = new FakeProvider(MoveToTheTower);
            var agent = Fixtures.VillageGuard(fake);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => agent.DecideAsync("Go to the tower.", new DecideOptions { MaxListedTargets = -1 }),
                "A mistake in the calling code throws at the call, like an empty label.");
            Assert.That(fake.LastRequest, Is.Null);
        }

        private static ProviderCapabilities WithoutProbabilities()
        {
            return new ProviderCapabilities
            {
                SupportsConstrainedDecoding = true,
                Dialect = SchemaDialect.JsonSchema,
                ReportsTokenProbabilities = false,
            };
        }

        // #17's pipeline steps 2 and 3, the way Agent will call them: the schema and the few-shot
        // block from the same context, the block built with the same label and idle stimulus.
        private static DecisionRequest Assemble(AgentContext ctx, PromptOptions options, IReadOnlyList<string> history = null)
        {
            return Assemble(ctx, DecisionSchema.Build(ctx), options, history);
        }

        private static DecisionRequest Assemble(AgentContext ctx, DecisionSchema schema, PromptOptions options,
                                                IReadOnlyList<string> history = null)
        {
            string fewShot = FewShotBuilder.Build(ActionAvailability.For(ctx), ctx.Targets,
                                                  options.StimulusLabel, options.IdleExampleStimulus);

            return PromptBuilder.Build(ctx, schema, fewShot, history, options);
        }

        // DecisionRequest's remarks: the non-empty system-side blocks, in order, joined by a
        // blank line.
        private static string SystemSide(DecisionRequest request)
        {
            var blocks = new[] { request.SystemPrompt, request.FewShotBlock, request.Observations };
            return string.Join("\n\n", blocks.Where(block => !string.IsNullOrEmpty(block)));
        }

        private static DecisionRequest Build(AgentIdentity identity)
        {
            var ctx = new AgentContext(identity, "Go to the tower.", null, null, new TargetRegistry(), new ActionRegistry());
            return PromptBuilder.Build(ctx, DecisionSchema.Build(ctx), null);
        }

        private static PromptOptions GuardOptions()
        {
            return new PromptOptions { IdleExampleStimulus = "You seem well rested today." };
        }

        // The village guard of #16's golden file: #18's profile, with the goals written as the
        // golden shows them. Shared with the agent's tests (#17), so the two cannot drift apart.
        private static AgentIdentity GuardIdentity()
        {
            return Fixtures.VillageGuardIdentity();
        }

        private static AgentContext Guard(string stimulus = "Go to the tower.", params string[] observations)
        {
            return GuardWith(stimulus, observations);
        }

        private static AgentContext GuardWithObservations(IReadOnlyList<string> observations)
        {
            return GuardWith("Go to the tower.", observations);
        }

        private static AgentContext GuardWith(string stimulus, IReadOnlyList<string> observations)
        {
            var actions = new ActionRegistry();
            actions.Register(Action("follow_player", "Accompany me on my rounds.", false), Always());
            actions.Register(Action("move_to", "Proceed to the {0}.", true, "tower", "bridge"), Always());
            actions.Register(Action("attack_target", "Engage the {0}.", true, "training_dummy"), Always());

            var targets = new TargetRegistry();
            targets.Register("tower", new object());
            targets.Register("training_dummy", new object());

            return new AgentContext(GuardIdentity(), stimulus, observations, null, targets, actions);
        }

        private static ActionDefinition Action(string id, string stimulus, bool requiresTarget,
                                               params string[] preferredTargets)
        {
            return new ActionDefinition
            {
                Id = id,
                Description = $"Action {id}",
                ExampleStimulus = stimulus,
                RequiresTarget = requiresTarget,
                PreferredExampleTargets = preferredTargets,
            };
        }

        private static IActionHandler Always()
        {
            return new DelegateActionHandler(ctx => true, (ctx, decision) => { });
        }

        // The golden's guard with Fixtures' descriptions, and a tower that says what it is.
        private static AgentContext ListedGuard()
        {
            var actions = new ActionRegistry();
            actions.Register(Described("follow_player", "Walk alongside the player.", "Accompany me on my rounds.", false), Always());
            actions.Register(Described("move_to", "Walk to a named place.", "Proceed to the {0}.", true, "tower", "bridge"), Always());
            actions.Register(Described("attack_target", "Attack a named target.", "Engage the {0}.", true, "training_dummy"), Always());

            var targets = new TargetRegistry();
            targets.Register("tower", new DescribedTarget("The tall stone tower by the gate."));
            targets.Register("training_dummy", new object());

            return new AgentContext(GuardIdentity(), "Go to the tower.", null, null, targets, actions);
        }

        private static ActionDefinition Described(string id, string description, string stimulus = "",
                                                  bool requiresTarget = false, params string[] preferredTargets)
        {
            return new ActionDefinition
            {
                Id = id,
                Description = description,
                ExampleStimulus = stimulus,
                RequiresTarget = requiresTarget,
                PreferredExampleTargets = preferredTargets,
            };
        }

        // The system prompt's lines after the fixed instruction line: the list, and the target
        // rule when it is on.
        private static IReadOnlyList<string> ListLines(DecisionRequest request)
        {
            var lines = request.SystemPrompt.Split('\n').ToList();
            int instruction = lines.FindIndex(line => line.StartsWith("Choose exactly one action"));
            Assert.That(instruction, Is.GreaterThanOrEqualTo(0), "The instruction line is always there.");
            return lines.Skip(instruction + 1).ToList();
        }

        private sealed class DescribedTarget : IDescribedTarget
        {
            public DescribedTarget(string description)
            {
                Description = description;
            }

            public string Description { get; }
        }
    }
}
