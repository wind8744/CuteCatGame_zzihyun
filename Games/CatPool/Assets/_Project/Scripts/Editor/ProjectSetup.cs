using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace CatGames.CatPool.Editor
{
    /// <summary>
    /// 프로젝트 초기 구성을 코드로 재현한다: 폴더, 씬 셋과 빌드 등록, 플레이어 설정, 앱 아이콘, 실행 화면의 바탕색.
    /// 메뉴 또는 -executeMethod 로 부르고 여러 번 불러도 결과가 같다. 씬의 내용은 PoolWorldBuilder 가 채운다.
    /// </summary>
    public static class ProjectSetup
    {
        internal const string CompanyName = "CatGames";

        // 홈 화면의 이름은 언어마다 IosSubmission 이 넣는다
        internal const string ProductName = GameName.Product;

        // 가정값이다. 저장소 주인이 정하면 함께 고친다.
        internal const string BundleIdentifier = "com.catgames.catpool";
        internal const string MinimumIosVersion = "15.0";
        internal const string Version = "1.0.0";
        internal const string BuildNumber = "1";
        internal const string StatisticsSetting = "submitAnalytics";
        internal const string BatcherSetting = "m_UseSRPBatcher";

        private const string KeepFileName = ".gitkeep";
        private const int LaunchPictureSize = 64;

        /// <summary>플레이어에 들어가는 씬. Boot 가 0번이다.</summary>
        internal static string[] GameScenes()
        {
            return new[] { PoolPaths.BootScene, PoolPaths.TitleScene, PoolPaths.GameScene, PoolPaths.CaromScene };
        }

        [MenuItem("CatGames/Setup/Apply Project Setup")]
        public static void Apply()
        {
            foreach (string folder in ProjectFolders()) EnsureFolder(PoolPaths.ProjectRoot + "/" + folder);
            foreach (string path in GameScenes()) EnsureScene(path);
            EditorBuildSettings.scenes = Array.ConvertAll(GameScenes(), path => new EditorBuildSettingsScene(path, true));

            ApplyPlayerSettings();
            RemovePostProcessing();
            BatchSprites();
            SyncKeepFiles();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        // 그림마다 한 번씩 그리는 SRP 배처 대신 이어진 같은 아틀라스의 그림을 한 메시로 묶는다. 판 하나의 그림이 백 개가 넘어 배처로는 그리는 횟수의 예산(허브 §17)을 넘는다.
        private static void BatchSprites()
        {
            var pipeline = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(PoolPaths.RenderPipeline));
            Find(pipeline, BatcherSetting).boolValue = false;
            pipeline.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static SerializedObject OpenPlayerSettings()
        {
            return new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        }

        // CLAUDE.md §2 의 구조
        private static string[] ProjectFolders()
        {
            return new[] { "Art", "Audio", "Data", "Localization", "Prefabs", "Scenes" };
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            AssetDatabase.CreateFolder(PoolPaths.ProjectRoot, Path.GetFileName(path));
        }

        // 씬이 없으면 템플릿 씬(카메라 + Global Light 2D)을 복사해 만든다
        private static void EnsureScene(string path)
        {
            if (File.Exists(path)) return;
            if (!AssetDatabase.CopyAsset(PoolPaths.TemplateScene, path)) throw new IOException("씬 생성 실패: " + path);
        }

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleIdentifier);
            PlayerSettings.iOS.targetOSVersionString = MinimumIosVersion;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.iOS.buildNumber = BuildNumber;

            // 시뮬레이터 빌드도 기기와 같은 arm64 다: 애플 실리콘 맥의 시뮬레이터는 x86_64 만 든 앱을 띄우지 못한다
            PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;

            // 제네릭 코드를 나눠 써서 앱을 줄인다 (예산 120 MB, 허브 §17). 하는 일은 같다
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.iOS, Il2CppCodeGeneration.OptimizeSize);

            // 아래 끝까지 끈 손가락이 홈으로 나가지 않고 한 번 더 밀어야 나간다
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.BottomEdge;

            // 세로 고정. 자동 회전의 값도 세로만 남겨, 나중에 방향을 자동으로 바꿔도 가로가 열리지 않게 한다.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            ApplyIcons();
            ApplyLaunchScreen();

            // 기기 통계를 Unity 에 보내지 않는다
            SerializedObject settings = OpenPlayerSettings();
            Find(settings, StatisticsSetting).boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        // iOS 와 맥(해 보는 앱)의 모든 칸에 같은 1024 그림을 건다. 크기마다 줄이는 것은 Unity 가 한다.
        private static void ApplyIcons()
        {
            Texture2D icon = LoadAppPicture(PoolPaths.AppIcon);
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.iOS))
            {
                PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.iOS, kind);
                foreach (PlatformIcon slot in slots) slot.SetTexture(icon, 0);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.iOS, kind, slots);
            }

            var macIcons = new Texture2D[PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application).Length];
            Array.Fill(macIcons, icon);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, macIcons, IconKind.Application);
        }

        // 게임 안에서 그리지 않는 그림이다. 줄이거나 누르지 않고 그대로 Xcode 에 넘긴다.
        private static Texture2D LoadAppPicture(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("그림이 없다. Art/Pipeline/pool 의 pool_build.py 를 돌린다: " + path);
            if (importer.textureType != TextureImporterType.GUI || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = TextureImporterType.GUI;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // 실행 화면은 바탕색뿐이다. 그래도 그림은 건다: 비워 두면 Unity 가 바탕색을 버리고 거의 까만 1×1 그림을 화면 가득 늘린 기본 실행 화면을 넣는다 (뽑은 Xcode 프로젝트에서 확인).
        private static void ApplyLaunchScreen()
        {
            if (!File.Exists(PoolPaths.LaunchPicture)) PaintLaunchPicture();
            Texture2D picture = LoadAppPicture(PoolPaths.LaunchPicture);
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = PoolSceneBuilder.Background;
            PlayerSettings.iOS.SetiPhoneLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            PlayerSettings.iOS.SetLaunchScreenImage(picture, iOSLaunchScreenImageType.iPhonePortraitImage);
            PlayerSettings.iOS.SetLaunchScreenImage(picture, iOSLaunchScreenImageType.iPhoneLandscapeImage);
            PlayerSettings.iOS.SetLaunchScreenImage(picture, iOSLaunchScreenImageType.iPadImage);

            SerializedObject settings = OpenPlayerSettings();
            Find(settings, "iOSLaunchScreenBackgroundColor").colorValue = PoolSceneBuilder.Background;
            Find(settings, "iOSLaunchScreeniPadBackgroundColor").colorValue = PoolSceneBuilder.Background;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PaintLaunchPicture()
        {
            var picture = new Texture2D(LaunchPictureSize, LaunchPictureSize, TextureFormat.RGB24, false);
            var pixels = new Color32[LaunchPictureSize * LaunchPictureSize];
            Array.Fill(pixels, (Color32)PoolSceneBuilder.Background);
            picture.SetPixels32(pixels);
            File.WriteAllBytes(PoolPaths.LaunchPicture, picture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(PoolPaths.LaunchPicture);
        }

        // 후처리를 쓰지 않는다. 렌더러가 후처리 자료를 물고 있으면 빌드에서 빠진 Bloom 셰이더를 프레임마다 찾다 로그를 남긴다.
        private static void RemovePostProcessing()
        {
            var renderer = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(PoolPaths.Renderer2D));
            Find(renderer, "m_PostProcessData").objectReferenceValue = null;
            renderer.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty Find(SerializedObject target, string name)
        {
            return target.FindProperty(name) ?? throw new InvalidOperationException("설정에 칸이 없다. Unity 가 바뀌었는지 본다: " + name);
        }

        // 빈 폴더는 .gitkeep 으로 git 에 남기고, 내용이 생긴 폴더에서는 지운다 (Unity 는 점으로 시작하는 파일을 무시한다)
        internal static void SyncKeepFiles()
        {
            foreach (string folder in ProjectFolders())
            {
                string path = PoolPaths.ProjectRoot + "/" + folder;
                string keepFile = Path.Combine(path, KeepFileName);
                bool hasContent = Array.Exists(Directory.GetFileSystemEntries(path), entry => Path.GetFileName(entry) != KeepFileName);
                if (hasContent) File.Delete(keepFile);
                else if (!File.Exists(keepFile)) File.WriteAllText(keepFile, string.Empty);
            }
        }
    }
}
