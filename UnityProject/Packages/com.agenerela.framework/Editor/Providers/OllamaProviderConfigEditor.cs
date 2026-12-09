using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Agenerela.Editor.UI;
using Agenerela.Providers;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Agenerela.Editor
{
    /// <summary>Ollama's grouped settings and installed-model picker, on the shared provider Inspector.</summary>
    [CustomEditor(typeof(OllamaProviderConfig))]
    [CanEditMultipleObjects]
    internal sealed class OllamaProviderConfigEditor : ProviderConfigEditor
    {
        private const string Custom = "Custom…";
        private readonly List<string> models = new List<string>();
        private DropdownField picker;
        private TextField custom;
        private Button refresh;
        private Label listStatus;
        private CancellationTokenSource listing;
        private string endpointFields;

        protected override void BuildFields(VisualElement parent)
        {
            parent.Add(new SectionTitle("Connection"));
            Field(parent, nameof(OllamaProviderConfig.Endpoint));
            Field(parent, nameof(OllamaProviderConfig.EndpointVariable));
            Field(parent, nameof(OllamaProviderConfig.ApiKeyVariable));
            parent.Add(Text("Optional variable names. The key itself is never stored or displayed."));
            parent.Add(new SectionTitle("Model"));
            if (!Single)
            {
                Field(parent, nameof(OllamaProviderConfig.Model));
            }
            else
            {
                picker = new DropdownField("Model") { name = "model-picker" };
                custom = new TextField("Custom model") { name = "custom-model" };
                custom.RegisterValueChangedCallback(evt => SetModel(evt.newValue));
                picker.RegisterValueChangedCallback(evt =>
                {
                    if (evt.newValue != Custom)
                    {
                        SetModel(evt.newValue);
                    }
                    custom.style.display = evt.newValue == Custom ? DisplayStyle.Flex : DisplayStyle.None;
                });
                parent.Add(picker);
                parent.Add(custom);
                refresh = new Button(RefreshClicked) { text = "Refresh list", name = "refresh-models" };
                parent.Add(refresh);
                listStatus = Text("Refresh the pulled models, or enter a model name.", "model-list-status");
                parent.Add(listStatus);
                endpointFields = EndpointFields();
                SyncPicker();
                // Discovery is explicit: selecting an asset does not contact a configured server.
            }

            BuildCheck(parent);
            parent.Add(new SectionTitle("Generation"));
            Field(parent, nameof(OllamaProviderConfig.ContextSize));
            Field(parent, nameof(OllamaProviderConfig.Temperature));
            var advanced = new Foldout { text = "Advanced generation", value = false };
            Field(advanced, nameof(OllamaProviderConfig.TokenProbabilities));
            Field(advanced, nameof(OllamaProviderConfig.TokenAlternatives));
            Field(advanced, nameof(OllamaProviderConfig.Think));
            Field(advanced, nameof(OllamaProviderConfig.KeepThinking));
            parent.Add(advanced);
            parent.Add(new SectionTitle("Requests"));
            Field(parent, "maxInFlight");
            Field(parent, nameof(OllamaProviderConfig.TimeoutSeconds));
            Field(parent, nameof(OllamaProviderConfig.Retry));
        }

        private void SetModel(string value)
        {
            serializedObject.Update();
            serializedObject.FindProperty(nameof(OllamaProviderConfig.Model)).stringValue = value;
            serializedObject.ApplyModifiedProperties();
            ConfigurationChanged();
        }

        private void SyncPicker()
        {
            if (picker == null || target == null)
            {
                return;
            }
            string model = ((OllamaProviderConfig)target).Model ?? "";
            picker.choices = models.Concat(new[] { Custom }).ToList();
            bool pulled = models.Contains(model);
            picker.SetValueWithoutNotify(pulled ? model : Custom);
            custom.SetValueWithoutNotify(model);
            custom.style.display = pulled ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private async void RefreshClicked() => await RefreshModelsAsync();

        internal async Awaitable<bool> RefreshModelsAsync()
        {
            if (!Single || target == null || listing != null)
            {
                return false;
            }
            serializedObject.ApplyModifiedProperties();
            var config = (OllamaProviderConfig)target;
            var pending = new CancellationTokenSource();
            listing = pending;
            refresh.text = "Refreshing…";
            refresh.SetEnabled(false);
            listStatus.text = "Loading pulled models…";
            try
            {
                var found = await config.ListModelsAsync(pending.Token);
                if (listing != pending || config == null || pending.IsCancellationRequested)
                {
                    return false;
                }
                SetModels(found);
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception)
            {
                if (listing == pending)
                {
                    models.Clear();
                    SyncPicker();
                    listStatus.text = "Could not list models. Test the connection, or enter a model name.";
                }
                return false;
            }
            finally
            {
                if (listing == pending)
                {
                    listing = null;
                    refresh.text = "Refresh list";
                    refresh.SetEnabled(true);
                }
                pending.Dispose();
            }
        }

        internal void SetModels(IReadOnlyList<ModelInfo> found)
        {
            models.Clear();
            models.AddRange(found.Select(m => m.Name).Distinct().OrderBy(n => n, StringComparer.Ordinal));
            SyncPicker();
            listStatus.text = models.Count == 0 ? "No pulled models found. Enter a model name, then pull it in Ollama." :
                "Choose a pulled model or Custom… to enter a name. Refresh keeps your selection.";
        }

        protected override void ConfigurationChanged()
        {
            base.ConfigurationChanged();
            if (picker == null || target == null)
            {
                return;
            }
            string now = EndpointFields();
            if (now != endpointFields)
            {
                endpointFields = now;
                models.Clear();
                listStatus.text = "Connection settings changed. Refresh the pulled models.";
            }
            SyncPicker();
        }

        protected override void CancelOperations()
        {
            base.CancelOperations();
            var previous = listing;
            listing = null;
            previous?.Cancel();
            if (refresh != null)
            {
                refresh.text = "Refresh list";
                refresh.SetEnabled(true);
                if (previous != null)
                {
                    listStatus.text = "Model refresh cancelled. Refresh the list again.";
                }
            }
        }

        private string EndpointFields()
        {
            var config = (OllamaProviderConfig)target;
            return string.Join("\n", config.Endpoint, config.EndpointVariable, config.ApiKeyVariable);
        }
    }
}
