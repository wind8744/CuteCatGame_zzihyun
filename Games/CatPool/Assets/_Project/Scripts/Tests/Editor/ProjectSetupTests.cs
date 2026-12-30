using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using CatGames.CatPool.Editor;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>ProjectSetup 이 맞춰 둔 값이 그대로인지 본다. 틀리면 설정이 아니라 빌더를 고치고 다시 돌린다.</summary>
    public sealed class ProjectSetupTests
    {
        [Test]
        public void BuildScenes_AreBootTitleAndGame()
        {
            CollectionAssert.AreEqual(new[] { PoolPaths.BootScene, PoolPaths.TitleScene, PoolPaths.GameScene }, EditorBuildSettings.scenes.Select(scene => scene.path));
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
            Assert.AreEqual("com.catgames.catpool", PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS));
            Assert.AreEqual("CatGames", PlayerSettings.companyName);
            Assert.AreEqual(GameName.Product, PlayerSettings.productName);
            StringAssert.IsMatch("^[1-9][0-9]*$", PlayerSettings.iOS.buildNumber);
            Assert.AreEqual(AppleMobileArchitectureSimulator.ARM64, PlayerSettings.iOS.simulatorSdkArchitecture, "시뮬레이터 빌드가 애플 실리콘 맥에서 안 뜬다");
            Assert.AreEqual(UnityEngine.iOS.SystemGestureDeferMode.BottomEdge, PlayerSettings.iOS.deferSystemGesturesMode, "아래로 끌다 홈으로 나간다");
            Assert.IsFalse(ProjectSetup.OpenPlayerSettings().FindProperty(ProjectSetup.StatisticsSetting).boolValue);
        }

        [Test]
        public void LaunchScreen_IsTheTitleColorWithoutUnitySplash()
        {
            Assert.IsFalse(PlayerSettings.SplashScreen.show);
            Assert.IsFalse(PlayerSettings.SplashScreen.showUnityLogo);
            SerializedObject settings = ProjectSetup.OpenPlayerSettings();
            foreach (string color in new[] { "iOSLaunchScreenBackgroundColor", "iOSLaunchScreeniPadBackgroundColor" })
            {
                Assert.AreEqual((Color32)PoolSceneBuilder.Background, (Color32)settings.FindProperty(color).colorValue, color);
            }
        }

        [Test]
        public void Renderer_PostProcessing_IsNotLoaded()
        {
            var renderer = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(PoolPaths.Renderer2D));
            Assert.IsNull(renderer.FindProperty("m_PostProcessData").objectReferenceValue);
        }
    }
}
