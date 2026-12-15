using System;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 밭의 계절 규칙(심을 수 있는 계절, 계절이 바뀐 날의 정리, 비)을 Unity 없이 확인한다.
    /// 흙, 작물의 일수, 작물의 계절은 가짜 규칙이 답한다: Farm 과 Village 의 모든 칸이 흙이고,
    /// 일수와 계절은 빌더의 표와 같다 (Catnip 2일 봄·여름, Carrot 3일 봄·가을, Pumpkin 4일 가을,
    /// Tomato 4일 여름, Radish 2일 겨울, Cabbage 5일 가을·겨울). 그 밖의 작물은 모르는 작물이다.
    /// </summary>
    public sealed class FarmFieldSeasonTests
    {
        private const string FarmRegion = "Farm";
        private const string VillageRegion = "Village";

        private const string Catnip = "Catnip";
        private const string Carrot = "Carrot";
        private const string Pumpkin = "Pumpkin";
        private const string Tomato = "Tomato";
        private const string Radish = "Radish";
        private const string Cabbage = "Cabbage";
        private const string UnknownCrop = "Ghost";
        private const string NoCrop = "";

        private const int CatnipDays = 2;
        private const int CarrotDays = 3;
        private const int PumpkinDays = 4;
        private const int TomatoDays = 4;
        private const int RadishDays = 2;
        private const int CabbageDays = 5;

        // 지금 지도의 흙 칸 수 (Farm 18 + Village 8). 할당을 재는 테스트가 이만큼의 기록을 만든다.
        private const int RowPlotCount = 26;
        private const int HalfRowPlotCount = 13;

        [TestCase(Catnip, Season.Spring, true)]
        [TestCase(Catnip, Season.Autumn, false)]
        [TestCase(Carrot, Season.Autumn, true)]
        [TestCase(Carrot, Season.Summer, false)]
        [TestCase(Pumpkin, Season.Autumn, true)]
        [TestCase(Pumpkin, Season.Spring, false)]
        [TestCase(Cabbage, Season.Winter, true)]
        [TestCase(Radish, Season.Summer, false)]
        public void CanGrowIn_CropAndSeason_FollowsCropTable(string cropId, Season season, bool expected)
        {
            FarmField field = CreateField();

            Assert.AreEqual(expected, field.CanGrowIn(cropId, season));
        }

        [TestCase(UnknownCrop)]
        [TestCase(NoCrop)]
        [TestCase(null)]
        public void CanGrowIn_UnknownOrEmptyCrop_ReturnsFalse(string cropId)
        {
            FarmField field = CreateField();

            Assert.IsFalse(field.CanGrowIn(cropId, Season.Spring));
            Assert.IsFalse(field.CanGrowIn(cropId, Season.Summer));
            Assert.IsFalse(field.CanGrowIn(cropId, Season.Autumn));
            Assert.IsFalse(field.CanGrowIn(cropId, Season.Winter));
        }

        [Test]
        public void Constructor_WithoutSeasonRule_GrowsKnownCropsInEverySeason()
        {
            var field = new FarmField(IsFakeSoil, GetFakeDaysToGrow);

            Assert.IsTrue(field.CanGrowIn(Pumpkin, Season.Spring));
            Assert.IsFalse(field.CanGrowIn(UnknownCrop, Season.Spring), "모르는 작물은 계절의 규칙이 없어도 심을 수 없다");
        }

        [Test]
        public void Constructor_NullSeasonRule_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new FarmField(IsFakeSoil, GetFakeDaysToGrow, null));
        }

        [Test]
        public void ClearOutOfSeason_UnripeCropOutOfSeason_LeavesTilledPlot()
        {
            FarmField field = CreateField();
            Vector2Int cell = Cell(0);
            AddPlot(field, FarmRegion, cell, Carrot, 2, true);
            int countBefore = field.Count;

            int cleared = field.ClearOutOfSeason(Season.Summer);

            Assert.AreEqual(1, cleared);
            Assert.IsTrue(field.TryGet(FarmRegion, cell, out FarmPlot plot), "칸의 기록은 남는다");
            Assert.IsFalse(plot.HasCrop);
            Assert.AreEqual(0, plot.GrowthDays);
            Assert.IsTrue(plot.IsWatered, "물 표시는 그대로다");
            Assert.AreEqual(countBefore, field.Count);
        }

        [Test]
        public void ClearOutOfSeason_RipeCropOutOfSeason_StaysHarvestable()
        {
            FarmField field = CreateField();
            Vector2Int cell = Cell(0);
            AddPlot(field, FarmRegion, cell, Carrot, CarrotDays, false);

            int cleared = field.ClearOutOfSeason(Season.Summer);

            Assert.AreEqual(0, cleared);
            Assert.IsTrue(field.IsMature(GetPlotAt(field, FarmRegion, cell)));
            Assert.IsTrue(field.Harvest(FarmRegion, cell, 1));
        }

        [Test]
        public void ClearOutOfSeason_CropOfNewSeason_Stays()
        {
            FarmField field = CreateField();
            Vector2Int cell = Cell(0);
            AddPlot(field, FarmRegion, cell, Catnip, 1, false);

            int cleared = field.ClearOutOfSeason(Season.Summer);

            Assert.AreEqual(0, cleared);
            AssertPlot(GetPlotAt(field, FarmRegion, cell), Catnip, 1, false);
        }

        [Test]
        public void ClearOutOfSeason_MixedField_RemovesOnlyUnripeOutOfSeason()
        {
            FarmField field = CreateMixedField();

            int cleared = field.ClearOutOfSeason(Season.Summer);

            Assert.AreEqual(2, cleared);
            AssertMixedFieldAfterSummer(field);
        }

        [Test]
        public void ClearOutOfSeason_SameSeasonTwice_RemovesNothingMore()
        {
            FarmField field = CreateMixedField();
            Assert.AreEqual(2, field.ClearOutOfSeason(Season.Summer), "준비: 첫 정리가 둘을 지운다");

            int cleared = field.ClearOutOfSeason(Season.Summer);

            Assert.AreEqual(0, cleared);
            AssertMixedFieldAfterSummer(field);
        }

        [Test]
        public void ClearOutOfSeason_PlotsInTwoRegions_ClearsBoth()
        {
            FarmField field = CreateField();
            Vector2Int cell = Cell(0);
            AddPlot(field, FarmRegion, cell, Carrot, 1, false);
            AddPlot(field, VillageRegion, cell, Carrot, 1, false);

            int cleared = field.ClearOutOfSeason(Season.Summer);

            Assert.AreEqual(2, cleared);
            AssertPlot(GetPlotAt(field, FarmRegion, cell), NoCrop, 0, false);
            AssertPlot(GetPlotAt(field, VillageRegion, cell), NoCrop, 0, false);
        }

        [Test]
        public void ClearOutOfSeason_AnyField_KeepsOrderAndHarvestedToday()
        {
            const int harvested = 3;
            FarmField field = CreateField();
            AddPlot(field, FarmRegion, Cell(3), Carrot, 1, false);
            AddPlot(field, VillageRegion, Cell(1), Catnip, 1, true);
            AddPlot(field, FarmRegion, Cell(0), Pumpkin, 0, false);
            AddPlot(field, FarmRegion, Cell(2), NoCrop, 0, false);
            field.SetHarvestedToday(harvested);

            Assert.AreEqual(2, field.ClearOutOfSeason(Season.Summer), "준비: 당근과 호박이 지워진다");

            Assert.AreEqual(4, field.Count);
            Assert.AreEqual(Cell(3), field.GetPlot(0).Cell);
            Assert.AreEqual(Cell(1), field.GetPlot(1).Cell);
            Assert.AreEqual(VillageRegion, field.GetPlot(1).RegionId);
            Assert.AreEqual(Cell(0), field.GetPlot(2).Cell);
            Assert.AreEqual(Cell(2), field.GetPlot(3).Cell);
            Assert.AreEqual(harvested, field.HarvestedToday);
        }

        [Test]
        public void WaterAll_DryPlots_BecomeWatered()
        {
            FarmField field = CreateField();
            AddPlot(field, FarmRegion, Cell(0), NoCrop, 0, false);
            AddPlot(field, FarmRegion, Cell(1), Catnip, 0, false);

            int watered = field.WaterAll();

            Assert.AreEqual(2, watered);
            AssertPlot(GetPlotAt(field, FarmRegion, Cell(0)), NoCrop, 0, true);
            AssertPlot(GetPlotAt(field, FarmRegion, Cell(1)), Catnip, 0, true);
        }

        [Test]
        public void WaterAll_WateredOrRipePlots_AreSkipped()
        {
            FarmField field = CreateField();
            AddPlot(field, FarmRegion, Cell(0), NoCrop, 0, true);
            AddPlot(field, FarmRegion, Cell(1), Catnip, CatnipDays, false);
            AddPlot(field, FarmRegion, Cell(2), Carrot, 1, false);

            int watered = field.WaterAll();

            Assert.AreEqual(1, watered);
            AssertPlot(GetPlotAt(field, FarmRegion, Cell(0)), NoCrop, 0, true);

            // 손으로 주는 물과 같은 규칙이다. 다 자란 칸에는 주지 않는다.
            AssertPlot(GetPlotAt(field, FarmRegion, Cell(1)), Catnip, CatnipDays, false);
            AssertPlot(GetPlotAt(field, FarmRegion, Cell(2)), Carrot, 1, true);
        }

        [Test]
        public void WaterAll_ThenEndDay_GrowsEveryUnripeCrop()
        {
            FarmField field = CreateField();
            AddPlot(field, FarmRegion, Cell(0), Catnip, 0, false);
            AddPlot(field, FarmRegion, Cell(1), Carrot, 1, false);
            field.WaterAll();

            int grown = field.EndDay();

            Assert.AreEqual(2, grown);
            AssertPlot(GetPlotAt(field, FarmRegion, Cell(0)), Catnip, 1, false);
            AssertPlot(GetPlotAt(field, FarmRegion, Cell(1)), Carrot, 2, false);
        }

        [Test]
        public void SeasonTurn_GrowthBeforeClear_SavesCropRipeningThatNight()
        {
            Vector2Int cell = Cell(0);

            // 봄의 마지막 밤: 그날의 성장이 먼저고 정리가 그 다음이다. 그 밤에 다 자란 당근은 남는다.
            FarmField field = CreateField();
            AddPlot(field, FarmRegion, cell, Carrot, CarrotDays - 1, true);
            field.EndDay();
            Assert.AreEqual(0, field.ClearOutOfSeason(Season.Summer));
            Assert.IsTrue(field.IsMature(GetPlotAt(field, FarmRegion, cell)));

            // 순서를 뒤집으면 같은 당근이 사라진다. 순서가 결과를 바꾼다.
            FarmField reversed = CreateField();
            AddPlot(reversed, FarmRegion, cell, Carrot, CarrotDays - 1, true);
            Assert.AreEqual(1, reversed.ClearOutOfSeason(Season.Summer));
            reversed.EndDay();
            AssertPlot(GetPlotAt(reversed, FarmRegion, cell), NoCrop, 0, false);
        }

        [Test]
        public void SeasonTurn_ThroughSummerIntoAutumn_DoesNotBringCropBack()
        {
            FarmField field = CreateField();
            Vector2Int cell = Cell(0);
            AddPlot(field, FarmRegion, cell, Carrot, 1, false);

            Assert.AreEqual(1, field.ClearOutOfSeason(Season.Summer));

            // 당근은 가을에 자라지만 여름의 첫날에 이미 지워졌다. 마지막 계절만 보는 구현은 당근을 남긴다.
            Assert.AreEqual(0, field.ClearOutOfSeason(Season.Autumn));
            AssertPlot(GetPlotAt(field, FarmRegion, cell), NoCrop, 0, false);
        }

        [Test]
        public void ClearOutOfSeason_FullField_DoesNotAllocate()
        {
            FarmField field = CreateField();
            for (int x = 0; x < RowPlotCount; x++)
            {
                AddPlot(field, FarmRegion, Cell(x), NoCrop, 0, false);
            }

            // 재는 호출이 빈 순회가 되지 않게 델리게이트 안에서 다시 심는다. 이미 작물이 있는 칸은 false 로 돌아온다.
            int cleared = 0;
            TestDelegate measured = () =>
            {
                for (int x = 0; x < RowPlotCount; x++)
                {
                    field.Plant(FarmRegion, Cell(x), x % 2 == 0 ? Carrot : Catnip);
                }

                cleared = field.ClearOutOfSeason(Season.Summer);
            };

            // 재는 델리게이트를 미리 한 번 부른다. 처음 불릴 때 한 번만 생기는 할당을 재는 구간 밖으로 뺀다.
            measured();
            Assert.AreEqual(HalfRowPlotCount, cleared, "준비: 당근 열셋이 지워진다");
            cleared = 0;

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            Assert.AreEqual(HalfRowPlotCount, cleared, "재는 호출이 당근을 다시 심고 지우지 않았다");
            Assert.AreEqual(RowPlotCount, field.Count);
        }

        [Test]
        public void WaterAll_FullField_DoesNotAllocate()
        {
            FarmField field = CreateField();
            for (int x = 0; x < RowPlotCount; x++)
            {
                AddPlot(field, FarmRegion, Cell(x), x % 2 == 0 ? Pumpkin : NoCrop, 0, false);
            }

            // 재는 호출이 빈 순회가 되지 않게 델리게이트 안에서 하루를 넘겨 물 표시를 지운다.
            int watered = 0;
            TestDelegate measured = () =>
            {
                field.EndDay();
                watered = field.WaterAll();
            };

            // 재는 델리게이트를 미리 한 번 부른다. 처음 불릴 때 한 번만 생기는 할당을 재는 구간 밖으로 뺀다.
            measured();
            Assert.AreEqual(RowPlotCount, watered, "준비: 마른 스물여섯 칸이 전부 젖는다");
            watered = 0;

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            Assert.AreEqual(RowPlotCount, watered, "재는 호출이 밭을 다시 적시지 않았다");
            for (int x = 0; x < RowPlotCount; x += 2)
            {
                Assert.AreEqual(1, GetPlotAt(field, FarmRegion, Cell(x)).GrowthDays, "재는 호출에서 자라지 않은 호박이 있다");
            }
        }

        [Test]
        public void CountDryCrops_MixedField_CountsDryGrowingCropsButNotEmptySoil()
        {
            FarmField field = CreateMixedField();

            // 마른 칸은 빈 흙 + 덜 자란 셋이다. 물 일꾼이 일할 까닭은 덜 자란 셋뿐이다 (다 자란 당근과 빈 흙은 물로 바뀌는 것이 없다).
            Assert.AreEqual(4, field.CountDry(), "준비: 마른 칸");
            Assert.AreEqual(3, field.CountDryCrops());
        }

        [Test]
        public void CountDryCrops_OnlyEmptySoilOrWatered_IsZero()
        {
            FarmField field = CreateField();
            AddPlot(field, FarmRegion, Cell(0), NoCrop, 0, false);
            AddPlot(field, FarmRegion, Cell(1), NoCrop, 0, false);
            AddPlot(field, FarmRegion, Cell(2), Pumpkin, 1, true);

            Assert.AreEqual(2, field.CountDry(), "준비: 빈 흙 둘이 마르다");
            Assert.AreEqual(0, field.CountDryCrops());
            Assert.AreEqual(0, field.CountDryCrops(Season.Autumn));
        }

        [Test]
        public void CountDryCrops_WithSeason_SameBeforeAndAfterClearOutOfSeason()
        {
            FarmField field = CreateMixedField();

            // 여름에 자라는 것은 덜 자란 캣닢 하나다. 정리가 지울 당근과 호박은 정리 전에도 세지 않는다.
            int before = field.CountDryCrops(Season.Summer);
            field.ClearOutOfSeason(Season.Summer);

            Assert.AreEqual(1, before);
            Assert.AreEqual(before, field.CountDryCrops(Season.Summer), "정리 뒤의 값이 다르다");
            Assert.AreEqual(before, field.CountDryCrops(), "정리 뒤에는 계절을 묻지 않아도 같아야 한다");
        }

        [Test]
        public void CountDryCrops_FullField_DoesNotAllocate()
        {
            FarmField field = CreateField();
            for (int x = 0; x < RowPlotCount; x++)
            {
                AddPlot(field, FarmRegion, Cell(x), x % 2 == 0 ? Pumpkin : NoCrop, 0, false);
            }

            int count = 0;
            TestDelegate measured = () => { count = field.CountDryCrops() + field.CountDryCrops(Season.Autumn); };
            measured();
            Assert.AreEqual(HalfRowPlotCount * 2, count, "준비: 마른 호박 열셋을 두 번 센다");
            count = 0;

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            Assert.AreEqual(HalfRowPlotCount * 2, count, "재는 호출이 돌지 않았다");
        }

        private static FarmField CreateField()
        {
            return new FarmField(IsFakeSoil, GetFakeDaysToGrow, CanFakeGrowIn);
        }

        // 갈린 빈 흙, 덜 자란 당근, 다 자란 당근, 덜 자란 캣닢, 심기만 한 호박.
        private static FarmField CreateMixedField()
        {
            FarmField field = CreateField();
            AddPlot(field, FarmRegion, Cell(0), NoCrop, 0, false);
            AddPlot(field, FarmRegion, Cell(1), Carrot, 1, false);
            AddPlot(field, FarmRegion, Cell(2), Carrot, CarrotDays, false);
            AddPlot(field, FarmRegion, Cell(3), Catnip, 1, false);
            AddPlot(field, FarmRegion, Cell(4), Pumpkin, 0, false);
            return field;
        }

        private static void AssertMixedFieldAfterSummer(FarmField field)
        {
            Assert.AreEqual(5, field.Count);
            AssertPlot(GetPlotAt(field, FarmRegion, Cell(0)), NoCrop, 0, false);
            AssertPlot(GetPlotAt(field, FarmRegion, Cell(1)), NoCrop, 0, false);
            AssertPlot(GetPlotAt(field, FarmRegion, Cell(2)), Carrot, CarrotDays, false);
            AssertPlot(GetPlotAt(field, FarmRegion, Cell(3)), Catnip, 1, false);
            AssertPlot(GetPlotAt(field, FarmRegion, Cell(4)), NoCrop, 0, false);
        }

        private static bool IsFakeSoil(string regionId, Vector2Int cell)
        {
            return regionId == FarmRegion || regionId == VillageRegion;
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
                case Tomato:
                    return TomatoDays;
                case Radish:
                    return RadishDays;
                case Cabbage:
                    return CabbageDays;
                default:
                    return 0;
            }
        }

        private static bool CanFakeGrowIn(string cropId, Season season)
        {
            switch (cropId)
            {
                case Catnip:
                    return season == Season.Spring || season == Season.Summer;
                case Carrot:
                    return season == Season.Spring || season == Season.Autumn;
                case Pumpkin:
                    return season == Season.Autumn;
                case Tomato:
                    return season == Season.Summer;
                case Radish:
                    return season == Season.Winter;
                case Cabbage:
                    return season == Season.Autumn || season == Season.Winter;
                default:
                    return false;
            }
        }

        private static Vector2Int Cell(int x)
        {
            return new Vector2Int(x, 0);
        }

        private static void AddPlot(
            FarmField field, string regionId, Vector2Int cell, string cropId, int growthDays, bool isWatered)
        {
            Assert.IsTrue(field.Add(new FarmPlot(regionId, cell, cropId, growthDays, isWatered)), "준비: 기록을 더하지 못했다");
        }

        private static FarmPlot GetPlotAt(FarmField field, string regionId, Vector2Int cell)
        {
            Assert.IsTrue(field.TryGet(regionId, cell, out FarmPlot plot), "기록이 없다: " + regionId + " " + cell);
            return plot;
        }

        private static void AssertPlot(FarmPlot plot, string cropId, int growthDays, bool isWatered)
        {
            Assert.AreEqual(cropId, plot.CropId);
            Assert.AreEqual(growthDays, plot.GrowthDays);
            Assert.AreEqual(isWatered, plot.IsWatered);
        }
    }
}
