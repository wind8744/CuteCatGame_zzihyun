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
        // 버전 1 의 글자는 고치지 않는다. 옛 저장이 이 모양으로 남아 있다.
        private const string ClockGoldenV1 = "{\"_day\":3,\"_minuteOfDay\":615}";

        // 버전 2 (M11): 틈의 기준 시각이 늘었다.
        private const string ClockGoldenV2 = "{\"_day\":3,\"_minuteOfDay\":615,\"_awayAnchorUnix\":1795535276}";
        private const long ClockGoldenV2Anchor = 1795535276L;
        private const string WorldGoldenV1 = "{\"_regionId\":\"Farm\",\"_cellX\":16,\"_cellY\":1}";

        [Test]
        public void ClockSaveData_ToJson_MatchesGoldenV2()
        {
            string json = JsonUtility.ToJson(new ClockSaveData(3, 615, ClockGoldenV2Anchor));

            Assert.AreEqual(ClockGoldenV2, json);
        }

        [Test]
        public void ClockSaveData_FromGoldenV2_ReadsValues()
        {
            ClockSaveData data = JsonUtility.FromJson<ClockSaveData>(ClockGoldenV2);

            Assert.IsNotNull(data);
            Assert.AreEqual(3, data.Day);
            Assert.AreEqual(615, data.MinuteOfDay);
            Assert.AreEqual(ClockGoldenV2Anchor, data.AwayAnchorUnix);
        }

        [Test]
        public void ClockSaveData_NoAnchor_WritesZero()
        {
            // 한 번도 보기 전의 저장이다. 0 은 "없음"이고 버전 1 을 읽은 것과 같은 뜻이다.
            string json = JsonUtility.ToJson(new ClockSaveData(3, 615, 0L));

            Assert.AreEqual("{\"_day\":3,\"_minuteOfDay\":615,\"_awayAnchorUnix\":0}", json);
        }

        // 기준 시각의 칸이 이상해도 FromJson 은 던지지 않고 날짜와 분을 그대로 읽는다 (던지면 clock 섹션 전체가 버려져 1 일로 돌아간다).
        // 읽힌 기준 시각이 무엇이든 DayCycle 이 음수는 버리고 미래는 0 일로 센다 (AwayAnchorTests).
        [TestCase("-5")]
        [TestCase("-9223372036854775808")]
        [TestCase("9223372036854775807")]
        [TestCase("99999999999999999999999")]
        [TestCase("1.5")]
        [TestCase("1e30")]
        [TestCase("\"soon\"")]
        [TestCase("null")]
        [TestCase("true")]
        [TestCase("[1]")]
        [TestCase("{\"a\":1}")]
        public void ClockSaveData_FromJsonWithOddAnchor_StillReadsDayAndMinute(string anchorText)
        {
            ClockSaveData data = JsonUtility.FromJson<ClockSaveData>(
                "{\"_day\":3,\"_minuteOfDay\":615,\"_awayAnchorUnix\":" + anchorText + "}");

            Assert.IsNotNull(data);
            Assert.AreEqual(3, data.Day);
            Assert.AreEqual(615, data.MinuteOfDay);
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
            Assert.AreEqual(0L, data.AwayAnchorUnix, "버전 1 에는 기준 시각이 없다. 0 으로 읽혀 엔벨로프의 저장 시각이 기준이 된다");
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
                    // 정수와 문자열만 쓴다 (ADR 0002). 유닉스 초는 엔벨로프의 _savedAtUnix 처럼 long 이다.
                    Assert.IsTrue(
                        field.FieldType == typeof(int) || field.FieldType == typeof(long) || field.FieldType == typeof(string),
                        fieldName + " 의 타입이 int, long, string 이 아니다: " + field.FieldType);
                }
            }
        }
    }
}
