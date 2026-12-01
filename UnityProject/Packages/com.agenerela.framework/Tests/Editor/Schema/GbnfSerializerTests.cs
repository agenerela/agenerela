using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Agenerela.Tests
{
    public sealed class GbnfSerializerTests
    {
        private static string Serialize(DecisionSchema schema) => new GbnfSerializer().Serialize(schema);

        private static SchemaField Action(params string[] values) => new SchemaField
        {
            Name = DecisionSchema.ActionFieldName,
            AllowedValues = values,
            Required = true,
        };

        private static SchemaField Target(params string[] values) => new SchemaField
        {
            Name = DecisionSchema.TargetFieldName,
            AllowedValues = values,
            Required = true,
        };

        private static SchemaField Statement() => new SchemaField
        {
            Name = DecisionSchema.StatementFieldName,
            AllowedValues = null,
            Required = true,
        };

        private static DecisionSchema FollowingAgent() => new DecisionSchema(new[]
        {
            Action("stop_following", "move_to", "none"),
            Target(TargetRegistry.NoTarget, "bridge", "tower"),
            Statement(),
        });

        // Read from wherever the package is, embedded or loaded by a file: path from a game.
        // A checkout with core.autocrlf turns a golden's line ends into \r\n; the grammar's are \n.
        private static string Golden(string name)
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(GbnfSerializer).Assembly);
            var path = Path.Combine(package.resolvedPath, "Tests", "Editor", "Schema", "Goldens", name);
            return File.ReadAllText(path).Replace("\r\n", "\n");
        }

        private static SchemaField Parameter(string name, params string[] values) => new SchemaField
        {
            Name = name,
            AllowedValues = values,
            Required = true,
        };

        [Test]
        public void FollowingAgentMatchesGolden()
        {
            Assert.That(Serialize(FollowingAgent()), Is.EqualTo(Golden("following-agent.gbnf")));
        }

        [Test]
        public void BuiltFollowingAgentMatchesGolden()
        {
            var context = FollowingAgentContext();

            Assert.That(Serialize(DecisionSchema.Build(context)), Is.EqualTo(Golden("following-agent.gbnf")));
        }

        [Test]
        public void NoTargetShapeMatchesGolden()
        {
            var schema = new DecisionSchema(new[] { Action("stop_following", "none"), Statement() });

            Assert.That(Serialize(schema), Is.EqualTo(Golden("no-target.gbnf")));
        }

        [Test]
        public void StatementOnlyShapeMatchesGolden()
        {
            Assert.That(Serialize(DecisionSchema.StatementOnly()), Is.EqualTo(Golden("statement-only.gbnf")));
        }

        [Test]
        public void PairedSchemaMatchesGolden()
        {
            var schema = new DecisionSchema(
                new[]
                {
                    Action("move_to", "complete_quest", "none"),
                    Target("village_gate", "quest_wolf", TargetRegistry.NoTarget),
                    Statement(),
                },
                new[]
                {
                    new ActionTargets(new[] { "move_to" }, new[] { "village_gate", "quest_wolf" }),
                    new ActionTargets(new[] { "complete_quest" }, new[] { "quest_wolf" }),
                    new ActionTargets(new[] { "none" }, new[] { TargetRegistry.NoTarget }),
                });

            Assert.That(Serialize(schema), Is.EqualTo(Golden("paired.gbnf")));
        }

        [Test]
        public void NoStatementShapeMatchesGolden()
        {
            var schema = new DecisionSchema(new[] { Action("move_to", "none"), Target(TargetRegistry.NoTarget, "bridge") });

            Assert.That(Serialize(schema), Is.EqualTo(Golden("no-statement.gbnf")));
        }

        [Test]
        public void PairedNoStatementShapeMatchesGolden()
        {
            // With no statement field, a pair's parameters go last (DR-023).
            var schema = new DecisionSchema(
                new[] { Action("move_to", "none"), Target("gate", TargetRegistry.NoTarget) },
                new[]
                {
                    new ActionTargets(new[] { "move_to" }, new[] { "gate" }, new[] { Parameter("pace", "walk", "run") }),
                    new ActionTargets(new[] { "none" }, new[] { TargetRegistry.NoTarget }),
                });

            Assert.That(Serialize(schema), Is.EqualTo(Golden("paired-no-statement.gbnf")));
        }

        [Test]
        public void ParameterBranchesMatchGolden()
        {
            // An enum parameter and a capped free-text one (DR-023, DR-030), each before the statement.
            var schema = new DecisionSchema(
                new[] { Action("raise_tax", "name_world", "none"), Target("north", TargetRegistry.NoTarget), Statement() },
                new[]
                {
                    new ActionTargets(new[] { "raise_tax" }, new[] { "north" }, new[] { Parameter("amount", "minor", "major") }),
                    new ActionTargets(new[] { "name_world" }, new[] { TargetRegistry.NoTarget },
                        new[] { new SchemaField { Name = "world_name", MaxLength = 24, Required = true } }),
                    new ActionTargets(new[] { "none" }, new[] { TargetRegistry.NoTarget }),
                });

            Assert.That(Serialize(schema), Is.EqualTo(Golden("parameters.gbnf")));
        }

        [Test]
        public void EscapedIdsMatchGolden()
        {
            var schema = new DecisionSchema(new[] { Action("say\"hi", "café", "back\\slash", "\U0001F600x", "none"), Statement() });

            Assert.That(Serialize(schema), Is.EqualTo(Golden("escaped-ids.gbnf")));
        }

        [Test]
        public void PromptBuilderRequestSchemaMatchesGolden()
        {
            // The schema as it reaches a provider, through PromptBuilder: the same grammar as
            // BuiltFollowingAgentMatchesGolden, so the request does not change the schema.
            var context = FollowingAgentContext();
            var request = PromptBuilder.Build(context, DecisionSchema.Build(context), null);

            Assert.That(Serialize(request.Schema), Is.EqualTo(Golden("prompt-builder.gbnf")));
        }

        [Test]
        public void GrammarEnumAcceptsAnAllowedActionAndRejectsAnUnlistedAction()
        {
            var grammar = Serialize(FollowingAgent());
            var actionRule = Rule(grammar, "value-0");
            var actionMatcher = EnumMatcher(actionRule);

            Assert.That(actionMatcher.IsMatch("\"move_to\""), Is.True);
            Assert.That(actionMatcher.IsMatch("\"hack\""), Is.False);
        }

        [Test]
        public void RequiredFieldsCannotBeOmitted()
        {
            var grammar = Serialize(FollowingAgent());
            var objectRule = Rule(grammar, "flat-object");

            Assert.That(objectRule, Does.Contain("field-0 ws \",\" ws field-1 ws \",\" ws field-2"));
            Assert.That(grammar, Does.Not.Contain("nonempty-"));
        }

        [Test]
        public void PairedSchemaWithoutTargetFieldAcceptsNoTargetPair()
        {
            var schema = new DecisionSchema(
                new[] { Action("raise_tax", "none"), Statement() },
                new[]
                {
                    new ActionTargets(new[] { "raise_tax" }, new[] { TargetRegistry.NoTarget }),
                    new ActionTargets(new[] { "none" }, new[] { TargetRegistry.NoTarget }),
                });

            var grammar = Serialize(schema);
            Assert.That(grammar, Does.Contain("pair-0-value-0"));
            Assert.That(grammar, Does.Not.Contain("pair-0-field-1 ::= \"\\\"target\\\"\""));
        }

        [Test]
        public void PairedSchemaIncludesParametersBeforeTheStatement()
        {
            var amount = new SchemaField
            {
                Name = "amount",
                AllowedValues = new[] { "minor", "major" },
                Required = true,
            };
            var schema = new DecisionSchema(
                new[] { Action("raise_tax"), Statement() },
                new[]
                {
                    new ActionTargets(new[] { "raise_tax" }, new[] { TargetRegistry.NoTarget },
                        new[] { amount }),
                });

            var grammar = Serialize(schema);
            Assert.That(Rule(grammar, "pair-0-object"), Is.EqualTo(
                "\"{\" ws pair-0-field-0 ws \",\" ws pair-0-field-1 ws \",\" ws pair-0-field-2 ws \"}\""));
            Assert.That(Rule(grammar, "pair-0-field-1"), Does.StartWith("\"\\\"amount\\\"\""));
        }

        [Test]
        public void PairedBranchesRestrictActionsAndTargetsTogether()
        {
            var schema = new DecisionSchema(
                new[] { Action("move_to", "none"), Target("gate", TargetRegistry.NoTarget), Statement() },
                new[]
                {
                    new ActionTargets(new[] { "move_to" }, new[] { "gate" }),
                    new ActionTargets(new[] { "none" }, new[] { TargetRegistry.NoTarget }),
                });
            var grammar = Serialize(schema);

            Assert.That(EnumMatcher(Rule(grammar, "pair-0-value-0")).IsMatch("\"move_to\""), Is.True);
            Assert.That(EnumMatcher(Rule(grammar, "pair-0-value-0")).IsMatch("\"none\""), Is.False);
            Assert.That(EnumMatcher(Rule(grammar, "pair-0-value-1")).IsMatch("\"gate\""), Is.True);
            Assert.That(EnumMatcher(Rule(grammar, "pair-0-value-1")).IsMatch("\"no_target\""), Is.False);
        }

        [Test]
        public void PairedSchemaRejectsActionsMissingFromPairs()
        {
            var schema = new DecisionSchema(
                new[] { Action("move_to", "none"), Target("gate", TargetRegistry.NoTarget), Statement() },
                new[] { new ActionTargets(new[] { "move_to" }, new[] { "gate" }) });

            Assert.That(Assert.Throws<ArgumentException>(() => Serialize(schema)).Message, Does.Contain("in no pair"));
        }

        [Test]
        public void RejectsANullSchema()
        {
            Assert.Throws<ArgumentNullException>(() => Serialize(null));
        }

        [Test]
        public void RejectsAnUnnamedField()
        {
            var unnamed = new SchemaField { Name = "", AllowedValues = new[] { "none" }, Required = true };

            Assert.That(Assert.Throws<ArgumentException>(() => Serialize(new DecisionSchema(new[] { unnamed }))).Message,
                Does.Contain("has no name"));
        }

        [Test]
        public void RejectsAnEmptyEnum()
        {
            Assert.That(Assert.Throws<ArgumentException>(() => Serialize(new DecisionSchema(new[] { Action(), Statement() }))).Message, Does.Contain("empty list of allowed values"));
        }

        [TestCase("")]
        [TestCase(null)]
        public void RejectsAnEmptyEnumValue(string value)
        {
            Assert.That(Assert.Throws<ArgumentException>(() => Serialize(new DecisionSchema(new[] { Action("none", value) }))).Message, Does.Contain("null or empty"));
        }

        [Test]
        public void RejectsDuplicateEnumValues()
        {
            Assert.That(Assert.Throws<ArgumentException>(() => Serialize(new DecisionSchema(new[] { Action("none", "none") }))).Message, Does.Contain("twice"));
        }

        [Test]
        public void RejectsDuplicateFieldNames()
        {
            Assert.That(Assert.Throws<ArgumentException>(() => Serialize(new DecisionSchema(new[] { Statement(), Statement() }))).Message, Does.Contain("two fields named"));
        }

        [Test]
        public void PairedSchemaRejectsAnActionAssignedToMoreThanOnePair()
        {
            var schema = new DecisionSchema(
                new[] { Action("move_to", "none"), Target("gate", TargetRegistry.NoTarget), Statement() },
                new[]
                {
                    new ActionTargets(new[] { "move_to" }, new[] { "gate" }),
                    new ActionTargets(new[] { "move_to", "none" }, new[] { TargetRegistry.NoTarget }),
                });

            Assert.That(Assert.Throws<ArgumentException>(() => Serialize(schema)).Message, Does.Contain("two pairs"));
        }

        [Test]
        public void PairedSchemaRejectsValuesOutsideTheFlatEnums()
        {
            var schema = new DecisionSchema(
                new[] { Action("move_to", "none"), Target("gate", TargetRegistry.NoTarget), Statement() },
                new[]
                {
                    new ActionTargets(new[] { "move_to" }, new[] { "other" }),
                    new ActionTargets(new[] { "none" }, new[] { TargetRegistry.NoTarget }),
                });

            Assert.That(Assert.Throws<ArgumentException>(() => Serialize(schema)).Message, Does.Contain("does not offer"));
        }

        [Test]
        public void PairedSchemaRejectsMissingActionOrTargetFields()
        {
            var missingAction = new DecisionSchema(
                new[] { Target(TargetRegistry.NoTarget), Statement() },
                new[] { new ActionTargets(new[] { "none" }, new[] { TargetRegistry.NoTarget }) });
            var actionError = Assert.Throws<ArgumentException>(() => Serialize(missingAction));
            Assert.That(actionError.Message, Does.Contain("action field"));

            var missingTargetWithRealTarget = new DecisionSchema(
                new[] { Action("move_to"), Statement() },
                new[] { new ActionTargets(new[] { "move_to" }, new[] { "north" }) });
            var targetError = Assert.Throws<ArgumentException>(() => Serialize(missingTargetWithRealTarget));
            Assert.That(targetError.Message, Does.Contain("no target field"));
        }

        [Test]
        public void PairedSchemaRejectsAnEmptyPairList()
        {
            var schema = new DecisionSchema(
                new[] { Action("none"), Target(TargetRegistry.NoTarget), Statement() },
                Array.Empty<ActionTargets>());

            Assert.That(Assert.Throws<ArgumentException>(() => Serialize(schema)).Message, Does.Contain("empty list of pairs"));
        }

        [Test]
        public void PairedSchemaRejectsEmptyPairValues()
        {
            // Every offered action is in a pair, so only the empty target list can be refused.
            var schema = new DecisionSchema(
                new[] { Action("none"), Target(TargetRegistry.NoTarget), Statement() },
                new[] { new ActionTargets(new[] { "none" }, Array.Empty<string>()) });

            Assert.That(Assert.Throws<ArgumentException>(() => Serialize(schema)).Message, Does.Contain("are empty"));
        }

        [Test]
        public void EnumIdsAreEscapedForJsonAndGbnf()
        {
            var schema = new DecisionSchema(new[]
            {
                Action("say\"hi", "café", "back\\slash", "none"),
                Statement(),
            });
            var grammar = Serialize(schema);

            // Each id as the JSON string a model writes, then escaped again as a GBNF literal.
            Assert.That(Rule(grammar, "value-0"), Is.EqualTo(
                "(\"\\\"say\\\\\\\"hi\\\"\" | \"\\\"caf\\u00e9\\\"\" | \"\\\"back\\\\\\\\slash\\\"\" | \"\\\"none\\\"\")"));
        }

        [Test]
        public void EnumIdsEscapeControlCharactersAndUnpairedSurrogates()
        {
            var schema = new DecisionSchema(new[]
            {
                Action("control\u0001character", "unpaired\ud800surrogate", "none"),
                Statement(),
            });
            var grammar = Serialize(schema);

            Assert.That(grammar, Does.Contain("\\\\u0001"));
            Assert.That(grammar, Does.Contain("\\\\ud800"));
        }

        private static string Rule(string grammar, string name) => grammar
            .Split('\n')
            .Single(line => line.StartsWith(name + " ::= ", StringComparison.Ordinal))
            .Substring(name.Length + 5);

        // This small test-only matcher reads literal alternatives from a generated enum rule,
        // then checks whether a JSON string token is one of those alternatives.
        private static Regex EnumMatcher(string rule)
        {
            var literals = Regex.Matches(rule, "\"(?:\\\\.|[^\"])*\"")
                .Cast<Match>()
                .Select(match => Regex.Escape(UnquoteGbnf(match.Value)));
            return new Regex("^(?:" + string.Join("|", literals) + ")$");
        }

        private static string UnquoteGbnf(string terminal) => terminal.Substring(1, terminal.Length - 2)
            .Replace("\\\"", "\"")
            .Replace("\\\\", "\\");

        private static AgentContext FollowingAgentContext()
        {
            var actions = new ActionRegistry();
            actions.Register(Definition("follow_player", false), Handler(ctx => !IsFollowing(ctx)));
            actions.Register(Definition("stop_following", false), Handler(IsFollowing));
            actions.Register(Definition("move_to", true), Handler(ctx => true));

            var targets = new TargetRegistry();
            targets.Register("bridge", new object());
            targets.Register("tower", new object());

            return new AgentContext(
                new AgentIdentity { Name = "Village Guard" },
                "Wait here.",
                Array.Empty<string>(),
                new Dictionary<string, object> { { "isFollowing", true } },
                targets,
                actions);
        }

        private static ActionDefinition Definition(string id, bool requiresTarget) => new ActionDefinition
        {
            Id = id,
            Description = $"Action {id}",
            RequiresTarget = requiresTarget,
        };

        private static IActionHandler Handler(Func<AgentContext, bool> isAvailable) =>
            new DelegateActionHandler(isAvailable, (context, decision) => { });

        private static bool IsFollowing(AgentContext context) => (bool)context.State["isFollowing"];
    }
}
