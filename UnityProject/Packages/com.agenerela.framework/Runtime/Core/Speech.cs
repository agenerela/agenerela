using System.Threading;
using UnityEngine;
using Agenerela.Providers;

namespace Agenerela
{
    /// <summary>Speaks a decision's final statement through a speech provider.</summary>
    public static class Speech
    {
        private static bool loggedNoProvider;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnDomainReload()
        {
            loggedNoProvider = false;
        }

        /// <summary>
        /// Speaks the final statement of a decision result. Does nothing if no provider is given.
        /// Logs once when no provider is configured.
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
                if (provider == null && !loggedNoProvider)
                {
                    Debug.Log("Speech: no provider configured. Statements will not be spoken.");
                    loggedNoProvider = true;
                }
                return;
            }

            var text = Clean(result.Decision.Statement);
            var voice = agent != null ? agent.Identity.Voice : null;
            var request = new SpeechRequest(text, voice);

            await provider.SpeakAsync(request, ct);
        }

        // For tests. Clears the one-time log so the test can run more than once.
        internal static void ResetNoProviderLog()
        {
            loggedNoProvider = false;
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