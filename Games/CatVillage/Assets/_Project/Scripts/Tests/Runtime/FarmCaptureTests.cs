using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
    /// 밭의 모든 단계와 핫바, 안내, 정산 줄을 PNG 로 남긴다. 사람이 색과 배치를 눈으로 확인할 때만 쓴다.
    /// 환경 변수 CATVILLAGE_CAPTURE_DIR 이 없으면 건너뛴다.
    /// </summary>
    public sealed class FarmCaptureTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string HomeRegionId = "Home";
        private const string StartSpawnId = "Start";
        private const string FromVillageSpawnId = "FromVillage";
        private const string FromFarmSpawnId = "FromFarm";

        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";
        private const string CatnipItemId = "Catnip";

        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";
        private const string PumpkinCropId = "Pumpkin";
        private const string NoCrop = "";

        // 작물이 다 자라는 데 걸리는 물 준 날의 수.
        private const int CatnipDays = 2;
        private const int CarrotDays = 3;
        private const int PumpkinDays = 4;

        // 새 게임의 가방: 도구는 하나씩, 씨앗은 여섯 개씩. 캡처는 거기에 Catnip 셋을 더한다.
        private const int StarterToolCount = 1;
        private const int StarterSeedCount = 6;
        private const int CapturedCatnipCount = 3;

        // 핫바 캡처에서 고르는 칸 (물뿌리개).
        private const int SelectedSlotIndex = 1;

        // 저장의 물 표시.
        private const int Dry = 0;
        private const int Watered = 1;

        // Farm 의 흙은 x 5..10, y 10..12 다. 왼쪽 끝의 x 와 세 줄의 y.
        private const int SoilLeftX = 5;
        private const int TopRowY = 12;
        private const int MiddleRowY = 11;
        private const int BottomRowY = 10;

        private const int NoonMinute = 720;
        private const int NightMinute = 1380;

        // 19.5:9 화면. 핫바가 밭과 문을 얼마나 가리는지 본다.
        private const int WideCaptureWidth = 1624;
        private const int WideCaptureHeight = 750;

        private const string FarmStagesFileName = "m3_1_farm_stages.png";
        private const string FarmNightFileName = "m3_2_farm_night.png";
        private const string HotbarFileName = "m3_3_hud_hotbar.png";
        private const string HotbarWideFileName = "m3_4_hud_hotbar_wide.png";
        private const string BagFullNoticeFileName = "m3_5_bag_full_notice.png";
        private const string VillageFieldFileName = "m3_6_village_field.png";
        private const string HomeDoorWideFileName = "m3_7_home_door_wide.png";
        private const string SummaryLinesFileName = "m3_8_summary_lines.png";

        // 테스트가 쓰는 칸. Vector2Int 는 const 가 될 수 없고 테스트는 static 필드를 두지 않으므로 인스턴스의 readonly 필드로 둔다.
        // Farm 의 흙의 왼쪽 아래 칸. 다 자란 Carrot 을 심어 두고 마지막에 수확한다.
        private readonly Vector2Int _matureSoil = new Vector2Int(SoilLeftX, BottomRowY);

        // 그 칸에 닿는 Farm 의 풀밭. 고양이가 여기 서면 어느 흙도 가리지 않는다.
        private readonly Vector2Int _besideSoil = new Vector2Int(4, 9);

        // Village 의 흙 두 칸과, 그 아래의 풀밭.
        private readonly Vector2Int _villageSoil = new Vector2Int(16, 4);
        private readonly Vector2Int _secondVillageSoil = new Vector2Int(17, 4);
        private readonly Vector2Int _besideVillageSoil = new Vector2Int(16, 3);

        // Home 의 들어오는 자리. 나가는 문 바로 위다.
        private readonly Vector2Int _homeEntry = new Vector2Int(4, 1);

        [UnityTest]
        public IEnumerator Capture_FarmScreens_SavesWhenRequested()
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);

            // 시각을 직접 정해 찍으므로 [정지] 로 불러온다. 페이드와 패널, 안내는 실제 시간으로 돈다.
            yield return LoadGameWithFarm(true, FarmRegionId, _besideSoil, CreateFarmJson(), CreateBagJson());

            // 낮과 밤의 밭. 맨흙, 갈린 흙, 물 준 흙과 작물의 단계가 한 화면에 있다.
            Cycle.SetTime(SeededDay, NoonMinute);
            yield return null;
            SaveShot(directory, FarmStagesFileName, false);

            Cycle.SetTime(SeededDay, NightMinute);
            yield return null;
            SaveShot(directory, FarmNightFileName, false);

            // 핫바. 칸 하나를 골라 선택 표시도 함께 찍는다.
            Cycle.SetTime(SeededDay, NoonMinute);
            TapSlot(SelectedSlotIndex);
            Assert.AreEqual(SelectedSlotIndex, Bag.SelectedIndex, "핫바의 칸이 골라지지 않았다");
            yield return null;
            SaveShot(directory, HotbarFileName, true);
            SaveShot(directory, HotbarWideFileName, true, WideCaptureWidth, WideCaptureHeight);

            // 가방이 가득 찼다는 안내. 실제 시간으로 사라지므로 뜬 직후에 찍는다.
            // 앞의 캡처로 길어진 프레임이 안내의 남은 시간을 한 번에 깎지 않게, 그 프레임을 먼저 흘려보낸 뒤에 낸다.
            yield return null;
            Services.Get<EventBus>().Publish(new InventoryFull());
            yield return null;
            Assert.IsTrue(Notice.IsVisible, "안내를 찍기 전에 사라졌다");
            SaveShot(directory, BagFullNoticeFileName, true);
            yield return PlayModeTestHelpers.WaitUntil(() => !Notice.IsVisible, "안내가 사라짐");

            // 지역을 바꾼 뒤 한 프레임을 넘겨 이전 지역이 파괴되게 한다.
            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId));
            yield return null;
            StandAt(_besideVillageSoil);
            SaveShot(directory, VillageFieldFileName, true);

            Assert.IsTrue(World.WarpTo(HomeRegionId, FromFarmSpawnId));
            yield return null;
            StandAt(_homeEntry);
            SaveShot(directory, HomeDoorWideFileName, true, WideCaptureWidth, WideCaptureHeight);

            // 정산의 농사 줄: 다 자란 작물 하나를 수확하고, 물 준 작물이 있는 채로 하루를 끝낸다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId));
            yield return null;
            StandAt(_besideSoil);
            Assert.IsTrue(UseCell(_matureSoil), "다 자란 칸의 동작이 거절됐다");
            Assert.AreEqual(1, Farm.HarvestedToday, "정산에 찍을 수확이 일어나지 않았다");
            yield return SleepToSummary();
            yield return null;
            SaveShot(directory, SummaryLinesFileName, true);

            // 테스트가 연 패널은 버튼으로 닫고, 아침에 화면이 다 밝아질 때까지 기다린 뒤 끝낸다.
            yield return DismissSummary();
        }

        // 캡처할 밭. 작물 타일 12장 가운데 11장이 찍힌다 (Catnip 은 2일이라 자라는 중 단계가 없다).
        private string CreateFarmJson()
        {
            var plots = new List<string>();

            // 윗줄: 맨흙(기록 없음), 갈린 흙, 갈고 물 준 흙.
            plots.Add(FarmPlotJson(SoilLeftX + 1, TopRowY, NoCrop, 0, Dry));
            plots.Add(FarmPlotJson(SoilLeftX + 2, TopRowY, NoCrop, 0, Watered));

            // 가운뎃줄: Catnip 0, 1, 2일 다음에 Carrot 0, 1, 2일.
            for (int days = 0; days <= CatnipDays; days++)
            {
                plots.Add(FarmPlotJson(SoilLeftX + days, MiddleRowY, CatnipCropId, days, Dry));
            }

            for (int days = 0; days < CarrotDays; days++)
            {
                plots.Add(FarmPlotJson(SoilLeftX + CatnipDays + 1 + days, MiddleRowY, CarrotCropId, days, Dry));
            }

            // 아랫줄: 다 자란 Carrot, Pumpkin 0, 1, 2일과 다 자란 Pumpkin, 물 준 Catnip 0일.
            plots.Add(FarmPlotJson(_matureSoil.x, _matureSoil.y, CarrotCropId, CarrotDays, Dry));
            for (int days = 0; days < PumpkinDays - 1; days++)
            {
                plots.Add(FarmPlotJson(SoilLeftX + 1 + days, BottomRowY, PumpkinCropId, days, Dry));
            }

            plots.Add(FarmPlotJson(SoilLeftX + PumpkinDays, BottomRowY, PumpkinCropId, PumpkinDays, Dry));
            plots.Add(FarmPlotJson(SoilLeftX + PumpkinDays + 1, BottomRowY, CatnipCropId, 0, Watered));

            // Village 의 밭: 갈린 흙과 Carrot 1일.
            plots.Add(PlayModeTestHelpers.PlotJson(VillageRegionId, _villageSoil.x, _villageSoil.y, NoCrop, 0, Dry));
            plots.Add(
                PlayModeTestHelpers.PlotJson(
                    VillageRegionId, _secondVillageSoil.x, _secondVillageSoil.y, CarrotCropId, 1, Dry));

            return PlayModeTestHelpers.FarmJson(0, plots.ToArray());
        }

        // 시작 물품 다섯 칸 뒤에 Catnip 셋. 고른 칸은 없다.
        private static string CreateBagJson()
        {
            return PlayModeTestHelpers.InventoryJson(
                Inventory.NoSelection,
                PlayModeTestHelpers.SlotJson(HoeItemId, StarterToolCount),
                PlayModeTestHelpers.SlotJson(WateringCanItemId, StarterToolCount),
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(PumpkinSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, CapturedCatnipCount));
        }

        private static string FarmPlotJson(int cellX, int cellY, string cropId, int growthDays, int watered)
        {
            return PlayModeTestHelpers.PlotJson(FarmRegionId, cellX, cellY, cropId, growthDays, watered);
        }

        private static void SaveShot(string directory, string fileName, bool includeUi)
        {
            SaveShot(
                directory, fileName, includeUi, PlayModeTestHelpers.CaptureWidth, PlayModeTestHelpers.CaptureHeight);
        }

        private static void SaveShot(string directory, string fileName, bool includeUi, int width, int height)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, includeUi, width, height);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }
    }
}
