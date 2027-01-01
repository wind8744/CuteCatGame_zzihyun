using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>옆 당구대의 데이터 에셋이 원본 글 그대로고, 상대와 칸이 명세대로다 (M2 §4). 틀리면 에셋이 아니라 글을 고치고 빌더를 돌린다.</summary>
    public sealed class CaromDataTests
    {
        private readonly CaromData _data = new CaromData(new PoolData(PoolPaths.DataSources), PoolPaths.DataSources);

        [Test]
        public void Tuning_AssetAndText_Agree()
        {
            CaromTuning tuning = Load<CaromTuningAsset>(CaromPaths.Tuning).ToTuning();

            foreach (PropertyInfo property in typeof(CaromTuning).GetProperties()) Assert.AreEqual(property.GetValue(_data.Tuning), property.GetValue(tuning), property.Name);
        }

        [Test]
        public void TextAssets_AreExactlyTheTexts()
        {
            Assert.AreEqual(_data.TableText, TextOf(Load<CaromTableAsset>(CaromPaths.Table)));
            CheckTexts<CaromHandAsset>(CaromData.Hands, CaromPaths.HandAsset);
            CheckTexts<CaromRivalAsset>(CaromData.Rivals, CaromPaths.RivalAsset);
            CheckTexts<CaromLessonAsset>(CaromData.Lessons, CaromPaths.LessonAsset);
        }

        [Test]
        public void Hall_HasTheRivalsFromEasyToHard_AndTheLessonsInOrder()
        {
            var hall = Load<CaromHallAsset>(CaromPaths.Hall);

            CollectionAssert.AreEqual(new[] { "Mochi", "Nabi", "Kkami" }, hall.Rivals.Select(asset => asset.ToRival().Cat));
            CollectionAssert.AreEqual(new[] { "Four1", "Four2", "Four3", "Three1", "Three2", "Three3" }.Select(CaromPaths.LessonAsset), hall.Lessons.Select(AssetDatabase.GetAssetPath));
            Assert.AreEqual(_data.Normal.Tip, hall.NormalHand.ToHand().Tip);
            foreach (CaromGame game in new[] { CaromGame.Four, CaromGame.Three }) Assert.AreEqual((ulong)_data.FirstSeedIn(game), hall.FirstSeedIn(game), game + ": 첫 판의 씨앗");
            Assert.AreEqual(_data.Normal.Hand.Power, hall.NormalHand.ToHand().Hand.Power);
            CaromRival kkami = hall.Rivals[2].ToRival();
            var match = new CaromMatch(kkami.ToSetup(hall.Tuning.ToTuning(), hall.Table.ToTable(), CaromGame.Four, 0));
            var expected = new CaromMatch(_data.Setup(_data.Rival("Kkami"), CaromGame.Four, 0));
            match.Open(8, 1);
            expected.Open(8, 1);
            Assert.AreEqual(expected.Fingerprint(), match.Fingerprint());
        }

        [TestCase("Mochi", CaromGame.Four, 3, 2)]
        [TestCase("Nabi", CaromGame.Four, 4, 3)]
        [TestCase("Kkami", CaromGame.Four, 5, 3)]
        [TestCase("Mochi", CaromGame.Three, 3, 2)]
        [TestCase("Nabi", CaromGame.Three, 3, 3)]
        [TestCase("Kkami", CaromGame.Three, 4, 3)]
        public void Steps_ChangeOnlyMyTarget_ByOne(string name, CaromGame game, int target, int cushions)
        {
            CaromRival rival = _data.Rival(name);
            Assert.AreEqual(target, rival.TargetIn(game));
            Assert.AreEqual(cushions, rival.Cushions);
            for (int step = 0; step < CaromRival.Steps; step++) Assert.AreEqual(target - 1 + step, rival.MyTargetIn(game, step));
        }

        private void CheckTexts<T>(string kind, Func<string, string> pathOf) where T : ScriptableObject
        {
            string[] names = _data.NamesOf(kind);
            CollectionAssert.AreEquivalent(names.Select(pathOf), AssetDatabase.FindAssets("t:" + typeof(T).Name).Select(AssetDatabase.GUIDToAssetPath));
            foreach (string name in names) Assert.AreEqual(_data.TextOf(kind, name), TextOf(Load<T>(pathOf(name))), name);
        }

        private static string TextOf(ScriptableObject asset) => new SerializedObject(asset).FindProperty("_text").stringValue;

        private static T Load<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }
    }
}
