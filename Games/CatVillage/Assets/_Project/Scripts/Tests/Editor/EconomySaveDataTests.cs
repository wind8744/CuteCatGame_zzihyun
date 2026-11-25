using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 세이브 섹션 "economy" 버전 1 의 파일 형식을 고정한다.
    /// 골든 문자열은 한 번 통과한 뒤에는 고치지 않는다. 여기가 깨지면 필드를 되돌리거나 섹션 버전을 올린다.
    /// </summary>
    public sealed class EconomySaveDataTests
    {
        // 재화 125 와, 출하 상자에 처음 넣은 순서대로 든 두 항목.
        private const string EconomyGoldenV1 =
            "{\"_coins\":125,\"_bin\":[{\"_itemId\":\"Catnip\",\"_count\":3},{\"_itemId\":\"Pumpkin\",\"_count\":1}]}";

        // 새 게임의 economy 섹션.
        private const string EmptyEconomyGolden = "{\"_coins\":0,\"_bin\":[]}";

        private const string EmptyObjectJson = "{}";
        private const string CatnipId = "Catnip";
        private const string PumpkinId = "Pumpkin";
        private const int GoldenCoins = 125;
        private const int GoldenEntryCount = 2;
        private const int GoldenCatnipCount = 3;
        private const int GoldenPumpkinCount = 1;

        [Test]
        public void EconomySaveData_ToJson_MatchesGoldenV1()
        {
            var bin = new List<ShipmentEntrySaveData>
            {
                new ShipmentEntrySaveData(CatnipId, GoldenCatnipCount),
                new ShipmentEntrySaveData(PumpkinId, GoldenPumpkinCount),
            };

            string json = JsonUtility.ToJson(new EconomySaveData(GoldenCoins, bin));

            Assert.AreEqual(EconomyGoldenV1, json);
        }

        [Test]
        public void EconomySaveData_FromGoldenV1_ReadsValues()
        {
            EconomySaveData data = JsonUtility.FromJson<EconomySaveData>(EconomyGoldenV1);

            Assert.IsNotNull(data);
            Assert.AreEqual(GoldenCoins, data.Coins);
            Assert.IsNotNull(data.Bin);
            Assert.AreEqual(GoldenEntryCount, data.Bin.Count);
            AssertEntry(data.Bin[0], CatnipId, GoldenCatnipCount);
            AssertEntry(data.Bin[1], PumpkinId, GoldenPumpkinCount);
        }

        [Test]
        public void EconomySaveData_FromEmptyObject_HasZeroCoinsAndEmptyBin()
        {
            EconomySaveData data = JsonUtility.FromJson<EconomySaveData>(EmptyObjectJson);

            // 키가 없으면 필드 이니셜라이저의 값이 남는다: 재화 0 과 빈 목록. 새 게임과 같은 상태다.
            Assert.IsNotNull(data);
            Assert.AreEqual(0, data.Coins);
            Assert.IsNotNull(data.Bin);
            Assert.AreEqual(0, data.Bin.Count);
            Assert.AreEqual(EmptyEconomyGolden, JsonUtility.ToJson(new EconomySaveData()));
        }

        [Test]
        public void EconomySaveDtos_AllFields_AreIntStringOrDtoList()
        {
            Type[] dtoTypes =
            {
                typeof(EconomySaveData),
                typeof(ShipmentEntrySaveData),
            };

            foreach (Type type in dtoTypes)
            {
                // 빈 섹션과 목록의 원소를 읽을 때 JsonUtility 가 쓴다.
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
                        IsAllowedFieldType(field.FieldType),
                        fieldName + " 의 타입이 int, string, 출하 항목의 List 가운데 하나가 아니다: " + field.FieldType);
                }
            }
        }

        // 잎은 int 와 string 뿐이고, 묶음은 출하 항목 DTO 의 List 하나만 허용한다.
        private static bool IsAllowedFieldType(Type fieldType)
        {
            return fieldType == typeof(int)
                || fieldType == typeof(string)
                || fieldType == typeof(List<ShipmentEntrySaveData>);
        }

        private static void AssertEntry(ShipmentEntrySaveData entry, string itemId, int count)
        {
            Assert.IsNotNull(entry);
            Assert.AreEqual(itemId, entry.ItemId);
            Assert.AreEqual(count, entry.Count);
        }
    }
}
