using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Agenerela.Tests
{
    /// <summary>
    /// Whole answers against whole grammars, and the grammar against <see cref="JsonSchemaSerializer"/>
    /// for the same schema: same field order, same enums, same required fields, same caps and
    /// same refusals (#126).
    /// </summary>
    public sealed class GbnfAcceptanceTests
    {
        private static GbnfMatcher Grammar(DecisionSchema schema) =>
            GbnfMatcher.Parse(new GbnfSerializer().Serialize(schema));

        private static SchemaField Field(string name, params string[] values) => new SchemaField
        {
            Name = name,
            AllowedValues = values.Length == 0 ? null : values,
            Required = true,
        };

        private static SchemaField Optional(string name, params string[] values) => new SchemaField
        {
            Name = name,
            AllowedValues = values.Length == 0 ? null : values,
            Required = false,
        };

        private static SchemaField FreeText(string name, int maxLength) => new SchemaField
        {
            Name = name,
            MaxLength = maxLength,
            Required = true,
        };

        private static DecisionSchema FollowingAgent() => new DecisionSchema(new[]
        {
            Field("action", "stop_following", "move_to", "none"),
            Field("target", TargetRegistry.NoTarget, "bridge", "tower"),
            Field("statement"),
        });

        private static DecisionSchema QuestGiver() => new DecisionSchema(
            new[]
            {
                Field("action", "move_to", "complete_quest", "none"),
                Field("target", "village_gate", "quest_wolf", TargetRegistry.NoTarget),
                Field("statement"),
            },
            new[]
            {
                new ActionTargets(new[] { "move_to" }, new[] { "village_gate", "quest_wolf" }),
                new ActionTargets(new[] { "complete_quest" }, new[] { "quest_wolf" }),
                new ActionTargets(new[] { "none" }, new[] { TargetRegistry.NoTarget }),
            });

        // A branch with an enum parameter and one with a free-text parameter (DR-023, DR-030).
        private static DecisionSchema Realm() => new DecisionSchema(
            new[]
            {
                Field("action", "raise_tax", "name_world", "none"),
                Field("target", "north", TargetRegistry.NoTarget),
                Field("statement"),
            },
            new[]
            {
                new ActionTargets(new[] { "raise_tax" }, new[] { "north" }, new[] { Field("amount", "minor", "major") }),
                new ActionTargets(new[] { "name_world" }, new[] { TargetRegistry.NoTarget }, new[] { FreeText("world_name", 24) }),
                new ActionTargets(new[] { "none" }, new[] { TargetRegistry.NoTarget }),
            });

        // Every schema shape the wiki lists for #126, each checked against the JSON Schema path.
        private static IEnumerable<TestCaseData> Shapes()
        {
            yield return new TestCaseData(FollowingAgent()).SetName("Parity_FollowingAgent");
            yield return new TestCaseData(new DecisionSchema(new[] { Field("action", "stop_following", "none"), Field("statement") }))
                .SetName("Parity_NoTargetField");
            yield return new TestCaseData(DecisionSchema.StatementOnly()).SetName("Parity_StatementOnly");
            yield return new TestCaseData(new DecisionSchema(new[] { Field("action", "move_to", "none"), Field("target", TargetRegistry.NoTarget, "bridge") }))
                .SetName("Parity_NoStatementField");
            yield return new TestCaseData(QuestGiver()).SetName("Parity_QuestGiverPaired");
            yield return new TestCaseData(new DecisionSchema(
                    new[] { Field("action", "move_to", "none"), Field("target", "gate", TargetRegistry.NoTarget) },
                    new[]
                    {
                        new ActionTargets(new[] { "move_to" }, new[] { "gate" }, new[] { Field("pace", "walk", "run") }),
                        new ActionTargets(new[] { "none" }, new[] { TargetRegistry.NoTarget }),
                    }))
                .SetName("Parity_NoStatementPairedWithParameter");
            yield return new TestCaseData(Realm()).SetName("Parity_ParametersEnumAndFreeText");
            yield return new TestCaseData(new DecisionSchema(
                    new[] { Field("action", "raise_tax", "none"), Field("statement") },
                    new[]
                    {
                        new ActionTargets(new[] { "raise_tax" }, new[] { TargetRegistry.NoTarget }, new[] { Field("amount", "minor", "major") }),
                        new ActionTargets(new[] { "none" }, new[] { TargetRegistry.NoTarget }),
                    }))
                .SetName("Parity_PairedWithNoTargetField");
            yield return new TestCaseData(new DecisionSchema(new[] { Field("action", "say\"hi", "café", "back\\slash", "\U0001F600x", "none"), Field("statement") }))
                .SetName("Parity_EscapedIds");
            yield return new TestCaseData(new DecisionSchema(new[] { Field("action", "none"), FreeText("statement", 12) }))
                .SetName("Parity_CappedStatement");
        }

        [TestCaseSource(nameof(Shapes))]
        public void GrammarAcceptsWhatTheJsonSchemaAcceptsAndNothingElse(DecisionSchema schema)
        {
            var grammar = Grammar(schema);
            var json = JObject.Parse(new JsonSchemaSerializer().Serialize(schema));
            var branches = json["anyOf"] is JArray anyOf ? anyOf.Cast<JObject>().ToList() : new List<JObject> { json };

            foreach (var branch in branches)
            {
                var order = branch["propertyOrdering"].Values<string>().ToList();
                var required = branch["required"].Values<string>().ToList();
                var properties = (JObject)branch["properties"];
                Assert.That(required, Is.EqualTo(order), "Every field the framework writes is required, in order.");

                var valid = order.ToDictionary(name => name, name => FirstValue((JObject)properties[name]));
                Assert.That(grammar.Accepts(Answer(order, valid)), Is.True, "The first value of each field: " + Answer(order, valid));

                foreach (var name in order)
                {
                    var property = (JObject)properties[name];
                    if (property["enum"] is JArray values)
                    {
                        // Each enum value is accepted in this branch.
                        foreach (var value in values.Values<string>())
                        {
                            var answer = Answer(order, With(valid, name, value));
                            Assert.That(grammar.Accepts(answer), Is.True, answer);
                        }

                        var unlisted = Answer(order, With(valid, name, "not_offered"));
                        Assert.That(grammar.Accepts(unlisted), Is.False, unlisted);
                    }
                    else if (property["maxLength"] != null)
                    {
                        var cap = property["maxLength"].Value<int>();
                        var atCap = Answer(order, With(valid, name, new string('a', cap - 1) + "\n"));
                        var overCap = Answer(order, With(valid, name, new string('a', cap + 1)));
                        Assert.That(grammar.Accepts(atCap), Is.True, "At the cap, an escape counting as one: " + atCap);
                        Assert.That(grammar.Accepts(overCap), Is.False, "Over the cap: " + overCap);
                    }

                    var missing = Answer(order.Where(other => other != name).ToList(), valid);
                    Assert.That(grammar.Accepts(missing), Is.False, "Without required '" + name + "': " + missing);
                }

                Assert.That(grammar.Accepts(Answer(order.Concat(new[] { "extra" }).ToList(), With(valid, "extra", "x"))), Is.False,
                    "An extra key");
                if (order.Count > 1)
                {
                    var reversed = Enumerable.Reverse(order).ToList();
                    Assert.That(grammar.Accepts(Answer(reversed, valid)), Is.False, "Keys out of order");
                }
            }
        }

        [Test]
        public void FollowingAgentAcceptsWellFormedAnswersOnly()
        {
            var grammar = Grammar(FollowingAgent());

            Assert.That(grammar.Accepts("{\"action\":\"move_to\",\"target\":\"bridge\",\"statement\":\"On my way.\"}"), Is.True);
            Assert.That(grammar.Accepts("{ \"action\" : \"move_to\" , \"target\" : \"bridge\" , \"statement\" : \"\" }"), Is.True);
            Assert.That(grammar.Accepts("{\n  \"action\": \"none\",\n  \"target\": \"no_target\",\n  \"statement\": \"say \\\"hi\\\" \\u00e9 \\\\ ok\"\n}"), Is.True);

            Assert.That(grammar.Accepts("{\"action\":\"hack\",\"target\":\"bridge\",\"statement\":\"\"}"), Is.False, "off-list action");
            Assert.That(grammar.Accepts("{\"action\":\"move_to\",\"target\":\"castle\",\"statement\":\"\"}"), Is.False, "off-list target");
            Assert.That(grammar.Accepts("{\"action\":\"move_to\",\"statement\":\"\"}"), Is.False, "no target");
            Assert.That(grammar.Accepts("{\"action\":\"move_to\",\"target\":\"bridge\"}"), Is.False, "no statement");
            Assert.That(grammar.Accepts("{\"action\":\"move_to\"}"), Is.False, "stopped after the action");
            Assert.That(grammar.Accepts("{\"action\":\"move_to\",\"target\":\"bridge\",\"statement\":\"\",}"), Is.False, "trailing comma");
            Assert.That(grammar.Accepts("{\"action\":\"move_to\",\"target\":\"bridge\",\"statement\":\"a\nb\"}"), Is.False, "raw newline in a string");
            Assert.That(grammar.Accepts("{\"action\":\"move_to\",\"target\":\"bridge\",\"statement\":\"\"}" + new string(' ', 21)), Is.False,
                "whitespace is bounded");
        }

        [Test]
        public void PairedGrammarRejectsAnOffBranchPair()
        {
            var grammar = Grammar(QuestGiver());

            Assert.That(grammar.Accepts("{\"action\":\"complete_quest\",\"target\":\"quest_wolf\",\"statement\":\"Done.\"}"), Is.True);
            Assert.That(grammar.Accepts("{\"action\":\"move_to\",\"target\":\"village_gate\",\"statement\":\"\"}"), Is.True);
            Assert.That(grammar.Accepts("{\"action\":\"none\",\"target\":\"no_target\",\"statement\":\"\"}"), Is.True);

            Assert.That(grammar.Accepts("{\"action\":\"complete_quest\",\"target\":\"village_gate\",\"statement\":\"\"}"), Is.False);
            Assert.That(grammar.Accepts("{\"action\":\"none\",\"target\":\"quest_wolf\",\"statement\":\"\"}"), Is.False);
            Assert.That(grammar.Accepts("{\"action\":\"move_to\",\"target\":\"no_target\",\"statement\":\"\"}"), Is.False);
        }

        [Test]
        public void ParametersAreRequiredInTheirOwnBranchOnly()
        {
            var grammar = Grammar(Realm());

            Assert.That(grammar.Accepts("{\"action\":\"raise_tax\",\"target\":\"north\",\"amount\":\"minor\",\"statement\":\"\"}"), Is.True);
            Assert.That(grammar.Accepts("{\"action\":\"name_world\",\"target\":\"no_target\",\"world_name\":\"Vale of Ash\",\"statement\":\"\"}"), Is.True);
            Assert.That(grammar.Accepts("{\"action\":\"none\",\"target\":\"no_target\",\"statement\":\"\"}"), Is.True);

            Assert.That(grammar.Accepts("{\"action\":\"raise_tax\",\"target\":\"north\",\"statement\":\"\"}"), Is.False, "parameter missing");
            Assert.That(grammar.Accepts("{\"action\":\"raise_tax\",\"target\":\"north\",\"amount\":\"huge\",\"statement\":\"\"}"), Is.False, "off-list value");
            Assert.That(grammar.Accepts("{\"action\":\"raise_tax\",\"target\":\"north\",\"statement\":\"\",\"amount\":\"minor\"}"), Is.False, "after the statement");
            Assert.That(grammar.Accepts("{\"action\":\"none\",\"target\":\"no_target\",\"amount\":\"minor\",\"statement\":\"\"}"), Is.False, "another branch's parameter");
            Assert.That(grammar.Accepts("{\"action\":\"name_world\",\"target\":\"no_target\",\"world_name\":\"" + new string('a', 25) + "\",\"statement\":\"\"}"), Is.False,
                "over the free text's cap");
        }

        [Test]
        public void OptionalFieldsMayBeLeftOutAndRequiredOnesMayNot()
        {
            var grammar = Grammar(new DecisionSchema(new[]
            {
                Field("action", "a", "b"),
                Optional("target", TargetRegistry.NoTarget, "t"),
                Field("statement"),
                Optional("note"),
            }));

            Assert.That(grammar.Accepts("{\"action\":\"a\",\"target\":\"t\",\"statement\":\"x\",\"note\":\"n\"}"), Is.True);
            Assert.That(grammar.Accepts("{\"action\":\"a\",\"statement\":\"x\"}"), Is.True);
            Assert.That(grammar.Accepts("{\"action\":\"a\",\"target\":\"t\",\"statement\":\"x\"}"), Is.True);
            Assert.That(grammar.Accepts("{\"action\":\"b\",\"statement\":\"x\",\"note\":\"n\"}"), Is.True);

            Assert.That(grammar.Accepts("{\"action\":\"a\",\"target\":\"t\"}"), Is.False, "no statement");
            Assert.That(grammar.Accepts("{\"target\":\"t\",\"statement\":\"x\"}"), Is.False, "no action");
            Assert.That(grammar.Accepts("{\"action\":\"a\",\"statement\":\"x\",}"), Is.False, "trailing comma");
            Assert.That(grammar.Accepts("{\"action\":\"a\",,\"statement\":\"x\"}"), Is.False, "double comma");

            var allOptional = Grammar(new DecisionSchema(new[] { Optional("action", "a"), Optional("statement") }));
            Assert.That(allOptional.Accepts("{}"), Is.True);
            Assert.That(allOptional.Accepts("{\"statement\":\"x\"}"), Is.True);
            Assert.That(allOptional.Accepts("{\"action\":\"a\",}"), Is.False);
        }

        [Test]
        public void EachEscapedIdIsAcceptedAsItsOwnJsonString()
        {
            var ids = new[] { "say\"hi", "café", "back\\slash", "\U0001F600x", "control\u0001", "none" };
            var grammar = Grammar(new DecisionSchema(new[] { Field("action", ids), Field("statement") }));

            foreach (var id in ids)
            {
                var answer = "{\"action\":" + JsonConvert.ToString(id) + ",\"statement\":\"\"}";
                Assert.That(grammar.Accepts(answer), Is.True, answer);
            }

            Assert.That(grammar.Accepts("{\"action\":\"say\"hi\",\"statement\":\"\"}"), Is.False, "an unescaped quote");
            Assert.That(grammar.Accepts("{\"action\":\"back\\slash\",\"statement\":\"\"}"), Is.False, "an unescaped backslash");
            Assert.That(grammar.Accepts("{\"action\":\"cafe\",\"statement\":\"\"}"), Is.False, "a near miss");
        }

        // The refusal table both serializers must agree on.
        private static IEnumerable<TestCaseData> Refusals()
        {
            DecisionSchema Paired(params ActionTargets[] pairs) => new DecisionSchema(
                new[] { Field("action", "move_to", "none"), Field("target", TargetRegistry.NoTarget, "village_gate", "quest_wolf"), Field("statement") },
                pairs);
            ActionTargets Pair(string action, params string[] targets) => new ActionTargets(new[] { action }, targets);
            var none = Pair("none", TargetRegistry.NoTarget);

            yield return new TestCaseData(new DecisionSchema(new[] { Field(null, "none") }), "has no name").SetName("Refusal_UnnamedField");
            yield return new TestCaseData(new DecisionSchema(new[] { Field("statement"), Field("statement") }), "two fields named").SetName("Refusal_DuplicateField");
            yield return new TestCaseData(new DecisionSchema(new[] { new SchemaField { Name = "action", AllowedValues = new string[0], Required = true } }), "empty list of allowed values")
                .SetName("Refusal_EmptyEnum");
            yield return new TestCaseData(new DecisionSchema(new[] { Field("action", "none", "") }), "null or empty").SetName("Refusal_EmptyEnumValue");
            yield return new TestCaseData(new DecisionSchema(new[] { Field("action", "none", "none") }), "twice").SetName("Refusal_DuplicateEnumValue");
            yield return new TestCaseData(Paired(), "empty list of pairs").SetName("Refusal_NoPairs");
            yield return new TestCaseData(Paired(Pair("move_to", "village_gate"), Pair("move_to", "quest_wolf"), none), "two pairs").SetName("Refusal_ActionInTwoPairs");
            yield return new TestCaseData(Paired(Pair("move_to", "village_gate")), "in no pair").SetName("Refusal_ActionInNoPair");
            yield return new TestCaseData(Paired(Pair("move_to"), none), "are empty").SetName("Refusal_EmptyPairTargets");
            yield return new TestCaseData(Paired(Pair("move_to", ""), none), "null or empty").SetName("Refusal_EmptyPairValue");
            yield return new TestCaseData(Paired(Pair("move_to", "village_gate", "village_gate"), none), "twice").SetName("Refusal_PairValueTwice");
            yield return new TestCaseData(Paired(Pair("move_to", "tower"), none), "does not offer").SetName("Refusal_PairValueNotOffered");
            yield return new TestCaseData(new DecisionSchema(new[] { Field("statement") }, new[] { Pair("move_to", TargetRegistry.NoTarget) }), "action field")
                .SetName("Refusal_PairsWithoutActionField");
            yield return new TestCaseData(new DecisionSchema(new[] { Field("action", "move_to"), Field("statement") }, new[] { Pair("move_to", "village_gate") }),
                    "no target field")
                .SetName("Refusal_PairNamesTargetWithoutTargetField");
            yield return new TestCaseData(Paired(new ActionTargets(new[] { "move_to" }, new[] { "village_gate" }, new[] { Field("amount") }), none),
                    "no allowed values and no MaxLength")
                .SetName("Refusal_UncappedFreeTextParameter");
            yield return new TestCaseData(Paired(new ActionTargets(new[] { "move_to" }, new[] { "village_gate" }, new[] { Field("target", "a") }), none),
                    "two fields named")
                .SetName("Refusal_ParameterNamedLikeAField");
        }

        [TestCaseSource(nameof(Refusals))]
        public void BothSerializersRefuseTheSameSchemas(DecisionSchema schema, string reason)
        {
            var gbnf = Assert.Throws<ArgumentException>(() => new GbnfSerializer().Serialize(schema));
            var json = Assert.Throws<ArgumentException>(() => new JsonSchemaSerializer().Serialize(schema));

            Assert.That(gbnf.Message, Does.Contain(reason), "GBNF");
            Assert.That(json.Message, Does.Contain(reason), "JSON Schema");
        }

        private static string FirstValue(JObject property) =>
            property["enum"] is JArray values ? values.Values<string>().First() : "text";

        private static Dictionary<string, string> With(Dictionary<string, string> values, string name, string value) =>
            new Dictionary<string, string>(values) { [name] = value };

        private static string Answer(IList<string> order, IDictionary<string, string> values) =>
            "{" + string.Join(",", order.Select(name => JsonConvert.ToString(name) + ":" + JsonConvert.ToString(values[name]))) + "}";
    }
}
