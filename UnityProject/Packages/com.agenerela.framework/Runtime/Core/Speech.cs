using System.Threading;
using UnityEngine;
using Agenerela.Providers;

namespace Agenerela
{
    /// <summary>Speaks a decision's final statement through a speech provider.</summary>
    public static class Speech
    {
        /// <summary>
        /// Speaks the final statement of a decision result. Does nothing if no provider is given.
        /// </summary>
        public static async Awaitable SayAsync(
            Agent agent,
            DecisionResult result,
            ISpeechProvider provider = null,
            CancellationToken ct = default)
        {
            provider ??= SpeechSettings.Provider;

            if (provider == null || result == null || result.Decision == null)
            {
                return;
            }

            var text = Clean(result.Decision.Statement);
            var voice = agent != null ? agent.Identity.Voice : null;
            var request = new SpeechRequest(text, voice);
            await provider.SpeakAsync(request, ct);
        }

        private static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "";
            }

            var cleaned = text.Replace("<", "").Replace(">", "");
            const int max = 500;
            return cleaned.Length > max ? cleaned.Substring(0, max) : cleaned;
        }
    }
}