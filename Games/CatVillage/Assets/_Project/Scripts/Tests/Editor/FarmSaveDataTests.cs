using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 세이브 섹션 "inventory" 버전 1 과 "farm" 버전 1·2 의 파일 형식을 고정한다.
    /// 골든 문자열은 한 번 통과한 뒤에는 고치지 않는다. 여기가 깨지면 필드를 되돌리거나 섹션 버전을 올린다.
    /// "farm" 은 M11 에서 버전 2 가 됐다: 끝에 밭의 단계(_level)가 붙는다. 버전 1 의 글자는 읽는 쪽의 골든으로 남는다.
    /// </summary>
    public sealed class FarmSaveDataTests
    {
        // 칸 여덟 개(빈 칸 둘 포함)와 고른 칸 1.
        private const string InventoryGoldenV1 =
            "{\"_slots\":["
            + "{\"_itemId\":\"Hoe\",\"_count\":1},"
            + "{\"_itemId\":\"WateringCan\",\"_count\":1},"
            + "{\"_itemId\":\"CatnipSeeds\",\"_count\":5},"
            + "{\"_itemId\":\"CarrotSeeds\",\"_count\":6},"
            + "{\"_itemId\":\"PumpkinSeeds\",\"_count\":6},"
            + "{\"_itemId\":\"Catnip\",\"_count\":2},"
            + "{\"_itemId\":\"\",\"_count\":0},"
            + "{\"_itemId\":\"\",\"_count\":0}"
            + "],\"_selectedIndex\":1}";

        // 물 준 자라는 작물, 다 자란 작물, 다른 지역의 갈린 빈 흙. 세 칸 모두 실제 지도의 흙이다.
        private const string FarmGoldenV1 =
            "{\"_plots\":["
            + "{\"_regionId\":\"Farm\",\"_cellX\":3,\"_cellY\":7,\"_cropId\":\"Catnip\",\"_growthDays\":1,\"_watered\":1},"
            + "{\"_regionId\":\"Farm\",\"_cellX\":4,\"_cellY\":7,\"_cropId\":\"Pumpkin\",\"_growthDays\":4,\"_watered\":0},"
            + "{\"_regionId\":\"Village\",\"_cellX\":9,\"_cellY\":3,\"_cropId\":\"\",\"_growthDays\":0,\"_watered\":0}"
            + "],\"_harvestedToday\":2}";

        // 같은 밭을 한 번 넓힌 버전 2 의 글자: 끝에 밭의 단계가 붙는다.
        private const string FarmGoldenV2 =
            "{\"_plots\":["
            + "{\"_regionId\":\"Farm\",\"_cellX\":3,\"_cellY\":7,\"_cropId\":\"Catnip\",\"_growthDays\":1,\"_watered\":1},"
            + "{\"_regionId\":\"Farm\",\"_cellX\":4,\"_cellY\":7,\"_cropId\":\"Pumpkin\",\"_growthDays\":4,\"_watered\":0},"
            + "{\"_regionId\":\"Village\",\"_cellX\":9,\"_cellY\":3,\"_cropId\":\"\",\"_growthDays\":0,\"_watered\":0}"
            + "],\"_harvestedToday\":2,\"_level\":1}";

        // 버전 1 의 새 게임의 farm 섹션.
        private const string EmptyFarmGolden = "{\"_plots\":[],\"_harvestedToday\":0}";

        // 버전 2 의 새 게임의 farm 섹션.
        private const string EmptyFarmGoldenV2 = "{\"_plots\":[],\"_harvestedToday\":0,\"_level\":0}";

        private const string EmptyObjectJson = "{}";
        private const int GoldenSlotCount = 8;
        private const int GoldenSelectedIndex = 1;

        // 파일 형식에서 "고른 칸 없음"을 뜻하는 값. 모델의 상수를 빌리지 않고 글자로 고정한다.
        private const int NoSelectionValue = -1;
        private const int GoldenPlotCount = 3;
        private const int GoldenHarvestedToday = 2;
        private const int GoldenV2Level = 1;

        [Test]
        public void InventorySaveData_ToJson_MatchesGoldenV1()
        {
            var slots = new List<InventorySlotSaveData>
            {
                new InventorySlotSaveData("Hoe", 1),
                new InventorySlotSaveData("WateringCan", 1),
                new InventorySlotSaveData("CatnipSeeds", 5),
                new InventorySlotSaveData("CarrotSeeds", 6),
                new InventorySlotSaveData("PumpkinSeeds", 6),
                new InventorySlotSaveData("Catnip", 2),
                new InventorySlotSaveData(string.Empty, 0),
                new InventorySlotSaveData(string.Empty, 0),
            };

            string json = JsonUtility.ToJson(new InventorySaveData(slots, GoldenSelectedIndex));

            Assert.AreEqual(InventoryGoldenV1, json);
        }

        [Test]
        public void InventorySaveData_FromGoldenV1_ReadsValues()
        {
            InventorySaveData data = JsonUtility.FromJson<InventorySaveData>(InventoryGoldenV1);

            Assert.IsNotNull(data);
            Assert.IsNotNull(data.Slots);
            Assert.AreEqual(GoldenSlotCount, data.Slots.Count);
            AssertSlot(data.Slots[2], "CatnipSeeds", 5);
            AssertSlot(data.Slots[5], "Catnip", 2);
            AssertSlot(data.Slots[6], string.Empty, 0);
            Assert.AreEqual(GoldenSelectedIndex, data.SelectedIndex);
        }

        [Test]
        public void FarmSaveData_ToJson_MatchesGoldenV2()
        {
            var plots = new List<FarmPlotSaveData>
            {
                new FarmPlotSaveData("Farm", 3, 7, "Catnip", 1, 1),
                new FarmPlotSaveData("Farm", 4, 7, "Pumpkin", 4, 0),
                new FarmPlotSaveData("Village", 9, 3, string.Empty, 0, 0),
            };

            string json = JsonUtility.ToJson(new FarmSaveData(plots, GoldenHarvestedToday, GoldenV2Level));

            Assert.AreEqual(FarmGoldenV2, json);
        }

        [Test]
        public void FarmSaveData_FromGoldenV2_ReadsLevel()
        {
            FarmSaveData data = JsonUtility.FromJson<FarmSaveData>(FarmGoldenV2);

            Assert.IsNotNull(data);
            Assert.AreEqual(GoldenPlotCount, data.Plots.Count);
            AssertPlot(data.Plots[1], "Farm", 4, 7, "Pumpkin", 4, 0);
            Assert.AreEqual(GoldenHarvestedToday, data.HarvestedToday);
            Assert.AreEqual(GoldenV2Level, data.Level);
        }

        [Test]
        public void FarmSaveData_FromGoldenV1_ReadsValues()
        {
            FarmSaveData data = JsonUtility.FromJson<FarmSaveData>(FarmGoldenV1);

            Assert.IsNotNull(data);
            Assert.IsNotNull(data.Plots);
            Assert.AreEqual(GoldenPlotCount, data.Plots.Count);
            AssertPlot(data.Plots[0], "Farm", 3, 7, "Catnip", 1, 1);
            AssertPlot(data.Plots[1], "Farm", 4, 7, "Pumpkin", 4, 0);
            AssertPlot(data.Plots[2], "Village", 9, 3, string.Empty, 0, 0);
            Assert.AreEqual(GoldenHarvestedToday, data.HarvestedToday);

            // 버전 1 에는 단계의 칸이 없다. 없는 칸은 0 이고 0 은 넓히지 않은 밭이다.
            Assert.AreEqual(0, data.Level);
        }

        [Test]
        public void InventorySaveData_FromEmptyObject_HasNoSlotsAndNoSelection()
        {
            InventorySaveData data = JsonUtility.FromJson<InventorySaveData>(EmptyObjectJson);

            // 키가 없으면 필드 이니셜라이저의 값이 남는다: 빈 목록과 "고른 칸 없음".
            Assert.IsNotNull(data);
            Assert.IsNotNull(data.Slots);
            Assert.AreEqual(0, data.Slots.Count);
            Assert.AreEqual(NoSelectionValue, data.SelectedIndex);
        }

        [Test]
        public void FarmSaveData_FromEmptyObject_HasNoPlots()
        {
            FarmSaveData data = JsonUtility.FromJson<FarmSaveData>(EmptyObjectJson);

            Assert.IsNotNull(data);
            Assert.IsNotNull(data.Plots);
            Assert.AreEqual(0, data.Plots.Count);
            Assert.AreEqual(0, data.HarvestedToday);
            Assert.AreEqual(0, data.Level);
            Assert.AreEqual(EmptyFarmGoldenV2, JsonUtility.ToJson(new FarmSaveData()));

            // 버전 1 의 빈 밭도 같은 빈 밭으로 읽힌다.
            FarmSaveData legacy = JsonUtility.FromJson<FarmSaveData>(EmptyFarmGolden);
            Assert.AreEqual(0, legacy.Plots.Count);
            Assert.AreEqual(0, legacy.Level);
        }

        [Test]
        public void FarmSaveDtos_AllFields_AreIntStringOrDtoList()
        {
            Type[] dtoTypes =
            {
                typeof(InventorySaveData),
                typeof(InventorySlotSaveData),
                typeof(FarmSaveData),
                typeof(FarmPlotSaveData),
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
                        IsAllowedFieldType(field.FieldType, dtoTypes),
                        fieldName + " 의 타입이 int, string, DTO 의 List 가운데 하나가 아니다: " + field.FieldType);
                }
            }
        }

        // 잎은 int 와 string 뿐이고, 묶음은 같은 규칙을 지키는 DTO 의 List 하나만 허용한다.
        private static bool IsAllowedFieldType(Type fieldType, Type[] dtoTypes)
        {
            if (fieldType == typeof(int) || fieldType == typeof(string))
            {
                return true;
            }

            return fieldType.IsGenericType
                && fieldType.GetGenericTypeDefinition() == typeof(List<>)
                && Array.IndexOf(dtoTypes, fieldType.GetGenericArguments()[0]) >= 0;
        }

        private static void AssertSlot(InventorySlotSaveData slot, string itemId, int count)
        {
            Assert.IsNotNull(slot);
            Assert.AreEqual(itemId, slot.ItemId);
            Assert.AreEqual(count, slot.Count);
        }

        private static void AssertPlot(
            FarmPlotSaveData plot, string regionId, int cellX, int cellY, string cropId, int growthDays, int watered)
        {
            Assert.IsNotNull(plot);
            Assert.AreEqual(regionId, plot.RegionId);
            Assert.AreEqual(cellX, plot.CellX);
            Assert.AreEqual(cellY, plot.CellY);
            Assert.AreEqual(cropId, plot.CropId);
            Assert.AreEqual(growthDays, plot.GrowthDays);
            Assert.AreEqual(watered, plot.Watered);
        }
    }
}
