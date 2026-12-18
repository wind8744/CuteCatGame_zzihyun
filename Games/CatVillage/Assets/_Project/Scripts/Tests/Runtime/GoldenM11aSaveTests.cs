using System.Collections;
using System.Collections.Generic;
using System.Globalization;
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
    /// 넓히기까지 한 저장 (M11a, main) 을 통째로 M11b 로 올린다 (M11b S10). 전부 [정지] 다.
    /// 골든은 M11a 의 빌드 (4d0307b. 게임 코드는 병합 c69213e 와 같다) 가 실제로 쓴 save.json 의 글자다: 밭과 축사가 2 단계이고, 받는 상자에 넷이 들었고,
    /// 애완동물 셋의 기록이 있고, 일 셋에 주민이 다 맡겨져 있다. 밭 2 단계는 그 빌드에서 값을 치르고 샀고 (덤 씨앗 10), 새로 열린 줄의 (9, 9) 를 갈고 심었다.
    /// 지키는 것: 열일곱 섹션은 버전도 글자도 그대로 다시 쓰이고, 오류도 "고쳐 읽었다"는 경고도 없다. 다시 쓴 파일을 다시 읽어 써도 같다.
    /// 다르게 쓰이는 것은 둘뿐이다: "work" 는 맡은 주민이 없는 공방의 일이 하나 늘고 (S12), "almanac" 은 버전이 2 가 되어 끝에 받을 자격의 목록이 붙는다 (S18.
    /// M11b 가 목장과 요리의 분류에 칸을 더해, 그때 다 채우고 받지 않은 기념 가구가 잠기지 않게 자격을 저장한다. 얻은 것과 선물의 기록은 한 글자도 바뀌지 않는다).
    /// 새 섹션 "atelier" 는 그 파일에 없다: 공방은 0 단계 (아직 없음) 로 시작하고, 첫 저장부터 빈 공방의 섹션이 열여덟째로 붙는다.
    /// </summary>
    public sealed class GoldenM11aSaveTests : SceneTestBase
    {
        // M11a 의 빌드가 쓴 파일 그대로다. 한 번 통과한 뒤에는 고치지 않는다.
        // 가방: 0 CatnipSeeds 14 (고른 칸), 1 CarrotSeeds 12, 2 Carrot 40, 3 Egg 6, 4 Milk 3, 5 CarrotCake 1, 6 Chair 2, 7 Carp 4, 8 빈 칸, 9 Pudding 1, 10 빈 칸, 11 낚싯대.
        // 밭 2 단계: 처음의 흙 셋, 1 단계의 칸 (12, 11), 마을의 하나, 2 단계의 칸 (9, 9). 축사 2 단계: 여덟 마리 (둘은 빈 기록).
        // 일꾼: 물 Mochi, 목장 Nabi, 채집 Kkami. 받는 상자: Egg 4, Milk 2, Carp 3, Clover 1. 애완동물: 참새 (함께 다님), 다람쥐, 길들이는 중인 수달.
        private const string GoldenM11aFileText = "{\"_formatVersion\":1,\"_savedAtUnix\":1797200000,\"_sections\":[{\"_id\":\"clock\",\"_version\":2,\"_json\":\"{\\\"_day\\\":23,\\\"_minuteOfDay\\\":735,\\\"_awayAnchorUnix\\\":1797200000}\"},{\"_id\":\"world\",\"_version\":1,\"_json\":\"{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":4,\\\"_cellY\\\":9}\"},{\"_id\":\"farm\",\"_version\":2,\"_json\":\"{\\\"_plots\\\":[{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":5,\\\"_cellY\\\":10,\\\"_cropId\\\":\\\"Catnip\\\",\\\"_growthDays\\\":1,\\\"_watered\\\":1},{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":6,\\\"_cellY\\\":10,\\\"_cropId\\\":\\\"Carrot\\\",\\\"_growthDays\\\":3,\\\"_watered\\\":0},{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":7,\\\"_cellY\\\":11,\\\"_cropId\\\":\\\"\\\",\\\"_growthDays\\\":0,\\\"_watered\\\":1},{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":12,\\\"_cellY\\\":11,\\\"_cropId\\\":\\\"Carrot\\\",\\\"_growthDays\\\":2,\\\"_watered\\\":1},{\\\"_regionId\\\":\\\"Village\\\",\\\"_cellX\\\":16,\\\"_cellY\\\":4,\\\"_cropId\\\":\\\"Catnip\\\",\\\"_growthDays\\\":0,\\\"_watered\\\":1},{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":9,\\\"_cellY\\\":9,\\\"_cropId\\\":\\\"Catnip\\\",\\\"_growthDays\\\":0,\\\"_watered\\\":1}],\\\"_harvestedToday\\\":3,\\\"_level\\\":2}\"},{\"_id\":\"inventory\",\"_version\":3,\"_json\":\"{\\\"_slots\\\":[{\\\"_itemId\\\":\\\"CatnipSeeds\\\",\\\"_count\\\":14},{\\\"_itemId\\\":\\\"CarrotSeeds\\\",\\\"_count\\\":12},{\\\"_itemId\\\":\\\"Carrot\\\",\\\"_count\\\":40},{\\\"_itemId\\\":\\\"Egg\\\",\\\"_count\\\":6},{\\\"_itemId\\\":\\\"Milk\\\",\\\"_count\\\":3},{\\\"_itemId\\\":\\\"CarrotCake\\\",\\\"_count\\\":1},{\\\"_itemId\\\":\\\"Chair\\\",\\\"_count\\\":2},{\\\"_itemId\\\":\\\"Carp\\\",\\\"_count\\\":4},{\\\"_itemId\\\":\\\"\\\",\\\"_count\\\":0},{\\\"_itemId\\\":\\\"Pudding\\\",\\\"_count\\\":1},{\\\"_itemId\\\":\\\"\\\",\\\"_count\\\":0},{\\\"_itemId\\\":\\\"FishingRod\\\",\\\"_count\\\":1}],\\\"_selectedIndex\\\":0}\"},{\"_id\":\"economy\",\"_version\":1,\"_json\":\"{\\\"_coins\\\":8345,\\\"_bin\\\":[{\\\"_itemId\\\":\\\"Catnip\\\",\\\"_count\\\":3},{\\\"_itemId\\\":\\\"Egg\\\",\\\"_count\\\":2}]}\"},{\"_id\":\"almanac\",\"_version\":1,\"_json\":\"{\\\"_items\\\":[\\\"Catnip\\\",\\\"Carp\\\",\\\"Egg\\\",\\\"CarrotCake\\\",\\\"Chair\\\",\\\"Carrot\\\",\\\"Milk\\\",\\\"Pudding\\\"],\\\"_gifts\\\":[{\\\"_residentId\\\":\\\"Mochi\\\",\\\"_itemId\\\":\\\"Pumpkin\\\"}]}\"},{\"_id\":\"quest\",\"_version\":1,\"_json\":\"{\\\"_itemIds\\\":[\\\"Catnip\\\",\\\"Carrot\\\",\\\"Minnow\\\",\\\"Clover\\\"],\\\"_counts\\\":[10,10,5,5],\\\"_coins\\\":500,\\\"_completedDay\\\":5}\"},{\"_id\":\"ranch\",\"_version\":2,\"_json\":\"{\\\"_animals\\\":[{\\\"_tendedDay\\\":22,\\\"_readyDay\\\":23,\\\"_collectedDay\\\":21},{\\\"_tendedDay\\\":23,\\\"_readyDay\\\":0,\\\"_collectedDay\\\":22},{\\\"_tendedDay\\\":22,\\\"_readyDay\\\":0,\\\"_collectedDay\\\":22},{\\\"_tendedDay\\\":23,\\\"_readyDay\\\":0,\\\"_collectedDay\\\":0},{\\\"_tendedDay\\\":0,\\\"_readyDay\\\":0,\\\"_collectedDay\\\":0},{\\\"_tendedDay\\\":22,\\\"_readyDay\\\":0,\\\"_collectedDay\\\":20},{\\\"_tendedDay\\\":0,\\\"_readyDay\\\":0,\\\"_collectedDay\\\":0},{\\\"_tendedDay\\\":21,\\\"_readyDay\\\":22,\\\"_collectedDay\\\":0}],\\\"_level\\\":2}\"},{\"_id\":\"residents\",\"_version\":1,\"_json\":\"{\\\"_residents\\\":[{\\\"_id\\\":\\\"Mochi\\\",\\\"_points\\\":240,\\\"_lastTalkDay\\\":23,\\\"_lastGiftDay\\\":22},{\\\"_id\\\":\\\"Nabi\\\",\\\"_points\\\":200,\\\"_lastTalkDay\\\":22,\\\"_lastGiftDay\\\":0},{\\\"_id\\\":\\\"Kkami\\\",\\\"_points\\\":210,\\\"_lastTalkDay\\\":0,\\\"_lastGiftDay\\\":23}]}\"},{\"_id\":\"work\",\"_version\":1,\"_json\":\"{\\\"_jobs\\\":[{\\\"_jobId\\\":\\\"Water\\\",\\\"_residentId\\\":\\\"Mochi\\\",\\\"_workedDay\\\":23,\\\"_unpaidDay\\\":0},{\\\"_jobId\\\":\\\"Ranch\\\",\\\"_residentId\\\":\\\"Nabi\\\",\\\"_workedDay\\\":23,\\\"_unpaidDay\\\":0},{\\\"_jobId\\\":\\\"Gather\\\",\\\"_residentId\\\":\\\"Kkami\\\",\\\"_workedDay\\\":22,\\\"_unpaidDay\\\":19}],\\\"_crate\\\":[{\\\"_itemId\\\":\\\"Egg\\\",\\\"_count\\\":4},{\\\"_itemId\\\":\\\"Milk\\\",\\\"_count\\\":2},{\\\"_itemId\\\":\\\"Carp\\\",\\\"_count\\\":3},{\\\"_itemId\\\":\\\"Clover\\\",\\\"_count\\\":1}]}\"},{\"_id\":\"festival\",\"_version\":1,\"_json\":\"{\\\"_tickets\\\":7,\\\"_entryDay\\\":20,\\\"_entryScore\\\":60}\"},{\"_id\":\"decor\",\"_version\":1,\"_json\":\"{\\\"_homeLevel\\\":1,\\\"_pieces\\\":[{\\\"_itemId\\\":\\\"Chair\\\",\\\"_cellX\\\":3,\\\"_cellY\\\":3}]}\"},{\"_id\":\"cooking\",\"_version\":1,\"_json\":\"{\\\"_fedDay\\\":22}\"},{\"_id\":\"pets\",\"_version\":1,\"_json\":\"{\\\"_companionId\\\":\\\"Sparrow\\\",\\\"_pets\\\":[{\\\"_petId\\\":\\\"Sparrow\\\",\\\"_tameCount\\\":3,\\\"_friendDay\\\":5,\\\"_bond\\\":6,\\\"_lastFedDay\\\":23},{\\\"_petId\\\":\\\"Squirrel\\\",\\\"_tameCount\\\":3,\\\"_friendDay\\\":15,\\\"_bond\\\":2,\\\"_lastFedDay\\\":22},{\\\"_petId\\\":\\\"Otter\\\",\\\"_tameCount\\\":1,\\\"_friendDay\\\":0,\\\"_bond\\\":0,\\\"_lastFedDay\\\":22}]}\"},{\"_id\":\"forage\",\"_version\":1,\"_json\":\"{\\\"_spots\\\":[{\\\"_regionId\\\":\\\"Village\\\",\\\"_cellX\\\":11,\\\"_cellY\\\":4,\\\"_pickedDay\\\":23},{\\\"_regionId\\\":\\\"Farm\\\",\\\"_cellX\\\":2,\\\"_cellY\\\":12,\\\"_pickedDay\\\":21}]}\"},{\"_id\":\"fishing\",\"_version\":1,\"_json\":\"{\\\"_day\\\":23,\\\"_count\\\":2}\"},{\"_id\":\"fur\",\"_version\":1,\"_json\":\"{\\\"_furId\\\":\\\"CheeseTabby\\\"}\"}]}";

        // 위 파일의 저장 시각. 이 값을 지금으로 삼아 읽으면 저장한 그 순간에 다시 켠 것이 된다 (자리를 비운 틈이 없다).
        private const long GoldenSavedAtUnix = 1797200000L;

        // 골든의 섹션 가운데 주인의 CaptureState 와 그대로 견주는 것.
        private const string GoldenRanchText = "{\"_animals\":[{\"_tendedDay\":22,\"_readyDay\":23,\"_collectedDay\":21},{\"_tendedDay\":23,\"_readyDay\":0,\"_collectedDay\":22},{\"_tendedDay\":22,\"_readyDay\":0,\"_collectedDay\":22},{\"_tendedDay\":23,\"_readyDay\":0,\"_collectedDay\":0},{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},{\"_tendedDay\":22,\"_readyDay\":0,\"_collectedDay\":20},{\"_tendedDay\":0,\"_readyDay\":0,\"_collectedDay\":0},{\"_tendedDay\":21,\"_readyDay\":22,\"_collectedDay\":0}],\"_level\":2}";
        private const string GoldenBagText = "{\"_slots\":[{\"_itemId\":\"CatnipSeeds\",\"_count\":14},{\"_itemId\":\"CarrotSeeds\",\"_count\":12},{\"_itemId\":\"Carrot\",\"_count\":40},{\"_itemId\":\"Egg\",\"_count\":6},{\"_itemId\":\"Milk\",\"_count\":3},{\"_itemId\":\"CarrotCake\",\"_count\":1},{\"_itemId\":\"Chair\",\"_count\":2},{\"_itemId\":\"Carp\",\"_count\":4},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"Pudding\",\"_count\":1},{\"_itemId\":\"\",\"_count\":0},{\"_itemId\":\"FishingRod\",\"_count\":1}],\"_selectedIndex\":0}";
        private const string GoldenPetsText = "{\"_companionId\":\"Sparrow\",\"_pets\":[{\"_petId\":\"Sparrow\",\"_tameCount\":3,\"_friendDay\":5,\"_bond\":6,\"_lastFedDay\":23},{\"_petId\":\"Squirrel\",\"_tameCount\":3,\"_friendDay\":15,\"_bond\":2,\"_lastFedDay\":22},{\"_petId\":\"Otter\",\"_tameCount\":1,\"_friendDay\":0,\"_bond\":0,\"_lastFedDay\":22}]}";

        private const string SectionPattern = "\"_id\":\"([a-z]+)\",\"_version\":([0-9]+)";

        // 옛 저장을 읽는 것은 고쳐 읽는 것이 아니다. 이 글자가 든 경고가 하나라도 나면 안 된다.
        private const string RestoreAdjustedLogText = "RestoreAdjusted";
        private const string LevelAdjustedLogText = "LevelAdjusted";
        private const string AnchorIgnoredLogText = "AwayAnchorIgnored";
        private const string WorkerDismissedLogText = "WorkerDismissed";

        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";
        private const string EggItemId = "Egg";
        private const string MilkItemId = "Milk";
        private const string CarpItemId = "Carp";
        private const string CloverItemId = "Clover";
        private const string SparrowPetId = "Sparrow";
        private const string SquirrelPetId = "Squirrel";
        private const string OtterPetId = "Otter";

        // 골든에 든 값.
        private const int GoldenSectionCount = 17;
        private const int GoldenDay = 23;
        private const int GoldenMinute = 735;
        private const int GoldenCoins = 8345;
        private const int GoldenShippedCount = 5;
        private const int GoldenFarmLevel = 2;
        private const int GoldenPlotCount = 6;
        private const int GoldenHarvestedToday = 3;
        private const int GoldenCarrotGrowthDays = 2;
        private const int GoldenRanchLevel = 2;
        private const int GoldenAnimalCount = 8;
        private const int GoldenCrateCount = 10;
        private const int GoldenEggInCrate = 4;
        private const int GoldenMilkInCrate = 2;
        private const int GoldenCarpInCrate = 3;
        private const int GoldenCloverInCrate = 1;
        private const int GoldenOtterTameCount = 1;
        private const int GoldenWaterJob = 0;
        private const int GoldenRanchJob = 1;
        private const int GoldenGatherJob = 2;
        private const int GoldenHomeLevel = 1;
        private const int GoldenPieceCount = 1;

        // 다시 쓴 파일의 섹션 수: 골든의 열일곱에 "atelier" 가 붙는다 (M11b).
        private const int RewrittenSectionCount = 18;

        // 버전이 오르는 하나뿐인 옛 섹션: 도감 (1 → 2, S18). 골든의 글자 끝에 그때의 칸으로 다 찼던 분류의 자격이 붙는다.
        // 골든의 가방에 달걀과 우유가 있어 M11a 의 목장 분류 (두 칸) 는 다 차 있었다. 그 기념 가구는 받은 적이 없다 (가방에도 집에도 없다).
        private const int GoldenAlmanacVersion = 1;
        private const int RewrittenAlmanacVersion = 2;

        // 골든에 없던 섹션: 짓지 않은 공방 (0 단계, 빈 칸) 의 글자와 버전.
        private const string NewAtelierText = "{\"_level\":0,\"_slots\":[]}";
        private const int NewAtelierVersion = 1;
        private const int NoAtelierLevel = 0;

        private readonly Vector2Int _goldenFirstStageCell = new Vector2Int(12, 11);
        private readonly Vector2Int _goldenSecondStageCell = new Vector2Int(9, 9);
        private readonly Vector2Int _goldenVillageCell = new Vector2Int(16, 4);

        [UnityTest]
        public IEnumerator Relaunch_GoldenM11aFile_KeepsEverythingAndRewritesEverySectionTheSame()
        {
            Now = GoldenSavedAtUnix;
            FreezeTime();
            PlayModeTestHelpers.WriteRawSave(SaveDirectory, GoldenM11aFileText);
            Dictionary<string, int> goldenVersions = ReadVersions(GoldenM11aFileText);
            Assert.AreEqual(GoldenSectionCount, goldenVersions.Count, "준비: 골든의 섹션 수");
            Dictionary<string, string> golden = ReadSections(goldenVersions.Keys);

            var warnings = new List<string>();
            yield return RelaunchCollectingWarnings(warnings);
            AssertGoldenProgress();

            // 오류가 없고 (나면 테스트 러너가 실패로 만든다), 어느 주인도 "고쳐 읽었다"고 하지 않는다.
            LogAssert.NoUnexpectedReceived();
            AssertNothingAdjusted(warnings, "골든을 읽을 때");

            Assert.IsTrue(Saver.SaveNow(), "저장하지 못했다");

            // 다시 쓴 파일: 골든의 열일곱 섹션은 버전도 글자도 그대로고, 빈 공방의 섹션 하나가 붙는다.
            string rewrittenFile = File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory));
            Dictionary<string, int> rewrittenVersions = ReadVersions(rewrittenFile);
            Assert.AreEqual(RewrittenSectionCount, rewrittenVersions.Count, "다시 쓴 파일의 섹션 수");
            Dictionary<string, string> rewritten = ReadSections(rewrittenVersions.Keys);
            foreach (KeyValuePair<string, string> section in golden)
            {
                Assert.IsTrue(rewrittenVersions.ContainsKey(section.Key), "다시 쓴 파일에 섹션이 없다: " + section.Key);
                Assert.AreEqual(ExpectedVersion(section.Key, goldenVersions[section.Key]), rewrittenVersions[section.Key], "다시 쓴 섹션의 버전: " + section.Key);
                Assert.AreEqual(ExpectedRewrite(section.Key, section.Value), rewritten[section.Key], "다시 쓴 섹션: " + section.Key);
            }

            Assert.IsFalse(golden.ContainsKey(PlayModeTestHelpers.AtelierSectionId), "준비: 골든에는 공방의 섹션이 없다");
            Assert.AreEqual(NewAtelierVersion, rewrittenVersions[PlayModeTestHelpers.AtelierSectionId], "새 섹션의 버전");
            Assert.AreEqual(NewAtelierText, rewritten[PlayModeTestHelpers.AtelierSectionId], "새 섹션의 글자");

            // 그 파일을 다시 읽고 다시 써도 같다 (왕복). 다시 쓴 파일을 읽을 때에도 고쳐 읽은 것이 없다.
            warnings.Clear();
            yield return RelaunchCollectingWarnings(warnings);
            AssertGoldenProgress();
            LogAssert.NoUnexpectedReceived();
            AssertNothingAdjusted(warnings, "다시 쓴 파일을 읽을 때");
            Assert.IsTrue(Saver.SaveNow(), "두 번째 저장을 하지 못했다");
            Assert.AreEqual(
                rewrittenFile, File.ReadAllText(PlayModeTestHelpers.SaveFilePath(SaveDirectory)), "다시 읽어 쓴 파일이 글자까지 같지 않다");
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

        // 어느 주인도 "고쳐 읽었다" (섹션을 고쳐 읽음, 단계를 고쳐 읽음, 자리를 비운 기준 시각을 버림, 일꾼의 배정을 풂) 고 하지 않았다.
        private static void AssertNothingAdjusted(List<string> warnings, string when)
        {
            foreach (string warning in warnings)
            {
                StringAssert.DoesNotContain(RestoreAdjustedLogText, warning, when);
                StringAssert.DoesNotContain(LevelAdjustedLogText, warning, when);
                StringAssert.DoesNotContain(AnchorIgnoredLogText, warning, when);
                StringAssert.DoesNotContain(WorkerDismissedLogText, warning, when);
            }
        }

        // 골든의 섹션을 지금 빌드가 다시 쓴 글자. 일의 목록에 공방이 붙어 (M11b S12) "work" 에 빈 일 하나가 늘고 나머지는 그대로다.
        // 뒤의 단계가 에셋의 목록을 늘려 어느 섹션의 글자가 달라지면 (M8b 의 일 목록처럼) 그 섹션의 줄만 여기에 더한다. 골든의 글자는 고치지 않는다.
        // 도감은 받을 자격의 목록이 붙는다 (S18): 골든의 기록은 그대로고, 그때 다 찼던 분류의 기념 가구의 id 가 끝에 선다.
        private static string ExpectedRewrite(string sectionId, string goldenJson)
        {
            if (sectionId == PlayModeTestHelpers.AlmanacSectionId)
            {
                return PlayModeTestHelpers.AlmanacJsonWithEarned(goldenJson, GoldenEarnedTrophies());
            }

            return sectionId == PlayModeTestHelpers.WorkSectionId ? PlayModeTestHelpers.WorkJsonWithAtelierJob(goldenJson) : goldenJson;
        }

        // 골든의 섹션을 지금 빌드가 다시 쓴 버전. 도감만 오른다 (S18).
        private static int ExpectedVersion(string sectionId, int goldenVersion)
        {
            if (sectionId != PlayModeTestHelpers.AlmanacSectionId)
            {
                return goldenVersion;
            }

            Assert.AreEqual(GoldenAlmanacVersion, goldenVersion, "준비: 골든의 도감의 버전");
            return RewrittenAlmanacVersion;
        }

        // 골든이 적힌 때의 칸으로 다 차 있던 분류의 기념 가구 (분류의 순서).
        private static string[] GoldenEarnedTrophies()
        {
            return new[] { PlayModeTestHelpers.TrophyRanchItemId };
        }

        // 골든의 진행: 날짜, 2 단계의 밭과 축사, 가방, 재화, 일 셋과 받는 상자, 애완동물, 집.
        private void AssertGoldenProgress()
        {
            AssertClock(GoldenDay, GoldenMinute);

            // 공방의 섹션이 없는 저장이든 빈 공방의 섹션이 든 저장이든 공방은 아직 없다.
            Assert.AreEqual(NoAtelierLevel, Atelier.Level, "공방의 단계");
            Assert.IsFalse(Atelier.IsBuilt, "짓지 않은 공방이 지어져 있다");
            Assert.AreEqual(0, Atelier.FilledCount, "공방의 찬 칸의 수");

            Assert.AreEqual(GoldenFarmLevel, Farm.Level, "밭의 단계");
            Assert.AreEqual(GoldenPlotCount, Farm.PlotCount, "밭의 기록의 수");
            Assert.AreEqual(GoldenHarvestedToday, Farm.HarvestedToday, "오늘의 수확 수");
            FarmPlot firstStage = PlotAt(PlayModeTestHelpers.FarmRegionId, _goldenFirstStageCell);
            Assert.AreEqual(CarrotCropId, firstStage.CropId, "1 단계에 열린 칸의 기록");
            Assert.AreEqual(GoldenCarrotGrowthDays, firstStage.GrowthDays, "1 단계에 열린 칸의 성장일");
            FarmPlot secondStage = PlotAt(PlayModeTestHelpers.FarmRegionId, _goldenSecondStageCell);
            Assert.AreEqual(CatnipCropId, secondStage.CropId, "2 단계에 열린 칸의 기록");
            Assert.IsTrue(secondStage.IsWatered, "2 단계에 열린 칸의 물 표시");
            Assert.IsTrue(Farm.TryGetPlot(PlayModeTestHelpers.VillageRegionId, _goldenVillageCell, out FarmPlot _), "마을 밭의 기록");

            Assert.AreEqual(GoldenRanchLevel, Ranch.Level, "축사의 단계");
            Assert.AreEqual(GoldenAnimalCount, Ranch.AnimalCount, "동물의 수");
            Assert.AreEqual(GoldenRanchText, Ranch.CaptureState(), "여덟 마리의 기록");

            Assert.AreEqual(GoldenBagText, Bag.CaptureState(), "가방");
            Assert.AreEqual(GoldenCoins, Economy.Coins, "재화");
            Assert.AreEqual(GoldenShippedCount, Economy.ShippedCount, "출하 상자");

            Assert.AreEqual(MochiId, Work.GetWorkerId(GoldenWaterJob), "물 일을 맡은 주민");
            Assert.AreEqual(NabiId, Work.GetWorkerId(GoldenRanchJob), "목장 일을 맡은 주민");
            Assert.AreEqual(KkamiId, Work.GetWorkerId(GoldenGatherJob), "채집 일을 맡은 주민");
            Assert.AreEqual(GoldenCrateCount, Work.CrateCount, "받는 상자에 든 수");
            Assert.AreEqual(GoldenEggInCrate, Work.CountInCrate(EggItemId), "받는 상자의 달걀");
            Assert.AreEqual(GoldenMilkInCrate, Work.CountInCrate(MilkItemId), "받는 상자의 우유");
            Assert.AreEqual(GoldenCarpInCrate, Work.CountInCrate(CarpItemId), "받는 상자의 물고기");
            Assert.AreEqual(GoldenCloverInCrate, Work.CountInCrate(CloverItemId), "받는 상자의 채집물");

            Assert.AreEqual(GoldenPetsText, Pets.CaptureState(), "애완동물의 기록");
            Assert.IsTrue(Pets.IsFriend(SparrowPetId), "친구인 참새");
            Assert.IsTrue(Pets.IsFriend(SquirrelPetId), "친구인 다람쥐");
            Assert.IsFalse(Pets.IsFriend(OtterPetId), "길들이는 중인 수달");
            Assert.AreEqual(GoldenOtterTameCount, Pets.GetTameCount(OtterPetId), "수달이 받은 먹이의 수");
            Assert.AreEqual(SparrowPetId, Pets.CompanionId, "함께 다니는 애완동물");

            // M11a 에서 목장의 분류 (달걀, 우유) 를 다 채우고 받지 않은 기념 가구. 칸이 다섯으로 늘어도 받을 수 있다 (S18).
            Assert.IsFalse(Almanac.IsComplete(PlayModeTestHelpers.RanchTab), "준비: 지금의 칸으로는 목장의 분류가 덜 찼다");
            Assert.AreEqual(
                AlmanacClaimState.Ready, Almanac.GetClaimState(PlayModeTestHelpers.RanchTab), "그때 다 채운 목장의 기념 가구가 잠겼다");
            Assert.AreEqual(AlmanacClaimState.Locked, Almanac.GetClaimState(PlayModeTestHelpers.DishesTab), "덜 찬 요리의 기념 가구");

            Assert.AreEqual(GoldenHomeLevel, Decor.HomeLevel, "집의 단계");
            Assert.AreEqual(GoldenPieceCount, Decor.PieceCount, "놓인 가구의 수");
        }

        // 세이브 파일의 글자에서 섹션마다의 버전을 읽는다 (id → 버전).
        private static Dictionary<string, int> ReadVersions(string fileText)
        {
            var versions = new Dictionary<string, int>();
            foreach (Match match in Regex.Matches(fileText, SectionPattern))
            {
                versions.Add(match.Groups[1].Value, int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
            }

            return versions;
        }

        // 디스크의 세이브에서 그 섹션들의 JSON 을 꺼낸다.
        private Dictionary<string, string> ReadSections(IEnumerable<string> sectionIds)
        {
            var sections = new Dictionary<string, string>();
            foreach (string id in sectionIds)
            {
                string json = PlayModeTestHelpers.ReadSection(SaveDirectory, id);
                Assert.IsNotNull(json, "섹션이 파일에 없다: " + id);
                sections.Add(id, json);
            }

            return sections;
        }
    }
}
