using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// 프로젝트 초기 구성을 코드로 재현한다: 폴더, 템플릿 설정의 자리, 씬 셋과 빌드 등록, 플레이어 설정.
    /// 메뉴 또는 -executeMethod 로 부르고 여러 번 불러도 결과가 같다. 씬의 내용은 MakjaWorldBuilder 가 채운다.
    /// </summary>
    public static class ProjectSetup
    {
        internal const string CompanyName = "CatGames";

        // PlayerSettings.iOS.applicationDisplayName 은 productName 의 별명이라 따로 둘 수 없다 (실측). 홈 화면의 이름은 언어마다 IosSubmission 이 넣는다.
        // 폴더와 식별자는 CatMakja 그대로다 (허브 머리말).
        internal const string ProductName = GameName.Korean;

        // 스토어에 보이는 버전. 같은 버전을 다시 올릴 때는 빌드 번호만 하나 올린다.
        internal const string Version = "1.0.0";
        internal const string BuildNumber = "1";

        // 가정값 (허브 §15, M1 "가정과 정한 것"). 저장소 주인이 정하면 함께 고친다.
        internal const string BundleIdentifier = "com.catgames.catmakja";
        internal const string MinimumIosVersion = "15.0";

        // 실행 화면의 그림이 차지하는 폭 (화면의 %)
        private const float LaunchMarkPercent = 46f;

        private const string TemplateSettingsFolder = "Assets/Settings";
        private const string TemplateScenesFolder = "Assets/Scenes";
        internal const string StatisticsSetting = "submitAnalytics";

        // IL2CPP 가 뽑은 C++ 의 a·b+c 를 FMA 로 합치지 않는다 (M2 §3.2). 합쳐지면 같은 입력에서도 빌드·기기마다 시뮬이 갈린다.
        internal const string Il2CppArguments = "--compiler-flags=-ffp-contract=off";
        private const string KeepFileName = ".gitkeep";

        /// <summary>플레이어에 들어가는 씬. Boot 가 0번이다. IosBuild 가 이 목록만 넘긴다.</summary>
        internal static string[] GameScenes()
        {
            return new[] { MakjaPaths.BootScene, MakjaPaths.TitleScene, MakjaPaths.GameScene };
        }

        [MenuItem("CatGames/Setup/Apply Project Setup")]
        public static void Apply()
        {
            EnsureFolders();
            MoveTemplateSettings();
            foreach (string path in GameScenes())
            {
                EnsureScene(path);
            }

            RegisterBuildScenes();
            if (AssetDatabase.IsValidFolder(TemplateScenesFolder))
            {
                AssetDatabase.DeleteAsset(TemplateScenesFolder);
            }

            ApplyPlayerSettings();
            RemovePostProcessing();
            SyncKeepFiles();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        /// <summary>씬이 없으면 템플릿 씬(카메라 + Global Light 2D)을 복사해 만든다.</summary>
        internal static void EnsureScene(string path)
        {
            if (File.Exists(path)) return;
            if (!AssetDatabase.CopyAsset(MakjaPaths.TemplateScene, path))
            {
                throw new IOException("씬 생성 실패: " + path + ". CatGames > Setup > Apply Project Setup 을 먼저 돌린다");
            }
        }

        /// <summary>
        /// 빌드 목록을 Boot, Title, Game 순서로 맞춘다. 임시 판(ProtoMatch)은 PlayMode 테스트가 이름으로 불러오도록 맨 뒤에 남긴다
        /// (플레이어 빌드에는 IosBuild 가 앞의 셋만 넘겨 들어가지 않는다).
        /// </summary>
        internal static void RegisterBuildScenes()
        {
            string[] game = GameScenes();
            bool hasProto = File.Exists(MakjaPaths.ProtoScene);
            var scenes = new EditorBuildSettingsScene[game.Length + (hasProto ? 1 : 0)];
            for (int i = 0; i < game.Length; i++)
            {
                scenes[i] = new EditorBuildSettingsScene(game[i], true);
            }

            if (hasProto) scenes[game.Length] = new EditorBuildSettingsScene(MakjaPaths.ProtoScene, true);
            EditorBuildSettings.scenes = scenes;
        }

        // CLAUDE.md §2 의 구조. 그림과 소리는 S3 부터 들어온다.
        private static string[] ProjectFolders()
        {
            return new[]
            {
                "Art/Sprites", "Art/Fonts",
                "Audio/BGM", "Audio/SFX",
                "Data",
                "Localization",
                "Prefabs",
                "Scenes",
            };
        }

        private static void EnsureFolders()
        {
            foreach (string folder in ProjectFolders())
            {
                MakjaDataBuilder.EnsureFolder(MakjaPaths.ProjectRoot + "/" + folder);
            }
        }

        // 빈 폴더는 .gitkeep 으로 git 에 남기고, 내용이 생긴 폴더에서는 지운다 (Unity 는 점으로 시작하는 파일을 무시한다).
        internal static void SyncKeepFiles()
        {
            foreach (string folder in ProjectFolders())
            {
                string path = MakjaPaths.ProjectRoot + "/" + folder;
                string keepFile = Path.Combine(path, KeepFileName);
                bool hasContent = Array.Exists(Directory.GetFileSystemEntries(path), entry => Path.GetFileName(entry) != KeepFileName);
                if (hasContent)
                {
                    File.Delete(keepFile);
                }
                else if (!File.Exists(keepFile))
                {
                    File.WriteAllText(keepFile, string.Empty);
                }
            }
        }

        private static void MoveTemplateSettings()
        {
            if (!AssetDatabase.IsValidFolder(TemplateSettingsFolder) || AssetDatabase.IsValidFolder(MakjaPaths.SettingsFolder)) return;

            // 에디터 API 로 옮겨야 GUID 가 유지되어 GraphicsSettings 등의 참조가 깨지지 않는다.
            string error = AssetDatabase.MoveAsset(TemplateSettingsFolder, MakjaPaths.SettingsFolder);
            if (!string.IsNullOrEmpty(error)) throw new IOException("Settings 폴더 이동 실패: " + error);
        }

        // 후처리를 쓰지 않는다 (카메라 넷 다 꺼져 있다). 렌더러가 후처리 자료를 물고 있으면 빌드에서 빠진 Bloom 셰이더를 프레임마다 찾다 로그를 남긴다.
        private static void RemovePostProcessing()
        {
            var renderer = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(MakjaPaths.Renderer2D));
            SerializedProperty data = renderer.FindProperty("m_PostProcessData");
            if (data == null) throw new InvalidOperationException("2D 렌더러에 후처리 자료의 칸이 없다. URP 가 바뀌었는지 본다: " + MakjaPaths.Renderer2D);
            data.objectReferenceValue = null;
            renderer.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleIdentifier);
            PlayerSettings.iOS.targetOSVersionString = MinimumIosVersion;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;

            // 스틱과 밀치기 단추가 화면 아래에 있어 엄지가 자주 닿는다. 아래 가장자리의 시스템 제스처(홈으로 쓸기)를 한 번 미룬다.
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.BottomEdge;

            // 세로 고정 (허브 §6.1). 자동 회전의 값도 세로만 남겨, 나중에 방향을 자동으로 바꿔도 가로가 열리지 않게 한다.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            PlayerSettings.bundleVersion = Version;
            PlayerSettings.iOS.buildNumber = BuildNumber;
            PlayerSettings.SetAdditionalIl2CppArgs(Il2CppArguments);
            ApplyIcons();
            ApplyLaunchScreen();
            TurnOffStatistics();
        }

        // iOS 의 모든 칸에 같은 1024 그림을 건다. 크기마다 줄이는 것은 Unity 가 한다.
        private static void ApplyIcons()
        {
            Texture2D icon = LoadAppPicture(MakjaPaths.AppIcon);
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.iOS))
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.iOS, kind);
                foreach (PlatformIcon slot in icons) slot.SetTexture(icon, 0);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.iOS, kind, icons);
            }
        }

        // 타이틀과 같은 크림색 바탕에 아이콘의 두 얼굴. 실행 화면은 언어를 따라 바뀌지 않아 이름 로고를 넣지 않는다.
        private static void ApplyLaunchScreen()
        {
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = UiPalette.Cream;

            Texture2D mark = LoadAppPicture(MakjaPaths.LaunchMark);
            PlayerSettings.iOS.SetiPhoneLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            PlayerSettings.iOS.SetLaunchScreenImage(mark, iOSLaunchScreenImageType.iPhonePortraitImage);
            PlayerSettings.iOS.SetLaunchScreenImage(mark, iOSLaunchScreenImageType.iPhoneLandscapeImage);
            PlayerSettings.iOS.SetLaunchScreenImage(mark, iOSLaunchScreenImageType.iPadImage);

            SerializedObject settings = OpenPlayerSettings();
            FindSetting(settings, "iOSLaunchScreenBackgroundColor").colorValue = UiPalette.Cream;
            FindSetting(settings, "iOSLaunchScreeniPadBackgroundColor").colorValue = UiPalette.Cream;
            FindSetting(settings, "iOSLaunchScreenFillPct").floatValue = LaunchMarkPercent;
            FindSetting(settings, "iOSLaunchScreeniPadFillPct").floatValue = LaunchMarkPercent;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        // 기기 통계를 Unity 에 보내는 설정. 앱은 아무것도 보내지 않는다 (NetworkFenceTests).
        private static void TurnOffStatistics()
        {
            SerializedObject settings = OpenPlayerSettings();
            FindSetting(settings, StatisticsSetting).boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static SerializedObject OpenPlayerSettings()
        {
            return new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        }

        private static SerializedProperty FindSetting(SerializedObject settings, string name)
        {
            return settings.FindProperty(name) ?? throw new InvalidOperationException("플레이어 설정에 칸이 없다. Unity 가 바뀌었는지 본다: " + name);
        }

        // 화면에 그리지 않는 그림이다. 줄이거나 누르지 않고 그대로 Xcode 에 넘긴다.
        private static Texture2D LoadAppPicture(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("그림이 없다. Art/Pipeline/makja 의 art_build.py App 을 돌린다: " + path);
            if (importer.textureType != TextureImporterType.GUI || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureType = TextureImporterType.GUI;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            return MakjaDataBuilder.LoadRequired<Texture2D>(path);
        }
    }
}
