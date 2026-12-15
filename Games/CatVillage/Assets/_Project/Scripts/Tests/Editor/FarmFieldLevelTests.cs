using System;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 밭의 단계와 단계에 따른 흙 판정을 Unity 오브젝트 없이 확인한다 (M11 S2).
    /// 가짜 규칙의 흙: Farm 의 y 0 줄에서 x 0..3 은 처음부터, x 4..5 는 1 단계에, y 1 줄의 x 0..5 는 2 단계에 열린다. (9, 9) 는 끝 단계(2)를 넘는 3 단계의 칸이다.
    /// </summary>
    public sealed class FarmFieldLevelTests
    {
        private const string FarmRegion = "Farm";
        private const string Catnip = "Catnip";
        private const int CatnipDays = 2;
        private const int MaxLevel = 2;

        // 가짜 규칙의 경계.
        private const int BaseMaxX = 3;
        private const int FirstStageMaxX = 5;
        private const int SecondStageY = 1;
        private const int BeyondMaxLevel = 3;

        // 단계마다의 흙 칸의 수: 처음 4, 1 단계 +2, 2 단계 +6.
        private const int BaseCellCount = 4;
        private const int FirstStageCellCount = 2;

        [Test]
        public void NewField_StartsAtLevelZero()
        {
            FarmField field = CreateField();

            Assert.AreEqual(0, field.Level);
            Assert.AreEqual(MaxLevel, field.MaxLevel);
        }

        [Test]
        public void Constructor_InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new FarmField(null, MaxLevel, GetDaysToGrow, GrowsAlways));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FarmField(GetSoilLevel, -1, GetDaysToGrow, GrowsAlways));
            Assert.Throws<ArgumentNullException>(() => new FarmField(GetSoilLevel, MaxLevel, null, GrowsAlways));
            Assert.Throws<ArgumentNullException>(() => new FarmField(GetSoilLevel, MaxLevel, GetDaysToGrow, null));
        }

        [Test]
        public void IsSoil_AtLevelZero_OnlyBaseCellsAreSoil()
        {
            FarmField field = CreateField();

            Assert.IsTrue(field.IsSoil(FarmRegion, BaseCell()), "처음부터 열린 칸");
            Assert.IsFalse(field.IsSoil(FarmRegion, FirstStageCell()), "1 단계에 열리는 칸이 0 단계에서 흙이다");
            Assert.IsFalse(field.IsSoil(FarmRegion, SecondStageCell()), "2 단계에 열리는 칸이 0 단계에서 흙이다");
            Assert.IsFalse(field.IsSoil(FarmRegion, GrassCell()), "풀밭");
            Assert.IsFalse(field.IsSoil(string.Empty, BaseCell()), "지역 id 가 비었다");
        }

        [Test]
        public void GetSoilLevel_AnyLevel_AnswersTheOpeningLevel()
        {
            FarmField field = CreateField();

            // 지금 단계와 무관하다. 복원이 저장된 단계보다 높은 칸의 기록을 알아보는 데 쓴다.
            Assert.AreEqual(0, field.GetSoilLevel(FarmRegion, BaseCell()));
            Assert.AreEqual(1, field.GetSoilLevel(FarmRegion, FirstStageCell()));
            Assert.AreEqual(MaxLevel, field.GetSoilLevel(FarmRegion, SecondStageCell()));
            Assert.AreEqual(FarmField.NotSoil, field.GetSoilLevel(FarmRegion, GrassCell()), "풀밭");
            Assert.AreEqual(FarmField.NotSoil, field.GetSoilLevel(FarmRegion, BeyondCell()), "끝 단계를 넘는 단계의 칸은 열릴 수 없으니 흙이 아니다");
            Assert.AreEqual(FarmField.NotSoil, field.GetSoilLevel(null, BaseCell()), "지역 id 가 없다");
        }

        [Test]
        public void LockedCell_AtLevelZero_OffersNoWorkAndCannotBeTilled()
        {
            FarmField field = CreateField();
            Vector2Int locked = FirstStageCell();

            // 잠긴 칸은 걷는 풀밭이다. 빈손에도 씨앗에도 밭일이 제안되지 않는다.
            Assert.AreEqual(FarmAction.None, field.GetAction(FarmRegion, locked, ItemKind.None, string.Empty));
            Assert.AreEqual(FarmAction.None, field.GetAction(FarmRegion, locked, ItemKind.Seed, Catnip));
            Assert.IsFalse(field.Till(FarmRegion, locked), "잠긴 칸이 갈렸다");
            Assert.IsFalse(field.Add(new FarmPlot(FarmRegion, locked, string.Empty, 0, false)), "잠긴 칸에 기록이 들어갔다");
            Assert.AreEqual(0, field.Count);
        }

        [Test]
        public void Expand_OpensThatStageOnly()
        {
            FarmField field = CreateField();

            Assert.IsTrue(field.Expand());

            Assert.AreEqual(1, field.Level);
            Assert.IsTrue(field.IsSoil(FarmRegion, FirstStageCell()), "넓혔는데 1 단계의 칸이 흙이 아니다");
            Assert.IsFalse(field.IsSoil(FarmRegion, SecondStageCell()), "1 단계에서 2 단계의 칸이 열렸다");
            Assert.AreEqual(0, field.Count, "넓히는 것만으로 기록이 생겼다 (갈아야 생긴다)");
            Assert.AreEqual(FarmAction.Till, field.GetAction(FarmRegion, FirstStageCell(), ItemKind.None, string.Empty));
            Assert.AreEqual(FarmAction.None, field.GetAction(FarmRegion, SecondStageCell(), ItemKind.None, string.Empty));
        }

        [Test]
        public void Expand_AtMaxLevel_ReturnsFalseAndChangesNothing()
        {
            FarmField field = CreateField();
            Assert.IsTrue(field.Expand());
            Assert.IsTrue(field.Expand());

            Assert.IsFalse(field.Expand(), "끝 단계에서 또 넓어졌다");

            Assert.AreEqual(MaxLevel, field.Level);
            Assert.IsFalse(field.IsSoil(FarmRegion, BeyondCell()), "끝 단계를 넘는 칸이 열렸다");
        }

        [Test]
        public void Expand_KeepsEveryExistingPlot()
        {
            FarmField field = CreateField();
            Assert.IsTrue(field.Till(FarmRegion, BaseCell()));
            Assert.IsTrue(field.Plant(FarmRegion, BaseCell(), Catnip));
            Assert.IsTrue(field.Water(FarmRegion, BaseCell()));

            Assert.IsTrue(field.Expand());

            Assert.AreEqual(1, field.Count);
            Assert.IsTrue(field.TryGet(FarmRegion, BaseCell(), out FarmPlot plot));
            Assert.AreEqual(Catnip, plot.CropId);
            Assert.IsTrue(plot.IsWatered);
        }

        [Test]
        public void ExpandedCell_FarmsLikeAnyOtherSoil()
        {
            FarmField field = CreateField();
            Assert.IsTrue(field.Expand());
            Vector2Int cell = FirstStageCell();

            Assert.IsTrue(field.Till(FarmRegion, cell));
            Assert.IsTrue(field.Plant(FarmRegion, cell, Catnip));
            Assert.AreEqual(1, field.CountDry(), "넓힌 칸의 마른 작물이 마른 칸의 수에 없다");
            Assert.AreEqual(1, field.WaterAll(), "비·일꾼의 물이 넓힌 칸을 적시지 않았다");

            // 물 준 날을 일수만큼 넘기면 다 자란다.
            Assert.AreEqual(1, field.EndDay());
            Assert.IsTrue(field.Water(FarmRegion, cell));
            Assert.AreEqual(1, field.EndDay());
            Assert.IsTrue(field.TryGet(FarmRegion, cell, out FarmPlot plot));
            Assert.IsTrue(field.IsMature(plot));
            Assert.IsTrue(field.Harvest(FarmRegion, cell, 1));
        }

        [Test]
        public void CountDryAndWaterAll_LockedCells_AreNeverCounted()
        {
            FarmField field = CreateField();
            for (int x = 0; x <= BaseMaxX; x++)
            {
                Assert.IsTrue(field.Till(FarmRegion, new Vector2Int(x, 0)));
            }

            // 잠긴 칸은 갈 수 없어 기록이 없다. 마른 칸의 수와 한꺼번에 주는 물은 기록만 센다.
            Assert.IsFalse(field.Till(FarmRegion, FirstStageCell()));
            Assert.AreEqual(BaseCellCount, field.CountDry());
            Assert.AreEqual(BaseCellCount, field.WaterAll());

            Assert.IsTrue(field.Expand());
            Assert.AreEqual(0, field.CountDry(), "넓히는 것만으로 마른 칸이 늘었다");
            for (int x = BaseMaxX + 1; x <= FirstStageMaxX; x++)
            {
                Assert.IsTrue(field.Till(FarmRegion, new Vector2Int(x, 0)));
            }

            Assert.AreEqual(FirstStageCellCount, field.CountDry());
        }

        [Test]
        public void SetLevel_RaisesOnlyWithinRange()
        {
            FarmField field = CreateField();

            field.SetLevel(MaxLevel);
            Assert.AreEqual(MaxLevel, field.Level);

            // 단계는 줄지 않는다. 줄이면 열린 칸의 기록이 흙 밖에 남는다.
            Assert.Throws<ArgumentOutOfRangeException>(() => field.SetLevel(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => field.SetLevel(MaxLevel + 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => field.SetLevel(-1));
            Assert.AreEqual(MaxLevel, field.Level);
        }

        [Test]
        public void FieldWithoutLevels_HasEverySoilOpenAndCannotExpand()
        {
            // 흙인가만 답하는 규칙으로 만든 밭 (M10d 까지의 모양): 모든 흙이 처음부터 열려 있다.
            var field = new FarmField(IsAnySoil, GetDaysToGrow);

            Assert.AreEqual(0, field.Level);
            Assert.AreEqual(0, field.MaxLevel);
            Assert.IsFalse(field.Expand());
            Assert.IsTrue(field.IsSoil(FarmRegion, SecondStageCell()));
            Assert.AreEqual(0, field.GetSoilLevel(FarmRegion, SecondStageCell()));
            Assert.AreEqual(FarmField.NotSoil, field.GetSoilLevel(FarmRegion, GrassCell()));
        }

        [Test]
        public void GetAction_OnExpandedField_DoesNotAllocate()
        {
            FarmField field = CreateField();
            field.SetLevel(MaxLevel);
            Assert.IsTrue(field.Till(FarmRegion, SecondStageCell()));

            // 동작 버튼의 제안이 프레임마다 후보 칸마다 묻는다.
            TestDelegate measured = () =>
            {
                field.GetAction(FarmRegion, BaseCell(), ItemKind.None, string.Empty);
                field.GetAction(FarmRegion, SecondStageCell(), ItemKind.Seed, Catnip);
                field.GetAction(FarmRegion, GrassCell(), ItemKind.None, string.Empty);
                field.IsSoil(FarmRegion, BeyondCell());
            };
            measured();

            Assert.That(measured, Is.Not.AllocatingGCMemory());
        }

        private static FarmField CreateField()
        {
            return new FarmField(GetSoilLevel, MaxLevel, GetDaysToGrow, GrowsAlways);
        }

        private static int GetSoilLevel(string regionId, Vector2Int cell)
        {
            if (regionId != FarmRegion)
            {
                return FarmField.NotSoil;
            }

            if (cell == BeyondCell())
            {
                return BeyondMaxLevel;
            }

            if (cell.x < 0 || cell.x > FirstStageMaxX)
            {
                return FarmField.NotSoil;
            }

            if (cell.y == 0)
            {
                return cell.x <= BaseMaxX ? 0 : 1;
            }

            return cell.y == SecondStageY ? MaxLevel : FarmField.NotSoil;
        }

        private static bool IsAnySoil(string regionId, Vector2Int cell)
        {
            return GetSoilLevel(regionId, cell) != FarmField.NotSoil;
        }

        private static int GetDaysToGrow(string cropId)
        {
            return cropId == Catnip ? CatnipDays : 0;
        }

        private static bool GrowsAlways(string cropId, Season season)
        {
            return true;
        }

        private static Vector2Int BaseCell()
        {
            return new Vector2Int(0, 0);
        }

        private static Vector2Int FirstStageCell()
        {
            return new Vector2Int(BaseMaxX + 1, 0);
        }

        private static Vector2Int SecondStageCell()
        {
            return new Vector2Int(0, SecondStageY);
        }

        private static Vector2Int GrassCell()
        {
            return new Vector2Int(FirstStageMaxX + 1, 0);
        }

        private static Vector2Int BeyondCell()
        {
            return new Vector2Int(9, 9);
        }
    }
}
