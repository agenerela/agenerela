using System;
using UnityEngine;

namespace Agenerela.Providers.Claude
{
    /// <summary>
    /// A <see cref="ClaudeProvider"/> as an asset (DR-034): <see cref="ClaudeSettings"/>' fields with the same
    /// defaults, plus <see cref="ProviderConfig.MaxInFlight"/>. Made with <b>Create → Agenerela → Claude
    /// Provider</b>, and chosen like any provider config: as an agent's own, in a profile, or as the project
    /// default in Project Settings → Agenerela.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It stores the <i>name</i> of the environment variable holding the key, never the key (hard rule 1),
    /// and reads the key when the provider is built. A missing key fails then, naming the variable.
    /// </para>
    /// <para>
    /// A variable set after the Editor started does not reach it: the Editor, and Unity Hub if it launched
    /// the Editor, read their environment once, when they start. An editor opened from a shell, as
    /// <c>unity open</c> does, inherits that shell's.
    /// </para>
    /// </remarks>
    [CreateAssetMenu(menuName = "Agenerela/Claude Provider", fileName = "ClaudeHaiku")]
    public sealed class ClaudeProviderConfig : ProviderConfig
    {
        // The defaults come from ClaudeSettings, so a config and a provider built in code start alike.
        private static readonly ClaudeSettings Defaults = new ClaudeSettings();

        [Tooltip("The model, as the API names it: claude-haiku-5-5 (fastest, cheapest) or claude-sonnet-5-5.")]
        public string Model = Defaults.Model;

        [Tooltip("output_config.effort. Low is the fastest, and the default: a game waits on every decision.")]
        public ClaudeEffort Effort = Defaults.Effort;

        [Tooltip("The thinking field. Model Default sends none, which is adaptive on Claude Haiku 5.5 and Sonnet 5.5. " +
                 "Disabled works on Haiku 5.5; Sonnet 5.5 refuses it and turns thinking off with Between Tools.")]
        public ClaudeThinking Thinking = Defaults.Thinking;

        [Min(1)]
        [Tooltip("max_tokens when the call sets no MaxReplyTokens. Thinking counts against it.")]
        public int MaxTokens = Defaults.MaxTokens;

        [Min(0.001f)]
        [Tooltip("Seconds to wait for one attempt's whole reply.")]
        public float TimeoutSeconds = Defaults.TimeoutSeconds;

        [Tooltip("When a request is sent again after the API answers busy (HTTP 429, 503 or 529, honouring " +
                 "retry-after), and how long the whole call may take (DR-026).")]
        public RetryPolicy Retry = new RetryPolicy();

        [Tooltip("The name of the environment variable holding the key. The key itself is never stored in the asset. " +
                 "Restart Unity, and Unity Hub, after setting it.")]
        public string ApiKeyVariable = ClaudeSettings.DefaultKeyVariable;

        [Tooltip("The API's address. Change it only for a proxy that speaks the same API.")]
        public string Url = Defaults.Url;

        /// <summary>
        /// This config's values as <see cref="ClaudeSettings"/>, a new object each call, with the key read now
        /// from <see cref="ApiKeyVariable"/>.
        /// </summary>
        public ClaudeSettings ToSettings()
        {
            var settings = ClaudeSettings.FromEnvironment(ApiKeyVariable);
            settings.Url = Url;
            settings.Model = Model;
            settings.Effort = Effort;
            settings.Thinking = Thinking;
            settings.MaxTokens = MaxTokens;
            settings.TimeoutSeconds = TimeoutSeconds;
            settings.Retry = (Retry ?? new RetryPolicy()).Copy();
            return settings;
        }

        /// <summary>A new <see cref="ClaudeProvider"/> from <see cref="ToSettings"/>.</summary>
        /// <exception cref="ArgumentException">
        /// The key's variable is not set, or a setting is out of range, as <see cref="ClaudeProvider"/> checks.
        /// </exception>
        protected override ILLMProvider CreateProvider()
        {
            return new ClaudeProvider(ToSettings());
        }
    }
}
