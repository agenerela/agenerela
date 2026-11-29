using System.Linq;
using System.Text.RegularExpressions;
using Agenerela.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Agenerela.Editor
{
    /// <summary>One action's fields, its problems and the example the model sees. Reused by the profile Inspector.</summary>
    internal sealed class ActionView : VisualElement
    {
        internal const string IdProblemName = "idProblem";
        internal const string DescriptionProblemName = "descriptionProblem";
        internal const string LengthName = "descriptionLength";
        internal const string TargetHintName = "targetHint";
        internal const string ChipsName = "preferredTargets";
        internal const string ExampleName = "example";
        internal const string StandInName = "standIn";
        internal const string HiddenClass = "av-hidden";

        // Longer than this, a description is no longer one short clause.
        internal const int LongDescription = 60;

        // Named in the preview when an action needs a target and has no preferred one.
        internal const string StandInTarget = "tower";

        private const string LayoutPath = "Packages/com.agenerela.framework/Editor/Actions/ActionView.uxml";
        private const string SheetPath = "Packages/com.agenerela.framework/Editor/Actions/ActionView.uss";
        private const string TargetsPath = "Action.PreferredExampleTargets";

        private readonly SerializedObject asset;
        private readonly ProblemBox idProblem;
        private readonly ProblemBox descriptionProblem;
        private readonly Label length;
        private readonly Label targetHint;
        private readonly VisualElement chips;
        private readonly TextField newTarget;
        private readonly Label example;
        private readonly Label standIn;

        /// <summary>Shows the action of an <see cref="ActionDefinitionAsset"/>'s serialized object.</summary>
        internal ActionView(SerializedObject asset)
        {
            this.asset = asset;
            AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath).CloneTree(this);
            AgenerelaStyles.Apply(this);
            styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(SheetPath));

            idProblem = new ProblemBox("", ProblemSeverity.Error) { name = IdProblemName };
            this.Q("idProblems").Add(idProblem);
            descriptionProblem = new ProblemBox("Keep it to one short clause: a long description pulls the model toward this action.")
            {
                name = DescriptionProblemName,
            };
            this.Q("descriptionProblems").Add(descriptionProblem);

            length = this.Q<Label>(LengthName);
            targetHint = this.Q<Label>(TargetHintName);
            chips = this.Q(ChipsName);
            newTarget = this.Q<TextField>("newTarget");
            example = this.Q<Label>(ExampleName);
            standIn = this.Q<Label>(StandInName);
            this.Q<Button>("addTarget").clicked += AddTarget;

            this.Bind(asset);
            Refresh();
            this.TrackSerializedObjectValue(asset, _ => Refresh());
        }

        /// <summary>Brings the problems, hints, chips and example up to date with the action.</summary>
        internal void Refresh()
        {
            ActionDefinition action = ((ActionDefinitionAsset)asset.targetObject).Action;

            bool validId = ActionDefinition.ValidateId(action.Id, out string problem);
            Show(idProblem, !validId);
            idProblem.Message = problem + ".";

            string description = action.Description ?? "";
            length.text = $"{description.Length} characters";
            Show(descriptionProblem, IsLong(description));

            Show(targetHint, action.RequiresTarget);

            chips.Clear();
            string[] targets = action.PreferredExampleTargets ?? new string[0];
            for (int i = 0; i < targets.Length; i++)
            {
                int index = i;
                Chip chip = new Chip(targets[i]) { tooltip = "Click to remove" };
                chip.RegisterCallback<ClickEvent>(_ => RemoveTarget(index));
                chips.Add(chip);
            }

            string preferred = targets.FirstOrDefault(target => !string.IsNullOrWhiteSpace(target));
            bool usesStandIn = preferred == null && action.RequiresTarget;
            string line = FewShotBuilder.ExampleFor(action, usesStandIn ? StandInTarget : preferred);
            example.text = line.Length > 0 ? line : "No example yet: write an Example Stimulus.";
            standIn.text = $"No preferred target yet, so '{StandInTarget}' stands in.";
            Show(standIn, usesStandIn && line.Length > 0);
        }

        /// <summary>True when a description is more than one short clause.</summary>
        internal static bool IsLong(string description)
        {
            return description.Length > LongDescription || Regex.IsMatch(description, @"[.!?]\s+\S");
        }

        private void AddTarget()
        {
            string target = newTarget.value.Trim();
            if (target.Length == 0)
            {
                return;
            }

            asset.Update();
            SerializedProperty list = asset.FindProperty(TargetsPath);
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).stringValue = target;
            asset.ApplyModifiedProperties();
            newTarget.value = "";
            Refresh();
        }

        private void RemoveTarget(int index)
        {
            asset.Update();
            asset.FindProperty(TargetsPath).DeleteArrayElementAtIndex(index);
            asset.ApplyModifiedProperties();
            Refresh();
        }

        private static void Show(VisualElement element, bool shown)
        {
            element.EnableInClassList(HiddenClass, !shown);
        }
    }
}
