using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 밭 모델과 "farm" 섹션 DTO 사이의 변환과 복원 검증을 Unity 오브젝트 없이 확인한다.
    /// 흙은 실제 지도와 같은 칸을 흙으로 답하는 가짜 규칙으로 정한다 (골든의 세 칸이 그 안에 있다).
    /// </summary>
    public sealed class FarmSaveCodecTests
    {
        // 물 준 자라는 작물, 다 자란 작물, 다른 지역의 갈린 빈 흙. FarmSaveDataTests 의 골든과 같은 글자다.
        private const string FarmGoldenV1 =
            "{\"_plots\":["
            + "{\"_regionId\":\"Farm\",\"_cellX\":3,\"_cellY\":7,\"_cropId\":\"Catnip\",\"_growthDays\":1,\"_watered\":1},"
            + "{\"_regionId\":\"Farm\",\"_cellX\":4,\"_cellY\":7,\"_cropId\":\"Pumpkin\",\"_growthDays\":4,\"_watered\":0},"
            + "{\"_regionId\":\"Village\",\"_cellX\":9,\"_cellY\":3,\"_cropId\":\"\",\"_growthDays\":0,\"_watered\":0}"
            + "],\"_harvestedToday\":2}";

        // 위의 밭을 지금 버전(2)으로 쓴 글자: 끝에 밭의 단계가 붙는다. 넓히지 않은 밭이라 0 이다. 한 번 통과한 뒤에는 고치지 않는다.
        private const string FarmGoldenV2 =
            "{\"_plots\":["
            + "{\"_regionId\":\"Farm\",\"_cellX\":3,\"_cellY\":7,\"_cropId\":\"Catnip\",\"_growthDays\":1,\"_watered\":1},"
            + "{\"_regionId\":\"Farm\",\"_cellX\":4,\"_cellY\":7,\"_cropId\":\"Pumpkin\",\"_growthDays\":4,\"_watered\":0},"
            + "{\"_regionId\":\"Village\",\"_cellX\":9,\"_cellY\":3,\"_cropId\":\"\",\"_growthDays\":0,\"_watered\":0}"
            + "],\"_harvestedToday\":2,\"_level\":0}";

        // 버전 1 의 새 게임의 farm 섹션.
        private const string EmptyFarmGolden = "{\"_plots\":[],\"_harvestedToday\":0}";

        // 원소에 키가 하나도 없는 밭. JsonUtility 는 문자열 필드가 null 인 원소를 만든다.
        private const string PlotWithoutKeysJson = "{\"_plots\":[{}]}";

        // 넓히기가 없던 때의 섹션 버전. 예전 지도의 흙을 옮겨 읽는 것은 이 버전뿐이다.
        private const int LegacyVersion = 1;

        private const string FarmId = "Farm";
        private const string VillageId = "Village";
        private const string UnknownRegionId = "Moon";
        private const string CatnipId = "Catnip";
        private const string CarrotId = "Carrot";
        private const string PumpkinId = "Pumpkin";
        private const string UnknownCropId = "Ghost";
        private const int CatnipDays = 2;
        private const int CarrotDays = 3;
        private const int PumpkinDays = 4;

        // Catnip 의 일수를 넘는 성장일. 작물의 일수를 줄인 뒤의 옛 저장에서 생긴다.
        private const int OvergrownCatnipDays = 5;
        private const int GoldenPlotCount = 3;
        private const int GoldenHarvestedToday = 2;

        // 가짜 규칙의 흙: Farm 은 x 3..8, y 7..9, Village 는 x 9..12, y 3..4 (지도를 넓히기 전(M10b S4g)의 흙과 같은 칸. 골든이 이 칸을 쓴다).
        private const int FarmSoilMinX = 3;
        private const int FarmSoilMaxX = 8;
        private const int FarmSoilMinY = 7;
        private const int FarmSoilMaxY = 9;
        private const int VillageSoilMinX = 9;
        private const int VillageSoilMaxX = 12;
        private const int VillageSoilMinY = 3;
        private const int VillageSoilMaxY = 4;

        // 골든의 세 칸.
        private const int FirstCellX = 3;
        private const int SecondCellX = 4;
        private const int FarmCellY = 7;
        private const int VillageCellX = 9;
        private const int VillageCellY = 3;

        // Farm 의 흙 바로 왼쪽 풀밭. 가짜 규칙에서 흙이 아니다.
        private const int GrassCellX = 2;

        [Test]
        public void Capture_ThreePlots_MatchesGoldenV2()
        {
            FarmField field = CreateField();
            Assert.IsTrue(field.Add(new FarmPlot(FarmId, FirstCell(), CatnipId, 1, true)));
            Assert.IsTrue(field.Add(new FarmPlot(FarmId, SecondCell(), PumpkinId, PumpkinDays, false)));
            Assert.IsTrue(field.Add(new FarmPlot(VillageId, VillageCell(), string.Empty, 0, false)));
            field.SetHarvestedToday(GoldenHarvestedToday);

            string json = JsonUtility.ToJson(FarmSaveCodec.Capture(field));

            // 버전 1 의 글자에 단계 0 이 붙은 것이 버전 2 다. 앞의 글자는 한 글자도 다르지 않다.
            Assert.AreEqual(FarmGoldenV2, json);
            StringAssert.StartsWith(FarmGoldenV1.Substring(0, FarmGoldenV1.Length - 1), json);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void Restore_GoldenV1_RebuildsField(int version)
        {
            FarmField field = CreateField();

            // 단계의 칸이 없는 글자는 어느 버전으로 읽어도 넓히지 않은 밭이다.
            int adjusted = FarmSaveCodec.Restore(version, JsonUtility.FromJson<FarmSaveData>(FarmGoldenV1), field, null);

            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(GoldenPlotCount, field.Count);
            AssertPlot(field.GetPlot(0), FarmId, FirstCell(), CatnipId, 1, true);
            AssertPlot(field.GetPlot(1), FarmId, SecondCell(), PumpkinId, PumpkinDays, false);
            AssertPlot(field.GetPlot(2), VillageId, VillageCell(), string.Empty, 0, false);
            Assert.IsFalse(field.IsMature(field.GetPlot(0)), "하루 자란 Catnip 은 아직 다 자라지 않았다");
            Assert.IsTrue(field.IsMature(field.GetPlot(1)), "나흘 자란 Pumpkin 은 다 자랐다");
            Assert.AreEqual(GoldenHarvestedToday, field.HarvestedToday);
            Assert.AreEqual(0, field.Level, "단계가 없는 저장은 넓히지 않은 밭이다");
        }

        [Test]
        public void Restore_GoldenV1ThenCapture_WritesGoldenV2()
        {
            FarmField field = CreateField();
            FarmSaveCodec.Restore(1, JsonUtility.FromJson<FarmSaveData>(FarmGoldenV1), field, null);

            string json = JsonUtility.ToJson(FarmSaveCodec.Capture(field));

            // 버전 1 을 읽어 다시 쓰면 기록은 그대로고 단계 0 만 붙는다.
            Assert.AreEqual(FarmGoldenV2, json);
        }

        [Test]
        public void Restore_ThenCapture_RoundTripsGoldenV2()
        {
            FarmField field = CreateField();
            FarmSaveCodec.Restore(JsonUtility.FromJson<FarmSaveData>(FarmGoldenV2), field);

            string json = JsonUtility.ToJson(FarmSaveCodec.Capture(field));

            Assert.AreEqual(FarmGoldenV2, json);
        }

        [Test]
        public void Restore_NullData_Throws()
        {
            FarmField field = CreateField();

            // 빈 섹션을 읽으면 DTO 가 null 이다.
            Assert.Throws<InvalidDataException>(() => FarmSaveCodec.Restore(null, field));

            Assert.AreEqual(0, field.Count);
        }

        [Test]
        public void Restore_NegativeLevel_ThrowsBeforeTouchingTheField()
        {
            FarmField field = CreateField();
            var data = new FarmSaveData(new List<FarmPlotSaveData> { CreateGoodPlot() }, 0, -1);

            // 섹션 전체가 뜻이 없는 경우만 던진다 (빈 섹션과 음수 단계).
            Assert.Throws<InvalidDataException>(() => FarmSaveCodec.Restore(data, field));

            Assert.AreEqual(0, field.Count, "던지기 전에 밭에 기록을 넣었다");
        }

        [TestCase("NullPlotElement")]
        [TestCase("EmptyRegionId")]
        [TestCase("NullRegionId")]
        [TestCase("NegativeGrowth")]
        [TestCase("WateredTwo")]
        [TestCase("GrowthWithoutCrop")]
        [TestCase("NullCropWithGrowth")]
        [TestCase("DuplicateSoilCell")]
        public void Restore_OneInvalidPlot_DropsOnlyThatPlot(string kind)
        {
            FarmField field = CreateField();
            FarmSaveData data = CreateInvalidData(kind);

            // M11 R2: 기록 하나 때문에 던지면 섹션이 통째로 버려져 넓힌 단계까지 잃는다. 그 기록만 빼고 고친 곳으로 센다.
            int adjusted = FarmSaveCodec.Restore(data, field);

            Assert.AreEqual(1, adjusted);
            Assert.AreEqual(1, field.Count, "잘못된 기록이 들어왔거나 정상 기록이 빠졌다");
            AssertPlot(field.GetPlot(0), FarmId, FirstCell(), CarrotId, 1, true);
        }

        [Test]
        public void Restore_NullPlotList_ReadsEmptyField()
        {
            FarmField field = CreateField();

            // 목록이 없으면 빈 목록이다 (타입이 어긋난 목록을 JsonUtility 가 빈 목록으로 읽는 것과 같은 결과).
            int adjusted = FarmSaveCodec.Restore(new FarmSaveData(null, GoldenHarvestedToday), field);

            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(0, field.Count);
            Assert.AreEqual(GoldenHarvestedToday, field.HarvestedToday);
        }

        [Test]
        public void Restore_NegativeHarvested_ReadsZeroAndKeepsPlots()
        {
            FarmField field = CreateField();
            var data = new FarmSaveData(new List<FarmPlotSaveData> { CreateGoodPlot() }, -1);

            int adjusted = FarmSaveCodec.Restore(data, field);

            // 오늘의 수확 수는 정산의 한 줄일 뿐이다. 밭을 버리지 않고 0 으로 읽고 고친 곳으로 센다.
            Assert.AreEqual(1, adjusted);
            Assert.AreEqual(0, field.HarvestedToday);
            Assert.AreEqual(1, field.Count);
        }

        [TestCase("NonSoilCell")]
        [TestCase("UnknownRegion")]
        [TestCase("UnknownCrop")]
        [TestCase("GrowthAboveDays")]
        public void Restore_StaleContent_SkipsOrNormalizes(string kind)
        {
            FarmField field = CreateField();
            var data = new FarmSaveData(new List<FarmPlotSaveData> { CreateGoodPlot(), CreateStalePlot(kind) }, 0);

            int adjusted = FarmSaveCodec.Restore(data, field);

            Assert.AreEqual(1, adjusted);
            switch (kind)
            {
                case "NonSoilCell":
                case "UnknownRegion":
                    // 그 기록만 건너뛴다.
                    Assert.AreEqual(1, field.Count);
                    break;
                case "UnknownCrop":
                    // 작물만 버리고 갈린 빈 흙으로 남긴다. 물 표시는 그대로다.
                    Assert.AreEqual(2, field.Count);
                    AssertPlot(field.GetPlot(1), FarmId, SecondCell(), string.Empty, 0, true);
                    break;
                case "GrowthAboveDays":
                    // 일수를 넘는 성장일은 일수로 자른다 (다 자란 것으로 본다).
                    Assert.AreEqual(2, field.Count);
                    AssertPlot(field.GetPlot(1), FarmId, SecondCell(), CatnipId, CatnipDays, false);
                    Assert.IsTrue(field.IsMature(field.GetPlot(1)));
                    break;
                default:
                    throw new ArgumentException("모르는 종류: " + kind, nameof(kind));
            }

            // 정상 기록은 그대로다.
            AssertPlot(field.GetPlot(0), FarmId, FirstCell(), CarrotId, 1, true);
        }

        [Test]
        public void Restore_PreviousSoilCell_MovesToCurrentSoil()
        {
            FarmField field = CreateField();
            var data = new FarmSaveData(
                new List<FarmPlotSaveData> { new FarmPlotSaveData(FarmId, GrassCellX, FarmCellY, CatnipId, 1, 1) }, 0);

            // 예전 지도의 저장은 버전 1 뿐이다. 옮김은 그 버전에만 있다 (M11 R2).
            int adjusted = FarmSaveCodec.Restore(LegacyVersion, data, field, MoveGrassToSecondCell);

            // 지도가 바뀌어 흙이 옮겨 갔다. 기록은 버리지 않고 옮겨 간 칸으로 읽고, 고친 것으로 센다.
            Assert.AreEqual(1, adjusted);
            Assert.AreEqual(1, field.Count);
            AssertPlot(field.GetPlot(0), FarmId, SecondCell(), CatnipId, 1, true);
        }

        [Test]
        public void Restore_PreviousSoilCellOntoTakenCell_SkipsIt()
        {
            FarmField field = CreateField();
            var data = new FarmSaveData(
                new List<FarmPlotSaveData>
                {
                    new FarmPlotSaveData(FarmId, SecondCellX, FarmCellY, PumpkinId, 2, 0),
                    new FarmPlotSaveData(FarmId, GrassCellX, FarmCellY, CatnipId, 1, 1),
                },
                0);

            int adjusted = FarmSaveCodec.Restore(LegacyVersion, data, field, MoveGrassToSecondCell);

            // 옮겨 갈 칸에 이미 기록이 있으면 옮기지 않고 버린다 (던지지 않는다).
            Assert.AreEqual(1, adjusted);
            Assert.AreEqual(1, field.Count);
            AssertPlot(field.GetPlot(0), FarmId, SecondCell(), PumpkinId, 2, false);
        }

        [Test]
        public void Restore_PreviousSoilCellInCurrentVersion_IsNotMoved()
        {
            FarmField field = CreateField();
            var data = new FarmSaveData(
                new List<FarmPlotSaveData> { new FarmPlotSaveData(FarmId, GrassCellX, FarmCellY, CatnipId, 1, 1) }, 0);

            int adjusted = FarmSaveCodec.Restore(FarmSaveCodec.CurrentVersion, data, field, MoveGrassToSecondCell);

            // 버전 2 의 저장에는 예전 지도의 칸이 남아 있지 않다 (읽을 때 옮겨 다시 쓴다). 흙이 아닌 칸의 기록은 옮기지 않고 버린다.
            Assert.AreEqual(1, adjusted);
            Assert.AreEqual(0, field.Count, "버전 2 의 기록이 예전 지도의 규칙으로 옮겨졌다");
        }

        [Test]
        public void Restore_EmptyPlots_GivesEmptyField()
        {
            FarmField field = CreateField();

            int adjusted = FarmSaveCodec.Restore(JsonUtility.FromJson<FarmSaveData>(EmptyFarmGolden), field);

            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(0, field.Count);
            Assert.AreEqual(0, field.HarvestedToday);
        }

        [Test]
        public void Restore_NullCropId_ReadsTilledEmptySoil()
        {
            FarmField field = CreateField();
            var data = new FarmSaveData(
                new List<FarmPlotSaveData>
                {
                    CreateGoodPlot(),
                    new FarmPlotSaveData(FarmId, SecondCellX, FarmCellY, null, 0, 1),
                },
                0);

            int adjusted = FarmSaveCodec.Restore(data, field);

            // 작물 id 가 null 인 기록은 갈린 빈 흙이다. 고친 것으로 세지 않고, 모델에는 null 이 아니라 빈 문자열이 들어간다.
            Assert.AreEqual(0, adjusted);
            Assert.AreEqual(2, field.Count);
            AssertPlot(field.GetPlot(1), FarmId, SecondCell(), string.Empty, 0, true);
        }

        [Test]
        public void Restore_ElementWithoutKeysJson_DropsThatPlot()
        {
            FarmField field = CreateField();

            // 주인의 복원과 같은 두 걸음이다. 키가 없는 원소는 지역 id 가 비어 있어 이 주인이 쓴 값이 아니다. 그 기록만 뺀다.
            int adjusted = FarmSaveCodec.Restore(JsonUtility.FromJson<FarmSaveData>(PlotWithoutKeysJson), field);

            Assert.AreEqual(1, adjusted);
            Assert.AreEqual(0, field.Count);
        }

        // 테스트마다 새 밭을 만든다.
        private static FarmField CreateField()
        {
            return new FarmField(IsSoil, GetDaysToGrow);
        }

        private static bool IsSoil(string regionId, Vector2Int cell)
        {
            if (regionId == FarmId)
            {
                return cell.x >= FarmSoilMinX && cell.x <= FarmSoilMaxX && cell.y >= FarmSoilMinY && cell.y <= FarmSoilMaxY;
            }

            if (regionId == VillageId)
            {
                return cell.x >= VillageSoilMinX
                    && cell.x <= VillageSoilMaxX
                    && cell.y >= VillageSoilMinY
                    && cell.y <= VillageSoilMaxY;
            }

            return false;
        }

        // 가짜 이사: Farm 의 흙 왼쪽 풀밭 한 칸이 예전의 흙이었고 지금은 둘째 칸으로 옮겨 갔다.
        private static bool MoveGrassToSecondCell(string regionId, Vector2Int previousCell, out Vector2Int cell)
        {
            if (regionId == FarmId && previousCell == new Vector2Int(GrassCellX, FarmCellY))
            {
                cell = SecondCell();
                return true;
            }

            cell = previousCell;
            return false;
        }

        private static int GetDaysToGrow(string cropId)
        {
            switch (cropId)
            {
                case CatnipId:
                    return CatnipDays;
                case CarrotId:
                    return CarrotDays;
                case PumpkinId:
                    return PumpkinDays;
                default:
                    return 0;
            }
        }

        private static Vector2Int FirstCell()
        {
            return new Vector2Int(FirstCellX, FarmCellY);
        }

        private static Vector2Int SecondCell()
        {
            return new Vector2Int(SecondCellX, FarmCellY);
        }

        private static Vector2Int VillageCell()
        {
            return new Vector2Int(VillageCellX, VillageCellY);
        }

        // 어느 검사에도 걸리지 않는 기록: 첫 칸의 물 준 하루 자란 Carrot.
        private static FarmPlotSaveData CreateGoodPlot()
        {
            return new FarmPlotSaveData(FarmId, FirstCellX, FarmCellY, CarrotId, 1, 1);
        }

        // 이 섹션의 주인이 스스로는 쓰지 않는 기록을 종류 이름으로 만든다 ([TestCase] 의 인자는 결과의 테스트 이름이 된다).
        // 정상 기록 하나 뒤에 한 군데만 어긋난 기록을 둔다.
        private static FarmSaveData CreateInvalidData(string kind)
        {
            switch (kind)
            {
                case "NullPlotElement":
                    return CreateDataWithSecondPlot(null);
                case "EmptyRegionId":
                    return CreateDataWithSecondPlot(
                        new FarmPlotSaveData(string.Empty, SecondCellX, FarmCellY, CatnipId, 1, 0));
                case "NullRegionId":
                    // 키가 없는 문자열은 null 로 읽힌다. 빈 문자열과 같은 "비었다"다.
                    return CreateDataWithSecondPlot(new FarmPlotSaveData(null, SecondCellX, FarmCellY, CatnipId, 1, 0));
                case "NegativeGrowth":
                    return CreateDataWithSecondPlot(new FarmPlotSaveData(FarmId, SecondCellX, FarmCellY, CatnipId, -1, 0));
                case "WateredTwo":
                    return CreateDataWithSecondPlot(new FarmPlotSaveData(FarmId, SecondCellX, FarmCellY, CatnipId, 1, 2));
                case "GrowthWithoutCrop":
                    return CreateDataWithSecondPlot(
                        new FarmPlotSaveData(FarmId, SecondCellX, FarmCellY, string.Empty, 1, 0));
                case "NullCropWithGrowth":
                    return CreateDataWithSecondPlot(new FarmPlotSaveData(FarmId, SecondCellX, FarmCellY, null, 1, 0));
                case "DuplicateSoilCell":
                    return CreateDataWithSecondPlot(CreateGoodPlot());
                default:
                    throw new ArgumentException("모르는 종류: " + kind, nameof(kind));
            }
        }

        private static FarmSaveData CreateDataWithSecondPlot(FarmPlotSaveData second)
        {
            return new FarmSaveData(new List<FarmPlotSaveData> { CreateGoodPlot(), second }, 0);
        }

        // 콘텐츠나 지도가 바뀌면 정상 저장에서도 생기는 기록을 종류 이름으로 만든다. 던지지 않고 건너뛰거나 고쳐 읽는다.
        private static FarmPlotSaveData CreateStalePlot(string kind)
        {
            switch (kind)
            {
                case "NonSoilCell":
                    return new FarmPlotSaveData(FarmId, GrassCellX, FarmCellY, CatnipId, 1, 1);
                case "UnknownRegion":
                    return new FarmPlotSaveData(UnknownRegionId, SecondCellX, FarmCellY, CatnipId, 1, 1);
                case "UnknownCrop":
                    return new FarmPlotSaveData(FarmId, SecondCellX, FarmCellY, UnknownCropId, 1, 1);
                case "GrowthAboveDays":
                    return new FarmPlotSaveData(FarmId, SecondCellX, FarmCellY, CatnipId, OvergrownCatnipDays, 0);
                default:
                    throw new ArgumentException("모르는 종류: " + kind, nameof(kind));
            }
        }

        private static void AssertPlot(
            FarmPlot plot, string regionId, Vector2Int cell, string cropId, int growthDays, bool isWatered)
        {
            Assert.AreEqual(regionId, plot.RegionId);
            Assert.AreEqual(cell, plot.Cell);
            Assert.AreEqual(cropId, plot.CropId);
            Assert.AreEqual(growthDays, plot.GrowthDays);
            Assert.AreEqual(isWatered, plot.IsWatered);
        }
    }
}
