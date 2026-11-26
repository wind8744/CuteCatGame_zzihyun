using System;
using UnityEditor;
using UnityEngine;

namespace CatGames.Cats.Editor
{
    /// <summary>Docs/cat-roster.md 에 등록된 고양이를 패키지의 에셋(SO_Cat_&lt;Id&gt;)으로 만든다. 로스터에 고양이를 더하면 여기의 표에도 더하고 다시 실행한다. 같은 경로를 덮어쓴다.</summary>
    public static class CatRosterBuilder
    {
        public const string RosterFolder = "Packages/com.catgames.cats/Runtime/Roster";

        private const string RosterParentFolder = "Packages/com.catgames.cats/Runtime";
        private const string RosterFolderName = "Roster";
        private const string AssetNamePrefix = "SO_Cat_";
        private const string AssetExtension = ".asset";

        // CatDefinition 의 직렬화 필드 이름. 런타임의 선언과 글자 단위로 같아야 한다.
        private const string IdField = "_id";
        private const string DisplayNameField = "_displayName";
        private const string CoatColorField = "_coatColor";
        private const string PatchColorsField = "_patchColors";
        private const string PersonalityTagsField = "_personalityTags";

        [MenuItem("CatGames/Cats/Rebuild Roster Definitions (overwrites)")]
        public static void Build()
        {
            EnsureRosterFolder();

            CatSpec[] roster = CreateRoster();
            for (int i = 0; i < roster.Length; i++)
            {
                WriteAsset(roster[i]);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>그 고양이의 에셋 경로 (RosterFolder + "/SO_Cat_" + catId + ".asset").</summary>
        public static string GetAssetPath(string catId)
        {
            return RosterFolder + "/" + AssetNamePrefix + catId + AssetExtension;
        }

        // 표가 모든 에셋 값의 원본이다. 이름·표기·성격은 로스터 문서를 옮긴 것이고,
        // 털 색의 수치는 로스터의 외형 낱말(흰색, 삼색, 검은색)에 맞춰 여기서 정한 값이다.
        private static CatSpec[] CreateRoster()
        {
            var white = new Color32(255, 250, 240, 255);
            var orange = new Color32(232, 150, 70, 255);
            var darkPatch = new Color32(64, 52, 50, 255);
            var black = new Color32(52, 48, 56, 255);

            return new[]
            {
                new CatSpec("Mochi", "모찌", white, new Color32[0], new[] { "느긋", "식탐" }),
                new CatSpec("Nabi", "나비", white, new[] { orange, darkPatch }, new[] { "호기심", "장난" }),
                new CatSpec("Kkami", "까미", black, new Color32[0], new[] { "쿨함", "츤데레" }),
            };
        }

        private static void EnsureRosterFolder()
        {
            if (AssetDatabase.IsValidFolder(RosterFolder))
            {
                return;
            }

            string guid = AssetDatabase.CreateFolder(RosterParentFolder, RosterFolderName);
            if (string.IsNullOrEmpty(guid))
            {
                throw new InvalidOperationException("폴더를 만들 수 없다: " + RosterFolder);
            }
        }

        private static void WriteAsset(CatSpec spec)
        {
            string path = GetAssetPath(spec.Id);
            var asset = AssetDatabase.LoadAssetAtPath<CatDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<CatDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            // 넣는 값이 코드의 기본값과 같으면 SerializedObject 가 변경으로 보지 않는다. 언제나 저장 대상으로 둔다.
            EditorUtility.SetDirty(asset);

            var serialized = new SerializedObject(asset);
            FindProperty(serialized, IdField).stringValue = spec.Id;
            FindProperty(serialized, DisplayNameField).stringValue = spec.DisplayName;
            FindProperty(serialized, CoatColorField).colorValue = (Color)spec.CoatColor;

            SerializedProperty patches = FindProperty(serialized, PatchColorsField);
            patches.arraySize = spec.PatchColors.Length;
            for (int i = 0; i < spec.PatchColors.Length; i++)
            {
                patches.GetArrayElementAtIndex(i).colorValue = (Color)spec.PatchColors[i];
            }

            SerializedProperty tags = FindProperty(serialized, PersonalityTagsField);
            tags.arraySize = spec.PersonalityTags.Length;
            for (int i = 0; i < spec.PersonalityTags.Length; i++)
            {
                tags.GetArrayElementAtIndex(i).stringValue = spec.PersonalityTags[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty FindProperty(SerializedObject serialized, string propertyName)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new InvalidOperationException("CatDefinition 에 직렬화 필드가 없다: " + propertyName);
            }

            return property;
        }

        private sealed class CatSpec
        {
            public CatSpec(string id, string displayName, Color32 coatColor, Color32[] patchColors, string[] personalityTags)
            {
                Id = id;
                DisplayName = displayName;
                CoatColor = coatColor;
                PatchColors = patchColors;
                PersonalityTags = personalityTags;
            }

            public string Id { get; }

            public string DisplayName { get; }

            public Color32 CoatColor { get; }

            public Color32[] PatchColors { get; }

            public string[] PersonalityTags { get; }
        }
    }
}
