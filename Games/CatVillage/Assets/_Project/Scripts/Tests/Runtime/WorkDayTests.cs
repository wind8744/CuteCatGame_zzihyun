using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 물을 맡은 일꾼의 하루치를 Game 씬에서 확인한다: 새 날의 아침에 마른 칸을 비와 같은 규칙으로 적시고 일당이 한 번 나간다.
    /// 할 일이 없던 아침(빈 밭, 다 자란 밭, 갈아만 둔 빈 흙뿐인 밭, 비 오는 날)에는 일당도 기록도 없고, 재화가 일당보다 적은 아침에는 그 일만 쉬고 배정은 남는다.
    /// 일당은 그 전날 밤의 출하가 팔린 뒤에 나간다. 하루치는 새 날의 시작에만 치른다 (날짜만 바꾸거나 다시 켠 것으로는 치르지 않는다).
    /// 같은 이벤트를 듣는 밭과 일꾼의 순서가 결과를 바꾸지 않는다. 전부 [정지] 다. 저장을 심어 집의 게시판 앞에서 시작하고, 날은 강제 취침으로 넘긴다.
    /// </summary>
    public sealed class WorkDayTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string FarmSectionId = "farm";

        // 작물. Catnip 은 이틀, Carrot 은 사흘이면 다 자란다. Radish 는 겨울의 작물이다. 빈 글자는 갈린 빈 흙이다.
        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";
        private const string RadishCropId = "Radish";
        private const string NoCrop = "";
        private const int CatnipMatureGrowth = 2;

        // 일의 번호 (창의 줄)와 주민의 열.
        private const int WaterJob = 0;
        private const int NabiColumn = 1;

        // 심는 날과 날을 넘긴 뒤의 날.
        private const int ThirdDay = 3;
        private const int FourthDay = 4;
        private const int DayBeforeRain = PlayModeTestHelpers.FirstRainyDay - 1;
        private const int DayBeforeSnow = PlayModeTestHelpers.FirstSnowyDay - 1;
        private const int LastSpringDay = PlayModeTestHelpers.FirstSummerDay - 1;

        // 재화. 일당(30)을 손으로 뺀 값이다.
        private const int SeededCoins = 100;
        private const int CoinsAfterOneWage = 70;
        private const int CoinsAfterTwoWages = 40;
        private const int CoinsAfterThreeWages = 10;
        private const int OneShortOfWage = 29;
        private const int ExactlyWage = 30;
        private const int NoCoins = 0;
        private const string CoinsAfterOneWageText = "70";

        // 출하 상자의 Catnip 둘이 밤에 팔린 값(25 × 2)과, 재화 0 에서 그 값을 받고 일당을 낸 나머지.
        private const int BinCatnipCount = 2;
        private const int CoinsAfterSaleAndWage = 20;

        // 정산의 글자.
        private const string WagesLabel = "Wages";
        private const string SkippedLabel = "Skipped";
        private const string BroughtLabel = "Workers brought";
        private const string OneWageLine = "Wages: 30";
        private const string OneSkippedLine = "Skipped (no coins): 1";
        private const string EarnedLine = "Earned: 50";
        private const string OneOutOfSeasonLine = "Out of season: 1";
        private const char LineBreak = '\n';

        // 사흘 밤을 잘 때, 밤마다 뒤의 Carrot 의 성장과 재화.
        private const int ThreeNights = 3;

        // 집의 일꾼 게시판 앞에 서는 칸. Farm 의 흙 두 칸과 Village 의 흙 한 칸.
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);
        private readonly Vector2Int _soil = new Vector2Int(5, 10);
        private readonly Vector2Int _secondSoil = new Vector2Int(6, 10);
        private readonly Vector2Int _villageSoil = new Vector2Int(16, 5);

        [UnityTest]
        public IEnumerator Sleep_WithWaterWorker_WetsDryPlotsNextMorning()
        {
            yield return LoadWater(ThirdDay, Coins(SeededCoins), Dry(_soil, CatnipCropId, 0), Dry(_secondSoil, NoCrop, 0));
            Assert.IsFalse(PlotAt(FarmRegionId, _soil).IsWatered, "전제: 작물의 칸이 말라 있다");
            Assert.IsFalse(PlotAt(FarmRegionId, _secondSoil).IsWatered, "전제: 갈린 빈 흙이 말라 있다");

            yield return Sleep();

            Assert.AreEqual(FourthDay, Cycle.Day, "전제: 날이 넘어갔다");
            FarmPlot crop = PlotAt(FarmRegionId, _soil);
            Assert.IsTrue(crop.IsWatered, "물 일꾼이 있는데 아침에 작물의 칸이 말라 있다");
            Assert.IsTrue(PlotAt(FarmRegionId, _secondSoil).IsWatered, "물 일꾼이 있는데 아침에 갈린 빈 흙이 말라 있다");

            // 밤이 아니라 아침에 줬다. 그날 밤에는 마른 채라 자라지 않았다.
            Assert.AreEqual(0, crop.GrowthDays, "아침에 준 물로 지난밤에 자랐다");
            Assert.AreEqual(WorkStatus.Worked, Work.GetStatus(WaterJob));
        }

        [UnityTest]
        public IEnumerator Sleep_WithWaterWorker_PaysWageOnce()
        {
            yield return LoadWater(ThirdDay, Coins(SeededCoins), Dry(_soil, CatnipCropId, 0), Dry(_secondSoil, NoCrop, 0));

            yield return Sleep();

            // 칸마다가 아니라 하루에 한 번이다.
            Assert.AreEqual(CoinsAfterOneWage, Economy.Coins, "일당이 한 번 나가야 한다");
            Assert.AreEqual(CoinsAfterOneWageText, CoinsDisplay.Text, "줄어든 재화가 HUD 에 보이지 않는다");
        }

        [UnityTest]
        public IEnumerator Sleep_ThreeNights_GrowsEachNightAndPaysEachMorning()
        {
            yield return LoadWater(ThirdDay, Coins(SeededCoins), Dry(_soil, CarrotCropId, 0));
            int[] expectedCoins = { CoinsAfterOneWage, CoinsAfterTwoWages, CoinsAfterThreeWages };

            for (int night = 0; night < ThreeNights; night++)
            {
                yield return Sleep();

                // 첫 밤에는 말라 있어 자라지 않는다. 그 뒤로는 아침마다 준 물로 밤마다 하루씩 자란다.
                string label = (night + 1).ToString(CultureInfo.InvariantCulture) + " 번째 밤 뒤";
                FarmPlot plot = PlotAt(FarmRegionId, _soil);
                Assert.AreEqual(night, plot.GrowthDays, label + "의 성장");
                Assert.IsTrue(plot.IsWatered, label + "의 아침에 말라 있다");
                Assert.AreEqual(expectedCoins[night], Economy.Coins, label + "의 재화");
            }
        }

        [UnityTest]
        public IEnumerator Sleep_NoWorkerAssigned_ChangesNothing()
        {
            // 대조: 같은 밭에서 "work" 섹션만 없다.
            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                ThirdDay,
                null,
                Coins(SeededCoins),
                null,
                null,
                FarmSectionId,
                PlayModeTestHelpers.FarmJson(0, Dry(_soil, CatnipCropId, 0), Dry(_secondSoil, NoCrop, 0)));

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            Assert.AreEqual(FourthDay, Cycle.Day, "전제: 날이 넘어갔다");
            Assert.IsFalse(PlotAt(FarmRegionId, _soil).IsWatered, "일꾼이 없는데 밭이 젖었다");
            Assert.IsFalse(PlotAt(FarmRegionId, _secondSoil).IsWatered, "일꾼이 없는데 갈린 빈 흙이 젖었다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "일꾼이 없는데 재화가 줄었다");
            StringAssert.DoesNotContain(WagesLabel, body);
        }

        [UnityTest]
        public IEnumerator Sleep_CoinsOneShortOfWage_RestsKeepsWorkerAndMarksUnpaid()
        {
            yield return LoadWater(ThirdDay, Coins(OneShortOfWage), Dry(_soil, CatnipCropId, 0));

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            // 빚은 없다. 그 일만 쉬고 배정은 그대로다.
            Assert.IsFalse(PlotAt(FarmRegionId, _soil).IsWatered, "일당을 못 냈는데 밭이 젖었다");
            Assert.AreEqual(OneShortOfWage, Economy.Coins, "일당을 못 냈는데 재화가 바뀌었다");
            Assert.AreEqual(NabiId, Work.GetWorkerId(WaterJob), "돈이 모자란 날에 배정이 풀렸다");
            Assert.AreEqual(WorkStatus.Unpaid, Work.GetStatus(WaterJob));
            StringAssert.Contains(OneSkippedLine, body);
            StringAssert.DoesNotContain(WagesLabel, body);
        }

        [UnityTest]
        public IEnumerator Sleep_CoinsExactlyWage_WorksAndLeavesZero()
        {
            yield return LoadWater(ThirdDay, Coins(ExactlyWage), Dry(_soil, CatnipCropId, 0));

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            Assert.IsTrue(PlotAt(FarmRegionId, _soil).IsWatered, "재화가 일당과 같은데 일하지 않았다");
            Assert.AreEqual(NoCoins, Economy.Coins);
            StringAssert.Contains(OneWageLine, body);
            StringAssert.DoesNotContain(SkippedLabel, body);
        }

        [UnityTest]
        public IEnumerator Sleep_BinSoldThatNight_PaysTheMorningWage()
        {
            yield return LoadWater(ThirdDay, CoinsAndCatnipBin(NoCoins), Dry(_soil, CatnipCropId, 0));

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            // 출하는 하루의 끝에 팔리고 일당은 그 뒤의 아침에 나간다. 오늘 판 것으로 내일의 일당이 된다.
            Assert.IsTrue(PlotAt(FarmRegionId, _soil).IsWatered, "밤에 판 돈이 있는데 일하지 않았다");
            Assert.AreEqual(CoinsAfterSaleAndWage, Economy.Coins);
            int earnedIndex = body.IndexOf(EarnedLine, StringComparison.Ordinal);
            int wagesIndex = body.IndexOf(OneWageLine, StringComparison.Ordinal);
            Assert.GreaterOrEqual(earnedIndex, 0, "정산에 수입의 줄이 없다: " + body);
            Assert.Greater(wagesIndex, earnedIndex, "일당의 줄이 수입의 줄보다 뒤여야 한다: " + body);
        }

        [UnityTest]
        public IEnumerator Sleep_NoPlots_NoWageNoLineAndDayOff()
        {
            yield return LoadWater(ThirdDay, Coins(SeededCoins));

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            // 할 일이 없던 날은 일당도 기록도 없다.
            Assert.AreEqual(SeededCoins, Economy.Coins, "밭이 비었는데 일당이 나갔다");
            StringAssert.DoesNotContain(WagesLabel, body);
            Assert.AreEqual(WorkStatus.DayOff, Work.GetStatus(WaterJob));
            Assert.AreEqual(0, SavedWorkJob(PlayModeTestHelpers.WaterJobId).WorkedDay, "일하지 않았는데 일한 날이 적혔다");
        }

        [UnityTest]
        public IEnumerator Sleep_OnlyMaturePlots_NoWageAndStayDry()
        {
            yield return LoadWater(ThirdDay, Coins(SeededCoins), Dry(_soil, CatnipCropId, CatnipMatureGrowth));
            Assert.IsTrue(Farm.IsMature(PlotAt(FarmRegionId, _soil)), "전제: 다 자란 작물이다");

            yield return Sleep();

            // 비와 같은 규칙이다. 다 자란 칸은 젖지 않는다.
            Assert.AreEqual(SeededCoins, Economy.Coins, "다 자란 칸뿐인데 일당이 나갔다");
            Assert.IsFalse(PlotAt(FarmRegionId, _soil).IsWatered, "다 자란 칸이 젖었다");
        }

        [UnityTest]
        public IEnumerator Sleep_OnlyEmptyTilledSoil_RestsNoWageAndStaysDry()
        {
            // M11 S5: 물을 줘도 자랄 것이 없는 날이다. 예전에는 빈 흙을 적시고 일당을 받았다.
            yield return LoadWater(ThirdDay, Coins(SeededCoins), Dry(_soil, NoCrop, 0), Dry(_secondSoil, NoCrop, 0));
            Assert.AreEqual(2, Farm.DryPlotCount, "전제: 마른 빈 흙 두 칸");

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            Assert.AreEqual(SeededCoins, Economy.Coins, "빈 흙뿐인데 일당이 나갔다");
            StringAssert.DoesNotContain(WagesLabel, body);
            Assert.IsFalse(PlotAt(FarmRegionId, _soil).IsWatered, "쉬는 날인데 빈 흙이 젖었다");
            Assert.IsFalse(PlotAt(FarmRegionId, _secondSoil).IsWatered, "쉬는 날인데 빈 흙이 젖었다");
            Assert.AreEqual(WorkStatus.DayOff, Work.GetStatus(WaterJob));
            Assert.AreEqual(0, SavedWorkJob(PlayModeTestHelpers.WaterJobId).WorkedDay, "쉬었는데 일한 날이 적혔다");
        }

        [UnityTest]
        public IEnumerator Sleep_EmptySoilAndMatureCrop_RestsNoWage()
        {
            // 다 자란 작물도 물로 자라지 않는다. 남은 마른 칸이 빈 흙뿐이면 쉰다.
            yield return LoadWater(ThirdDay, Coins(SeededCoins), Dry(_soil, CatnipCropId, CatnipMatureGrowth), Dry(_secondSoil, NoCrop, 0));

            yield return Sleep();

            Assert.AreEqual(SeededCoins, Economy.Coins, "자랄 작물이 없는데 일당이 나갔다");
            Assert.IsFalse(PlotAt(FarmRegionId, _secondSoil).IsWatered, "쉬는 날인데 빈 흙이 젖었다");
        }

        [UnityTest]
        public IEnumerator Sleep_IntoRainyDay_RainWatersAndNoWage()
        {
            yield return LoadWater(DayBeforeRain, Coins(SeededCoins), Dry(_soil, CatnipCropId, 0));

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            AssertWeather(PlayModeTestHelpers.FirstRainyDay, Weather.Rain);
            Assert.AreEqual(PlayModeTestHelpers.FirstRainyDay, Cycle.Day, "전제: 비 오는 날이 됐다");
            Assert.IsTrue(PlotAt(FarmRegionId, _soil).IsWatered, "비 오는 날인데 밭이 말라 있다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "비가 준 물에 일당이 나갔다");
            StringAssert.DoesNotContain(WagesLabel, body);
            Assert.AreEqual(WorkStatus.DayOff, Work.GetStatus(WaterJob));
        }

        [UnityTest]
        public IEnumerator Sleep_IntoSnowyDay_WorkerWatersAndIsPaid()
        {
            yield return LoadWater(DayBeforeSnow, Coins(SeededCoins), Dry(_soil, RadishCropId, 0));

            yield return Sleep();

            // 눈은 적시지 않는다. 눈 오는 날은 맑은 날과 같다.
            AssertWeather(PlayModeTestHelpers.FirstSnowyDay, Weather.Snow);
            Assert.AreEqual(PlayModeTestHelpers.FirstSnowyDay, Cycle.Day, "전제: 눈 오는 날이 됐다");
            Assert.IsTrue(PlotAt(FarmRegionId, _soil).IsWatered, "눈 오는 날에 일꾼이 물을 주지 않았다");
            Assert.AreEqual(CoinsAfterOneWage, Economy.Coins);
        }

        [UnityTest]
        public IEnumerator Sleep_PlotWateredYesterdayByHand_GrowsThenIsWateredAgain()
        {
            yield return LoadWater(ThirdDay, Coins(SeededCoins), Wet(_soil, CarrotCropId, 0));

            yield return Sleep();

            // 밤에 자라며 물 표시가 지워지고, 아침에 일꾼이 다시 준다.
            FarmPlot plot = PlotAt(FarmRegionId, _soil);
            Assert.AreEqual(1, plot.GrowthDays, "어제 손으로 준 물로 밤에 자라야 한다");
            Assert.IsTrue(plot.IsWatered, "밤에 마른 칸을 아침에 다시 적시지 않았다");
            Assert.AreEqual(CoinsAfterOneWage, Economy.Coins);
        }

        [UnityTest]
        public IEnumerator Sleep_PlotsInFarmAndVillage_AreAllWateredForOneWage()
        {
            yield return LoadWater(
                ThirdDay,
                Coins(SeededCoins),
                Dry(_soil, CatnipCropId, 0),
                Dry(_secondSoil, CatnipCropId, 0),
                PlayModeTestHelpers.PlotJson(VillageRegionId, _villageSoil.x, _villageSoil.y, CatnipCropId, 0, 0));

            yield return Sleep();

            // 모든 지역의 밭이다. 고양이는 집에 있다.
            Assert.IsTrue(PlotAt(FarmRegionId, _soil).IsWatered, "Farm 의 첫 칸이 말라 있다");
            Assert.IsTrue(PlotAt(FarmRegionId, _secondSoil).IsWatered, "Farm 의 둘째 칸이 말라 있다");
            Assert.IsTrue(PlotAt(VillageRegionId, _villageSoil).IsWatered, "Village 의 칸이 말라 있다");
            Assert.AreEqual(CoinsAfterOneWage, Economy.Coins, "일당은 칸마다가 아니라 하루에 한 번이다");
        }

        [UnityTest]
        public IEnumerator Sleep_Summary_ListsWagesAfterEarnedAndNothingElseNew()
        {
            yield return LoadWater(ThirdDay, CoinsAndCatnipBin(NoCoins), Dry(_soil, CatnipCropId, 0));

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            StringAssert.DoesNotContain(BroughtLabel, body);
            StringAssert.DoesNotContain(SkippedLabel, body);

            // 일당의 줄은 수입의 줄 바로 다음이다.
            string[] lines = body.Split(LineBreak);
            int earnedLine = Array.IndexOf(lines, EarnedLine);
            Assert.GreaterOrEqual(earnedLine, 0, "정산에 수입의 줄이 없다: " + body);
            Assert.Less(earnedLine + 1, lines.Length, "수입의 줄 다음에 줄이 없다: " + body);
            Assert.AreEqual(OneWageLine, lines[earnedLine + 1], "수입의 줄 다음 줄: " + body);
        }

        [UnityTest]
        public IEnumerator SkipAhead_AsAwake_SettlesLikeASleep()
        {
            yield return LoadWater(ThirdDay, Coins(SeededCoins), Dry(_soil, CatnipCropId, 0));

            Assert.IsTrue(Cycle.SkipAhead(1, false), "한가한데 날을 넘기지 못했다");
            yield return WaitForAwaySummary();
            yield return DismissSummary();

            Assert.AreEqual(FourthDay, Cycle.Day, "전제: 날이 넘어갔다");
            Assert.IsTrue(PlotAt(FarmRegionId, _soil).IsWatered, "건너뛴 날의 아침에 일꾼이 물을 주지 않았다");
            Assert.AreEqual(CoinsAfterOneWage, Economy.Coins);
        }

        [UnityTest]
        public IEnumerator SetTime_ToNextDay_DoesNotSettle()
        {
            yield return LoadWater(ThirdDay, Coins(SeededCoins), Dry(_soil, CatnipCropId, 0));

            // 날짜만 바꾼다. 새 날의 시작을 내지 않는다.
            Cycle.SetTime(FourthDay, SeededMinute);

            Assert.AreEqual(FourthDay, Cycle.Day, "전제: 날짜가 바뀌었다");
            Assert.IsFalse(PlotAt(FarmRegionId, _soil).IsWatered, "날짜만 바꿨는데 일꾼이 물을 줬다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "날짜만 바꿨는데 일당이 나갔다");
            Assert.AreEqual(WorkStatus.DayOff, Work.GetStatus(WaterJob));
        }

        [UnityTest]
        public IEnumerator Relaunch_OnTheSameMorning_DoesNotSettleAgain()
        {
            yield return LoadWater(ThirdDay, Coins(SeededCoins), Dry(_soil, CarrotCropId, 0));
            yield return Sleep();
            Assert.AreEqual(CoinsAfterOneWage, Economy.Coins, "전제: 아침에 일당이 한 번 나갔다");
            // 잠과 그동안 화면이 이미 같은 내용을 써 두었으면 SaveNow 는 false 다 (파일을 새로 쓴 때만 true). 파일의 내용은 어느 쪽이든 지금 상태다.
            Saver.SaveNow();

            yield return Relaunch(SceneNames.Game);

            // 이어 하기는 새 날의 시작이 아니다.
            Assert.AreEqual(FourthDay, Cycle.Day, "전제: 같은 날에 다시 켰다");
            Assert.AreEqual(CoinsAfterOneWage, Economy.Coins, "다시 켰더니 일당이 또 나갔다");
            // 잠과 그동안 화면이 이미 같은 내용을 써 두었으면 SaveNow 는 false 다 (파일을 새로 쓴 때만 true). 파일의 내용은 어느 쪽이든 지금 상태다.
            Saver.SaveNow();
            Assert.AreEqual(FourthDay, SavedWorkJob(PlayModeTestHelpers.WaterJobId).WorkedDay, "일한 날이 저장에 남지 않았다");
            Assert.AreEqual(WorkStatus.Worked, Work.GetStatus(WaterJob));
        }

        [UnityTest]
        public IEnumerator Sleep_AfterDismissingWorker_DoesNotWork()
        {
            yield return LoadWater(ThirdDay, Coins(SeededCoins), Dry(_soil, CatnipCropId, 0));

            // 맡은 주민의 요청은 그만두게 한다.
            RequestAssign(WaterJob, NabiColumn);
            Assert.AreEqual(string.Empty, Work.GetWorkerId(WaterJob), "전제: 그만두게 했다");

            yield return Sleep();

            Assert.IsFalse(PlotAt(FarmRegionId, _soil).IsWatered, "그만둔 일꾼이 물을 줬다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "그만둔 일꾼에게 일당이 나갔다");
        }

        [UnityTest]
        public IEnumerator Sleep_NoCoinsAndNoWork_IsDayOffNotSkipped()
        {
            yield return LoadWater(ThirdDay, Coins(NoCoins));

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            // "할 일이 없다"가 "재화가 모자라다"보다 먼저다. 재화가 없어도 돈이 모자랐던 날로 적지 않는다.
            StringAssert.DoesNotContain(SkippedLabel, body);
            StringAssert.DoesNotContain(WagesLabel, body);
            Assert.AreEqual(WorkStatus.DayOff, Work.GetStatus(WaterJob));
            Assert.AreEqual(0, SavedWorkJob(PlayModeTestHelpers.WaterJobId).UnpaidDay, "할 일이 없던 날이 돈이 모자랐던 날로 적혔다");
        }

        [UnityTest]
        public IEnumerator Sleep_IntoRainyDayWithWorkerHandlerFirst_StillPaysNoWage()
        {
            yield return LoadWater(DayBeforeRain, Coins(SeededCoins), Dry(_soil, CatnipCropId, 0));
            WorkerFirst();

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            // 일꾼이 밭보다 먼저 불려 밭이 아직 말라 있어도, 비 오는 날인가는 날짜로 안다.
            Assert.AreEqual(PlayModeTestHelpers.FirstRainyDay, Cycle.Day, "전제: 비 오는 날이 됐다");
            Assert.IsTrue(PlotAt(FarmRegionId, _soil).IsWatered, "비 오는 날인데 밭이 말라 있다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "비 오는 날에 일꾼이 먼저 주고 일당을 받았다");
            StringAssert.DoesNotContain(WagesLabel, body);
            Assert.AreEqual(WorkStatus.DayOff, Work.GetStatus(WaterJob));
        }

        [UnityTest]
        public IEnumerator Sleep_IntoFirstDayOfSeason_OnlyClearedCrop_EitherHandlerOrder_ClearsAndRests()
        {
            // 정리될 작물만 마른 날: 정리 뒤에는 빈 흙뿐이라 일꾼이 쉰다. 밭의 핸들러가 먼저 (씬의 순서).
            yield return LoadWater(LastSpringDay, Coins(SeededCoins), Dry(_soil, CarrotCropId, 1));
            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();
            AssertSeasonTurned(body, "밭이 먼저", false);

            // 같은 저장에서 일꾼의 핸들러가 먼저. 일꾼이 아직 지워지지 않은 Carrot 을 보고 일하면 안 된다.
            yield return LoadWater(LastSpringDay, Coins(SeededCoins), Dry(_soil, CarrotCropId, 1));
            WorkerFirst();
            yield return SleepToSummary();
            body = SummaryPanel.BodyText;
            yield return DismissSummary();
            AssertSeasonTurned(body, "일꾼이 먼저", false);
        }

        [UnityTest]
        public IEnumerator Sleep_IntoFirstDayOfSeason_WithSummerCrop_EitherHandlerOrder_ClearsWetsAllAndPaysOnce()
        {
            // 여름에도 자라는 작물 (Catnip) 이 함께 있으면 일한다: 정리된 칸도 비처럼 함께 젖는다.
            yield return LoadWater(LastSpringDay, Coins(SeededCoins), Dry(_soil, CarrotCropId, 1), Dry(_secondSoil, CatnipCropId, 0));
            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();
            AssertSeasonTurned(body, "밭이 먼저", true);

            yield return LoadWater(LastSpringDay, Coins(SeededCoins), Dry(_soil, CarrotCropId, 1), Dry(_secondSoil, CatnipCropId, 0));
            WorkerFirst();
            yield return SleepToSummary();
            body = SummaryPanel.BodyText;
            yield return DismissSummary();
            AssertSeasonTurned(body, "일꾼이 먼저", true);
        }

        // 여름의 첫날 아침: 여름에 못 자라는 Carrot 이 정리돼 갈린 빈 흙으로 남았다. 일꾼이 일했으면 그 칸이 젖고 일당이 한 번 나갔고, 쉬었으면 마르고 일당이 없다.
        private void AssertSeasonTurned(string body, string order, bool worked)
        {
            string suffix = " (" + order + ")";
            Assert.AreEqual(PlayModeTestHelpers.FirstSummerDay, Cycle.Day, "전제: 여름의 첫날이 됐다" + suffix);
            AssertWeather(PlayModeTestHelpers.FirstSummerDay, Weather.Clear);
            FarmPlot plot = PlotAt(FarmRegionId, _soil);
            Assert.IsFalse(plot.HasCrop, "새 계절에 못 자라는 작물이 남았다" + suffix);
            StringAssert.Contains(OneOutOfSeasonLine, body, "정리의 줄" + suffix);
            if (worked)
            {
                Assert.IsTrue(plot.IsWatered, "정리된 칸이 말라 있다" + suffix);
                Assert.IsTrue(PlotAt(FarmRegionId, _secondSoil).IsWatered, "여름 작물의 칸이 말라 있다" + suffix);
                Assert.AreEqual(CoinsAfterOneWage, Economy.Coins, "일당이 한 번 나가야 한다" + suffix);
                StringAssert.Contains(OneWageLine, body, "일당의 줄" + suffix);
                Assert.AreEqual(WorkStatus.Worked, Work.GetStatus(WaterJob), suffix);
            }
            else
            {
                Assert.IsFalse(plot.IsWatered, "쉬는 날인데 정리된 칸이 젖었다" + suffix);
                Assert.AreEqual(SeededCoins, Economy.Coins, "정리될 작물뿐인데 일당이 나갔다" + suffix);
                StringAssert.DoesNotContain(WagesLabel, body, "일당의 줄" + suffix);
                Assert.AreEqual(WorkStatus.DayOff, Work.GetStatus(WaterJob), suffix);
            }
        }

        // 밭의 구독을 뗐다 붙여 목록의 끝으로 보낸다. 그 뒤로는 새 날의 시작에 일꾼의 핸들러가 밭보다 먼저 불린다.
        private void WorkerFirst()
        {
            Farm.enabled = false;
            Farm.enabled = true;
        }

        // [정지] 로 그날 10:00, 집의 게시판 앞에서 시작한다. Nabi 가 물을 맡고 있고 주민 셋 다 문턱의 호감도, 시작 가방이다.
        private IEnumerator LoadWater(int day, string economyJson, params string[] plotJsons)
        {
            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                day,
                null,
                economyJson,
                null,
                PlayModeTestHelpers.WorkJson(
                    new[] { PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, NabiId, 0, 0) }),
                FarmSectionId,
                PlayModeTestHelpers.FarmJson(0, plotJsons));
        }

        // 출하 상자가 빈 "economy" 섹션.
        private static string Coins(int coins)
        {
            return PlayModeTestHelpers.EconomyJson(coins);
        }

        // 출하 상자에 Catnip 둘이 든 "economy" 섹션. 밤에 50 에 팔린다.
        private static string CoinsAndCatnipBin(int coins)
        {
            return PlayModeTestHelpers.EconomyJson(coins, PlayModeTestHelpers.SlotJson(CatnipCropId, BinCatnipCount));
        }

        // Farm 의 마른 칸. crop 이 빈 글자면 갈린 빈 흙이다.
        private static string Dry(Vector2Int cell, string crop, int growth)
        {
            return PlayModeTestHelpers.PlotJson(FarmRegionId, cell.x, cell.y, crop, growth, 0);
        }

        // Farm 의 물 준 칸.
        private static string Wet(Vector2Int cell, string crop, int growth)
        {
            return PlayModeTestHelpers.PlotJson(FarmRegionId, cell.x, cell.y, crop, growth, 1);
        }
    }
}
