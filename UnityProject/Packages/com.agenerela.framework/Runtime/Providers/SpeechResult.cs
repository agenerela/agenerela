namespace Agenerela.Providers
{
    /// <summary>Plain audio data a speech provider returns.</summary>
    public sealed class SpeechResult
    {
        /// <summary>PCM samples. Empty when there is nothing to play.</summary>
        public float[] Samples { get; }

        /// <summary>Sample rate in Hz.</summary>
        public int SampleRate { get; }

        /// <summary>Channel count. 1 is mono.</summary>
        public int Channels { get; }

        public SpeechResult(float[] samples, int sampleRate, int channels)
        {
            Samples = samples ?? System.Array.Empty<float>();
            SampleRate = sampleRate;
            Channels = channels;
        }
    }
}
