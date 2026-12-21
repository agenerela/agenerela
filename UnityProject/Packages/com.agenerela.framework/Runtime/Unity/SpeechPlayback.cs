using UnityEngine;
using Agenerela.Providers;

namespace Agenerela.Unity
{
    /// <summary>Turns a SpeechResult into an AudioClip and plays it.</summary>
    public static class SpeechPlayback
    {
        public static AudioClip CreateClip(SpeechResult result, string name = "speech")
        {
            if (result == null || result.Samples == null || result.Samples.Length == 0)
            {
                return null;
            }

            var clip = AudioClip.Create(name, result.Samples.Length, result.Channels, result.SampleRate, false);
            clip.SetData(result.Samples, 0);
            return clip;
        }

        public static void Play(AudioSource source, SpeechResult result)
        {
            if (source == null || result == null)
            {
                return;
            }

            var clip = CreateClip(result);
            if (clip == null)
            {
                return;
            }

            source.clip = clip;
            source.Play();
        }
    }
}
