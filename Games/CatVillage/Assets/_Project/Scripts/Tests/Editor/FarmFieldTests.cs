using System;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 밭의 순수 규칙(갈기, 심기, 물 주기, 수확, 하루 넘기기, 판정표)을 Unity 없이 확인한다.
    /// 흙과 작물의 일수는 가짜 규칙이 답한다: Farm 의 y 0 줄(x 0..30)과 Village 의 (0, 0) 만 흙이고,
    /// Catnip 2일, Carrot 3일, Pumpkin 4일, 그 밖의 작물은 모르는 작물(0)이다.
    /// </summary>
    public sealed class FarmFieldTests
    {
        private const string FarmRegion = "Farm";
        private const string VillageRegion = "Village";
        private const string UnknownRegion = "Moon";

        private const string Catnip = "Catnip";
        private const string Carrot = "Carrot";
        private const string Pumpkin = "Pumpkin";
        private const string UnknownCrop = "Ghost";
        private const string NoCrop = "";

        private const int CatnipDays = 2;
        private const int CarrotDays = 3;
        private const int PumpkinDays = 4;

        // 가짜 흙 줄의 마지막 x.
        private const int MaxSoilX = 30;

        // 지금 지도의 흙 칸 수 (Farm 18 + Village 8). 할당을 재는 테스트가 이만큼의 기록을 만든다.
        private const int RowPlotCount = 26;

        // CreateMixedField 의 마른 칸: 갈린 빈 흙 하나와 마른 덜 자란 작물 하나.
        private const int MixedDryCount = 2;

        [Test]
        public void Till_BareSoil_AddsEmptyDryPlot()
        {
            FarmField field = CreateField();

            bool tilled = field.Till(FarmRegion, Vector2Int.zero);

            Assert.IsTrue(tilled);
            Assert.AreEqual(1, field.Count);
            FarmPlot plot = field.GetPlot(0);
            Assert.AreEqual(FarmRegion, plot.RegionId);
            Assert.AreEqual(Vector2Int.zero, plot.Cell);
            AssertPlot(plot, NoCrop, 0, false);
            Assert.IsFalse(plot.HasCrop);
        }

        [TestCase("Grass")]
        [TestCase("UnknownRegion")]
        [TestCase("AlreadyTilled")]
        public void Till_NotAllowedCell_ReturnsFalse(string kind)
        {
            FarmField field = CreateField();
            string regionId = FarmRegion;
            Vector2Int cell = Vector2Int.zero;
            switch (kind)
            {
                case "Grass":
                    cell = GrassCell();
                    break;
                case "UnknownRegion":
                    regionId = UnknownRegion;
                    break;
                case "AlreadyTilled":
                    Assert.IsTrue(field.Till(FarmRegion, Vector2Int.zero), "준비: 갈지 못했다");
                    break;
                default:
                    Assert.Fail("모르는 종류: " + kind);
                    break;
            }

            int countBefore = field.Count;

            bool tilled = field.Till(regionId, cell);

            Assert.IsFalse(tilled);
            Assert.AreEqual(countBefore, field.Count);
        }

        [Test]
        public void Plant_TilledEmptySoil_SetsCropWithZeroGrowth()
        {
            FarmField field = CreateField();
            Assert.IsTrue(field.Till(FarmRegion, Vector2Int.zero));

            bool planted = field.Plant(FarmRegion, Vector2Int.zero, Catnip);

            Assert.IsTrue(planted);
            Assert.AreEqual(1, field.Count);
            FarmPlot plot = GetPlotAt(field, FarmRegion, Vector2Int.zero);
            AssertPlot(plot, Catnip, 0, false);
            Assert.IsTrue(plot.HasCrop);
        }

        [TestCase("BareSoil")]
        [TestCase("AlreadyPlanted")]
        [TestCase("UnknownCrop")]
        public void Plant_NotAllowed_ReturnsFalse(string kind)
        {
            FarmField field = CreateField();
            string cropId = Catnip;
            switch (kind)
            {
                case "BareSoil":
                    break;
                case "AlreadyPlanted":
                    Assert.IsTrue(field.Till(FarmRegion, Vector2Int.zero), "준비: 갈지 못했다");
                    Assert.IsTrue(field.Plant(FarmRegion, Vector2Int.zero, Carrot), "준비: 심지 못했다");
                    break;
                case "UnknownCrop":
                    Assert.IsTrue(field.Till(FarmRegion, Vector2Int.zero), "준비: 갈지 못했다");
                    cropId = UnknownCrop;
                    break;
                default:
                    Assert.Fail("모르는 종류: " + kind);
                    break;
            }

            int countBefore = field.Count;
            bool hadPlot = field.TryGet(FarmRegion, Vector2Int.zero, out FarmPlot before);

            bool planted = field.Plant(FarmRegion, Vector2Int.zero, cropId);

            Assert.IsFalse(planted);
            AssertUnchanged(field, countBefore, hadPlot, before);
        }

        [Test]
        public void Plant_WateredSoil_KeepsWaterMark()
        {
            FarmField field = CreateField();
            Assert.IsTrue(field.Till(FarmRegion, Vector2Int.zero));
            Assert.IsTrue(field.Water(FarmRegion, Vector2Int.zero));

            bool planted = field.Plant(FarmRegion, Vector2Int.zero, Catnip);

            // 물 준 흙에 심으면 그날 밤 자란다. 막지 않기로 한 동작이다.
            Assert.IsTrue(planted);
            AssertPlot(GetPlotAt(field, FarmRegion, Vector2Int.zero), Catnip, 0, true);
        }

        [TestCase("Tilled")]
        [TestCase("Planted")]
        public void Water_TilledOrPlantedSoil_MarksWatered(string kind)
        {
            FarmField field = CreateField();
            Assert.IsTrue(field.Till(FarmRegion, Vector2Int.zero), "준비: 갈지 못했다");
            string cropId = NoCrop;
            switch (kind)
            {
                case "Tilled":
                    break;
                case "Planted":
                    Assert.IsTrue(field.Plant(FarmRegion, Vector2Int.zero, Catnip), "준비: 심지 못했다");
                    cropId = Catnip;
                    break;
                default:
                    Assert.Fail("모르는 종류: " + kind);
                    break;
            }

            bool watered = field.Water(FarmRegion, Vector2Int.zero);

            Assert.IsTrue(watered);
            AssertPlot(GetPlotAt(field, FarmRegion, Vector2Int.zero), cropId, 0, true);
        }

        [TestCase("BareSoil")]
        [TestCase("AlreadyWatered")]
        [TestCase("MatureCrop")]
        public void Water_NotAllowed_ReturnsFalse(string kind)
        {
            FarmField field = CreateField();
            switch (kind)
            {
                case "BareSoil":
                    break;
                case "AlreadyWatered":
                    Assert.IsTrue(field.Till(FarmRegion, Vector2Int.zero), "준비: 갈지 못했다");
                    Assert.IsTrue(field.Water(FarmRegion, Vector2Int.zero), "준비: 물을 주지 못했다");
                    break;
                case "MatureCrop":
                    AddPlot(field, FarmRegion, Vector2Int.zero, Catnip, CatnipDays, false);
                    break;
                default:
                    Assert.Fail("모르는 종류: " + kind);
                    break;
            }

            int countBefore = field.Count;
            bool hadPlot = field.TryGet(FarmRegion, Vector2Int.zero, out FarmPlot before);

            bool watered = field.Water(FarmRegion, Vector2Int.zero);

            Assert.IsFalse(watered);
            AssertUnchanged(field, countBefore, hadPlot, before);
        }

        [Test]
        public void Harvest_MatureCrop_LeavesTilledSoilAndCountsYield()
        {
            FarmField field = CreateField();
            AddPlot(field, FarmRegion, Vector2Int.zero, Catnip, CatnipDays, false);

            bool harvested = field.Harvest(FarmRegion, Vector2Int.zero, 1);

            Assert.IsTrue(harvested);
            Assert.AreEqual(1, field.Count, "수확해도 기록은 갈린 흙으로 남는다");
            AssertPlot(GetPlotAt(field, FarmRegion, Vector2Int.zero), NoCrop, 0, false);
            Assert.AreEqual(1, field.HarvestedToday);
            Assert.IsTrue(field.Plant(FarmRegion, Vector2Int.zero, Carrot), "수확한 칸에 다시 심을 수 있어야 한다");
        }

        [Test]
        public void Harvest_GrowingCrop_ReturnsFalse()
        {
            FarmField field = CreateField();
            AddPlot(field, FarmRegion, Vector2Int.zero, Catnip, 1, false);

            bool harvested = field.Harvest(FarmRegion, Vector2Int.zero, 1);

            Assert.IsFalse(harvested);
            AssertPlot(GetPlotAt(field, FarmRegion, Vector2Int.zero), Catnip, 1, false);
            Assert.AreEqual(0, field.HarvestedToday);
        }

        [Test]
        public void Harvest_YieldBelowOne_Throws()
        {
            FarmField field = CreateField();
            AddPlot(field, FarmRegion, Vector2Int.zero, Catnip, CatnipDays, false);

            Assert.Throws<ArgumentOutOfRangeException>(() => field.Harvest(FarmRegion, Vector2Int.zero, 0));

            AssertPlot(GetPlotAt(field, FarmRegion, Vector2Int.zero), Catnip, CatnipDays, false);
            Assert.AreEqual(0, field.HarvestedToday);
        }

        [Test]
        public void EndDay_WateredCrop_GrowsOneDayAndDries()
        {
            FarmField field = CreateField();
            PlantAt(field, FarmRegion, Vector2Int.zero, Catnip);
            Assert.IsTrue(field.Water(FarmRegion, Vector2Int.zero));

            int grown = field.EndDay();

            Assert.AreEqual(1, grown);
            AssertPlot(GetPlotAt(field, FarmRegion, Vector2Int.zero), Catnip, 1, false);
        }

        [Test]
        public void EndDay_UnwateredCrop_KeepsGrowthAndPlot()
        {
            FarmField field = CreateField();
            PlantAt(field, FarmRegion, Vector2Int.zero, Catnip);

            for (int day = 0; day < 5; day++)
            {
                Assert.AreEqual(0, field.EndDay());
            }

            // 물을 주지 않아도 죽지 않는다.
            Assert.AreEqual(1, field.Count);
            AssertPlot(GetPlotAt(field, FarmRegion, Vector2Int.zero), Catnip, 0, false);
        }

        [Test]
        public void EndDay_WateredEmptySoil_DriesWithoutCounting()
        {
            FarmField field = CreateField();
            Assert.IsTrue(field.Till(FarmRegion, Vector2Int.zero));
            Assert.IsTrue(field.Water(FarmRegion, Vector2Int.zero));

            int grown = field.EndDay();

            Assert.AreEqual(0, grown);
            Assert.AreEqual(1, field.Count, "갈린 흙은 남는다");
            AssertPlot(GetPlotAt(field, FarmRegion, Vector2Int.zero), NoCrop, 0, false);
        }

        [Test]
        public void EndDay_MatureCrop_StaysMatureAndIsNotCounted()
        {
            FarmField field = CreateField();
            AddPlot(field, FarmRegion, Vector2Int.zero, Catnip, CatnipDays, true);

            for (int day = 0; day < 10; day++)
            {
                Assert.AreEqual(0, field.EndDay());
            }

            FarmPlot plot = GetPlotAt(field, FarmRegion, Vector2Int.zero);
            Assert.AreEqual(Catnip, plot.CropId);
            Assert.AreEqual(CatnipDays, plot.GrowthDays);
            Assert.IsTrue(field.IsMature(plot), "다 자란 작물은 수확할 때까지 그대로다");
        }

        [TestCase(Catnip, CatnipDays)]
        [TestCase(Carrot, CarrotDays)]
        [TestCase(Pumpkin, PumpkinDays)]
        public void EndDay_WateredEveryDay_MaturesAfterDaysToGrow(string cropId, int daysToGrow)
        {
            FarmField field = CreateField();
            PlantAt(field, FarmRegion, Vector2Int.zero, cropId);
            Assert.IsFalse(field.IsMature(GetPlotAt(field, FarmRegion, Vector2Int.zero)), "심은 날에 다 자라 있다");

            for (int day = 1; day <= daysToGrow; day++)
            {
                Assert.IsTrue(field.Water(FarmRegion, Vector2Int.zero), "물을 주지 못했다");
                Assert.AreEqual(1, field.EndDay());

                FarmPlot plot = GetPlotAt(field, FarmRegion, Vector2Int.zero);
                Assert.AreEqual(day, plot.GrowthDays);
                Assert.AreEqual(day == daysToGrow, field.IsMature(plot), "마지막 날에만 다 자란다");
            }
        }

        [Test]
        public void EndDay_ThreeDaysAfterOneWatering_GrowsOnlyOnce()
        {
            FarmField field = CreateField();
            PlantAt(field, FarmRegion, Vector2Int.zero, Pumpkin);
            Assert.IsTrue(field.Water(FarmRegion, Vector2Int.zero));

            // 여러 날을 넘기는 것은 EndDay 를 그만큼 부르는 것이다. 물 표시는 첫 번째에 지워진다.
            int first = field.EndDay();
            int second = field.EndDay();
            int third = field.EndDay();

            Assert.AreEqual(1, first);
            Assert.AreEqual(0, second);
            Assert.AreEqual(0, third);
            AssertPlot(GetPlotAt(field, FarmRegion, Vector2Int.zero), Pumpkin, 1, false);
        }

        [Test]
        public void EndDay_PlotsInTwoRegions_GrowsBoth()
        {
            FarmField field = CreateField();
            PlantAt(field, FarmRegion, Vector2Int.zero, Catnip);
            PlantAt(field, VillageRegion, Vector2Int.zero, Carrot);
            Assert.IsTrue(field.Water(FarmRegion, Vector2Int.zero));
            Assert.IsTrue(field.Water(VillageRegion, Vector2Int.zero));

            int grown = field.EndDay();

            Assert.AreEqual(2, grown);
            AssertPlot(GetPlotAt(field, FarmRegion, Vector2Int.zero), Catnip, 1, false);
            AssertPlot(GetPlotAt(field, VillageRegion, Vector2Int.zero), Carrot, 1, false);
        }

        [Test]
        public void EndDay_AfterHarvest_ResetsHarvestedToday()
        {
            FarmField field = CreateField();
            AddPlot(field, FarmRegion, SoilCell(0), Catnip, CatnipDays, false);
            AddPlot(field, FarmRegion, SoilCell(1), Catnip, CatnipDays, false);
            Assert.IsTrue(field.Harvest(FarmRegion, SoilCell(0), 1));
            Assert.IsTrue(field.Harvest(FarmRegion, SoilCell(1), 1));
            Assert.AreEqual(2, field.HarvestedToday);

            field.EndDay();

            Assert.AreEqual(0, field.HarvestedToday);
        }

        [Test]
        public void TryGet_SameCellOtherRegion_ReturnsFalse()
        {
            FarmField field = CreateField();
            Assert.IsTrue(field.Till(FarmRegion, Vector2Int.zero));

            // Village 의 (0, 0) 도 흙이지만 갈린 것은 Farm 의 칸뿐이다.
            bool foundInVillage = field.TryGet(VillageRegion, Vector2Int.zero, out _);
            bool foundInFarm = field.TryGet(FarmRegion, Vector2Int.zero, out _);

            Assert.IsFalse(foundInVillage);
            Assert.IsTrue(foundInFarm);
        }

        [Test]
        public void GetPlot_AfterSeveralTills_KeepsCreationOrder()
        {
            FarmField field = CreateField();

            Assert.IsTrue(field.Till(FarmRegion, SoilCell(2)));
            Assert.IsTrue(field.Till(FarmRegion, SoilCell(0)));
            Assert.IsTrue(field.Till(FarmRegion, SoilCell(1)));

            // 만들어진 순서가 곧 저장 순서다.
            Assert.AreEqual(3, field.Count);
            Assert.AreEqual(SoilCell(2), field.GetPlot(0).Cell);
            Assert.AreEqual(SoilCell(0), field.GetPlot(1).Cell);
            Assert.AreEqual(SoilCell(1), field.GetPlot(2).Cell);
        }

        [TestCase("Duplicate")]
        [TestCase("NonSoil")]
        public void Add_DuplicateOrNonSoilCell_ReturnsFalse(string kind)
        {
            FarmField field = CreateField();
            AddPlot(field, FarmRegion, Vector2Int.zero, Catnip, 1, false);
            FarmPlot plot = default;
            switch (kind)
            {
                case "Duplicate":
                    plot = new FarmPlot(FarmRegion, Vector2Int.zero, Carrot, 0, true);
                    break;
                case "NonSoil":
                    plot = new FarmPlot(FarmRegion, GrassCell(), NoCrop, 0, false);
                    break;
                default:
                    Assert.Fail("모르는 종류: " + kind);
                    break;
            }

            bool added = field.Add(plot);

            Assert.IsFalse(added);
            Assert.AreEqual(1, field.Count);
            AssertPlot(GetPlotAt(field, FarmRegion, Vector2Int.zero), Catnip, 1, false);
        }

        // M11 S7 (§9 171): 밭일은 손에 든 것과 무관하게 흙 상태로 정한다. 씨앗을 들었을 때만 갈린 빈 흙에 심기가 더해진다.
        // 괭이와 물뿌리개는 없어졌다. 예전에는 수확물·낚싯대·가구를 들면 수확만 됐다 (M10c).
        [TestCase("NotSoil", ItemKind.None, "", FarmAction.None)]
        [TestCase("NotSoil", ItemKind.Seed, "Catnip", FarmAction.None)]
        [TestCase("NotSoil", ItemKind.Produce, "", FarmAction.None)]
        [TestCase("Bare", ItemKind.None, "", FarmAction.Till)]
        [TestCase("Bare", ItemKind.Seed, "Catnip", FarmAction.Till)]
        [TestCase("Bare", ItemKind.Produce, "", FarmAction.Till)]
        [TestCase("Bare", ItemKind.FishingRod, "", FarmAction.Till)]
        [TestCase("Bare", ItemKind.Furniture, "", FarmAction.Till)]
        [TestCase("Tilled", ItemKind.None, "", FarmAction.None)]
        [TestCase("Tilled", ItemKind.Seed, "Catnip", FarmAction.Plant)]
        [TestCase("Tilled", ItemKind.Seed, "Ghost", FarmAction.None)]
        [TestCase("Tilled", ItemKind.Produce, "", FarmAction.None)]
        [TestCase("Tilled", ItemKind.Produce, "Catnip", FarmAction.None)]
        [TestCase("Tilled", ItemKind.FishingRod, "", FarmAction.None)]
        [TestCase("Tilled", ItemKind.Furniture, "", FarmAction.None)]
        [TestCase("TilledWatered", ItemKind.None, "", FarmAction.None)]
        [TestCase("TilledWatered", ItemKind.Seed, "Catnip", FarmAction.Plant)]
        [TestCase("Planted", ItemKind.None, "", FarmAction.Water)]
        [TestCase("Planted", ItemKind.Seed, "Carrot", FarmAction.Water)]
        [TestCase("Planted", ItemKind.Produce, "", FarmAction.Water)]
        [TestCase("Planted", ItemKind.FishingRod, "", FarmAction.Water)]
        [TestCase("Planted", ItemKind.Furniture, "", FarmAction.Water)]
        [TestCase("PlantedWatered", ItemKind.None, "", FarmAction.None)]
        [TestCase("PlantedWatered", ItemKind.Seed, "Catnip", FarmAction.None)]
        [TestCase("PlantedWatered", ItemKind.Produce, "", FarmAction.None)]
        [TestCase("Mature", ItemKind.None, "", FarmAction.Harvest)]
        [TestCase("Mature", ItemKind.Seed, "Catnip", FarmAction.Harvest)]
        [TestCase("Mature", ItemKind.Produce, "", FarmAction.Harvest)]
        [TestCase("Mature", ItemKind.FishingRod, "", FarmAction.Harvest)]
        [TestCase("Mature", ItemKind.Furniture, "", FarmAction.Harvest)]
        public void GetAction_PlotStateAndHeldItem_FollowsDecisionTable(
            string state, ItemKind heldKind, string heldCropId, FarmAction expected)
        {
            FarmField field = CreateField();
            Vector2Int cell = Vector2Int.zero;
            switch (state)
            {
                case "NotSoil":
                    cell = GrassCell();
                    break;
                case "Bare":
                    break;
                case "Tilled":
                    AddPlot(field, FarmRegion, cell, NoCrop, 0, false);
                    break;
                case "TilledWatered":
                    AddPlot(field, FarmRegion, cell, NoCrop, 0, true);
                    break;
                case "Planted":
                    AddPlot(field, FarmRegion, cell, Catnip, 1, false);
                    break;
                case "PlantedWatered":
                    AddPlot(field, FarmRegion, cell, Catnip, 1, true);
                    break;
                case "Mature":
                    AddPlot(field, FarmRegion, cell, Catnip, CatnipDays, false);
                    break;
                default:
                    Assert.Fail("모르는 상태: " + state);
                    break;
            }

            int countBefore = field.Count;
            bool hadPlot = field.TryGet(FarmRegion, cell, out FarmPlot before);

            FarmAction action = field.GetAction(FarmRegion, cell, heldKind, heldCropId);

            Assert.AreEqual(expected, action);

            // 판정은 밭을 바꾸지 않는다.
            Assert.AreEqual(countBefore, field.Count);
            Assert.AreEqual(hadPlot, field.TryGet(FarmRegion, cell, out FarmPlot after));
            AssertSamePlot(before, after);
        }

        [Test]
        public void EndDay_TwentySixPlots_DoesNotAllocate()
        {
            FarmField field = CreateWateredPumpkinRow();

            // 미리 한 번 부른다. 처음 도는 코드가 한 번만 하는 준비를 재는 구간 밖으로 뺀다.
            Assert.AreEqual(RowPlotCount, field.EndDay());
            for (int x = 0; x < RowPlotCount; x++)
            {
                Assert.IsFalse(GetPlotAt(field, FarmRegion, SoilCell(x)).IsWatered, "하루가 끝나면 물 표시가 지워진다");
            }

            // 재는 호출이 빈 순회가 아니라 자라는 경로를 돌게 다시 물을 준다.
            WaterRow(field);

            Assert.That(() => { field.EndDay(); }, Is.Not.AllocatingGCMemory());

            for (int x = 0; x < RowPlotCount; x++)
            {
                Assert.AreEqual(2, GetPlotAt(field, FarmRegion, SoilCell(x)).GrowthDays, "재는 호출에서 자라지 않은 칸이 있다");
            }
        }

        [Test]
        public void GetAction_TwentySixPlots_DoesNotAllocate()
        {
            FarmField field = CreateWateredPumpkinRow();
            Vector2Int lastCell = SoilCell(RowPlotCount - 1);

            // 탭마다 도는 경로다. 마지막 기록까지 훑게 맨 끝 칸을 묻는다.
            // 재는 람다 자체를 미리 한 번 부른다. 람다가 처음 불릴 때 한 번만 생기는 할당(컴파일)을 재는 구간 밖으로 뺀다.
            FarmAction action = FarmAction.Harvest;
            // M11 S6: 빈손으로 묻는다 (물뿌리개 대신). 재는 것은 칸을 훑는 길의 할당이라 든 것과 무관하다.
            TestDelegate measured = () => { action = field.GetAction(FarmRegion, lastCell, ItemKind.None, NoCrop); };
            measured();
            Assert.AreEqual(FarmAction.None, action, "준비: 이미 물을 준 칸에는 빈손으로 할 일이 없다");
            action = FarmAction.Harvest;

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            Assert.AreEqual(FarmAction.None, action, "재는 호출이 돌지 않았다");
            Assert.AreEqual(RowPlotCount, field.Count);
        }

        [Test]
        public void CountDry_NoPlots_IsZero()
        {
            FarmField field = CreateField();

            Assert.AreEqual(0, field.CountDry());
        }

        [Test]
        public void CountDry_CountsTilledAndGrowingButNotWateredOrMature()
        {
            FarmField field = CreateMixedField();

            // 갈린 빈 흙과 마른 덜 자란 작물만 센다. 물 준 칸과 다 자란 칸은 빠진다.
            Assert.AreEqual(MixedDryCount, field.CountDry());
        }

        [Test]
        public void CountDry_BeforeWaterAll_EqualsItsResultAndIsZeroAfter()
        {
            FarmField field = CreateMixedField();
            var before = new FarmPlot[field.Count];
            for (int i = 0; i < before.Length; i++)
            {
                before[i] = field.GetPlot(i);
            }

            int dry = field.CountDry();

            // 세기만 한다. 밭의 기록은 그대로다.
            Assert.AreEqual(before.Length, field.Count);
            for (int i = 0; i < before.Length; i++)
            {
                AssertSamePlot(before[i], field.GetPlot(i));
            }

            int watered = field.WaterAll();

            Assert.AreEqual(MixedDryCount, dry);
            Assert.AreEqual(dry, watered, "센 수와 적신 수가 다르다");
            Assert.AreEqual(0, field.CountDry(), "적신 뒤에도 마른 칸이 있다");
        }

        [Test]
        public void CountDry_AfterEndDay_CountsWateredPlotsAgain()
        {
            FarmField field = CreateField();

            // Catnip 은 하루만 더 자라면 다 자란다. Pumpkin 은 하루를 자라도 덜 자랐다.
            AddPlot(field, FarmRegion, SoilCell(0), Catnip, CatnipDays - 1, true);
            AddPlot(field, FarmRegion, SoilCell(1), Pumpkin, 0, true);
            Assert.AreEqual(0, field.CountDry(), "준비: 물 준 칸은 마른 칸이 아니다");

            field.EndDay();

            // 물 표시가 지워져 덜 자란 것은 다시 마른 칸이다. 다 자란 것은 빠진다.
            Assert.AreEqual(1, field.CountDry());
        }

        // 갈린 빈 흙, 마른 덜 자란 작물, 물 준 덜 자란 작물, 마른 다 자란 작물. 마른 칸은 앞의 둘이다.
        private static FarmField CreateMixedField()
        {
            FarmField field = CreateField();
            Assert.IsTrue(field.Till(FarmRegion, SoilCell(0)), "준비: 갈지 못했다");
            AddPlot(field, FarmRegion, SoilCell(1), Carrot, 1, false);
            AddPlot(field, VillageRegion, Vector2Int.zero, Pumpkin, 1, true);
            AddPlot(field, FarmRegion, SoilCell(2), Catnip, CatnipDays, false);
            return field;
        }

        // 테스트마다 새 밭을 만든다. 테스트끼리 상태를 나누지 않는다.
        private static FarmField CreateField()
        {
            return new FarmField(IsFakeSoil, GetFakeDaysToGrow);
        }

        private static bool IsFakeSoil(string regionId, Vector2Int cell)
        {
            return (regionId == FarmRegion && cell.y == 0 && cell.x >= 0 && cell.x <= MaxSoilX)
                || (regionId == VillageRegion && cell == Vector2Int.zero);
        }

        private static int GetFakeDaysToGrow(string cropId)
        {
            switch (cropId)
            {
                case Catnip:
                    return CatnipDays;
                case Carrot:
                    return CarrotDays;
                case Pumpkin:
                    return PumpkinDays;
                default:
                    return 0;
            }
        }

        // Farm 의 흙 줄(y 0)의 x 번째 칸.
        private static Vector2Int SoilCell(int x)
        {
            return new Vector2Int(x, 0);
        }

        // 흙 줄 바로 위의 칸. 가짜 규칙에서 흙이 아니다.
        private static Vector2Int GrassCell()
        {
            return new Vector2Int(0, 1);
        }

        // 복원용 Add 로 기록을 그대로 심는다. 성장일이 있는 상태를 하루 넘기기 없이 만든다.
        private static void AddPlot(
            FarmField field, string regionId, Vector2Int cell, string cropId, int growthDays, bool isWatered)
        {
            Assert.IsTrue(
                field.Add(new FarmPlot(regionId, cell, cropId, growthDays, isWatered)), "준비: 기록을 넣지 못했다");
        }

        // 맨흙을 갈고 심는다.
        private static void PlantAt(FarmField field, string regionId, Vector2Int cell, string cropId)
        {
            Assert.IsTrue(field.Till(regionId, cell), "준비: 갈지 못했다");
            Assert.IsTrue(field.Plant(regionId, cell, cropId), "준비: 심지 못했다");
        }

        // Farm 의 흙 줄 26칸(x 0..25)을 갈고 Pumpkin 을 심고 물을 준 밭.
        private static FarmField CreateWateredPumpkinRow()
        {
            FarmField field = CreateField();
            for (int x = 0; x < RowPlotCount; x++)
            {
                PlantAt(field, FarmRegion, SoilCell(x), Pumpkin);
            }

            WaterRow(field);
            return field;
        }

        private static void WaterRow(FarmField field)
        {
            for (int x = 0; x < RowPlotCount; x++)
            {
                Assert.IsTrue(field.Water(FarmRegion, SoilCell(x)), "준비: 물을 주지 못했다");
            }
        }

        private static FarmPlot GetPlotAt(FarmField field, string regionId, Vector2Int cell)
        {
            Assert.IsTrue(field.TryGet(regionId, cell, out FarmPlot plot), "기록이 없다: " + regionId + " " + cell);
            return plot;
        }

        private static void AssertPlot(FarmPlot plot, string cropId, int growthDays, bool isWatered)
        {
            Assert.AreEqual(cropId, plot.CropId, "작물");
            Assert.AreEqual(growthDays, plot.GrowthDays, "성장일");
            Assert.AreEqual(isWatered, plot.IsWatered, "오늘 물 줌");
        }

        private static void AssertSamePlot(FarmPlot expected, FarmPlot actual)
        {
            Assert.AreEqual(expected.RegionId, actual.RegionId, "지역");
            Assert.AreEqual(expected.Cell, actual.Cell, "칸");
            AssertPlot(actual, expected.CropId, expected.GrowthDays, expected.IsWatered);
        }

        // 거절된 호출 뒤에 Farm (0, 0) 과 기록 수가 그대로인지 본다.
        private static void AssertUnchanged(FarmField field, int countBefore, bool hadPlot, FarmPlot before)
        {
            Assert.AreEqual(countBefore, field.Count, "기록 수가 바뀌었다");
            Assert.AreEqual(hadPlot, field.TryGet(FarmRegion, Vector2Int.zero, out FarmPlot after), "기록의 유무가 바뀌었다");
            AssertSamePlot(before, after);
        }
    }
}
