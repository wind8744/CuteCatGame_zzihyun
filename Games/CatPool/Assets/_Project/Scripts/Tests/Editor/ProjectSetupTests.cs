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
        public void BuildScenes_AreBootTitleGameAndCarom()
        {
            CollectionAssert.AreEqual(new[] { PoolPaths.BootScene, PoolPaths.TitleScene, PoolPaths.GameScene, PoolPaths.CaromScene }, EditorBuildSettings.scenes.Select(scene => scene.path));
            Assert.IsTrue(EditorBuildSettings.scenes.All(scene => scene.enabled && File.Exists(scene.path)));
        }

        /// <summary>배처를 켜면 그림마다 한 번씩 그려 예산을 넘는다. 횟수는 PerformanceTests 가 잰다.</summary>
        [Test]
        public void Pipeline_BatchesSpritesOfOneAtlas()
        {
            var pipeline = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(PoolPaths.RenderPipeline));
            Assert.IsFalse(pipeline.FindProperty(ProjectSetup.BatcherSetting).boolValue);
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
            Assert.AreEqual(Il2CppCodeGeneration.OptimizeSize, PlayerSettings.GetIl2CppCodeGeneration(NamedBuildTarget.iOS), "앱이 120 MB 를 넘는다");
            Assert.IsFalse(ProjectSetup.OpenPlayerSettings().FindProperty(ProjectSetup.StatisticsSetting).boolValue);
        }

        [Test]
        public void Icon_EveryIosSlot_IsTheOpaqueStoreIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(PoolPaths.AppIcon);
            var importer = (TextureImporter)AssetImporter.GetAtPath(PoolPaths.AppIcon);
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
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(PoolPaths.AppIcon);

            Texture2D[] slots = PlayerSettings.GetIcons(NamedBuildTarget.Standalone, IconKind.Application);
            Assert.IsNotEmpty(slots);
            foreach (Texture2D slot in slots) Assert.AreSame(icon, slot);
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

            // 칸이 비면 Unity 가 바탕색 대신 거의 까만 기본 그림을 넣는다
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(PoolPaths.LaunchPicture);
            Assert.IsNotNull(picture);
            foreach (string slot in new[] { "iOSLaunchScreenPortrait", "iOSLaunchScreenLandscape", "iOSLaunchScreeniPadImage" })
            {
                Assert.AreSame(picture, settings.FindProperty(slot).objectReferenceValue, slot);
            }

            var painted = new Texture2D(1, 1);
            painted.LoadImage(System.IO.File.ReadAllBytes(PoolPaths.LaunchPicture));
            foreach (Color32 pixel in painted.GetPixels32()) Assert.AreEqual((Color32)PoolSceneBuilder.Background, pixel);
            Object.DestroyImmediate(painted);
        }

        [Test]
        public void Renderer_PostProcessing_IsNotLoaded()
        {
            var renderer = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(PoolPaths.Renderer2D));
            Assert.IsNull(renderer.FindProperty("m_PostProcessData").objectReferenceValue);
        }
    }
}
