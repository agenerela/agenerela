namespace Agenerela.Providers
{
    /// <summary>What a speech backend can do.</summary>
    public sealed class SpeechCapabilities
    {
        /// <summary>Voice ids this provider knows.</summary>
        public string[] Voices = System.Array.Empty<string>();

        /// <summary>Whether the provider will honor a rate other than 1.</summary>
        public bool CanChangeRate;

        /// <summary>Whether the provider will honor a pitch other than 1.</summary>
        public bool CanChangePitch;
    }
}
