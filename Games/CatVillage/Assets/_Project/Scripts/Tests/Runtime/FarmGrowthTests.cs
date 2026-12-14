using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 하루의 끝에 밭이 자라고 정산 줄이 더해지는지, 그 결과가 같은 저장에 실리는지 Game 씬에서 확인한다. 전부 [정지] 다.
    /// 앞의 다섯은 DayEnded 를 버스에 직접 낸다 (하루는 넘어가지 않는다). 나머지는 잠자기 흐름을 끝까지 돌린다.
    /// </summary>
    public sealed class FarmGrowthTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string HomeRegionId = "Home";
        private const string FromVillageSpawnId = "FromVillage";
        private const string FarmSectionId = "farm";

        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CatnipItemId = "Catnip";

        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";
        private const string PumpkinCropId = "Pumpkin";
        private const string NoCrop = "";

        // 타일 에셋의 이름. 빌더가 만든 에셋의 파일 이름과 같다.
        private const string TilledTileName = "TILE_SoilTilled";
        private const string WateredTileName = "TILE_SoilWatered";
        private const string CatnipSeedTileName = "TILE_CropCatnip_Seed";
        private const string CatnipSproutTileName = "TILE_CropCatnip_Sprout";

        // 정산의 줄. 라벨과, 화면 본문에 찍히는 글자.
        private const string HarvestedLabel = "Harvested";
        private const string GrewLabel = "Crops grew";
        private const string OneText = "1";
        private const string TwoText = "2";
        private const string HarvestedOneLine = "Harvested: 1";
        private const string GrewOneLine = "Crops grew: 1";
        private const string GrewTwoLine = "Crops grew: 2";

        // 하룻밤 자라고 물이 마른 기록이 디스크의 farm 섹션에 적히는 모양.
        private const string GrownAndDriedJson = "\"_growthDays\":1,\"_watered\":0";

        // Catnip 이 다 자라는 데 걸리는 물 준 날의 수.
        private const int CatnipDays = 2;

        // 새 게임의 씨앗 수.
        private const int StarterSeedCount = 6;

        // 저장의 물 표시.
        private const int Dry = 0;
        private const int Watered = 1;

        // 아침에 깨는 시각 (분). SO_DaySettings_Main 의 값과 같다.
        private const int WakeMinute = 360;

        // 심은 날(SeededDay)에서 세 밤을 잔 뒤의 날짜.
        private const int DayAfterThreeNights = 4;

        // 테스트가 쓰는 칸. Vector2Int 는 const 가 될 수 없고 테스트는 static 필드를 두지 않으므로 인스턴스의 readonly 필드로 둔다.
        // S: Farm 의 흙. S2: 그 오른쪽의 흙. 그 오른쪽의 셋째 흙.
        private readonly Vector2Int _soil = new Vector2Int(5, 10);
        private readonly Vector2Int _secondSoil = new Vector2Int(6, 10);
        private readonly Vector2Int _thirdSoil = new Vector2Int(7, 10);

        // N: Farm 의 풀밭. 닿는 흙은 S 하나뿐이다.
        private readonly Vector2Int _besideSoil = new Vector2Int(4, 9);

        // A: Farm 의 풀밭. 위의 세 흙에 모두 닿는다.
        private readonly Vector2Int _belowThreeSoils = new Vector2Int(6, 9);

        // V: Village 의 흙.
        private readonly Vector2Int _villageSoil = new Vector2Int(16, 4);

        // Home 의 침대 옆(스폰 BedSide). 강제 취침 뒤에 깨는 자리이기도 하다.
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);

        [UnityTest]
        public IEnumerator DayEnded_WateredCrop_GrowsDriesAndRepaints()
        {
            yield return LoadFarmFrozen(_besideSoil, Plot(FarmRegionId, _soil, CatnipCropId, 0, Watered));
            AssertFarmTiles(_soil, WateredTileName, CatnipSeedTileName);

            DaySummary summary = PublishDayEnded();

            // 물 준 작물은 하루 자라고 물이 마른다. 지금 지역의 그림도 그 자리에서 바뀐다.
            AssertPlot(PlotAt(FarmRegionId, _soil), CatnipCropId, 1, false);
            AssertFarmTiles(_soil, TilledTileName, CatnipSproutTileName);
            Assert.AreEqual(1, summary.Lines.Count, "정산 줄은 자란 작물의 줄 하나여야 한다");
            AssertLine(summary, 0, GrewLabel, OneText);
        }

        [UnityTest]
        public IEnumerator DayEnded_UnwateredCrop_KeepsGrowthAndAddsNoLine()
        {
            yield return LoadFarmFrozen(_besideSoil, Plot(FarmRegionId, _soil, CatnipCropId, 0, Dry));

            DaySummary summary = PublishDayEnded();

            // 물을 주지 않은 작물은 자라지도 죽지도 않는다.
            AssertPlot(PlotAt(FarmRegionId, _soil), CatnipCropId, 0, false);
            Assert.AreEqual(0, summary.Lines.Count, "자란 것이 없는데 정산 줄이 생겼다");
        }

        [UnityTest]
        public IEnumerator DayEnded_HarvestThenGrowth_AddsHarvestedThenGrewLines()
        {
            yield return LoadFarmFrozen(
                _belowThreeSoils,
                Plot(FarmRegionId, _soil, CatnipCropId, CatnipDays, Dry),
                Plot(FarmRegionId, _secondSoil, CarrotCropId, 0, Watered),
                Plot(FarmRegionId, _thirdSoil, PumpkinCropId, 1, Watered));
            Assert.IsTrue(UseCell(_soil), "다 자란 칸의 동작이 거절됐다");
            Assert.AreEqual(1, Farm.HarvestedToday, "전제: 오늘 하나를 수확했다");

            DaySummary summary = PublishDayEnded();

            // 줄의 순서는 수확 다음 성장이다. 하루가 끝나면 오늘의 수확 수는 0 으로 돌아간다.
            Assert.AreEqual(2, summary.Lines.Count, "정산 줄은 수확과 성장 둘이어야 한다");
            AssertLine(summary, 0, HarvestedLabel, OneText);
            AssertLine(summary, 1, GrewLabel, TwoText);
            Assert.AreEqual(0, Farm.HarvestedToday);
        }

        [UnityTest]
        public IEnumerator DayEnded_NothingFarmed_AddsNoLines()
        {
            yield return LoadGameFrozen();

            DaySummary summary = PublishDayEnded();

            Assert.AreEqual(0, summary.Lines.Count, "농사를 짓지 않았는데 정산 줄이 생겼다");
        }

        [UnityTest]
        public IEnumerator DayEnded_MatureCrop_StaysMatureAndIsNotCounted()
        {
            // 물 표시가 남아 있어도 다 자란 작물은 더 자라지 않는다 (물 표시는 저장을 심어야만 만들 수 있다).
            yield return LoadFarmFrozen(_besideSoil, Plot(FarmRegionId, _soil, CatnipCropId, CatnipDays, Watered));

            DaySummary summary = PublishDayEnded();

            FarmPlot plot = PlotAt(FarmRegionId, _soil);
            AssertPlot(plot, CatnipCropId, CatnipDays, false);
            Assert.IsTrue(Farm.IsMature(plot), "다 자란 작물이 다 자란 상태가 아니게 됐다");
            Assert.AreEqual(0, summary.Lines.Count, "더 자라지 않은 작물이 정산에 세어졌다");
        }

        [UnityTest]
        public IEnumerator Sleep_InBedAfterWatering_SavesGrowthBeforeSummary()
        {
            yield return LoadGameWithFarm(
                true,
                HomeRegionId,
                _bedSide,
                PlayModeTestHelpers.FarmJson(0, Plot(FarmRegionId, _soil, CatnipCropId, 0, Watered)),
                null);
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");

            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");

            // 정산이 열린 것을 처음 본 프레임이다. 성장과 정산 줄이 하루를 넘기는 그 저장에 실려 이미 디스크에 있어야 한다.
            StringAssert.Contains(GrewOneLine, SummaryPanel.BodyText);
            string farm = PlayModeTestHelpers.ReadSection(SaveDirectory, FarmSectionId);
            Assert.IsNotNull(farm, "정산이 떴는데 디스크에 farm 섹션이 없다");
            StringAssert.Contains(GrownAndDriedJson, farm);

            yield return DismissSummary();

            AssertClock(SeededDay + 1, WakeMinute);
        }

        [UnityTest]
        public IEnumerator Sleep_PlotsInFarmAndVillage_GrowWhileCatIsHome()
        {
            yield return LoadGameWithFarm(
                true,
                HomeRegionId,
                _bedSide,
                PlayModeTestHelpers.FarmJson(
                    0,
                    Plot(FarmRegionId, _soil, CatnipCropId, 0, Watered),
                    Plot(VillageRegionId, _villageSoil, CarrotCropId, 0, Watered)),
                null);

            // 불러온 직후: 다른 지역의 기록은 Home 에 그려지지 않는다.
            Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id);
            AssertHomeHasNoFarmSoil("불러온 직후");

            yield return SleepToSummary();

            // 모든 지역의 기록이 한 모델에 있다. 고양이가 어디 있든 똑같이 자란다.
            AssertPlot(PlotAt(FarmRegionId, _soil), CatnipCropId, 1, false);
            AssertPlot(PlotAt(VillageRegionId, _villageSoil), CarrotCropId, 1, false);
            StringAssert.Contains(GrewTwoLine, SummaryPanel.BodyText);

            yield return DismissSummary();

            // 하루의 끝의 다시 그리기도 지금 지역의 기록만 그린다.
            Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id);
            AssertHomeHasNoFarmSoil("하루가 끝난 뒤");
        }

        [UnityTest]
        public IEnumerator Sleep_WateredEmptySoil_DriesWithoutCounting()
        {
            yield return LoadFarmFrozen(_besideSoil, Plot(FarmRegionId, _soil, NoCrop, 0, Watered));

            yield return SleepToSummary();

            // 갈린 흙은 남고 물만 마른다. 작물이 없으므로 자란 것으로 세지 않는다.
            AssertPlot(PlotAt(FarmRegionId, _soil), NoCrop, 0, false);
            StringAssert.DoesNotContain(GrewLabel, SummaryPanel.BodyText);

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Sleep_CatnipWateredTwoNights_CanBeHarvested()
        {
            yield return LoadFarmFrozen(_besideSoil);

            // 첫째 날: 갈고, 심고, 물을 준다.
            SelectItem(HoeItemId);
            Assert.IsTrue(UseCell(_soil), "갈기");
            SelectItem(CatnipSeedsItemId);
            Assert.IsTrue(UseCell(_soil), "심기");
            SelectItem(WateringCanItemId);
            Assert.IsTrue(UseCell(_soil), "첫째 날의 물 주기");
            AssertPlot(PlotAt(FarmRegionId, _soil), CatnipCropId, 0, true);

            yield return SleepToSummary();
            yield return DismissSummary();

            // 둘째 날: 강제 취침이라 집에서 깼다. 밭으로 돌아가 다시 물을 준다 (물뿌리개를 고른 채다).
            yield return ReturnToSoil();
            Assert.IsTrue(UseCell(_soil), "둘째 날의 물 주기");
            AssertPlot(PlotAt(FarmRegionId, _soil), CatnipCropId, 1, true);

            yield return SleepToSummary();
            yield return DismissSummary();

            Assert.IsTrue(Farm.IsMature(PlotAt(FarmRegionId, _soil)), "물을 준 두 밤 뒤에도 다 자라지 않았다");

            // 셋째 날: 다 자란 칸은 무엇을 골랐든 수확이다.
            yield return ReturnToSoil();
            Assert.IsTrue(UseCell(_soil), "수확");
            Assert.AreEqual(1, Bag.CountOf(CatnipItemId), "수확물이 가방에 들어와야 한다");
            Assert.AreEqual(StarterSeedCount - 1, Bag.CountOf(CatnipSeedsItemId), "씨앗은 심을 때 하나만 줄어야 한다");

            yield return SleepToSummary();
            StringAssert.Contains(HarvestedOneLine, SummaryPanel.BodyText);
            yield return DismissSummary();

            AssertClock(DayAfterThreeNights, WakeMinute);
        }

        // [정지] 로 Farm 을 불러온다: 고양이는 받은 칸, 밭은 받은 기록, 가방은 시작 물품이다.
        private IEnumerator LoadFarmFrozen(Vector2Int catCell, params string[] plotJsons)
        {
            return LoadGameWithFarm(true, FarmRegionId, catCell, PlayModeTestHelpers.FarmJson(0, plotJsons), null);
        }

        // 강제 취침 뒤에는 집에서 깬다. Farm 으로 옮겨 S 에 닿는 풀밭(N)에 선다.
        private IEnumerator ReturnToSoil()
        {
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");

            // 지역을 바꾼 뒤 한 프레임을 넘겨 이전 지역이 파괴되게 한다.
            yield return null;
            StandAt(_besideSoil);
        }

        // 하루의 끝을 알리는 이벤트만 버스에 낸다. 하루는 넘어가지 않고 저장도 없다. 구독자가 줄을 더한 정산을 돌려준다.
        private static DaySummary PublishDayEnded()
        {
            var summary = new DaySummary(SeededDay, SeededMinute, false);
            Services.Get<EventBus>().Publish(new DayEnded(summary));
            return summary;
        }

        private static string Plot(string regionId, Vector2Int cell, string cropId, int growthDays, int watered)
        {
            return PlayModeTestHelpers.PlotJson(regionId, cell.x, cell.y, cropId, growthDays, watered);
        }

        private static void AssertPlot(FarmPlot plot, string cropId, int growthDays, bool isWatered)
        {
            Assert.AreEqual(cropId, plot.CropId, "밭 기록의 작물");
            Assert.AreEqual(growthDays, plot.GrowthDays, "밭 기록의 성장일");
            Assert.AreEqual(isWatered, plot.IsWatered, "밭 기록의 오늘 물 줌");
        }

        private static void AssertLine(DaySummary summary, int index, string label, string value)
        {
            Assert.Greater(summary.Lines.Count, index, "정산 줄이 모자라다");
            Assert.AreEqual(label, summary.Lines[index].Label, "정산 줄의 라벨");
            Assert.AreEqual(value, summary.Lines[index].Value, "정산 줄의 값");
        }

        // 지금 지역의 밭 그림 두 층에서 그 칸의 타일 이름을 본다. null 이면 그 층의 그 칸이 비어 있어야 한다.
        private void AssertFarmTiles(Vector2Int cell, string soilTileName, string cropTileName)
        {
            Assert.AreEqual(soilTileName, FarmTileNameAt(FarmSoilLayerName, cell), "FarmSoil 층의 타일");
            Assert.AreEqual(cropTileName, FarmTileNameAt(FarmCropsLayerName, cell), "FarmCrops 층의 타일");
        }

        // Farm 의 S 와 Village 의 V 에 기록이 있어도 Home 의 같은 좌표에는 아무것도 칠해지지 않는다.
        private void AssertHomeHasNoFarmSoil(string when)
        {
            Assert.IsNull(
                FarmTileNameAt(FarmSoilLayerName, _soil), when + ": Farm 의 기록(S)이 Home 의 FarmSoil 층에 칠해졌다");
            Assert.IsNull(
                FarmTileNameAt(FarmSoilLayerName, _villageSoil),
                when + ": Village 의 기록(V)이 Home 의 FarmSoil 층에 칠해졌다");
        }
    }
}
