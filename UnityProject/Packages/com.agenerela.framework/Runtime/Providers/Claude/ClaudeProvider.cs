using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Agenerela.Providers.Claude
{
    /// <summary>
    /// A decision from a Claude model, asked through the Anthropic Messages API (<c>POST /v1/messages</c>,
    /// DR-034). <c>new Agent(profile, new ClaudeProvider(ClaudeSettings.FromEnvironment()))</c> decides
    /// with <c>claude-haiku-5-5</c>, the key read from <c>AGENERELA_ANTHROPIC_API_KEY</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Isolated</b> in its own assembly, <c>Agenerela.Claude</c>, which references only the core and
    /// Newtonsoft (hard rule 6). The official C# SDK runs in the Editor but brings 13 more assemblies that
    /// Package Manager cannot install; DR-034 has the evidence.
    /// </para>
    /// <para>
    /// <b>What is sent.</b> The system side of <see cref="DecisionRequest"/> as <c>system</c>; its history as
    /// alternating <c>user</c> and <c>assistant</c> messages; the stimulus as the last <c>user</c> message;
    /// and the schema as structured output, <c>output_config.format</c> of type <c>json_schema</c>, beside
    /// <c>output_config.effort</c>. The schema is <see cref="JsonSchemaSerializer"/>'s, less the two keywords
    /// the API refuses (<see cref="ForClaude"/>). No <c>temperature</c>, <c>top_p</c> or seed: the API
    /// refuses them, so <see cref="DecisionRequest.Temperature"/> and <see cref="DecisionRequest.Seed"/> are
    /// ignored and a decision is never greedy.
    /// </para>
    /// <para>
    /// <b>What comes back.</b> <see cref="ProviderResult.Text"/> is the reply's text blocks, joined, exactly as
    /// received. A reply that stopped for a refusal or at <c>max_tokens</c> is still a result, never an
    /// exception: its text is whatever arrived, which the pipeline then reads as unreadable, and a warning
    /// names the stop reason. Thinking stays out of the text; its length, usually 0 since the API omits it,
    /// is <see cref="ProviderResult.ThinkingCharacters"/>. Token probabilities are never reported: the API
    /// has none.
    /// </para>
    /// <para>
    /// <b>Failures</b> throw <see cref="ProviderException"/>: <see cref="ProviderErrorKind.Unreachable"/> when
    /// nothing answers, <see cref="ProviderErrorKind.ModelNotFound"/> for a model the API does not know,
    /// <see cref="ProviderErrorKind.Rejected"/> for another 4xx (a refused key, a setting the model refuses,
    /// no credit), <see cref="ProviderErrorKind.ServerError"/> for a 5xx,
    /// <see cref="ProviderErrorKind.Timeout"/> after <see cref="ClaudeSettings.TimeoutSeconds"/>, and
    /// <see cref="ProviderErrorKind.MalformedResponse"/> for a reply that is not a message. HTTP 429, 503 and
    /// 529 (overloaded) are sent again under <see cref="ClaudeSettings.Retry"/>, honouring
    /// <c>retry-after</c>, and are <see cref="ProviderErrorKind.RateLimited"/> when it runs out (DR-026).
    /// </para>
    /// <para>
    /// <b>The key</b> goes only in the <c>x-api-key</c> header. No message names it, and any server text a
    /// message quotes has it replaced (hard rule 1). Call <see cref="RequestAsync"/> from the main thread:
    /// the reply is read back on it, as <see cref="OllamaProvider"/>'s is.
    /// </para>
    /// </remarks>
    public sealed class ClaudeProvider : ILLMProvider
    {
        /// <summary>The API version sent as <c>anthropic-version</c>.</summary>
        public const string ApiVersion = "2026-10-21";

        // The longest server text a message quotes.
        private const int Longest = 300;

        // The API's own busy answer, beside RetryPolicy's 429 and 503.
        private const int Overloaded = 529;

        private const string Redacted = "[redacted]";

        private static readonly Encoding Utf8 = new UTF8Encoding(false);

        private readonly HttpClient client;
        private readonly Uri messagesUri;
        private readonly string endpoint;
        private readonly string apiKey;
        private readonly string keySource;
        private readonly string model;
        private readonly ClaudeEffort effort;
        private readonly ClaudeThinking thinking;
        private readonly int maxTokens;
        private readonly float timeoutSeconds;
        private readonly RetryPolicy retry;
        private readonly System.Random jitter = new System.Random();
        private readonly JsonSchemaSerializer serializer = new JsonSchemaSerializer();

        /// <summary>A provider asking the model <paramref name="settings"/> names, with its key.</summary>
        /// <param name="settings">Copied now: changing them later changes nothing for this provider.</param>
        /// <exception cref="ArgumentNullException"><paramref name="settings"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// There is no key, the key has a space or a control character in it, the URL is not an absolute
        /// http or https address without a query or a password, the model is empty, or a number is out of range.
        /// </exception>
        public ClaudeProvider(ClaudeSettings settings)
            : this(settings, new HttpClientHandler())
        {
        }

        // The seam EditMode tests use: a handler that captures the request and answers as the API would.
        internal ClaudeProvider(ClaudeSettings settings, HttpMessageHandler handler)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            keySource = string.IsNullOrWhiteSpace(settings.KeySource) ? "ClaudeSettings.ApiKey" : settings.KeySource.Trim();
            apiKey = (settings.ApiKey ?? "").Trim();
            if (apiKey.Length == 0)
            {
                throw new ArgumentException(
                    $"No Claude API key: {keySource} is not set here. Set it, then restart Unity and Unity Hub, which read " +
                    "their environment when they start (an editor opened from a shell inherits that shell's).",
                    nameof(settings));
            }

            foreach (char c in apiKey)
            {
                if (char.IsWhiteSpace(c) || char.IsControl(c))
                {
                    // The key itself is never named (hard rule 1).
                    throw new ArgumentException(
                        $"The Claude API key in {keySource} contains a space, a line break or another control character. A key is one word.",
                        nameof(settings));
                }
            }

            string trimmed = (settings.Url ?? "").Trim().TrimEnd('/');
            if (!Uri.TryCreate(trimmed + "/v1/messages", UriKind.Absolute, out messagesUri)
                || (messagesUri.Scheme != Uri.UriSchemeHttp && messagesUri.Scheme != Uri.UriSchemeHttps)
                || messagesUri.Query.Length > 0 || messagesUri.Fragment.Length > 0 || messagesUri.UserInfo.Length > 0)
            {
                // The address itself is left out: it may carry a password (hard rule 1).
                throw new ArgumentException(
                    "ClaudeSettings.Url is not an http address with no query or password, such as https://api.anthropic.com.",
                    nameof(settings));
            }

            endpoint = messagesUri.Scheme + "://" + messagesUri.Authority;

            if (string.IsNullOrWhiteSpace(settings.Model))
            {
                throw new ArgumentException("ClaudeSettings.Model is empty. Name a model, such as claude-haiku-5-5.", nameof(settings));
            }

            if (settings.MaxTokens < 1)
            {
                throw new ArgumentException($"ClaudeSettings.MaxTokens is {settings.MaxTokens}. It must be 1 or more.", nameof(settings));
            }

            // CancelAfter takes whole milliseconds as an int, so about 24 days is the most it can wait.
            if (!(settings.TimeoutSeconds > 0f) || settings.TimeoutSeconds > int.MaxValue / 1000f)
            {
                throw new ArgumentException($"ClaudeSettings.TimeoutSeconds is {settings.TimeoutSeconds}. It must be above 0.", nameof(settings));
            }

            // RetryPolicy's own check is internal to the core, so its rules are restated here.
            var policy = settings.Retry ?? new RetryPolicy();
            if (policy.MaxAttempts < 1 || !Finite(policy.MaxWaitSeconds) || !Finite(policy.DeadlineSeconds)
                || policy.DeadlineSeconds > int.MaxValue / 1000f || !Finite(policy.BackoffSeconds) || !Finite(policy.MaxBackoffSeconds))
            {
                throw new ArgumentException("ClaudeSettings.Retry is out of range: MaxAttempts must be 1 or more, and every number " +
                                            "of seconds 0 or more and finite.", nameof(settings));
            }

            // Checked now, so an enum value cast from a bad number fails here, not at the first decision.
            ClaudeSettings.Wire(settings.Effort);
            ClaudeSettings.Wire(settings.Thinking);

            model = settings.Model.Trim();
            effort = settings.Effort;
            thinking = settings.Thinking;
            maxTokens = settings.MaxTokens;
            timeoutSeconds = settings.TimeoutSeconds;
            retry = policy.Copy();

            // The provider's own timeout runs on a token, so it can be told apart from the caller's cancellation.
            client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
            client.DefaultRequestHeaders.ExpectContinue = false;
            client.DefaultRequestHeaders.Add("x-api-key", apiKey);
            client.DefaultRequestHeaders.Add("anthropic-version", ApiVersion);

            Capabilities = new ProviderCapabilities
            {
                SupportsConstrainedDecoding = true,
                // The API keeps schema order for required properties, and every field is required.
                NeedsExplicitPropertyOrdering = false,
                Dialect = SchemaDialect.JsonSchema,
                // Limits depend on the account's tier; the scheduler does not read them yet.
                RateLimit = null,
                RejectsEmptyEnumValues = false,
                // The API reports none, so a call with CheckTarget gets the one-line target rule (#107).
                ReportsTokenProbabilities = false,
                SupportsPairedSchema = true,
            };
        }

        /// <summary><c>"claude"</c>.</summary>
        public string Name => "claude";

        /// <summary>
        /// Constrained decoding (structured output), no explicit property ordering, the <c>JsonSchema</c>
        /// dialect, no rate limit modelled, no token probabilities, and paired schemas accepted.
        /// </summary>
        public ProviderCapabilities Capabilities { get; }

        /// <summary>The model this provider asks for.</summary>
        public string Model => model;

        /// <summary>The effort every request is sent with.</summary>
        public ClaudeEffort Effort => effort;

        /// <summary>The thinking setting every request is sent with.</summary>
        public ClaudeThinking Thinking => thinking;

        /// <summary>
        /// Sends <paramref name="req"/> to <c>/v1/messages</c> and returns the reply's text, its token counts
        /// and the model that answered.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="req"/> is null.</exception>
        /// <exception cref="ArgumentException">
        /// The request has no schema, or its schema cannot be serialized. Thrown by the call, before anything is sent.
        /// </exception>
        public Awaitable<ProviderResult> RequestAsync(DecisionRequest req, CancellationToken ct)
        {
            if (req == null)
            {
                throw new ArgumentNullException(nameof(req));
            }

            if (req.Schema == null)
            {
                throw new ArgumentException("The request has no schema. A request without one is not a decision request.", nameof(req));
            }

            if (req.MaxReplyTokens.HasValue && req.MaxReplyTokens.Value < 1)
            {
                throw new ArgumentException($"The request's MaxReplyTokens is {req.MaxReplyTokens.Value}. The API needs 1 or more.", nameof(req));
            }

            // Built before anything is sent, so a request that cannot be sent fails at the call.
            string body = Body(req);
            return Send(body, ct);
        }

        private async Awaitable<ProviderResult> Send(string body, CancellationToken ct)
        {
            var exchanged = await Exchange(body, ct);
            var result = Read(exchanged.Text, exchanged.Seconds);
            result.Retries = exchanged.Retries;
            result.RetryWaitSeconds = exchanged.RetryWaitSeconds;
            return result;
        }

        // ---- The request ----------------------------------------------------------------------------

        // The body, its fields in the order the API reference lists them.
        internal string Body(DecisionRequest req)
        {
            JToken schema = ForClaude(serializer.Serialize(req.Schema));

            var output = new StringWriter(CultureInfo.InvariantCulture);
            using (var json = new JsonTextWriter(output) { Formatting = Formatting.None })
            {
                json.WriteStartObject();
                json.WritePropertyName("model");
                json.WriteValue(model);
                json.WritePropertyName("max_tokens");
                json.WriteValue(req.MaxReplyTokens ?? maxTokens);

                string system = SystemSide(req);
                if (system.Length > 0)
                {
                    json.WritePropertyName("system");
                    json.WriteValue(system);
                }

                json.WritePropertyName("messages");
                json.WriteStartArray();
                var history = req.History ?? Array.Empty<string>();
                for (int i = 0; i < history.Count; i++)
                {
                    Message(json, i % 2 == 0 ? "user" : "assistant", history[i]);
                }

                Message(json, "user", req.Stimulus);
                json.WriteEndArray();

                string thinkingType = ClaudeSettings.Wire(thinking);
                if (thinkingType != null)
                {
                    json.WritePropertyName("thinking");
                    json.WriteStartObject();
                    json.WritePropertyName("type");
                    json.WriteValue(thinkingType);
                    json.WriteEndObject();
                }

                json.WritePropertyName("output_config");
                json.WriteStartObject();
                json.WritePropertyName("effort");
                json.WriteValue(ClaudeSettings.Wire(effort));
                json.WritePropertyName("format");
                json.WriteStartObject();
                json.WritePropertyName("type");
                json.WriteValue("json_schema");
                json.WritePropertyName("schema");
                schema.WriteTo(json);
                json.WriteEndObject();
                json.WriteEndObject();

                json.WriteEndObject();
            }

            return output.ToString();
        }

        /// <summary>
        /// The serializer's schema in the API's subset of JSON Schema (DR-034): every
        /// <c>propertyOrdering</c> removed, since it is Gemini's keyword, not JSON Schema's; every
        /// <c>maxLength</c> removed and written into its field's description, as the official SDKs do,
        /// since the API's docs list it as unsupported (both 5.5 models accepted it on 9 December 2026,
        /// but nothing says they hold it). Nothing else changes, order included.
        /// </summary>
        /// <remarks>
        /// The cap still holds: <c>SchemaLegalityGuard</c> rejects a longer parameter (DR-030), and the prompt
        /// says "at most N characters" when it lists the actions.
        /// </remarks>
        internal static JToken ForClaude(string schemaJson)
        {
            JToken root = ParseToken(schemaJson);
            Strip(root);
            return root;
        }

        private static void Strip(JToken token)
        {
            if (token is JObject obj)
            {
                obj.Remove("propertyOrdering");
                if (obj["maxLength"] is JValue cap && cap.Type == JTokenType.Integer)
                {
                    obj.Remove("maxLength");
                    string line = $"At most {((long)cap).ToString(CultureInfo.InvariantCulture)} characters.";
                    string description = obj["description"] is JValue d && d.Type == JTokenType.String ? ((string)d).TrimEnd() : "";
                    // Description goes where JSON Schema puts it, after type, so the order a person reads stays the same.
                    if (description.Length == 0)
                    {
                        obj["description"] = line;
                    }
                    else
                    {
                        obj["description"] = description + " " + line;
                    }
                }

                foreach (var property in obj.Properties())
                {
                    Strip(property.Value);
                }
            }
            else if (token is JArray array)
            {
                foreach (var item in array)
                {
                    Strip(item);
                }
            }
        }

        // DecisionRequest's rule: the non-empty system-side blocks, in order, joined by a blank line.
        private static string SystemSide(DecisionRequest req)
        {
            var blocks = new List<string>(3);
            foreach (string block in new[] { req.SystemPrompt, req.FewShotBlock, req.Observations })
            {
                if (!string.IsNullOrEmpty(block))
                {
                    blocks.Add(block);
                }
            }

            return string.Join("\n\n", blocks);
        }

        private static void Message(JsonWriter json, string role, string content)
        {
            json.WriteStartObject();
            json.WritePropertyName("role");
            json.WriteValue(role);
            json.WritePropertyName("content");
            json.WriteValue(content ?? "");
            json.WriteEndObject();
        }

        // ---- The exchange ---------------------------------------------------------------------------

        private struct Exchanged
        {
            public string Text;
            public float Seconds;
            public int Retries;
            public float RetryWaitSeconds;
        }

        private struct Answer
        {
            public int Status;
            public string Text;
            public float Seconds;
            public float? RetryAfter;
        }

        // The pause between attempts. A seam for EditMode tests, which record the pauses asked for
        // rather than wait them out.
        internal Func<TimeSpan, CancellationToken, System.Threading.Tasks.Task> Pause =
            (wait, ct) => System.Threading.Tasks.Task.Delay(wait, ct);

        internal static bool IsBusy(int status)
        {
            return RetryPolicy.IsBusy(status) || status == Overloaded;
        }

        // One request, sent again under the retry policy while the API answers busy (DR-026).
        private async Awaitable<Exchanged> Exchange(string body, CancellationToken ct)
        {
            var whole = Stopwatch.StartNew();
            int retries = 0;
            float paused = 0f;
            while (true)
            {
                float before = retries == 0 ? 0f : (float)whole.Elapsed.TotalSeconds;
                float attemptTimeout = timeoutSeconds;
                bool deadlineCuts = false;
                if (retry.DeadlineSeconds > 0f && retry.DeadlineSeconds - before < attemptTimeout)
                {
                    attemptTimeout = Math.Max(retry.DeadlineSeconds - before, 0.001f);
                    deadlineCuts = true;
                }

                Answer answer;
                try
                {
                    answer = await Attempt(body, attemptTimeout, deadlineCuts, ct);
                }
                catch (ProviderException e)
                {
                    throw Stamped(e, retries, before);
                }

                if (answer.Status >= 200 && answer.Status <= 299)
                {
                    return new Exchanged { Text = answer.Text, Seconds = answer.Seconds, Retries = retries, RetryWaitSeconds = before };
                }

                if (!IsBusy(answer.Status))
                {
                    throw Stamped(Refusal(answer.Status, answer.Text), retries, before);
                }

                int sends = retries + 1;
                float wait = answer.RetryAfter ?? retry.BackoffFor(sends, NextUnit());
                string stop = null;
                if (sends >= retry.MaxAttempts)
                {
                    stop = retry.MaxAttempts == 1
                        ? "RetryPolicy.MaxAttempts is 1, so it was not sent again."
                        : $"It was sent {sends} times, RetryPolicy.MaxAttempts.";
                }
                else if (paused + wait > retry.MaxWaitSeconds)
                {
                    stop = $"The next pause, {Seconds(wait)} s, would pass RetryPolicy.MaxWaitSeconds, {Seconds(retry.MaxWaitSeconds)} s " +
                           $"({Seconds(paused)} s paused already).";
                }
                else if (retry.DeadlineSeconds > 0f && whole.Elapsed.TotalSeconds + wait >= retry.DeadlineSeconds)
                {
                    stop = $"The next pause, {Seconds(wait)} s, would end past RetryPolicy.DeadlineSeconds, " +
                           $"{Seconds(retry.DeadlineSeconds)} s from the first send.";
                }

                if (stop != null)
                {
                    throw Stamped(Busy(answer, sends, (float)whole.Elapsed.TotalSeconds, stop), retries, before);
                }

                try
                {
                    await Pause(TimeSpan.FromSeconds(wait), ct);
                }
                catch (Exception e) when (ct.IsCancellationRequested)
                {
                    throw new OperationCanceledException("The caller cancelled the request to the Claude API while it waited to send it again.", e, ct);
                }

                paused += wait;
                retries++;
            }
        }

        // One send, with its own timeout. Any status comes back; only the transport's failures throw.
        private async Awaitable<Answer> Attempt(string body, float seconds, bool deadlineCuts, CancellationToken ct)
        {
            using (var timeout = new CancellationTokenSource())
            using (var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, timeout.Token))
            using (var message = new HttpRequestMessage(HttpMethod.Post, messagesUri))
            {
                message.Content = new StringContent(body, Utf8, "application/json");
                timeout.CancelAfter(TimeSpan.FromSeconds(seconds));
                var clock = Stopwatch.StartNew();
                var answer = new Answer();

                // No ConfigureAwait(false): each await resumes on the caller's context, the main thread.
                try
                {
                    using (var response = await client.SendAsync(message, linked.Token))
                    {
                        answer.Status = (int)response.StatusCode;
                        answer.Text = Utf8.GetString(await response.Content.ReadAsByteArrayAsync());
                        if (IsBusy(answer.Status))
                        {
                            answer.RetryAfter = RetryAfter(response);
                        }
                    }
                }
                catch (Exception e) when (ct.IsCancellationRequested)
                {
                    throw new OperationCanceledException("The caller cancelled the request to the Claude API.", e, ct);
                }
                catch (Exception e) when (timeout.IsCancellationRequested)
                {
                    throw new ProviderException(ProviderErrorKind.Timeout, Name, deadlineCuts
                        ? $"The Claude API at {endpoint} sent no reply before RetryPolicy.DeadlineSeconds, " +
                          $"{Seconds(retry.DeadlineSeconds)} s from the first send, ran out."
                        : $"The Claude API at {endpoint} sent no reply within {Seconds(timeoutSeconds)} s. Higher effort and " +
                          "thinking take longer; raise ClaudeSettings.TimeoutSeconds if it keeps happening.", e);
                }
                catch (Exception e) when (e is HttpRequestException || e is IOException || e is System.Net.WebException
                                          || e is System.Net.Sockets.SocketException)
                {
                    throw new ProviderException(ProviderErrorKind.Unreachable, Name,
                        $"Nothing answered at {endpoint}. Is this machine online? ({Excerpt(FirstLine(e.GetBaseException().Message))})", e);
                }

                answer.Seconds = (float)clock.Elapsed.TotalSeconds;
                return answer;
            }
        }

        // What a busy answer's retry-after asks for, parsed by HttpClient or, failing that, as text.
        private static float? RetryAfter(HttpResponseMessage response)
        {
            var now = DateTimeOffset.UtcNow;
            float? parsed = RetryPolicy.RetryAfterSeconds(response.Headers.RetryAfter, now);
            if (parsed.HasValue)
            {
                return parsed;
            }

            return response.Headers.TryGetValues("retry-after", out var values)
                ? RetryPolicy.RetryAfterSeconds(string.Join(",", values), now)
                : null;
        }

        // A number from 0 to 1 for the back-off's jitter. Locked: requests may run at once.
        private double NextUnit()
        {
            lock (jitter)
            {
                return jitter.NextDouble();
            }
        }

        private static ProviderException Stamped(ProviderException e, int retries, float waited)
        {
            e.Retries = retries;
            e.RetryWaitSeconds = retries > 0 ? waited : 0f;
            return e;
        }

        // ---- Failures -------------------------------------------------------------------------------

        // The API still busy when the policy ran out (DR-026).
        private ProviderException Busy(Answer answer, int sends, float elapsed, string stop)
        {
            string asked = answer.RetryAfter.HasValue ? $", asking to wait {Seconds(answer.RetryAfter.Value)} s" : "";
            string after = sends > 1 ? $" after {sends} attempts over {Seconds(elapsed)} s" : "";
            ErrorOf(answer.Text, out string type, out string said);
            string what = answer.Status == Overloaded ? "overloaded" : "busy";
            return new ProviderException(ProviderErrorKind.RateLimited, Name,
                $"The Claude API is {what}: HTTP {answer.Status}{Typed(type)}{asked}{after}. {stop} " +
                "Raise ClaudeSettings.Retry's limits to wait longer, or lower the config's MaxInFlight. " +
                $"It said: {Excerpt(Redact(said ?? answer.Text))}");
        }

        // Any final answer outside 2xx. The API's error is {"type":"error","error":{"type":...,"message":...}}.
        private ProviderException Refusal(int status, string text)
        {
            ErrorOf(text, out string type, out string message);
            string said = Excerpt(Redact(message ?? text));

            if (status == 404 && (type == null || type == "not_found_error")
                && (message ?? "").IndexOf("model", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return new ProviderException(ProviderErrorKind.ModelNotFound, Name,
                    $"The Claude API does not know the model '{model}'. Check ClaudeSettings.Model against the models " +
                    $"page, such as claude-haiku-5-5. It said: {said}");
            }

            if (status >= 500)
            {
                return new ProviderException(ProviderErrorKind.ServerError, Name,
                    $"The Claude API failed with HTTP {status}{Typed(type)}: {said}");
            }

            string hint = status == 401
                ? $" The API refused the key: {keySource} must hold a valid Claude API key."
                : status == 402 || type == "billing_error"
                    ? " The account behind the key has no credit or a billing problem."
                    : status == 403
                        ? " The key is valid but not allowed this model or request."
                        : status == 400 && (message ?? "").IndexOf("thinking", StringComparison.OrdinalIgnoreCase) >= 0
                            ? " ClaudeSettings.Thinking may not suit this model: Claude Sonnet 5.5 refuses Disabled and takes " +
                              "BetweenTools; most other models refuse BetweenTools."
                            : status == 400 && (message ?? "").IndexOf("schema", StringComparison.OrdinalIgnoreCase) >= 0
                                ? " The decision schema uses something the API's JSON Schema subset lacks."
                                : "";
            return new ProviderException(ProviderErrorKind.Rejected, Name,
                $"The Claude API refused the request with HTTP {status}{Typed(type)}: {said}{hint}");
        }

        // The error's type and message, or nulls when the body is not the API's error.
        private static void ErrorOf(string text, out string type, out string message)
        {
            type = null;
            message = null;
            try
            {
                if (ParseToken(text) is JObject root && root["error"] is JObject error)
                {
                    type = error["type"] is JValue t && t.Type == JTokenType.String ? (string)t : null;
                    message = error["message"] is JValue m && m.Type == JTokenType.String ? (string)m : null;
                }
            }
            catch (JsonException)
            {
            }
        }

        private static string Typed(string type)
        {
            return string.IsNullOrEmpty(type) ? "" : $" ({type})";
        }

        // ---- The reply ------------------------------------------------------------------------------

        // The API's message, read onto a result. Text is the text blocks exactly as received, joined.
        private ProviderResult Read(string text, float latency)
        {
            JObject root;
            try
            {
                root = ParseToken(text) as JObject ?? throw new JsonReaderException("It is not an object.");
            }
            catch (JsonException e)
            {
                throw Malformed($"it is not one JSON object ({e.Message})", text, e);
            }

            if (!(root["content"] is JArray content))
            {
                throw Malformed("it has no content list", text);
            }

            var reply = new StringBuilder();
            int thinkingCharacters = 0;
            foreach (var block in content)
            {
                if (!(block is JObject fields) || !(fields["type"] is JValue type) || type.Type != JTokenType.String)
                {
                    throw Malformed("a content block has no type", text);
                }

                switch ((string)type)
                {
                    case "text":
                        if (!(fields["text"] is JValue part) || part.Type != JTokenType.String)
                        {
                            throw Malformed("a text block has no text", text);
                        }

                        reply.Append((string)part);
                        break;
                    case "thinking":
                        // Empty unless the request asked to see it, which this provider never does.
                        thinkingCharacters += fields["thinking"] is JValue thought && thought.Type == JTokenType.String
                            ? ((string)thought).Length : 0;
                        break;
                    // redacted_thinking and anything newer: not the reply.
                }
            }

            string stopReason = root["stop_reason"] is JValue stop && stop.Type == JTokenType.String ? (string)stop : null;
            if (stopReason == "refusal" || stopReason == "max_tokens")
            {
                // A reply arrived, so it is a result (ILLMProvider). Its text is not the schema's JSON, which
                // the pipeline reads as unreadable; this says why. The text itself is not logged.
                string category = root["stop_details"] is JObject details && details["category"] is JValue c && c.Type == JTokenType.String
                    ? $", category {(string)c}" : "";
                UnityEngine.Debug.LogWarning(stopReason == "refusal"
                    ? $"[Agenerela] {model} refused the decision (stop_reason refusal{category}). The reply is not the schema's JSON."
                    : $"[Agenerela] {model} stopped at max_tokens ({maxTokens} unless the call set MaxReplyTokens) before the reply ended. " +
                      "Thinking counts against it: raise ClaudeSettings.MaxTokens or lower the effort.");
            }

            var usage = root["usage"] as JObject;
            int input = Count(usage, "input_tokens", text);
            int cacheWrite = Count(usage, "cache_creation_input_tokens", text);
            int cacheRead = Count(usage, "cache_read_input_tokens", text);

            return new ProviderResult
            {
                Text = reply.ToString(),
                LatencySeconds = latency,
                // Every token of the prompt, cached or not.
                PromptTokens = (int)Math.Min(int.MaxValue, (long)input + cacheWrite + cacheRead),
                // Thinking included: it is billed as output.
                CompletionTokens = Count(usage, "output_tokens", text),
                TokenProbabilities = null,
                Model = root["model"] is JValue name && name.Type == JTokenType.String ? (string)name : model,
                ThinkingCharacters = thinkingCharacters,
            };
        }

        // A count the API may leave out, which then reads as 0.
        private int Count(JObject usage, string field, string text)
        {
            var token = usage?[field];
            if (token == null || token.Type == JTokenType.Null)
            {
                return 0;
            }

            if (token.Type != JTokenType.Integer)
            {
                throw Malformed($"its usage.{field} is not a whole number", text);
            }

            long count;
            try
            {
                count = (long)token;
            }
            catch (OverflowException)
            {
                count = -1;
            }

            if (count < 0 || count > int.MaxValue)
            {
                throw Malformed($"its usage.{field} is negative or too large to be a token count", text);
            }

            return (int)count;
        }

        private ProviderException Malformed(string why, string text, Exception inner = null)
        {
            return new ProviderException(ProviderErrorKind.MalformedResponse, Name,
                $"The Claude API at {endpoint} answered, but {why}. The reply began: {Excerpt(Redact(text))}", inner);
        }

        // ---- Text -----------------------------------------------------------------------------------

        // One JSON value and nothing after it. Strings stay as written: by default Newtonsoft turns a
        // string that looks like a date into a DateTime, and a reply must arrive exactly.
        private static JToken ParseToken(string text)
        {
            using (var reader = new JsonTextReader(new StringReader(text ?? "")))
            {
                reader.DateParseHandling = DateParseHandling.None;
                reader.FloatParseHandling = FloatParseHandling.Double;

                var root = JToken.ReadFrom(reader);
                if (reader.Read())
                {
                    throw new JsonReaderException("There is more after the value.");
                }

                return root;
            }
        }

        // Server text with the key replaced, before any of it reaches a message (hard rule 1).
        private string Redact(string text)
        {
            return string.IsNullOrEmpty(text) ? text : text.Replace(apiKey, Redacted);
        }

        // The transport's own words up to the first line break. On Windows, Mono's socket message ends in
        // a line break and a run of NUL characters.
        private static string FirstLine(string text)
        {
            int end = text == null ? -1 : text.IndexOfAny(new[] { '\r', '\n', '\0' });
            return end < 0 ? text : text.Substring(0, end);
        }

        private static string Excerpt(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "(nothing)";
            }

            text = text.Trim();
            return text.Length <= Longest ? text : text.Substring(0, Longest) + "...";
        }

        private static bool Finite(float value)
        {
            return value >= 0f && !float.IsInfinity(value);
        }

        private static string Seconds(float seconds)
        {
            return seconds.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
