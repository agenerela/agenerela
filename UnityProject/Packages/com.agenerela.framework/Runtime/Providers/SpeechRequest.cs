namespace Agenerela.Providers
{
    /// <summary>What the framework asks a speech provider to say.</summary>
    public sealed class SpeechRequest
    {
        /// <summary>The final statement, already cleaned.</summary>
        public string Text { get; }

        /// <summary>The agent's voice, if it has one.</summary>
        public AgentVoice Voice { get; }

        public SpeechRequest(string text, AgentVoice voice)
        {
            Text = text ?? "";
            Voice = voice;
        }
    }
}
