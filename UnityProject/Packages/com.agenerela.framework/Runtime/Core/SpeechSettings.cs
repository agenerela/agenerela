using Agenerela.Providers;

namespace Agenerela
{
    /// <summary>Where a speech provider is registered for the helper to find.</summary>
    public static class SpeechSettings
    {
        public static ISpeechProvider Provider { get; set; }
    }
}
