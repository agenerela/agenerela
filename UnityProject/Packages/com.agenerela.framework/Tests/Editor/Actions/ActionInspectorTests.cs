using System.Collections.Generic;
using NUnit.Framework;

namespace Agenerela.Tests
{
    // Tests for the action Inspector and FewShotBuilder.ExampleFor.
    public sealed class ActionInspectorTests
    {
        [Test]
        public void ExampleForGivesTheLinesTheExampleBlockHolds()
        {
            ActionDefinition moveTo = MoveTo();
            TargetRegistry targets = new TargetRegistry();
            targets.Register("tower", new object());

            string block = FewShotBuilder.Build(new List<ActionDefinition> { moveTo }, targets, new PromptOptions());
            string lines = FewShotBuilder.ExampleFor(moveTo, "tower");

            Assert.That(lines, Is.EqualTo(
                "Player: \"Proceed to the tower.\" -> action: move_to, target: tower\n" +
                "Player: \"The tower looks old.\" -> action: none, target: no_target"));
            Assert.That(block, Does.Contain(lines), "Build writes the same lines.");
        }

        [Test]
        public void AnActionThatNeedsATargetHasNoExampleWithoutOne()
        {
            Assert.That(FewShotBuilder.ExampleFor(MoveTo(), null), Is.Empty);
        }

        // move_to with an example and a counter-example.
        private static ActionDefinition MoveTo()
        {
            return new ActionDefinition
            {
                Id = "move_to",
                Description = "Walk to a named place.",
                RequiresTarget = true,
                ExampleStimulus = "Proceed to the {0}.",
                PreferredExampleTargets = new[] { "tower" },
                CounterExampleStimulus = "The {0} looks old.",
            };
        }
    }
}
