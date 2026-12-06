using System;
using System.Threading;
using System.Threading.Tasks;
using Agenerela.Editor;
using Agenerela.Editor.UI;
using Agenerela.Providers;
using Agenerela.Tests.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Agenerela.Tests
{
    public sealed class ProviderConfigEditorTests
    {
        private ProviderConfig config;
        private UnityEditor.Editor editor;

        [TearDown]
        public void TearDown()
        {
            EditorUiFixtures.CloseAll();
            if (editor != null) { UnityEngine.Object.DestroyImmediate(editor); }
            if (config != null) { UnityEngine.Object.DestroyImmediate(config); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public async Task AnyConfigGetsTheCheckAndItsResultInline(bool ready)
        {
            var fake = MakeCheckConfig();
            var root = editor.CreateInspectorGUI();
            using var tree = EditorUiFixtures.Host(root);
            var pending = ((ProviderConfigEditor)editor).TestConnectionAsync();
            Assert.That(root.Find<Button>("test-connection").enabledSelf, Is.False);
            Assert.That(root.Find<Button>("cancel-check").style.display.value, Is.EqualTo(DisplayStyle.Flex));
            fake.Complete(new ProviderCheckResult(ready, ready, "<b>plain result</b>"));
            Assert.That(await Fixtures.NotCancelled(pending), Is.True);
            var label = ready ? root.Find<Label>("connection-status") :
                root.Find<ProblemBox>("connection-problem").Q<Label>(ProblemBox.MessageName);
            Assert.That(label.text, Is.EqualTo("<b>plain result</b>"));
            Assert.That(label.enableRichText, Is.False);
            Assert.That(root.Find<Button>("test-connection").enabledSelf, Is.True);
            Assert.That(root.Find<Button>("cancel-check").style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public async Task CancelButtonInvalidatesALateResultEvenWhenAProviderIgnoresCancellation()
        {
            var fake = MakeCheckConfig();
            using var tree = EditorUiFixtures.Host(editor.CreateInspectorGUI());
            var pending = ((ProviderConfigEditor)editor).TestConnectionAsync();
            EditorUiFixtures.Click(tree.Find<Button>("cancel-check"));
            Assert.That(fake.Token.IsCancellationRequested, Is.True);
            fake.Complete(new ProviderCheckResult(true, true, "stale"));
            Assert.That(await Fixtures.NotCancelled(pending), Is.False);
            Assert.That(tree.Find<Label>("connection-status").text, Is.EqualTo("Check cancelled."));
        }

        [Test]
        public async Task ClosingTheInspectorCancelsTheRequestAndIgnoresItsResult()
        {
            var fake = MakeCheckConfig();
            var tree = EditorUiFixtures.Host(editor.CreateInspectorGUI());
            var pending = ((ProviderConfigEditor)editor).TestConnectionAsync();
            tree.Dispose();
            Assert.That(fake.Token.IsCancellationRequested, Is.True);
            fake.Complete(new ProviderCheckResult(true, true, "late"));
            Assert.That(await Fixtures.NotCancelled(pending), Is.False);
        }

        [Test]
        public async Task AProviderExceptionCannotExposeItsKeyInTheInspector()
        {
            var fake = MakeCheckConfig();
            var root = editor.CreateInspectorGUI();
            var pending = ((ProviderConfigEditor)editor).TestConnectionAsync();
            fake.Fail(new InvalidOperationException("secret-key"));
            Assert.That(await Fixtures.NotCancelled(pending), Is.False);
            Assert.That(root.Find<Label>("connection-status").text,
                Is.EqualTo("The provider could not complete the check. Check its configuration and try again."));
        }

        [Test]
        public void OllamaPickerKeepsCustomNamesAndSavesPulledSelectionsWithUndo()
        {
            config = ScriptableObject.CreateInstance<OllamaProviderConfig>();
            var ollama = (OllamaProviderConfig)config;
            ollama.Model = "my-unpulled-model";
            editor = UnityEditor.Editor.CreateEditor(config);
            var root = editor.CreateInspectorGUI();
            using var tree = EditorUiFixtures.Host(root);
            var picker = root.Find<DropdownField>("model-picker");
            var custom = root.Find<TextField>("custom-model");
            var inspector = (OllamaProviderConfigEditor)editor;
            inspector.SetModels(new[] { new ModelInfo("qwen3.5:4b", 1), new ModelInfo("qwen3.5:2b", 1) });
            Assert.That(ollama.Model, Is.EqualTo("my-unpulled-model"), "Refreshing must never change the selection.");
            Assert.That(custom.value, Is.EqualTo(ollama.Model));
            Assert.That(picker.choices, Is.EqualTo(new[] { "qwen3.5:2b", "qwen3.5:4b", "Custom…" }));
            Undo.IncrementCurrentGroup();
            picker.value = "qwen3.5:2b";
            Assert.That(ollama.Model, Is.EqualTo("qwen3.5:2b"));
            Undo.FlushUndoRecordObjects();
            Undo.PerformUndo();
            Assert.That(ollama.Model, Is.EqualTo("my-unpulled-model"));
            picker.value = "Custom…";
            custom.value = "another:tag";
            Assert.That(ollama.Model, Is.EqualTo("another:tag"));
            inspector.SetModels(Array.Empty<ModelInfo>());
            Assert.That(custom.value, Is.EqualTo("another:tag"));
            Assert.That(root.Find<Label>("model-list-status").text, Does.StartWith("No pulled models"));
        }

        [Test]
        public void MultiSelectionLeavesSharedFieldsEditableButDisablesTheCheck()
        {
            config = ScriptableObject.CreateInstance<OllamaProviderConfig>();
            var second = ScriptableObject.CreateInstance<OllamaProviderConfig>();
            try
            {
                editor = UnityEditor.Editor.CreateEditor(new UnityEngine.Object[] { config, second });
                var root = editor.CreateInspectorGUI();
                Assert.That(root.Find<Button>("test-connection").enabledSelf, Is.False);
                Assert.That(root.Q<DropdownField>("model-picker"), Is.Null);
                Assert.That(root.Find<UnityEditor.UIElements.PropertyField>("Model"), Is.Not.Null);
                Assert.That(root.Find<Label>("usage-default").text, Does.Contain("Select one config"));
            }
            finally { UnityEngine.Object.DestroyImmediate(second); }
        }

        private InspectorCheckConfig MakeCheckConfig()
        {
            config = ScriptableObject.CreateInstance<InspectorCheckConfig>();
            editor = UnityEditor.Editor.CreateEditor(config);
            Assert.That(editor, Is.TypeOf<ProviderConfigEditor>());
            return (InspectorCheckConfig)config;
        }
    }

    internal sealed class InspectorCheckConfig : ProviderConfig
    {
        private AwaitableCompletionSource<ProviderCheckResult> pending;
        internal CancellationToken Token;

        public override Awaitable<ProviderCheckResult> CheckAsync(CancellationToken ct = default)
        {
            Token = ct;
            pending = new AwaitableCompletionSource<ProviderCheckResult>();
            return pending.Awaitable;
        }

        internal void Complete(ProviderCheckResult result) => pending.SetResult(result);
        internal void Fail(Exception error) => pending.SetException(error);
        protected override ILLMProvider CreateProvider() => throw new InvalidOperationException("A check must not build a provider.");
    }
}
