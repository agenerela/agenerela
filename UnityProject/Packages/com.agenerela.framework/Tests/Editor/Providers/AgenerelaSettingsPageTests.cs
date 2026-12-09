using System.Linq;
using System.Reflection;
using Agenerela.Editor;
using Agenerela.Providers;
using Agenerela.Tests.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Agenerela.Tests
{
    // Project Settings → Agenerela, and the project default it saves, read back the way a built
    // player reads it: Resources.Load, with no AssetDatabase on the reading side (#92). These write
    // real assets, in a folder of their own that the tear-down deletes.
    public sealed class AgenerelaSettingsPageTests
    {
        private const string Folder = "Assets/AgenerelaSettingsPageTests";
        private const string SettingsAt = Folder + "/Resources/" + AgenerelaSettings.ResourceName + ".asset";

        [SetUp]
        public void SetUp()
        {
            // The page finds settings wherever they are, so a project with its own would be edited.
            if (AgenerelaSettingsPage.Find() != null)
            {
                Assert.Ignore("This project has its own Agenerela settings.");
            }
        }

        [TearDown]
        public void TearDown()
        {
            EditorUiFixtures.CloseAll();
            Selection.activeObject = null;
            AssetDatabase.DeleteAsset(Folder);
            AgenerelaSettings.Override = null;
            AgenerelaSettings.Forget();
        }

        [Test]
        public void ThePageIsProjectSettingsAgenerela()
        {
            var create = typeof(AgenerelaSettingsPage)
                .GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                .Single(m => m.GetCustomAttribute<SettingsProviderAttribute>() != null);

            var page = (SettingsProvider)create.Invoke(null, null);

            Assert.That(page.settingsPath, Is.EqualTo("Project/Agenerela"));
            Assert.That(page.scope, Is.EqualTo(SettingsScope.Project));
        }

        [Test]
        public void SettingADefaultSavesItWhereAPlayerFindsIt()
        {
            var config = ConfigAsset("OllamaLocal");

            AgenerelaSettingsPage.SetDefault(config, SettingsAt);

            AgenerelaSettings.Forget();
            Assert.That(Resources.Load<AgenerelaSettings>(AgenerelaSettings.ResourceName), Is.Not.Null);
            Assert.That(ProviderConfig.Resolve(), Is.SameAs(config));
        }

        [Test]
        public void ChangingTheDefaultEditsTheSameSettings()
        {
            var first = AgenerelaSettingsPage.SetDefault(ConfigAsset("First"), SettingsAt);
            var second = ConfigAsset("Second");

            var settings = AgenerelaSettingsPage.SetDefault(second, SettingsAt);

            Assert.That(settings, Is.SameAs(first));
            Assert.That(ProviderConfig.Resolve(), Is.SameAs(second));
        }

        [Test]
        public void SettingsUnderAssetsCanBeChanged()
        {
            // A read-only package's copy cannot be made in a test; this guards the other side, so a
            // check that called everything read-only would fail here.
            var settings = AgenerelaSettingsPage.SetDefault(ConfigAsset("OllamaLocal"), SettingsAt);

            Assert.That(AgenerelaSettingsPage.IsReadOnly(settings), Is.False);
        }

        [Test]
        public void ClearingADefaultThatWasNeverSetCreatesNothing()
        {
            Assert.That(AgenerelaSettingsPage.SetDefault(null, SettingsAt), Is.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<AgenerelaSettings>(SettingsAt), Is.Null);
        }

        [Test]
        public void TheDefaultAssetPathIsAResourcesFolderUnderAssets()
        {
            Assert.That(AgenerelaSettingsPage.AssetPath, Is.EqualTo("Assets/Agenerela/Resources/AgenerelaSettings.asset"));
        }

        [Test]
        public void CreateOllamaDefaultMakesBothAssetsAndResolvesAfterReload()
        {
            string providerAt = Folder + "/Providers/OllamaLocal.asset";
            var config = AgenerelaSettingsPage.CreateOllamaDefault(providerAt, SettingsAt);
            Assert.That(config, Is.TypeOf<OllamaProviderConfig>());
            Assert.That(AssetDatabase.LoadAssetAtPath<ProviderConfig>(providerAt), Is.SameAs(config));
            Assert.That(((OllamaProviderConfig)config).Model, Is.EqualTo(new OllamaSettings().Model));
            AgenerelaSettings.Forget();
            Assert.That(Resources.Load<AgenerelaSettings>(AgenerelaSettings.ResourceName).DefaultProvider, Is.SameAs(config));
            Assert.That(ProviderConfig.Resolve(), Is.SameAs(config));
        }

        [Test]
        public void CreateDefaultPreservesArmsProfilesAndAnExistingAssetAtItsPreferredPath()
        {
            var occupied = ConfigAsset("OllamaLocal");
            var settings = AgenerelaSettingsPage.Set(AgenerelaSettingsPage.Slot.ArmA, occupied, SettingsAt);
            settings.EvaluationArmB = occupied;
            var profile = ScriptableObject.CreateInstance<AgenerelaProfile>();
            AssetDatabase.CreateAsset(profile, Folder + "/Development.asset");
            settings.Development = profile;
            settings.Production = profile;
            settings.EditorProfile = ProfileChoice.Production;
            var config = AgenerelaSettingsPage.CreateOllamaDefault(Folder + "/OllamaLocal.asset", SettingsAt);
            Assert.That(config, Is.Not.SameAs(occupied));
            Assert.That(AssetDatabase.LoadAssetAtPath<ProviderConfig>(Folder + "/OllamaLocal.asset"), Is.SameAs(occupied));
            Assert.That(settings.DefaultProvider, Is.SameAs(config));
            Assert.That(settings.EvaluationArmA, Is.SameAs(occupied));
            Assert.That(settings.EvaluationArmB, Is.SameAs(occupied));
            Assert.That(settings.Development, Is.SameAs(profile));
            Assert.That(settings.Production, Is.SameAs(profile));
            Assert.That(settings.EditorProfile, Is.EqualTo(ProfileChoice.Production));
        }

        [Test]
        public void RepeatingCreateDefaultReturnsTheDefaultWithoutCreatingAnotherAsset()
        {
            string providerAt = Folder + "/OllamaLocal.asset";
            var first = AgenerelaSettingsPage.CreateOllamaDefault(providerAt, SettingsAt);
            var paths = AssetDatabase.FindAssets("", new[] { Folder });
            Assert.That(AgenerelaSettingsPage.CreateOllamaDefault(providerAt, SettingsAt), Is.SameAs(first));
            Assert.That(AssetDatabase.FindAssets("", new[] { Folder }), Is.EquivalentTo(paths));
        }

        [Test]
        public void CreateDefaultDoesNotOverwriteAnUnrelatedSettingsPath()
        {
            var occupied = ConfigAsset("Unrelated");
            string occupiedAt = AssetDatabase.GetAssetPath(occupied);
            Assert.Throws<System.InvalidOperationException>(() =>
                AgenerelaSettingsPage.CreateOllamaDefault(Folder + "/NewProvider.asset", occupiedAt));
            Assert.That(AssetDatabase.LoadAssetAtPath<ProviderConfig>(occupiedAt), Is.SameAs(occupied));
            Assert.That(AssetDatabase.LoadMainAssetAtPath(Folder + "/NewProvider.asset"), Is.Null);
            Assert.That(AgenerelaSettingsPage.Find(), Is.Null);
        }

        [Test]
        public void FreshSettingsPageCreatesDefaultFromItsButtonAndKeepsAllExistingControls()
        {
            using var tree = EditorUiFixtures.Host(AgenerelaSettingsPage.CreateView(SettingsAt, Folder + "/OllamaLocal.asset"));
            var create = tree.Find<Button>("create-default");
            Assert.That(create.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(tree.Find<Label>("provider-resolution").text, Does.Contain("own provider, then the project default"));
            EditorUiFixtures.Click(create);
            var settings = AgenerelaSettingsPage.Find();
            Assert.That(settings, Is.Not.Null);
            Assert.That(settings.DefaultProvider, Is.TypeOf<OllamaProviderConfig>());
            Assert.That(tree.Find<ObjectField>("default-provider").value, Is.SameAs(settings.DefaultProvider));
            Assert.That(create.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(tree.Find<ObjectField>("Development").objectType, Is.EqualTo(typeof(AgenerelaProfile)));
            Assert.That(tree.Find<ObjectField>("Production").objectType, Is.EqualTo(typeof(AgenerelaProfile)));
            tree.Find<EnumField>("editor-profile").value = ProfileChoice.Production;
            Assert.That(settings.EditorProfile, Is.EqualTo(ProfileChoice.Production));
            var arm = ConfigAsset("Arm");
            tree.Find<ObjectField>("arm-a").value = arm;
            tree.Find<ObjectField>("arm-b").value = arm;
            Assert.That(settings.EvaluationArmA, Is.SameAs(arm));
            Assert.That(settings.EvaluationArmB, Is.SameAs(arm));
            Assert.That(tree.Find<Label>("saved-in").text, Does.Contain(SettingsAt));
        }

        [Test]
        public void ProfilesCanStillBeCreatedWithoutSelectingADefault()
        {
            using var tree = EditorUiFixtures.Host(AgenerelaSettingsPage.CreateView(SettingsAt, Folder + "/OllamaLocal.asset"));
            EditorUiFixtures.Click(tree.Find<Button>("create-profiles"));
            Assert.That(AgenerelaSettingsPage.Find(), Is.Not.Null);
            Assert.That(AgenerelaSettingsPage.Find().DefaultProvider, Is.Null);
            Assert.That(tree.Find<Button>("create-default").style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(tree.Find<VisualElement>("profiles").style.display.value, Is.EqualTo(DisplayStyle.Flex));
        }

        [Test]
        public void InspectorAssignmentsFollowDefaultAndArmsEditedElsewhere()
        {
            var config = ConfigAsset("OllamaLocal");
            var settings = AgenerelaSettingsPage.SetDefault(config, SettingsAt);
            var inspector = (ProviderConfigEditor)UnityEditor.Editor.CreateEditor(config);
            try
            {
                var root = inspector.CreateInspectorGUI();
                Assert.That(root.Find<Label>("usage-default").text, Is.EqualTo("Project default: Assigned"));
                Assert.That(root.Find<Label>("usage-arm-a").text, Is.EqualTo("Evaluation arm A: Not assigned"));
                settings.DefaultProvider = null;
                settings.EvaluationArmA = config;
                settings.EvaluationArmB = config;
                inspector.RefreshUsage();
                Assert.That(root.Find<Label>("usage-default").text, Is.EqualTo("Project default: Not assigned"));
                Assert.That(root.Find<Label>("usage-arm-a").text, Is.EqualTo("Evaluation arm A: Assigned"));
                Assert.That(root.Find<Label>("usage-arm-b").text, Is.EqualTo("Evaluation arm B: Assigned"));
            }
            finally { Object.DestroyImmediate(inspector); }
        }

        [Test]
        public void CreatingADefaultCanBeUndoneWithoutChangingExistingArms()
        {
            var arm = ConfigAsset("Arm");
            var settings = AgenerelaSettingsPage.Set(AgenerelaSettingsPage.Slot.ArmA, arm, SettingsAt);
            Undo.FlushUndoRecordObjects();
            AgenerelaSettingsPage.CreateOllamaDefault(Folder + "/OllamaLocal.asset", SettingsAt);
            Undo.PerformUndo();
            Assert.That(settings.DefaultProvider, Is.Null);
            Assert.That(settings.EvaluationArmA, Is.SameAs(arm));
        }

        // A config saved as an asset, since a saved setting can only refer to one.
        private static OllamaProviderConfig ConfigAsset(string name)
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets", "AgenerelaSettingsPageTests");
            }

            var config = ScriptableObject.CreateInstance<OllamaProviderConfig>();
            AssetDatabase.CreateAsset(config, $"{Folder}/{name}.asset");
            return config;
        }
    }
}
