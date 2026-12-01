using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Agenerela.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Agenerela.Editor
{
    /// <summary>The Inspector for an Action asset: its <see cref="ActionView"/>, the profiles that list it, and any method with the same id.</summary>
    [CustomEditor(typeof(ActionDefinitionAsset))]
    internal sealed class ActionDefinitionAssetEditor : UnityEditor.Editor
    {
        internal const string UsedByName = "usedBy";
        internal const string CodeNoteName = "codeNote";

        private VisualElement root;
        private HelpBox codeNote;

        // Unity calls this when an Action asset is selected, and shows what it returns.
        public override VisualElement CreateInspectorGUI()
        {
            ActionDefinitionAsset asset = (ActionDefinitionAsset)target;
            root = new VisualElement();
            AgenerelaStyles.Apply(root);
            root.Add(ActionView.Create(serializedObject));

            codeNote = new HelpBox("", HelpBoxMessageType.Info) { name = CodeNoteName };

            root.Add(new SectionTitle("Used by"));
            VisualElement usedBy = new VisualElement { name = UsedByName };
            List<AgentProfile> profiles = UsedBy(asset);
            if (profiles.Count == 0)
            {
                Label none = new Label("No Agent Profile lists this action yet.");
                none.AddToClassList("ag-muted");
                usedBy.Add(none);
            }

            foreach (AgentProfile profile in profiles)
            {
                Label row = new Label(profile.name) { tooltip = "Click to show it in the Project window" };
                row.RegisterCallback<ClickEvent>(_ => EditorGUIUtility.PingObject(profile));
                usedBy.Add(row);
            }

            root.Add(usedBy);

            RefreshCodeNote();
            root.TrackSerializedObjectValue(serializedObject, _ => RefreshCodeNote());
            return root;
        }

        /// <summary>The Agent Profiles in the project that list this asset.</summary>
        internal static List<AgentProfile> UsedBy(ActionDefinitionAsset asset)
        {
            return AssetDatabase.FindAssets("t:AgentProfile")
                .Select(guid => AssetDatabase.LoadAssetAtPath<AgentProfile>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(profile => profile != null && profile.Actions.Contains(asset))
                .OrderBy(profile => profile.name)
                .ToList();
        }

        /// <summary>The [AgentAction] methods in the project with this id.</summary>
        internal static List<MethodInfo> MethodsWithId(string id)
        {
            return TypeCache.GetMethodsWithAttribute<AgentActionAttribute>()
                .Where(method => method.GetCustomAttribute<AgentActionAttribute>().Id == id)
                .ToList();
        }

        /// <summary>The code note for these methods: up to three named, the rest counted.</summary>
        internal static string CodeNote(string id, IReadOnlyList<string> methods)
        {
            const int named = 3;
            string who = methods.Count <= named
                ? string.Join(", ", methods)
                : $"{string.Join(", ", methods.Take(named))} and {methods.Count - named} more";
            string verb = methods.Count == 1 ? "has" : "have";
            string runs = methods.Count == 1 ? "the method still runs the action" : "the methods still run the action";
            return $"{who} also {verb} [AgentAction(\"{id}\")]. The words come from this asset, so edit them here; {runs}.";
        }

        // Shows the note only while a method shares the action's id.
        private void RefreshCodeNote()
        {
            string id = ((ActionDefinitionAsset)target).Action.Id;
            List<MethodInfo> methods = string.IsNullOrEmpty(id) ? new List<MethodInfo>() : MethodsWithId(id);
            if (methods.Count == 0)
            {
                codeNote.RemoveFromHierarchy();
                return;
            }

            codeNote.text = CodeNote(id, methods.Select(method => $"{method.DeclaringType.Name}.{method.Name}").ToList());
            if (codeNote.parent == null)
            {
                root.Insert(1, codeNote);
            }
        }
    }
}
