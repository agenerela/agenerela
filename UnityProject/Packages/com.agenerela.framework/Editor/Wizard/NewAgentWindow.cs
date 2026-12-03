using System;
using System.Collections.Generic;
using System.Linq;
using Agenerela.Editor.UI;
using Agenerela.Providers;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Agenerela.Editor
{
    /// <summary>
    /// The New Agent window, opened from Assets → Create → Agenerela → New Agent. It collects the
    /// answers and passes them to <see cref="NewAgentWizard.Create"/>.
    /// </summary>
    internal sealed class NewAgentWindow : EditorWindow
    {
        private const string LayoutPath = "Packages/com.agenerela.framework/Editor/Wizard/NewAgentWizard.uxml";
        private const string SheetPath = "Packages/com.agenerela.framework/Editor/Wizard/NewAgentWizard.uss";

        // The words for each target kind, in the same order as NewAgentWizard.TargetKind.
        private static readonly List<string> TargetWords = new List<string> { "needs a target", "target optional", "never a target" };

        // The starter actions ticked (none at first), and the user's own actions, kept in memory until Create.
        private readonly HashSet<string> ticked = new HashSet<string>();
        private readonly List<ActionDefinitionAsset> ownActions = new List<ActionDefinitionAsset>();

        [MenuItem("Assets/Create/Agenerela/New Agent", false, 0)]
        private static void Open()
        {
            NewAgentWindow window = GetWindow<NewAgentWindow>(true, "New Agent");
            window.minSize = new Vector2(460, 540);
        }

        private void CreateGUI()
        {
            VisualTreeAsset layout = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath)
                                     ?? throw new InvalidOperationException($"The New Agent window's layout is missing: {LayoutPath}.");
            VisualElement tree = layout.Instantiate();
            tree.AddToClassList("na-root");
            AgenerelaStyles.Apply(tree);
            tree.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(SheetPath));
            rootVisualElement.Add(tree);

            VisualElement starters = tree.Q("starters");
            foreach (NewAgentWizard.ActionChoice starter in NewAgentWizard.Starters)
            {
                Toggle toggle = new Toggle
                {
                    text = $"{starter.Id} — {starter.Description.TrimEnd('.')} ({TargetWords[(int)starter.Target]})",
                    tooltip = $"Something a player might say that leads to it: \"{starter.Example}\"",
                    value = ticked.Contains(starter.Id),
                };
                toggle.RegisterValueChangedCallback(change =>
                {
                    if (change.newValue)
                    {
                        ticked.Add(starter.Id);
                    }
                    else
                    {
                        ticked.Remove(starter.Id);
                    }
                });
                starters.Add(toggle);
            }

            tree.Q<Label>("model").text = ModelLine();
            ShowWhereTheAgentGoes();

            Button addAction = AgenerelaButtons.MakeDashed(tree.Q<Button>("addAction"));
            addAction.clicked += () => AddRow(tree.Q("ownActions"));
            tree.Q<Button>("browse").clicked += () => Browse(tree.Q<TextField>("folder"));
            AgenerelaButtons.MakePrimary(tree.Q<Button>("create")).clicked += () => Create(tree);
        }

        // Called by Unity when the selection changes.
        private void OnSelectionChange()
        {
            ShowWhereTheAgentGoes();
        }

        // Called by Unity when the window closes.
        private void OnDestroy()
        {
            foreach (ActionDefinitionAsset action in ownActions)
            {
                DestroyImmediate(action);
            }
        }

        // Builds the answers from the form and creates the agent. Shows any problem in the form instead.
        private void Create(VisualElement tree)
        {
            NewAgentWizard.Answers answers = new NewAgentWizard.Answers
            {
                Name = tree.Q<TextField>("agentName").value,
                Role = tree.Q<TextField>("role").value,
                Folder = tree.Q<TextField>("folder").value.Trim(),
                AsAssets = tree.Q<Toggle>("asAssets").value,
                AddToScene = tree.Q<Toggle>("addToScene").value,
                AddTo = SelectedSceneObject(),
            };
            answers.Actions.AddRange(NewAgentWizard.Starters.Where(starter => ticked.Contains(starter.Id)));
            answers.Actions.AddRange(ownActions.Select(ToChoice));

            try
            {
                string scriptPath = NewAgentWizard.Create(answers);
                EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<MonoScript>(scriptPath));
                Close();
            }
            catch (Exception problem) when (problem is ArgumentException || problem is InvalidOperationException)
            {
                HelpBox box = tree.Q<HelpBox>("problem");
                box.text = problem.Message;
                box.RemoveFromClassList("na-hidden");
            }
        }

        // Adds a card for a new action of the user's own, using the Action Inspector's view.
        private void AddRow(VisualElement rows)
        {
            // In memory only; DontSave keeps Unity from warning about it leaking.
            ActionDefinitionAsset action = CreateInstance<ActionDefinitionAsset>();
            action.hideFlags = HideFlags.DontSave;
            action.Action.RequiresTarget = true;
            ownActions.Add(action);

            VisualElement card = new VisualElement();
            card.AddToClassList("ag-card");
            Button remove = new Button { text = "Remove" };
            remove.AddToClassList("na-remove");
            remove.clicked += () =>
            {
                ownActions.Remove(action);
                DestroyImmediate(action);
                card.RemoveFromHierarchy();
            };

            card.Add(ActionView.Create(new SerializedObject(action)));
            card.Add(remove);
            rows.Add(card);
        }

        // The wizard's answer for one of the user's own actions.
        private static NewAgentWizard.ActionChoice ToChoice(ActionDefinitionAsset asset)
        {
            ActionDefinition action = asset.Action;
            return new NewAgentWizard.ActionChoice
            {
                Id = (action.Id ?? "").Trim(),
                Description = action.Description,
                Target = action.RequiresTarget ? NewAgentWizard.TargetKind.Needs
                    : action.TakesNoTarget ? NewAgentWizard.TargetKind.Never
                    : NewAgentWizard.TargetKind.Optional,
                Example = action.ExampleStimulus,
                Definition = action,
            };
        }

        // Names the selected GameObject on the "Add the agent to" tick box. Does nothing before the window is built.
        private void ShowWhereTheAgentGoes()
        {
            Toggle addToScene = rootVisualElement.Q<Toggle>("addToScene");
            if (addToScene == null)
            {
                return;
            }

            GameObject selected = SelectedSceneObject();
            addToScene.text = selected != null ? $"Add the agent to {selected.name} (selected)" : "Add the agent to a new GameObject in the scene";
        }

        // The selected GameObject if it is in the scene, otherwise null.
        private static GameObject SelectedSceneObject()
        {
            GameObject selected = Selection.activeGameObject;
            return selected != null && selected.scene.IsValid() ? selected : null;
        }

        // The line saying which AI model the agent will use, or that one will be created.
        private static string ModelLine()
        {
            ProviderConfig active = AgenerelaSettings.ActiveProvider;
            if (active != null)
            {
                return $"Uses the project's AI model: {active.name}.";
            }

            OllamaSettings defaults = new OllamaSettings();
            return $"No AI model set up yet: this also adds OllamaLocal ({defaults.Model}) as the project default.";
        }

        // Opens a folder picker and fills in the chosen folder as a path starting with Assets.
        private static void Browse(TextField folder)
        {
            string chosen = EditorUtility.OpenFolderPanel("Folder for the new agent", folder.value, "");
            if (chosen.Length == 0)
            {
                return;
            }

            string assets = Application.dataPath;
            if (chosen == assets || chosen.StartsWith(assets + "/", StringComparison.Ordinal))
            {
                folder.value = "Assets" + chosen.Substring(assets.Length);
            }
            else
            {
                EditorUtility.DisplayDialog("New Agent", "Pick a folder inside this project's Assets folder.", "OK");
            }
        }
    }
}
