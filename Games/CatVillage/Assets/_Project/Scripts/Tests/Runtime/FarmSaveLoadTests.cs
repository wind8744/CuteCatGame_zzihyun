using System.Collections;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 밭과 가방의 저장과 복원, 주기 저장을 Game 씬에서 검증한다. 표시가 없는 테스트는 [정지] 다.
    /// 밭과 가방의 초기 상태는 저장을 심어 만들고, 모든 파일은 이 테스트의 임시 폴더에만 쓴다 (실제 저장 폴더는 건드리지 않는다).
    /// </summary>
    public sealed class FarmSaveLoadTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string StartSpawnId = "Start";
        private const string UnknownRegionId = "Moon";
        private const string ClockSectionId = "clock";
        private const string WorldSectionId = "world";
        private const string FarmSectionId = "farm";
        private const string InventorySectionId = "inventory";
        private const string CorruptSuffix = ".corrupt-";
        private const string BackupSuffix = ".bak";

        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";
        private const string NoItemId = "";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";
        private const string CatnipItemId = "Catnip";
        private const string UnknownItemId = "Ghost";
        private const string CatnipCropId = "Catnip";
        private const string PumpkinCropId = "Pumpkin";
        private const string UnknownCropId = "Ghost";

        private const string TilledTileName = "TILE_SoilTilled";
        private const string WateredTileName = "TILE_SoilWatered";
        private const string CatnipSeedTileName = "TILE_CropCatnip_Seed";
        private const string CatnipSproutTileName = "TILE_CropCatnip_Sprout";
        private const string PumpkinMatureTileName = "TILE_CropPumpkin_Mature";

        private const string TitleCanvasName = "UI_TitleScreen";
        private const string NewGameButtonName = "NewGameButton";
        private const string NewGameConfirmName = "UI_NewGameConfirm";

        // 정산 본문에 나오는 수확 줄.
        private const string HarvestedOneLine = "Harvested: 1";

        // 갈린 흙 (5, 10) 의 기록이 farm 섹션에 남기는 글자.
        private const string SoilCellSavedText = "\"_cellX\":5,\"_cellY\":10";

        // 농사가 생기기 전(M2)의 빌드가 쓴 세이브 파일의 글자 그대로다 (SaveLoadTests.GoldenV1Text 와 같다). 앞으로 고치지 않는다.
        private const string GoldenM2Text = "{\"_formatVersion\":1,\"_savedAtUnix\":1795535276,\"_sections\":[{\"_id\":\"clock\",\"_version\":1,\"_json\":\"{\\\"_day\\\":3,\\\"_minuteOfDay\\\":615}\"},{\"_id\":\"world\",\"_version\":1,\"_json\":\"{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":16,\\\"_cellY\\\":1}\"}]}";

        // 그 파일의 저장 시각. 이 값을 지금으로 삼아 읽으면 저장한 그 순간에 다시 켠 것이 된다 (자리를 비운 틈이 없다).
        private const long GoldenSavedAtUnix = 1795535276L;

        // 그 파일에 든 값: 3일째 10:15, Farm 의 (16, 1). 그때는 집 문 앞이었고, 지도를 넓힌 뒤(M10b S4g)로는 걸을 수 있는 풀밭이라 그 자리에 그대로 선다.
        private const int GoldenM2Day = 3;
        private const int GoldenM2Minute = 615;
        private const int GoldenM2CellX = 16;
        private const int GoldenM2CellY = 1;

        // 섹션 "farm" 과 "inventory" 버전 1 의 골든 문자열. 한 번 통과한 뒤에는 고치지 않는다. 깨지면 섹션 버전을 올린다.
        private const string GoldenFarmText = "{\"_plots\":[{\"_regionId\":\"Farm\",\"_cellX\":3,\"_cellY\":7,\"_cropId\":\"Catnip\",\"_growthDays\":1,\"_watered\":1},{\"_regionId\":\"Farm\",\"_cellX\":4,\"_cellY\":7,\"_cropId\":\"Pumpkin\",\"_growthDays\":4,\"_watered\":0},{\"_regionId\":\"Village\",\"_cellX\":9,\"_cellY\":3,\"_cropId\":\"\",\"_growthDays\":0,\"_watered\":0}],\"_harvestedToday\":2}";
        private const string GoldenInventoryText = "{\"_slots\":[{\"_itemId\":\"Hoe\",\"_count\":1},{\"_itemId\":\"WateringCan\",\"_count\":1},{\"_itemId\":\"CatnipSeeds\",\"_count\":5},{\"_itemId\":\"CarrotSeeds\",\"_count\":6},{\"_itemId\":\"PumpkinSeeds\",\"_count\":6},{\"_itemId\":\"Catnip\",\"_count\":2},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0}],\"_selectedIndex\":1}";

        // 새 게임의 farm 섹션 (빈 밭). 버전 2 (M11): 끝에 밭의 단계가 붙는다.
        private const string GoldenEmptyFarmText = "{\"_plots\":[],\"_harvestedToday\":0,\"_level\":0}";

        // 골든 두 섹션에 든 값.
        private const int GoldenPlotCount = 3;
        private const int GoldenHarvestedToday = 2;
        private const int GoldenCatnipGrowthDays = 1;
        private const int GoldenCatnipSeedCount = 5;
        private const int GoldenCatnipCount = 2;
        private const int GoldenSelectedIndex = 1;

        // 새 게임의 가방 (M11 S7): 칸 0~1 씨앗(Catnip, Carrot) 여섯 개씩, 칸 2 부터 낚싯대의 칸 앞까지 빈 칸. 괭이와 물뿌리개는 없다.
        private const int NewGameCatnipSeedsSlot = 0;
        private const int NewGameCarrotSeedsSlot = 1;
        private const int NewGameFirstEmptySlot = 2;

        // 골든의 가방에서 괭이와 물뿌리개가 있던 칸. 읽으면 그 두 칸만 빈다.
        private const int GoldenHoeSlot = 0;
        private const int GoldenWateringCanSlot = 1;

        // 깨진 가방을 심는 시험의 앞 두 칸. 도구가 있던 자리를 낚싯대로 채운다 (M11 S6: 채움일 뿐이라 정규화의 판정과 무관하다).
        private const int FirstFillerSlot = 0;
        private const int SecondFillerSlot = 1;
        private const int CatnipSeedsSlot = 2;
        private const int CarrotSeedsSlot = 3;

        // 심는 저장의 가방(골든 문자열과 그 모양을 딴 것): 칸 4 에 호박 씨앗이 있고 첫 수확물은 칸 5 에 놓였다. 5 뒤는 빈 칸이다.
        // 호박 씨앗이 시작 물품이던 때의 저장의 모양이다.
        private const int PumpkinSeedsSlot = 4;
        private const int FirstEmptySlot = 5;
        private const int ToolCount = 1;
        private const int StarterSeedCount = 6;
        private const int EmptySlotCount = 0;

        // 씨앗과 수확물의 최대 묶음. 카탈로그 에셋의 값과 같다.
        private const int SeedMaxStack = 99;

        // 작물이 다 자라는 데 걸리는 물 준 날의 수. 작물 에셋의 값과 같다.
        private const int CatnipDaysToGrow = 2;
        private const int PumpkinDaysToGrow = 4;

        // 밭 기록의 물 표시와 성장일, 빈 밭의 수확 수.
        private const int DryFlag = 0;
        private const int WateredFlag = 1;
        private const int NoGrowthDays = 0;
        private const int OneGrowthDay = 1;
        private const int NothingHarvested = 0;

        // Farm 의 흙 둘 (5, 10), (6, 10) 과, 첫 흙에 닿는 풀밭 (4, 9).
        private const int SoilCellX = 5;
        private const int SoilCellY = 10;
        private const int SecondSoilCellX = 6;
        private const int SecondSoilCellY = 10;
        private const int BesideSoilCellX = 4;
        private const int BesideSoilCellY = 9;

        // Farm 의 풀밭 (1, 1). 걸을 수 있지만 흙이 아니다.
        private const int GrassCellX = 1;
        private const int GrassCellY = 1;

        // 월드에 없는 지역의 기록이 가리키는 칸.
        private const int UnknownRegionCellX = 0;
        private const int UnknownRegionCellY = 0;

        // Farm 에서 Village 로 가는 포털.
        private const int PortalCellX = 0;
        private const int PortalCellY = 8;

        // Village 의 흙 (16, 4). Farm 의 같은 좌표는 풀밭이다.
        private const int VillageSoilCellX = 16;
        private const int VillageSoilCellY = 4;

        // 고쳐 읽히는 값들: 일수(2)를 넘긴 성장일, 모르는 아이템의 수량, 최대 묶음을 넘긴 수량.
        private const int OvergrownGrowthDays = 9;
        private const int UnknownItemCount = 3;
        private const int OverfullCount = 500;

        // 깨진 가방에 앞서 든 정상 값들. 시작 물품과 달라야 앞 칸을 먼저 넣고 던지는 구현이 드러난다.
        private const int BrokenBagSelectedIndex = 3;
        private const int BrokenBagCatnipSeedCount = 1;
        private const int BrokenBagCatnipCount = 7;
        private const int NegativeCount = -1;

        // 주기 저장이 무시해야 하는 값을 넘겨 보는 횟수와 그 음수.
        private const int IgnoredAdvanceRepeats = 10;
        private const float NegativeSeconds = -100f;

        // 경계값을 쓰지 않으려고 주기를 절반씩 넘긴다. 프레임 사이에 흐른 실제 시간이 조금 섞여 있기 때문이다.
        private const float HalfOfPeriod = 0.5f;

        // Update 가 실제 시간으로 채워야 하는, 주기에서 남겨 두는 시간 (초).
        private const float LeftForUpdateSeconds = 1f;

        // 둘째 저장의 내용이 첫 저장과 달라지게 바꾸는 시각.
        private const int ChangedDay = 2;
        private const int ChangedMinute = 400;
        private const string ChangedDayText = "\"_day\":2";

        [UnityTest]
        public IEnumerator SaveNow_ThenRelaunch_RestoresPlotsBagAndSelection()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            yield return SeedFarm(true, EmptyFarmJson(), null);

            // 갈고, 심고, 물을 준다. 고양이가 흙에 닿는 칸에 있어 걷지 않고 그 자리에서 한다.
            // M11 S6: 빈손으로 갈고 씨앗을 든 채 심고 물을 준다. 복원을 보는 고른 칸은 씨앗의 칸이다 (물뿌리개의 칸 대신).
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 빈손이다");
            Assert.IsTrue(UseCell(soil), "가는 동작이 받아들여지지 않았다");
            SelectItem(CatnipSeedsItemId);
            int seedSlot = Bag.SelectedIndex;
            Assert.IsTrue(UseCell(soil), "심는 동작이 받아들여지지 않았다");
            Assert.IsTrue(UseCell(soil), "물 주는 동작이 받아들여지지 않았다");
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            yield return Relaunch(SceneNames.Game);

            FarmPlot plot = PlotAt(FarmRegionId, soil);
            Assert.AreEqual(CatnipCropId, plot.CropId, "작물");
            Assert.AreEqual(0, plot.GrowthDays, "성장일");
            Assert.IsTrue(plot.IsWatered, "물 표시");
            Assert.AreEqual(StarterSeedCount - 1, Bag.CountOf(CatnipSeedsItemId), "남은 씨앗");
            Assert.AreEqual(seedSlot, Bag.SelectedIndex, "고른 칸");
            Assert.IsTrue(Hotbar.IsSelected(seedSlot), "핫바의 선택 표시");
            Assert.AreEqual(WateredTileName, FarmTileNameAt(FarmSoilLayerName, soil), "흙 그림");
            Assert.AreEqual(CatnipSeedTileName, FarmTileNameAt(FarmCropsLayerName, soil), "작물 그림");
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenM2File_HasEmptyFarmAndStarterKit()
        {
            Now = GoldenSavedAtUnix;
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenM2Text);

            // 두 섹션이 없는 파일이다. 오류 로그 없이 빈 밭과 시작 물품으로 시작해야 한다.
            yield return Relaunch(SceneNames.Game);

            AssertClock(GoldenM2Day, GoldenM2Minute);
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id);
            Assert.AreEqual(new Vector2Int(GoldenM2CellX, GoldenM2CellY), PlayerCell);
            Assert.AreEqual(0, Farm.PlotCount, "농사가 생기기 전의 저장인데 밭에 기록이 있다");
            AssertStarterKit();

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            // 기존 두 섹션의 날짜·분·자리는 그대로고, 새 두 섹션이 붙는다. 시계는 버전 2 로 쓰여 틈의 기준 시각(지금)이 붙는다 (M11).
            Assert.AreEqual(PlayModeTestHelpers.ClockJson(GoldenM2Day, GoldenM2Minute, Now), ReadSavedSection(ClockSectionId));
            Assert.AreEqual(
                PlayModeTestHelpers.WorldJson(FarmRegionId, GoldenM2CellX, GoldenM2CellY), ReadSavedSection(WorldSectionId));
            Assert.AreEqual(GoldenEmptyFarmText, ReadSavedSection(FarmSectionId));
            // M11 S6: 쓰인 가방을 시험 도우미의 시작 가방 문자열(도구 둘이 든)과 견주지 않고, 메모리의 가방과 견준다.
            // 메모리의 가방이 새 게임의 시작 물품인지는 위의 AssertStarterKit 이 본다.
            Assert.AreEqual(Bag.CaptureState(), ReadSavedSection(InventorySectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenM3Sections_RestoresFarmAndBag()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            var secondSoil = new Vector2Int(SecondSoilCellX, SecondSoilCellY);
            var villageSoil = new Vector2Int(VillageSoilCellX, VillageSoilCellY);
            // 골든은 넓히기와 도구 없애기 앞의 저장이다. 그때의 버전으로 심는다: 가방은 2 (괭이와 물뿌리개가 있다), 시계와 밭은 1 (M11 S7, R2).
            FreezeTime();
            PlayModeTestHelpers.WriteSaveBeforeExpansion(
                SaveDirectory,
                Now,
                ClockSectionId,
                PlayModeTestHelpers.ClockJson(SeededDay, SeededMinute),
                WorldSectionId,
                PlayModeTestHelpers.WorldJson(FarmRegionId, BesideSoilCellX, BesideSoilCellY),
                FarmSectionId,
                GoldenFarmText,
                InventorySectionId,
                GoldenInventoryText);
            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(GoldenPlotCount, Farm.PlotCount, "기록의 수");
            Assert.AreEqual(GoldenHarvestedToday, Farm.HarvestedToday, "오늘의 수확 수");

            FarmPlot first = PlotAt(FarmRegionId, soil);
            Assert.AreEqual(CatnipCropId, first.CropId, "첫 기록의 작물");
            Assert.AreEqual(GoldenCatnipGrowthDays, first.GrowthDays, "첫 기록의 성장일");
            Assert.IsTrue(first.IsWatered, "첫 기록의 물 표시");

            FarmPlot second = PlotAt(FarmRegionId, secondSoil);
            Assert.AreEqual(PumpkinCropId, second.CropId, "둘째 기록의 작물");
            Assert.AreEqual(PumpkinDaysToGrow, second.GrowthDays, "둘째 기록의 성장일");
            Assert.IsFalse(second.IsWatered, "둘째 기록의 물 표시");

            // 셋째 기록은 떠 있지 않은 지역(Village)의 갈린 빈 흙이다.
            FarmPlot third = PlotAt(VillageRegionId, villageSoil);
            Assert.IsFalse(third.HasCrop, "셋째 기록에 작물이 있다");
            Assert.AreEqual(0, third.GrowthDays, "셋째 기록의 성장일");
            Assert.IsFalse(third.IsWatered, "셋째 기록의 물 표시");

            // 가방은 괭이와 물뿌리개의 두 칸만 비고 나머지 칸의 자리와 수가 그대로다 (M11 S7).
            // 골든의 고른 칸은 물뿌리개가 있던 칸이다. 그 칸이 비워졌으므로 고른 것이 없다 (M11 R2).
            AssertSlot(GoldenHoeSlot, NoItemId, EmptySlotCount);
            AssertSlot(GoldenWateringCanSlot, NoItemId, EmptySlotCount);
            Assert.AreEqual(0, Bag.CountOf(HoeItemId) + Bag.CountOf(WateringCanItemId), "없앤 도구가 가방에 남았다");
            AssertSlot(CatnipSeedsSlot, CatnipSeedsItemId, GoldenCatnipSeedCount);
            AssertSlot(CarrotSeedsSlot, CarrotSeedsItemId, StarterSeedCount);
            AssertSlot(PumpkinSeedsSlot, PumpkinSeedsItemId, StarterSeedCount);
            AssertSlot(FirstEmptySlot, CatnipItemId, GoldenCatnipCount);
            Assert.AreEqual(GoldenWateringCanSlot, GoldenSelectedIndex, "전제: 골든의 고른 칸은 물뿌리개의 칸이다");
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "고른 칸");

            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id, "전제: 지금 지역은 Farm 이다");
            Assert.AreEqual(WateredTileName, FarmTileNameAt(FarmSoilLayerName, soil), "첫 칸의 흙 그림");
            Assert.AreEqual(CatnipSproutTileName, FarmTileNameAt(FarmCropsLayerName, soil), "첫 칸의 작물 그림");
            Assert.AreEqual(TilledTileName, FarmTileNameAt(FarmSoilLayerName, secondSoil), "둘째 칸의 흙 그림");
            Assert.AreEqual(PumpkinMatureTileName, FarmTileNameAt(FarmCropsLayerName, secondSoil), "둘째 칸의 작물 그림");

            // Village 의 기록은 Farm 의 같은 좌표에 그리지 않는다.
            Assert.IsNull(FarmTileNameAt(FarmSoilLayerName, villageSoil), "다른 지역의 기록이 지금 지역에 칠해졌다");
        }

        [UnityTest]
        public IEnumerator Relaunch_HarvestedBeforeQuit_AppearsInThatNightsSummary()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            string farm = PlayModeTestHelpers.FarmJson(
                NothingHarvested,
                PlayModeTestHelpers.PlotJson(FarmRegionId, SoilCellX, SoilCellY, CatnipCropId, CatnipDaysToGrow, DryFlag));
            yield return SeedFarm(true, farm, null);

            // 아무것도 고르지 않아도 다 자란 칸은 수확이다.
            Assert.IsTrue(UseCell(soil), "수확하는 동작이 받아들여지지 않았다");
            Assert.AreEqual(1, Farm.HarvestedToday, "전제: 수확이 오늘의 수확 수에 잡혔다");
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(1, Farm.HarvestedToday, "껐다 켠 뒤 오늘의 수확 수가 사라졌다");
            Assert.AreEqual(1, Bag.CountOf(CatnipItemId), "껐다 켠 뒤 수확물이 사라졌다");

            yield return SleepToSummary();
            StringAssert.Contains(HarvestedOneLine, SummaryPanel.BodyText);

            // 테스트가 연 패널은 버튼으로 닫고 끝낸다.
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_PlotOnNonSoilCell_IsSkippedWithoutError()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);

            // 풀밭의 기록, 월드에 없는 지역의 기록, 정상 기록. 지도가 바뀌면 정상 저장에도 앞의 둘이 생길 수 있다.
            string farm = PlayModeTestHelpers.FarmJson(
                NothingHarvested,
                PlayModeTestHelpers.PlotJson(FarmRegionId, GrassCellX, GrassCellY, string.Empty, NoGrowthDays, DryFlag),
                PlayModeTestHelpers.PlotJson(
                    UnknownRegionId, UnknownRegionCellX, UnknownRegionCellY, string.Empty, NoGrowthDays, DryFlag),
                PlayModeTestHelpers.PlotJson(FarmRegionId, SoilCellX, SoilCellY, string.Empty, NoGrowthDays, DryFlag));

            // 기대해 둔 로그가 없으므로 Error 나 Exception 이 나면 테스트 러너가 실패로 만든다.
            // 건너뛴 기록을 알리는 경고는 난다. 그래서 경고까지 잡는 LogAssert.NoUnexpectedReceived 는 부르지 않는다.
            yield return SeedFarm(true, farm, null);

            Assert.AreEqual(1, Farm.PlotCount, "흙 위의 기록 하나만 남아야 한다");
            Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, soil, out _), "흙 위의 기록이 사라졌다");
            Assert.IsFalse(
                Farm.TryGetPlot(FarmRegionId, new Vector2Int(GrassCellX, GrassCellY), out _), "풀밭의 기록이 복원됐다");
            Assert.IsNull(
                FarmTileNameAt(FarmSoilLayerName, new Vector2Int(GrassCellX, GrassCellY)), "풀밭에 밭 그림이 칠해졌다");
        }

        [UnityTest]
        public IEnumerator Relaunch_UnknownCropAndOvergrownPlot_AreNormalized()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            var secondSoil = new Vector2Int(SecondSoilCellX, SecondSoilCellY);
            string farm = PlayModeTestHelpers.FarmJson(
                NothingHarvested,
                PlayModeTestHelpers.PlotJson(FarmRegionId, SoilCellX, SoilCellY, UnknownCropId, OneGrowthDay, WateredFlag),
                PlayModeTestHelpers.PlotJson(
                    FarmRegionId, SecondSoilCellX, SecondSoilCellY, CatnipCropId, OvergrownGrowthDays, DryFlag));
            yield return SeedFarm(true, farm, null);

            // 모르는 작물은 버리고 갈린 빈 흙으로 남긴다. 물 표시는 그대로다.
            FarmPlot first = PlotAt(FarmRegionId, soil);
            Assert.IsFalse(first.HasCrop, "모르는 작물이 남아 있다");
            Assert.AreEqual(0, first.GrowthDays, "작물을 버린 칸의 성장일");
            Assert.IsTrue(first.IsWatered, "작물을 버린 칸의 물 표시가 사라졌다");

            // 일수를 넘긴 성장일은 일수로 잘라 다 자란 것으로 본다.
            FarmPlot second = PlotAt(FarmRegionId, secondSoil);
            Assert.AreEqual(CatnipCropId, second.CropId, "둘째 기록의 작물");
            Assert.AreEqual(CatnipDaysToGrow, second.GrowthDays, "일수를 넘긴 성장일");
            Assert.IsTrue(Farm.IsMature(second), "일수를 넘긴 작물이 다 자란 것이 아니다");
        }

        [UnityTest]
        public IEnumerator Relaunch_UnknownItemAndOverfullStack_AreNormalized()
        {
            // 시작 물품에서 칸 2 를 모르는 아이템으로, 칸 3 을 최대 묶음을 넘는 수량으로 바꾼 가방. 앞 두 칸은 낚싯대다.
            string bag = PlayModeTestHelpers.InventoryJson(
                Inventory.NoSelection,
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(UnknownItemId, UnknownItemCount),
                PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, OverfullCount),
                PlayModeTestHelpers.SlotJson(PumpkinSeedsItemId, StarterSeedCount));
            yield return SeedFarm(true, EmptyFarmJson(), bag);

            AssertSlot(FirstFillerSlot, PlayModeTestHelpers.RodItemId, ToolCount);
            AssertSlot(SecondFillerSlot, PlayModeTestHelpers.RodItemId, ToolCount);
            AssertSlot(CatnipSeedsSlot, string.Empty, EmptySlotCount);
            AssertSlot(CarrotSeedsSlot, CarrotSeedsItemId, SeedMaxStack);
            AssertSlot(PumpkinSeedsSlot, PumpkinSeedsItemId, StarterSeedCount);
            for (int i = FirstEmptySlot; i < Bag.SlotCount; i++)
            {
                AssertSlot(i, string.Empty, EmptySlotCount);
            }

            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "고른 칸");
        }

        [UnityTest]
        public IEnumerator Relaunch_NegativeItemCount_KeepsStarterKitAndPreservesFile()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            string farm = PlayModeTestHelpers.FarmJson(
                NothingHarvested,
                PlayModeTestHelpers.PlotJson(FarmRegionId, SoilCellX, SoilCellY, string.Empty, NoGrowthDays, DryFlag));

            // 앞 칸들은 시작 물품과 다른 정상 값이고 마지막 칸만 잘못됐다. 앞 두 칸과 마지막 칸은 낚싯대다 (M11 S6: 호미·물뿌리개 대신).
            string bag = PlayModeTestHelpers.InventoryJson(
                BrokenBagSelectedIndex,
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, ToolCount),
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, BrokenBagCatnipSeedCount),
                PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(PumpkinSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, BrokenBagCatnipCount),
                PlayModeTestHelpers.SlotJson(string.Empty, EmptySlotCount),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, NegativeCount));

            // 가방의 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return SeedFarm(true, farm, bag);

            // 가방은 시작 물품 그대로다. 앞 칸을 먼저 넣고 던지는 구현이면 칸 0 이 낚싯대고 칸 2 에 씨앗 하나가 있다.
            Assert.AreEqual(CatnipSeedsItemId, Bag.GetItemId(NewGameCatnipSeedsSlot), "깨진 가방의 앞 칸이 들어왔다");
            Assert.AreEqual(EmptySlotCount, Bag.GetCount(CatnipSeedsSlot), "깨진 가방의 씨앗 칸이 들어왔다");
            Assert.AreEqual(string.Empty, Bag.GetItemId(FirstEmptySlot), "깨진 가방의 수확물이 들어왔다");
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "깨진 가방의 선택이 들어왔다");
            AssertStarterKit();

            // 가방 섹션만 기본 상태가 된다. 밭과 시계는 저장된 대로다.
            Assert.AreEqual(1, Farm.PlotCount, "밭이 저장된 대로가 아니다");
            Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, soil, out _), "저장된 밭 기록이 없다");
            AssertClock(SeededDay, SeededMinute);

            // 심은 파일은 아직 그대로다. 덮어쓰기 전에 원본이 보존된다.
            string original = File.ReadAllText(SavePath());
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            string aside = AsidePath(CorruptSuffix);
            Assert.IsTrue(File.Exists(aside), "원본이 남아 있지 않다: " + aside);
            Assert.AreEqual(original, File.ReadAllText(aside));
        }

        [UnityTest]
        public IEnumerator Relaunch_DuplicatePlotCell_KeepsFirstRecordAndRestoresBag()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);

            // 같은 흙 칸의 기록이 둘이다. 먼저 적힌 것을 남기고 둘째만 뺀다 (M11 R2: 던지면 밭의 단계까지 잃는다).
            string farm = PlayModeTestHelpers.FarmJson(
                NothingHarvested,
                PlayModeTestHelpers.PlotJson(FarmRegionId, SoilCellX, SoilCellY, string.Empty, NoGrowthDays, DryFlag),
                PlayModeTestHelpers.PlotJson(FarmRegionId, SoilCellX, SoilCellY, CatnipCropId, OneGrowthDay, WateredFlag));
            // M11 S6: 고른 칸은 물뿌리개의 칸 대신 Catnip 씨앗의 칸이다. 복원되는 것은 칸 번호라 든 것과 무관하다.
            string bag = PlayModeTestHelpers.StarterInventoryJson(CatnipSeedsSlot);

            // 밭의 주인이 그 기록만 빼고 경고 한 줄을 남긴다. 오류는 없다 (나면 테스트 러너가 실패로 만든다).
            LogAssert.Expect(LogType.Warning, new Regex("\\[Farm\\] RestoreAdjusted"));
            yield return SeedFarm(true, farm, bag);

            Assert.AreEqual(1, Farm.PlotCount, "같은 칸의 둘째 기록만 빠져야 한다");
            Assert.IsFalse(PlotAt(FarmRegionId, soil).HasCrop, "둘째 기록이 첫 기록을 덮었다");
            Assert.AreEqual(TilledTileName, FarmTileNameAt(FarmSoilLayerName, soil), "남은 첫 기록이 칠해지지 않았다");

            // 가방은 저장된 대로다.
            Assert.AreEqual(CatnipSeedsSlot, Bag.SelectedIndex, "가방의 선택이 복원되지 않았다");
            AssertSlot(CatnipSeedsSlot, CatnipSeedsItemId, StarterSeedCount);
        }

        [UnityTest]
        public IEnumerator Advance_BelowInterval_DoesNotSave()
        {
            yield return LoadGameFrozen();

            Assert.IsFalse(Saver.Advance(AutoSavePeriod() * HalfOfPeriod), "주기의 절반에서 저장했다");

            Assert.IsFalse(File.Exists(SavePath()), "주기가 차기 전에 세이브 파일이 생겼다");
        }

        [UnityTest]
        public IEnumerator Advance_NonPositiveOrNaN_DoesNotAccumulate()
        {
            yield return LoadGameFrozen();
            float period = AutoSavePeriod();

            for (int i = 0; i < IgnoredAdvanceRepeats; i++)
            {
                Assert.IsFalse(Saver.Advance(0f), "0 초에서 저장했다");
                Assert.IsFalse(Saver.Advance(NegativeSeconds), "음수에서 저장했다");
                Assert.IsFalse(Saver.Advance(float.NaN), "NaN 에서 저장했다");
            }

            Assert.IsFalse(File.Exists(SavePath()), "무시해야 하는 값만 넘겼는데 세이브 파일이 생겼다");

            // 음수가 쌓였다면 주기를 한 번 넘겨도 저장되지 않는다.
            Assert.IsTrue(Saver.Advance(period), "주기를 넘겼는데 저장하지 않았다");
            Assert.IsTrue(File.Exists(SavePath()), "주기를 넘겼는데 세이브 파일이 없다");
        }

        [UnityTest]
        public IEnumerator Advance_ReachesInterval_PersistsFarmWorkAcrossRelaunch()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            yield return SeedFarm(true, EmptyFarmJson(), null);
            float half = AutoSavePeriod() * HalfOfPeriod;

            // M11 S6: 호미 대신 빈손으로 간다. 지키는 것은 밭일이 주기 저장에 실리는 때다.
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 빈손이다");
            Assert.IsTrue(UseCell(soil), "가는 동작이 받아들여지지 않았다");

            // 밭일 직후에는 따로 저장하지 않는다. 주기가 찰 때까지 디스크의 밭은 심어 둔 빈 밭이다.
            Assert.IsFalse(Saver.Advance(half), "주기의 절반에서 저장했다");
            Assert.AreEqual(EmptyFarmJson(), ReadSavedSection(FarmSectionId), "주기가 차기 전에 밭이 디스크에 쓰였다");

            // 프레임을 넘기지 않고 나머지 절반을 넘긴다.
            Assert.IsTrue(Saver.Advance(half), "주기가 찼는데 저장하지 않았다");
            StringAssert.Contains(SoilCellSavedText, ReadSavedSection(FarmSectionId));

            // 저장한 뒤에는 0 에서 다시 센다.
            Assert.IsFalse(Saver.Advance(half), "저장한 직후의 절반에서 또 저장했다");

            // 다른 저장 없이 껐다 켠다.
            yield return Relaunch(SceneNames.Game);

            FarmPlot plot = PlotAt(FarmRegionId, soil);
            Assert.IsFalse(plot.HasCrop, "갈기만 한 칸에 작물이 있다");
            Assert.AreEqual(TilledTileName, FarmTileNameAt(FarmSoilLayerName, soil), "흙 그림");
        }

        [UnityTest]
        public IEnumerator RegionTransition_AfterTilling_SavesFarmSection()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            var portalCell = new Vector2Int(PortalCellX, PortalCellY);
            yield return SeedFarm(false, EmptyFarmJson(), null);
            Time.timeScale = FastTimeScale;

            // M11 S6: 호미 대신 빈손으로 간다. 지키는 것은 지역 전환이 밭 섹션을 저장한다는 것이다.
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 빈손이다");
            Assert.IsTrue(UseCell(soil), "가는 동작이 받아들여지지 않았다");
            Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, soil, out _), "전제: 닿는 흙이 그 자리에서 갈렸다");
            Assert.AreEqual(EmptyFarmJson(), ReadSavedSection(FarmSectionId), "전제: 밭일만으로는 디스크에 쓰지 않는다");

            Region farmRegion = World.CurrentRegion;
            Assert.IsTrue(farmRegion.TryGetPortalAt(portalCell, out _), "전제: Farm 의 (0, 5) 에 포털이 있다");
            yield return WalkToCell(portalCell);
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "Village 로 넘어가지 않았다");

            // 화면이 가려진 동안의 저장에 밭이 함께 실린다.
            StringAssert.Contains(SoilCellSavedText, ReadSavedSection(FarmSectionId));
        }

        [UnityTest]
        public IEnumerator Title_NewGameAfterFarming_StartsWithStarterKitAndOnlyLeftoverCrops()
        {
            FreezeTime();

            // 밭과 가방이 든 저장을 심고 SaveSystem 이 그것을 읽게 한다. 골든의 가방은 괭이와 물뿌리개가 있던 때의 버전(2)이다.
            PlayModeTestHelpers.WriteSaveWithToolBag(
                SaveDirectory,
                Now,
                ClockSectionId,
                PlayModeTestHelpers.ClockJson(SeededDay, SeededMinute),
                WorldSectionId,
                PlayModeTestHelpers.WorldJson(FarmRegionId, BesideSoilCellX, BesideSoilCellY),
                FarmSectionId,
                GoldenFarmText,
                InventorySectionId,
                GoldenInventoryText);
            RestartSaveSystem();

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            GameObject titleCanvas = GameObject.Find(TitleCanvasName);
            Assert.IsNotNull(titleCanvas, "타이틀 씬에 캔버스가 없다: " + TitleCanvasName);
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(TitleCanvasName, NewGameConfirmName);

            PlayModeTestHelpers.Click(titleCanvas.transform, NewGameButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "새 게임 확인 패널이 뜸");
            PlayModeTestHelpers.Click(confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.PickFurAndWaitForGame();
            yield return BindGame();

            // 새 게임은 저장된 밭과 가방을 이어받지 않는다. 밭에는 새 게임의 남은 작물뿐이다 (M10f S2).
            var newGame = PlayModeTestHelpers.FindLoadedAsset<NewGameSettings>();
            Assert.AreEqual(newGame.CropCellCount, Farm.PlotCount, "새 게임의 밭에 남은 작물 말고 다른 기록이 있다");
            for (int i = 0; i < newGame.CropCellCount; i++)
            {
                Assert.IsTrue(
                    Farm.IsMature(PlotAt(newGame.CropRegion.Id, newGame.GetCropCell(i))), "남은 작물이 다 자라지 않았다: " + newGame.GetCropCell(i));
            }

            Assert.AreEqual(0, Farm.HarvestedToday, "새 게임인데 앞 판의 수확 수가 남았다");
            AssertStarterKit();
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "새 게임인데 고른 칸이 있다");

            // 심어 둔 밭에는 Farm 과 Village 의 기록이 있었다. 어느 쪽에도 그것이 칠해지지 않는다.
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id, "전제: 새 게임은 Farm 에서 시작한다");
            Assert.IsNull(
                FarmTileNameAt(FarmSoilLayerName, new Vector2Int(SoilCellX, SoilCellY)), "새 게임인데 이전 저장의 밭이 칠해졌다");
            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId));
            Assert.IsNull(
                FarmTileNameAt(FarmSoilLayerName, new Vector2Int(VillageSoilCellX, VillageSoilCellY)),
                "새 게임인데 이전 저장의 밭이 마을에 칠해졌다");
        }

        [UnityTest]
        public IEnumerator Update_FrozenRealTime_SavesWithoutExplicitCall()
        {
            yield return LoadGameFrozen();
            float period = AutoSavePeriod();
            string backupPath = SavePath() + BackupSuffix;

            // 타이머가 0 으로 돌아가고 첫 파일이 쓰인다.
            Assert.IsTrue(Saver.Advance(period), "주기를 넘겼는데 저장하지 않았다");
            Assert.IsFalse(File.Exists(backupPath), "전제: 첫 저장에는 백업이 없다");

            // 내용이 달라져야 다음 저장이 건너뛰어지지 않는다.
            Cycle.SetTime(ChangedDay, ChangedMinute);

            // 프레임을 넘기지 않았으므로 쌓인 시간은 정확히 주기에서 1초 모자란다.
            Assert.IsFalse(Saver.Advance(period - LeftForUpdateSeconds), "주기가 차기 전에 저장했다");

            // 남은 1초는 Update 가 실제 시간으로 채운다. [정지] 라서 게임 시간으로 재는 구현은 여기서 제한 시간에 걸린다.
            // 둘째 파일이 쓰이면 첫 파일이 백업으로 밀린다.
            yield return PlayModeTestHelpers.WaitUntil(
                () => File.Exists(backupPath), "Update 가 실제 시간으로 주기를 채워 둘째 저장을 함");

            StringAssert.Contains(ChangedDayText, ReadSavedSection(ClockSectionId));
        }

        // Farm 의 흙 (5, 10) 에 닿는 칸 (4, 9) 에 고양이를 두고 저장을 심어 불러온다.
        private IEnumerator SeedFarm(bool isFrozen, string farmJson, string inventoryJson)
        {
            return LoadGameWithFarm(
                isFrozen, FarmRegionId, new Vector2Int(BesideSoilCellX, BesideSoilCellY), farmJson, inventoryJson);
        }

        private static string EmptyFarmJson()
        {
            return PlayModeTestHelpers.FarmJson(NothingHarvested);
        }

        // 주기 저장의 간격 (초). 에셋에서 읽는다.
        private static float AutoSavePeriod()
        {
            return PlayModeTestHelpers.FindLoadedAsset<GameSettings>().AutoSaveSeconds;
        }

        private string SavePath()
        {
            return PlayModeTestHelpers.SaveFilePath(SaveDirectory);
        }

        // 디스크의 세이브에서 섹션의 JSON 을 꺼낸다. 메모리의 SaveSystem 이 아니라 파일을 읽는다.
        private string ReadSavedSection(string sectionId)
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, sectionId);
        }

        private string AsidePath(string suffix)
        {
            return SavePath() + suffix + Now.ToString(CultureInfo.InvariantCulture);
        }

        private void AssertSlot(int index, string itemId, int count)
        {
            string slotText = "칸 " + index.ToString(CultureInfo.InvariantCulture);
            Assert.AreEqual(itemId, Bag.GetItemId(index), slotText + " 의 아이템");
            Assert.AreEqual(count, Bag.GetCount(index), slotText + " 의 수량");
        }

        // 새 게임의 가방 (M11 S7): 씨앗 둘(여섯 개씩), 빈 칸 아홉, 끝 칸에 낚싯대, 고른 칸 없음. 괭이와 물뿌리개는 없다.
        private void AssertStarterKit()
        {
            Assert.AreEqual(PlayModeTestHelpers.BagSlotCount, Bag.SlotCount, "가방의 칸 수");
            Assert.AreEqual(0, Bag.CountOf(HoeItemId) + Bag.CountOf(WateringCanItemId), "새 게임의 가방에 없앤 도구가 있다");
            AssertSlot(NewGameCatnipSeedsSlot, CatnipSeedsItemId, StarterSeedCount);
            AssertSlot(NewGameCarrotSeedsSlot, CarrotSeedsItemId, StarterSeedCount);
            for (int i = NewGameFirstEmptySlot; i < PlayModeTestHelpers.RodSlot; i++)
            {
                AssertSlot(i, string.Empty, EmptySlotCount);
            }

            AssertSlot(PlayModeTestHelpers.RodSlot, PlayModeTestHelpers.RodItemId, ToolCount);
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "새 게임의 가방은 고른 칸이 없다");
        }
    }
}
