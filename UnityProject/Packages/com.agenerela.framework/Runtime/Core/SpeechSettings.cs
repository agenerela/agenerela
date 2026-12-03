using Agenerela.Providers;
using UnityEngine;

namespace Agenerela
{
    /// <summary>Where a speech provider is registered for the helper to find.</summary>
    public static class SpeechSettings
    {

        public static ISpeechProvider Provider;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnDomainReload()
        {
            Provider = null;
        }
    }
}
