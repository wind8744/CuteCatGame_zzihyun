using System.Collections.Generic;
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
    /// <summary>데이터 에셋이 원본 글 그대로다. 틀리면 에셋이 아니라 글을 고치고 빌더를 돌린다.</summary>
    public sealed class PoolDataTests
    {
        private readonly PoolData _data = new PoolData(PoolPaths.DataSources);

        [Test]
        public void Tuning_AssetAndText_Agree()
        {
            PoolTuning tuning = Load<PoolTuningAsset>(PoolPaths.PoolTuning).ToTuning();

            foreach (PropertyInfo property in typeof(PoolTuning).GetProperties()) Assert.AreEqual(property.GetValue(_data.Tuning), property.GetValue(tuning), property.Name);
        }

        [Test]
        public void TextAssets_AreExactlyTheTexts()
        {
            CheckTexts<PoolTableAsset>(PoolDataKind.Tables, PoolPaths.TableAsset);
            CheckTexts<RackAsset>(PoolDataKind.Racks, PoolPaths.RackAsset);
            CheckTexts<HandAsset>(PoolDataKind.Hands, PoolPaths.HandAsset);
            CheckTexts<RivalAsset>(PoolDataKind.Rivals, PoolPaths.RivalAsset);
        }

        [Test]
        public void Rivals_OpenTheMatchTheirTextNames()
        {
            string[] names = _data.NamesOf(PoolDataKind.Rivals);
            Assert.AreEqual(10, names.Length);
            foreach (string name in names)
            {
                var asset = Load<RivalAsset>(PoolPaths.RivalAsset(name));
                Rival rival = asset.ToRival();

                var match = new PoolMatch(asset.ToSetup(_data.Tuning, rival));
                var expected = new PoolMatch(_data.Setup(rival));

                Assert.AreEqual(expected.Fingerprint(), match.Fingerprint(), name);
                Assert.AreEqual(expected.Setup.Table.PocketCount, match.Setup.Table.PocketCount, name);
                Assert.AreEqual(expected.Setup.Table.SleeperCount, match.Setup.Table.SleeperCount, name);
                Assert.AreEqual(rival.Reach, match.Setup.ReachOf(1), name);
            }
        }

        private void CheckTexts<T>(string kind, System.Func<string, string> pathOf) where T : ScriptableObject
        {
            string[] names = _data.NamesOf(kind);
            IEnumerable<string> assets = AssetDatabase.FindAssets("t:" + typeof(T).Name).Select(AssetDatabase.GUIDToAssetPath);
            CollectionAssert.AreEquivalent(names.Select(pathOf), assets);
            foreach (string name in names) Assert.AreEqual(_data.TextOf(kind, name), new SerializedObject(Load<T>(pathOf(name))).FindProperty("_text").stringValue, name);
        }

        private static T Load<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }
    }
}
