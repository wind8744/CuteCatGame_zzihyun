using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 동물 돌보기를 맡은 일꾼의 하루치를 Game 씬에서 확인한다: 새 날의 아침에 동물마다 어제의 돌봄이 낸 산출물을 받는 상자로 옮기고 오늘 돌본 것으로 적는다.
    /// 축사가 되살아나기 전에는 맡길 수 없고 일하지도 않는다. 받는 상자가 가득 차면 쉬고 (일당 없음), 자리가 일부만 남으면 앞의 동물부터 거둔다.
    /// 일꾼이 거둔 것은 플레이어가 주운 수에 들어가지 않는다. 재화가 모자라면 앞의 일이 먼저 받는다.
    /// 전부 [정지] 다. 저장을 심어 집의 게시판 앞에서 시작하고, 날은 강제 취침으로 넘긴다.
    /// </summary>
    public sealed class WorkRanchTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string FarmSectionId = "farm";
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";
        private const string CatnipCropId = "Catnip";

        // 일의 번호 (창의 줄)와 주민의 열.
        private const int WaterJob = 0;
        private const int RanchJob = 1;
        private const int MochiColumn = 0;
        private const int NabiColumn = 1;
        private const int KkamiColumn = 2;

        // 동물의 번호. 앞의 둘이 닭 (Egg), 셋째가 소 (Milk) 다.
        private const int FirstAnimal = 0;
        private const int AnimalCount = 3;

        // 축사를 되살린 날, 심는 날, 그 다음 날. 돌본 적이 없으면 0 이다.
        private const int FirstDay = 1;
        private const int ThirdDay = 3;
        private const int FourthDay = 4;
        private const int NeverTended = 0;

        // 재화. 일당(동물 돌보기 60, 물 주기 30)을 손으로 뺀 값이다.
        private const int SeededCoins = 100;
        private const int CoinsAfterOneWage = 40;
        private const int CoinsForTwoDays = 200;
        private const int CoinsAfterTwoWages = 80;
        private const int CoinsForWaterOnly = 50;
        private const int CoinsAfterWaterWage = 20;

        // 받는 상자. 하루에 동물마다 하나: Egg 둘과 Milk 하나.
        private const int EggsPerDay = 2;
        private const int MilkPerDay = 1;
        private const int ProductsPerDay = 3;
        private const int OneShortOfCapacity = PlayModeTestHelpers.CrateCapacity - 1;

        // 창과 정산의 글자.
        private const string NoBarnText = "No barn";
        private const string BoxFullText = "Box full";
        private const string WagesLabel = "Wages";
        private const string SkippedLabel = "Skipped";
        private const string CollectedLabel = "Collected";
        private const string ThreeBroughtLine = "Workers brought: 3";
        private const string BroughtLabel = "Workers brought";
        private const string WaterWageLine = "Wages: 30";
        private const string OneSkippedLine = "Skipped (no coins): 1";

        // 집의 일꾼 게시판 앞에 서는 칸. Farm 의 흙 한 칸.
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);
        private readonly Vector2Int _soil = new Vector2Int(5, 10);

        [UnityTest]
        public IEnumerator Sleep_WithRanchWorker_TendsEveryAnimalAndPaysOnce()
        {
            yield return LoadRanchWork(Coins(SeededCoins), Animals(NeverTended), MochiRanch());

            yield return Sleep();

            Assert.AreEqual(FourthDay, Cycle.Day, "전제: 날이 넘어갔다");
            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsTrue(Ranch.IsTendedToday(i), "목장 일꾼이 있는데 아침에 돌봐지지 않았다: " + Text(i));

                // 어제 돌본 적이 없어 거둘 것이 없었고, 오늘의 돌봄은 내일 낸다.
                Assert.IsFalse(Ranch.HasProduct(i), "돌본 날 아침에 산출물이 놓여 있다: " + Text(i));
            }

            // 동물마다가 아니라 하루에 한 번이다.
            Assert.AreEqual(CoinsAfterOneWage, Economy.Coins, "일당이 한 번 나가야 한다");
            Assert.AreEqual(0, Work.CrateCount, "거둘 것이 없었는데 받는 상자에 든 것이 있다");
        }

        [UnityTest]
        public IEnumerator Sleep_TwoNights_MovesYesterdaysProductsToCrate()
        {
            yield return LoadRanchWork(Coins(CoinsForTwoDays), Animals(NeverTended), MochiRanch());

            yield return SleepToSummary();
            string firstBody = SummaryPanel.BodyText;
            yield return DismissSummary();
            yield return SleepToSummary();
            string secondBody = SummaryPanel.BodyText;
            yield return DismissSummary();

            // 첫 아침에는 돌보기만 했고, 둘째 아침에 그 돌봄이 낸 것을 거둬 상자로 옮겼다.
            Assert.AreEqual(EggsPerDay, Work.CountInCrate(PlayModeTestHelpers.EggItemId), "받는 상자의 Egg");
            Assert.AreEqual(MilkPerDay, Work.CountInCrate(PlayModeTestHelpers.MilkItemId), "받는 상자의 Milk");
            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsFalse(Ranch.HasProduct(i), "일꾼이 거뒀는데 땅에 산출물이 남았다: " + Text(i));
                Assert.IsTrue(Ranch.IsTendedToday(i), "둘째 아침에 돌봐지지 않았다: " + Text(i));
            }

            Assert.AreEqual(CoinsAfterTwoWages, Economy.Coins, "이틀치 일당이 나가야 한다");
            StringAssert.DoesNotContain(BroughtLabel, firstBody);
            StringAssert.Contains(ThreeBroughtLine, secondBody);
        }

        [UnityTest]
        public IEnumerator Sleep_AnimalsTendedByHandYesterday_WorkerCollectsThoseProducts()
        {
            yield return LoadRanchWork(Coins(SeededCoins), Animals(ThirdDay), MochiRanch());

            yield return Sleep();

            // 어제 손으로 돌본 것이 낸 산출물을 일꾼이 거둔다.
            Assert.AreEqual(ProductsPerDay, Work.CrateCount, "받는 상자의 합");
            Assert.AreEqual(CoinsAfterOneWage, Economy.Coins);
        }

        [UnityTest]
        public IEnumerator Sleep_BarnNotRestored_NoWageAndNoBarnStatus()
        {
            // 의뢰를 심지 않는다: 축사가 닫혀 있다.
            yield return LoadWork(
                true, PlayModeTestHelpers.HomeRegionId, _boardFront, ThirdDay, null, Coins(SeededCoins), null, MochiRanch());

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            Assert.AreEqual(FourthDay, Cycle.Day, "전제: 날이 넘어갔다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "축사가 닫혀 있는데 일당이 나갔다");
            Assert.AreEqual(WorkStatus.NoBarn, Work.GetStatus(RanchJob));
            Assert.AreEqual(0, Work.CrateCount, "축사가 닫혀 있는데 받는 상자에 든 것이 있다");
            StringAssert.DoesNotContain(WagesLabel, body);
            StringAssert.DoesNotContain(SkippedLabel, body);
        }

        [UnityTest]
        public IEnumerator Window_BarnNotRestored_DisablesRanchRowAndIgnoresAssign()
        {
            // 의뢰도 배정도 없다.
            yield return LoadWork(true, PlayModeTestHelpers.HomeRegionId, _boardFront, ThirdDay, null, null, null, null);
            yield return OpenWorkBoard();

            for (int column = MochiColumn; column <= KkamiColumn; column++)
            {
                Assert.IsFalse(WorkWindow.IsCellEnabled(RanchJob, column), "축사가 닫혀 있는데 버튼이 켜져 있다: " + Text(column));
                Assert.IsTrue(WorkWindow.IsCellEnabled(WaterJob, column), "다른 일의 버튼까지 꺼졌다: " + Text(column));
            }

            Assert.AreEqual(NoBarnText, WorkWindow.GetStatusText(RanchJob));

            // 꺼진 버튼의 요청이 와도 주인이 다시 본다.
            RequestAssign(RanchJob, MochiColumn);
            Assert.AreEqual(string.Empty, Work.GetWorkerId(RanchJob), "닫힌 축사의 일이 맡겨졌다");

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Sleep_CrateFull_RanchRestsUnpaidAndProductStaysOnGround()
        {
            yield return LoadRanchWork(
                Coins(SeededCoins),
                Animals(ThirdDay),
                MochiRanch(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, PlayModeTestHelpers.CrateCapacity)));

            yield return Sleep();

            // 거둘 자리가 없으면 통째로 쉰다. 일당도 없고 돌보지도 않는다. 어제의 것은 땅에 남는다.
            Assert.AreEqual(SeededCoins, Economy.Coins, "쉬었는데 일당이 나갔다");
            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsTrue(Ranch.HasProduct(i), "거두지 못한 산출물이 사라졌다: " + Text(i));
                Assert.IsFalse(Ranch.IsTendedToday(i), "쉰 날에 돌봐졌다: " + Text(i));
            }

            Assert.AreEqual(PlayModeTestHelpers.CrateCapacity, Work.CrateCount, "가득 찬 상자의 수가 바뀌었다");
            Assert.AreEqual(WorkStatus.BoxFull, Work.GetStatus(RanchJob));
            yield return OpenWorkBoard();
            Assert.AreEqual(BoxFullText, WorkWindow.GetStatusText(RanchJob));
            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Sleep_CrateRoomForOne_TakesFirstAnimalsProductAndTendsAll()
        {
            yield return LoadRanchWork(
                Coins(SeededCoins),
                Animals(ThirdDay),
                MochiRanch(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, OneShortOfCapacity)));

            yield return Sleep();

            // 앞의 동물부터 들어가는 만큼만 거둔다. 못 거둔 것은 땅에 남는다. 돌봄은 셋 다고 일당은 전액이다.
            Assert.AreEqual(1, Work.CountInCrate(PlayModeTestHelpers.EggItemId), "받는 상자의 Egg");
            Assert.AreEqual(0, Work.CountInCrate(PlayModeTestHelpers.MilkItemId), "받는 상자의 Milk");
            Assert.AreEqual(PlayModeTestHelpers.CrateCapacity, Work.CrateCount, "받는 상자의 합");
            Assert.IsFalse(Ranch.HasProduct(FirstAnimal), "거둔 동물의 산출물이 땅에 남았다");
            for (int i = FirstAnimal + 1; i < AnimalCount; i++)
            {
                Assert.IsTrue(Ranch.HasProduct(i), "자리가 없어 못 거둔 산출물이 사라졌다: " + Text(i));
            }

            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsTrue(Ranch.IsTendedToday(i), "돌봐지지 않은 동물이 있다: " + Text(i));
            }

            Assert.AreEqual(CoinsAfterOneWage, Economy.Coins, "일당은 전액이다");

            // 일하면서 상자를 가득 채운 날은 일한 날이다. 상자가 가득 찼다는 상태는 쉰 일에만 붙는다.
            Assert.AreEqual(WorkStatus.Worked, Work.GetStatus(RanchJob));
        }

        [UnityTest]
        public IEnumerator Sleep_AfterWorkerCollected_SummaryHasNoCollectedLine()
        {
            yield return LoadRanchWork(Coins(CoinsForTwoDays), Animals(ThirdDay), MochiRanch());

            yield return Sleep();
            Assert.AreEqual(FourthDay, Cycle.Day, "전제: 날이 넘어갔다");
            Assert.AreEqual(ProductsPerDay, Work.CrateCount, "전제: 일꾼이 거뒀다");
            Assert.AreEqual(0, Ranch.CollectedToday, "일꾼이 거둔 것이 플레이어가 주운 수에 들어갔다");

            // 날 4 의 정산: 플레이어가 주운 것이 없다.
            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            StringAssert.DoesNotContain(CollectedLabel, body);
        }

        [UnityTest]
        public IEnumerator Assign_ResidentFromWaterToRanch_MovesAndRepaintsBothRows()
        {
            yield return LoadRanchWork(
                null,
                Animals(NeverTended),
                PlayModeTestHelpers.WorkJson(
                    new[] { PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, NabiId, 0, 0) }));
            yield return OpenWorkBoard();
            Assert.IsTrue(WorkWindow.IsCellAssigned(WaterJob, NabiColumn), "전제: 물 주기의 줄에 맡은 색이 있다");

            ClickCell(RanchJob, NabiColumn);

            // 한 주민은 많아야 한 일이다. 하던 일은 비고 두 줄이 함께 다시 그려진다.
            Assert.AreEqual(string.Empty, Work.GetWorkerId(WaterJob), "옮긴 주민이 앞의 일에도 남았다");
            Assert.AreEqual(NabiId, Work.GetWorkerId(RanchJob), "새 일이 맡겨지지 않았다");
            Assert.IsFalse(WorkWindow.IsCellAssigned(WaterJob, NabiColumn), "비운 줄에 맡은 색이 남았다");
            Assert.IsTrue(WorkWindow.IsCellAssigned(RanchJob, NabiColumn), "새 줄에 맡은 색이 없다");

            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Sleep_CoinsForWaterOnly_WaterWorksAndRanchIsUnpaid()
        {
            yield return LoadRanchWork(
                Coins(CoinsForWaterOnly),
                Animals(NeverTended),
                PlayModeTestHelpers.WorkJson(new[]
                {
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.WaterJobId, NabiId, 0, 0),
                    PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.RanchJobId, MochiId, 0, 0),
                }),
                FarmSectionId,
                PlayModeTestHelpers.FarmJson(0, PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CatnipCropId, 0, 0)));

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            // 앞의 일이 먼저 받는다. 남은 재화로는 뒤의 일당을 못 낸다. 빚은 없고 배정은 그대로다.
            Assert.IsTrue(PlotAt(FarmRegionId, _soil).IsWatered, "물 일꾼이 일하지 않았다");
            Assert.AreEqual(CoinsAfterWaterWage, Economy.Coins);
            Assert.AreEqual(WorkStatus.Worked, Work.GetStatus(WaterJob));
            Assert.AreEqual(WorkStatus.Unpaid, Work.GetStatus(RanchJob));
            Assert.AreEqual(MochiId, Work.GetWorkerId(RanchJob), "돈이 모자란 날에 배정이 풀렸다");
            for (int i = 0; i < AnimalCount; i++)
            {
                Assert.IsFalse(Ranch.IsTendedToday(i), "일당을 못 냈는데 돌봐졌다: " + Text(i));
            }

            StringAssert.Contains(WaterWageLine, body);
            StringAssert.Contains(OneSkippedLine, body);
        }

        // [정지] 로 날 3 10:00, 집의 게시판 앞에서 시작한다. 축사는 날 1 에 되살렸다. 시작 가방, 주민 셋 다 문턱의 호감도. economyJson 이 null 이면 재화 100 이다.
        private IEnumerator LoadRanchWork(string economyJson, string ranchJson, string workJson, params string[] extra)
        {
            var sections = new List<string>
            {
                QuestSectionId,
                PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                RanchSectionId,
                ranchJson,
            };
            if (extra != null)
            {
                sections.AddRange(extra);
            }

            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                ThirdDay,
                null,
                economyJson,
                null,
                workJson,
                sections.ToArray());
        }

        // 출하 상자가 빈 "economy" 섹션.
        private static string Coins(int coins)
        {
            return PlayModeTestHelpers.EconomyJson(coins);
        }

        // 동물 셋을 전부 그날 돌본 "ranch" 섹션. 놓인 것도 주운 것도 없다. 0 이면 돌본 적 없는 장부다.
        private static string Animals(int tendedDay)
        {
            return PlayModeTestHelpers.RanchJson(
                PlayModeTestHelpers.RanchAnimalJson(tendedDay, 0, 0),
                PlayModeTestHelpers.RanchAnimalJson(tendedDay, 0, 0),
                PlayModeTestHelpers.RanchAnimalJson(tendedDay, 0, 0));
        }

        // Mochi 가 동물 돌보기를 맡은 "work" 섹션. 받는 상자의 항목은 SlotJson 으로 준다.
        private static string MochiRanch(params string[] crateEntryJsons)
        {
            return PlayModeTestHelpers.WorkJson(
                new[] { PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.RanchJobId, MochiId, 0, 0) },
                crateEntryJsons);
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
