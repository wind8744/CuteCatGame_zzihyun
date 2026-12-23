using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Sim;
using Object = UnityEngine.Object;

namespace CatGames.CatGolf.Editor
{
    /// <summary>시작값 글에서 데이터 에셋을 만든다. 두 번 돌려도 같은 에셋이 나온다.</summary>
    public static class GolfDataBuilder
    {
        [MenuItem("CatGames/Setup/Build Golf Data")]
        public static void Build()
        {
            ShotTuning tuning = ShotTuningText.Parse(File.ReadAllText(GolfPaths.ShotTuningText));
            ShotTuningAsset asset = LoadOrCreate<ShotTuningAsset>(GolfPaths.ShotTuning);
            var serialized = new SerializedObject(asset);
            foreach (PropertyInfo property in typeof(ShotTuning).GetProperties())
            {
                string field = "_" + char.ToLowerInvariant(property.Name[0]) + property.Name.Substring(1);
                SerializedProperty target = serialized.FindProperty(field) ?? throw new InvalidDataException("ShotTuningAsset 에 칸이 없다: " + field);
                target.doubleValue = (double)property.GetValue(tuning);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            ResetToDefaults(LoadOrCreate<FeelSettingsAsset>(GolfPaths.FeelSettings));
            AssetDatabase.SaveAssets();
        }

        // 손가락과 시간의 수치는 코드의 기본값이 원천이다. 에셋에 남은 옛 값과 없어진 칸을 지운다.
        private static void ResetToDefaults(FeelSettingsAsset asset)
        {
            var defaults = ScriptableObject.CreateInstance<FeelSettingsAsset>();
            defaults.name = asset.name;
            EditorUtility.CopySerializedIfDifferent(defaults, asset);
            Object.DestroyImmediate(defaults);
            EditorUtility.SetDirty(asset);
        }

        internal static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
