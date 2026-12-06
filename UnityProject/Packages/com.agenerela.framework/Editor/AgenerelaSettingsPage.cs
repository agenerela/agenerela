using System;
using System.IO;
using Agenerela.Editor.UI;
using Agenerela.Providers;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Agenerela.Editor
{
    /// <summary>
    /// <b>Project Settings → Agenerela</b>: names the provider config every agent without one of its
    /// own uses, the Development and Production profiles and the Editor's choice between them
    /// (DR-026), and the two configs an evaluation run compares, arm A and arm B (DR-013, #145).
    /// </summary>
    /// <remarks>
    /// The value is kept in <see cref="AgenerelaSettings"/>, which this page creates at
    /// <see cref="AssetPath"/> the first time a default is set, so a project that never opens the
    /// page gets no asset.
    /// </remarks>
    internal static class AgenerelaSettingsPage
    {
        internal const string ProviderAssetPath = "Assets/Agenerela/OllamaLocal.asset";
        internal const string SettingsPath = "Project/Agenerela";
        internal const string AssetPath = "Assets/Agenerela/Resources/" + AgenerelaSettings.ResourceName + ".asset";

        private static readonly GUIContent DefaultLabel = new GUIContent("Default Provider",
            "The provider config every agent without one of its own uses.");

        private static readonly GUIContent DevelopmentLabel = new GUIContent("Development",
            "The profile for the Editor and development builds, such as a provider config that waits for a shared server.");

        private static readonly GUIContent ProductionLabel = new GUIContent("Production",
            "The profile for a release build, such as a provider config that fails fast.");

        private static readonly GUIContent EditorProfileLabel = new GUIContent("Editor Uses",
            "Which profile the Editor runs. Automatic is Development. A build goes by its type; the " +
            AgenerelaSettings.ProfileVariable + " environment variable overrides both.");

        private static readonly GUIContent ArmALabel = new GUIContent("Arm A",
            "The provider config an evaluation run asks first, such as OllamaLocal. Agents never read it.");

        private static readonly GUIContent ArmBLabel = new GUIContent("Arm B",
            "The provider config an evaluation run compares against arm A, such as OllamaLocal-noGuards " +
            "or a second model. Agents never read it.");

        /// <summary>Which of the settings' provider configs a change sets.</summary>
        internal enum Slot
        {
            Default,
            ArmA,
            ArmB,
        }

        [SettingsProvider]
        private static SettingsProvider Create()
        {
            return new SettingsProvider(SettingsPath, SettingsScope.Project)
            {
                label = "Agenerela",
                activateHandler = (_, root) => root.Add(CreateView()),
                keywords = new[] { "Agenerela", "Provider", "Default Provider", "Model", "Ollama", "Evaluation", "Arm A", "Arm B",
                                   "Profile", "Development", "Production" },
            };
        }

        internal static VisualElement CreateView(string settingsAt = AssetPath, string providerAt = ProviderAssetPath)
        {
            return new SettingsView(settingsAt, providerAt);
        }

        // A stable tree: refreshing values does not steal focus or rebuild a field being edited.
        private sealed class SettingsView : ScrollView
        {
            private readonly string settingsAt;
            private readonly string providerAt;
            private readonly ObjectField defaultProvider;
            private readonly ObjectField development;
            private readonly ObjectField production;
            private readonly EnumField editorUses;
            private readonly ObjectField armA;
            private readonly ObjectField armB;
            private readonly VisualElement profiles;
            private readonly Button createProfiles;
            private readonly Button createDefault;
            private readonly ProblemBox noDefault;
            private readonly ProblemBox readOnly;
            private readonly ProblemBox saveProblem;
            private readonly Label active;
            private readonly Label savedIn;

            internal SettingsView(string settingsAt, string providerAt)
            {
                this.settingsAt = settingsAt;
                this.providerAt = providerAt;
                name = "agenerela-settings";
                AgenerelaStyles.Apply(this);
                Add(new SectionTitle("Provider"));
                defaultProvider = ProviderField(DefaultLabel, Slot.Default, "default-provider");
                Add(ProviderConfigEditor.Text("An agent uses its own provider, then the project default. " +
                    "An active settings profile can supply the project provider.", "provider-resolution"));
                noDefault = new ProblemBox("") { name = "no-default" };
                Add(noDefault);
                createDefault = AgenerelaButtons.Primary("Create an Ollama provider and make it the default", () => Save(() =>
                {
                    var config = CreateOllamaDefault(providerAt, settingsAt);
                    Selection.activeObject = config;
                    EditorGUIUtility.PingObject(config);
                }));
                createDefault.name = "create-default";
                Add(createDefault);
                readOnly = new ProblemBox("These settings are in a read-only package, so they cannot be changed here. " +
                    "Move " + AgenerelaSettings.ResourceName + ".asset into a Resources folder under Assets, and " +
                    "remove the package's copy: a project keeps exactly one.") { name = "read-only-settings" };
                Add(readOnly);
                saveProblem = new ProblemBox("", ProblemSeverity.Error) { name = "save-problem" };
                Show(saveProblem, false);
                Add(saveProblem);

                Add(new SectionTitle("Profiles"));
                createProfiles = new Button(() => Save(() => CreateSettings(settingsAt)))
                    { text = "Create Settings for Profiles", name = "create-profiles" };
                Add(createProfiles);
                profiles = new VisualElement { name = "profiles" };
                development = ProfileField(DevelopmentLabel, nameof(AgenerelaSettings.Development));
                production = ProfileField(ProductionLabel, nameof(AgenerelaSettings.Production));
                profiles.Add(development);
                profiles.Add(production);
                editorUses = new EnumField(EditorProfileLabel.text, ProfileChoice.Automatic)
                    { tooltip = EditorProfileLabel.tooltip, name = "editor-profile" };
                editorUses.RegisterValueChangedCallback(evt => Save(() =>
                    EditProfile(settings => settings.EditorProfile = (ProfileChoice)evt.newValue)));
                profiles.Add(editorUses);
                active = ProviderConfigEditor.Text("", "active-profile");
                profiles.Add(active);
                Add(profiles);

                Add(new SectionTitle("Evaluation"));
                armA = ProviderField(ArmALabel, Slot.ArmA, "arm-a");
                armB = ProviderField(ArmBLabel, Slot.ArmB, "arm-b");
                Add(ProviderConfigEditor.Text("An A/B run asks every prompt of a set in arm A and in arm B, " +
                    "in one session: two configs, or one config twice with different options, such as the " +
                    "grounding guard off. Arms on two models must run one after the other (hard rule 3)."));
                savedIn = ProviderConfigEditor.Text("", "saved-in");
                savedIn.AddToClassList("ag-muted");
                Add(savedIn);
                Refresh();
                // Scheduled work stops automatically when the page leaves its panel. Undo and edits
                // made in another Inspector are picked up without a static event retaining this view.
                schedule.Execute(Refresh).Every(250);
            }

            private ObjectField ProviderField(GUIContent label, Slot slot, string fieldName)
            {
                var field = new ObjectField(label.text)
                    { objectType = typeof(ProviderConfig), allowSceneObjects = false, tooltip = label.tooltip, name = fieldName };
                field.RegisterValueChangedCallback(evt => Save(() => Set(slot, (ProviderConfig)evt.newValue, settingsAt)));
                Add(field);
                return field;
            }

            private ObjectField ProfileField(GUIContent label, string property)
            {
                var field = new ObjectField(label.text)
                    { objectType = typeof(AgenerelaProfile), allowSceneObjects = false, tooltip = label.tooltip, name = property };
                field.RegisterValueChangedCallback(evt => Save(() => EditProfile(settings =>
                {
                    if (property == nameof(AgenerelaSettings.Development))
                    {
                        settings.Development = (AgenerelaProfile)evt.newValue;
                    }
                    else
                    {
                        settings.Production = (AgenerelaProfile)evt.newValue;
                    }
                })));
                return field;
            }

            private void EditProfile(Action<AgenerelaSettings> edit)
            {
                var settings = Find();
                if (settings == null || IsReadOnly(settings))
                {
                    return;
                }
                Undo.RecordObject(settings, "Set Agenerela Profile");
                edit(settings);
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssetIfDirty(settings);
            }

            private void Save(Action change)
            {
                try
                {
                    change();
                    Show(saveProblem, false);
                }
                catch (Exception)
                {
                    saveProblem.Message = "Could not save Agenerela settings. Check that the asset paths are writable.";
                    Show(saveProblem, true);
                }
                Refresh();
            }

            private void Refresh()
            {
                var settings = Find();
                bool immutable = settings != null && IsReadOnly(settings);
                var current = settings != null ? settings.DefaultProvider : null;
                defaultProvider.SetValueWithoutNotify(current);
                development.SetValueWithoutNotify(settings != null ? settings.Development : null);
                production.SetValueWithoutNotify(settings != null ? settings.Production : null);
                editorUses.SetValueWithoutNotify(settings != null ? settings.EditorProfile : ProfileChoice.Automatic);
                armA.SetValueWithoutNotify(settings != null ? settings.EvaluationArmA : null);
                armB.SetValueWithoutNotify(settings != null ? settings.EvaluationArmB : null);
                foreach (var field in new VisualElement[] { defaultProvider, profiles, armA, armB, createDefault, createProfiles })
                {
                    field.SetEnabled(!immutable);
                }

                var resolved = AgenerelaSettings.ActiveProvider;
                noDefault.Message = resolved == null
                    ? "No default: an agent without a provider config of its own cannot decide."
                    : "No default provider is set. The active profile currently supplies a provider.";
                Show(noDefault, current == null);
                Show(createDefault, current == null);
                Show(readOnly, immutable);
                Show(profiles, settings != null);
                Show(createProfiles, settings == null);
                active.text = $"Active now: {AgenerelaSettings.ActiveProfileKind}. {AgenerelaSettings.ActiveProfileReason} " +
                    $"Agents without a config of their own use {(resolved != null ? resolved.name : "nothing")}. " +
                    "Keys never go in a profile or a config: a config names the environment variable that holds one.";
                savedIn.text = settings != null ? "Saved in " + AssetDatabase.GetAssetPath(settings) : "";
            }

            private static void Show(VisualElement element, bool visible) =>
                element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Creates the settings at <paramref name="createAt"/>, or returns the project's own.</summary>
        internal static AgenerelaSettings CreateSettings(string createAt)
        {
            var settings = Find();
            if (settings != null)
            {
                return settings;
            }
            ValidateAssetPath(createAt);
            if (AssetDatabase.LoadMainAssetAtPath(createAt) != null || File.Exists(createAt))
            {
                throw new InvalidOperationException("The settings path is occupied by another asset.");
            }
            CreateFolders(Path.GetDirectoryName(createAt).Replace('\\', '/'));
            settings = ScriptableObject.CreateInstance<AgenerelaSettings>();
            AssetDatabase.CreateAsset(settings, createAt);
            Undo.RegisterCreatedObjectUndo(settings, "Create Agenerela Settings");
            return settings;
        }

        /// <summary>Creates a uniquely named Ollama config and assigns only the missing default.</summary>
        internal static ProviderConfig CreateOllamaDefault(string providerAt, string settingsAt)
        {
            var before = Find();
            if (before != null && before.DefaultProvider != null)
            {
                return before.DefaultProvider;
            }
            if (before != null && IsReadOnly(before))
            {
                throw new InvalidOperationException("The Agenerela settings are in a read-only package.");
            }
            ValidateAssetPath(providerAt);
            ValidateAssetPath(settingsAt);
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Create Ollama Provider and Default");
            OllamaProviderConfig config = null;
            AgenerelaSettings settings = null;
            string uniquePath = null;
            try
            {
                settings = CreateSettings(settingsAt);
                CreateFolders(Path.GetDirectoryName(providerAt).Replace('\\', '/'));
                uniquePath = AssetDatabase.GenerateUniqueAssetPath(providerAt);
                config = ScriptableObject.CreateInstance<OllamaProviderConfig>();
                AssetDatabase.CreateAsset(config, uniquePath);
                Undo.RegisterCreatedObjectUndo(config, "Create Ollama Provider");
                SetDefault(config, settingsAt);
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(group);
                return config;
            }
            catch
            {
                Undo.RevertAllDownToGroup(group);
                if (config != null)
                {
                    if (AssetDatabase.Contains(config))
                    {
                        AssetDatabase.DeleteAsset(uniquePath);
                    }
                    else
                    {
                        UnityEngine.Object.DestroyImmediate(config);
                    }
                }
                if (before == null && settings != null && AssetDatabase.Contains(settings))
                {
                    AssetDatabase.DeleteAsset(settingsAt);
                }
                throw;
            }
        }

        private static void ValidateAssetPath(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.Ordinal)
                || !path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase) || path.Contains("..") || path.Contains('\\'))
            {
                throw new ArgumentException("Choose an .asset path under Assets.", nameof(path));
            }
        }


        /// <summary>The project's settings, found the way a player finds them; null when there are none.</summary>
        internal static AgenerelaSettings Find()
        {
            return Resources.Load<AgenerelaSettings>(AgenerelaSettings.ResourceName);
        }

        /// <summary>
        /// Makes <paramref name="config"/> the project default and saves it, creating the settings at
        /// <paramref name="createAt"/> when the project has none. Clearing a default that was never
        /// set creates nothing.
        /// </summary>
        /// <returns>The settings, or null when there were none and nothing needed saving.</returns>
        /// <exception cref="System.InvalidOperationException">The settings found are in a read-only package.</exception>
        internal static AgenerelaSettings SetDefault(ProviderConfig config, string createAt) => Set(Slot.Default, config, createAt);

        /// <summary>
        /// Sets <paramref name="slot"/> to <paramref name="config"/> and saves it, as
        /// <see cref="SetDefault"/> does: creating the settings at <paramref name="createAt"/> when the
        /// project has none, and nothing when a slot that was never set is cleared.
        /// </summary>
        /// <returns>The settings, or null when there were none and nothing needed saving.</returns>
        /// <exception cref="System.InvalidOperationException">The settings found are in a read-only package.</exception>
        internal static AgenerelaSettings Set(Slot slot, ProviderConfig config, string createAt)
        {
            var settings = Find();
            if (settings != null && IsReadOnly(settings))
            {
                // Changed in memory only, it would look saved until the next reload.
                throw new System.InvalidOperationException(
                    $"The Agenerela settings at {AssetDatabase.GetAssetPath(settings)} are in a read-only package.");
            }

            if (settings == null)
            {
                if (config == null)
                {
                    return null;
                }

                settings = CreateSettings(createAt);
            }

            switch (slot)
            {
                case Slot.Default:
                    Undo.RecordObject(settings, "Set Agenerela Default Provider");
                    settings.DefaultProvider = config;
                    break;
                case Slot.ArmA:
                    Undo.RecordObject(settings, "Set Agenerela Evaluation Arm A");
                    settings.EvaluationArmA = config;
                    break;
                case Slot.ArmB:
                    Undo.RecordObject(settings, "Set Agenerela Evaluation Arm B");
                    settings.EvaluationArmB = config;
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(slot), slot, null);
            }

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
            return settings;
        }

        // True for settings inside an immutable package, such as one installed from a registry,
        // where a change would never reach the disk.
        internal static bool IsReadOnly(AgenerelaSettings settings)
        {
            string folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(settings));
            return !string.IsNullOrEmpty(folder)
                   && AssetDatabase.TryGetAssetFolderInfo(folder.Replace('\\', '/'), out _, out bool immutable)
                   && immutable;
        }

        // AssetDatabase.CreateFolder makes one level at a time.
        internal static void CreateFolders(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            CreateFolders(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
