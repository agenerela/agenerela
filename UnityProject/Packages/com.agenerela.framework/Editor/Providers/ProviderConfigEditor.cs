using System;
using System.Threading;
using Agenerela.Editor.UI;
using Agenerela.Providers;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Agenerela.Editor
{
    /// <summary>Shared connection check and project assignments for every provider config (#173).</summary>
    [CustomEditor(typeof(ProviderConfig), true)]
    [CanEditMultipleObjects]
    internal class ProviderConfigEditor : UnityEditor.Editor
    {
        private CancellationTokenSource check;
        private Label status;
        private ProblemBox problem;
        private Button test;
        private Button cancel;
        private Label projectDefault;
        private Label armA;
        private Label armB;
        private HelpBox playNote;

        protected VisualElement Root { get; private set; }
        protected bool Single => targets.Length == 1;

        public override VisualElement CreateInspectorGUI()
        {
            CancelOperations();
            Root = new VisualElement { name = "provider-config" };
            AgenerelaStyles.Apply(Root);
            BuildFields(Root);

            playNote = new HelpBox("During Play, this checks your edited values. Only Max In Flight " +
                "changes the live provider; other edits apply next Play.", HelpBoxMessageType.Info);
            Root.Add(playNote);
            Root.Add(new SectionTitle("Used by"));
            projectDefault = Text("", "usage-default");
            armA = Text("", "usage-arm-a");
            armB = Text("", "usage-arm-b");
            Root.Add(projectDefault);
            Root.Add(armA);
            Root.Add(armB);
            Root.Add(new Button(() => SettingsService.OpenProjectSettings(AgenerelaSettingsPage.SettingsPath))
                { text = "Open Project Settings", name = "open-settings" });

            Root.TrackSerializedObjectValue(serializedObject, _ => ConfigurationChanged());
            Root.RegisterCallback<DetachFromPanelEvent>(_ => CancelOperations());
            // Updating a settings asset elsewhere must update these labels without a reselection.
            Root.schedule.Execute(RefreshUsage).Every(500);
            RefreshUsage();
            return Root;
        }

        protected virtual void BuildFields(VisualElement parent)
        {
            parent.Add(new SectionTitle("Configuration"));
            var iterator = serializedObject.GetIterator();
            bool children = true;
            while (iterator.NextVisible(children))
            {
                children = false;
                if (iterator.propertyPath != "m_Script" && iterator.propertyPath != "maxInFlight")
                {
                    parent.Add(new PropertyField(iterator.Copy()));
                }
            }

            BuildCheck(parent);
            parent.Add(new SectionTitle("Requests"));
            Field(parent, "maxInFlight");
        }

        protected void Field(VisualElement parent, string property)
        {
            parent.Add(new PropertyField(serializedObject.FindProperty(property)) { name = property });
        }

        protected void BuildCheck(VisualElement parent)
        {
            var actions = new VisualElement();
            actions.AddToClassList("ag-chips");
            test = AgenerelaButtons.Primary("Test connection", TestClicked);
            test.name = "test-connection";
            test.SetEnabled(Single);
            cancel = new Button(() =>
            {
                CancelOperations();
                SetStatus("Check cancelled.");
            }) { text = "Cancel", name = "cancel-check" };
            cancel.style.display = DisplayStyle.None;
            actions.Add(test);
            actions.Add(cancel);
            parent.Add(actions);
            status = Text(Single ? "Not checked. Test connection to check this configuration." :
                "Select one provider config to test its connection.", "connection-status");
            parent.Add(status);
            problem = new ProblemBox("") { name = "connection-problem" };
            problem.Q<Label>(ProblemBox.MessageName).enableRichText = false;
            problem.style.display = DisplayStyle.None;
            parent.Add(problem);
        }

        // The async event handler delegates to a method whose failures are all handled inline.
        private async void TestClicked() => await TestConnectionAsync();

        internal async Awaitable<bool> TestConnectionAsync()
        {
            if (!Single || check != null || target == null)
            {
                return false;
            }

            serializedObject.ApplyModifiedProperties();
            var config = (ProviderConfig)target;
            var pending = new CancellationTokenSource();
            check = pending;
            test.text = "Checking…";
            test.SetEnabled(false);
            cancel.style.display = DisplayStyle.Flex;
            SetStatus("Checking connection…");
            try
            {
                var result = await config.CheckAsync(pending.Token);
                if (check != pending || config == null || pending.IsCancellationRequested)
                {
                    return false;
                }

                SetStatus(result.Message);
                if (!result.ModelReady)
                {
                    problem.Message = result.Message;
                    problem.Severity = result.Reachable ? ProblemSeverity.Warning : ProblemSeverity.Error;
                    problem.style.display = DisplayStyle.Flex;
                    status.style.display = DisplayStyle.None;
                }

                return true;
            }
            catch (OperationCanceledException)
            {
                if (check == pending)
                {
                    SetStatus("Check cancelled.");
                }
                return false;
            }
            catch (Exception)
            {
                if (check == pending)
                {
                    // A third-party config may throw an exception containing its API key.
                    SetStatus("The provider could not complete the check. Check its configuration and try again.");
                }
                return false;
            }
            finally
            {
                if (check == pending)
                {
                    check = null;
                    SetCheckingFinished();
                }
                pending.Dispose();
            }
        }

        protected virtual void ConfigurationChanged()
        {
            CancelOperations();
            SetStatus(Single ? "Configuration changed. Test connection again." :
                "Select one provider config to test its connection.");
        }

        protected virtual void CancelOperations()
        {
            var previous = check;
            check = null; // Invalidate first: cancellation can finish the await synchronously.
            previous?.Cancel();
            SetCheckingFinished();
        }

        protected virtual void OnDisable() => CancelOperations();

        private void SetCheckingFinished()
        {
            if (test == null)
            {
                return;
            }
            test.text = "Test connection";
            test.SetEnabled(Single);
            cancel.style.display = DisplayStyle.None;
        }

        private void SetStatus(string message)
        {
            if (status == null)
            {
                return;
            }
            status.text = message;
            status.style.display = DisplayStyle.Flex;
            problem.style.display = DisplayStyle.None;
        }

        internal void RefreshUsage()
        {
            if (target == null || projectDefault == null)
            {
                return;
            }
            var settings = AgenerelaSettingsPage.Find();
            projectDefault.text = Usage("Project default", settings != null ? settings.DefaultProvider : null);
            armA.text = Usage("Evaluation arm A", settings != null ? settings.EvaluationArmA : null);
            armB.text = Usage("Evaluation arm B", settings != null ? settings.EvaluationArmB : null);
            playNote.style.display = Application.isPlaying ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private string Usage(string slot, ProviderConfig config) =>
            slot + ": " + (!Single ? "Select one config" : config == target ? "Assigned" : "Not assigned");

        internal static Label Text(string value, string name = null)
        {
            var label = new Label(value) { name = name, enableRichText = false };
            label.style.whiteSpace = WhiteSpace.Normal;
            return label;
        }
    }
}
