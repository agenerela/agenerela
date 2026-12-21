using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace Agenerela.Providers
{
    /// <summary>Speech provider for tests. Records what it was asked to say.</summary>
    public sealed class ScriptedSpeechProvider : ISpeechProvider
    {
        public string Name => "scripted-speech";
        public int DelayMilliseconds;

        public SpeechCapabilities Capabilities { get; } = new SpeechCapabilities
        {
            Voices = new[] { "test-voice" },
            CanChangeRate = true,
            CanChangePitch = true
        };

        public readonly List<SpeechRequest> Received = new List<SpeechRequest>();

        public Awaitable<SpeechResult> SpeakAsync(SpeechRequest request, CancellationToken ct)
        {
            Received.Add(request);
            var source = new AwaitableCompletionSource<SpeechResult>();
            source.TrySetResult(new SpeechResult(System.Array.Empty<float>(), 22050, 1));
            return source.Awaitable;
        }
    }
}