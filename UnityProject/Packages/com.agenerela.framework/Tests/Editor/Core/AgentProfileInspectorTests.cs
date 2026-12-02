using System.Collections.Generic;
using System.Linq;
using Agenerela.Editor;
using Agenerela.Editor.UI;
using Agenerela.Tests.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Agenerela.Tests
{
    // Tests for the Agent Profile Inspector.
    public sealed class AgentProfileInspectorTests
    {
        // Where + Add's test saves its profile; deleted after each test.
        private const string Folder = "Assets/AgentProfileInspectorTests";

        // Profiles and actions made by a test, destroyed after it.
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            EditorUiFixtures.CloseAll();
            foreach (Object made in created)
            {
                if (made != null && !EditorUtility.IsPersistent(made))
                {
                    Object.DestroyImmediate(made);
                }
            }

            created.Clear();
            AssetDatabase.DeleteAsset(Folder);
        }

        [Test]
        public void NoneIsLastAndHasNoRemoveButton()
        {
            using (UiTree tree = EditorUiFixtures.Inspector(Profile(Action("move_to"))))
            {
                VisualElement none = tree.Find<VisualElement>(AgentProfileEditor.NoneRowName);
                ListView list = tree.Find<ListView>(AgentProfileEditor.ActionsName);

                Assert.That(none.parent, Is.SameAs(list.parent), "Beside the list, not one of its rows, so it cannot be dragged.");
                Assert.That(none.parent.IndexOf(none), Is.EqualTo(none.parent.childCount - 1), "Last, after the rows.");
                Assert.That(none.Q<Button>(AgentProfileEditor.RemoveName), Is.Null, "No ✕.");
            }
        }

        [Test]
        public void TheNoneRowEditsTheIdleExample()
        {
            using (UiTree tree = EditorUiFixtures.Inspector(Profile()))
            {
                List<string> paths = tree.Find<VisualElement>(AgentProfileEditor.NoneRowName)
                    .Query<PropertyField>().ToList()
                    .Select(field => field.bindingPath)
                    .ToList();

                Assert.That(paths, Does.Contain(nameof(AgentProfile.IdleExampleStimulus)));
                Assert.That(paths, Does.Contain(nameof(AgentProfile.IdleExampleStatement)));
            }
        }

        [Test]
        public void AMuchLongerDescriptionIsFlagged()
        {
            ActionDefinitionAsset wordy = Action("move_to");
            wordy.Action.Description = "Walk over to the named place, taking the long road round by the old mill.";
            AgentProfile uneven = Profile(Action("wave"), Action("sit"), wordy);

            Assert.That(AgentProfileEditor.MuchLongerThanOthers(uneven), Is.EqualTo(new[] { "move_to" }));
            using (UiTree tree = EditorUiFixtures.Inspector(uneven))
            {
                ProblemBox hint = tree.Find<ProblemBox>(AgentProfileEditor.LengthHintName);
                Assert.That(IsHidden(hint), Is.False);
                Assert.That(hint.Message, Does.StartWith("move_to has a much longer description"));
            }

            AgentProfile even = Profile(Action("wave"), Action("sit"), Action("move_to"));
            Assert.That(AgentProfileEditor.MuchLongerThanOthers(even), Is.Empty);
            using (UiTree tree = EditorUiFixtures.Inspector(even))
            {
                Assert.That(IsHidden(tree.Find<ProblemBox>(AgentProfileEditor.LengthHintName)), Is.True, "Hidden when they are similar.");
            }
        }

        [Test]
        public void AnEmptyRowShowsItsProblemAndTheFixRemovesIt()
        {
            AgentProfile profile = Profile(Action("move_to"), null, Action("wave"));

            using (UiTree tree = EditorUiFixtures.Inspector(profile))
            {
                ProblemBox problem = tree.Find<ProblemBox>(AgentProfileEditor.ProblemName);
                Assert.That(IsHidden(problem), Is.False);
                Assert.That(problem.Message, Does.Contain("Actions[1] is empty"));
                Assert.That(problem.HasFix, Is.True);

                EditorUiFixtures.Click(problem.Find<Button>(ProblemBox.FixName));

                Assert.That(profile.Actions.Select(asset => asset.Action.Id), Is.EqualTo(new[] { "move_to", "wave" }), "Only the empty row goes.");
            }
        }

        [Test]
        public void AddMakesAnActionAsset()
        {
            AssetDatabase.CreateFolder("Assets", "AgentProfileInspectorTests");
            AgentProfile profile = Profile();
            AssetDatabase.CreateAsset(profile, $"{Folder}/Guard.asset");

            using (UiTree tree = EditorUiFixtures.Inspector(profile))
            {
                EditorUiFixtures.Click(tree.Find<Button>(AgentProfileEditor.AddName));
            }

            ActionDefinitionAsset made = AssetDatabase.LoadAssetAtPath<ActionDefinitionAsset>($"{Folder}/NewAction.asset");
            Assert.That(made, Is.Not.Null, "Saved beside the profile.");
            Assert.That(profile.Actions, Is.EqualTo(new[] { made }), "And added to it.");
        }

        [Test]
        public void ARowTitleIsTheActionsId()
        {
            ActionDefinitionAsset noId = Action("");
            noId.name = "NewAction";

            Assert.That(AgentProfileEditor.Header(Action("move_to")), Is.EqualTo("move_to"));
            Assert.That(AgentProfileEditor.Header(noId), Is.EqualTo("NewAction"), "Its file name until it has an id.");
            Assert.That(AgentProfileEditor.Header(null), Is.EqualTo(AgentProfileEditor.EmptyRow));
        }

        // A named profile listing these actions; null makes an empty row.
        private AgentProfile Profile(params ActionDefinitionAsset[] actions)
        {
            AgentProfile profile = ScriptableObject.CreateInstance<AgentProfile>();
            profile.Identity.Name = "Guard";
            profile.Actions.AddRange(actions);
            created.Add(profile);
            return profile;
        }

        // An Action asset with this id and a short description.
        private ActionDefinitionAsset Action(string id)
        {
            ActionDefinitionAsset asset = ScriptableObject.CreateInstance<ActionDefinitionAsset>();
            asset.Action.Id = id;
            asset.Action.Description = "Does a thing.";
            created.Add(asset);
            return asset;
        }

        private static bool IsHidden(VisualElement element)
        {
            return element.ClassListContains(AgentProfileEditor.HiddenClass);
        }
    }
}
