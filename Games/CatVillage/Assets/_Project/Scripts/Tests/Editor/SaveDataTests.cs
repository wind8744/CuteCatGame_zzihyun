using System;
using System.Reflection;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>세이브 섹션 DTO 의 파일 형식을 고정한다. 여기가 깨지면 필드를 되돌리거나 섹션 버전을 올린다.</summary>
    public sealed class SaveDataTests
    {
        private const string ClockGoldenV1 = "{\"_day\":3,\"_minuteOfDay\":615}";
        private const string WorldGoldenV1 = "{\"_regionId\":\"Farm\",\"_cellX\":16,\"_cellY\":1}";

        [Test]
        public void ClockSaveData_ToJson_MatchesGoldenV1()
        {
            string json = JsonUtility.ToJson(new ClockSaveData(3, 615));

            Assert.AreEqual(ClockGoldenV1, json);
        }

        [Test]
        public void WorldSaveData_ToJson_MatchesGoldenV1()
        {
            string json = JsonUtility.ToJson(new WorldSaveData("Farm", 16, 1));

            Assert.AreEqual(WorldGoldenV1, json);
        }

        [Test]
        public void ClockSaveData_FromGoldenV1_ReadsValues()
        {
            ClockSaveData data = JsonUtility.FromJson<ClockSaveData>(ClockGoldenV1);

            Assert.IsNotNull(data);
            Assert.AreEqual(3, data.Day);
            Assert.AreEqual(615, data.MinuteOfDay);
        }

        [Test]
        public void WorldSaveData_FromGoldenV1_ReadsValues()
        {
            WorldSaveData data = JsonUtility.FromJson<WorldSaveData>(WorldGoldenV1);

            Assert.IsNotNull(data);
            Assert.AreEqual("Farm", data.RegionId);
            Assert.AreEqual(16, data.CellX);
            Assert.AreEqual(1, data.CellY);
        }

        [Test]
        public void SaveDtos_ContainOnlyIntegerAndStringFields()
        {
            Type[] dtoTypes = { typeof(ClockSaveData), typeof(WorldSaveData) };

            foreach (Type type in dtoTypes)
            {
                // 빈 섹션을 읽을 때 JsonUtility 가 쓴다.
                Assert.IsNotNull(
                    type.GetConstructor(Type.EmptyTypes), type.Name + " 에 매개변수 없는 public 생성자가 없다");

                FieldInfo[] fields = type.GetFields(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Assert.IsNotEmpty(fields, type.Name + " 에 필드가 없다");

                foreach (FieldInfo field in fields)
                {
                    string fieldName = type.Name + "." + field.Name;

                    Assert.IsTrue(field.IsPrivate, fieldName + " 이 private 가 아니다");
                    Assert.IsTrue(
                        field.IsDefined(typeof(SerializeField), false), fieldName + " 에 [SerializeField] 가 없다");
                    Assert.IsTrue(
                        field.FieldType == typeof(int) || field.FieldType == typeof(string),
                        fieldName + " 의 타입이 int 나 string 이 아니다: " + field.FieldType);
                }
            }
        }
    }
}
