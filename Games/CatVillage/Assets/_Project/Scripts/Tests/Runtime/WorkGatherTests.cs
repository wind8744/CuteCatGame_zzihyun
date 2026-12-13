using System;
using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 낚시와 채집을 맡은 일꾼의 하루치를 Game 씬에서 확인한다: 새 날의 아침에 그날의 물고기 여섯과 마을의 채집 자리 넷에 난 것을 받는 상자에 넣고 일당이 한 번 나간다.
    /// 무엇을 가져오는가는 새 날의 날짜와 계절에서만 나온다. 가방과 낚시·채집의 기록은 건드리지 않고, 플레이어의 수에도 들어가지 않는다.
    /// 받는 상자가 가득 차면 쉬고 (일당 없음), 자리가 일부만 남으면 앞의 자리부터 들어가는 만큼만 넣고 일당은 전액이다. 재화가 모자라면 앞의 일이 먼저 받는다.
    /// 기대하는 수는 주사위를 따로 돌려 얻은 표의 것이다. 전부 [정지] 다. 저장을 심어 집의 게시판 앞에서 시작하고, 날은 강제 취침으로 넘긴다.
    /// </summary>
    public sealed class WorkGatherTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string FarmSectionId = "farm";
        private const string FishingSectionId = "fishing";
        private const string ForageSectionId = "forage";
        private const string CatnipCropId = "Catnip";

        // 일의 번호 (창의 줄).
        private const int WaterJob = 0;
        private const int GatherJob = 2;

        // 심는 날과 그 다음 날. 가을의 마지막 날.
        private const int ThirdDay = 3;
        private const int FourthDay = 4;
        private const int LastAutumnDay = PlayModeTestHelpers.FirstWinterDay - 1;

        // 재화. 일당(낚시와 채집 40, 물 주기 30)을 손으로 뺀 값이다.
        private const int SeededCoins = 200;
        private const int CoinsAfterOneWage = 160;
        private const int CoinsAfterTwoWages = 120;
        private const int CoinsForWaterOnly = 50;
        private const int CoinsAfterWaterWage = 20;

        // 날 4 의 하루치: Minnow, Minnow, Minnow, Carp, Minnow, Carp, -, Clover, -, Clover.
        private const int DayFourMinnows = 4;
        private const int DayFourCarp = 2;
        private const int DayFourClover = 2;
        private const int DayFourTotal = 8;

        // 날 4 와 날 5 (Minnow 여섯, Dandelion, -, Dandelion, -) 의 합.
        private const int TwoDaysMinnows = 10;
        private const int TwoDaysCarp = 2;
        private const int TwoDaysClover = 2;
        private const int TwoDaysDandelions = 2;
        private const int TwoDaysTotal = 16;

        // 겨울의 첫날 (날 85) 의 하루치: Smelt 여섯, Pinecone, Mushroom, -, -.
        private const int FirstWinterSmelt = 6;
        private const int FirstWinterPinecones = 1;
        private const int FirstWinterMushrooms = 1;
        private const int FirstWinterTotal = 8;

        // 받는 상자에 미리 심는 Egg: 가득, 그리고 자리 셋을 남긴 수. 자리 셋에는 날 4 의 자리 0~2 (Minnow 셋) 가 든다.
        private const int ThreeShortOfCapacity = PlayModeTestHelpers.CrateCapacity - 3;
        private const int MinnowsThatFit = 3;

        // 출하 상자의 Catnip 하나 (25).
        private const int BinCatnipCount = 1;

        // 정산의 글자.
        private const string WagesLabel = "Wages";
        private const string BroughtLabel = "Workers brought";
        private const string FishCaughtLabel = "Fish caught";
        private const string ForagedLabel = "Foraged";
        private const string ShippedLine = "Shipped: 1";
        private const string EarnedLine = "Earned: 25";
        private const string EightBroughtLine = "Workers brought: 8";
        private const string ThreeBroughtLine = "Workers brought: 3";
        private const string GatherWageLine = "Wages: 40";
        private const string WaterWageLine = "Wages: 30";
        private const string OneSkippedLine = "Skipped (no coins): 1";
        private const char LineBreak = '\n';

        // 집의 일꾼 게시판 앞에 서는 칸. Farm 의 흙 한 칸.
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);
        private readonly Vector2Int _soil = new Vector2Int(5, 10);

        [UnityTest]
        public IEnumerator Sleep_WithGatherWorker_PutsThatDaysHaulInCrateAndPaysOnce()
        {
            yield return LoadGather(ThirdDay, Coins(SeededCoins), KkamiGather());

            yield return Sleep();

            Assert.AreEqual(FourthDay, Cycle.Day, "전제: 날이 넘어갔다");
            Assert.AreEqual(DayFourMinnows, Work.CountInCrate(PlayModeTestHelpers.MinnowItemId), "Minnow");
            Assert.AreEqual(DayFourCarp, Work.CountInCrate(PlayModeTestHelpers.CarpItemId), "Carp");
            Assert.AreEqual(DayFourClover, Work.CountInCrate(PlayModeTestHelpers.CloverItemId), "Clover");

            // 합이 셋의 합과 같으므로 다른 아이템은 없다.
            Assert.AreEqual(0, Work.CountInCrate(PlayModeTestHelpers.DandelionItemId), "그날 나지 않은 Dandelion 이 들었다");
            Assert.AreEqual(DayFourTotal, Work.CrateCount, "받는 상자의 합");

            // 아이템마다가 아니라 하루에 한 번이다.
            Assert.AreEqual(CoinsAfterOneWage, Economy.Coins, "일당이 한 번 나가야 한다");
        }

        [UnityTest]
        public IEnumerator Sleep_TwoNights_AddsEachDaysOwnHaul()
        {
            yield return LoadGather(ThirdDay, Coins(SeededCoins), KkamiGather());

            yield return Sleep();
            yield return Sleep();

            // 둘째 아침에는 그날(날 5)의 것이 더해진다. 같은 하루치가 두 번 들지 않는다.
            Assert.AreEqual(TwoDaysMinnows, Work.CountInCrate(PlayModeTestHelpers.MinnowItemId), "Minnow");
            Assert.AreEqual(TwoDaysCarp, Work.CountInCrate(PlayModeTestHelpers.CarpItemId), "Carp");
            Assert.AreEqual(TwoDaysClover, Work.CountInCrate(PlayModeTestHelpers.CloverItemId), "Clover");
            Assert.AreEqual(TwoDaysDandelions, Work.CountInCrate(PlayModeTestHelpers.DandelionItemId), "Dandelion");
            Assert.AreEqual(TwoDaysTotal, Work.CrateCount, "받는 상자의 합");
            Assert.AreEqual(CoinsAfterTwoWages, Economy.Coins, "이틀치 일당이 나가야 한다");
        }

        [UnityTest]
        public IEnumerator Sleep_WithGatherWorker_LeavesBagFishingAndForageSectionsAlone()
        {
            // 대조: 일꾼 없이 같은 날을 넘긴 저장.
            yield return LoadGather(ThirdDay, Coins(SeededCoins), null);
            yield return Sleep();
            // 날 넘김이 이미 같은 내용을 써 두었으면 SaveNow 는 false 다 (파일을 새로 쓴 때만 true). 파일의 내용은 어느 쪽이든 지금 상태다.
            Saver.SaveNow();
            string fishingWithout = ReadSection(FishingSectionId);
            string forageWithout = ReadSection(ForageSectionId);
            Assert.IsNotNull(fishingWithout, "디스크의 세이브에 낚시의 섹션이 없다");
            Assert.IsNotNull(forageWithout, "디스크의 세이브에 채집의 섹션이 없다");

            yield return LoadGather(ThirdDay, Coins(SeededCoins), KkamiGather());
            string[] bag = SnapshotBag();
            yield return Sleep();
            Assert.AreEqual(DayFourTotal, Work.CrateCount, "전제: 일꾼이 일했다");

            // 일꾼의 것은 받는 상자로만 간다. 플레이어의 가방, 오늘 잡은 수, 주운 자리는 그대로다.
            AssertBagUnchanged(bag, "채집 일꾼이 가방을 바꿨다");
            Saver.SaveNow();
            Assert.AreEqual(fishingWithout, ReadSection(FishingSectionId), "채집 일꾼이 낚시의 기록을 바꿨다");
            Assert.AreEqual(forageWithout, ReadSection(ForageSectionId), "채집 일꾼이 채집의 기록을 바꿨다");
        }

        [UnityTest]
        public IEnumerator Sleep_CrateFull_GatherRestsUnpaid()
        {
            // 물 일꾼도 함께 둔다. 밭이 비어 물 줄 것이 없으니 일당 없이 쉰다.
            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                ThirdDay,
                null,
                Coins(SeededCoins),
                null,
                PlayModeTestHelpers.WorkJson(
                    new[]
                    {
                        PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, NabiId, 0, 0),
                        PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.GatherJobId, KkamiId, 0, 0),
                    },
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, PlayModeTestHelpers.CrateCapacity)),
                FarmSectionId,
                PlayModeTestHelpers.FarmJson(0));

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            // 넣을 자리가 없으면 쉰다. 일당도 기록도 없다.
            Assert.AreEqual(SeededCoins, Economy.Coins, "쉬었는데 일당이 나갔다");
            Assert.AreEqual(PlayModeTestHelpers.CrateCapacity, Work.CrateCount, "가득 찬 상자의 수가 바뀌었다");
            Assert.AreEqual(WorkStatus.BoxFull, Work.GetStatus(GatherJob));

            // 받는 상자를 쓰지 않는 일은 상자가 가득 차도 여느 쉬는 날이다.
            Assert.AreEqual(WorkStatus.DayOff, Work.GetStatus(WaterJob));
            StringAssert.DoesNotContain(WagesLabel, body);
            StringAssert.DoesNotContain(BroughtLabel, body);
        }

        [UnityTest]
        public IEnumerator Sleep_CrateAlmostFull_AddsFirstSlotsOnlyAndPaysFullWage()
        {
            yield return LoadGather(
                ThirdDay,
                Coins(SeededCoins),
                KkamiGather(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, ThreeShortOfCapacity)));

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            // 앞의 자리부터 들어가는 만큼만 넣는다. 넘친 것은 버려지고 일당은 전액이다.
            Assert.AreEqual(MinnowsThatFit, Work.CountInCrate(PlayModeTestHelpers.MinnowItemId), "Minnow");
            Assert.AreEqual(0, Work.CountInCrate(PlayModeTestHelpers.CarpItemId), "자리가 없는데 Carp 가 들었다");
            Assert.AreEqual(0, Work.CountInCrate(PlayModeTestHelpers.CloverItemId), "자리가 없는데 Clover 가 들었다");
            Assert.AreEqual(PlayModeTestHelpers.CrateCapacity, Work.CrateCount, "받는 상자의 합");
            Assert.AreEqual(CoinsAfterOneWage, Economy.Coins, "일당은 전액이다");
            StringAssert.Contains(ThreeBroughtLine, body);

            // 일하면서 상자를 가득 채운 날은 일한 날이다. 상자가 가득 찼다는 상태는 쉰 일에만 붙는다.
            Assert.AreEqual(WorkStatus.Worked, Work.GetStatus(GatherJob));
        }

        [UnityTest]
        public IEnumerator Sleep_IntoFirstWinterDay_BringsTheNewSeasonsHaul()
        {
            yield return LoadGather(LastAutumnDay, Coins(SeededCoins), KkamiGather());

            yield return Sleep();

            // 계절은 새 날의 것이다. 옛 날짜로 읽으면 가을의 표라 Smelt 가 나오지 않는다.
            Assert.AreEqual(PlayModeTestHelpers.FirstWinterDay, Cycle.Day, "전제: 겨울의 첫날이 됐다");
            Assert.AreEqual(FirstWinterSmelt, Work.CountInCrate(PlayModeTestHelpers.SmeltItemId), "Smelt");
            Assert.AreEqual(FirstWinterPinecones, Work.CountInCrate(PlayModeTestHelpers.PineconeItemId), "Pinecone");
            Assert.AreEqual(FirstWinterMushrooms, Work.CountInCrate(PlayModeTestHelpers.MushroomItemId), "Mushroom");
            Assert.AreEqual(0, Work.CountInCrate(PlayModeTestHelpers.MinnowItemId), "겨울인데 Minnow 가 들었다");
            Assert.AreEqual(0, Work.CountInCrate(PlayModeTestHelpers.TroutItemId), "그날 나지 않은 Trout 가 들었다");
            Assert.AreEqual(0, Work.CountInCrate(PlayModeTestHelpers.CarpItemId), "겨울인데 Carp 가 들었다");
            Assert.AreEqual(0, Work.CountInCrate(PlayModeTestHelpers.AcornItemId), "겨울인데 Acorn 이 들었다");
            Assert.AreEqual(FirstWinterTotal, Work.CrateCount, "받는 상자의 합");
            Assert.AreEqual(CoinsAfterOneWage, Economy.Coins);
        }

        [UnityTest]
        public IEnumerator Sleep_NextSummary_HasNoFishCaughtOrForagedLines()
        {
            yield return LoadGather(ThirdDay, Coins(SeededCoins), KkamiGather());
            yield return Sleep();
            Assert.AreEqual(DayFourTotal, Work.CrateCount, "전제: 일꾼이 날 4 의 아침에 일했다");

            // 날 4 의 정산: 일꾼의 것은 플레이어가 잡고 주운 수에 들어가지 않는다.
            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            StringAssert.DoesNotContain(FishCaughtLabel, body);
            StringAssert.DoesNotContain(ForagedLabel, body);
        }

        [UnityTest]
        public IEnumerator Sleep_Summary_ListsWorkersBroughtAfterEarnedAndBeforeWages()
        {
            yield return LoadGather(
                ThirdDay,
                PlayModeTestHelpers.EconomyJson(SeededCoins, PlayModeTestHelpers.SlotJson(CatnipCropId, BinCatnipCount)),
                KkamiGather());

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            // 출하, 수입, 일꾼이 가져온 것, 일당이 이 순서로 이어진 네 줄이다.
            string[] lines = body.Split(LineBreak);
            int shippedLine = Array.IndexOf(lines, ShippedLine);
            Assert.GreaterOrEqual(shippedLine, 0, "정산에 출하의 줄이 없다: " + body);
            Assert.Less(shippedLine + 3, lines.Length, "출하의 줄 뒤에 세 줄이 없다: " + body);
            Assert.AreEqual(EarnedLine, lines[shippedLine + 1], "출하의 줄 다음 줄: " + body);
            Assert.AreEqual(EightBroughtLine, lines[shippedLine + 2], "수입의 줄 다음 줄: " + body);
            Assert.AreEqual(GatherWageLine, lines[shippedLine + 3], "일꾼이 가져온 것의 줄 다음 줄: " + body);
        }

        [UnityTest]
        public IEnumerator Sleep_CoinsForTheFirstJobOnly_EarlierJobIsPaidFirst()
        {
            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                ThirdDay,
                null,
                Coins(CoinsForWaterOnly),
                null,
                PlayModeTestHelpers.WorkJson(new[]
                {
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, NabiId, 0, 0),
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.GatherJobId, KkamiId, 0, 0),
                }),
                FarmSectionId,
                PlayModeTestHelpers.FarmJson(0, PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CatnipCropId, 0, 0)));

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            // 일의 순서대로 받는다. 거꾸로 돌면 뒤의 일(40)이 먼저 받아 재화가 10 이 되고 물은 쉰다.
            Assert.IsTrue(PlotAt(FarmRegionId, _soil).IsWatered, "앞의 일이 먼저 받지 못했다");
            Assert.AreEqual(CoinsAfterWaterWage, Economy.Coins);
            Assert.AreEqual(WorkStatus.Worked, Work.GetStatus(WaterJob));
            Assert.AreEqual(WorkStatus.Unpaid, Work.GetStatus(GatherJob));
            Assert.AreEqual(0, Work.CrateCount, "일당을 못 낸 일꾼이 가져온 것이 있다");
            StringAssert.Contains(WaterWageLine, body);
            StringAssert.Contains(OneSkippedLine, body);
        }

        // [정지] 로 그날 10:00, 집의 게시판 앞에서 시작한다. 시작 가방, 주민 셋 다 문턱의 호감도. workJson 이 null 이면 일꾼이 없다.
        private IEnumerator LoadGather(int day, string economyJson, string workJson)
        {
            yield return LoadWork(true, PlayModeTestHelpers.HomeRegionId, _boardFront, day, null, economyJson, null, workJson);
        }

        // 출하 상자가 빈 "economy" 섹션.
        private static string Coins(int coins)
        {
            return PlayModeTestHelpers.EconomyJson(coins);
        }

        // Kkami 가 낚시와 채집을 맡은 "work" 섹션. 받는 상자의 항목은 SlotJson 으로 준다.
        private static string KkamiGather(params string[] crateEntryJsons)
        {
            return PlayModeTestHelpers.WorkJson(
                new[] { PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.GatherJobId, KkamiId, 0, 0) },
                crateEntryJsons);
        }

        private string ReadSection(string sectionId)
        {
            return PlayModeTestHelpers.ReadSection(SaveDirectory, sectionId);
        }
    }
}
