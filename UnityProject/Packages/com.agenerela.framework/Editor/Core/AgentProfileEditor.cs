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

        private const string LayoutPath = "Packages/com.agenerela.framework/Editor/Core/AgentProfileEditor.uxml";
        private const string SheetPath = "Packages/com.agenerela.framework/Editor/Core/AgentProfileEditor.uss";
        private const string ActionsPath = "Actions";

        // Unity calls this when a profile is selected, then binds the fields to it.
        public override VisualElement CreateInspectorGUI()
        {
            // Load the layout and styles.
            VisualElement root = new VisualElement();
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
            return root;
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
                    view.TrackSerializedObjectValue(action, _ => fold.text = Header(asset));
                    fold.Add(view);
                }
            });

            Button remove = new Button { name = RemoveName, text = "✕", tooltip = "Remove from this profile. The asset itself is kept." };
            remove.clicked += () => RemoveAt((int)row.userData);

            row.Add(fold);
            row.Add(remove);
            return row;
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
    }
}
