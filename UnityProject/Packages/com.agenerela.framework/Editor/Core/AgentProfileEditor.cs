using System.Collections.Generic;
using System.Linq;
using Agenerela.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Agenerela.Editor
{
    /// <summary>The Inspector for an Agent Profile: its identity, its actions, and the locked none row.</summary>
    [CustomEditor(typeof(AgentProfile))]
    internal sealed class AgentProfileEditor : UnityEditor.Editor
    {
        internal const string ActionsName = "actions";
        internal const string AddName = "addAction";
        internal const string NoneRowName = "noneRow";
        internal const string DropName = "drop";
        internal const string FoldName = "fold";
        internal const string RemoveName = "remove";
        internal const string EmptyRow = "Empty row";
        internal const string LengthHintName = "lengthHint";
        internal const string ProblemName = "profileProblem";
        internal const string HiddenClass = "pf-hidden";

        // A description this many times the others' average is flagged. A guess, not a measurement.
        internal const float MuchLonger = 1.5f;

        private const string LayoutPath = "Packages/com.agenerela.framework/Editor/Core/AgentProfileEditor.uxml";
        private const string SheetPath = "Packages/com.agenerela.framework/Editor/Core/AgentProfileEditor.uss";
        private const string ActionsPath = "Actions";

        private VisualElement root;

        // Unity calls this when a profile is selected, then binds the fields to it.
        public override VisualElement CreateInspectorGUI()
        {
            // Load the layout and styles.
            root = new VisualElement();
            AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath).CloneTree(root);
            AgenerelaStyles.Apply(root);
            root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(SheetPath));

            // One row per action asset; Unity reuses rows, so FillRow redraws one for its index.
            ListView actions = root.Q<ListView>(ActionsName);
            actions.makeItem = MakeRow;
            actions.bindItem = FillRow;

            // Hook up + Add and the drop area.
            root.Q<Button>(AddName).clicked += AddNewAction;
            VisualElement drop = root.Q(DropName);
            DashedOutline.Attach(drop);
            drop.RegisterCallback<DragUpdatedEvent>(_ => DragAndDrop.visualMode = Dragged().Length > 0 ? DragAndDropVisualMode.Copy : DragAndDropVisualMode.Rejected);
            drop.RegisterCallback<DragPerformEvent>(_ =>
            {
                DragAndDrop.AcceptDrag();
                Append(Dragged());
            });

            root.Q<Label>("noneDescription").text = $"{DecisionSchema.NoneDescription}. Added by the framework to every agent, always last.";

            // Show the hint and problem now, and again whenever the profile changes.
            Refresh();
            root.TrackSerializedObjectValue(serializedObject, _ => Refresh());
            return root;
        }

        /// <summary>The rows whose description is much longer than the others' average, by title.</summary>
        internal static List<string> MuchLongerThanOthers(AgentProfile profile)
        {
            List<ActionDefinitionAsset> assets = profile.Actions.Where(asset => asset != null).ToList();
            if (assets.Count < 2)
            {
                return new List<string>();
            }

            return assets
                .Where(asset => Length(asset) > MuchLonger * assets.Where(other => other != asset).Average(Length))
                .Select(Header)
                .ToList();
        }

        /// <summary>A row's title: the action's id, its file name while it has no id, or that the row is empty.</summary>
        internal static string Header(ActionDefinitionAsset asset)
        {
            if (asset == null)
            {
                return EmptyRow;
            }

            return string.IsNullOrEmpty(asset.Action.Id) ? asset.name : asset.Action.Id;
        }

        // A foldout that builds the action's view the first time it opens, and a remove button.
        private VisualElement MakeRow()
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("pf-action");

            Foldout fold = new Foldout { name = FoldName, value = false };
            fold.AddToClassList("pf-grow");
            fold.RegisterValueChangedCallback(changed =>
            {
                // The view's own fields send changes up too; only this foldout opening counts.
                if (changed.target == fold && changed.newValue && fold.contentContainer.childCount == 0 && fold.userData is ActionDefinitionAsset asset)
                {
                    SerializedObject action = new SerializedObject(asset);
                    VisualElement view = ActionView.Create(action);
                    view.TrackSerializedObjectValue(action, _ =>
                    {
                        fold.text = Header(asset);
                        Refresh();
                    });
                    fold.Add(view);
                }
            });

            Button remove = new Button { name = RemoveName, text = "✕", tooltip = "Remove from this profile. The asset itself is kept." };
            remove.clicked += () => RemoveAt((int)row.userData);

            row.Add(fold);
            row.Add(remove);
            return row;
        }

        // Updates the length hint and the profile's problem to match the profile.
        private void Refresh()
        {
            AgentProfile profile = (AgentProfile)target;

            List<string> longer = MuchLongerThanOthers(profile);
            ProblemBox hint = root.Q<ProblemBox>(LengthHintName);
            string who = longer.Count == 1 ? $"{longer[0]} has a much longer description" : $"{string.Join(" and ", longer)} have much longer descriptions";
            hint.Message = $"{who} than the other actions. The model may pick {(longer.Count == 1 ? "it" : "them")} more often, so try to keep descriptions about the same length.";
            Show(hint, longer.Count > 0);

            ProblemBox problem = root.Q<ProblemBox>(ProblemName);
            Show(problem, !profile.Validate(out string why));
            problem.Message = why ?? "";
            if (profile.Actions.Any(asset => asset == null))
            {
                problem.SetFix("Remove empty rows", RemoveEmptyRows);
            }
            else
            {
                problem.ClearFix();
            }
        }

        private void FillRow(VisualElement row, int index)
        {
            ActionDefinitionAsset asset = serializedObject.FindProperty(ActionsPath).GetArrayElementAtIndex(index).objectReferenceValue as ActionDefinitionAsset;
            row.userData = index;

            Foldout fold = row.Q<Foldout>(FoldName);
            fold.userData = asset;
            fold.text = Header(asset);
            fold.SetValueWithoutNotify(false);
            fold.contentContainer.Clear();
        }

        // The Action assets being dragged from the Project window.
        private static ActionDefinitionAsset[] Dragged()
        {
            return DragAndDrop.objectReferences.OfType<ActionDefinitionAsset>().ToArray();
        }

        // Makes an Action asset in the profile's folder and adds it. Undo takes it off the list; the file stays.
        private void AddNewAction()
        {
            string folder = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(target)).Replace('\\', '/');
            ActionDefinitionAsset asset = CreateInstance<ActionDefinitionAsset>();
            AssetDatabase.CreateAsset(asset, AssetDatabase.GenerateUniqueAssetPath($"{folder}/NewAction.asset"));
            Append(asset);
        }

        private void Append(params ActionDefinitionAsset[] assets)
        {
            serializedObject.Update();
            SerializedProperty actions = serializedObject.FindProperty(ActionsPath);
            foreach (ActionDefinitionAsset asset in assets)
            {
                actions.arraySize++;
                actions.GetArrayElementAtIndex(actions.arraySize - 1).objectReferenceValue = asset;
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void RemoveAt(int index)
        {
            serializedObject.Update();
            SerializedProperty actions = serializedObject.FindProperty(ActionsPath);
            int size = actions.arraySize;
            actions.DeleteArrayElementAtIndex(index);

            // A filled slot may only be emptied by the first delete.
            if (actions.arraySize == size)
            {
                actions.DeleteArrayElementAtIndex(index);
            }

            serializedObject.ApplyModifiedProperties();
        }

        // Removes every empty row in one step, so one Undo brings them all back.
        private void RemoveEmptyRows()
        {
            serializedObject.Update();
            SerializedProperty actions = serializedObject.FindProperty(ActionsPath);
            for (int i = actions.arraySize - 1; i >= 0; i--)
            {
                if (actions.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    actions.DeleteArrayElementAtIndex(i);
                }
            }

            serializedObject.ApplyModifiedProperties();
        }

        private static int Length(ActionDefinitionAsset asset)
        {
            return (asset.Action.Description ?? "").Length;
        }

        private static void Show(VisualElement element, bool shown)
        {
            element.EnableInClassList(HiddenClass, !shown);
        }
    }
}
