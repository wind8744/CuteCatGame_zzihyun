using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using CatGames.CatGolf.Data;
using CatGames.CatGolf.Sim;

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

            // 손가락과 시간의 시작값은 코드의 기본값이다
            LoadOrCreate<FeelSettingsAsset>(GolfPaths.FeelSettings);
            AssetDatabase.SaveAssets();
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
