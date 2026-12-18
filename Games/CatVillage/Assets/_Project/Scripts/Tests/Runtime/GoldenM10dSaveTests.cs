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
    /// 지금 기기에 있는 저장 (M10d, main) 을 통째로 M11 로 올린다 (M11 R2). 전부 [정지] 다.
    /// 골든은 M10d 의 빌드 (789bd5a) 가 실제로 쓴 save.json 의 글자다. 한 파일에 "clock" 버전 1, "farm" 버전 1, "ranch" 버전 1, "inventory" 버전 2 가
    /// 함께 있는 것은 이 파일뿐이다 (섹션마다의 옛 버전 시험은 나머지를 지금 버전으로 심는다).
    /// 지키는 것: 날짜와 분, 밭 0 단계와 기록, 축사 0 단계와 세 마리의 기록, 가방은 괭이와 물뿌리개의 두 칸만 비고, 재화와 나머지 섹션은 글자까지 그대로고,
    /// 오류도 "고쳐 읽었다"는 경고도 없다. 다시 쓴 파일 (네 섹션의 버전이 오른다) 을 다시 읽어 써도 같다.
    /// </summary>
    public sealed class GoldenM10dSaveTests : SceneTestBase
    {
        // M10d 의 빌드 (main, 789bd5a) 가 쓴 파일 그대로다. 한 번 통과한 뒤에는 고치지 않는다.
        // 가방: 0 괭이, 1 물뿌리개, 2 CatnipSeeds 5 (고른 칸), 3 CarrotSeeds 12, 4 Carrot 40, 5 빈 칸, 6 Egg 3, 7 CarrotCake 1, 8 Chair 2, 9 Carp 4, 10 빈 칸, 11 낚싯대.
        // 밭: Farm 의 처음 흙 넷과 Village 하나. 축사: 세 마리 (닭 둘의 기록, 소는 빈 기록). 일꾼: 목장 일을 Nabi 가 맡았고 받는 상자에 Egg 2.
        private const string GoldenM10dFileText = "{\"_formatVersion\":1,\"_savedAtUnix\":1797100000,\"_sections\":[{\"_id\":\"clock\",\"_version\":1,\"_json\":\"{\\\"_day\\\":12,\\\"_minuteOfDay\\\":735}\"},{\"_id\":\"world\",\"_version\":1,\"_json\":\"{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":4,\\\"_cellY\\\":9}\"},{\"_id\":\"farm\",\"_version\":1,\"_json\":\"{\\\"_plots\\\":[{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":5,\\\"_cellY\\\":10,\\\"_cropId\\\":\\\"Catnip\\\",\\\"_growthDays\\\":1,\\\"_watered\\\":1},{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":6,\\\"_cellY\\\":10,\\\"_cropId\\\":\\\"Carrot\\\",\\\"_growthDays\\\":3,\\\"_watered\\\":0},{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":7,\\\"_cellY\\\":11,\\\"_cropId\\\":\\\"\\\",\\\"_growthDays\\\":0,\\\"_watered\\\":1},{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":10,\\\"_cellY\\\":12,\\\"_cropId\\\":\\\"Carrot\\\",\\\"_growthDays\\\":0,\\\"_watered\\\":1},{\\\"_regionId\\\":\\\"Village\\\",\\\"_cellX\\\":16,\\\"_cellY\\\":4,\\\"_cropId\\\":\\\"Catnip\\\",\\\"_growthDays\\\":0,\\\"_watered\\\":1}],\\\"_harvestedToday\\\":2}\"},{\"_id\":\"inventory\",\"_version\":2,\"_json\":\"{\\\"_slots\\\":[{\\\"_itemId\\\":\\\"Hoe\\\",\\\"_count\\\":1},{\\\"_itemId\\\":\\\"WateringCan\\\",\\\"_count\\\":1},{\\\"_itemId\\\":\\\"CatnipSeeds\\\",\\\"_count\\\":5},{\\\"_itemId\\\":\\\"CarrotSeeds\\\",\\\"_count\\\":12},{\\\"_itemId\\\":\\\"Carrot\\\",\\\"_count\\\":40},{\\\"_itemId\\\":\\\"\\\",\\\"_count\\\":0},{\\\"_itemId\\\":\\\"Egg\\\",\\\"_count\\\":3},{\\\"_itemId\\\":\\\"CarrotCake\\\",\\\"_count\\\":1},{\\\"_itemId\\\":\\\"Chair\\\",\\\"_count\\\":2},{\\\"_itemId\\\":\\\"Carp\\\",\\\"_count\\\":4},{\\\"_itemId\\\":\\\"\\\",\\\"_count\\\":0},{\\\"_itemId\\\":\\\"FishingRod\\\",\\\"_count\\\":1}],\\\"_selectedIndex\\\":2}\"},{\"_id\":\"economy\",\"_version\":1,\"_json\":\"{\\\"_coins\\\":2345,\\\"_bin\\\":[{\\\"_itemId\\\":\\\"Catnip\\\",\\\"_count\\\":3},{\\\"_itemId\\\":\\\"CarrotSeeds\\\",\\\"_count\\\":2}]}\"},{\"_id\":\"almanac\",\"_version\":1,\"_json\":\"{\\\"_items\\\":[\\\"Catnip\\\",\\\"Carp\\\",\\\"Egg\\\",\\\"CarrotCake\\\",\\\"Chair\\\",\\\"Carrot\\\"],\\\"_gifts\\\":[{\\\"_residentId\\\":\\\"Mochi\\\",\\\"_itemId\\\":\\\"Pumpkin\\\"}]}\"},{\"_id\":\"quest\",\"_version\":1,\"_json\":\"{\\\"_itemIds\\\":[\\\"Catnip\\\",\\\"Carrot\\\",\\\"Minnow\\\",\\\"Clover\\\"],\\\"_counts\\\":[10,10,5,5],\\\"_coins\\\":500,\\\"_completedDay\\\":5}\"},{\"_id\":\"ranch\",\"_version\":1,\"_json\":\"{\\\"_animals\\\":[{\\\"_tendedDay\\\":11,\\\"_readyDay\\\":12,\\\"_collectedDay\\\":10},{\\\"_tendedDay\\\":12,\\\"_readyDay\\\":0,\\\"_collectedDay\\\":11},{\\\"_tendedDay\\\":0,\\\"_readyDay\\\":0,\\\"_collectedDay\\\":0}]}\"},{\"_id\":\"residents\",\"_version\":1,\"_json\":\"{\\\"_residents\\\":[{\\\"_id\\\":\\\"Mochi\\\",\\\"_points\\\":200,\\\"_lastTalkDay\\\":0,\\\"_lastGiftDay\\\":0},{\\\"_id\\\":\\\"Nabi\\\",\\\"_points\\\":200,\\\"_lastTalkDay\\\":0,\\\"_lastGiftDay\\\":0},{\\\"_id\\\":\\\"Kkami\\\",\\\"_points\\\":200,\\\"_lastTalkDay\\\":0,\\\"_lastGiftDay\\\":0}]}\"},{\"_id\":\"work\",\"_version\":1,\"_json\":\"{\\\"_jobs\\\":[{\\\"_jobId\\\":\\\"Water\\\",\\\"_residentId\\\":\\\"\\\",\\\"_workedDay\\\":0,\\\"_unpaidDay\\\":0},{\\\"_jobId\\\":\\\"Ranch\\\",\\\"_residentId\\\":\\\"Nabi\\\",\\\"_workedDay\\\":12,\\\"_unpaidDay\\\":0},{\\\"_jobId\\\":\\\"Gather\\\",\\\"_residentId\\\":\\\"\\\",\\\"_workedDay\\\":0,\\\"_unpaidDay\\\":0}],\\\"_crate\\\":[{\\\"_itemId\\\":\\\"Egg\\\",\\\"_count\\\":2}]}\"},{\"_id\":\"festival\",\"_version\":1,\"_json\":\"{\\\"_tickets\\\":7,\\\"_entryDay\\\":0,\\\"_entryScore\\\":0}\"},{\"_id\":\"decor\",\"_version\":1,\"_json\":\"{\\\"_homeLevel\\\":1,\\\"_pieces\\\":[{\\\"_itemId\\\":\\\"Chair\\\",\\\"_cellX\\\":3,\\\"_cellY\\\":3}]}\"},{\"_id\":\"cooking\",\"_version\":1,\"_json\":\"{\\\"_fedDay\\\":11}\"},{\"_id\":\"pets\",\"_version\":1,\"_json\":\"{\\\"_companionId\\\":\\\"Sparrow\\\",\\\"_pets\\\":[{\\\"_petId\\\":\\\"Sparrow\\\",\\\"_tameCount\\\":3,\\\"_friendDay\\\":5,\\\"_bond\\\":6,\\\"_lastFedDay\\\":11}]}\"},{\"_id\":\"forage\",\"_version\":1,\"_json\":\"{\\\"_spots\\\":[]}\"},{\"_id\":\"fishing\",\"_version\":1,\"_json\":\"{\\\"_day\\\":0,\\\"_count\\\":0}\"},{\"_id\":\"fur\",\"_version\":1,\"_json\":\"{\\\"_furId\\\":\\\"CheeseTabby\\\"}\"}]}";

        // 위 파일의 저장 시각. 이 값을 지금으로 삼아 읽으면 저장한 그 순간에 다시 켠 것이 된다 (자리를 비운 틈이 없다).
        private const long GoldenSavedAtUnix = 1797100000L;

        // 다시 쓰면 버전이 오르는 네 섹션의 글자.
        // "farm" 버전 2: 기록은 그대로고 끝에 단계 0 이 붙는다.
        private const string GoldenFarmAsVersionTwoText = "{\"_plots\":[{\"_regionId\":\"Farm\",\"_cellX\":5,\"_cellY\":10,\"_cropId\":\"Catnip\",\"_growthDays\":1,\"_watered\":1},{\"_regionId\":\"Farm\",\"_cellX\":6,\"_cellY\":10,\"_cropId\":\"Carrot\",\"_growthDays\":3,\"_watered\":0},{\"_regionId\":\"Farm\",\"_cellX\":7,\"_cellY\":11,\"_cropId\":\"\",\"_growthDays\":0,\"_watered\":1},{\"_regionId\":\"Farm\",\"_cellX\":10,\"_cellY\":12,\"_cropId\":\"Carrot\",\"_growthDays\":0,\"_watered\":1},{\"_regionId\":\"Village\",\"_cellX\":16,\"_cellY\":4,\"_cropId\":\"Catnip\",\"_growthDays\":0,\"_watered\":1}],\"_harvestedToday\":2,\"_level\":0}";

        // "ranch" 버전 2: 세 마리의 기록은 그대로고, 뒤의 다섯은 빈 기록이고, 단계는 0 이다.
        private const string GoldenRanchAsVersionTwoText = "{\"_animals\":[{\"_tendedDay\":11,\"_readyDay\":12,\"_collectedDay\":10},{\"_tendedDay\":12,\"_readyDay\":0,\"_collectedDay\":11},{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0}],\"_level\":0}";

        // "inventory" 버전 3: 괭이와 물뿌리개의 두 칸만 비었다. 고른 칸은 씨앗의 칸이라 그대로다.
        private const string GoldenBagAsVersionThreeText = "{\"_slots\":[{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"CatnipSeeds\",\"_count\":5},{\"_itemId\":\"CarrotSeeds\",\"_count\":12},{\"_itemId\":\"Carrot\",\"_count\":40},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"Egg\",\"_count\":3},{\"_itemId\":\"CarrotCake\",\"_count\":1},{\"_itemId\":\"Chair\",\"_count\":2},{\"_itemId\":\"Carp\",\"_count\":4},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"FishingRod\",\"_count\":1}],\"_selectedIndex\":2}";

        private const string ClockSectionId = "clock";
        private const string FarmSectionId = "farm";
        private const string RanchSectionId = "ranch";
        private const string InventorySectionId = "inventory";
        private const string SectionIdPattern = "\"_id\":\"([a-z]+)\",\"_version\"";

        // 골든의 파일에 네 섹션이 적힌 버전과, 다시 쓴 파일에 적히는 버전.
        private const string GoldenClockVersionText = "\"_id\":\"clock\",\"_version\":1";
        private const string GoldenFarmVersionText = "\"_id\":\"farm\",\"_version\":1";
        private const string GoldenRanchVersionText = "\"_id\":\"ranch\",\"_version\":1";
        private const string GoldenInventoryVersionText = "\"_id\":\"inventory\",\"_version\":2";
        private const string RewrittenClockVersionText = "\"_id\":\"clock\",\"_version\":2";
        private const string RewrittenFarmVersionText = "\"_id\":\"farm\",\"_version\":2";
        private const string RewrittenRanchVersionText = "\"_id\":\"ranch\",\"_version\":2";
        private const string RewrittenInventoryVersionText = "\"_id\":\"inventory\",\"_version\":3";

        // 도감은 M11b S18 에 버전 2 가 됐다: 끝에 받을 자격의 목록이 붙는다. 이 골든은 그때 다 찬 분류가 없어 빈 목록이다.
        private const string GoldenAlmanacVersionText = "\"_id\":\"almanac\",\"_version\":1";
        private const string RewrittenAlmanacVersionText = "\"_id\":\"almanac\",\"_version\":2";

        // 옛 저장을 올려 읽는 것은 고쳐 읽는 것이 아니다. 이 글자가 든 경고가 하나라도 나면 안 된다.
        private const string RestoreAdjustedLogText = "RestoreAdjusted";
        private const string LevelAdjustedLogText = "LevelAdjusted";
        private const string AnchorIgnoredLogText = "AwayAnchorIgnored";

        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";
        private const string NoItemId = "";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";

        // 골든에 든 값.
        private const int GoldenSectionCount = 17;

        // 골든에 없던 섹션 (M11b): 짓지 않은 공방 (0 단계, 빈 칸) 의 글자. 다시 쓴 파일에 열여덟째로 붙는다.
        private const string NewAtelierText = "{\"_level\":0,\"_slots\":[]}";
        private const int NoAtelierLevel = 0;
        private const int GoldenDay = 12;
        private const int GoldenMinute = 735;
        private const int GoldenCoins = 2345;
        private const int GoldenShippedCount = 5;
        private const int GoldenPlotCount = 5;
        private const int GoldenHarvestedToday = 2;
        private const int GoldenCarrotGrowthDays = 3;
        private const int GoldenAnimalCount = 3;
        private const int GoldenSelectedIndex = 2;
        private const int GoldenHoeSlot = 0;
        private const int GoldenWateringCanSlot = 1;
        private const int BaseLevel = 0;

        private readonly Vector2Int _goldenCatnipCell = new Vector2Int(5, 10);
        private readonly Vector2Int _goldenCarrotCell = new Vector2Int(6, 10);
        private readonly Vector2Int _goldenVillageCell = new Vector2Int(16, 4);

        [UnityTest]
        public IEnumerator Relaunch_GoldenM10dFile_KeepsEverythingAndRewritesOnlyTheFourRaisedSections()
        {
            // 준비: 골든은 정말로 네 섹션이 옛 버전인 파일이다.
            StringAssert.Contains(GoldenClockVersionText, GoldenM10dFileText);
            StringAssert.Contains(GoldenFarmVersionText, GoldenM10dFileText);
            StringAssert.Contains(GoldenRanchVersionText, GoldenM10dFileText);
            StringAssert.Contains(GoldenInventoryVersionText, GoldenM10dFileText);
            StringAssert.Contains(GoldenAlmanacVersionText, GoldenM10dFileText);

            Now = GoldenSavedAtUnix;
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenM10dFileText);
            Dictionary<string, string> golden = ReadEverySection();
            Assert.AreEqual(GoldenSectionCount, golden.Count, "준비: 골든의 섹션 수");

            var warnings = new List<string>();
            yield return RelaunchCollectingWarnings(warnings);
            AssertGoldenProgress();

            // 오류가 없고 (나면 테스트 러너가 실패로 만든다), 어느 주인도 "고쳐 읽었다"고 하지 않는다.
            LogAssert.NoUnexpectedReceived();
            AssertNothingAdjusted(warnings, "골든을 읽을 때");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            // 다시 쓴 파일: 다섯 섹션의 버전이 오르고 (도감은 S18), 그 다섯은 정해진 글자고, 나머지는 글자까지 그대로다 ("work" 만 공방의 일이 붙는다).
            string rewrittenFile = File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory));
            StringAssert.Contains(RewrittenClockVersionText, rewrittenFile);
            StringAssert.Contains(RewrittenFarmVersionText, rewrittenFile);
            StringAssert.Contains(RewrittenRanchVersionText, rewrittenFile);
            StringAssert.Contains(RewrittenInventoryVersionText, rewrittenFile);
            StringAssert.Contains(RewrittenAlmanacVersionText, rewrittenFile);
            Dictionary<string, string> rewritten = ReadEverySection();
            foreach (KeyValuePair<string, string> section in golden)
            {
                Assert.AreEqual(ExpectedRewrite(section.Key, section.Value), rewritten[section.Key], "다시 쓴 섹션: " + section.Key);
            }

            // 골든에 없던 공방의 섹션이 빈 공방으로 붙는다 (M11b). 그 밖에 늘어난 섹션은 없다.
            Assert.IsFalse(golden.ContainsKey(PlayModeTestHelpers.AtelierSectionId), "준비: 골든에는 공방의 섹션이 없다");
            Assert.AreEqual(GoldenSectionCount + 1, Regex.Matches(rewrittenFile, SectionIdPattern).Count, "다시 쓴 파일의 섹션 수");
            Assert.AreEqual(
                NewAtelierText, PlayModeTestHelpers.ReadSection(SaveDirectory, PlayModeTestHelpers.AtelierSectionId), "새 섹션의 글자");

            // 그 파일을 다시 읽고 다시 써도 같다 (왕복). 다시 쓴 파일을 읽을 때에도 고쳐 읽은 것이 없다.
            warnings.Clear();
            yield return RelaunchCollectingWarnings(warnings);
            AssertGoldenProgress();
            LogAssert.NoUnexpectedReceived();
            AssertNothingAdjusted(warnings, "다시 쓴 파일을 읽을 때");
            Assert.IsTrue(Saver.SaveNow(), "두 번째 저장을 하지 못했다");
            Dictionary<string, string> reread = ReadEverySection();
            foreach (KeyValuePair<string, string> section in rewritten)
            {
                Assert.AreEqual(section.Value, reread[section.Key], "다시 읽어 쓴 섹션: " + section.Key);
            }
        }

        // Game 을 다시 켜는 동안의 경고를 warnings 에 모은다.
        private IEnumerator RelaunchCollectingWarnings(List<string> warnings)
        {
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
        }

        // 어느 주인도 "고쳐 읽었다" (섹션을 고쳐 읽음, 단계를 고쳐 읽음, 자리를 비운 기준 시각을 버림) 고 하지 않았다.
        private static void AssertNothingAdjusted(List<string> warnings, string when)
        {
            foreach (string warning in warnings)
            {
                StringAssert.DoesNotContain(RestoreAdjustedLogText, warning, when);
                StringAssert.DoesNotContain(LevelAdjustedLogText, warning, when);
                StringAssert.DoesNotContain(AnchorIgnoredLogText, warning, when);
            }
        }

        // 골든의 섹션을 M11 이 다시 쓴 글자. 버전이 오른 넷만 달라진다.
        private string ExpectedRewrite(string sectionId, string goldenJson)
        {
            switch (sectionId)
            {
                case ClockSectionId:
                    // 틈의 기준 시각이 붙는다. 기다리는 날이 없으므로 저장한 그 시각이다.
                    return PlayModeTestHelpers.ClockJson(GoldenDay, GoldenMinute, Now);
                case FarmSectionId:
                    return GoldenFarmAsVersionTwoText;
                case RanchSectionId:
                    return GoldenRanchAsVersionTwoText;
                case InventorySectionId:
                    return GoldenBagAsVersionThreeText;
                case PlayModeTestHelpers.AlmanacSectionId:
                    // 받을 자격의 목록이 붙는다 (M11b S18). 얻은 것과 선물의 기록은 그대로고, 그때 다 찬 분류가 없어 목록은 비어 있다.
                    return PlayModeTestHelpers.AlmanacJsonWithEarned(goldenJson);
                case PlayModeTestHelpers.WorkSectionId:
                    // 일의 목록에 공방이 붙었다 (M11b S12). 버전은 그대로다.
                    return PlayModeTestHelpers.WorkJsonWithAtelierJob(goldenJson);
                default:
                    return goldenJson;
            }
        }

        // 골든의 진행: 날짜, 넓히지 않은 밭과 축사, 두 칸만 빈 가방, 재화.
        private void AssertGoldenProgress()
        {
            AssertClock(GoldenDay, GoldenMinute);

            // 공방을 모르던 빌드의 저장이다. 공방은 아직 없다 (M11b).
            Assert.AreEqual(NoAtelierLevel, Atelier.Level, "공방의 단계");
            Assert.AreEqual(0, Atelier.FilledCount, "공방의 찬 칸의 수");

            Assert.AreEqual(BaseLevel, Farm.Level, "밭의 단계");
            Assert.AreEqual(GoldenPlotCount, Farm.PlotCount, "밭의 기록의 수");
            Assert.AreEqual(GoldenHarvestedToday, Farm.HarvestedToday, "오늘의 수확 수");
            FarmPlot catnip = PlotAt(PlayModeTestHelpers.FarmRegionId, _goldenCatnipCell);
            Assert.AreEqual(CatnipCropId, catnip.CropId, "밭의 첫 기록");
            Assert.IsTrue(catnip.IsWatered, "밭의 첫 기록의 물 표시");
            FarmPlot carrot = PlotAt(PlayModeTestHelpers.FarmRegionId, _goldenCarrotCell);
            Assert.AreEqual(CarrotCropId, carrot.CropId, "밭의 둘째 기록");
            Assert.AreEqual(GoldenCarrotGrowthDays, carrot.GrowthDays, "밭의 둘째 기록의 성장일");
            Assert.IsTrue(Farm.TryGetPlot(PlayModeTestHelpers.VillageRegionId, _goldenVillageCell, out FarmPlot _), "마을 밭의 기록");

            Assert.AreEqual(BaseLevel, Ranch.Level, "축사의 단계");
            Assert.AreEqual(GoldenAnimalCount, Ranch.AnimalCount, "동물의 수");
            Assert.AreEqual(GoldenRanchAsVersionTwoText, Ranch.CaptureState(), "세 마리의 기록");

            Assert.AreEqual(GoldenBagAsVersionThreeText, Bag.CaptureState(), "가방");
            Assert.AreEqual(0, Bag.CountOf(HoeItemId) + Bag.CountOf(WateringCanItemId), "없앤 도구가 가방에 남았다");
            Assert.AreEqual(NoItemId, Bag.GetItemId(GoldenHoeSlot), "괭이가 있던 칸");
            Assert.AreEqual(NoItemId, Bag.GetItemId(GoldenWateringCanSlot), "물뿌리개가 있던 칸");
            Assert.AreEqual(GoldenSelectedIndex, Bag.SelectedIndex, "도구가 아닌 칸을 골랐으면 그 번호 그대로다");
            Assert.IsTrue(Bag.SelectedItem != null && Bag.SelectedItem.Id == CatnipSeedsItemId, "든 것");
            Assert.IsTrue(Hotbar.IsSelected(GoldenSelectedIndex), "핫바의 선택 표시");
            Assert.IsFalse(Hotbar.HasIcon(GoldenHoeSlot), "비워진 칸에 아이콘이 남았다");
            Assert.IsFalse(Hotbar.HasIcon(GoldenWateringCanSlot), "비워진 칸에 아이콘이 남았다");

            Assert.AreEqual(GoldenCoins, Economy.Coins, "재화");
            Assert.AreEqual(GoldenShippedCount, Economy.ShippedCount, "출하 상자");
        }

        // 디스크의 세이브에서 골든에 있는 모든 섹션의 JSON 을 꺼낸다 (id 는 골든의 글자에서 읽는다).
        private Dictionary<string, string> ReadEverySection()
        {
            var sections = new Dictionary<string, string>();
            foreach (Match match in Regex.Matches(GoldenM10dFileText, SectionIdPattern))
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
