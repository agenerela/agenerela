using System.Collections.Generic;
using Agenerela.Editor;
using Agenerela.Editor.UI;
using Agenerela.Tests.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Agenerela.Tests
{
    // Tests for the action Inspector, ActionView and FewShotBuilder.ExampleFor.
    public sealed class ActionInspectorTests
    {
        // Action assets made by a test, destroyed after it.
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            EditorUiFixtures.CloseAll();
            foreach (Object made in created)
            {
                Object.DestroyImmediate(made);
            }

            created.Clear();
        }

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

        [Test]
        public void ABadIdShowsItsProblem()
        {
            using (UiTree tree = EditorUiFixtures.Inspector(Asset("Move_To")))
            {
                Assert.That(IsHidden(tree.Find<ProblemBox>(ActionView.IdProblemName)), Is.False);
            }

            using (UiTree tree = EditorUiFixtures.Inspector(Asset("move_to")))
            {
                Assert.That(IsHidden(tree.Find<ProblemBox>(ActionView.IdProblemName)), Is.True, "A good id shows none.");
            }
        }

        [Test]
        public void ThePreviewLineIsFewShotBuildersLine()
        {
            ActionDefinitionAsset asset = Asset("move_to");
            asset.Action = MoveTo();
            asset.Action.PreferredExampleTargets = new[] { "bridge" };

            using (UiTree tree = EditorUiFixtures.Inspector(asset))
            {
                string shown = tree.Find<Label>(ActionView.ExampleName).text;

                Assert.That(shown, Is.EqualTo(FewShotBuilder.ExampleFor(asset.Action, "bridge")));
                Assert.That(shown, Does.Contain("bridge"));
            }
        }

        [Test]
        public void TheTargetHintFollowsRequiresTarget()
        {
            ActionDefinitionAsset needsOne = Asset("move_to");
            needsOne.Action.RequiresTarget = true;

            using (UiTree tree = EditorUiFixtures.Inspector(needsOne))
            {
                Assert.That(IsHidden(tree.Find<Label>(ActionView.TargetHintName)), Is.False, "Shown when it needs a target.");
            }

            using (UiTree tree = EditorUiFixtures.Inspector(Asset("speak_only")))
            {
                Assert.That(IsHidden(tree.Find<Label>(ActionView.TargetHintName)), Is.True, "Hidden when it does not.");
            }
        }

        [Test]
        public void TheCodeNoteAppearsForASharedId()
        {
            // Test classes in this assembly have [AgentAction("move_to")] methods.
            using (UiTree tree = EditorUiFixtures.Inspector(Asset("move_to")))
            {
                HelpBox note = tree.Root.Q<HelpBox>(ActionDefinitionAssetEditor.CodeNoteName);

                Assert.That(note, Is.Not.Null);
                Assert.That(note.text, Does.Contain("[AgentAction(\"move_to\")]"));
            }

            using (UiTree tree = EditorUiFixtures.Inspector(Asset("inspector_test_unused")))
            {
                Assert.That(tree.Root.Q<HelpBox>(ActionDefinitionAssetEditor.CodeNoteName), Is.Null, "No note when no method shares the id.");
            }
        }

        [Test]
        public void ActionViewWorksOnItsOwn()
        {
            ActionDefinitionAsset asset = Asset("move_to");
            asset.Action = MoveTo();

            using (UiTree tree = EditorUiFixtures.Host(ActionView.Create(new SerializedObject(asset))))
            {
                Assert.That(tree.Find<Label>(ActionView.ExampleName).text, Is.EqualTo(FewShotBuilder.ExampleFor(asset.Action, "tower")));
            }
        }

        [Test]
        public void TargetSettingsThatFailTheBuildAreAProblem()
        {
            ActionDefinition both = MoveTo();
            both.TakesNoTarget = true;
            ActionDefinition neverWithCategories = new ActionDefinition { Id = "wait", TakesNoTarget = true, TargetCategories = new[] { "landmark" } };

            Assert.That(ActionView.TargetProblem(both), Is.Not.Null);
            Assert.That(ActionView.TargetProblem(neverWithCategories), Is.Not.Null);
            Assert.That(ActionView.TargetProblem(MoveTo()), Is.Null);
        }

        [Test]
        public void WithNoPreferredTargetTheViewWarnsThatTheModelSeesNoExample()
        {
            ActionDefinitionAsset asset = Asset("move_to");
            asset.Action = MoveTo();
            asset.Action.PreferredExampleTargets = new string[0];

            // What the warning claims: the block leaves the action's example out, even with a target offered.
            TargetRegistry targets = new TargetRegistry();
            targets.Register("tower", new object());
            Assert.That(FewShotBuilder.Build(new List<ActionDefinition> { asset.Action }, targets, new PromptOptions()), Does.Not.Contain("move_to"));

            using (UiTree tree = EditorUiFixtures.Inspector(asset))
            {
                ProblemBox warning = tree.Find<ProblemBox>(ActionView.StandInName);
                Assert.That(IsHidden(warning), Is.False, "Shown with no preferred target.");
                Assert.That(warning.Message, Does.Contain("sees no example"));
            }

            asset.Action.PreferredExampleTargets = new[] { "tower" };
            using (UiTree tree = EditorUiFixtures.Inspector(asset))
            {
                Assert.That(IsHidden(tree.Find<ProblemBox>(ActionView.StandInName)), Is.True, "Hidden once one is listed.");
            }
        }

        [Test]
        public void ATypedTargetIsAddedOnlyWhenATargetableCouldHaveIt()
        {
            ActionDefinitionAsset asset = Asset("move_to");
            asset.Action = MoveTo();

            using (UiTree tree = EditorUiFixtures.Inspector(asset))
            {
                TextField box = tree.Find<TextField>(ActionView.NewTargetName);
                Button add = tree.Find<Button>(ActionView.AddTargetName);
                ProblemBox problem = tree.Find<ProblemBox>(ActionView.NewTargetProblemName);

                box.value = "The Old Tower";
                EditorUiFixtures.Click(add);
                Assert.That(asset.Action.PreferredExampleTargets, Is.EqualTo(new[] { "tower" }), "An invalid id is not added.");
                Assert.That(IsHidden(problem), Is.False);
                Assert.That(box.value, Is.EqualTo("The Old Tower"), "It stays in the box to be fixed.");

                box.value = "well";
                Assert.That(IsHidden(problem), Is.True, "Typing clears the problem.");
                EditorUiFixtures.Click(add);
                Assert.That(asset.Action.PreferredExampleTargets, Is.EqualTo(new[] { "tower", "well" }));

                box.value = "well";
                EditorUiFixtures.Click(add);
                Assert.That(asset.Action.PreferredExampleTargets, Is.EqualTo(new[] { "tower", "well" }), "A repeat is not added.");
                Assert.That(problem.Message, Does.Contain("already listed"));
            }
        }

        [Test]
        public void APlaceholderInAnActionThatNeedsNoTargetIsFlagged()
        {
            ActionDefinitionAsset optional = Asset("move_to");
            optional.Action = MoveTo();
            optional.Action.RequiresTarget = false;

            using (UiTree tree = EditorUiFixtures.Inspector(optional))
            {
                Assert.That(IsHidden(tree.Find<ProblemBox>(ActionView.PlaceholderNoteName)), Is.False, "{0} is sent as written.");
            }

            ActionDefinitionAsset needsOne = Asset("move_to");
            needsOne.Action = MoveTo();
            using (UiTree tree = EditorUiFixtures.Inspector(needsOne))
            {
                Assert.That(IsHidden(tree.Find<ProblemBox>(ActionView.PlaceholderNoteName)), Is.True, "{0} is filled.");
            }
        }

        [Test]
        public void TheCodeNoteNamesThreeMethodsAndCountsTheRest()
        {
            Assert.That(ActionDefinitionAssetEditor.CodeNote("move_to", new[] { "Guard.MoveTo" }),
                        Does.StartWith("Guard.MoveTo also has [AgentAction(\"move_to\")]").And.EndWith("the method still runs the action."));
            Assert.That(ActionDefinitionAssetEditor.CodeNote("move_to", new[] { "A.M", "B.M", "C.M", "D.M", "E.M" }),
                        Does.StartWith("A.M, B.M, C.M and 2 more also have").And.EndWith("the methods still run the action."));
        }

        [Test]
        public void TheSuggestedTargetsMarkTheInactiveOnes()
        {
            GameObject well = new GameObject("well");
            GameObject gate = new GameObject("gate");
            created.Add(well);
            created.Add(gate);
            well.AddComponent<Targetable>().Id = "well";
            gate.AddComponent<Targetable>().Id = "gate";
            gate.SetActive(false);

            var suggestions = ActionView.SuggestedTargets(new ActionDefinition { Id = "move_to", RequiresTarget = true });

            Assert.That(suggestions, Does.Contain(("gate", true)));
            Assert.That(suggestions, Does.Contain(("well", false)));
        }

        // An Action asset with this id and a short description.
        private ActionDefinitionAsset Asset(string id)
        {
            ActionDefinitionAsset asset = ScriptableObject.CreateInstance<ActionDefinitionAsset>();
            asset.Action.Id = id;
            asset.Action.Description = "Does a thing.";
            created.Add(asset);
            return asset;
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

        private static bool IsHidden(VisualElement element)
        {
            return element.ClassListContains(ActionView.HiddenClass);
        }
    }
}
