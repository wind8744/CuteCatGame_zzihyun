using TMPro;
using UnityEditor;
using UnityEngine;

namespace CatGames.CatVillage.Editor
{
    /// <summary>
    /// TextMesh Pro 필수 리소스를 프로젝트에 가져온다. 가져오기가 비동기로 끝나므로
    /// 명령줄에서는 -quit 없이 실행하고, 끝나면 이 스크립트가 에디터를 종료한다.
    /// </summary>
    public static class TmpEssentialsImporter
    {
        private const string SettingsAssetPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const double TimeoutSeconds = 180d;

        [MenuItem("CatGames/Setup/Import TMP Essentials")]
        public static void Import()
        {
            if (IsImported())
            {
                Debug.Log("[TmpEssentialsImporter] already imported");
                return;
            }

            TMP_PackageResourceImporter.ImportResources(true, false, false);
        }

        /// <summary>-executeMethod 진입점.</summary>
        public static void ImportFromCommandLine()
        {
            if (IsImported())
            {
                Debug.Log("[TmpEssentialsImporter] already imported");
                EditorApplication.Exit(0);
                return;
            }

            double deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
            EditorApplication.update += () =>
            {
                if (IsImported())
                {
                    AssetDatabase.SaveAssets();
                    Debug.Log("[TmpEssentialsImporter] done");
                    EditorApplication.Exit(0);
                }
                else if (EditorApplication.timeSinceStartup > deadline)
                {
                    Debug.LogError("[TmpEssentialsImporter] timed out");
                    EditorApplication.Exit(1);
                }
            };

            TMP_PackageResourceImporter.ImportResources(true, false, false);
        }

        private static bool IsImported()
        {
            return AssetDatabase.LoadMainAssetAtPath(SettingsAssetPath) != null;
        }
    }
}
