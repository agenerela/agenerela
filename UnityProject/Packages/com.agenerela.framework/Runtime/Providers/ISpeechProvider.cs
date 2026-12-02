using System.Threading;
using UnityEngine;

namespace Agenerela.Providers
{
    /// <summary>A text-to-speech backend the framework can call.</summary>
    public interface ISpeechProvider
    {
        string Name { get; }
        SpeechCapabilities Capabilities { get; }
        Awaitable<SpeechResult> SpeakAsync(SpeechRequest request, CancellationToken ct);
    }
}