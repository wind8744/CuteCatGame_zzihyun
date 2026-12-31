using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Data;
using CatGames.CatPool.Sim;
using CatGames.UI.SceneBuilding;

namespace CatGames.CatPool.Editor
{
    /// <summary>
    /// `Editor/Data` 의 글에서 데이터 에셋을 만든다. 두 번 돌려도 같다. 읽을 수 없는 글이 있으면 아무것도 만들지 않고 던진다.
    /// 글이 없어진 에셋은 지운다: 종류마다의 폴더에는 빌더가 만든 것만 있다.
    /// </summary>
    public static class PoolDataBuilder
    {
        private const string TextField = "_text";

        [MenuItem("CatGames/Pool/Build Data")]
        public static void Build()
        {
            var data = new PoolData(PoolPaths.DataSources);
            CheckAll(data);
            WriteTuning(data.Tuning);

            // 연출의 때와 손의 수치는 에셋이 원천이다. 없을 때만 기본값으로 만든다.
            LoadOrCreate<PoolFeelAsset>(PoolPaths.PoolFeel);
            WriteTexts<PoolTableAsset>(data, PoolDataKind.Tables, PoolPaths.TableAsset);
            WriteTexts<RackAsset>(data, PoolDataKind.Racks, PoolPaths.RackAsset);
            WriteTexts<HandAsset>(data, PoolDataKind.Hands, PoolPaths.HandAsset);
            WriteTexts<RivalAsset>(data, PoolDataKind.Rivals, PoolPaths.RivalAsset);
            foreach (string name in data.NamesOf(PoolDataKind.Rivals)) Link(name, data.Rival(name));
            AssetDatabase.SaveAssets();
        }

        // 만들기 전에 다 읽어 본다
        private static void CheckAll(PoolData data)
        {
            foreach (string name in data.NamesOf(PoolDataKind.Hands)) data.Hand(name);
            foreach (string name in data.NamesOf(PoolDataKind.Tables)) data.Table(name);
            foreach (string name in data.NamesOf(PoolDataKind.Racks)) data.Rack(name);
            foreach (string name in data.NamesOf(PoolDataKind.Rivals)) data.Setup(data.Rival(name));
        }

        private static void WriteTuning(PoolTuning tuning)
        {
            var serialized = new SerializedObject(LoadOrCreate<PoolTuningAsset>(PoolPaths.PoolTuning));
            foreach (PropertyInfo property in typeof(PoolTuning).GetProperties())
            {
                string field = "_" + char.ToLowerInvariant(property.Name[0]) + property.Name.Substring(1);
                SceneFields.Find(serialized, field).doubleValue = (double)property.GetValue(tuning);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WriteTexts<T>(PoolData data, string kind, Func<string, string> pathOf) where T : ScriptableObject
        {
            string folder = PoolPaths.DataFolder + "/" + kind;
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(PoolPaths.DataFolder, kind);
            string[] names = data.NamesOf(kind);
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!Array.Exists(names, name => pathOf(name) == path)) AssetDatabase.DeleteAsset(path);
            }

            foreach (string name in names)
            {
                var serialized = new SerializedObject(LoadOrCreate<T>(pathOf(name)));
                SceneFields.Find(serialized, TextField).stringValue = data.TextOf(kind, name);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void Link(string name, Rival rival)
        {
            var serialized = new SerializedObject(AssetDatabase.LoadAssetAtPath<RivalAsset>(PoolPaths.RivalAsset(name)));
            SceneFields.Find(serialized, "_table").objectReferenceValue = Load<PoolTableAsset>(PoolPaths.TableAsset(rival.Table));
            SceneFields.Find(serialized, "_rack").objectReferenceValue = Load<RackAsset>(PoolPaths.RackAsset(rival.Rack));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T Load<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new FileNotFoundException("데이터 에셋이 없다", path);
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
