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

        // 홈 화면의 이름이기도 하다 (PlayerSettings.iOS.applicationDisplayName 은 productName 의 별명이라 따로 둘 수 없다. 실측).
        // 폴더와 식별자는 CatMakja 그대로다 (허브 머리말). 영어 기기의 이름은 영어 이름이 정해지면 따로 넣는다 (M1 S8).
        internal const string ProductName = "뚫냥막냥";

        // 가정값 (허브 §15, M1 "가정과 정한 것"). 저장소 주인이 정하면 함께 고친다.
        internal const string BundleIdentifier = "com.catgames.catmakja";
        internal const string MinimumIosVersion = "15.0";

        private const string TemplateSettingsFolder = "Assets/Settings";
        private const string TemplateScenesFolder = "Assets/Scenes";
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
        }
    }
}
