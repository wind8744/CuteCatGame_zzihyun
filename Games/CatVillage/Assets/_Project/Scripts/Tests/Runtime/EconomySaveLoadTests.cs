using System.Collections;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 재화와 출하 상자의 저장과 복원을 Game 씬에서 검증한다. 전부 [정지] 다.
    /// 초기 상태는 저장을 심어 만들고, 모든 파일은 이 테스트의 임시 폴더에만 쓴다 (실제 저장 폴더는 건드리지 않는다).
    /// </summary>
    public sealed class EconomySaveLoadTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string HomeRegionId = "Home";
        private const string EconomySectionId = "economy";
        private const string ClockSectionId = "clock";
        private const string WorldSectionId = "world";
        private const string FarmSectionId = "farm";
        private const string InventorySectionId = "inventory";
        private const string CorruptSuffix = ".corrupt-";

        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const string PumpkinItemId = "Pumpkin";
        private const string UnknownItemId = "Ghost";

        private const string TitleCanvasName = "UI_TitleScreen";
        private const string NewGameButtonName = "NewGameButton";
        private const string NewGameConfirmName = "UI_NewGameConfirm";

        // 섹션 "farm" 과 "inventory" 버전 1 의 골든 문자열 (FarmSaveLoadTests 의 상수와 글자까지 같다). 앞으로 고치지 않는다.
        private const string GoldenFarmText = "{\"_plots\":[{\"_regionId\":\"Farm\",\"_cellX\":3,\"_cellY\":7,\"_cropId\":\"Catnip\",\"_growthDays\":1,\"_watered\":1},{\"_regionId\":\"Farm\",\"_cellX\":4,\"_cellY\":7,\"_cropId\":\"Pumpkin\",\"_growthDays\":4,\"_watered\":0},{\"_regionId\":\"Village\",\"_cellX\":9,\"_cellY\":3,\"_cropId\":\"\",\"_growthDays\":0,\"_watered\":0}],\"_harvestedToday\":2}";
        // 위 골든을 지금 지도로 다시 쓴 글자. 지도를 넓히며 (M10b S4g) 흙이 옮겨 가 옛 흙 칸의 기록은 새 흙 칸으로 옮겨진다:
        // Farm (3, 7)·(4, 7) → (5, 10)·(6, 10), Village (9, 3) → (16, 4). 끝에는 밭의 단계 0 이 붙는다 (farm 버전 2, M11). 나머지 글자는 그대로다.
        private const string GoldenFarmTextOnCurrentMap = "{\"_plots\":[{\"_regionId\":\"Farm\",\"_cellX\":5,\"_cellY\":10,\"_cropId\":\"Catnip\",\"_growthDays\":1,\"_watered\":1},{\"_regionId\":\"Farm\",\"_cellX\":6,\"_cellY\":10,\"_cropId\":\"Pumpkin\",\"_growthDays\":4,\"_watered\":0},{\"_regionId\":\"Village\",\"_cellX\":16,\"_cellY\":4,\"_cropId\":\"\",\"_growthDays\":0,\"_watered\":0}],\"_harvestedToday\":2,\"_level\":0}";
        private const string GoldenInventoryText = "{\"_slots\":[{\"_itemId\":\"Hoe\",\"_count\":1},{\"_itemId\":\"WateringCan\",\"_count\":1},{\"_itemId\":\"CatnipSeeds\",\"_count\":5},{\"_itemId\":\"CarrotSeeds\",\"_count\":6},{\"_itemId\":\"PumpkinSeeds\",\"_count\":6},{\"_itemId\":\"Catnip\",\"_count\":2},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0}],\"_selectedIndex\":1}";

        // 골든의 여덟 칸을 열두 칸 가방으로 읽어 다시 쓴 모양: 골든의 칸 뒤에 빈 칸 넷이 붙는다.
        // M11 S7: 괭이와 물뿌리개의 두 칸은 비워 읽는다 (그 두 칸만. 나머지 칸의 자리와 수는 그대로다. 골든이 고른 칸 1 은 물뿌리개였으므로 고른 것은 풀린다, M11 R2).
        private const string GoldenInventoryAsTwelveSlotsText = "{\"_slots\":[{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"CatnipSeeds\",\"_count\":5},{\"_itemId\":\"CarrotSeeds\",\"_count\":6},{\"_itemId\":\"PumpkinSeeds\",\"_count\":6},{\"_itemId\":\"Catnip\",\"_count\":2},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0}],\"_selectedIndex\":-1}";

        // 골든 farm 섹션에 든 기록의 수.
        private const int GoldenPlotCount = 3;

        // 섹션 "economy" 버전 1 의 골든 문자열. 한 번 통과한 뒤에는 고치지 않는다. 깨지면 섹션 버전을 올린다.
        private const string GoldenEconomyText = "{\"_coins\":125,\"_bin\":[{\"_itemId\":\"Catnip\",\"_count\":3},{\"_itemId\":\"Pumpkin\",\"_count\":1}]}";

        // 새 게임의 economy 섹션 (재화 0, 빈 상자).
        private const string GoldenNewGameEconomyText = "{\"_coins\":0,\"_bin\":[]}";

        // 골든 economy 섹션에 든 값.
        private const int GoldenCoins = 125;
        private const int GoldenCatnipCount = 3;
        private const int GoldenPumpkinCount = 1;
        private const int GoldenShippedCount = 4;

        // 새 게임의 재화와 빈 상자, 그리고 그때 재화 표시에 보이는 글자.
        private const int NoCoins = 0;
        private const int EmptyBinCount = 0;
        private const string NoCoinsText = "0";

        // 새 게임의 가방에 든 씨앗의 수, 빈 밭의 수확 수, 갈린 빈 흙의 기록에 쓰는 값.
        private const int StarterSeedCount = 6;
        private const int NothingHarvested = 0;
        private const int NoGrowthDays = 0;
        private const int DryFlag = 0;

        // 값. 카탈로그 에셋의 값과 같다.
        private const int CatnipSeedsBuyPrice = 10;
        private const int CatnipSellPrice = 25;

        // 사고 출하한 뒤 저장하는 테스트: 심는 재화와, 가방에 넣어 두는 수확물의 수.
        private const int SeededCoins = 50;
        private const int CarriedCatnipCount = 3;

        // 깨진 상자: 앞 항목은 정상이고 둘째 항목의 수만 잘못됐다. 재화와 앞 항목은 새 게임과 달라야 앞 값을 먼저 넣고 던지는 구현이 드러난다.
        private const int BrokenSaveCoins = 77;
        private const int BrokenSaveCatnipCount = 3;
        private const int InvalidEntryCount = 0;

        // 고쳐 읽히는 값들: 상한을 넘긴 재화, 모르는 아이템의 항목, 그 뒤의 정상 항목.
        private const int CoinsAboveMax = 5000000;
        private const int UnknownItemCount = 2;
        private const int KeptCarrotCount = 1;

        // 새 게임이 이어받지 않아야 하는 저장.
        private const int EarnedCoins = 500;
        private const int EarnedBinCatnipCount = 4;

        // 잠들기 전에 출하하는 수확물의 수와, 강제 취침 뒤의 시각 (2일째 06:00).
        private const int ShippedBeforeSleepCount = 2;
        private const int NextDay = 2;
        private const int WakeMinute = 360;

        // Village 의 시작 지점 (7, 2).
        private const int StartCellX = 7;
        private const int StartCellY = 2;

        // Farm 의 출하 상자 (24, 4) 옆의 풀밭 (24, 3).
        private const int BesideBinCellX = 24;
        private const int BesideBinCellY = 3;

        // Farm 의 흙 (5, 10) 과, 그 흙에 닿는 풀밭 (4, 9).
        private const int SoilCellX = 5;
        private const int SoilCellY = 10;
        private const int BesideSoilCellX = 4;
        private const int BesideSoilCellY = 9;

        // Home 의 침대 옆 (1, 4).
        private const int BedSideCellX = 1;
        private const int BedSideCellY = 4;

        [UnityTest]
        public IEnumerator SaveNow_ThenRelaunch_RestoresCoinsAndBin()
        {
            string bag = PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CatnipItemId, CarriedCatnipCount));
            yield return LoadGameWithEconomy(
                true,
                FarmRegionId,
                new Vector2Int(BesideBinCellX, BesideBinCellY),
                EmptyFarmJson(),
                bag,
                PlayModeTestHelpers.EconomyJson(SeededCoins));
            Assert.AreEqual(SeededCoins, Economy.Coins, "전제: 심은 재화가 복원됐다");
            Assert.AreEqual(CarriedCatnipCount, Bag.CountOf(CatnipItemId), "전제: 가방에 수확물이 있다");
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CatnipSeedsItemId), "전제: 씨앗은 시작 물품 그대로다");

            // 씨앗 하나를 사고, 가방의 수확물을 전부 상자에 넣는다. 둘 다 그 호출 안에서 끝난다.
            int coinsAfterBuying = SeededCoins - CatnipSeedsBuyPrice;
            RequestBuy(CatnipSeedsItemId);
            RequestShip();
            Assert.AreEqual(coinsAfterBuying, Economy.Coins, "전제: 씨앗 값만큼 재화가 줄었다");
            Assert.AreEqual(CarriedCatnipCount, Economy.ShippedCount, "전제: 수확물이 상자로 옮겨졌다");
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            Assert.AreEqual(
                PlayModeTestHelpers.EconomyJson(
                    coinsAfterBuying, PlayModeTestHelpers.SlotJson(CatnipItemId, CarriedCatnipCount)),
                ReadSection(EconomySectionId));

            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(coinsAfterBuying, Economy.Coins, "껐다 켠 뒤의 재화");
            Assert.AreEqual(CarriedCatnipCount, Economy.CountShipped(CatnipItemId), "껐다 켠 뒤 상자에 든 수확물");
            Assert.AreEqual(
                coinsAfterBuying.ToString(CultureInfo.InvariantCulture), CoinsDisplay.Text, "껐다 켠 뒤 재화 표시의 글자");
            Assert.AreEqual(StarterSeedCount + 1, Bag.CountOf(CatnipSeedsItemId), "껐다 켠 뒤 산 씨앗이 사라졌다");
            Assert.AreEqual(0, Bag.CountOf(CatnipItemId), "껐다 켠 뒤 출하한 수확물이 가방에 돌아왔다");
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenM3Sections_HasZeroCoinsAndEmptyBin()
        {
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

            // economy 섹션이 없는 파일이다 (경제가 생기기 전의 빌드가 쓴 것). 오류 로그 없이 재화 0 과 빈 상자로 시작해야 한다.
            // 기대해 둔 로그가 없으므로 Error 나 Exception 이 나면 테스트 러너가 실패로 만든다.
            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(NoCoins, Economy.Coins, "경제가 생기기 전의 저장인데 재화가 있다");
            Assert.AreEqual(EmptyBinCount, Economy.ShippedCount, "경제가 생기기 전의 저장인데 상자에 든 것이 있다");
            Assert.AreEqual(GoldenPlotCount, Farm.PlotCount, "밭이 저장된 대로가 아니다");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            // 새 섹션이 붙고, 밭은 칸만 지금 지도로 옮겨져 다시 쓰인다. 가방은 열두 칸으로 다시 쓰여 골든의 칸 뒤에 빈 칸 넷이 붙고, 괭이와 물뿌리개의 두 칸이 빈다.
            // 골든이 고른 칸 (1) 은 물뿌리개였다. 그 칸이 비워졌으므로 고른 것이 풀린다 (-1, M11 R2).
            Assert.AreEqual(GoldenNewGameEconomyText, ReadSection(EconomySectionId));
            Assert.AreEqual(GoldenFarmTextOnCurrentMap, ReadSection(FarmSectionId));
            Assert.AreEqual(GoldenInventoryAsTwelveSlotsText, ReadSection(InventorySectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_GoldenM4Economy_RestoresCoinsAndBin()
        {
            yield return SeedEconomy(EmptyFarmJson(), GoldenEconomyText);

            Assert.AreEqual(GoldenCoins, Economy.Coins, "재화");
            Assert.AreEqual(GoldenCatnipCount, Economy.CountShipped(CatnipItemId), "상자의 첫 항목");
            Assert.AreEqual(GoldenPumpkinCount, Economy.CountShipped(PumpkinItemId), "상자의 둘째 항목");
            Assert.AreEqual(GoldenShippedCount, Economy.ShippedCount, "상자에 든 것의 합");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            // 읽은 것을 그대로 다시 쓴다 (항목의 순서까지).
            Assert.AreEqual(GoldenEconomyText, ReadSection(EconomySectionId));
        }

        [UnityTest]
        public IEnumerator Relaunch_InvalidBinEntry_KeepsDefaultsAndPreservesFile()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            string farm = PlayModeTestHelpers.FarmJson(
                NothingHarvested,
                PlayModeTestHelpers.PlotJson(FarmRegionId, SoilCellX, SoilCellY, string.Empty, NoGrowthDays, DryFlag));

            // 재화와 첫 항목은 정상 값이고 둘째 항목의 수만 0 이다.
            string economy = PlayModeTestHelpers.EconomyJson(
                BrokenSaveCoins,
                PlayModeTestHelpers.SlotJson(CatnipItemId, BrokenSaveCatnipCount),
                PlayModeTestHelpers.SlotJson(CarrotItemId, InvalidEntryCount));

            // 경제의 주인이 읽다가 던지고 SaveSystem 이 기록한다. 로그는 씬을 불러오는 중에 난다.
            LogAssert.Expect(LogType.Exception, new Regex("InvalidDataException"));
            yield return SeedEconomy(farm, economy);

            // 재화 0, 빈 상자 그대로다. 앞 값을 먼저 넣고 던지는 구현이면 재화가 77 이고 상자에 3 개가 든다.
            Assert.AreEqual(NoCoins, Economy.Coins, "깨진 섹션의 재화가 들어왔다");
            Assert.AreEqual(EmptyBinCount, Economy.ShippedCount, "깨진 섹션의 앞 항목이 상자에 들어왔다");
            Assert.AreEqual(EmptyBinCount, Economy.CountShipped(CatnipItemId), "깨진 섹션의 앞 항목이 상자에 들어왔다");

            // 경제 섹션만 기본 상태가 된다. 밭과 시계는 저장된 대로다.
            Assert.AreEqual(1, Farm.PlotCount, "밭이 저장된 대로가 아니다");
            Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, soil, out _), "저장된 밭 기록이 없다");
            AssertClock(SeededDay, SeededMinute);

            // 심은 파일은 아직 그대로다. 덮어쓰기 전에 원본이 보존된다.
            string original = File.ReadAllText(SavePath());
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            string aside = SavePath() + CorruptSuffix + Now.ToString(CultureInfo.InvariantCulture);
            Assert.IsTrue(File.Exists(aside), "원본이 남아 있지 않다: " + aside);
            Assert.AreEqual(original, File.ReadAllText(aside));
        }

        [UnityTest]
        public IEnumerator Relaunch_UnknownItemAndCoinsAboveMax_AreNormalized()
        {
            Assert.Greater(CoinsAboveMax, PlayModeTestHelpers.MaxCoins, "전제: 심는 재화가 상한보다 크다");
            string economy = PlayModeTestHelpers.EconomyJson(
                CoinsAboveMax,
                PlayModeTestHelpers.SlotJson(UnknownItemId, UnknownItemCount),
                PlayModeTestHelpers.SlotJson(CarrotItemId, KeptCarrotCount));

            // 기대해 둔 로그가 없으므로 Error 나 Exception 이 나면 테스트 러너가 실패로 만든다.
            // 고친 값을 알리는 경고는 난다. 그래서 경고까지 잡는 LogAssert.NoUnexpectedReceived 는 부르지 않는다.
            yield return SeedEconomy(EmptyFarmJson(), economy);

            // 상한을 넘긴 재화는 상한으로 자르고, 모르는 아이템의 항목은 건너뛴다. 그 뒤의 항목은 그대로 읽는다.
            Assert.AreEqual(PlayModeTestHelpers.MaxCoins, Economy.Coins, "상한을 넘긴 재화");
            Assert.AreEqual(KeptCarrotCount, Economy.ShippedCount, "상자에 든 것의 합");
            Assert.AreEqual(KeptCarrotCount, Economy.CountShipped(CarrotItemId), "모르는 아이템 뒤의 항목");
        }

        [UnityTest]
        public IEnumerator Title_NewGameAfterEarning_StartsWithZeroCoinsAndEmptyBin()
        {
            FreezeTime();

            // 재화와 상자가 든 저장을 심고 SaveSystem 이 그것을 읽게 한다.
            WriteSeededSave(
                VillageRegionId,
                new Vector2Int(StartCellX, StartCellY),
                EmptyFarmJson(),
                null,
                PlayModeTestHelpers.EconomyJson(
                    EarnedCoins, PlayModeTestHelpers.SlotJson(CatnipItemId, EarnedBinCatnipCount)));
            RestartSaveSystem();

            yield return PlayModeTestHelpers.LoadScene(SceneNames.Title);
            GameObject titleCanvas = GameObject.Find(TitleCanvasName);
            Assert.IsNotNull(titleCanvas, "타이틀 씬에 캔버스가 없다: " + TitleCanvasName);
            ModalPanel confirm = PlayModeTestHelpers.FindPanel(TitleCanvasName, NewGameConfirmName);

            // 확인 패널은 저장이 있을 때만 뜬다. 심은 저장이 읽혔다는 전제이기도 하다.
            PlayModeTestHelpers.Click(titleCanvas.transform, NewGameButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => confirm.IsOpen, "새 게임 확인 패널이 뜸");
            PlayModeTestHelpers.Click(confirm, PrimaryButtonName);
            yield return PlayModeTestHelpers.PickFurAndWaitForGame();
            yield return BindGame();

            // 새 게임은 저장된 재화와 상자를 이어받지 않는다.
            Assert.AreEqual(NoCoins, Economy.Coins, "새 게임인데 재화가 있다");
            Assert.AreEqual(EmptyBinCount, Economy.ShippedCount, "새 게임인데 상자에 든 것이 있다");
            Assert.AreEqual(NoCoinsText, CoinsDisplay.Text, "새 게임의 재화 표시");
        }

        [UnityTest]
        public IEnumerator Sleep_AfterShipping_PersistsCoinsAcrossRelaunch()
        {
            string bag = PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(CatnipItemId, ShippedBeforeSleepCount));
            yield return LoadGameWithEconomy(
                true, HomeRegionId, new Vector2Int(BedSideCellX, BedSideCellY), EmptyFarmJson(), bag, null);
            Assert.AreEqual(NoCoins, Economy.Coins, "전제: economy 섹션이 없는 저장은 재화 0 이다");

            RequestShip();
            Assert.AreEqual(ShippedBeforeSleepCount, Economy.ShippedCount, "전제: 수확물이 상자로 옮겨졌다");
            Assert.AreEqual(NoCoins, Economy.Coins, "전제: 상자에 넣기만 해서는 팔리지 않는다");

            // 하루가 끝나면 상자가 팔리고, 그 재화가 취침 직후의 저장에 실린다. 다른 저장은 하지 않는다.
            yield return SleepToSummary();
            yield return DismissSummary();

            yield return Relaunch(SceneNames.Game);

            Assert.AreEqual(ShippedBeforeSleepCount * CatnipSellPrice, Economy.Coins, "껐다 켠 뒤 판 값이 사라졌다");
            Assert.AreEqual(EmptyBinCount, Economy.ShippedCount, "껐다 켠 뒤 판 것이 상자에 돌아왔다");
            AssertClock(NextDay, WakeMinute);
        }

        // Village 의 시작 지점에 고양이를 두고, 시작 물품의 가방과 받은 밭·경제로 저장을 심어 [정지] 로 불러온다.
        private IEnumerator SeedEconomy(string farmJson, string economyJson)
        {
            return LoadGameWithEconomy(
                true, VillageRegionId, new Vector2Int(StartCellX, StartCellY), farmJson, null, economyJson);
        }

        private static string EmptyFarmJson()
        {
            return PlayModeTestHelpers.FarmJson(NothingHarvested);
        }

        private string SavePath()
        {
            return PlayModeTestHelpers.SaveFilePath(SaveDirectory);
        }

        // 디스크의 세이브에서 섹션의 JSON 을 꺼낸다. 메모리의 SaveSystem 이 아니라 파일을 읽는다.
        private string ReadSection(string sectionId)
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, sectionId);
        }
    }
}
