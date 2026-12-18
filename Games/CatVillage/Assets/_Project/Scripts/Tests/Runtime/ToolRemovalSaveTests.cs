using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 괭이와 물뿌리개를 없앤 뒤 (M11 S7, §9 171) 옛 저장이 그대로 이어지는지를 Game 씬에서 확인한다. 전부 [정지] 다.
    /// 골든은 그 두 아이템이 있던 마지막 빌드 (M11 S6) 가 실제로 쓴 save.json 의 글자다: "inventory" 가 버전 2 이고 도구를 옮겨 둔 가방이다.
    /// 지키는 것: 가방은 그 두 칸만 비고 (칸을 당기지 않는다. 고른 칸이 그 도구의 칸이었으면 고른 것이 없는 상태가 된다, M11 R2), 다른 섹션은 한 글자도 바뀌지 않고,
    /// 다시 쓴 파일 ("inventory" 버전 3) 을 다시 읽어도 같다. 다른 섹션에 옛 id 가 남아 있어도 깨지지 않는다.
    /// </summary>
    public sealed class ToolRemovalSaveTests : SceneTestBase
    {
        // M11 S6 의 빌드 (c8a4f39) 가 쓴 파일 그대로다. 한 번 통과한 뒤에는 고치지 않는다.
        // 가방: 0 Carrot 40, 1 물뿌리개, 2 CatnipSeeds 5, 3 괭이 (고른 칸), 4 Egg 3, 5 빈 칸, 6 CarrotCake 1, 7 Chair 2, 8 Carp 4, 9 빈 칸, 10 CarrotSeeds 12, 11 낚싯대.
        private const string GoldenS6FileText = "{\"_formatVersion\":1,\"_savedAtUnix\":1797000000,\"_sections\":[{\"_id\":\"clock\",\"_version\":2,\"_json\":\"{\\\"_day\\\":9,\\\"_minuteOfDay\\\":600,\\\"_awayAnchorUnix\\\":1797000000}\"},{\"_id\":\"world\",\"_version\":1,\"_json\":\"{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":4,\\\"_cellY\\\":9}\"},{\"_id\":\"farm\",\"_version\":2,\"_json\":\"{\\\"_plots\\\":[{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":5,\\\"_cellY\\\":10,\\\"_cropId\\\":\\\"Catnip\\\",\\\"_growthDays\\\":1,\\\"_watered\\\":1},{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":6,\\\"_cellY\\\":10,\\\"_cropId\\\":\\\"Carrot\\\",\\\"_growthDays\\\":3,\\\"_watered\\\":0},{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":11,\\\"_cellY\\\":10,\\\"_cropId\\\":\\\"\\\",\\\"_growthDays\\\":0,\\\"_watered\\\":0},{\\\"_regionId\\\":\\\"Village\\\",\\\"_cellX\\\":16,\\\"_cellY\\\":4,\\\"_cropId\\\":\\\"Catnip\\\",\\\"_growthDays\\\":0,\\\"_watered\\\":1}],\\\"_harvestedToday\\\":2,\\\"_level\\\":1}\"},{\"_id\":\"inventory\",\"_version\":2,\"_json\":\"{\\\"_slots\\\":[{\\\"_itemId\\\":\\\"Carrot\\\",\\\"_count\\\":40},{\\\"_itemId\\\":\\\"WateringCan\\\",\\\"_count\\\":1},{\\\"_itemId\\\":\\\"CatnipSeeds\\\",\\\"_count\\\":5},{\\\"_itemId\\\":\\\"Hoe\\\",\\\"_count\\\":1},{\\\"_itemId\\\":\\\"Egg\\\",\\\"_count\\\":3},{\\\"_itemId\\\":\\\"\\\",\\\"_count\\\":0},{\\\"_itemId\\\":\\\"CarrotCake\\\",\\\"_count\\\":1},{\\\"_itemId\\\":\\\"Chair\\\",\\\"_count\\\":2},{\\\"_itemId\\\":\\\"Carp\\\",\\\"_count\\\":4},{\\\"_itemId\\\":\\\"\\\",\\\"_count\\\":0},{\\\"_itemId\\\":\\\"CarrotSeeds\\\",\\\"_count\\\":12},{\\\"_itemId\\\":\\\"FishingRod\\\",\\\"_count\\\":1}],\\\"_selectedIndex\\\":3}\"},{\"_id\":\"economy\",\"_version\":1,\"_json\":\"{\\\"_coins\\\":1234,\\\"_bin\\\":[{\\\"_itemId\\\":\\\"Catnip\\\",\\\"_count\\\":3},{\\\"_itemId\\\":\\\"CarrotSeeds\\\",\\\"_count\\\":2}]}\"},{\"_id\":\"almanac\",\"_version\":1,\"_json\":\"{\\\"_items\\\":[\\\"Catnip\\\",\\\"Carp\\\",\\\"Egg\\\",\\\"CarrotCake\\\",\\\"Chair\\\",\\\"Carrot\\\"],\\\"_gifts\\\":[{\\\"_residentId\\\":\\\"Mochi\\\",\\\"_itemId\\\":\\\"Pumpkin\\\"}]}\"},{\"_id\":\"quest\",\"_version\":1,\"_json\":\"{\\\"_itemIds\\\":[\\\"Catnip\\\",\\\"Carrot\\\",\\\"Minnow\\\",\\\"Clover\\\"],\\\"_counts\\\":[10,10,5,5],\\\"_coins\\\":500,\\\"_completedDay\\\":5}\"},{\"_id\":\"ranch\",\"_version\":2,\"_json\":\"{\\\"_animals\\\":[{\\\"_tendedDay\\\":8,\\\"_readyDay\\\":9,\\\"_collectedDay\\\":7},{\\\"_tendedDay\\\":9,\\\"_readyDay\\\":0,\\\"_collectedDay\\\":8},{\\\"_tendedDay\\\":0,\\\"_readyDay\\\":0,\\\"_collectedDay\\\":0},{\\\"_tendedDay\\\":8,\\\"_readyDay\\\":9,\\\"_collectedDay\\\":0},{\\\"_tendedDay\\\":0,\\\"_readyDay\\\":0,\\\"_collectedDay\\\":0},{\\\"_tendedDay\\\":0,\\\"_readyDay\\\":0,\\\"_collectedDay\\\":0},{\\\"_tendedDay\\\":0,\\\"_readyDay\\\":0,\\\"_collectedDay\\\":0},{\\\"_tendedDay\\\":0,\\\"_readyDay\\\":0,\\\"_collectedDay\\\":0}],\\\"_level\\\":1}\"},{\"_id\":\"residents\",\"_version\":1,\"_json\":\"{\\\"_residents\\\":[{\\\"_id\\\":\\\"Mochi\\\",\\\"_points\\\":200,\\\"_lastTalkDay\\\":0,\\\"_lastGiftDay\\\":0},{\\\"_id\\\":\\\"Nabi\\\",\\\"_points\\\":200,\\\"_lastTalkDay\\\":0,\\\"_lastGiftDay\\\":0},{\\\"_id\\\":\\\"Kkami\\\",\\\"_points\\\":200,\\\"_lastTalkDay\\\":0,\\\"_lastGiftDay\\\":0}]}\"},{\"_id\":\"fishing\",\"_version\":1,\"_json\":\"{\\\"_day\\\":0,\\\"_count\\\":0}\"},{\"_id\":\"forage\",\"_version\":1,\"_json\":\"{\\\"_spots\\\":[]}\"},{\"_id\":\"work\",\"_version\":1,\"_json\":\"{\\\"_jobs\\\":[{\\\"_jobId\\\":\\\"Water\\\",\\\"_residentId\\\":\\\"\\\",\\\"_workedDay\\\":0,\\\"_unpaidDay\\\":0},{\\\"_jobId\\\":\\\"Ranch\\\",\\\"_residentId\\\":\\\"\\\",\\\"_workedDay\\\":0,\\\"_unpaidDay\\\":0},{\\\"_jobId\\\":\\\"Gather\\\",\\\"_residentId\\\":\\\"\\\",\\\"_workedDay\\\":0,\\\"_unpaidDay\\\":0}],\\\"_crate\\\":[]}\"},{\"_id\":\"festival\",\"_version\":1,\"_json\":\"{\\\"_tickets\\\":0,\\\"_entryDay\\\":0,\\\"_entryScore\\\":0}\"},{\"_id\":\"decor\",\"_version\":1,\"_json\":\"{\\\"_homeLevel\\\":0,\\\"_pieces\\\":[]}\"},{\"_id\":\"cooking\",\"_version\":1,\"_json\":\"{\\\"_fedDay\\\":0}\"},{\"_id\":\"pets\",\"_version\":1,\"_json\":\"{\\\"_companionId\\\":\\\"\\\",\\\"_pets\\\":[]}\"},{\"_id\":\"fur\",\"_version\":1,\"_json\":\"{\\\"_furId\\\":\\\"CheeseTabby\\\"}\"}]}";

        // 위 파일의 저장 시각. 이 값을 지금으로 삼아 읽으면 저장한 그 순간에 다시 켠 것이 된다 (자리를 비운 틈이 없다).
        private const long GoldenSavedAtUnix = 1797000000L;

        // 골든의 가방을 읽어 다시 쓴 글자 ("inventory" 버전 3): 괭이와 물뿌리개의 두 칸만 비었고, 고른 칸이 괭이의 칸이었으므로 고른 것이 없다 (M11 R2).
        private const string GoldenBagAsVersionThreeText = "{\"_slots\":[{\"_itemId\":\"Carrot\",\"_count\":40},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"CatnipSeeds\",\"_count\":5},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"Egg\",\"_count\":3},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"CarrotCake\",\"_count\":1},{\"_itemId\":\"Chair\",\"_count\":2},{\"_itemId\":\"Carp\",\"_count\":4},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"CarrotSeeds\",\"_count\":12},{\"_itemId\":\"FishingRod\",\"_count\":1}],\"_selectedIndex\":-1}";

        private const string InventorySectionId = "inventory";
        private const string ClockSectionId = "clock";
        private const string WorldSectionId = "world";
        private const string EconomySectionId = "economy";
        private const string InventoryVersionThreeText = "\"_id\":\"inventory\",\"_version\":3";
        private const string SectionIdPattern = "\"_id\":\"([a-z]+)\",\"_version\"";
        private const string RestoreAdjustedLogText = "[Inventory] RestoreAdjusted";

        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";
        private const string NoItemId = "";
        private const string CarrotItemId = "Carrot";
        private const string CatnipItemId = "Catnip";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string CarpItemId = "Carp";
        private const string MochiResidentId = "Mochi";
        private const string PumpkinItemId = "Pumpkin";

        // 골든에 든 값.
        private const int GoldenSectionCount = 17;
        private const int GoldenDay = 9;
        private const int GoldenMinute = 600;
        private const int GoldenWateringCanSlot = 1;
        private const int GoldenHoeSlot = 3;
        private const int GoldenCoins = 1234;
        private const int GoldenShippedCount = 5;
        private const int GoldenFarmLevel = 1;
        private const int GoldenPlotCount = 4;
        private const int GoldenHarvestedToday = 2;
        private const int GoldenRanchLevel = 1;
        private const int GoldenAnimalCount = 5;

        // 다른 섹션에 옛 id 를 심는 시험의 값.
        private const int SeededCoins = 70;
        private const int SeededCatnipInBin = 3;
        private const int OneTool = 1;
        private const int SeededCarpInCrate = 2;
        private const int BaseHomeLevel = 0;
        private const int HomeCellX = 3;
        private const int HomeCellY = 3;

        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);
        private readonly Vector2Int _goldenCropCell = new Vector2Int(5, 10);
        private readonly Vector2Int _goldenExpansionCell = new Vector2Int(11, 10);

        [UnityTest]
        public IEnumerator Relaunch_GoldenS6File_ClearsOnlyTwoToolSlotsAndRewritesEverySectionTheSame()
        {
            Now = GoldenSavedAtUnix;
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenS6FileText);
            Dictionary<string, string> golden = ReadEverySection(GoldenS6FileText);
            Assert.AreEqual(GoldenSectionCount, golden.Count, "준비: 골든의 섹션 수");

            var warnings = new List<string>();
            Application.LogCallback collect = (condition, stackTrace, type) =>
            {
                if (type == LogType.Warning)
                {
                    warnings.Add(condition);
                }
            };
            Application.logMessageReceived += collect;
            try
            {
                yield return Relaunch(SceneNames.Game);
            }
            finally
            {
                Application.logMessageReceived -= collect;
            }

            AssertGoldenProgress();

            // 옮김은 고쳐 읽은 것이 아니다. 오류도, "가방을 고쳤다"는 경고도 없다.
            LogAssert.NoUnexpectedReceived();
            foreach (string warning in warnings)
            {
                StringAssert.DoesNotContain(RestoreAdjustedLogText, warning);
            }

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            // 다시 쓴 파일: 가방만 버전 3 으로 바뀌어 두 칸이 비고, 일의 목록에 빈 공방의 일이 붙고 (M11b S12), 도감에 빈 자격의 줄이 붙고 (M11b S18),
            // 나머지 섹션은 글자까지 그대로다.
            StringAssert.Contains(InventoryVersionThreeText, File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory)));
            Dictionary<string, string> rewritten = ReadEverySection(GoldenS6FileText);
            foreach (KeyValuePair<string, string> section in golden)
            {
                string expected = section.Value;
                if (section.Key == InventorySectionId)
                {
                    expected = GoldenBagAsVersionThreeText;
                }
                else if (section.Key == PlayModeTestHelpers.WorkSectionId)
                {
                    expected = PlayModeTestHelpers.WorkJsonWithAtelierJob(section.Value);
                }
                else if (section.Key == PlayModeTestHelpers.AlmanacSectionId)
                {
                    // 도감은 버전 2 로 다시 쓰이며 자격의 줄이 붙는다 (M11b S18). 이 파일에는 다 채운 분류가 없어 비어 있다.
                    expected = PlayModeTestHelpers.AlmanacJsonWithEarned(section.Value);
                }

                Assert.AreEqual(expected, rewritten[section.Key], "다시 쓴 섹션: " + section.Key);
            }

            // 그 파일을 다시 읽고 다시 써도 같다 (왕복).
            yield return Relaunch(SceneNames.Game);
            AssertGoldenProgress();
            LogAssert.NoUnexpectedReceived();
            Assert.IsTrue(Saver.SaveNow(), "두 번째 저장을 하지 못했다");
            Dictionary<string, string> reread = ReadEverySection(GoldenS6FileText);
            foreach (KeyValuePair<string, string> section in rewritten)
            {
                Assert.AreEqual(section.Value, reread[section.Key], "다시 읽어 쓴 섹션: " + section.Key);
            }
        }

        [UnityTest]
        public IEnumerator Relaunch_RetiredIdsInOtherSections_AreSkippedAndTheRestIsKept()
        {
            // 실제 저장에는 생기지 않는 모양이지만 (도구는 출하도, 도감의 칸도, 일꾼의 상자도 아니었다) 옛 id 가 어디에 남아 있어도 깨지지 않아야 한다.
            // 출하 상자, 도감의 물건과 선물, 일꾼의 받는 상자, 집의 가구에 괭이와 물뿌리개를 심는다. 그 항목만 건너뛰고 옆의 기록은 그대로다.
            FreezeTime();
            PlayModeTestHelpers.WriteSaveWithToolBag(
                SaveDirectory,
                Now,
                ClockSectionId,
                PlayModeTestHelpers.ClockJson(SeededDay, SeededMinute),
                WorldSectionId,
                PlayModeTestHelpers.WorldJson(PlayModeTestHelpers.VillageRegionId, _villageStart.x, _villageStart.y),
                InventorySectionId,
                PlayModeTestHelpers.InventoryJson(
                    Inventory.NoSelection,
                    PlayModeTestHelpers.SlotJson(HoeItemId, OneTool),
                    PlayModeTestHelpers.SlotJson(WateringCanItemId, OneTool),
                    PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, SeededCatnipInBin)),
                EconomySectionId,
                PlayModeTestHelpers.EconomyJson(
                    SeededCoins,
                    PlayModeTestHelpers.SlotJson(HoeItemId, OneTool),
                    PlayModeTestHelpers.SlotJson(CatnipItemId, SeededCatnipInBin)),
                PlayModeTestHelpers.AlmanacSectionId,
                PlayModeTestHelpers.AlmanacJson(
                    new[] { HoeItemId, CarrotItemId, WateringCanItemId },
                    PlayModeTestHelpers.AlmanacGiftJson(MochiResidentId, HoeItemId),
                    PlayModeTestHelpers.AlmanacGiftJson(MochiResidentId, PumpkinItemId)),
                PlayModeTestHelpers.WorkSectionId,
                PlayModeTestHelpers.WorkJson(
                    null,
                    PlayModeTestHelpers.SlotJson(WateringCanItemId, OneTool),
                    PlayModeTestHelpers.SlotJson(CarpItemId, SeededCarpInCrate)),
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(BaseHomeLevel, PlayModeTestHelpers.PieceJson(HoeItemId, HomeCellX, HomeCellY)));

            // 모르는 id 를 건너뛴 주인들은 경고를 남길 수 있다 (오류가 아니다. 일꾼의 상자와 집의 가구가 그렇다).
            // 오류나 예외가 나면 테스트 러너가 실패로 만든다. 가방은 옮김이라 "고쳐 읽었다"는 경고가 없어야 한다.
            var warnings = new List<string>();
            Application.LogCallback collect = (condition, stackTrace, type) =>
            {
                if (type == LogType.Warning)
                {
                    warnings.Add(condition);
                }
            };
            Application.logMessageReceived += collect;
            try
            {
                yield return Relaunch(SceneNames.Game);
            }
            finally
            {
                Application.logMessageReceived -= collect;
            }

            foreach (string warning in warnings)
            {
                StringAssert.DoesNotContain(RestoreAdjustedLogText, warning);
            }

            Assert.AreEqual(0, Bag.CountOf(HoeItemId) + Bag.CountOf(WateringCanItemId), "없앤 도구가 가방에 남았다");
            Assert.AreEqual(SeededCatnipInBin, Bag.CountOf(CatnipSeedsItemId), "가방의 다른 칸");
            Assert.AreEqual(SeededCoins, Economy.Coins, "재화");
            Assert.AreEqual(SeededCatnipInBin, Economy.ShippedCount, "출하 상자에는 캣닢만 남는다");
            Assert.IsTrue(Almanac.IsItemKnown(CarrotItemId), "도감의 다른 기록이 사라졌다");
            Assert.IsFalse(Almanac.IsItemKnown(HoeItemId), "도감이 없앤 도구를 안다");
            Assert.IsTrue(Almanac.IsGiftKnown(MochiResidentId, PumpkinItemId), "도감의 선물 기록이 사라졌다");
            Assert.IsFalse(Almanac.IsGiftKnown(MochiResidentId, HoeItemId), "도감이 없앤 도구의 선물을 안다");

            // 다시 쓰면 옛 id 는 어느 섹션에도 남지 않는다.
            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");
            string fileText = File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory));
            StringAssert.DoesNotContain(HoeItemId, fileText);
            StringAssert.DoesNotContain(WateringCanItemId, fileText);
            StringAssert.Contains(CarpItemId, fileText);
        }

        // 골든의 진행: 가방은 두 칸만 비고, 밭·도감·재화·출하 상자·축사·시계는 그대로다.
        private void AssertGoldenProgress()
        {
            AssertClock(GoldenDay, GoldenMinute);

            Assert.AreEqual(GoldenBagAsVersionThreeText, Bag.CaptureState(), "가방");
            Assert.AreEqual(0, Bag.CountOf(HoeItemId) + Bag.CountOf(WateringCanItemId), "없앤 도구가 가방에 남았다");
            Assert.AreEqual(NoItemId, Bag.GetItemId(GoldenWateringCanSlot), "물뿌리개가 있던 칸");
            Assert.AreEqual(NoItemId, Bag.GetItemId(GoldenHoeSlot), "괭이가 있던 칸");
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "고른 칸이 비워진 도구의 칸이면 고른 것이 없다");
            Assert.IsTrue(Bag.SelectedItem == null, "고른 것이 없는데 든 것이 있다");
            Assert.IsFalse(Hotbar.IsSelected(GoldenHoeSlot), "비워진 칸에 선택 표시가 남았다");
            Assert.IsFalse(Hotbar.HasIcon(GoldenWateringCanSlot), "비워진 칸에 아이콘이 남았다");
            Assert.IsFalse(Hotbar.HasIcon(GoldenHoeSlot), "비워진 칸에 아이콘이 남았다");
            Assert.AreEqual(CarrotItemId, Hotbar.GetItemId(0), "핫바의 첫 칸");
            Assert.AreEqual(PlayModeTestHelpers.RodItemId, Hotbar.GetItemId(PlayModeTestHelpers.RodSlot), "핫바의 끝 칸");

            Assert.AreEqual(GoldenFarmLevel, Farm.Level, "밭의 단계");
            Assert.AreEqual(GoldenPlotCount, Farm.PlotCount, "밭의 기록의 수");
            Assert.AreEqual(GoldenHarvestedToday, Farm.HarvestedToday, "오늘의 수확 수");
            Assert.AreEqual(CatnipItemId, PlotAt(PlayModeTestHelpers.FarmRegionId, _goldenCropCell).CropId, "밭의 첫 기록");
            Assert.IsTrue(Farm.TryGetPlot(PlayModeTestHelpers.FarmRegionId, _goldenExpansionCell, out FarmPlot _), "넓힌 칸의 기록");

            Assert.IsTrue(Almanac.IsItemKnown(CarrotItemId), "도감의 물건");
            Assert.IsTrue(Almanac.IsItemKnown(CarpItemId), "도감의 물건");
            Assert.IsTrue(Almanac.IsGiftKnown(MochiResidentId, PumpkinItemId), "도감의 선물");

            Assert.AreEqual(GoldenCoins, Economy.Coins, "재화");
            Assert.AreEqual(GoldenShippedCount, Economy.ShippedCount, "출하 상자");
            Assert.AreEqual(GoldenRanchLevel, Ranch.Level, "축사의 단계");
            Assert.AreEqual(GoldenAnimalCount, Ranch.AnimalCount, "동물의 수");
        }

        // 디스크의 세이브에서 골든에 있는 모든 섹션의 JSON 을 꺼낸다 (id 는 골든의 글자에서 읽는다).
        private Dictionary<string, string> ReadEverySection(string goldenFileText)
        {
            var sections = new Dictionary<string, string>();
            foreach (Match match in Regex.Matches(goldenFileText, SectionIdPattern))
            {
                string id = match.Groups[1].Value;
                string json = PlayModeTestHelpers.ReadSection(SaveDirectory, id);
                Assert.IsNotNull(json, "섹션이 파일에 없다: " + id);
                sections.Add(id, json);
            }

            return sections;
        }
    }
}
