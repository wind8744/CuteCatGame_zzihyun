using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// 프로젝트 초기 구성을 코드로 재현한다. 메뉴 또는 -executeMethod 로 실행하며, 여러 번 실행해도 결과가 같다.
    /// </summary>
    public static class ProjectSetup
    {
        private const string ProjectRoot = "Assets/_Project";
        private const string ScenesFolder = ProjectRoot + "/Scenes";
        private const string TemplateSettingsFolder = "Assets/Settings";
        private const string TemplateScenesFolder = "Assets/Scenes";
        private const string TemplateScene = TemplateScenesFolder + "/SampleScene.unity";

        // 임시 값. Docs/CatVillage.md §8 의 가정이 확정되면 함께 고친다.
        private const string CompanyName = "CatGames";
        private const string ProductName = "Cat Village";
        private const string BundleIdentifier = "com.catgames.catvillage";
        private const string MinimumIosVersion = "15.0";

        [MenuItem("CatGames/Setup/Apply Project Setup")]
        public static void Apply()
        {
            EnsureFolders();
            MoveTemplateSettings();
            EnsureScenes();
            ApplyPlayerSettings();
            SyncGitKeepFiles();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ProjectSetup] done");
        }

        private static void EnsureFolders()
        {
            foreach (string folder in GetProjectFolders())
            {
                EnsureFolder(ProjectRoot + "/" + folder);
            }
        }

        // CLAUDE.md §2 의 구조.
        private static string[] GetProjectFolders()
        {
            return new[]
            {
                "Art/Sprites", "Art/Animations", "Art/Materials", "Art/Fonts", "Art/VFX", "Art/Tiles",
                "Audio/BGM", "Audio/SFX",
                "Data",
                "Prefabs/Gameplay", "Prefabs/UI", "Prefabs/Environment",
                "Scenes",
                "Scripts/Runtime/Core", "Scripts/Runtime/Gameplay", "Scripts/Runtime/UI", "Scripts/Runtime/Data",
            };
        }

        // 빈 폴더는 .gitkeep 으로 git 에 남기고, 내용이 생긴 폴더에서는 지운다 (Unity 는 점으로 시작하는 파일을 무시한다).
        internal static void SyncGitKeepFiles()
        {
            foreach (string folder in GetProjectFolders())
            {
                string path = ProjectRoot + "/" + folder;
                string keepFile = Path.Combine(path, ".gitkeep");
                bool hasContent = false;

                foreach (string entry in Directory.GetFileSystemEntries(path))
                {
                    if (Path.GetFileName(entry) != ".gitkeep")
                    {
                        hasContent = true;
                        break;
                    }
                }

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

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void MoveTemplateSettings()
        {
            string target = ProjectRoot + "/Settings";
            if (!AssetDatabase.IsValidFolder(TemplateSettingsFolder) || AssetDatabase.IsValidFolder(target)) return;

            // 에디터 API 로 옮겨야 GUID 가 유지되어 GraphicsSettings 등의 참조가 깨지지 않는다.
            string error = AssetDatabase.MoveAsset(TemplateSettingsFolder, target);
            if (!string.IsNullOrEmpty(error))
            {
                throw new IOException("Settings 폴더 이동 실패: " + error);
            }
        }

        private static void EnsureScenes()
        {
            string[] sceneNames = { "Boot", "Title", "Game" };
            var buildScenes = new EditorBuildSettingsScene[sceneNames.Length];

            for (int i = 0; i < sceneNames.Length; i++)
            {
                string path = ScenesFolder + "/" + sceneNames[i] + ".unity";
                if (!File.Exists(path))
                {
                    // 템플릿 씬(카메라 + Global Light 2D)을 복사해 2D 조명 구성을 그대로 가져온다.
                    if (!File.Exists(TemplateScene) || !AssetDatabase.CopyAsset(TemplateScene, path))
                    {
                        throw new IOException("씬 생성 실패: " + path);
                    }
                }

                buildScenes[i] = new EditorBuildSettingsScene(path, true);
            }

            // Boot 가 항상 0번이다.
            EditorBuildSettings.scenes = buildScenes;

            if (AssetDatabase.IsValidFolder(TemplateScenesFolder))
            {
                AssetDatabase.DeleteAsset(TemplateScenesFolder);
            }
        }

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleIdentifier);

            PlayerSettings.iOS.targetOSVersionString = MinimumIosVersion;
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;

            // 아래 가장자리의 시스템 제스처(홈으로 쓸기)를 한 번 미룬다 (M10d S6a): 조이스틱과 조작 뭉치가 화면 아래에 있어 엄지가 자주 닿는다.
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.BottomEdge;

            // 가로 고정 (Docs/CatVillage.md §8).
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        }
    }
}
