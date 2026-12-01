using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Agenerela.Editor.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Agenerela.Editor
{
    /// <summary>
    /// The Inspector for a <see cref="Targetable"/>: checks its id and suggests one when it is empty,
    /// flags an id another Targetable in the scene also has, shows the line an agent reads about it,
    /// and lists the agents that can see it. Also labels the selected object with its id in the Scene view.
    /// </summary>
    [CustomEditor(typeof(Targetable))]
    internal sealed class TargetableEditor : UnityEditor.Editor
    { 
        /// <summary>One agent whose target search finds the object, how far away it is, and whether its cap drops it.</summary>
        internal sealed class Seen
        {
            public AgentBehaviour Agent;
            public float Distance;
            public bool BeyondCap;
        }

        internal const string IdProblemName = "idProblem";
        internal const string RepeatProblemName = "repeatProblem";
        internal const string ReadsName = "reads";
        internal const string SeenByName = "seenBy";
        internal const string HiddenClass = "tg-hidden";

        private const string LayoutPath = "Packages/com.agenerela.framework/Editor/Unity/TargetableEditor.uxml";
        private const string SheetPath = "Packages/com.agenerela.framework/Editor/Unity/TargetableEditor.uss";

        // How often the Inspector checks the scene again, in milliseconds: agents and objects move
        // without telling it. Each check searches the scene once per agent; fine at demo size.
        private const long RefreshEvery = 500;

        private ProblemBox idProblem;
        private ProblemBox repeatProblem;
        private Label reads;
        private Label seenByTitle;
        private VisualElement seenBy;

        // What the Seen by rows were last built from, so they are rebuilt only when it changes.
        private string shownSeenBy;

        public override VisualElement CreateInspectorGUI()
        {
            VisualElement root = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath).Instantiate();
            AgenerelaStyles.Apply(root);
            root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(SheetPath));

            idProblem = new ProblemBox("", ProblemSeverity.Error) { name = IdProblemName };
            repeatProblem = new ProblemBox("", ProblemSeverity.Warning) { name = RepeatProblemName };
            VisualElement problems = root.Q("problems");
            problems.Add(idProblem);
            problems.Add(repeatProblem);

            reads = root.Q<Label>(ReadsName);
            seenByTitle = root.Q<Label>("seenByTitle");
            seenBy = root.Q(SeenByName);
            root.Q<Button>("pickCategory").clicked += PickCategory;

            Refresh();
            root.TrackSerializedObjectValue(serializedObject, _ => Refresh());
            root.schedule.Execute(Refresh).Every(RefreshEvery);
            return root;
        }

        /// <summary>Brings the problems, the line an agent reads and Seen by up to date with the object and the scene.</summary>
        internal void Refresh()
        {
            Targetable targetable = (Targetable)target;
            if (targetable == null)
            {
                return;
            }

            // A prefab asset or Prefab Mode has no scene of its own to check against.
            bool inScene = !EditorUtility.IsPersistent(targetable) && PrefabStageUtility.GetPrefabStage(targetable.gameObject) == null;
            List<Seen> seen = inScene ? SeenBy(targetable) : new List<Seen>();

            bool validId = Targetable.ValidateId(targetable.Id, out string problem);
            Show(idProblem, !validId);
            idProblem.Message = $"{problem}, so no agent can name this object.{CannotDecide(seen)}";
            string suggested = string.IsNullOrEmpty(targetable.Id) ? SuggestedId(targetable.name) : null;
            if (suggested != null)
            {
                idProblem.SetFix($"Use {suggested}", () => SetString(nameof(Targetable.Id), suggested));
            }
            else
            {
                idProblem.ClearFix();
            }

            List<Targetable> repeats = validId && inScene ? Repeats(targetable) : new List<Targetable>();
            Show(repeatProblem, repeats.Count > 0);
            repeatProblem.Message = $"{string.Join(", ", repeats.Select(other => other.name))} in this scene also " +
                                    $"{(repeats.Count == 1 ? "has" : "have")} the id '{targetable.Id}'. An agent near both cannot decide.";

            if (!targetable.IsCurrentlyTargetable)
            {
                reads.text = "Hidden from agents: they can neither pick it nor read its description.";
            }
            else if (string.IsNullOrWhiteSpace(targetable.Description))
            {
                reads.text = "No description: agents nearby notice nothing about it.";
            }
            else
            {
                reads.text = $"An agent nearby reads: “{targetable.Description}”";
            }

            ShowSeenBy(seen, inScene);
        }

        /// <summary>
        /// An id made from a GameObject's name: "Training Dummy (1)" becomes <c>training_dummy</c>.
        /// Null when the name makes no valid id.
        /// </summary>
        internal static string SuggestedId(string objectName)
        {
            // The " (1)" is Unity's mark for a copy, not part of the name.
            string withoutCopy = Regex.Replace(objectName ?? "", @"\s*\(\d+\)$", "");
            string id = Regex.Replace(withoutCopy.ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_');
            return Targetable.ValidateId(id, out _) ? id : null;
        }

        /// <summary>The other Targetables in the open scenes with the same id, by name.</summary>
        internal static List<Targetable> Repeats(Targetable targetable)
        {
            return UnityEngine.Object.FindObjectsByType<Targetable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(other => other != targetable && other.Id == targetable.Id)
                .OrderBy(other => other.name, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// The agents whose Find Targets Nearby search finds <paramref name="targetable"/> now, nearest
        /// first, using the agents' own query. Agents' own target sources in code are not checked.
        /// </summary>
        internal static List<Seen> SeenBy(Targetable targetable)
        {
            List<Seen> seen = new List<Seen>();
            foreach (AgentBehaviour agent in UnityEngine.Object.FindObjectsByType<AgentBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                ProximityTargetSource source = agent.Targets;
                if (!agent.enabled || !agent.FindTargetsNearby || source == null || source.Radius < 0f)
                {
                    continue;
                }

                // An agent's Target Categories filter what every source finds, whatever the source's own.
                string[] agentCategories = NotBlank(agent.TargetCategories);
                if (agentCategories.Length > 0 && !agentCategories.Contains(targetable.Category))
                {
                    continue;
                }

                // Nearest first, so the object's place in the list says whether the cap drops it.
                Transform origin = source.Origin != null ? source.Origin : agent.transform;
                List<TargetableQuery.Found> found = TargetableQuery.Nearest(origin, source.Radius, source.Layers, Categories(agent), source.RequireLineOfSight);
                int place = found.FindIndex(f => f.Targetable == targetable);
                if (place >= 0)
                {
                    seen.Add(new Seen { Agent = agent, Distance = Mathf.Sqrt(found[place].SqrDistance), BeyondCap = place >= source.Cap });
                }
            }

            return seen.OrderBy(s => s.Distance).ToList();
        }

        /// <summary>The categories the Targetables in the open scenes use, with how many use each.</summary>
        internal static SortedDictionary<string, int> CategoriesInScene()
        {
            SortedDictionary<string, int> counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (Targetable targetable in UnityEngine.Object.FindObjectsByType<Targetable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!string.IsNullOrWhiteSpace(targetable.Category))
                {
                    counts[targetable.Category] = counts.TryGetValue(targetable.Category, out int count) ? count + 1 : 1;
                }
            }

            return counts;
        }

        // Unity calls this while the object is selected. Labels it with its id in the Scene view.
        private void OnSceneGUI()
        {
            Targetable targetable = (Targetable)target;
            string id = string.IsNullOrEmpty(targetable.Id) ? "(no id)" : targetable.Id;
            Handles.Label(targetable.transform.position, id, EditorStyles.helpBox);
        }

        private void ShowSeenBy(List<Seen> seen, bool inScene)
        {
            seenByTitle.text = $"SEEN BY · {seen.Count} {(seen.Count == 1 ? "AGENT" : "AGENTS")}";

            string key = inScene + string.Join("|", seen.Select(s => $"{s.Agent.GetInstanceID()}:{s.Distance:0.0}:{Range(s)}"));
            if (key == shownSeenBy)
            {
                return;
            }

            shownSeenBy = key;
            seenBy.Clear();
            if (!inScene)
            {
                Label note = new Label("Ids and Seen by are checked in a scene. Select a copy of this object in a scene to see them.");
                note.AddToClassList("ag-muted");
                seenBy.Add(note);
            }
            else if (seen.Count == 0)
            {
                Label none = new Label("No agent's search reaches it from where they stand now.");
                none.AddToClassList("ag-muted");
                seenBy.Add(none);
            }

            foreach (Seen s in seen)
            {
                VisualElement row = new VisualElement();
                row.AddToClassList("tg-seen");
                row.Add(new Label(s.Agent.name) { name = "agent" });
                row.Add(new Label(s.Distance.ToString("0.0")) { name = "distance" });
                Label range = new Label(Range(s)) { name = "range" };
                range.AddToClassList("ag-muted");
                row.Add(range);
                seenBy.Add(row);
            }
        }

        // Opens a menu of the categories already used in the scene. Picking one sets the field.
        private void PickCategory()
        {
            GenericMenu menu = new GenericMenu();
            string current = ((Targetable)target).Category;
            foreach (KeyValuePair<string, int> used in CategoriesInScene())
            {
                string category = used.Key;
                menu.AddItem(new GUIContent($"{category}   ({used.Value})"), category == current,
                    () => SetString(nameof(Targetable.Category), category));
            }

            if (menu.GetItemCount() == 0)
            {
                menu.AddDisabledItem(new GUIContent("No Targetable in the scene has a category yet"));
                menu.AddDisabledItem(new GUIContent("Once typed, it is listed here to use on other Targetables"));
            }

            menu.ShowAsContext();
        }

        // Sets a field through the serialized object, so it can be undone and marks the scene changed.
        private void SetString(string field, string value)
        {
            serializedObject.Update();
            serializedObject.FindProperty(field).stringValue = value;
            serializedObject.ApplyModifiedProperties();
            Refresh();
        }

        // "radius 18 · any category", or "radius 20 · landmark only · beyond its cap of 8".
        private static string Range(Seen seen)
        {
            string[] categories = Categories(seen.Agent);
            string which = categories.Length == 0 ? "any category" : string.Join(", ", categories) + " only";
            string cap = seen.BeyondCap ? $" · beyond its cap of {seen.Agent.Targets.Cap}" : "";
            return $"radius {seen.Agent.Targets.Radius:0.#} · {which}{cap}";
        }

        // " Near guard cannot decide while it is in range.", or nothing when no agent is in range.
        private static string CannotDecide(List<Seen> seen)
        {
            if (seen.Count == 0)
            {
                return "";
            }

            string names = string.Join(", ", seen.Select(s => s.Agent.name));
            return $" {names} cannot decide while it is in range.";
        }

        // The categories an agent's Targets search filters on: its own, or the agent's when it has none,
        // as AgentBehaviour does when it builds the agent.
        private static string[] Categories(AgentBehaviour agent)
        {
            string[] own = NotBlank(agent.Targets.Categories);
            return own.Length > 0 ? own : NotBlank(agent.TargetCategories);
        }

        private static string[] NotBlank(string[] values)
        {
            return (values ?? Array.Empty<string>()).Where(value => !string.IsNullOrWhiteSpace(value)).ToArray();
        }

        private static void Show(VisualElement element, bool shown)
        {
            element.EnableInClassList(HiddenClass, !shown);
        }
    }
}
