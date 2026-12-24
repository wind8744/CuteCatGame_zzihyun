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
            Assert.AreEqual("1.0.0", PlayerSettings.bundleVersion);
            StringAssert.IsMatch("^[1-9][0-9]*$", PlayerSettings.iOS.buildNumber);
            Assert.AreEqual(AppleMobileArchitectureSimulator.ARM64, PlayerSettings.iOS.simulatorSdkArchitecture, "시뮬레이터 빌드가 애플 실리콘 맥에서 안 뜬다");
            Assert.AreEqual(UnityEngine.iOS.SystemGestureDeferMode.BottomEdge, PlayerSettings.iOS.deferSystemGesturesMode, "아래로 당기다 홈으로 나간다");
            Assert.IsFalse(ProjectSetup.OpenPlayerSettings().FindProperty(ProjectSetup.StatisticsSetting).boolValue);
        }

        [Test]
        public void Icon_EveryIosSlot_IsTheOpaqueStoreIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(GolfPaths.AppIcon);
            var importer = (TextureImporter)AssetImporter.GetAtPath(GolfPaths.AppIcon);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            Assert.AreEqual(new Vector2Int(1024, 1024), new Vector2Int(width, height));
            Assert.IsFalse(importer.DoesSourceTextureHaveAlpha(), "아이콘에 투명한 자리가 있으면 안 된다");

            PlatformIconKind[] kinds = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.iOS);
            Assert.IsNotEmpty(kinds);
            foreach (PlatformIconKind kind in kinds)
            {
                foreach (PlatformIcon slot in PlayerSettings.GetPlatformIcons(NamedBuildTarget.iOS, kind))
                {
                    Assert.AreSame(icon, slot.GetTexture(0), kind + " " + slot.width);
                }
            }
        }

        /// <summary>맥에서 해 보는 앱도 같은 아이콘이다. 걸지 않으면 아이콘 없는 앱이 된다.</summary>
        [Test]
        public void Icon_EveryMacSlot_IsTheStoreIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(GolfPaths.AppIcon);

            Texture2D[] slots = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Application);
            Assert.IsNotEmpty(slots);
            foreach (Texture2D slot in slots) Assert.AreSame(icon, slot);
        }

        [Test]
        public void LaunchScreen_IsTheMarkOnTheTitleColorWithoutUnitySplash()
        {
            Assert.IsFalse(PlayerSettings.SplashScreen.show);
            Assert.IsFalse(PlayerSettings.SplashScreen.showUnityLogo);

            SerializedObject settings = ProjectSetup.OpenPlayerSettings();
            foreach (string type in new[] { "iOSLaunchScreenType", "iOSLaunchScreeniPadType" })
            {
                Assert.AreEqual((int)iOSLaunchScreenType.ImageAndBackgroundRelative, settings.FindProperty(type).intValue, type);
            }

            var mark = AssetDatabase.LoadAssetAtPath<Texture2D>(GolfPaths.LaunchMark);
            Assert.IsNotNull(mark);
            foreach (string picture in new[] { "iOSLaunchScreenPortrait", "iOSLaunchScreeniPadImage" })
            {
                Assert.AreSame(mark, settings.FindProperty(picture).objectReferenceValue, picture);
            }

            foreach (string color in new[] { "iOSLaunchScreenBackgroundColor", "iOSLaunchScreeniPadBackgroundColor" })
            {
                Assert.AreEqual((Color32)GolfSceneBuilder.Background, (Color32)settings.FindProperty(color).colorValue, color);
            }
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
