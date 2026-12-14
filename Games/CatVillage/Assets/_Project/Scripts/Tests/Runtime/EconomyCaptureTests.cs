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
    /// 출하 상자, 가게 좌판, 재화 표시, 가게 창, 정산의 네 줄, 그동안 화면을 PNG 로 남긴다. 사람이 색과 배치를 눈으로 확인할 때만 쓴다.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class EconomyCaptureTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string StartSpawnId = "Start";

        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const string PumpkinItemId = "Pumpkin";

        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";

        // 새 게임의 가방: 도구는 하나씩, 씨앗은 여섯 개씩. 씨앗과 수확물의 최대 묶음은 99 다.
        private const int StarterToolCount = 1;
        private const int StarterSeedCount = 6;
        private const int FullStack = 99;

        // 고른 칸이 없는 저장의 값.
        private const int NoSelectedIndex = -1;

        // 재화 표시를 찍을 때의 재화와 그 글자.
        private const int HudCoins = 1234;
        private const string HudCoinsText = "1234";

        // 가게 창을 찍을 때의 재화. 봄의 두 줄, 줄 0 (10) 과 줄 1 (20) 이 다 살 수 있게 보인다.
        private const int ShopCoins = 25;
        private const int CatnipSeedsRow = 0;
        private const int SpringShopRowCount = 2;

        // 정산의 네 줄을 찍을 때 상자에 든 Carrot 의 수.
        private const int SummaryBinCarrotCount = 2;

        // 그동안 화면을 찍을 때의 재화, 상자에 든 Catnip 의 수, 자리를 비운 날의 수.
        private const int AwayCoins = 5;
        private const int AwayBinCatnipCount = 2;
        private const int AwayDays = 3;

        // Catnip 이 다 자라는 데 걸리는 물 준 날의 수.
        private const int CatnipDays = 2;

        // 저장의 물 표시.
        private const int Dry = 0;
        private const int Watered = 1;

        // 19.5:9 화면. 가게 창이 시계와 안내에 겹치지 않는지 본다.
        private const int WideCaptureWidth = 1624;
        private const int WideCaptureHeight = 750;

        private const string FarmBinFileName = "m4_1_farm_bin.png";
        private const string VillageStallFileName = "m4_2_village_stall.png";
        private const string HudCoinsFileName = "m4_3_hud_coins.png";
        private const string ShopFileName = "m4_4_shop.png";
        private const string ShopWideFileName = "m4_5_shop_wide.png";
        private const string ShopBagFullFileName = "m4_6_shop_bag_full.png";
        private const string SummaryAllLinesFileName = "m4_7_summary_all_lines.png";
        private const string AwaySummaryFileName = "m4_8_away_summary.png";

        // 테스트가 쓰는 칸. Vector2Int 는 const 가 될 수 없고 테스트는 static 필드를 두지 않으므로 인스턴스의 readonly 필드로 둔다.
        // BH: Farm 의 출하 상자 (24, 4) 바로 아래의 풀밭.
        private readonly Vector2Int _besideBin = new Vector2Int(24, 3);

        // Village 의 스폰 Start 와, SS: 가게 좌판 (5, 13) 바로 아래의 풀밭.
        private readonly Vector2Int _start = new Vector2Int(7, 2);
        private readonly Vector2Int _besideStall = new Vector2Int(5, 12);

        // S: Farm 의 흙. S2: 그 오른쪽의 흙. N: S 에만 닿는 풀밭. A: 두 흙에 모두 닿는 풀밭.
        private readonly Vector2Int _soil = new Vector2Int(5, 10);
        private readonly Vector2Int _secondSoil = new Vector2Int(6, 10);
        private readonly Vector2Int _besideSoil = new Vector2Int(4, 9);
        private readonly Vector2Int _belowSoils = new Vector2Int(6, 9);

        [UnityTest]
        public IEnumerator Capture_EconomyScreens_SavesWhenRequested()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);

            // 장면마다 저장을 다시 심어 불러온다. 앞 장면의 섹션이 파일에 남으므로 다섯 섹션을 매번 전부 적는다.
            // 시각을 정해 찍으므로 [정지] 다. 페이드와 패널, 안내는 실제 시간으로 돈다.

            // 출하 상자: 고양이가 상자 바로 아래에 서 있다.
            yield return LoadGameWithEconomy(
                true,
                FarmRegionId,
                _besideBin,
                PlayModeTestHelpers.FarmJson(0),
                PlayModeTestHelpers.StarterBagJson(),
                PlayModeTestHelpers.EconomyJson(HudCoins));
            Assert.AreEqual(_besideBin, PlayerCell, "고양이가 상자 아래 칸에 있지 않다");
            yield return null;
            SaveShot(directory, FarmBinFileName);

            // 가게 좌판: 지역을 바꾼 뒤 한 프레임을 넘겨 이전 지역이 파괴되게 한다.
            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId), "Village 로 옮기지 못했다");
            yield return null;
            StandAt(_besideStall);
            SaveShot(directory, VillageStallFileName);

            // 시계 옆의 재화 표시.
            Assert.AreEqual(HudCoinsText, CoinsDisplay.Text, "찍을 재화가 HUD 에 보이지 않는다");
            SaveShot(directory, HudCoinsFileName);

            // 가게 창: 봄에는 줄이 둘이다.
            yield return LoadGameWithEconomy(
                true,
                VillageRegionId,
                _start,
                PlayModeTestHelpers.FarmJson(0),
                PlayModeTestHelpers.StarterBagJson(),
                PlayModeTestHelpers.EconomyJson(ShopCoins));
            yield return OpenShop();
            Assert.AreEqual(SpringShopRowCount, Shop.RowCount, "찍을 가게 창의 줄이 둘이 아니다");
            SaveShot(directory, ShopFileName);
            SaveShot(directory, ShopWideFileName, WideCaptureWidth, WideCaptureHeight);

            // 테스트가 연 창은 버튼으로 닫는다.
            yield return CloseShop();

            // 가게 창에서 뜬 안내: 가방이 가득 찬 채로 살 수 있는 줄을 누른다.
            yield return LoadGameWithEconomy(
                true,
                VillageRegionId,
                _start,
                PlayModeTestHelpers.FarmJson(0),
                CreateFullBagJson(),
                PlayModeTestHelpers.EconomyJson(ShopCoins));
            yield return OpenShop();

            // 안내는 실제 시간으로 사라지므로 뜬 직후에 찍는다.
            // 씬을 불러오느라 길어진 프레임이 안내의 남은 시간을 한 번에 깎지 않게, 그 프레임을 먼저 흘려보낸 뒤에 누른다.
            yield return null;
            ClickBuy(CatnipSeedsRow);
            yield return null;
            Assert.IsTrue(Notice.IsVisible, "안내를 찍기 전에 사라졌거나 뜨지 않았다");
            SaveShot(directory, ShopBagFullFileName);
            yield return CloseShop();

            // 정산의 네 줄: 다 자란 작물 하나를 수확하고, 물 준 작물과 상자에 든 것이 있는 채로 하루를 끝낸다.
            yield return LoadGameWithEconomy(
                true,
                FarmRegionId,
                _belowSoils,
                PlayModeTestHelpers.FarmJson(
                    0, Plot(_soil, CatnipCropId, CatnipDays, Dry), Plot(_secondSoil, CarrotCropId, 0, Watered)),
                PlayModeTestHelpers.StarterBagJson(),
                PlayModeTestHelpers.EconomyJson(
                    0, PlayModeTestHelpers.SlotJson(CarrotItemId, SummaryBinCarrotCount)));
            Assert.IsTrue(UseCell(_soil), "다 자란 칸의 동작이 거절됐다");
            Assert.AreEqual(1, Farm.HarvestedToday, "정산에 찍을 수확이 일어나지 않았다");
            yield return SleepToSummary();
            yield return null;
            SaveShot(directory, SummaryAllLinesFileName);

            // 테스트가 연 패널은 버튼으로 닫고, 아침에 화면이 다 밝아질 때까지 기다린다.
            yield return DismissSummary();

            // 그동안 화면: 물 준 작물과 상자에 든 것이 있는 저장을 심고, 사흘 치의 실제 시간을 비운 뒤에 켠다.
            // 지금 시각을 밀기 전에 떠 있는 씬부터 내린다. 떠 있는 씬의 DayCycle 이 그 틈을 먼저 보면
            // 제 상태로 날을 넘기고 저장해, 심은 파일과 저장 시각을 덮어쓴다.
            yield return PlayModeTestHelpers.DestroySceneObjects();
            FreezeTime();
            WriteSeededSave(
                FarmRegionId,
                _besideSoil,
                PlayModeTestHelpers.FarmJson(
                    0, Plot(_soil, CatnipCropId, 0, Watered), Plot(_secondSoil, CarrotCropId, 1, Dry)),
                PlayModeTestHelpers.StarterBagJson(),
                PlayModeTestHelpers.EconomyJson(
                    AwayCoins, PlayModeTestHelpers.SlotJson(CatnipItemId, AwayBinCatnipCount)));
            Now += AwayDays * PlayModeTestHelpers.AwayDaySeconds;
            yield return Relaunch(SceneNames.Game);

            // 패널의 글자는 그동안 화면으로 열린 것을 확인한 뒤에만 믿는다.
            yield return WaitForAwaySummary();
            yield return null;
            SaveShot(directory, AwaySummaryFileName);
            yield return DismissSummary();
        }

        // 빈 칸이 없는 가방 (아래 여덟 칸 뒤의 네 칸은 낚싯대다). Catnip 씨앗의 묶음도 가득 차서 하나도 더 들어가지 않는다. 고른 칸은 없다.
        private static string CreateFullBagJson()
        {
            return PlayModeTestHelpers.FullBagJson(
                NoSelectedIndex,
                PlayModeTestHelpers.SlotJson(HoeItemId, StarterToolCount),
                PlayModeTestHelpers.SlotJson(WateringCanItemId, StarterToolCount),
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, FullStack),
                PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(PumpkinSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, FullStack),
                PlayModeTestHelpers.SlotJson(CarrotItemId, FullStack),
                PlayModeTestHelpers.SlotJson(PumpkinItemId, FullStack));
        }

        private static string Plot(Vector2Int cell, string cropId, int growthDays, int watered)
        {
            return PlayModeTestHelpers.PlotJson(FarmRegionId, cell.x, cell.y, cropId, growthDays, watered);
        }

        // UI 를 포함해 기본 크기로 찍는다.
        private static void SaveShot(string directory, string fileName)
        {
            SaveShot(directory, fileName, PlayModeTestHelpers.CaptureWidth, PlayModeTestHelpers.CaptureHeight);
        }

        private static void SaveShot(string directory, string fileName, int width, int height)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, true, width, height);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
