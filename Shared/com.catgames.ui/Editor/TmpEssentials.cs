using System;
using UnityEditor;
using CatGames.Core;
using TMPro;

namespace CatGames.UI.Editor
{
    /// <summary>
    /// TextMesh Pro 필수 리소스를 프로젝트에 한 번 가져온다. 가져오기가 비동기라 명령줄에서는 -quit 없이
    /// `-executeMethod CatGames.UI.Editor.TmpEssentials.ImportFromCommandLine` 으로 부르고, 끝나면 스스로 에디터를 끈다.
    /// </summary>
    public static class TmpEssentials
    {
        private const string SettingsAssetPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string HangulField = "m_UseModernHangulLineBreakingRules";
        private const double TimeoutSeconds = 180d;

        /// <summary>이미 들어와 있으면 true.</summary>
        public static bool IsImported => AssetDatabase.LoadMainAssetAtPath(SettingsAssetPath) != null;

        /// <summary>없으면 가져오기를 시작한다. 바로 끝나지 않는다.</summary>
        public static void Import()
        {
            if (!IsImported) TMP_PackageResourceImporter.ImportResources(true, false, false);
        }

        /// <summary>한국어의 줄을 띄어쓰기에서만 바꾼다. 처음 값은 낱말 가운데서도 끊는다.</summary>
        public static void BreakHangulAtSpaces()
        {
            if (!IsImported) throw new InvalidOperationException("TMP 필수 리소스가 없다. TmpEssentials.ImportFromCommandLine 을 먼저 돌린다");
            var settings = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(SettingsAssetPath));
            SerializedProperty rule = settings.FindProperty(HangulField) ?? throw new InvalidOperationException("TMP 설정에 칸이 없다: " + HangulField);
            rule.boolValue = true;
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
                CatLog.Error("[TmpEssentials] 시간이 넘었다");
                EditorApplication.Exit(1);
            }
        }
    }
}
