using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Agenerela.Providers;
using Agenerela.Providers.Claude;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Agenerela.Tests
{
    // ClaudeProvider with no key and no network (DR-034): a scripted HttpMessageHandler captures what it
    // sends and answers in the Messages API's shapes. The live round trip is ClaudeLiveTests, which runs
    // only with AGENERELA_ANTHROPIC_API_KEY set. Every await that must not be cancelled goes through
    // Fixtures.NotCancelled, since the Test Framework counts a cancelled Task as passed.
    public sealed class ClaudeProviderTests
    {
        // A stand-in, never a real key: the tests check it reaches the header and nowhere else.
        private const string Key = "sk-ant-test-0123456789abcdef";

        private const string GoToTheTower = "{\"action\":\"move_to\",\"target\":\"tower\",\"statement\":\"On my way.\"}";

        [TearDown]
        public void DestroyFixtures()
        {
            Fixtures.DestroyCreated();
        }

        // ---- The request ------------------------------------------------------------------------------

        [Test]
        public async Task TheVillageGuardDecidesAndTheBodyIsTheMessagesShape()
        {
            var handler = Scripted.Replying(Message(GoToTheTower));
            var agent = Fixtures.VillageGuard(Provider(handler));

            var result = await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower."));

            Assert.That(result.Decision, Is.Not.Null, result.Telemetry.ErrorMessage);
            Assert.That(result.Decision.ActionId, Is.EqualTo("move_to"));
            Assert.That(result.Decision.TargetId, Is.EqualTo("tower"));
            Assert.That(handler.Requests, Has.Count.EqualTo(1));

            var sent = handler.Requests[0];
            Assert.That(sent.Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(sent.Uri, Is.EqualTo(new Uri("https://api.anthropic.com/v1/messages")));
            Assert.That(sent.ContentType, Is.EqualTo("application/json"));

            var body = JObject.Parse(sent.Body);
            Assert.That(body.Properties().Select(p => p.Name),
                Is.EqualTo(new[] { "model", "max_tokens", "system", "messages", "output_config" }),
                "The fields, in order. No thinking field unless set, and no sampling parameter.");
            Assert.That((string)body["model"], Is.EqualTo("claude-haiku-5-5"));
            Assert.That((int)body["max_tokens"], Is.EqualTo(2048));
            Assert.That((string)body["system"], Does.StartWith("You are Village Guard"));

            var messages = (JArray)body["messages"];
            Assert.That(messages, Has.Count.EqualTo(1));
            Assert.That((string)messages[0]["role"], Is.EqualTo("user"));
            Assert.That((string)messages[0]["content"], Is.EqualTo("Player: \"Go to the tower.\""));

            var output = (JObject)body["output_config"];
            Assert.That((string)output["effort"], Is.EqualTo("low"), "Low unless set: the fastest level.");
            Assert.That((string)output["format"]["type"], Is.EqualTo("json_schema"));
            var schema = (JObject)output["format"]["schema"];
            Assert.That(((JObject)schema["properties"]).Properties().Select(p => p.Name),
                Is.EqualTo(new[] { "action", "target", "statement" }), "Field order survives (AGENTS.md).");
            Assert.That(schema["required"].Select(v => (string)v), Is.EqualTo(new[] { "action", "target", "statement" }),
                "Every field required, so the API keeps schema order.");
            Assert.That((bool)schema["additionalProperties"], Is.False);
            Assert.That(schema["propertyOrdering"], Is.Null, "Gemini's keyword, which the API does not take.");
        }

        [Test]
        public async Task TheKeyGoesInTheApiKeyHeaderAndNowhereElse()
        {
            var handler = Scripted.Replying(Message(GoToTheTower));
            await Fixtures.NotCancelled(Provider(handler).RequestAsync(Request(), CancellationToken.None));

            var sent = handler.Requests[0];
            Assert.That(sent.Headers["x-api-key"], Is.EqualTo(Key));
            Assert.That(sent.Headers["anthropic-version"], Is.EqualTo(ClaudeProvider.ApiVersion));
            Assert.That(sent.Headers.ContainsKey("Authorization"), Is.False);
            Assert.That(sent.Uri.ToString(), Does.Not.Contain(Key));
            Assert.That(sent.Body, Does.Not.Contain(Key));
        }

        [Test]
        public async Task TemperatureAndSeedAreNeverSent()
        {
            var handler = Scripted.Replying(Message(GoToTheTower));
            var request = Request();
            request.Temperature = 0.7f;
            request.Seed = 3;

            await Fixtures.NotCancelled(Provider(handler).RequestAsync(request, CancellationToken.None));

            string body = handler.Requests[0].Body;
            foreach (string field in new[] { "temperature", "top_p", "top_k", "seed" })
            {
                Assert.That(body, Does.Not.Contain("\"" + field + "\""), $"The API version {ClaudeProvider.ApiVersion} refuses {field}.");
            }
        }

        [Test]
        public async Task SystemHistoryAndStimulusAreComposedAsDecisionRequestFixesThem()
        {
            var handler = Scripted.Replying(Message(GoToTheTower));
            var request = Request();
            request.SystemPrompt = "You are a guard.";
            request.FewShotBlock = "Examples:\nA -> b";
            request.Observations = "You know:\n- It is night.";
            request.History = new List<string> { "Player: \"Hello.\"", "{\"action\":\"none\",\"target\":\"no_target\",\"statement\":\"Hi.\"}" };
            request.Stimulus = "Player: \"Go to the tower.\"";

            await Fixtures.NotCancelled(Provider(handler).RequestAsync(request, CancellationToken.None));

            var body = JObject.Parse(handler.Requests[0].Body);
            Assert.That((string)body["system"], Is.EqualTo("You are a guard.\n\nExamples:\nA -> b\n\nYou know:\n- It is night."));
            var messages = (JArray)body["messages"];
            Assert.That(messages.Select(m => (string)m["role"]), Is.EqualTo(new[] { "user", "assistant", "user" }));
            Assert.That(messages.Select(m => (string)m["content"]), Is.EqualTo(new[] { request.History[0], request.History[1], request.Stimulus }));
        }

        [TestCase(ClaudeThinking.ModelDefault, null)]
        [TestCase(ClaudeThinking.Adaptive, "adaptive")]
        [TestCase(ClaudeThinking.Disabled, "disabled")]
        [TestCase(ClaudeThinking.BetweenTools, "between_tools")]
        public async Task ThinkingIsSentAsSet(ClaudeThinking thinking, string wire)
        {
            var handler = Scripted.Replying(Message(GoToTheTower));
            await Fixtures.NotCancelled(Provider(handler, new ClaudeSettings { Thinking = thinking })
                .RequestAsync(Request(), CancellationToken.None));

            var body = JObject.Parse(handler.Requests[0].Body);
            if (wire == null)
            {
                Assert.That(body["thinking"], Is.Null, "None sent: the model's own default.");
            }
            else
            {
                Assert.That(body["thinking"].ToString(Newtonsoft.Json.Formatting.None), Is.EqualTo("{\"type\":\"" + wire + "\"}"));
            }
        }

        [TestCase(ClaudeEffort.Low, "low")]
        [TestCase(ClaudeEffort.Medium, "medium")]
        [TestCase(ClaudeEffort.High, "high")]
        [TestCase(ClaudeEffort.XHigh, "xhigh")]
        [TestCase(ClaudeEffort.Max, "max")]
        public async Task EffortIsSentAsSet(ClaudeEffort effort, string wire)
        {
            var handler = Scripted.Replying(Message(GoToTheTower));
            await Fixtures.NotCancelled(Provider(handler, new ClaudeSettings { Effort = effort })
                .RequestAsync(Request(), CancellationToken.None));

            Assert.That((string)JObject.Parse(handler.Requests[0].Body)["output_config"]["effort"], Is.EqualTo(wire));
        }

        [Test]
        public async Task TheCallsMaxReplyTokensReplacesTheSettingsMaxTokens()
        {
            var handler = Scripted.Replying(Message(GoToTheTower));
            var request = Request();
            request.MaxReplyTokens = 300;

            await Fixtures.NotCancelled(Provider(handler).RequestAsync(request, CancellationToken.None));

            Assert.That((int)JObject.Parse(handler.Requests[0].Body)["max_tokens"], Is.EqualTo(300));
        }

        // ---- The schema ---------------------------------------------------------------------------

        [Test]
        public void APairedSchemaKeepsItsBranchesAndLosesOnlyWhatTheApiRefuses()
        {
            var name = new SchemaField { Name = "name", Description = "The name to give.", MaxLength = 20, Required = true };
            var schema = new DecisionSchema(
                new[]
                {
                    new SchemaField { Name = "action", AllowedValues = new[] { "give_name", "none" }, Required = true },
                    new SchemaField { Name = "target", AllowedValues = new[] { "no_target" }, Required = true },
                    new SchemaField { Name = "statement", Required = true },
                },
                new[]
                {
                    new ActionTargets(new[] { "give_name" }, new[] { "no_target" }, new[] { name }),
                    new ActionTargets(new[] { "none" }, new[] { "no_target" }),
                });
            string original = new JsonSchemaSerializer().Serialize(schema);
            Assert.That(original, Does.Contain("\"maxLength\"").And.Contain("\"propertyOrdering\""), "What the serializer writes for Ollama.");

            var claude = ClaudeProvider.ForClaude(original);

            string text = claude.ToString();
            Assert.That(text, Does.Not.Contain("maxLength").And.Not.Contain("propertyOrdering"));
            var branches = (JArray)claude["anyOf"];
            Assert.That(branches, Has.Count.EqualTo(2));
            var first = (JObject)branches[0]["properties"];
            Assert.That(first.Properties().Select(p => p.Name), Is.EqualTo(new[] { "action", "target", "name", "statement" }),
                "The parameter before the statement (DR-023), order kept.");
            Assert.That((string)first["name"]["description"], Is.EqualTo("The name to give. At most 20 characters."));

            // Everything else is the serializer's own output, value for value.
            var expected = JObject.Parse(original);
            ((JObject)expected["anyOf"][0]["properties"]["name"]).Remove("maxLength");
            expected["anyOf"][0]["properties"]["name"]["description"] = "The name to give. At most 20 characters.";
            foreach (var branch in (JArray)expected["anyOf"])
            {
                ((JObject)branch).Remove("propertyOrdering");
            }

            Assert.That(JToken.DeepEquals(claude, expected), Is.True, claude.ToString());
        }

        [Test]
        public void ACapWithNoDescriptionBecomesTheDescription()
        {
            var claude = ClaudeProvider.ForClaude("{\"type\":\"object\",\"properties\":{\"x\":{\"type\":\"string\",\"maxLength\":7}}}");
            Assert.That((string)claude["properties"]["x"]["description"], Is.EqualTo("At most 7 characters."));
        }

        // ---- The reply ----------------------------------------------------------------------------

        [Test]
        public async Task TheReplyIsTheTextBlocksExactlyWithItsCountsAndModel()
        {
            string envelope = new JObject
            {
                ["id"] = "msg_1",
                ["type"] = "message",
                ["role"] = "assistant",
                ["model"] = "claude-haiku-5-5",
                ["content"] = new JArray
                {
                    new JObject { ["type"] = "thinking", ["thinking"] = "abc", ["signature"] = "sig" },
                    new JObject { ["type"] = "text", ["text"] = "{\"action\":\"move_to\"," },
                    new JObject { ["type"] = "text", ["text"] = "\"target\":\"tower\",\"statement\":\"  On my way. \"}" },
                },
                ["stop_reason"] = "end_turn",
                ["usage"] = new JObject
                {
                    ["input_tokens"] = 400, ["cache_creation_input_tokens"] = 20, ["cache_read_input_tokens"] = 5, ["output_tokens"] = 33,
                },
            }.ToString();
            var handler = Scripted.Replying(envelope);

            var result = await Fixtures.NotCancelled(Provider(handler).RequestAsync(Request(), CancellationToken.None));

            Assert.That(result.Text, Is.EqualTo("{\"action\":\"move_to\",\"target\":\"tower\",\"statement\":\"  On my way. \"}"),
                "Joined, untrimmed, thinking left out.");
            Assert.That(result.PromptTokens, Is.EqualTo(425), "Every prompt token, cached or not.");
            Assert.That(result.CompletionTokens, Is.EqualTo(33));
            Assert.That(result.Model, Is.EqualTo("claude-haiku-5-5"));
            Assert.That(result.ThinkingCharacters, Is.EqualTo(3));
            Assert.That(result.Thinking, Is.Null);
            Assert.That(result.TokenProbabilities, Is.Null, "The API reports none.");
            Assert.That(result.Retries, Is.EqualTo(0));
        }

        [Test]
        public async Task ARefusalIsAResultWhoseTextThePipelineCannotRead()
        {
            string envelope = Message("I can't help with that.", stopReason: "refusal",
                stopDetails: new JObject { ["type"] = "refusal", ["category"] = "cyber", ["explanation"] = "x" });
            var provider = Provider(Scripted.Replying(envelope));

            LogAssert.Expect(LogType.Warning, new Regex("refused the decision \\(stop_reason refusal, category cyber\\)"));
            var result = await Fixtures.NotCancelled(provider.RequestAsync(Request(), CancellationToken.None));

            Assert.That(result.Text, Is.EqualTo("I can't help with that."), "Whatever arrived, as it arrived.");

            // Through an agent: a failed decision, never an exception.
            var agent = Fixtures.VillageGuard(Provider(Scripted.Replying(envelope)));
            LogAssert.Expect(LogType.Warning, new Regex("refused the decision"));
            LogAssert.Expect(LogType.Warning, new Regex("The reply was"));
            var decided = await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower."));
            Assert.That(decided.Decision, Is.Null);
            Assert.That(decided.Telemetry.ErrorKind, Is.EqualTo(PipelineErrorKind.UnreadableReply));
        }

        [Test]
        public async Task StoppingAtMaxTokensIsAResultToo()
        {
            var provider = Provider(Scripted.Replying(Message("{\"action\":\"move_", stopReason: "max_tokens")));

            LogAssert.Expect(LogType.Warning, new Regex("stopped at max_tokens"));
            var result = await Fixtures.NotCancelled(provider.RequestAsync(Request(), CancellationToken.None));

            Assert.That(result.Text, Is.EqualTo("{\"action\":\"move_"));
        }

        [Test]
        public async Task AReplyThatIsNotAMessageIsMalformed()
        {
            var failure = await Fails(Provider(Scripted.Replying("{\"id\":\"x\"}")));
            Assert.That(failure.Kind, Is.EqualTo(ProviderErrorKind.MalformedResponse));
            Assert.That(failure.Message, Does.Contain("no content list"));
        }

        // ---- Busy -----------------------------------------------------------------------------------

        [TestCase(429, "rate_limit_error")]
        [TestCase(529, "overloaded_error")]
        [TestCase(503, "api_error")]
        public async Task ABusyAnswerIsSentAgainAfterItsRetryAfter(int status, string type)
        {
            var handler = new Scripted();
            handler.Then((HttpStatusCode)status, Error(type, "Slow down."), retryAfter: "2");
            handler.Then(HttpStatusCode.OK, Message(GoToTheTower));
            var pauses = new List<TimeSpan>();
            var provider = Provider(handler, null, pauses);

            var result = await Fixtures.NotCancelled(provider.RequestAsync(Request(), CancellationToken.None));

            Assert.That(result.Text, Is.EqualTo(GoToTheTower));
            Assert.That(handler.Requests, Has.Count.EqualTo(2));
            Assert.That(pauses, Is.EqualTo(new[] { TimeSpan.FromSeconds(2) }), "The pause retry-after asked for.");
            Assert.That(result.Retries, Is.EqualTo(1));
        }

        [Test]
        public async Task StillBusyWhenThePolicyRunsOutIsRateLimited()
        {
            var handler = new Scripted();
            for (int i = 0; i < 3; i++)
            {
                handler.Then((HttpStatusCode)429, Error("rate_limit_error", "Number of requests has exceeded your rate limit."), retryAfter: "1");
            }

            var pauses = new List<TimeSpan>();
            var failure = await Fails(Provider(handler, new ClaudeSettings { Retry = new RetryPolicy { MaxAttempts = 3 } }, pauses));

            Assert.That(failure.Kind, Is.EqualTo(ProviderErrorKind.RateLimited));
            Assert.That(failure.Retries, Is.EqualTo(2));
            Assert.That(handler.Requests, Has.Count.EqualTo(3));
            Assert.That(failure.Message, Does.Contain("HTTP 429 (rate_limit_error)"));
        }

        // ---- Refusals by the API ----------------------------------------------------------------------

        [Test]
        public async Task ARefusedKeyIsRejectedAndNeverQuoted()
        {
            // A server that echoes the key back must not get it into the message.
            var provider = Provider(Scripted.Replying(Error("authentication_error", "invalid x-api-key " + Key), (HttpStatusCode)401));

            var failure = await Fails(provider);

            Assert.That(failure.Kind, Is.EqualTo(ProviderErrorKind.Rejected));
            Assert.That(failure.Message, Does.Not.Contain(Key));
            Assert.That(failure.Message, Does.Contain("[redacted]"));
            Assert.That(failure.Message, Does.Contain("AGENERELA_ANTHROPIC_API_KEY"), "It says which variable to fix.");
        }

        [Test]
        public async Task AnUnknownModelIsModelNotFound()
        {
            var failure = await Fails(Provider(Scripted.Replying(Error("not_found_error", "model: claude-nope"), HttpStatusCode.NotFound)));
            Assert.That(failure.Kind, Is.EqualTo(ProviderErrorKind.ModelNotFound));
            Assert.That(failure.Message, Does.Contain("claude-haiku-5-5"));
        }

        [Test]
        public async Task ARefusedThinkingSettingSaysWhichOneTheModelTakes()
        {
            var failure = await Fails(Provider(Scripted.Replying(
                Error("invalid_request_error", "thinking.type: 'disabled' is not supported for this model."), HttpStatusCode.BadRequest)));
            Assert.That(failure.Kind, Is.EqualTo(ProviderErrorKind.Rejected));
            Assert.That(failure.Message, Does.Contain("BetweenTools"));
        }

        [Test]
        public async Task AServerFailureIsServerError()
        {
            var failure = await Fails(Provider(Scripted.Replying(Error("api_error", "Internal error."), HttpStatusCode.InternalServerError)));
            Assert.That(failure.Kind, Is.EqualTo(ProviderErrorKind.ServerError));
        }

        // ---- The key, and settings ----------------------------------------------------------------------

        [Test]
        public void NoKeyFailsAtConstructionNamingTheVariable()
        {
            var settings = new ClaudeSettings { ApiKey = "", KeySource = "AGENERELA_ANTHROPIC_API_KEY" };

            var failure = Assert.Throws<ArgumentException>(() => new ClaudeProvider(settings, new Scripted()));

            Assert.That(failure.Message, Does.Contain("AGENERELA_ANTHROPIC_API_KEY"));
            Assert.That(failure.Message, Does.Contain("restart"), "The restart pitfall, said where it bites.");
        }

        [Test]
        public void AConfigWhoseVariableIsNotSetNamesTheConfigAndTheVariable()
        {
            var config = ScriptableObject.CreateInstance<ClaudeProviderConfig>();
            try
            {
                config.name = "ClaudeTest";
                config.ApiKeyVariable = "AGENERELA_TEST_CLAUDE_KEY_THAT_IS_NEVER_SET";

                var failure = Assert.Throws<InvalidOperationException>(() => _ = config.Provider);

                Assert.That(failure.Message, Does.Contain("ClaudeTest"));
                Assert.That(failure.Message, Does.Contain("AGENERELA_TEST_CLAUDE_KEY_THAT_IS_NEVER_SET"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void AConfigStartsWithTheSettingsDefaults()
        {
            var config = ScriptableObject.CreateInstance<ClaudeProviderConfig>();
            try
            {
                var defaults = new ClaudeSettings();
                Assert.That(config.Model, Is.EqualTo(defaults.Model));
                Assert.That(config.Effort, Is.EqualTo(ClaudeEffort.Low));
                Assert.That(config.Thinking, Is.EqualTo(ClaudeThinking.ModelDefault));
                Assert.That(config.MaxTokens, Is.EqualTo(defaults.MaxTokens));
                Assert.That(config.ApiKeyVariable, Is.EqualTo("AGENERELA_ANTHROPIC_API_KEY"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void ProviderSaysItReportsNoTokenProbabilities()
        {
            var provider = Provider(new Scripted());
            Assert.That(provider.Name, Is.EqualTo("claude"));
            Assert.That(provider.Capabilities.ReportsTokenProbabilities, Is.False);
            Assert.That(provider.Capabilities.SupportsConstrainedDecoding, Is.True);
            Assert.That(provider.Capabilities.Dialect, Is.EqualTo(SchemaDialect.JsonSchema));
        }

        [Test]
        public async Task TheCallersCancellationThrows()
        {
            var handler = Scripted.Hanging();
            var provider = Provider(handler);
            using (var cts = new CancellationTokenSource())
            {
                var pending = provider.RequestAsync(Request(), cts.Token);
                cts.Cancel();
                try
                {
                    await pending;
                    Assert.Fail("A cancelled request returned a result.");
                }
                catch (OperationCanceledException)
                {
                }
            }

            Assert.That(handler.Aborted, Is.True, "The HTTP request itself was aborted.");
        }

        // ---- Helpers --------------------------------------------------------------------------------

        private static ClaudeProvider Provider(Scripted handler, ClaudeSettings settings = null, List<TimeSpan> pauses = null)
        {
            settings = settings ?? new ClaudeSettings();
            settings.ApiKey = Key;
            var provider = new ClaudeProvider(settings, handler);
            provider.Pause = (wait, ct) =>
            {
                pauses?.Add(wait);
                return Task.CompletedTask;
            };
            return provider;
        }

        private static DecisionRequest Request()
        {
            return new DecisionRequest
            {
                SystemPrompt = "You are a guard.",
                Stimulus = "Player: \"Go to the tower.\"",
                Schema = new DecisionSchema(new[]
                {
                    new SchemaField { Name = "action", AllowedValues = new[] { "move_to", "none" }, Required = true },
                    new SchemaField { Name = "target", AllowedValues = new[] { "no_target", "tower" }, Required = true },
                    new SchemaField { Name = "statement", Required = true },
                }),
            };
        }

        private static string Message(string text, string stopReason = "end_turn", JObject stopDetails = null)
        {
            return new JObject
            {
                ["id"] = "msg_test",
                ["type"] = "message",
                ["role"] = "assistant",
                ["model"] = "claude-haiku-5-5",
                ["content"] = new JArray { new JObject { ["type"] = "text", ["text"] = text } },
                ["stop_reason"] = stopReason,
                ["stop_details"] = stopDetails,
                ["usage"] = new JObject { ["input_tokens"] = 100, ["output_tokens"] = 20 },
            }.ToString();
        }

        private static string Error(string type, string message)
        {
            return new JObject
            {
                ["type"] = "error",
                ["error"] = new JObject { ["type"] = type, ["message"] = message },
                ["request_id"] = "req_test",
            }.ToString();
        }

        // The ProviderException a request ends in.
        private static async Task<ProviderException> Fails(ClaudeProvider provider)
        {
            try
            {
                await Fixtures.NotCancelled(provider.RequestAsync(Request(), CancellationToken.None));
            }
            catch (ProviderException e)
            {
                return e;
            }

            Assert.Fail("The request did not fail.");
            return null;
        }

        private sealed class Sent
        {
            public HttpMethod Method;
            public Uri Uri;
            public string ContentType;
            public string Body;
            public Dictionary<string, string> Headers;
        }

        // Answers each request with the next scripted response, the last one again once they run out.
        private sealed class Scripted : HttpMessageHandler
        {
            private readonly List<Func<CancellationToken, Task<HttpResponseMessage>>> answers =
                new List<Func<CancellationToken, Task<HttpResponseMessage>>>();

            public readonly List<Sent> Requests = new List<Sent>();

            public bool Aborted { get; private set; }

            public static Scripted Replying(string body, HttpStatusCode status = HttpStatusCode.OK)
            {
                var handler = new Scripted();
                handler.Then(status, body);
                return handler;
            }

            public static Scripted Hanging()
            {
                var handler = new Scripted();
                handler.answers.Add(ct =>
                {
                    var never = new TaskCompletionSource<HttpResponseMessage>();
                    ct.Register(() =>
                    {
                        handler.Aborted = true;
                        never.TrySetCanceled(ct);
                    });
                    return never.Task;
                });
                return handler;
            }

            public void Then(HttpStatusCode status, string body, string retryAfter = null)
            {
                answers.Add(ct =>
                {
                    var response = new HttpResponseMessage(status) { Content = new StringContent(body, new UTF8Encoding(false), "application/json") };
                    if (retryAfter != null)
                    {
                        response.Headers.TryAddWithoutValidation("retry-after", retryAfter);
                    }

                    return Task.FromResult(response);
                });
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            {
                var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var header in request.Headers)
                {
                    headers[header.Key] = string.Join(",", header.Value);
                }

                Requests.Add(new Sent
                {
                    Method = request.Method,
                    Uri = request.RequestUri,
                    ContentType = request.Content?.Headers.ContentType?.MediaType,
                    Body = request.Content == null ? "" : request.Content.ReadAsStringAsync().Result,
                    Headers = headers,
                });

                if (answers.Count == 0)
                {
                    throw new InvalidOperationException("No answer scripted.");
                }

                var answer = answers[Math.Min(Requests.Count - 1, answers.Count - 1)];
                return answer(ct);
            }
        }
    }
}
