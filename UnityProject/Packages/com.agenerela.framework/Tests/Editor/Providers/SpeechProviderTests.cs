using NUnit.Framework;
using System.Threading.Tasks;
using Agenerela.Providers;
using System.IO;
using Agenerela.Unity;
using UnityEngine;
using UnityEngine.TestTools;

namespace Agenerela.Tests
{
    public sealed class SpeechProviderTests
    {
        [Test]
        public async Task SayAsync_SendsFinalStatementAndVoice()
        {
            var provider = new ScriptedSpeechProvider();
            var identity = new AgentIdentity
            {
                Name = "Gate Guard",
                Voice = new AgentVoice("test-voice")
            };
            var llm = new ScriptedProvider();
            var agent = new Agent(identity, System.Array.Empty<ActionDefinition>(), llm);

            var decision = new AgentDecision("none", "no_target", "The gate is closed.");
            var result = new DecisionResult(decision, new DecisionTelemetry());

            await Speech.SayAsync(agent, result, provider);

            Assert.That(provider.Received.Count, Is.EqualTo(1));
            Assert.That(provider.Received[0].Text, Is.EqualTo("The gate is closed."));
            Assert.That(provider.Received[0].Voice, Is.Not.Null);
            Assert.That(provider.Received[0].Voice.Id, Is.EqualTo("test-voice"));
        }

        [Test]
        public async Task SayAsync_NoProvider_DoesNothing()
        {
            var decision = new AgentDecision("none", "no_target", "The gate is closed.");
            var result = new DecisionResult(decision, new DecisionTelemetry());

            // Should return without throwing.
            await Speech.SayAsync(null, result, null);

            Assert.Pass();
        }

        [Test]
        public async Task SayAsync_SpeaksFinalStatement_NotModelOriginal()
        {
            var provider = new ScriptedSpeechProvider();

            var modelDecision = new AgentDecision("attack", "scarecrow", "I attack the scarecrow.");
            var finalDecision = new AgentDecision("none", "no_target", "I stay put.");
            var telemetry = new DecisionTelemetry();

            // Internal constructor so ModelDecision and Decision are different objects
            var ctor = typeof(DecisionResult).GetConstructor(
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null,
                new[]
                {
                    typeof(AgentDecision),
                    typeof(DecisionTelemetry),
                    typeof(AgentDecision),
                    typeof(GuardVerdict),
                    typeof(DecisionRequest),
                    typeof(ProviderResult),
                    typeof(object)
                },
                null);

            var result = (DecisionResult)ctor.Invoke(new object[]
            {
                finalDecision,
                telemetry,
                modelDecision,
                null,
                null,
                null,
                null
            });

            await Speech.SayAsync(null, result, provider);

            Assert.That(provider.Received.Count, Is.EqualTo(1));
            Assert.That(provider.Received[0].Text, Is.EqualTo("I stay put."));
            Assert.That(provider.Received[0].Text, Is.Not.EqualTo("I attack the scarecrow."));
        }

        [Test]
        public async Task SayAsync_CleansMarkupAndCapsLength()
        {
            var provider = new ScriptedSpeechProvider();
            var longText = new string('a', 600);
            var decision = new AgentDecision("none", "no_target", "<b>" + longText + "</b>");
            var result = new DecisionResult(decision, new DecisionTelemetry());

            await Speech.SayAsync(null, result, provider);

            Assert.That(provider.Received.Count, Is.EqualTo(1));
            Assert.That(provider.Received[0].Text, Does.Not.Contain("<"));
            Assert.That(provider.Received[0].Text, Does.Not.Contain(">"));
            Assert.That(provider.Received[0].Text.Length, Is.LessThanOrEqualTo(500));
        }

        [Test]
        public void Playback_CreatesClipFromSamples()
        {
            var samples = new float[] { 0.1f, -0.2f, 0.3f };
            var result = new SpeechResult(samples, 22050, 1);
            var clip = SpeechPlayback.CreateClip(result, "test");

            Assert.That(clip, Is.Not.Null);
            Assert.That(clip.samples, Is.EqualTo(3));
            Assert.That(clip.frequency, Is.EqualTo(22050));
            Assert.That(clip.channels, Is.EqualTo(1));
        }

        [Test]
        public void Cache_SavesAndLoadsSameSamples()
        {
            var samples = new float[] { 0.5f, -0.5f };
            var result = new SpeechResult(samples, 16000, 1);
            var path = SpeechFileCache.GetPath("hello", new AgentVoice("test-voice"), Path.GetTempPath());

            SpeechFileCache.Save(path, result);
            Assert.That(File.Exists(path), Is.True);

            Assert.That(SpeechFileCache.TryLoad(path, out var loaded), Is.True);
            Assert.That(loaded.SampleRate, Is.EqualTo(16000));
            Assert.That(loaded.Channels, Is.EqualTo(1));
            Assert.That(loaded.Samples, Is.EqualTo(samples));

            File.Delete(path);
        }

        [Test]
        public async Task SayAsync_UsesSpeechSettingsProvider_WhenNonePassed()
        {
            var provider = new ScriptedSpeechProvider();
            SpeechSettings.Provider = provider;

            var decision = new AgentDecision("none", "no_target", "The gate is closed.");
            var result = new DecisionResult(decision, new DecisionTelemetry());

            await Speech.SayAsync(null, result); // no provider argument

            Assert.That(provider.Received.Count, Is.EqualTo(1));
            Assert.That(provider.Received[0].Text, Is.EqualTo("The gate is closed."));

            SpeechSettings.Provider = null; // clean up
        }

        [Test]
        public async Task SayAsync_NoProvider_LogsOnce()
        {
            Speech.ResetNoProviderLog();
            var decision = new AgentDecision("none", "no_target", "The gate is closed.");
            var result = new DecisionResult(decision, new DecisionTelemetry());

            LogAssert.Expect(LogType.Log, "Speech: no provider configured. Statements will not be spoken.");
            await Speech.SayAsync(null, result, null);
            await Speech.SayAsync(null, result, null); // second call should not log

            // An unexpected plain Debug.Log does not fail a test by itself, so a second log would pass unseen.
            LogAssert.NoUnexpectedReceived();
        }
    }
}
