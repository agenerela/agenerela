using System;

namespace Agenerela.Providers.Claude
{
    /// <summary>
    /// How hard a Claude model works on one decision: <c>output_config.effort</c> (DR-034). Lower is
    /// faster and cheaper, and thinks less. Every current model accepts each level.
    /// </summary>
    public enum ClaudeEffort
    {
        /// <summary><c>low</c>: the fastest. The default, since a game waits on every decision.</summary>
        Low,

        /// <summary><c>medium</c>: Claude Haiku 5.5's own default.</summary>
        Medium,

        /// <summary><c>high</c>: Claude Sonnet 5.5's own default.</summary>
        High,

        /// <summary><c>xhigh</c>.</summary>
        XHigh,

        /// <summary><c>max</c>.</summary>
        Max,
    }

    /// <summary>
    /// What the request's <c>thinking</c> field says (DR-034). Sent as chosen: the provider never
    /// swaps one for another per model, so a value a model refuses comes back as an HTTP 400.
    /// </summary>
    public enum ClaudeThinking
    {
        /// <summary>
        /// No <c>thinking</c> field: the model's own default, which is adaptive thinking on Claude
        /// Haiku 5.5 and Claude Sonnet 5.5. The default, since every model accepts it.
        /// </summary>
        ModelDefault,

        /// <summary><c>{"type": "adaptive"}</c>: the model decides whether and how much to think.</summary>
        Adaptive,

        /// <summary>
        /// <c>{"type": "disabled"}</c>: no thinking. Claude Haiku 5.5 takes it at effort <c>high</c> or
        /// below; Claude Sonnet 5.5 and Claude Opus 5.5 answer HTTP 400.
        /// </summary>
        Disabled,

        /// <summary>
        /// <c>{"type": "between_tools"}</c>: Claude Sonnet 5.5's way to turn thinking off, at effort
        /// <c>high</c> or below. Other models answer HTTP 400.
        /// </summary>
        BetweenTools,
    }

    /// <summary>
    /// Which Claude model a <see cref="ClaudeProvider"/> asks, how, and with which key (DR-034). Plain
    /// data: build it in code, with <see cref="FromEnvironment"/> for the key, or from a
    /// <see cref="ClaudeProviderConfig"/>.
    /// </summary>
    public sealed class ClaudeSettings
    {
        /// <summary>
        /// The variable the key is read from unless told another. Not <c>ANTHROPIC_API_KEY</c>, the one the
        /// Anthropic SDKs read, because Claude Code reads that one too: set machine-wide, it would move a
        /// developer's Claude Code sessions onto the key's API billing. A game that wants the SDKs' name
        /// passes it to <see cref="FromEnvironment"/> or sets <see cref="ClaudeProviderConfig.ApiKeyVariable"/>.
        /// </summary>
        public const string DefaultKeyVariable = "AGENERELA_ANTHROPIC_API_KEY";

        /// <summary>The API's address, without <c>/v1/messages</c>. Change it only for a proxy that speaks the same API.</summary>
        public string Url = "https://api.anthropic.com";

        /// <summary>
        /// The key, sent as the <c>x-api-key</c> header and nowhere else. Never written into a message
        /// (hard rule 1). Empty fails when the provider is built.
        /// </summary>
        public string ApiKey = "";

        /// <summary>
        /// Where <see cref="ApiKey"/> came from, such as <c>AGENERELA_ANTHROPIC_API_KEY</c>: named in the messages
        /// for a missing or refused key, so they say what to set. Never the key.
        /// </summary>
        public string KeySource = DefaultKeyVariable;

        /// <summary>The model, as the API names it: <c>claude-haiku-5-5</c> unless set, the fastest and cheapest current one.</summary>
        public string Model = "claude-haiku-5-5";

        /// <summary><c>output_config.effort</c>. <see cref="ClaudeEffort.Low"/> unless set.</summary>
        public ClaudeEffort Effort = ClaudeEffort.Low;

        /// <summary>The <c>thinking</c> field. <see cref="ClaudeThinking.ModelDefault"/>, none sent, unless set.</summary>
        public ClaudeThinking Thinking = ClaudeThinking.ModelDefault;

        /// <summary>
        /// <c>max_tokens</c> when the call sets no <see cref="DecisionRequest.MaxReplyTokens"/>. Thinking
        /// counts against it, so it is far above a decision's own length. 2048 unless set.
        /// </summary>
        public int MaxTokens = 2048;

        /// <summary>Seconds one attempt may take before it is a timeout. 60 unless set.</summary>
        public float TimeoutSeconds = 60f;

        /// <summary>How long a busy API (HTTP 429, 503 or 529) is waited out (DR-026). Three sends within 10 s unless set.</summary>
        public RetryPolicy Retry = new RetryPolicy();

        /// <summary>
        /// Settings whose key is read now from the environment variable <paramref name="keyVariable"/>.
        /// An unset variable leaves the key empty, and building a provider from these settings then
        /// fails with a message naming it.
        /// </summary>
        /// <remarks>
        /// A process reads its environment when it starts: a variable set after Unity, or Unity Hub,
        /// started does not reach it until they are restarted.
        /// </remarks>
        public static ClaudeSettings FromEnvironment(string keyVariable = DefaultKeyVariable)
        {
            string variable = string.IsNullOrWhiteSpace(keyVariable) ? DefaultKeyVariable : keyVariable.Trim();
            return new ClaudeSettings
            {
                ApiKey = (Environment.GetEnvironmentVariable(variable) ?? "").Trim(),
                KeySource = variable,
            };
        }

        // The wire value of each setting.
        internal static string Wire(ClaudeEffort effort)
        {
            switch (effort)
            {
                case ClaudeEffort.Low: return "low";
                case ClaudeEffort.Medium: return "medium";
                case ClaudeEffort.High: return "high";
                case ClaudeEffort.XHigh: return "xhigh";
                case ClaudeEffort.Max: return "max";
                default: throw new ArgumentOutOfRangeException(nameof(effort), effort, "Not a ClaudeEffort.");
            }
        }

        internal static string Wire(ClaudeThinking thinking)
        {
            switch (thinking)
            {
                case ClaudeThinking.ModelDefault: return null;
                case ClaudeThinking.Adaptive: return "adaptive";
                case ClaudeThinking.Disabled: return "disabled";
                case ClaudeThinking.BetweenTools: return "between_tools";
                default: throw new ArgumentOutOfRangeException(nameof(thinking), thinking, "Not a ClaudeThinking.");
            }
        }
    }
}
