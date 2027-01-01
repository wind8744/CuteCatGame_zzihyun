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
    /// `Editor/Data/Carom` 의 글에서 옆 당구대의 데이터 에셋을 만든다 (PoolDataBuilder 와 같은 꼴). 두 번 돌려도 같다. 읽을 수 없는 글이 있으면 아무것도 만들지 않고 던진다.
    /// 포켓볼의 손을 가리키므로 PoolDataBuilder 다음에 돌린다.
    /// </summary>
    public static class CaromDataBuilder
    {
        private const string TextField = "_text";
        private const int RivalCount = 3;
        private const int LessonCount = 6;

        [MenuItem("CatGames/Pool/Build Carom Data")]
        public static void Build()
        {
            var data = new CaromData(new PoolData(PoolPaths.DataSources), PoolPaths.DataSources);
            CheckAll(data);
            MakeFolder(PoolPaths.DataFolder, CaromData.Folder);
            WriteTuning(data.Tuning);
            WriteText(PoolDataBuilder.LoadOrCreate<CaromTableAsset>(CaromPaths.Table), data.TableText);
            WriteTexts<CaromHandAsset>(data, CaromData.Hands, CaromPaths.HandAsset);
            WriteTexts<CaromRivalAsset>(data, CaromData.Rivals, CaromPaths.RivalAsset);
            WriteTexts<CaromLessonAsset>(data, CaromData.Lessons, CaromPaths.LessonAsset);
            foreach (string name in data.NamesOf(CaromData.Hands)) Link(Load<CaromHandAsset>(CaromPaths.HandAsset(name)), "_hand", Load<HandAsset>(PoolPaths.HandAsset(name)));
            WriteHall(data);
            AssetDatabase.SaveAssets();
        }

        // 만들기 전에 다 읽고 놓아 본다
        private static void CheckAll(CaromData data)
        {
            foreach (string name in data.NamesOf(CaromData.Hands)) data.Hand(name);
            string[] rivals = data.NamesOf(CaromData.Rivals);
            string[] lessons = data.NamesOf(CaromData.Lessons);
            if (rivals.Length != RivalCount || lessons.Length != LessonCount) throw new InvalidDataException($"상대는 {RivalCount}, 연습은 {LessonCount} 이다: {rivals.Length}, {lessons.Length}");
            foreach (string name in rivals)
            {
                CaromRival rival = data.Rival(name);
                if (rival.Cat != name) throw new InvalidDataException("상대의 글의 이름과 고양이가 다르다: " + name);
                foreach (CaromGame game in new[] { CaromGame.Four, CaromGame.Three }) new CaromMatch(data.Setup(rival, game, 0)).Open(1, 0);
            }

            foreach (string name in lessons)
            {
                CaromLesson lesson = data.Lesson(name);
                new CaromMatch(lesson.ToSetup(data.Tuning, data.Table)).Lay(lesson);
            }
        }

        private static void WriteTuning(CaromTuning tuning)
        {
            var serialized = new SerializedObject(PoolDataBuilder.LoadOrCreate<CaromTuningAsset>(CaromPaths.Tuning));
            foreach (PropertyInfo property in typeof(CaromTuning).GetProperties())
            {
                string field = "_" + char.ToLowerInvariant(property.Name[0]) + property.Name.Substring(1);
                SceneFields.Find(serialized, field).doubleValue = (double)property.GetValue(tuning);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WriteTexts<T>(CaromData data, string kind, Func<string, string> pathOf) where T : ScriptableObject
        {
            MakeFolder(CaromPaths.DataFolder, kind);
            string[] names = data.NamesOf(kind);
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { CaromPaths.DataFolder + "/" + kind }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!Array.Exists(names, name => pathOf(name) == path)) AssetDatabase.DeleteAsset(path);
            }

            foreach (string name in names) WriteText(PoolDataBuilder.LoadOrCreate<T>(pathOf(name)), data.TextOf(kind, name));
        }

        private static void WriteText(ScriptableObject asset, string text)
        {
            var serialized = new SerializedObject(asset);
            SceneFields.Find(serialized, TextField).stringValue = text;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WriteHall(CaromData data)
        {
            var hall = PoolDataBuilder.LoadOrCreate<CaromHallAsset>(CaromPaths.Hall);
            Link(hall, "_tuning", Load<CaromTuningAsset>(CaromPaths.Tuning));
            Link(hall, "_table", Load<CaromTableAsset>(CaromPaths.Table));
            Link(hall, "_normalHand", Load<CaromHandAsset>(CaromPaths.HandAsset(PoolData.NormalHand)));

            // 쉬운 상대부터: 손이 많이 떨리는 차례다
            string[] rivals = data.NamesOf(CaromData.Rivals);
            Array.Sort(rivals, (a, b) => data.Rival(b).HandScale.CompareTo(data.Rival(a).HandScale));
            SceneFields.FillArray(hall, "_rivals", Array.ConvertAll(rivals, name => (UnityEngine.Object)Load<CaromRivalAsset>(CaromPaths.RivalAsset(name))));
            WriteSeeds(hall, data);
            SceneFields.FillArray(hall, "_lessons", Array.ConvertAll(data.NamesOf(CaromData.Lessons), name => (UnityEngine.Object)Load<CaromLessonAsset>(CaromPaths.LessonAsset(name))));
        }

        private static void WriteSeeds(CaromHallAsset hall, CaromData data)
        {
            var serialized = new SerializedObject(hall);
            SerializedProperty seeds = SceneFields.Find(serialized, "_firstSeeds");
            var games = new[] { CaromGame.Four, CaromGame.Three };
            seeds.arraySize = games.Length;
            for (int i = 0; i < games.Length; i++) seeds.GetArrayElementAtIndex(i).intValue = data.FirstSeedIn(games[i]);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Link(ScriptableObject asset, string field, UnityEngine.Object target)
        {
            var serialized = new SerializedObject(asset);
            SceneFields.Find(serialized, field).objectReferenceValue = target;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void MakeFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }

        private static T Load<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new FileNotFoundException("데이터 에셋이 없다", path);
        }
    }
}
