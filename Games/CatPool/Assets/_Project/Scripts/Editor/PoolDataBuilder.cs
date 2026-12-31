using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Core;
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
        private const char NameSeparator = '_';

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
            WriteTexts<OneShotAsset>(data, PoolDataKind.OneShots, PoolPaths.OneShotAsset);
            string[] rivals = data.NamesOf(PoolDataKind.Rivals);
            foreach (string name in rivals) Link(name, data.Rival(name));
            string[] problems = data.NamesOf(PoolDataKind.OneShots);
            foreach (string name in problems) Link(name, data.OneShot(name));
            WriteNight(rivals, problems, data.HardHandScale);
            AssetDatabase.SaveAssets();
        }

        // 만들기 전에 다 읽어 본다
        private static void CheckAll(PoolData data)
        {
            foreach (string name in data.NamesOf(PoolDataKind.Hands)) data.Hand(name);
            foreach (string name in data.NamesOf(PoolDataKind.Tables)) data.Table(name);
            foreach (string name in data.NamesOf(PoolDataKind.Racks)) data.Rack(name);
            foreach (string name in data.NamesOf(PoolDataKind.Rivals)) data.Setup(data.Rival(name));
            foreach (string name in data.NamesOf(PoolDataKind.OneShots))
            {
                OneShot problem = data.OneShot(name);
                if (NumberOf(name) != problem.Number) throw new InvalidDataException("한 수의 이름과 번호가 다르다: " + name);
                var match = new PoolMatch(problem.ToSetup(data.Tuning, data.Table(problem.Table)));
                if (!match.TryRestore(problem.Lay(problem.Seat, problem.AsksSeat))) throw new InvalidDataException("놓을 수 없는 한 수다: " + name);
            }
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
            int number = NumberOf(name);
            SceneFields.Find(serialized, "_sky").enumValueIndex = (int)SkyAt(number);
            SceneFields.Find(serialized, "_hour").intValue = NightHours.At(number - 1);
            SceneFields.Find(serialized, "_lineKey").stringValue = GameText.BoardPrefix + name.Substring(name.IndexOf(NameSeparator) + 1).ToLowerInvariant();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Link(string name, OneShot problem)
        {
            var serialized = new SerializedObject(Load<OneShotAsset>(PoolPaths.OneShotAsset(name)));
            SceneFields.Find(serialized, "_table").objectReferenceValue = Load<PoolTableAsset>(PoolPaths.TableAsset(problem.Table));
            SceneFields.Find(serialized, "_hour").intValue = problem.Hour;
            SceneFields.Find(serialized, "_lineKey").stringValue = GameText.LessonPrefix + problem.Hour.ToString(CultureInfo.InvariantCulture);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WriteNight(string[] rivals, string[] problems, double hardHandScale)
        {
            if (rivals.Length != NightHours.Count) throw new InvalidDataException("하룻밤은 열 판이다. 상대의 글은 " + rivals.Length + "개다");
            for (int i = 0; i < rivals.Length; i++)
            {
                if (NumberOf(rivals[i]) != i + 1) throw new InvalidDataException("상대의 번호가 차례로 이어지지 않는다: " + rivals[i]);
            }

            UnityEngine.Object[] assets = Array.ConvertAll(rivals, name => (UnityEngine.Object)Load<RivalAsset>(PoolPaths.RivalAsset(name)));
            SceneFields.FillArray(LoadOrCreate<NightAsset>(PoolPaths.Night), "_rivals", assets);
            var night = Load<NightAsset>(PoolPaths.Night);
            SceneFields.FillArray(night, "_lessons", Array.ConvertAll(problems, name => (UnityEngine.Object)Load<OneShotAsset>(PoolPaths.OneShotAsset(name))));
            var serialized = new SerializedObject(night);
            SceneFields.Find(serialized, "_hardHandScale").doubleValue = hardHandScale;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // 이름은 `<몇 번째 판>_<시각의 영어 이름>` 이다
        private static int NumberOf(string rival) => int.Parse(rival.Substring(0, rival.IndexOf(NameSeparator)), CultureInfo.InvariantCulture);

        // 9시와 10시, 11시부터 1시, 2시와 3시, 4시부터 6시 (허브 §10.1)
        private static NightSky SkyAt(int number)
        {
            const int LastDusk = 2;
            const int LastNight = 5;
            const int LastRain = 7;
            return number <= LastDusk ? NightSky.Dusk : number <= LastNight ? NightSky.Night : number <= LastRain ? NightSky.Rain : NightSky.Dawn;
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
