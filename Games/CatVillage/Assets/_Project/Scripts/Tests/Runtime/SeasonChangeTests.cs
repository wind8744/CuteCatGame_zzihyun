using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 계절이 바뀌는 날의 밭 정리를 Game 씬에서 확인한다: 새 계절에 못 자라고 덜 자란 작물만 사라지고, 그 전날의 성장이 먼저이고,
    /// 깨어서 맞은 계절의 첫날의 새 날 이벤트에서만 일어나고 (불러오기와 SetTime, 자리를 비운 사이에 지난 날은 아니다),
    /// 날짜와 같은 저장에 실린다. 전부 [정지] 다.
    /// </summary>
    public sealed class SeasonChangeTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string HomeRegionId = "Home";
        private const string FromHomeSpawnId = "FromHome";
        private const string ClockSectionId = "clock";
        private const string FarmSectionId = "farm";

        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";
        private const string PumpkinCropId = "Pumpkin";
        private const string RadishCropId = "Radish";
        private const string TomatoCropId = "Tomato";
        private const string NoCrop = "";
        private const string CarrotItemId = "Carrot";
        private const string HoeItemId = "Hoe";

        // 타일 에셋의 이름. 빌더가 만든 에셋의 파일 이름과 같다.
        private const string TilledTileName = "TILE_SoilTilled";
        private const string CarrotSproutTileName = "TILE_CropCarrot_Sprout";

        // 강제 취침의 정산 첫 줄.
        private const string ForcedLine = "Dozed off. A neighbor carried you home.";

        // 정리된 S1 이 디스크의 farm 섹션에 적히는 모양 (갈린 빈 흙, 마름).
        private const string ClearedFirstSoilJson = "\"_cellX\":5,\"_cellY\":10,\"_cropId\":\"\",\"_growthDays\":0,\"_watered\":0";

        private const int WakeMinute = 360;
        private const int MidMorningMinute = 600;

        // 첫해 봄의 끝 무렵과 봄의 다섯째 날, 넷째 해의 마지막 날 (다음 날이 비 오는 봄 1일이다).
        private const int FifthDay = 5;
        private const int ThirdLastSpringDay = 26;
        private const int SecondLastSpringDay = 27;
        private const int LastSpringDay = 28;
        private const int SecondSummerDay = 30;
        private const int DayBeforeRainySeasonStart = 448;
        private const int DayAfterRainySeasonStart = 450;

        // 첫해 여름의 끝에서 셋째 날 (다음 날 55 에 비가 온다)과 첫해 가을의 마지막 날.
        private const int ThirdLastSummerDay = 54;
        private const int SecondLastSummerDay = 55;
        private const int LastAutumnDay = 84;

        // 날 26 에서 가을의 첫날까지 건너뛰는 사이에 비가 오는 날 (28 은 LastSpringDay).
        private const int FirstSummerRainyDay = 33;
        private const int SecondSummerRainyDay = 36;

        // SkipAhead 에 넘기는 "자리를 비운 사이에 지난 날인가". 오프라인처럼 넘기면 true, 디버그 메뉴처럼(깨어서 맞은 날로) 넘기면 false 다.
        private const bool WhileAway = true;
        private const bool AsAwake = false;

        // 정산에서 밭 정리의 줄에 붙는 라벨.
        private const string OutOfSeasonLabel = "Out of season";

        // 날 26 에서 가을의 첫날(57)까지 건너뛰는 날 수와, 날 448 에서 건너뛰는 날 수.
        private const int DaysIntoAutumn = 31;
        private const int TwoDays = 2;
        private const int ThreeDays = 3;

        // 작물이 다 자라는 데 걸리는 물 준 날의 수.
        private const int CatnipDays = 2;
        private const int CarrotDays = 3;

        // 저장의 물 표시.
        private const int Dry = 0;
        private const int Watered = 1;

        // Farm 의 흙 넷 (S1 ~ S4) 과 S1 ~ S3 에 닿는 풀밭 (N). Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _firstSoil = new Vector2Int(5, 10);
        private readonly Vector2Int _secondSoil = new Vector2Int(6, 10);
        private readonly Vector2Int _thirdSoil = new Vector2Int(7, 10);
        private readonly Vector2Int _fourthSoil = new Vector2Int(8, 10);
        private readonly Vector2Int _besideSoils = new Vector2Int(6, 9);

        // Village 의 흙과 Home 의 침대 옆.
        private readonly Vector2Int _villageSoil = new Vector2Int(16, 4);
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);

        [UnityTest]
        public IEnumerator Sleep_IntoNewSeason_ClearsUnripeOutOfSeasonCropsOnly()
        {
            yield return LoadFarmOnDay(
                LastSpringDay,
                Plot(_firstSoil, CarrotCropId, 1, Dry),
                Plot(_secondSoil, CatnipCropId, 1, Dry),
                Plot(_thirdSoil, CarrotCropId, CarrotDays, Dry),
                Plot(_fourthSoil, PumpkinCropId, 0, Dry));

            yield return SleepToSummary();

            Assert.AreEqual(ForcedLine + "\nOut of season: 2\nSummer has come.", SummaryPanel.BodyText);
            Assert.AreEqual(4, Farm.PlotCount, "정리가 칸의 기록을 지웠다");
            AssertEmptySoil(FarmRegionId, _firstSoil, "여름에 못 자라는 덜 자란 당근");
            AssertCrop(_secondSoil, CatnipCropId, 1, "여름에도 자라는 Catnip");
            AssertCrop(_thirdSoil, CarrotCropId, CarrotDays, "다 자란 당근");
            Assert.IsTrue(Farm.IsMature(PlotAt(FarmRegionId, _thirdSoil)), "다 자란 당근이 수확할 수 없게 됐다");
            AssertEmptySoil(FarmRegionId, _fourthSoil, "여름에 못 자라는 호박");
            yield return DismissSummary();
            AssertClock(PlayModeTestHelpers.FirstSummerDay, WakeMinute);
        }

        [UnityTest]
        public IEnumerator Sleep_LastDayOfSeason_GrowsBeforeClearing()
        {
            yield return LoadFarmOnDay(
                LastSpringDay,
                Plot(_firstSoil, CarrotCropId, CarrotDays - 1, Watered),
                Plot(_secondSoil, CarrotCropId, 1, Watered));

            yield return SleepToSummary();

            // 그날의 성장이 정리보다 먼저다. 하루 모자라던 당근은 그 밤에 다 자라 살아남는다.
            AssertCrop(_firstSoil, CarrotCropId, CarrotDays, "마지막 날 밤에 다 자란 당근");
            Assert.IsTrue(Farm.IsMature(PlotAt(FarmRegionId, _firstSoil)), "마지막 날 밤에 다 자라지 않았다");
            AssertEmptySoil(FarmRegionId, _secondSoil, "자라고도 덜 자란 당근");
            Assert.AreEqual(
                ForcedLine + "\nCrops grew: 2\nOut of season: 1\nSummer has come.", SummaryPanel.BodyText);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Sleep_WithinSeason_KeepsOutOfSeasonCropOfOlderSave()
        {
            yield return LoadFarmOnDay(FifthDay, Plot(_firstSoil, PumpkinCropId, 1, Watered));

            yield return SleepToSummary();

            // 정리는 계절의 첫날에만 한다. 옛 저장에 든 봄의 호박은 그대로 자란다.
            AssertCrop(_firstSoil, PumpkinCropId, 2, "봄의 호박");
            Assert.AreEqual(ForcedLine + "\nCrops grew: 1", SummaryPanel.BodyText);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Away_AcrossSeasonChange_KeepsUnripeOutOfSeasonCrop()
        {
            FreezeTime();
            WriteDaySave(
                SecondLastSpringDay,
                MidMorningMinute,
                FarmRegionId,
                _besideSoils,
                PlayModeTestHelpers.FarmJson(
                    0, Plot(_firstSoil, CarrotCropId, 0, Watered), Plot(_secondSoil, CatnipCropId, 0, Watered)),
                null,
                null);
            Now += ThreeDays * PlayModeTestHelpers.AwayDaySeconds;

            yield return Relaunch(SceneNames.Game);
            AssertWeather(LastSpringDay, Weather.Rain);
            AssertWeather(PlayModeTestHelpers.FirstSummerDay, Weather.Clear);
            AssertWeather(SecondSummerDay, Weather.Clear);
            yield return WaitForAwaySummary();

            // 날 27 의 끝에 둘 다 자라고, 비 오는 날 28 의 끝에 한 번 더 자란다.
            // 자리를 비운 사이에 넘어간 여름의 첫날에는 밭을 정리하지 않는다. 덜 자란 당근이 그대로 남고 정산에 정리의 줄이 없다.
            Assert.AreEqual("3 days passed.\nCrops grew: 4\nSummer has come.", SummaryPanel.BodyText);
            AssertClock(SecondSummerDay, WakeMinute);
            AssertCrop(_firstSoil, CarrotCropId, CarrotDays - 1, "여름에 못 자라는 덜 자란 당근");
            Assert.IsFalse(Farm.IsMature(PlotAt(FarmRegionId, _firstSoil)), "전제: 당근은 덜 자란 채다");
            AssertCrop(_secondSoil, CatnipCropId, CatnipDays, "여름에도 자라는 Catnip");
            Assert.IsTrue(Farm.IsMature(PlotAt(FarmRegionId, _secondSoil)), "Catnip 이 다 자라지 않았다");
            Assert.AreEqual("Summer 2  06:00", ClockDisplay.Text);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Sleep_NextSeasonStartAfterAway_ClearsCropKeptWhileAway()
        {
            FreezeTime();
            WriteDaySave(
                ThirdLastSummerDay,
                MidMorningMinute,
                FarmRegionId,
                _besideSoils,
                PlayModeTestHelpers.FarmJson(0, Plot(_firstSoil, TomatoCropId, 0, Dry)),
                null,
                null);
            Now += ThreeDays * PlayModeTestHelpers.AwayDaySeconds;

            yield return Relaunch(SceneNames.Game);
            AssertWeather(SecondLastSummerDay, Weather.Rain);
            AssertWeather(PlayModeTestHelpers.FirstAutumnDay, Weather.Clear);
            AssertWeather(PlayModeTestHelpers.FirstWinterDay, Weather.Clear);
            yield return WaitForAwaySummary();

            // 비 오는 날 55 의 끝에 한 번 자란다. 자리를 비운 사이에 가을이 됐으므로 가을에 못 자라는 덜 자란 토마토가 남는다.
            Assert.AreEqual("3 days passed.\nCrops grew: 1\nAutumn has come.", SummaryPanel.BodyText);
            AssertClock(PlayModeTestHelpers.FirstAutumnDay, WakeMinute);
            AssertCrop(_firstSoil, TomatoCropId, 1, "자리를 비운 사이에 철이 지난 토마토");
            yield return DismissSummary();

            // 가을의 마지막 날로 옮겨 (SetTime 은 밭을 건드리지 않는다) 깨어 있는 채로 겨울을 맞는다.
            Cycle.SetTime(LastAutumnDay, MidMorningMinute);
            AssertCrop(_firstSoil, TomatoCropId, 1, "SetTime 뒤의 토마토");

            yield return SleepToSummary();

            // 깨어서 맞는 계절의 첫날에는 규칙대로 정리된다.
            Assert.AreEqual(ForcedLine + "\nOut of season: 1\nWinter has come.", SummaryPanel.BodyText);
            AssertEmptySoil(FarmRegionId, _firstSoil, "깨어서 맞은 겨울의 첫날의 토마토");
            yield return DismissSummary();
            AssertClock(PlayModeTestHelpers.FirstWinterDay, WakeMinute);
        }

        [UnityTest]
        public IEnumerator Sleep_SeasonChange_SavesClearedFieldWithNewDay()
        {
            yield return LoadGameOnDay(
                true,
                LastSpringDay,
                MidMorningMinute,
                HomeRegionId,
                _bedSide,
                PlayModeTestHelpers.FarmJson(0, Plot(_firstSoil, CarrotCropId, 1, Dry)),
                null,
                null);

            yield return SleepInPlaceToSummary();

            // 정산이 열린 것을 처음 본 프레임이다. 정리된 밭이 새 날짜와 같은 저장에 실려 이미 디스크에 있어야 한다.
            Assert.AreEqual(
                PlayModeTestHelpers.ClockJson(PlayModeTestHelpers.FirstSummerDay, WakeMinute, Now),
                PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId),
                "새 날짜가 저장되지 않았다");
            string farm = PlayModeTestHelpers.ReadSection(SaveDirectory, FarmSectionId);
            Assert.IsNotNull(farm, "정산이 떴는데 디스크에 farm 섹션이 없다");
            StringAssert.Contains(ClearedFirstSoilJson, farm);
            yield return DismissSummary();

            // 다시 켜도 두 번 일어나지 않는다.
            yield return Relaunch(SceneNames.Game);
            AssertEmptySoil(FarmRegionId, _firstSoil, "다시 켠 뒤의 S1");
            Assert.AreEqual(1, Farm.PlotCount, "다시 켠 뒤에 칸의 기록이 달라졌다");
            AssertClock(PlayModeTestHelpers.FirstSummerDay, WakeMinute);
            Assert.IsFalse(SummaryPanel.IsOpen, "다시 켰는데 정산이 떴다");
        }

        [UnityTest]
        public IEnumerator SkipAhead_ThroughSummerIntoAutumn_AppliesEachSeasonInTurn()
        {
            yield return LoadFarmOnDay(ThirdLastSpringDay, Plot(_firstSoil, CarrotCropId, 0, Dry));

            // 디버그 메뉴의 길이다: 깨어서 맞은 날처럼 넘겨 계절의 첫날마다 밭이 정리된다.
            Assert.IsTrue(Cycle.SkipAhead(DaysIntoAutumn, AsAwake), "한가한데 건너뛰지 못했다");
            yield return WaitForAwaySummary();

            // 가을에는 당근이 자랄 수 있지만 여름의 첫날에 이미 사라졌다. 돌아오지 않는다.
            Assert.AreEqual(
                "31 days passed.\nCrops grew: 1\nOut of season: 1\nAutumn has come.", SummaryPanel.BodyText);
            AssertClock(PlayModeTestHelpers.FirstAutumnDay, WakeMinute);
            AssertEmptySoil(FarmRegionId, _firstSoil, "여름의 첫날에 사라진 당근");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator SkipAhead_WhileAwayThroughSummerIntoAutumn_KeepsCrop()
        {
            yield return LoadFarmOnDay(ThirdLastSpringDay, Plot(_firstSoil, CarrotCropId, 0, Dry));
            AssertWeather(LastSpringDay, Weather.Rain);
            AssertWeather(FirstSummerRainyDay, Weather.Rain);
            AssertWeather(SecondSummerRainyDay, Weather.Rain);

            // 오프라인과 같은 길이다: 계절이 두 번 바뀌어도 밭을 정리하지 않는다.
            Assert.IsTrue(Cycle.SkipAhead(DaysIntoAutumn, WhileAway), "한가한데 건너뛰지 못했다");
            yield return WaitForAwaySummary();

            // 당근은 여름에도 남아 비 오는 날(28, 33, 36)마다 자라 다 자란다. 정산에 정리의 줄이 없다.
            Assert.AreEqual("31 days passed.\nCrops grew: 3\nAutumn has come.", SummaryPanel.BodyText);
            StringAssert.DoesNotContain(OutOfSeasonLabel, SummaryPanel.BodyText);
            AssertClock(PlayModeTestHelpers.FirstAutumnDay, WakeMinute);
            AssertCrop(_firstSoil, CarrotCropId, CarrotDays, "여름을 지나며 다 자란 당근");
            Assert.IsTrue(Farm.IsMature(PlotAt(FarmRegionId, _firstSoil)), "철 지난 작물이 자라지 않았다");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Sleep_IntoNewSeasonInFarm_RepaintsClearedPlot()
        {
            yield return LoadFarmOnDay(LastSpringDay, Plot(_firstSoil, CarrotCropId, 1, Dry));
            Assert.AreEqual(CarrotSproutTileName, FarmTileNameAt(FarmCropsLayerName, _firstSoil), "전제: 당근의 타일이 그려져 있다");

            // 침대가 아닌 곳의 잠 요청은 테스트만의 길이다. Farm 에 그대로 있다.
            yield return SleepInPlaceToSummary();

            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id, "전제: Farm 에 그대로 있다");
            Assert.IsNull(FarmTileNameAt(FarmCropsLayerName, _firstSoil), "사라진 작물의 타일이 남았다");
            Assert.AreEqual(TilledTileName, FarmTileNameAt(FarmSoilLayerName, _firstSoil), "정리된 칸이 갈린 흙으로 그려지지 않았다");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Sleep_IntoNewSeason_KeepsRipeCropHarvestable()
        {
            yield return LoadFarmOnDay(LastSpringDay, Plot(_firstSoil, CarrotCropId, CarrotDays, Dry));

            yield return SleepToSummary();
            Assert.AreEqual(ForcedLine + "\nSummer has come.", SummaryPanel.BodyText);
            yield return DismissSummary();

            // 강제 취침 뒤에는 집에서 깬다. Farm 으로 옮겨 S1 에 닿는 풀밭에 선다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromHomeSpawnId), "Farm 으로 옮기지 못했다");
            yield return null;
            StandAt(_besideSoils);
            SelectItem(HoeItemId);

            // 철 지난 다 자란 작물은 기한 없이 수확된다.
            Assert.IsTrue(UseCell(_firstSoil), "다 자란 칸의 동작");
            Assert.AreEqual(1, Bag.CountOf(CarrotItemId), "수확물이 가방에 들어오지 않았다");
            AssertEmptySoil(FarmRegionId, _firstSoil, "수확한 칸");
        }

        [UnityTest]
        public IEnumerator Sleep_IntoNewSeason_ClearsPlotsOfEveryRegion()
        {
            yield return LoadGameOnDay(
                true,
                LastSpringDay,
                MidMorningMinute,
                HomeRegionId,
                _bedSide,
                PlayModeTestHelpers.FarmJson(
                    0,
                    Plot(_firstSoil, CarrotCropId, 1, Dry),
                    PlayModeTestHelpers.PlotJson(VillageRegionId, _villageSoil.x, _villageSoil.y, CarrotCropId, 1, Dry)),
                null,
                null);

            yield return SleepToSummary();

            AssertEmptySoil(FarmRegionId, _firstSoil, "Farm 의 당근");
            AssertEmptySoil(VillageRegionId, _villageSoil, "Village 의 당근");
            Assert.AreEqual(ForcedLine + "\nOut of season: 2\nSummer has come.", SummaryPanel.BodyText);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator SkipAhead_RainAfterSeasonStart_ListsGrowthAboveOutOfSeason()
        {
            yield return LoadFarmOnDay(
                DayBeforeRainySeasonStart,
                Plot(_firstSoil, RadishCropId, 1, Dry),
                Plot(_secondSoil, CatnipCropId, 0, Dry));
            AssertWeather(PlayModeTestHelpers.RainySeasonStartDay, Weather.Rain);

            // 정리가 일어나는 길(디버그 메뉴처럼 깨어서 맞은 날로 넘기기)에서만 두 줄이 함께 나온다.
            Assert.IsTrue(Cycle.SkipAhead(TwoDays, AsAwake), "한가한데 건너뛰지 못했다");
            yield return WaitForAwaySummary();

            // 날 449 의 정리가 날 449 의 비로 자란 것보다 먼저 줄을 더한다. 그래도 Crops grew 가 위다 (줄의 자리는 순서 값이 정한다).
            Assert.AreEqual(
                "2 days passed.\nCrops grew: 1\nOut of season: 1\nSpring has come.", SummaryPanel.BodyText);
            AssertEmptySoil(FarmRegionId, _firstSoil, "봄에 못 자라는 덜 자란 무");
            AssertCrop(_secondSoil, CatnipCropId, 1, "비로 하루 자란 Catnip");
            AssertClock(DayAfterRainySeasonStart, WakeMinute);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_OnFirstDayOfSeason_DoesNotClear()
        {
            yield return LoadFarmOnDay(PlayModeTestHelpers.FirstSummerDay, Plot(_firstSoil, CarrotCropId, 1, Dry));

            // 계절의 첫날에 저장을 불러오는 것은 정리하지 않는다.
            AssertCrop(_firstSoil, CarrotCropId, 1, "여름의 첫날에 불러온 당근");
            Assert.AreEqual(1, Farm.PlotCount);
            Assert.AreEqual(CarrotSproutTileName, FarmTileNameAt(FarmCropsLayerName, _firstSoil));

            // SetTime 으로 계절의 첫날에 놓는 것도 정리하지 않는다.
            Cycle.SetTime(PlayModeTestHelpers.FirstWinterDay, WakeMinute);

            AssertCrop(_firstSoil, CarrotCropId, 1, "SetTime 으로 겨울의 첫날에 놓은 뒤의 당근");
            Assert.AreEqual(CarrotSproutTileName, FarmTileNameAt(FarmCropsLayerName, _firstSoil), "SetTime 뒤에 작물의 타일이 바뀌었다");
        }

        // [정지] 로, 그날 10:00 의 Farm 에서 시작한다: 고양이는 N, 밭은 받은 기록, 가방은 시작 물품이다.
        private IEnumerator LoadFarmOnDay(int day, params string[] plotJsons)
        {
            yield return LoadGameOnDay(
                true,
                day,
                MidMorningMinute,
                FarmRegionId,
                _besideSoils,
                PlayModeTestHelpers.FarmJson(0, plotJsons),
                null,
                null);
        }

        // 지금 있는 곳에서 잠을 요청하고 확인 패널의 Yes 를 눌러 정산이 열릴 때까지 기다린다. 지역은 바뀌지 않는다.
        private IEnumerator SleepInPlaceToSummary()
        {
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");
            PlayModeTestHelpers.Click(SleepConfirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "정산 패널이 뜸");
        }

        private static string Plot(Vector2Int cell, string cropId, int growthDays, int watered)
        {
            return PlayModeTestHelpers.PlotJson(FarmRegionId, cell.x, cell.y, cropId, growthDays, watered);
        }

        // 칸의 기록은 남고 작물만 없다 (갈린 빈 흙).
        private void AssertEmptySoil(string regionId, Vector2Int cell, string label)
        {
            FarmPlot plot = PlotAt(regionId, cell);
            Assert.AreEqual(NoCrop, plot.CropId, label + ": 작물이 남았다");
            Assert.AreEqual(0, plot.GrowthDays, label + ": 성장일이 남았다");
        }

        private void AssertCrop(Vector2Int cell, string cropId, int growthDays, string label)
        {
            FarmPlot plot = PlotAt(FarmRegionId, cell);
            Assert.AreEqual(cropId, plot.CropId, label + ": 작물");
            Assert.AreEqual(growthDays, plot.GrowthDays, label + ": 성장일");
        }
    }
}
