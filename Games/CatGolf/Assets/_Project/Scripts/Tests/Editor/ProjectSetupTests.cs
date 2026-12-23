using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Editor;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>ProjectSetup 과 GolfDataBuilder 가 맞춰 둔 값이 그대로인지 본다. 틀리면 설정이 아니라 빌더를 고치고 다시 돌린다.</summary>
    public sealed class ProjectSetupTests
    {
        [Test]
        public void BuildScenes_AreBootTitleAndGame()
        {
            CollectionAssert.AreEqual(new[] { GolfPaths.BootScene, GolfPaths.TitleScene, GolfPaths.GameScene }, EditorBuildSettings.scenes.Select(scene => scene.path));
            Assert.IsTrue(EditorBuildSettings.scenes.All(scene => scene.enabled && File.Exists(scene.path)));
        }

        [Test]
        public void PlayerSettings_ForIos_ArePortraitAndNamed()
        {
            Assert.AreEqual(UIOrientation.Portrait, PlayerSettings.defaultInterfaceOrientation);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToLandscapeLeft);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToLandscapeRight);
            Assert.AreEqual("15.0", PlayerSettings.iOS.targetOSVersionString);
            Assert.AreEqual(iOSTargetDevice.iPhoneAndiPad, PlayerSettings.iOS.targetDevice);
            Assert.AreEqual("com.catgames.catgolf", PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS));
            Assert.AreEqual(GameName.Korean, PlayerSettings.productName);
            Assert.IsFalse(PlayerSettings.SplashScreen.show);
            Assert.IsFalse(ProjectSetup.OpenPlayerSettings().FindProperty(ProjectSetup.StatisticsSetting).boolValue);
        }

        [Test]
        public void TemplateFolders_AreMovedIntoProject()
        {
            Assert.IsFalse(AssetDatabase.IsValidFolder("Assets/Settings"));
            Assert.IsFalse(AssetDatabase.IsValidFolder("Assets/Scenes"));
            Assert.IsTrue(File.Exists(GolfPaths.TemplateScene), "새 씬의 바탕이 없다: " + GolfPaths.TemplateScene);
        }

        [Test]
        public void Renderer_PostProcessing_IsNotLoaded()
        {
            var renderer = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(GolfPaths.Renderer2D));
            Assert.IsNull(renderer.FindProperty("m_PostProcessData").objectReferenceValue);
        }

        [Test]
        public void ShotTuningAsset_HasTheValuesOfTheText()
        {
            ShotTuning expected = ShotTuningText.Parse(File.ReadAllText(GolfPaths.ShotTuningText));
            ShotTuning actual = AssetDatabase.LoadAssetAtPath<ShotTuningAsset>(GolfPaths.ShotTuning).ToTuning();

            foreach (PropertyInfo property in typeof(ShotTuning).GetProperties())
            {
                Assert.AreEqual(property.GetValue(expected), property.GetValue(actual), property.Name + ". 글을 고쳤으면 Build Golf Data 를 다시 돌린다");
            }
        }

        [Test]
        public void FeelSettingsAsset_HasTheValuesOfTheCode()
        {
            var defaults = ScriptableObject.CreateInstance<FeelSettingsAsset>();
            string expected = EditorJsonUtility.ToJson(defaults);
            Object.DestroyImmediate(defaults);
            var asset = AssetDatabase.LoadAssetAtPath<FeelSettingsAsset>(GolfPaths.FeelSettings);

            Assert.AreEqual(expected.Replace("\"m_Name\":\"\"", "\"m_Name\":\"" + asset.name + "\""), EditorJsonUtility.ToJson(asset), "GolfWorldBuilder 를 다시 돌린다");
        }
    }
}
