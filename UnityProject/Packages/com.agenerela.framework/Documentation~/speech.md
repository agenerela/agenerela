# Speech

The framework can turn an agent's final statement into sound through a pluggable text-to-speech backend. The core ships no voice model. A developer supplies one that implements `ISpeechProvider`.

This feature was developed by Hunter Hudson (@Hunaveli) for the Agenerela framework.

## What it is

After an agent decides and the guards have run, the game can ask the framework to speak the statement that was allowed. The framework hands the text and the agent's voice to whatever speech provider is configured. The provider returns plain audio data. Unity code then turns that data into an `AudioClip` and plays it.

Speech is never a side effect of `DecideAsync`. The developer chooses when to call it.

## Voice

An agent may have an optional voice. The voice is an open string id plus rate and pitch. There is no built-in list of voices. The id is whatever the plugged-in backend understands.

```csharp
identity.Voice = new AgentVoice("northern-low") { Rate = 0.95f };
```

Agents that never speak leave the field null. Existing agents are unchanged.

## Calling it

```csharp
await Speech.SayAsync(agent, result);
```

- The helper speaks `result.Decision.Statement` — the statement the guards let through.
- A refused decision is spoken with its final line, never with the model's original words.
- If no speech provider is configured, the call does nothing.
- Text is cleaned before it is sent (markup stripped, length capped) because it comes from a model.

A provider can be passed directly to the call or registered once on `SpeechSettings.Provider`.

## Unity playback and cache

`SpeechPlayback` turns a `SpeechResult` into an `AudioClip`.  
`SpeechFileCache` stores the audio on disk keyed by a hash of the text and voice so the same line is not generated twice.

Both live under `Runtime/Unity/` so the pure runtime stays free of Unity audio types.

## Backends

Real speech backends (Windows voices, a local neural model, a server) are separate packages or version-defined assemblies. The core only defines the interface and ships a scripted provider for tests.
