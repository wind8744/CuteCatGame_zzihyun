using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 자리를 비운 사이의 일꾼을 Game 씬에서 확인한다: 물을 맡겨 두면 비운 날마다 아침에 젖어 날마다 자라고 일당이 날마다 나간다 (일꾼이 없으면 첫 밤에만 자란다).
    /// 재화가 떨어진 날부터는 쉬고 정산에 그 수가 합쳐진다. 첫 밤에 팔린 출하가 뒤의 날들의 일당이 된다.
    /// 동물 돌보기와 낚시·채집까지 맡겨 두면 비운 날마다 받는 상자에 쌓이고, 재화가 모자라면 앞의 일부터 받고 뒤의 싼 일은 그때의 재화로 다시 본다.
    /// 비운 날과 깨어서 넘긴 날은 같은 길이라 같은 저장에서 같은 상태로 끝난다. 호감도가 문턱보다 낮은 주민의 배정은 첫 날 넘김보다 먼저 풀린다.
    /// 전부 [정지] 다. 저장을 심어 집의 게시판 앞에서 시작한다.
    /// </summary>
    public sealed class WorkAwayTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string FarmSectionId = "farm";
        private const string EconomySectionId = "economy";
        private const string RanchSectionId = "ranch";
        private const string InventorySectionId = "inventory";
        private const string ClockSectionId = "clock";
        private const string WorldSectionId = "world";
        private const string QuestSectionId = "quest";

        // 작물. Cabbage 는 닷새 작물이라 사흘 안에 다 자라지 않는다. Catnip 은 이틀, Carrot 은 사흘이다. 빈 글자는 갈린 빈 흙이다.
        private const string CabbageCropId = "Cabbage";
        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";
        private const string NoCrop = "";

        // 일의 번호 (창의 줄).
        private const int WaterJob = 0;

        // 축사를 되살린 날.
        private const int FirstDay = 1;

        // 심는 날, 비우는 날 수, 돌아온 날.
        private const int ThirdDay = 3;
        private const int FourthDay = 4;
        private const int FifthDay = 5;
        private const int ThreeDays = 3;
        private const int SixthDay = 6;
        private const long ThreeDaysAway = ThreeDays * (long)PlayModeTestHelpers.AwayDaySeconds;

        // 재화. 일당(30)을 손으로 더하고 뺀 값이다.
        private const int SeededCoins = 100;
        private const int CoinsAfterThreeWages = 10;
        private const int CoinsForOneDay = 40;
        private const int CoinsAfterOneWage = 10;
        private const int SeededCoinsAfterOneWage = 70;
        private const int NoCoins = 0;

        // 출하 상자의 Carrot 둘이 첫 밤에 팔린 값(60 × 2)에서 사흘치 일당을 뺀 나머지.
        private const int BinCarrotCount = 2;
        private const int CoinsAfterSaleAndThreeWages = 30;

        // "같은 저장"의 재화 75 에 Catnip 하나의 값 25 를 더하고 이틀치 일당 60 을 뺀 나머지. 셋째 아침에는 마른 칸이 빈 흙뿐이라 물 일꾼이 쉰다 (M11 S5).
        private const int SameSaveCoins = 75;
        private const int SameSaveBinCatnipCount = 1;
        private const int SameSaveCoinsAfter = 40;
        private const int SameSaveCarrotGrowth = 3;

        // 사흘 동안의 성장: 물 일꾼이 있을 때, 없을 때 (첫 밤만), 재화가 하루치뿐일 때 (첫 밤과 날 4 의 물).
        private const int GrownThreeTimes = 3;
        private const int GrownOnce = 1;
        private const int GrownTwice = 2;

        // 정산의 글자.
        private const string WagesLabel = "Wages";
        private const string ThreeGrewLine = "Crops grew: 3";
        private const string ThreeWagesLine = "Wages: 90";
        private const string OneWageLine = "Wages: 30";
        private const string TwoSkippedLine = "Skipped (no coins): 2";
        private const string CarrotsEarnedLine = "Earned: 120";

        // 일꾼 셋을 다 둔 저장. 재화 400 에서 목장·채집의 사흘치 (60 + 40) × 3 과 물의 이틀치 30 × 2 를 뺀 나머지 (날 6 에는 마른 칸이 빈 흙뿐이라 물이 쉰다).
        private const int AllWorkersCoins = 400;
        private const int AllWorkersCoinsAfter = 40;

        // 사흘 동안 받는 상자에 쌓이는 것: 동물 셋의 사흘치 (Egg 6, Milk 3) 와 날 4, 5, 6 의 낚시·채집 (8 + 8 + 9).
        private const int CrateEggs = 6;
        private const int CrateMilk = 3;
        private const int CrateMinnows = 14;
        private const int CrateCarp = 4;
        private const int CrateClover = 4;
        private const int CrateDandelions = 3;
        private const int CrateTotal = 34;
        private const string AllBroughtLine = "Workers brought: 34";
        private const string AllWagesLine = "Wages: 360";

        // 재화 200 으로 떠났을 때: 날 4 에 셋 다 (130), 날 5 에 물과 채집 (70) 이 일하고 날 5 의 목장과 날 6 의 목장·채집이 돈이 모자라 쉰다.
        // 날 6 의 물은 마른 칸이 빈 흙뿐이라 할 일이 없어 쉰다 (돈이 모자랐던 날로 적히지 않는다).
        // 받는 상자는 날 4 의 11 (동물 3 + 채집 8) 과 날 5 의 채집 8 이다.
        private const int SomeJobsCoins = 200;
        private const int SomeJobsCrateTotal = 19;
        private const string SomeWagesLine = "Wages: 200";
        private const string ThreeSkippedLine = "Skipped (no coins): 3";

        // 호감도가 없는 주민.
        private const int NoPoints = 0;

        // 집의 일꾼 게시판 앞에 서는 칸. Farm 의 흙 세 칸.
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);
        private readonly Vector2Int _soil = new Vector2Int(5, 10);
        private readonly Vector2Int _secondSoil = new Vector2Int(6, 10);
        private readonly Vector2Int _thirdSoil = new Vector2Int(7, 10);

        [UnityTest]
        public IEnumerator Away_ThreeDaysWithWaterWorker_GrowsThreeDaysAndPaysThreeWages()
        {
            yield return LoadCabbage(PlayModeTestHelpers.EconomyJson(SeededCoins), NabiWater());

            Now += ThreeDaysAway;
            Cycle.Advance(0f);

            // 그 호출 안에서 사흘이 넘어간다. 아침마다 젖어 밤마다 자란다.
            Assert.AreEqual(SixthDay, Cycle.Day, "사흘이 넘어가지 않았다");
            FarmPlot plot = PlotAt(FarmRegionId, _soil);
            Assert.AreEqual(GrownThreeTimes, plot.GrowthDays, "물 일꾼이 있는데 비운 날마다 자라지 않았다");
            Assert.IsTrue(plot.IsWatered, "돌아온 날 아침에 밭이 말라 있다");
            Assert.AreEqual(CoinsAfterThreeWages, Economy.Coins, "사흘치 일당이 나가야 한다");

            yield return WaitForAwaySummary();
            string body = SummaryPanel.BodyText;
            StringAssert.Contains(ThreeGrewLine, body);
            StringAssert.Contains(ThreeWagesLine, body);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Away_IntoFirstDayOfSeason_OutOfSeasonCropIsKeptAndWorkerWatersIt()
        {
            // 비운 사이에 넘어간 계절의 작물은 정리되지 않고 남아 자란다 (깨어서 맞으면 정리되고 일꾼이 쉰다: WorkDayTests).
            // 그래서 비운 날의 물 일꾼은 그 작물을 자랄 작물로 센다 (M11 S5, 깨어서 맞은 날과 같은 규칙을 밭이 날의 시작으로 가른다).
            int lastSpringDay = PlayModeTestHelpers.FirstSummerDay - 1;
            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                lastSpringDay,
                null,
                PlayModeTestHelpers.EconomyJson(SeededCoins),
                null,
                NabiWater(),
                FarmSectionId,
                PlayModeTestHelpers.FarmJson(0, PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CarrotCropId, 0, 0)));

            Now += PlayModeTestHelpers.AwayDaySeconds;
            Cycle.Advance(0f);

            Assert.AreEqual(PlayModeTestHelpers.FirstSummerDay, Cycle.Day, "여름의 첫날로 넘어가지 않았다");
            FarmPlot plot = PlotAt(FarmRegionId, _soil);
            Assert.IsTrue(plot.HasCrop, "비운 사이에 넘어간 계절의 작물이 정리됐다");
            Assert.IsTrue(plot.IsWatered, "비운 날의 물 일꾼이 남은 작물에 물을 주지 않았다");
            Assert.AreEqual(SeededCoinsAfterOneWage, Economy.Coins, "일당이 한 번 나가야 한다");

            yield return WaitForAwaySummary();
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Away_ThreeDaysWithoutWorker_StillGrowsOnlyOnce()
        {
            // 대조: 같은 저장에서 "work" 섹션만 없다.
            yield return LoadCabbage(PlayModeTestHelpers.EconomyJson(SeededCoins), null);

            Now += ThreeDaysAway;
            Cycle.Advance(0f);

            Assert.AreEqual(SixthDay, Cycle.Day, "사흘이 넘어가지 않았다");
            Assert.AreEqual(GrownOnce, PlotAt(FarmRegionId, _soil).GrowthDays, "일꾼이 없는데 첫 밤 뒤에도 자랐다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "일꾼이 없는데 재화가 줄었다");

            yield return WaitForAwaySummary();
            StringAssert.DoesNotContain(WagesLabel, SummaryPanel.BodyText);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Away_CoinsForOneDayOnly_WorksOnceAndCountsTheRest()
        {
            yield return LoadCabbage(PlayModeTestHelpers.EconomyJson(CoinsForOneDay), NabiWater());

            Now += ThreeDaysAway;
            Cycle.Advance(0f);

            // 날 4 에만 일당을 낼 수 있다. 날 5 와 6 은 쉬고 배정은 그대로다.
            Assert.AreEqual(SixthDay, Cycle.Day, "사흘이 넘어가지 않았다");
            Assert.AreEqual(GrownTwice, PlotAt(FarmRegionId, _soil).GrowthDays, "첫 밤과 날 4 의 물만큼 자라야 한다");
            Assert.AreEqual(CoinsAfterOneWage, Economy.Coins);
            Assert.AreEqual(NabiId, Work.GetWorkerId(WaterJob), "돈이 모자란 날에 배정이 풀렸다");

            // 그 호출 안에서 저장됐다. 날짜는 지우지 않으므로 마지막으로 일한 날과 마지막으로 못 받은 날이 남는다.
            WorkJobSaveData saved = SavedWorkJob(PlayModeTestHelpers.WaterJobId);
            Assert.AreEqual(FourthDay, saved.WorkedDay, "저장된 일한 날");
            Assert.AreEqual(SixthDay, saved.UnpaidDay, "저장된 돈이 모자랐던 날");

            yield return WaitForAwaySummary();
            string body = SummaryPanel.BodyText;
            StringAssert.Contains(OneWageLine, body);
            StringAssert.Contains(TwoSkippedLine, body);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Away_BinSoldOnTheFirstNight_PaysTheLaterDays()
        {
            yield return LoadCabbage(
                PlayModeTestHelpers.EconomyJson(NoCoins, PlayModeTestHelpers.SlotJson(CarrotCropId, BinCarrotCount)), NabiWater());

            Now += ThreeDaysAway;
            Cycle.Advance(0f);

            // 첫 밤에 팔린 돈으로 사흘의 아침마다 일당이 나간다.
            Assert.AreEqual(GrownThreeTimes, PlotAt(FarmRegionId, _soil).GrowthDays, "판 돈이 있는데 날마다 자라지 않았다");
            Assert.AreEqual(CoinsAfterSaleAndThreeWages, Economy.Coins);

            yield return WaitForAwaySummary();
            string body = SummaryPanel.BodyText;
            StringAssert.Contains(CarrotsEarnedLine, body);
            StringAssert.Contains(ThreeWagesLine, body);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator AwayAndAsleep_FromTheSameSave_EndInTheSameState()
        {
            string[] sectionIds =
            {
                FarmSectionId, EconomySectionId, PlayModeTestHelpers.WorkSectionId, RanchSectionId,
                InventorySectionId, ClockSectionId, WorldSectionId,
            };

            // 길 A: 사흘을 비운다.
            yield return LoadSameSave();
            Assert.IsTrue(Cycle.SkipAhead(ThreeDays, true), "한가한데 날을 넘기지 못했다");
            yield return WaitForAwaySummary();
            yield return DismissSummary();
            // 잠과 그동안 화면이 이미 같은 내용을 써 두었으면 SaveNow 는 false 다 (파일을 새로 쓴 때만 true). 파일의 내용은 어느 쪽이든 지금 상태다.
            Saver.SaveNow();
            string[] away = ReadSections(sectionIds);
            Assert.AreEqual(SameSaveCoinsAfter, Economy.Coins, "비운 길의 재화");
            Assert.AreEqual(SameSaveCarrotGrowth, PlotAt(FarmRegionId, _secondSoil).GrowthDays, "비운 길의 Carrot 의 성장");

            // 길 B: 같은 저장에서 사흘 밤을 잔다.
            yield return LoadSameSave();
            for (int night = 0; night < ThreeDays; night++)
            {
                yield return Sleep();
            }

            // 잠과 그동안 화면이 이미 같은 내용을 써 두었으면 SaveNow 는 false 다 (파일을 새로 쓴 때만 true). 파일의 내용은 어느 쪽이든 지금 상태다.
            Saver.SaveNow();
            string[] asleep = ReadSections(sectionIds);

            // 둘 다 틀려서 같은 것을 막는다: 수로도 본다. 셋째 아침에는 다 자란 두 칸이 빠지고 갈린 빈 흙만 남아 물 일꾼이 쉰다 (두 길 모두).
            Assert.AreEqual(SixthDay, Cycle.Day, "전제: 사흘이 넘어갔다");
            Assert.AreEqual(SameSaveCoinsAfter, Economy.Coins, "잔 길의 재화");
            Assert.AreEqual(SameSaveCarrotGrowth, PlotAt(FarmRegionId, _secondSoil).GrowthDays, "잔 길의 Carrot 의 성장");

            for (int i = 0; i < sectionIds.Length; i++)
            {
                Assert.AreEqual(away[i], asleep[i], "비운 길과 잔 길의 저장이 다르다: " + sectionIds[i]);
            }
        }

        [UnityTest]
        public IEnumerator AwayAndAsleep_AllThreeWorkers_EndInTheSameState()
        {
            string[] sectionIds =
            {
                FarmSectionId, EconomySectionId, PlayModeTestHelpers.WorkSectionId, RanchSectionId,
                InventorySectionId, ClockSectionId, WorldSectionId,
            };

            // 길 A: 사흘을 비운다.
            yield return LoadAllWorkers(AllWorkersCoins);
            Assert.IsTrue(Cycle.SkipAhead(ThreeDays, true), "한가한데 날을 넘기지 못했다");
            yield return WaitForAwaySummary();
            yield return DismissSummary();
            // 잠과 그동안 화면이 이미 같은 내용을 써 두었으면 SaveNow 는 false 다 (파일을 새로 쓴 때만 true). 파일의 내용은 어느 쪽이든 지금 상태다.
            Saver.SaveNow();
            string[] away = ReadSections(sectionIds);
            Assert.AreEqual(CrateTotal, Work.CrateCount, "비운 길의 받는 상자");
            Assert.AreEqual(AllWorkersCoinsAfter, Economy.Coins, "비운 길의 재화");

            // 길 B: 같은 저장에서 사흘 밤을 잔다.
            yield return LoadAllWorkers(AllWorkersCoins);
            for (int night = 0; night < ThreeDays; night++)
            {
                yield return Sleep();
            }

            // 잠과 그동안 화면이 이미 같은 내용을 써 두었으면 SaveNow 는 false 다 (파일을 새로 쓴 때만 true). 파일의 내용은 어느 쪽이든 지금 상태다.
            Saver.SaveNow();
            string[] asleep = ReadSections(sectionIds);

            // 둘 다 틀려서 같은 것을 막는다: 수로도 본다.
            Assert.AreEqual(SixthDay, Cycle.Day, "전제: 사흘이 넘어갔다");
            Assert.AreEqual(CrateTotal, Work.CrateCount, "잔 길의 받는 상자");
            Assert.AreEqual(AllWorkersCoinsAfter, Economy.Coins, "잔 길의 재화");

            for (int i = 0; i < sectionIds.Length; i++)
            {
                Assert.AreEqual(away[i], asleep[i], "비운 길과 잔 길의 저장이 다르다: " + sectionIds[i]);
            }
        }

        [UnityTest]
        public IEnumerator Away_ThreeDaysAllWorkers_FillsCrateAndPaysEachDay()
        {
            yield return LoadAllWorkers(AllWorkersCoins);

            using var summaries = new EventLog<DaySummaryShown>();
            Now += ThreeDaysAway;
            Cycle.Advance(0f);

            // 그 호출 안에서 사흘이 넘어간다. 아침마다 동물마다 하나와 그날의 낚시·채집이 상자에 든다.
            Assert.AreEqual(SixthDay, Cycle.Day, "사흘이 넘어가지 않았다");
            Assert.AreEqual(CrateEggs, Work.CountInCrate(PlayModeTestHelpers.EggItemId), "Egg");
            Assert.AreEqual(CrateMilk, Work.CountInCrate(PlayModeTestHelpers.MilkItemId), "Milk");
            Assert.AreEqual(CrateMinnows, Work.CountInCrate(PlayModeTestHelpers.MinnowItemId), "Minnow");
            Assert.AreEqual(CrateCarp, Work.CountInCrate(PlayModeTestHelpers.CarpItemId), "Carp");
            Assert.AreEqual(CrateClover, Work.CountInCrate(PlayModeTestHelpers.CloverItemId), "Clover");
            Assert.AreEqual(CrateDandelions, Work.CountInCrate(PlayModeTestHelpers.DandelionItemId), "Dandelion");
            Assert.AreEqual(CrateTotal, Work.CrateCount, "받는 상자의 합");
            Assert.AreEqual(AllWorkersCoinsAfter, Economy.Coins, "목장·채집의 사흘치와 물의 이틀치 일당이 나가야 한다");

            yield return WaitForAwaySummary();
            string body = SummaryPanel.BodyText;
            StringAssert.Contains(AllBroughtLine, body);
            StringAssert.Contains(AllWagesLine, body);
            Assert.AreEqual(CrateTotal, summaries.Last.Summary.ItemsBrought, "정산에 실린 가져온 것 (정산 징글이 본다)");
            yield return DismissSummary();

            // 돌아온 날 아침에도 돌봤다.
            for (int i = 0; i < Ranch.AnimalCount; i++)
            {
                Assert.IsTrue(Ranch.IsTendedToday(i), "돌아온 날 아침에 돌봐지지 않은 동물이 있다: " + i);
            }
        }

        [UnityTest]
        public IEnumerator Away_CoinsForSomeJobs_LaterCheaperJobStillWorks()
        {
            yield return LoadAllWorkers(SomeJobsCoins);

            Now += ThreeDaysAway;
            Cycle.Advance(0f);

            // 일마다 따로 본다: 날 5 에 목장(60)은 재화 40 으로 못 받고, 그 뒤의 채집(40)은 받는다. 날 6 에는 셋 다 쉰다 (물은 할 일이 없어서).
            Assert.AreEqual(SixthDay, Cycle.Day, "사흘이 넘어가지 않았다");
            Assert.AreEqual(NoCoins, Economy.Coins);
            Assert.AreEqual(SomeJobsCrateTotal, Work.CrateCount, "받는 상자의 합");

            // 그 호출 안에서 저장됐다.
            WorkJobSaveData water = SavedWorkJob(PlayModeTestHelpers.WaterJobId);
            WorkJobSaveData ranch = SavedWorkJob(PlayModeTestHelpers.RanchJobId);
            WorkJobSaveData gather = SavedWorkJob(PlayModeTestHelpers.GatherJobId);
            Assert.AreEqual(FifthDay, water.WorkedDay, "물 주기의 일한 날");
            Assert.AreEqual(FourthDay, ranch.WorkedDay, "동물 돌보기의 일한 날");
            Assert.AreEqual(FifthDay, gather.WorkedDay, "낚시와 채집의 일한 날");
            Assert.AreEqual(0, water.UnpaidDay, "할 일이 없던 물 주기가 돈이 모자랐던 날로 적혔다");
            Assert.AreEqual(SixthDay, ranch.UnpaidDay, "동물 돌보기의 돈이 모자랐던 날");
            Assert.AreEqual(SixthDay, gather.UnpaidDay, "낚시와 채집의 돈이 모자랐던 날");

            yield return WaitForAwaySummary();
            string body = SummaryPanel.BodyText;
            StringAssert.Contains(SomeWagesLine, body);
            StringAssert.Contains(ThreeSkippedLine, body);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Relaunch_ThreeDaysAwayWithWorkerBelowLevel_DismissesBeforeTheFirstSkippedDay()
        {
            // 호감도 섹션만 깨져 0 점으로 돌아간 저장에서 사흘을 비우고 돌아온다.
            FreezeTime();
            WriteWorkSave(
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                ThirdDay,
                null,
                PlayModeTestHelpers.EconomyJson(SeededCoins),
                PlayModeTestHelpers.ResidentsJson(
                    PlayModeTestHelpers.ResidentJson(MochiId, PlayModeTestHelpers.WorkMinLevelPoints, 0, 0),
                    PlayModeTestHelpers.ResidentJson(NabiId, PlayModeTestHelpers.WorkMinLevelPoints, 0, 0),
                    PlayModeTestHelpers.ResidentJson(KkamiId, NoPoints, 0, 0)),
                WaterWork(KkamiId),
                FarmSectionId,
                PlayModeTestHelpers.FarmJson(0, PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CatnipCropId, 0, 0)));
            Now += ThreeDaysAway;

            yield return Relaunch(SceneNames.Game);
            yield return WaitForAwaySummary();

            // 배정을 푸는 검사가 돌아온 첫 프레임의 날 넘김보다 먼저다. 풀린 주민은 하루도 일하지 않는다.
            Assert.AreEqual(SixthDay, Cycle.Day, "사흘이 넘어가지 않았다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "호감도가 문턱보다 낮은 주민에게 일당이 나갔다");
            FarmPlot plot = PlotAt(FarmRegionId, _soil);
            Assert.IsFalse(plot.IsWatered, "호감도가 문턱보다 낮은 주민이 물을 줬다");
            Assert.AreEqual(0, plot.GrowthDays, "마른 밭이 자랐다");
            StringAssert.DoesNotContain(WagesLabel, SummaryPanel.BodyText);
            Assert.AreEqual(string.Empty, Work.GetWorkerId(WaterJob), "호감도가 문턱보다 낮은 주민의 배정이 남았다");

            yield return DismissSummary();
        }

        // [정지] 로 날 3 10:00, 집의 게시판 앞에서 시작한다. Farm 의 흙에 물 준 Cabbage (성장 0) 하나가 있다. workJson 이 null 이면 일꾼이 없다.
        private IEnumerator LoadCabbage(string economyJson, string workJson)
        {
            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                ThirdDay,
                null,
                economyJson,
                null,
                workJson,
                FarmSectionId,
                PlayModeTestHelpers.FarmJson(0, PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CabbageCropId, 0, 1)));
        }

        // "같은 저장": 물 준 Catnip (성장 0), 마른 Carrot (성장 1), 갈린 빈 흙. 재화 75, 출하 상자에 Catnip 하나, Nabi 가 물을 맡았다.
        private IEnumerator LoadSameSave()
        {
            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                ThirdDay,
                null,
                PlayModeTestHelpers.EconomyJson(SameSaveCoins, PlayModeTestHelpers.SlotJson(CatnipCropId, SameSaveBinCatnipCount)),
                null,
                NabiWater(),
                FarmSectionId,
                PlayModeTestHelpers.FarmJson(
                    0,
                    PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CatnipCropId, 0, 1),
                    PlayModeTestHelpers.PlotJson(FarmRegionId, _secondSoil.x, _secondSoil.y, CarrotCropId, 1, 0),
                    PlayModeTestHelpers.PlotJson(FarmRegionId, _thirdSoil.x, _thirdSoil.y, NoCrop, 0, 0)));
        }

        // 일꾼 셋을 다 둔 저장: "같은 저장"의 밭, 빈 출하 상자, 되살린 축사와 날 3 에 돌본 동물 셋. Nabi 가 물을, Mochi 가 동물을, Kkami 가 낚시와 채집을 맡았다.
        private IEnumerator LoadAllWorkers(int coins)
        {
            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                ThirdDay,
                null,
                PlayModeTestHelpers.EconomyJson(coins),
                null,
                PlayModeTestHelpers.WorkJson(new[]
                {
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, NabiId, 0, 0),
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.RanchJobId, MochiId, 0, 0),
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.GatherJobId, KkamiId, 0, 0),
                }),
                FarmSectionId,
                PlayModeTestHelpers.FarmJson(
                    0,
                    PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CatnipCropId, 0, 1),
                    PlayModeTestHelpers.PlotJson(FarmRegionId, _secondSoil.x, _secondSoil.y, CarrotCropId, 1, 0),
                    PlayModeTestHelpers.PlotJson(FarmRegionId, _thirdSoil.x, _thirdSoil.y, NoCrop, 0, 0)),
                QuestSectionId,
                PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                RanchSectionId,
                PlayModeTestHelpers.RanchJson(
                    PlayModeTestHelpers.RanchAnimalJson(ThirdDay, 0, 0),
                    PlayModeTestHelpers.RanchAnimalJson(ThirdDay, 0, 0),
                    PlayModeTestHelpers.RanchAnimalJson(ThirdDay, 0, 0)));
        }

        // 디스크의 세이브에서 섹션들의 JSON 을 꺼낸다. 메모리의 SaveSystem 이 아니라 파일을 읽는다.
        private string[] ReadSections(string[] sectionIds)
        {
            var texts = new string[sectionIds.Length];
            for (int i = 0; i < sectionIds.Length; i++)
            {
                texts[i] = ReadSection(sectionIds[i]);
                Assert.IsNotNull(texts[i], "디스크의 세이브에 섹션이 없다: " + sectionIds[i]);
            }

            return texts;
        }

        private string ReadSection(string sectionId)
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, sectionId);
        }

        // Nabi 가 물을 맡은 "work" 섹션.
        private static string NabiWater()
        {
            return WaterWork(NabiId);
        }

        // 그 주민이 물을 맡은 "work" 섹션. 일한 날도 돈이 모자랐던 날도 없다.
        private static string WaterWork(string residentId)
        {
            return PlayModeTestHelpers.WorkJson(
                new[] { PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, residentId, 0, 0) });
        }
    }
}
