using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Agenerela.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Agenerela.Editor
{
    /// <summary>Builds one action's fields, problems and example. Used by the action and profile Inspectors.</summary>
    internal static class ActionView
    {
        internal const string IdProblemName = "idProblem";
        internal const string DescriptionProblemName = "descriptionProblem";
        internal const string LengthName = "descriptionLength";
        internal const string TargetKindName = "targetKind";
        internal const string TargetProblemName = "targetProblem";
        internal const string TargetHintName = "targetHint";
        internal const string ChipsName = "preferredTargets";
        internal const string ExampleName = "example";
        internal const string StandInName = "standIn";
        internal const string HiddenClass = "av-hidden";

        // Longer than this, a description is no longer one short clause.
        internal const int LongDescription = 60;

        // Named in the preview when an action needs a target and has no preferred one.
        internal const string StandInTarget = "tower";

        // The Target dropdown's choices, in order: Requires Target on, both off, Takes No Target on.
        internal static readonly string[] TargetKinds = { "Needs one", "Optional", "Never" };

        private const string LayoutPath = "Packages/com.agenerela.framework/Editor/Actions/ActionView.uxml";
        private const string SheetPath = "Packages/com.agenerela.framework/Editor/Actions/ActionView.uss";
        private const string TargetsPath = "Action.PreferredExampleTargets";

        /// <summary>The view for an Action asset's serialized object.</summary>
        internal static VisualElement Create(SerializedObject asset)
        {
            // Load the layout and styles.
            VisualElement view = new VisualElement();
            AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath).CloneTree(view);
            AgenerelaStyles.Apply(view);
            view.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(SheetPath));

            // Hook up the dropdown and buttons.
            DropdownField targetKind = view.Q<DropdownField>(TargetKindName);
            targetKind.choices = new List<string>(TargetKinds);
            targetKind.RegisterValueChangedCallback(_ => SetTargetKind(view, asset, targetKind.index));
            view.Q<Button>("addTarget").clicked += () => AddTypedTarget(view, asset);
            view.Q<Button>("suggestTargets").clicked += () => ShowTargetMenu(view, asset);

            // Fill the fields from the asset, and redraw whenever it changes.
            view.Bind(asset);
            Refresh(view, asset);
            view.TrackSerializedObjectValue(asset, _ => Refresh(view, asset));
            return view;
        }

        /// <summary>The ids of the open scene's Targetables this action can take and does not list yet.</summary>
        internal static List<string> SuggestedTargets(ActionDefinition action)
        {
            string[] listed = action.PreferredExampleTargets ?? new string[0];
            return UnityEngine.Object.FindObjectsByType<Targetable>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)
                .Where(targetable => Targetable.ValidateId(targetable.Id, out _) && action.AcceptsCategory(targetable.Category))
                .Select(targetable => targetable.Id)
                .Where(id => !listed.Contains(id))
                .Distinct()
                .OrderBy(id => id)
                .ToList();
        }

        /// <summary>Why this action's target settings stop an agent being built, or null when they are fine.</summary>
        internal static string TargetProblem(ActionDefinition action)
        {
            if (action.RequiresTarget && action.TakesNoTarget)
            {
                return "Requires Target and Takes No Target are both on, so the agent will fail to build. Pick one in Target.";
            }

            if (action.TakesNoTarget && action.DeclaresTargetCategories)
            {
                return "Never takes a target, but Target Categories are set under More, so the agent will fail to build. Clear them, or pick another Target.";
            }

            return null;
        }

        /// <summary>True when a description is more than one short clause.</summary>
        internal static bool IsLong(string description)
        {
            return description.Length > LongDescription || Regex.IsMatch(description, @"[.!?]\s+\S");
        }

        // Updates the problems, hints, chips and example to match the action.
        private static void Refresh(VisualElement view, SerializedObject asset)
        {
            ActionDefinition action = ((ActionDefinitionAsset)asset.targetObject).Action;
            string description = action.Description ?? "";
            int kind = action.RequiresTarget ? 0 : action.TakesNoTarget ? 2 : 1;

            ShowProblem(view, IdProblemName, ActionDefinition.ValidateId(action.Id, out string why) ? null : why + ".");
            view.Q<Label>(LengthName).text = $"{description.Length} characters";
            Show(view.Q(DescriptionProblemName), IsLong(description));
            view.Q<DropdownField>(TargetKindName).SetValueWithoutNotify(TargetKinds[kind]);
            ShowProblem(view, TargetProblemName, TargetProblem(action));
            Show(view.Q(TargetHintName), action.RequiresTarget);
            ShowChips(view, asset, action);
            ShowExample(view, action);
        }

        // One chip per preferred target; clicking one removes it.
        private static void ShowChips(VisualElement view, SerializedObject asset, ActionDefinition action)
        {
            VisualElement chips = view.Q(ChipsName);
            chips.Clear();
            string[] targets = action.PreferredExampleTargets ?? new string[0];
            for (int i = 0; i < targets.Length; i++)
            {
                int index = i;
                Chip chip = new Chip(targets[i]) { tooltip = "Click to remove" };
                chip.RegisterCallback<ClickEvent>(_ => RemoveTarget(view, asset, index));
                chips.Add(chip);
            }
        }

        // The line the model sees, using the stand-in target when the action needs one and lists none.
        private static void ShowExample(VisualElement view, ActionDefinition action)
        {
            string preferred = action.PreferredExampleTargets?.FirstOrDefault(target => !string.IsNullOrWhiteSpace(target));
            bool usesStandIn = preferred == null && action.RequiresTarget;
            string line = FewShotBuilder.ExampleFor(action, usesStandIn ? StandInTarget : preferred);

            view.Q<Label>(ExampleName).text = line.Length > 0 ? line : "No example yet: write an Example Stimulus.";
            Label standIn = view.Q<Label>(StandInName);
            standIn.text = $"No preferred target yet, so '{StandInTarget}' stands in.";
            Show(standIn, usesStandIn && line.Length > 0);
        }

        // Shows a problem box with this message, or hides it when there is none.
        private static void ShowProblem(VisualElement view, string name, string message)
        {
            ProblemBox box = view.Q<ProblemBox>(name);
            box.Message = message ?? "";
            Show(box, message != null);
        }

        // A menu of suggested targets; picking one adds it.
        private static void ShowTargetMenu(VisualElement view, SerializedObject asset)
        {
            GenericMenu menu = new GenericMenu();
            foreach (string id in SuggestedTargets(((ActionDefinitionAsset)asset.targetObject).Action))
            {
                menu.AddItem(new UnityEngine.GUIContent(id), false, () => AddTarget(view, asset, id));
            }

            if (menu.GetItemCount() == 0)
            {
                menu.AddDisabledItem(new UnityEngine.GUIContent("No more Targetables in the open scene for this action"));
            }

            menu.ShowAsContext();
        }

        // Writes a Target dropdown choice to the action's two fields.
        private static void SetTargetKind(VisualElement view, SerializedObject asset, int kind)
        {
            asset.Update();
            asset.FindProperty("Action.RequiresTarget").boolValue = kind == 0;
            asset.FindProperty("Action.TakesNoTarget").boolValue = kind == 2;
            asset.ApplyModifiedProperties();
            Refresh(view, asset);
        }

        // Adds the id typed beside Add, then clears the box.
        private static void AddTypedTarget(VisualElement view, SerializedObject asset)
        {
            TextField newTarget = view.Q<TextField>("newTarget");
            AddTarget(view, asset, newTarget.value.Trim());
            newTarget.value = "";
        }

        private static void AddTarget(VisualElement view, SerializedObject asset, string target)
        {
            if (target.Length == 0)
            {
                return;
            }

            asset.Update();
            SerializedProperty list = asset.FindProperty(TargetsPath);
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).stringValue = target;
            asset.ApplyModifiedProperties();
            Refresh(view, asset);
        }

        private static void RemoveTarget(VisualElement view, SerializedObject asset, int index)
        {
            asset.Update();
            asset.FindProperty(TargetsPath).DeleteArrayElementAtIndex(index);
            asset.ApplyModifiedProperties();
            Refresh(view, asset);
        }

        private static void Show(VisualElement element, bool shown)
        {
            element.EnableInClassList(HiddenClass, !shown);
        }
    }
}
