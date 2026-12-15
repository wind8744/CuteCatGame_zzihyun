using System.Collections.Generic;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// "farm" 섹션 버전 2 의 밭의 단계: 쓰기, 읽기, 고쳐 읽는 규칙을 Unity 오브젝트 없이 확인한다 (M11 S2, 설계 §3).
    /// 가짜 규칙의 흙: Farm 의 y 0 줄에서 x 0..3 은 처음부터, x 4..5 는 1 단계에, y 1 줄의 x 0..5 는 2 단계에 열린다. 끝 단계는 2 다.
    /// 가짜 이사: 예전 지도의 흙이던 Farm (0, 1) 이 지금의 (1, 0) 으로 옮겨 갔다. (0, 1) 은 지금 2 단계에 열리는 칸이기도 하다 (실제 지도의 Farm (5..8, 9) 와 같은 겹침).
    /// </summary>
    public sealed class FarmSaveCodecLevelTests
    {
        // 한 번 넓힌 밭: 처음부터 열린 칸의 물 준 Catnip 하나와 1 단계에 열린 칸의 갈린 빈 흙 하나. 한 번 통과한 뒤에는 고치지 않는다.
        private const string LevelOneGolden =
            "{\"_plots\":["
            + "{\"_regionId\":\"Farm\",\"_cellX\":0,\"_cellY\":0,\"_cropId\":\"Catnip\",\"_growthDays\":1,\"_watered\":1},"
            + "{\"_regionId\":\"Farm\",\"_cellX\":4,\"_cellY\":0,\"_cropId\":\"\",\"_growthDays\":0,\"_watered\":0}"
            + "],\"_harvestedToday\":0,\"_level\":1}";

        // 버전 1 의 글자 (단계의 칸이 없다): 처음부터 열린 칸의 기록 둘.
        private const string LegacyTwoPlots =
            "{\"_plots\":["
            + "{\"_regionId\":\"Farm\",\"_cellX\":0,\"_cellY\":0,\"_cropId\":\"Catnip\",\"_growthDays\":1,\"_watered\":1},"
            + "{\"_regionId\":\"Farm\",\"_cellX\":3,\"_cellY\":0,\"_cropId\":\"\",\"_growthDays\":0,\"_watered\":0}"
            + "],\"_harvestedToday\":1}";

        private const string FarmId = "Farm";
        private const string CatnipId = "Catnip";
        private const int CatnipDays = 2;
        private const int MaxLevel = 2;
        private const int LegacyVersion = 1;

        private const int BaseMaxX = 3;
        private const int FirstStageMaxX = 5;
        private const int SecondStageY = 1;

        // 끝 단계를 넘는 저장된 단계 (수치를 줄인 뒤의 옛 저장에서 생긴다).
        private const int LevelAboveMax = 7;

        [Test]
        public void CurrentVersion_IsTwo()
        {
            // 단계의 칸이 붙으면서 올렸다. 옛 빌드가 이 섹션을 읽고 단계를 지운 채 덮어쓰지 못하게 한다.
            Assert.AreEqual(2, FarmSaveCodec.CurrentVersion);
        }

        [Test]
        public void Capture_ExpandedField_MatchesGolden()
        {
            FarmField field = CreateField();
            Assert.IsTrue(field.Expand());
            Assert.IsTrue(field.Add(new FarmPlot(FarmId, BaseCell(), CatnipId, 1, true)));
            Assert.IsTrue(field.Add(new FarmPlot(FarmId, FirstStageCell(), string.Empty, 0, false)));

            string json = JsonUtility.ToJson(FarmSaveCodec.Capture(field));

            Assert.AreEqual(LevelOneGolden, json);
        }

        [Test]
        public void Restore_LevelOneGolden_RestoresLevelAndBothPlots()
        {
            FarmField field = CreateField();

            int adjusted = FarmSaveCodec.Restore(JsonUtility.FromJson<FarmSaveData>(LevelOneGolden), field);

            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(1, field.Level);
            Assert.AreEqual(2, field.Count);
            Assert.IsTrue(field.TryGet(FarmId, FirstStageCell(), out _), "넓힌 칸의 기록이 사라졌다");
            Assert.IsFalse(field.IsSoil(FarmId, SecondStageCell()), "저장된 단계보다 높은 칸이 열렸다");
            Assert.AreEqual(LevelOneGolden, JsonUtility.ToJson(FarmSaveCodec.Capture(field)), "읽은 것을 다시 쓰면 같은 글자다");
        }

        [Test]
        public void Restore_LegacyText_ReadsLevelZeroAndKeepsEveryPlot()
        {
            FarmField field = CreateField();

            int adjusted = FarmSaveCodec.Restore(
                LegacyVersion, JsonUtility.FromJson<FarmSaveData>(LegacyTwoPlots), field, MovePreviousCell);

            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(0, field.Level, "버전 1 의 저장이 넓힌 밭으로 읽혔다");
            Assert.AreEqual(2, field.Count, "버전 1 의 기록이 줄었다");
            Assert.AreEqual(1, field.HarvestedToday);

            // 읽은 뒤에도 넓힐 수 있다 (끝 단계는 저장이 아니라 수치에서 온다).
            Assert.AreEqual(MaxLevel, field.MaxLevel);
            Assert.IsTrue(field.Expand());
        }

        [Test]
        public void Restore_PlotAboveSavedLevel_RaisesLevelToThatCell()
        {
            FarmField field = CreateField();

            // 단계는 0 으로 적혔는데 2 단계에 열리는 칸에 작물이 있다. 기록을 버리지 않고 밭을 그 단계까지 넓힌 것으로 읽는다.
            var data = new FarmSaveData(
                new List<FarmPlotSaveData>
                {
                    new FarmPlotSaveData(FarmId, 0, 0, CatnipId, 1, 1),
                    new FarmPlotSaveData(FarmId, 2, SecondStageY, CatnipId, 1, 0),
                },
                0,
                0);

            int adjusted = FarmSaveCodec.Restore(data, field);

            Assert.AreEqual(0, adjusted, "단계를 고친 것은 기록을 고친 수에 세지 않는다");
            Assert.AreEqual(MaxLevel, field.Level);
            Assert.AreEqual(2, field.Count);
            Assert.IsTrue(field.TryGet(FarmId, new Vector2Int(2, SecondStageY), out FarmPlot plot));
            Assert.AreEqual(CatnipId, plot.CropId);
            Assert.IsTrue(field.IsSoil(FarmId, FirstStageCell()), "사이의 단계의 칸도 함께 열린다");
        }

        [Test]
        public void Restore_PlotOneLevelAboveSaved_RaisesOnlyAsFarAsNeeded()
        {
            FarmField field = CreateField();
            var data = new FarmSaveData(
                new List<FarmPlotSaveData> { new FarmPlotSaveData(FarmId, BaseMaxX + 1, 0, string.Empty, 0, 0) }, 0, 0);

            FarmSaveCodec.Restore(data, field);

            Assert.AreEqual(1, field.Level);
            Assert.IsFalse(field.IsSoil(FarmId, SecondStageCell()));
        }

        [Test]
        public void Restore_LevelAboveMax_ClampsToMax()
        {
            FarmField field = CreateField();
            var data = new FarmSaveData(
                new List<FarmPlotSaveData> { new FarmPlotSaveData(FarmId, 2, SecondStageY, CatnipId, 1, 0) }, 0, LevelAboveMax);

            int adjusted = FarmSaveCodec.Restore(data, field);

            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(MaxLevel, field.Level);
            Assert.AreEqual(1, field.Count);
        }

        [Test]
        public void Restore_NegativeLevel_ThrowsBeforeTouchingTheField()
        {
            FarmField field = CreateField();
            var data = new FarmSaveData(
                new List<FarmPlotSaveData> { new FarmPlotSaveData(FarmId, 0, 0, CatnipId, 1, 1) }, 0, -1);

            Assert.Throws<InvalidDataException>(() => FarmSaveCodec.Restore(data, field));
            Assert.Throws<InvalidDataException>(() => FarmSaveCodec.Restore(LegacyVersion, data, field, null));

            Assert.AreEqual(0, field.Count);
            Assert.AreEqual(0, field.Level);
        }

        [Test]
        public void Restore_LegacyPlotOnExpansionCell_IsNotSoilAndDoesNotRaiseLevel()
        {
            FarmField field = CreateField();

            // 버전 1 의 빌드에는 넓히면 열리는 칸이 흙이 아니었다. 그때처럼 건너뛴다 (공짜로 넓어지지 않는다).
            var data = new FarmSaveData(
                new List<FarmPlotSaveData>
                {
                    new FarmPlotSaveData(FarmId, 0, 0, CatnipId, 1, 1),
                    new FarmPlotSaveData(FarmId, BaseMaxX + 1, 0, CatnipId, 1, 0),
                },
                0);

            int adjusted = FarmSaveCodec.Restore(LegacyVersion, data, field, null);

            Assert.AreEqual(1, adjusted);
            Assert.AreEqual(0, field.Level);
            Assert.AreEqual(1, field.Count);
        }

        [Test]
        public void Restore_LegacyPlotOnPreviousSoilThatIsNowExpansionCell_MovesIt()
        {
            FarmField field = CreateField();

            // 예전 지도의 흙 (0, 1) 은 지금 2 단계에 열리는 칸과 겹친다. 버전 1 의 기록이면 예전 지도의 것이다: 옮겨 읽고 단계는 그대로다.
            var data = new FarmSaveData(
                new List<FarmPlotSaveData> { new FarmPlotSaveData(FarmId, 0, SecondStageY, CatnipId, 1, 1) }, 0);

            int adjusted = FarmSaveCodec.Restore(LegacyVersion, data, field, MovePreviousCell);

            Assert.AreEqual(1, adjusted, "옮긴 기록은 고친 기록이다");
            Assert.AreEqual(0, field.Level, "예전 지도의 기록이 밭을 넓혔다");
            Assert.AreEqual(1, field.Count);
            Assert.IsTrue(field.TryGet(FarmId, MovedCell(), out FarmPlot plot), "예전 흙의 기록이 옮겨 간 칸에 없다");
            Assert.AreEqual(CatnipId, plot.CropId);
            Assert.IsTrue(plot.IsWatered);
        }

        [Test]
        public void Restore_CurrentPlotOnExpansionCellThatWasPreviousSoil_StaysInPlace()
        {
            FarmField field = CreateField();

            // 버전 2 의 저장에는 예전 지도의 칸이 남아 있지 않다. 같은 칸이라도 넓힌 밭의 기록이다: 옮기지 않는다.
            var data = new FarmSaveData(
                new List<FarmPlotSaveData> { new FarmPlotSaveData(FarmId, 0, SecondStageY, CatnipId, 1, 1) }, 0, MaxLevel);

            int adjusted = FarmSaveCodec.Restore(FarmSaveCodec.CurrentVersion, data, field, MovePreviousCell);

            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(MaxLevel, field.Level);
            Assert.IsTrue(field.TryGet(FarmId, SecondStageCell(), out _), "넓힌 칸의 기록이 옮겨졌다");
            Assert.IsFalse(field.TryGet(FarmId, MovedCell(), out _));
        }

        [TestCase("NullElement")]
        [TestCase("EmptyRegionId")]
        [TestCase("NegativeGrowth")]
        [TestCase("WateredTwo")]
        [TestCase("GrowthWithoutCrop")]
        [TestCase("DuplicateCell")]
        public void Restore_OneBrokenPlotInExpandedField_KeepsLevelAndDropsOnlyThatPlot(string kind)
        {
            FarmField field = CreateField();

            // 재화를 치르고 끝까지 넓힌 밭이다. 정상 기록 둘 (처음의 칸, 1 단계의 칸) 사이에 잘못된 기록 하나가 있다.
            // M11 R2: 던지면 섹션이 통째로 버려져 단계가 0 이 되고 다음 저장이 그것을 덮어쓴다. 단계와 다른 기록은 살린다.
            var data = new FarmSaveData(
                new List<FarmPlotSaveData>
                {
                    new FarmPlotSaveData(FarmId, 0, 0, CatnipId, 1, 1),
                    CreateBrokenPlot(kind),
                    new FarmPlotSaveData(FarmId, BaseMaxX + 1, 0, string.Empty, 0, 0),
                },
                1,
                MaxLevel);

            int adjusted = FarmSaveCodec.Restore(data, field);

            Assert.AreEqual(1, adjusted, "잘못된 기록 하나만 고친 곳으로 센다");
            Assert.AreEqual(MaxLevel, field.Level, "기록 하나 때문에 넓힌 단계를 잃었다");
            Assert.AreEqual(2, field.Count, "잘못된 기록만 빠져야 한다");
            Assert.IsTrue(field.TryGet(FarmId, BaseCell(), out FarmPlot first));
            Assert.AreEqual(CatnipId, first.CropId);
            Assert.AreEqual(1, first.GrowthDays, "같은 칸의 둘째 기록이 첫 기록을 덮었다");
            Assert.IsTrue(field.TryGet(FarmId, FirstStageCell(), out _), "잘못된 기록 뒤의 정상 기록이 빠졌다");
            Assert.AreEqual(1, field.HarvestedToday);
        }

        [Test]
        public void Restore_BrokenPlotOnHigherStageCell_DoesNotRaiseLevel()
        {
            FarmField field = CreateField();

            // 2 단계의 칸에 있지만 값이 잘못된 기록이다. 버리는 기록 때문에 밭이 넓어지지 않는다.
            var data = new FarmSaveData(
                new List<FarmPlotSaveData> { new FarmPlotSaveData(FarmId, 2, SecondStageY, CatnipId, -1, 0) }, 0, 0);

            int adjusted = FarmSaveCodec.Restore(data, field);

            Assert.AreEqual(1, adjusted);
            Assert.AreEqual(0, field.Level);
            Assert.AreEqual(0, field.Count);
        }

        [Test]
        public void Restore_CurrentPlotAboveLoweredMaxLevel_IsDroppedNotMoved()
        {
            // 끝 단계를 1 로 줄인 빌드가 2 단계까지 넓힌 버전 2 의 저장을 읽는다. 2 단계의 칸 (0, 1) 은 이제 흙이 아니다.
            // 그 칸은 예전 지도의 흙이기도 했지만, 버전 2 의 기록은 예전 지도의 것이 아니다: 옮기지 않고 버린다 (M11 R2).
            var field = new FarmField(GetSoilLevel, MaxLevel - 1, GetDaysToGrow, GrowsAlways);
            var data = new FarmSaveData(
                new List<FarmPlotSaveData>
                {
                    new FarmPlotSaveData(FarmId, 0, 0, CatnipId, 1, 1),
                    new FarmPlotSaveData(FarmId, 0, SecondStageY, CatnipId, 1, 1),
                },
                0,
                MaxLevel);

            int adjusted = FarmSaveCodec.Restore(FarmSaveCodec.CurrentVersion, data, field, MovePreviousCell);

            Assert.AreEqual(1, adjusted);
            Assert.AreEqual(MaxLevel - 1, field.Level, "저장된 단계는 끝 단계로 잘린다");
            Assert.AreEqual(1, field.Count);
            Assert.IsFalse(field.TryGet(FarmId, MovedCell(), out _), "버전 2 의 기록이 예전 지도의 규칙으로 옮겨졌다");
        }

        [Test]
        public void Restore_FullyExpandedField_KeepsEveryPlot()
        {
            FarmField source = CreateField();
            source.SetLevel(MaxLevel);
            int expected = 0;
            for (int y = 0; y <= SecondStageY; y++)
            {
                for (int x = 0; x <= FirstStageMaxX; x++)
                {
                    Assert.IsTrue(source.Till(FarmId, new Vector2Int(x, y)));
                    expected++;
                }
            }

            string json = JsonUtility.ToJson(FarmSaveCodec.Capture(source));
            FarmField restored = CreateField();
            int adjusted = FarmSaveCodec.Restore(JsonUtility.FromJson<FarmSaveData>(json), restored);

            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(MaxLevel, restored.Level);
            Assert.AreEqual(expected, restored.Count, "넓힌 밭의 기록이 복원에서 줄었다");
        }

        private static FarmField CreateField()
        {
            return new FarmField(GetSoilLevel, MaxLevel, GetDaysToGrow, GrowsAlways);
        }

        private static int GetSoilLevel(string regionId, Vector2Int cell)
        {
            if (regionId != FarmId || cell.x < 0 || cell.x > FirstStageMaxX)
            {
                return FarmField.NotSoil;
            }

            if (cell.y == 0)
            {
                return cell.x <= BaseMaxX ? 0 : 1;
            }

            return cell.y == SecondStageY ? MaxLevel : FarmField.NotSoil;
        }

        private static bool MovePreviousCell(string regionId, Vector2Int previousCell, out Vector2Int cell)
        {
            if (regionId == FarmId && previousCell == SecondStageCell())
            {
                cell = MovedCell();
                return true;
            }

            cell = previousCell;
            return false;
        }

        // 이 주인이 스스로는 쓰지 않는 기록을 종류 이름으로 만든다. 자리는 처음부터 열린 칸 (1, 0) 이다 (같은 칸의 둘째 기록만 (0, 0)).
        private static FarmPlotSaveData CreateBrokenPlot(string kind)
        {
            switch (kind)
            {
                case "NullElement":
                    return null;
                case "EmptyRegionId":
                    return new FarmPlotSaveData(string.Empty, 1, 0, CatnipId, 1, 0);
                case "NegativeGrowth":
                    return new FarmPlotSaveData(FarmId, 1, 0, CatnipId, -1, 0);
                case "WateredTwo":
                    return new FarmPlotSaveData(FarmId, 1, 0, CatnipId, 1, 2);
                case "GrowthWithoutCrop":
                    return new FarmPlotSaveData(FarmId, 1, 0, string.Empty, 1, 0);
                case "DuplicateCell":
                    return new FarmPlotSaveData(FarmId, 0, 0, CatnipId, 0, 0);
                default:
                    throw new System.ArgumentException("모르는 종류: " + kind, nameof(kind));
            }
        }

        private static int GetDaysToGrow(string cropId)
        {
            return cropId == CatnipId ? CatnipDays : 0;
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

        private static Vector2Int MovedCell()
        {
            return new Vector2Int(1, 0);
        }
    }
}
