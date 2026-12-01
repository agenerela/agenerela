using System.Collections.Generic;
using System.Linq;
using Agenerela.Editor;
using Agenerela.Editor.UI;
using Agenerela.Tests.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Agenerela.Tests
{
    // Tests for TargetableEditor, the Targetable Inspector. Each builds the real Inspector in a window.
    public sealed class TargetableInspectorTests
    {
        // Far from anything a scene open in the editor might hold. Ids start with inspector_test_ so they
        // never match one in that scene.
        private static readonly Vector3 Here = new Vector3(20000f, 0f, -20000f);

        // GameObjects made by a test, destroyed after it.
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
        public void AnEmptyIdShowsTheProblemAndTheButtonSetsTheSuggestedIdOnlyWhenPressed()
        {
            Targetable dummy = Target("Training Dummy (1)", "", Here);

            using (UiTree tree = EditorUiFixtures.Inspector(dummy))
            {
                ProblemBox problem = tree.Find<ProblemBox>(TargetableEditor.IdProblemName);
                Assert.That(problem.ClassListContains(TargetableEditor.HiddenClass), Is.False, "The problem is shown.");

                Button fix = problem.Find<Button>(ProblemBox.FixName);
                Assert.That(fix.text, Is.EqualTo("Use training_dummy"));
                Assert.That(dummy.Id, Is.Empty, "Nothing is set until the button is pressed.");

                EditorUiFixtures.Click(fix);

                Assert.That(dummy.Id, Is.EqualTo("training_dummy"));
                Assert.That(problem.ClassListContains(TargetableEditor.HiddenClass), Is.True, "The problem goes once the id is set.");
            }
        }

        [Test]
        public void ARepeatedIdIsFlagged()
        {
            Target("Bridge", "inspector_test_bridge", Here);
            Targetable copy = Target("Bridge (1)", "inspector_test_bridge", Here + Vector3.right);

            using (UiTree tree = EditorUiFixtures.Inspector(copy))
            {
                ProblemBox repeat = tree.Find<ProblemBox>(TargetableEditor.RepeatProblemName);

                Assert.That(repeat.ClassListContains(TargetableEditor.HiddenClass), Is.False, "The repeat is shown.");
                Assert.That(repeat.Message, Does.Contain("Bridge in this scene also has the id 'inspector_test_bridge'"));
            }
        }

        [Test]
        public void SeenByListsAnAgentInRangeAndNotOneOutOfRange()
        {
            Targetable tower = Target("Tower", "inspector_test_tower", Here);
            Guard("Near guard", Here + new Vector3(5f, 0f, 0f));
            Guard("Far guard", Here + new Vector3(50f, 0f, 0f));

            using (UiTree tree = EditorUiFixtures.Inspector(tower))
            {
                VisualElement seenBy = tree.Find<VisualElement>(TargetableEditor.SeenByName);
                List<string> agents = seenBy.Query<Label>("agent").ToList().Select(label => label.text).ToList();

                Assert.That(agents, Is.EqualTo(new[] { "Near guard" }), "The default radius is 18: 5 away is in range, 50 is not.");
            }
        }

        [Test]
        public void ABadIdNamesTheAgentsItBreaks()
        {
            Targetable dummy = Target("Training Dummy", "", Here);
            Guard("Near guard", Here + new Vector3(5f, 0f, 0f));

            using (UiTree tree = EditorUiFixtures.Inspector(dummy))
            {
                ProblemBox problem = tree.Find<ProblemBox>(TargetableEditor.IdProblemName);

                Assert.That(problem.Message, Does.Contain("Near guard cannot decide while it is in range."));
            }
        }

        [Test]
        public void AnObjectPastAnAgentsCapIsMarked()
        {
            Target("Crate", "inspector_test_crate", Here + new Vector3(1f, 0f, 0f));
            Targetable tower = Target("Tower", "inspector_test_tower", Here + new Vector3(2f, 0f, 0f));
            Guard("Near guard", Here).Targets.Cap = 1;

            using (UiTree tree = EditorUiFixtures.Inspector(tower))
            {
                Label range = tree.Find<Label>("range");

                Assert.That(range.text, Does.Contain("beyond its cap of 1"), "The crate is nearer, so a cap of 1 drops the tower.");
            }
        }

        // A GameObject with a Targetable.
        private Targetable Target(string objectName, string id, Vector3 position)
        {
            GameObject made = new GameObject(objectName);
            created.Add(made);
            made.transform.position = position;

            // Targetable warns about its empty id as it is added, before the id is set.
            Debug.unityLogger.logEnabled = false;
            try
            {
                Targetable targetable = made.AddComponent<Targetable>();
                targetable.Id = id;
                return targetable;
            }
            finally
            {
                Debug.unityLogger.logEnabled = true;
            }
        }

        // A GameObject with an Agent Behaviour and its default Targets settings.
        private AgentBehaviour Guard(string objectName, Vector3 position)
        {
            GameObject made = new GameObject(objectName);
            created.Add(made);
            made.transform.position = position;
            return made.AddComponent<AgentBehaviour>();
        }
    }
}
