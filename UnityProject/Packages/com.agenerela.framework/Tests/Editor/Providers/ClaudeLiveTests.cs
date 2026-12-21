using System;
using System.Threading;
using System.Threading.Tasks;
using Agenerela.Providers.Claude;
using NUnit.Framework;
using UnityEngine;

namespace Agenerela.Tests
{
    // ClaudeProvider against the real Messages API (DR-034). Runs only when AGENERELA_ANTHROPIC_API_KEY is set, and
    // spends a fraction of a cent: one decision on AGENERELA_CLAUDE_MODEL, claude-haiku-5-5 unless set.
    // The key is read from the environment and goes only in the request's header.
    [Category("RequiresClaude")]
    public sealed class ClaudeLiveTests
    {
        [TearDown]
        public void DestroyFixtures()
        {
            Fixtures.DestroyCreated();
        }

        [Test]
        public async Task TheVillageGuardGoesToTheTower()
        {
            var settings = ClaudeSettings.FromEnvironment();
            if (settings.ApiKey.Length == 0)
            {
                Assert.Ignore("AGENERELA_ANTHROPIC_API_KEY is not set, so there is no Claude API to ask.");
            }

            string model = Environment.GetEnvironmentVariable("AGENERELA_CLAUDE_MODEL");
            if (!string.IsNullOrWhiteSpace(model))
            {
                settings.Model = model.Trim();
            }

            var agent = Fixtures.VillageGuard(new ClaudeProvider(settings));
            var result = await Fixtures.NotCancelled(agent.DecideAsync("Go to the tower."));

            Assert.That(result.Decision, Is.Not.Null, result.Telemetry.ErrorMessage);
            Assert.That(result.Decision.ActionId, Is.EqualTo("move_to"));
            Assert.That(result.Decision.TargetId, Is.EqualTo("tower"));
            Assert.That(result.Telemetry.OrderLost, Is.False, "action, target, statement, in that order.");
            Debug.Log($"[ClaudeLive] {result.Telemetry.Model}: {result.Telemetry.LatencySeconds:0.00} s, " +
                      $"{result.Telemetry.PromptTokens} in, {result.Telemetry.CompletionTokens} out");
        }
    }
}
