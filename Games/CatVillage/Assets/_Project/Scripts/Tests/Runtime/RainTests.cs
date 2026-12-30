using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 비 오는 날이 시작될 때 밭에 물이 주어지는지 Game 씬에서 확인한다: 물 주기의 규칙 그대로이고 (다 자란 칸은 빼고 빈 갈린 흙도 젖는다),
    /// 새 날의 이벤트에서만 일어나고 (불러오기, 지역 진입, SetTime 은 아니다), 눈은 물을 주지 않는다.
    /// 비 오는 날에 새로 간 밭이 젖는지도 본다 (맑은 날과 눈 오는 날, 심기와 수확은 아니다). 전부 [정지] 다.
    /// </summary>
    public sealed class RainTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string HomeRegionId = "Home";
        private const string FromHomeSpawnId = "FromHome";
        private const string FromFarmSpawnId = "FromFarm";
        private const string FromVillageSpawnId = "FromVillage";
        private const string ClockSectionId = "clock";
        private const string FarmSectionId = "farm";

        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";
        private const string RadishCropId = "Radish";
        private const string CabbageCropId = "Cabbage";
        private const string NoCrop = "";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CatnipItemId = "Catnip";

        // 타일 에셋의 이름. 빌더가 만든 에셋의 파일 이름과 같다.
        private const string TilledTileName = "TILE_SoilTilled";
        private const string WateredTileName = "TILE_SoilWatered";

        // 강제 취침의 정산 첫 줄.
        private const string ForcedLine = "Dozed off. A neighbor carried you home.";
        private const string RestLine = "\nA restful day.";

        // 비에 젖은, 아직 자라지 않은 Catnip 이 디스크의 farm 섹션에 적히는 모양.
        private const string RainWateredCatnipJson = "\"_cropId\":\"Catnip\",\"_growthDays\":0,\"_watered\":1";

        private const int WakeMinute = 360;
        private const int MidMorningMinute = 600;

        // 첫 비(날 12)의 앞뒤, 첫 눈(날 87)의 전날, 처음으로 비가 오는 계절의 첫날(날 449)의 전날.
        private const int TwoDaysBeforeFirstRain = 10;
        private const int DayBeforeFirstRain = 11;
        private const int DayAfterFirstRain = 13;
        private const int DayBeforeFirstSnow = 86;
        private const int DayBeforeRainySeasonStart = 448;

        private const int ThreeDays = 3;

        // 작물이 다 자라는 데 걸리는 물 준 날의 수.
        private const int CatnipDays = 2;
        private const int CabbageDays = 5;

        // 저장의 물 표시.
        private const int Dry = 0;
        private const int Watered = 1;

        // Farm 의 흙 셋 (S1 ~ S3) 과 그 셋에 닿는 풀밭 (N). Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _firstSoil = new Vector2Int(5, 10);
        private readonly Vector2Int _secondSoil = new Vector2Int(6, 10);
        private readonly Vector2Int _thirdSoil = new Vector2Int(7, 10);
        private readonly Vector2Int _besideSoils = new Vector2Int(6, 9);

        // Home 의 침대 옆.
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);

        [UnityTest]
        public IEnumerator Sleep_IntoRainyDay_WatersTilledPlotsExceptRipeOnes()
        {
            yield return SleepIntoFirstRain();

            AssertPlot(_firstSoil, CatnipCropId, 0, true, "덜 자란 Catnip");
            AssertPlot(_secondSoil, NoCrop, 0, true, "갈린 빈 흙");
            AssertPlot(_thirdSoil, CatnipCropId, CatnipDays, false, "다 자란 Catnip");
            Assert.AreEqual(ForcedLine + RestLine, SummaryText, "비는 정산에 줄을 더하지 않는다");
            yield return DismissSummary();
            AssertClock(PlayModeTestHelpers.FirstRainyDay, WakeMinute);
        }

        [UnityTest]
        public IEnumerator Sleep_ThroughRainyDay_GrowsRainWateredCrop()
        {
            yield return LoadFarmOnDay(DayBeforeFirstRain, Plot(_firstSoil, CatnipCropId, 0, Dry));
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            AssertWeather(DayAfterFirstRain, Weather.Clear);

            yield return SleepToSummary();
            yield return DismissSummary();
            yield return SleepToSummary();

            // 비에 젖은 작물은 그날 밤에 자란다. 다음 날은 맑아 다시 젖지 않는다.
            Assert.AreEqual(ForcedLine + "\nCrops grew: 1", SummaryText);
            AssertPlot(_firstSoil, CatnipCropId, 1, false, "비 온 날 밤을 지난 Catnip");
            yield return DismissSummary();
            AssertClock(DayAfterFirstRain, WakeMinute);
        }

        [UnityTest]
        public IEnumerator Relaunch_OnRainyDay_DoesNotWater()
        {
            yield return LoadFarmOnDay(
                PlayModeTestHelpers.FirstRainyDay,
                Plot(_firstSoil, CatnipCropId, 0, Dry),
                Plot(_secondSoil, NoCrop, 0, Dry));
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);

            // 이어 하는 날에는 비가 물을 주지 않는다.
            AssertPlot(_firstSoil, CatnipCropId, 0, false, "비 오는 날에 불러온 Catnip");
            AssertPlot(_secondSoil, NoCrop, 0, false, "비 오는 날에 불러온 빈 흙");

            // 지역에 들어오는 것도 비를 내리지 않는다.
            Assert.IsTrue(World.WarpTo(VillageRegionId, FromFarmSpawnId), "Village 로 옮기지 못했다");
            yield return null;
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");
            yield return null;

            AssertPlot(_firstSoil, CatnipCropId, 0, false, "Farm 에 다시 들어온 뒤의 Catnip");
            AssertPlot(_secondSoil, NoCrop, 0, false, "Farm 에 다시 들어온 뒤의 빈 흙");
            Assert.AreEqual(TilledTileName, FarmTileNameAt(FarmSoilLayerName, _firstSoil), "마른 칸이 젖은 흙으로 그려졌다");

            yield return SleepToSummary();

            // 젖지 않았으므로 그 밤에 자라지 않는다.
            Assert.AreEqual(0, PlotAt(FarmRegionId, _firstSoil).GrowthDays, "물을 주지 않았는데 자랐다");
            Assert.AreEqual(ForcedLine + RestLine, SummaryText);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Till_OnRainyDay_WetsNewSoil()
        {
            yield return LoadFarmOnDay(DayBeforeFirstRain, Plot(_firstSoil, NoCrop, 0, Dry));
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);

            yield return SleepToSummary();
            yield return DismissSummary();
            yield return ReturnToSoils();
            Assert.IsTrue(PlotAt(FarmRegionId, _firstSoil).IsWatered, "전제: 비가 왔다");

            // 비가 내리는 날이다. 새로 간 밭도 젖고, 젖은 흙으로 그려진다.
            // M11 S6: 호미·물뿌리개를 고르지 않는다. 빈손도 맨흙을 갈고, 젖은 빈 흙에 할 일이 없음은 든 것과 무관하다.
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 빈손이다");
            Assert.IsTrue(UseCell(_secondSoil), "갈기");
            AssertPlot(_secondSoil, NoCrop, 0, true, "비 오는 날에 새로 간 밭");
            Assert.AreEqual(WateredTileName, FarmTileNameAt(FarmSoilLayerName, _secondSoil), "새로 간 밭이 젖은 흙으로 그려지지 않았다");

            // 비가 준 물과 손으로 준 물은 같은 표시다. 더 할 일이 없다.
            Assert.IsFalse(Farm.CanUseAt(_secondSoil), "비에 젖은 새 밭에 빈손으로 할 일이 있다고 답했다");
        }

        [UnityTest]
        public IEnumerator Till_OnClearDay_StaysDry()
        {
            yield return LoadFarmOnDay(DayBeforeFirstRain, Plot(_firstSoil, NoCrop, 0, Dry));
            AssertWeather(DayBeforeFirstRain, Weather.Clear);

            // M11 S6: 호미 대신 빈손으로 간다. 지키는 것은 맑은 날에 간 밭이 마른다는 것이다.
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 빈손이다");
            Assert.IsTrue(UseCell(_secondSoil), "갈기");

            AssertPlot(_secondSoil, NoCrop, 0, false, "맑은 날에 새로 간 밭");
            Assert.AreEqual(TilledTileName, FarmTileNameAt(FarmSoilLayerName, _secondSoil), "마른 밭이 젖은 흙으로 그려졌다");
        }

        [UnityTest]
        public IEnumerator Till_OnSnowyDay_StaysDry()
        {
            yield return LoadFarmOnDay(PlayModeTestHelpers.FirstSnowyDay, Plot(_firstSoil, NoCrop, 0, Dry));
            AssertWeather(PlayModeTestHelpers.FirstSnowyDay, Weather.Snow);

            // M11 S6: 호미 대신 빈손으로 간다. 지키는 것은 눈 오는 날에 간 밭이 마른다는 것이다.
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 빈손이다");
            Assert.IsTrue(UseCell(_secondSoil), "갈기");

            // 눈은 흙을 적시지 않는다.
            AssertPlot(_secondSoil, NoCrop, 0, false, "눈 오는 날에 새로 간 밭");
            Assert.AreEqual(TilledTileName, FarmTileNameAt(FarmSoilLayerName, _secondSoil), "마른 밭이 젖은 흙으로 그려졌다");
        }

        [UnityTest]
        public IEnumerator PlantOrHarvest_OnRainyDay_DoesNotWater()
        {
            // 비 오는 날의 저장에서 이어 한다. 그날의 비는 내리지 않은 채라 밭이 말라 있다.
            yield return LoadFarmOnDay(
                PlayModeTestHelpers.FirstRainyDay,
                Plot(_firstSoil, NoCrop, 0, Dry),
                Plot(_secondSoil, CatnipCropId, CatnipDays, Dry));
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);

            SelectItem(CatnipSeedsItemId);
            Assert.IsTrue(UseCell(_firstSoil), "심기");
            Assert.IsTrue(UseCell(_secondSoil), "수확");

            // 젖는 것은 갈 때뿐이다. 심은 칸과 수확한 칸은 마른 채다.
            AssertPlot(_firstSoil, CatnipCropId, 0, false, "비 오는 날에 심은 칸");
            Assert.AreEqual(1, Bag.CountOf(CatnipItemId), "전제: 수확물이 가방에 들어왔다");
            AssertPlot(_secondSoil, NoCrop, 0, false, "비 오는 날에 수확한 칸");

            // 같은 날에 가는 밭은 젖는다. 오늘의 날씨로 판정한다 (새 날의 이벤트가 없었어도).
            // M11 S6: 호미로 바꿔 들지 않고 씨앗을 든 채 간다. 맨흙은 무엇을 들었든 갈기다.
            Assert.IsTrue(UseCell(_thirdSoil), "갈기");
            AssertPlot(_thirdSoil, NoCrop, 0, true, "이어 한 비 오는 날에 새로 간 밭");
        }

        [UnityTest]
        public IEnumerator SetTime_ToRainyDay_DoesNotWater()
        {
            yield return LoadFarmOnDay(DayBeforeFirstRain, Plot(_firstSoil, CatnipCropId, 0, Dry));
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);

            Cycle.SetTime(PlayModeTestHelpers.FirstRainyDay, MidMorningMinute);

            AssertPlot(_firstSoil, CatnipCropId, 0, false, "SetTime 으로 비 오는 날에 놓은 뒤의 Catnip");
        }

        [UnityTest]
        public IEnumerator Sleep_InBedIntoRainyDay_SavesWateredPlots()
        {
            yield return LoadGameOnDay(
                true,
                DayBeforeFirstRain,
                MidMorningMinute,
                HomeRegionId,
                _bedSide,
                PlayModeTestHelpers.FarmJson(0, Plot(_firstSoil, CatnipCropId, 0, Dry)),
                null,
                null);
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);

            yield return SleepInPlaceToSummary();

            // 정산이 열린 것을 처음 본 프레임이다. 비가 준 물이 새 날짜와 같은 저장에 실려 이미 디스크에 있어야 한다.
            string farm = PlayModeTestHelpers.ReadSection(SaveDirectory, FarmSectionId);
            Assert.IsNotNull(farm, "정산이 떴는데 디스크에 farm 섹션이 없다");
            StringAssert.Contains(RainWateredCatnipJson, farm);
            Assert.AreEqual(
                PlayModeTestHelpers.ClockJson(PlayModeTestHelpers.FirstRainyDay, WakeMinute, Now),
                PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId),
                "새 날짜가 저장되지 않았다");
            yield return DismissSummary();

            yield return Relaunch(SceneNames.Game);
            AssertPlot(_firstSoil, CatnipCropId, 0, true, "다시 켠 뒤의 Catnip");
        }

        [UnityTest]
        public IEnumerator Away_ThreeDaysWithRainInMiddle_GrowsOnRainyDayToo()
        {
            FreezeTime();
            WriteDaySave(
                TwoDaysBeforeFirstRain,
                MidMorningMinute,
                FarmRegionId,
                _besideSoils,
                PlayModeTestHelpers.FarmJson(
                    0, Plot(_firstSoil, CatnipCropId, 0, Watered), Plot(_secondSoil, CarrotCropId, 0, Dry)),
                null,
                null);
            Now += ThreeDays * PlayModeTestHelpers.AwayDaySeconds;

            yield return Relaunch(SceneNames.Game);
            AssertWeather(DayBeforeFirstRain, Weather.Clear);
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            AssertWeather(DayAfterFirstRain, Weather.Clear);
            yield return WaitForAwaySummary();

            // 날 10 의 끝에 Catnip 이, 비 오는 날 12 의 끝에 둘 다 자란다. 비가 없으면 1 이다.
            Assert.AreEqual("3 days passed.\nCrops grew: 3", SummaryText);
            AssertPlot(_firstSoil, CatnipCropId, CatnipDays, false, "두 번 자란 Catnip");
            Assert.IsTrue(Farm.IsMature(PlotAt(FarmRegionId, _firstSoil)), "Catnip 이 다 자라지 않았다");
            AssertPlot(_secondSoil, CarrotCropId, 1, false, "비로 한 번 자란 당근");
            AssertClock(DayAfterFirstRain, WakeMinute);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Away_EndingOnRainyDay_LeavesPlotsWatered()
        {
            FreezeTime();
            WriteDaySave(
                DayBeforeFirstRain,
                MidMorningMinute,
                FarmRegionId,
                _besideSoils,
                PlayModeTestHelpers.FarmJson(0, Plot(_firstSoil, CatnipCropId, 0, Dry)),
                null,
                null);
            Now += PlayModeTestHelpers.AwayDaySeconds;

            yield return Relaunch(SceneNames.Game);
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            yield return WaitForAwaySummary();

            Assert.AreEqual("1 day passed." + RestLine, SummaryText);
            AssertPlot(_firstSoil, CatnipCropId, 0, true, "비 오는 날에 돌아온 Catnip");
            AssertClock(PlayModeTestHelpers.FirstRainyDay, WakeMinute);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Sleep_IntoSnowyDay_DoesNotWater()
        {
            yield return LoadFarmOnDay(
                DayBeforeFirstSnow,
                Plot(_firstSoil, RadishCropId, 0, Dry),
                Plot(_secondSoil, NoCrop, 0, Dry));
            AssertWeather(PlayModeTestHelpers.FirstSnowyDay, Weather.Snow);

            yield return SleepToSummary();

            // 눈은 물을 주지 않는다.
            AssertPlot(_firstSoil, RadishCropId, 0, false, "눈 오는 날의 무");
            AssertPlot(_secondSoil, NoCrop, 0, false, "눈 오는 날의 빈 흙");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Sleep_IntoRainySeasonStart_ClearsThenWaters()
        {
            yield return LoadFarmOnDay(
                DayBeforeRainySeasonStart,
                Plot(_firstSoil, RadishCropId, 1, Dry),
                Plot(_secondSoil, CabbageCropId, CabbageDays, Dry),
                Plot(_thirdSoil, NoCrop, 0, Dry));
            AssertWeather(PlayModeTestHelpers.RainySeasonStartDay, Weather.Rain);

            yield return SleepToSummary();

            Assert.AreEqual("Winter 28, Year 4", SummaryPanel.TitleText);
            Assert.AreEqual(ForcedLine + "\nOut of season: 1\nSpring has come.", SummaryText);

            // 정리된 칸은 갈린 빈 흙으로 남아 비에 젖고, 다 자란 칸은 정리에도 비에도 그대로다.
            AssertPlot(_firstSoil, NoCrop, 0, true, "봄에 못 자라는 덜 자란 무");
            AssertPlot(_secondSoil, CabbageCropId, CabbageDays, false, "다 자란 양배추");
            Assert.IsTrue(Farm.IsMature(PlotAt(FarmRegionId, _secondSoil)), "다 자란 양배추가 수확할 수 없게 됐다");
            AssertPlot(_thirdSoil, NoCrop, 0, true, "갈린 빈 흙");
            yield return DismissSummary();
            AssertClock(PlayModeTestHelpers.RainySeasonStartDay, WakeMinute);
        }

        [UnityTest]
        public IEnumerator Sleep_IntoRainyDayInFarm_PaintsWateredSoil()
        {
            yield return LoadFarmOnDay(DayBeforeFirstRain, Plot(_firstSoil, CatnipCropId, 0, Dry));
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            Assert.AreEqual(TilledTileName, FarmTileNameAt(FarmSoilLayerName, _firstSoil), "전제: 마른 흙으로 그려져 있다");

            // 침대가 아닌 곳의 잠 요청은 테스트만의 길이다. Farm 에 그대로 있다.
            yield return SleepInPlaceToSummary();

            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id, "전제: Farm 에 그대로 있다");
            Assert.AreEqual(WateredTileName, FarmTileNameAt(FarmSoilLayerName, _firstSoil), "비에 젖은 칸이 젖은 흙으로 그려지지 않았다");
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator RainWateredPlot_EmptyHand_HasNothingMoreToDo()
        {
            // M11 S6: 물뿌리개 대신 빈손이다. 빈손은 마른 심은 칸에 물을 주는 손이라 "비가 준 물도 물이다"를 같게 지킨다.
            yield return SleepIntoFirstRain();
            yield return DismissSummary();
            yield return ReturnToSoils();
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 빈손이다");

            // 비가 준 물과 손으로 준 물은 같은 표시다.
            Assert.IsFalse(Farm.CanUseAt(_firstSoil), "비에 젖은 칸에 빈손으로 할 일이 있다고 답했다");

            // 다 자란 칸은 무엇을 들었든 수확이다.
            Assert.IsTrue(Farm.CanUseAt(_thirdSoil), "다 자란 칸에 할 일이 없다고 답했다");
        }

        // 날 11 의 Farm (S1 덜 자란 Catnip, S2 갈린 빈 흙, S3 다 자란 Catnip, 전부 마름) 에서 강제 취침해 비 오는 날 12 의 정산을 연다.
        private IEnumerator SleepIntoFirstRain()
        {
            yield return LoadFarmOnDay(
                DayBeforeFirstRain,
                Plot(_firstSoil, CatnipCropId, 0, Dry),
                Plot(_secondSoil, NoCrop, 0, Dry),
                Plot(_thirdSoil, CatnipCropId, CatnipDays, Dry));
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);

            yield return SleepToSummary();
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

        // 강제 취침 뒤에는 집에서 깬다. Farm 으로 옮겨 S1 ~ S3 에 닿는 풀밭(N)에 선다.
        private IEnumerator ReturnToSoils()
        {
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromHomeSpawnId), "Farm 으로 옮기지 못했다");

            // 지역을 바꾼 뒤 한 프레임을 넘겨 이전 지역이 파괴되게 한다.
            yield return null;
            StandAt(_besideSoils);
        }

        private static string Plot(Vector2Int cell, string cropId, int growthDays, int watered)
        {
            return PlayModeTestHelpers.PlotJson(FarmRegionId, cell.x, cell.y, cropId, growthDays, watered);
        }

        private void AssertPlot(Vector2Int cell, string cropId, int growthDays, bool isWatered, string label)
        {
            FarmPlot plot = PlotAt(FarmRegionId, cell);
            Assert.AreEqual(cropId, plot.CropId, label + ": 작물");
            Assert.AreEqual(growthDays, plot.GrowthDays, label + ": 성장일");
            Assert.AreEqual(isWatered, plot.IsWatered, label + ": 물 표시");
        }
    }
}
