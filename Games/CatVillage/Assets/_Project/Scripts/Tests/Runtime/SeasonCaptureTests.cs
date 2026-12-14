using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 네 계절의 마을, 비와 눈, 겨울밤의 농장, 계절이 바뀐 정산, 가을의 가게, 철 지난 씨앗의 안내를 PNG 로 남긴다.
    /// 사람이 색과 배치를 눈으로 확인할 때만 쓴다. 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class SeasonCaptureTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string FromVillageSpawnId = "FromVillage";

        private const string CarrotCropId = "Carrot";
        private const string NoCrop = "";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";

        private const int FirstDay = 1;
        private const int LastSpringDay = 28;
        private const int SixthWinterDay = 90;
        private const int MidMorningMinute = 600;
        private const int Noon = 720;
        private const int LateEvening = 1320;

        // 가을의 가게를 찍을 때의 재화. 세 줄 가운데 줄 0 (20) 과 줄 1 (40) 은 살 수 있고 줄 2 (50) 는 살 수 없게 보인다.
        private const int ShopCoins = 45;
        private const int AutumnShopRowCount = 3;

        // 철 지난 씨앗의 안내를 찍을 때 가방에 넣어 두는 호박 씨앗의 수 (시작 물품이 아니다).
        private const int CarriedPumpkinSeedCount = 6;

        // 당근이 다 자라는 데 걸리는 물 준 날의 수.
        private const int CarrotDays = 3;

        // 저장의 물 표시.
        private const int Dry = 0;
        private const int Watered = 1;

        private const string VillageSpringFileName = "m6-village-spring.png";
        private const string VillageSummerFileName = "m6-village-summer.png";
        private const string VillageAutumnFileName = "m6-village-autumn.png";
        private const string VillageWinterFileName = "m6-village-winter.png";
        private const string VillageRainFileName = "m6-village-rain.png";
        private const string VillageSnowFileName = "m6-village-snow.png";
        private const string FarmWinterNightFileName = "m6-farm-winter-night.png";
        private const string SummarySeasonFileName = "m6-summary-season.png";
        private const string ShopAutumnFileName = "m6-shop-autumn.png";
        private const string NoticeOutOfSeasonFileName = "m6-notice-out-of-season.png";

        // 테스트가 쓰는 칸. Vector2Int 는 const 가 될 수 없고 테스트는 static 필드를 두지 않으므로 인스턴스의 readonly 필드로 둔다.
        // Village 의 스폰 Start.
        private readonly Vector2Int _start = new Vector2Int(7, 2);

        // Farm 의 흙 둘 (S1, S2) 과 둘에 닿는 풀밭 (N).
        private readonly Vector2Int _firstSoil = new Vector2Int(5, 10);
        private readonly Vector2Int _secondSoil = new Vector2Int(6, 10);
        private readonly Vector2Int _besideSoils = new Vector2Int(6, 9);

        [UnityTest]
        public IEnumerator Capture_SeasonScreens_SavesWhenRequested()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);

            // 시각을 정해 찍으므로 [정지] 다. 페이드와 패널, 안내는 실제 시간으로 돈다.
            // 네 계절의 마을: 같은 씬에서 날짜만 옮긴다. 정오라 조명이 가장 밝다.
            yield return LoadGameFrozen();
            Cycle.SetTime(FirstDay, Noon);
            yield return null;
            SaveShot(directory, VillageSpringFileName);

            Cycle.SetTime(PlayModeTestHelpers.FirstSummerDay, Noon);
            yield return null;
            SaveShot(directory, VillageSummerFileName);

            Cycle.SetTime(PlayModeTestHelpers.FirstAutumnDay, Noon);
            yield return null;
            SaveShot(directory, VillageAutumnFileName);

            Cycle.SetTime(PlayModeTestHelpers.FirstWinterDay, Noon);
            yield return null;
            SaveShot(directory, VillageWinterFileName);

            // 비와 눈: 무늬의 반복 수를 캔버스의 크기에 맞춘 뒤에 찍는다.
            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            Cycle.SetTime(PlayModeTestHelpers.FirstRainyDay, Noon);
            yield return null;
            Assert.IsTrue(WeatherDisplay.IsOverlayVisible, "찍을 비의 무늬가 보이지 않는다");
            SettleWeatherOverlay();
            SaveShot(directory, VillageRainFileName);

            AssertWeather(PlayModeTestHelpers.FirstSnowyDay, Weather.Snow);
            Cycle.SetTime(PlayModeTestHelpers.FirstSnowyDay, Noon);
            yield return null;
            Assert.IsTrue(WeatherDisplay.IsOverlayVisible, "찍을 눈의 무늬가 보이지 않는다");
            SettleWeatherOverlay();
            SaveShot(directory, VillageSnowFileName);

            // 겨울밤의 농장: 지역을 바꾼 뒤 한 프레임을 넘겨 이전 지역이 파괴되게 한다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");
            Cycle.SetTime(SixthWinterDay, LateEvening);
            yield return null;
            SaveShot(directory, FarmWinterNightFileName);

            // 장면마다 저장을 다시 심어 불러온다. 앞 장면의 섹션이 파일에 남으므로 밭, 가방, 경제를 매번 전부 적는다.
            // 계절이 바뀐 정산: 봄의 마지막 날, 물 준 당근 둘. 하나는 그 밤에 다 자라 남고 하나는 사라진다.
            yield return LoadGameOnDay(
                true,
                LastSpringDay,
                MidMorningMinute,
                FarmRegionId,
                _besideSoils,
                PlayModeTestHelpers.FarmJson(
                    0, Plot(_firstSoil, CarrotCropId, CarrotDays - 1, Watered), Plot(_secondSoil, CarrotCropId, 1, Watered)),
                PlayModeTestHelpers.StarterBagJson(),
                PlayModeTestHelpers.EconomyJson(0));
            yield return SleepToSummary();
            yield return null;
            SaveShot(directory, SummarySeasonFileName);

            // 테스트가 연 패널은 버튼으로 닫는다.
            yield return DismissSummary();

            // 가을의 가게: 줄이 셋이다.
            yield return LoadGameOnDay(
                true,
                PlayModeTestHelpers.FirstAutumnDay,
                MidMorningMinute,
                VillageRegionId,
                _start,
                PlayModeTestHelpers.FarmJson(0),
                PlayModeTestHelpers.StarterBagJson(),
                PlayModeTestHelpers.EconomyJson(ShopCoins));
            yield return OpenShop();
            Assert.AreEqual(AutumnShopRowCount, Shop.RowCount, "찍을 가게 창의 줄이 셋이 아니다");
            SaveShot(directory, ShopAutumnFileName);
            yield return CloseShop();

            // 철 지난 씨앗의 안내: 봄의 갈린 흙에 호박 씨앗을 쓴다.
            yield return LoadGameOnDay(
                true,
                FirstDay,
                MidMorningMinute,
                FarmRegionId,
                _besideSoils,
                PlayModeTestHelpers.FarmJson(0, Plot(_firstSoil, NoCrop, 0, Dry)),
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PumpkinSeedsItemId, CarriedPumpkinSeedCount)),
                PlayModeTestHelpers.EconomyJson(0));
            SelectItem(PumpkinSeedsItemId);

            // 안내는 실제 시간으로 사라지므로 뜬 직후에 찍는다.
            // 씬을 불러오느라 길어진 프레임이 안내의 남은 시간을 한 번에 깎지 않게, 그 프레임을 먼저 흘려보낸 뒤에 누른다.
            yield return null;
            Assert.IsTrue(UseCell(_firstSoil), "철 지난 씨앗의 동작이 받아들여지지 않았다");
            yield return null;
            Assert.IsTrue(Notice.IsVisible, "안내를 찍기 전에 사라졌거나 뜨지 않았다");
            Assert.AreEqual(OutOfSeasonText, Notice.Text);
            SaveShot(directory, NoticeOutOfSeasonFileName);
        }

        private static string Plot(Vector2Int cell, string cropId, int growthDays, int watered)
        {
            return PlayModeTestHelpers.PlotJson(FarmRegionId, cell.x, cell.y, cropId, growthDays, watered);
        }

        // UI 를 포함해 기본 크기로 찍는다.
        private static void SaveShot(string directory, string fileName)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, true);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
