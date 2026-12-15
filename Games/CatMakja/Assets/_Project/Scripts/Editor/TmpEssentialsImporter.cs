using System;
using UnityEditor;
using UnityEngine;
using TMPro;

namespace CatGames.CatMakja.Editor
{
    /// <summary>
    /// TextMesh Pro 필수 리소스를 프로젝트에 한 번 가져온다. 가져오기가 비동기라 명령줄에서는 -quit 없이 실행하고, 끝나면 스스로 에디터를 끈다.
    /// </summary>
    public static class TmpEssentialsImporter
    {
        private const string SettingsAssetPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const double TimeoutSeconds = 180d;

        /// <summary>이미 들어와 있으면 true.</summary>
        public static bool IsImported => AssetDatabase.LoadMainAssetAtPath(SettingsAssetPath) != null;

        [MenuItem("CatGames/Setup/Import TMP Essentials")]
        public static void Import()
        {
            if (IsImported) return;
            TMP_PackageResourceImporter.ImportResources(true, false, false);
        }

        /// <summary>한국어의 줄을 띄어쓰기에서만 바꾼다. 처음 값은 낱말 가운데서도 끊는다.</summary>
        public static void BreakHangulAtSpaces()
        {
            var settings = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(SettingsAssetPath));
            SceneKit.Find(settings, "m_UseModernHangulLineBreakingRules").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>-executeMethod 진입점.</summary>
        public static void ImportFromCommandLine()
        {
            double deadline = EditorApplication.timeSinceStartup + TimeoutSeconds;
            EditorApplication.update += () => ExitWhenDone(deadline);
            Import();
        }

        private static void ExitWhenDone(double deadline)
        {
            if (IsImported)
            {
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            else if (EditorApplication.timeSinceStartup > deadline)
            {
                Debug.LogError("[TmpEssentialsImporter] 시간이 넘었다");
                EditorApplication.Exit(1);
            }
        }
    }
}
