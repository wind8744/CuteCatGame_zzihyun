using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 공방을 맡은 일꾼의 하루치를 Game 씬에서 확인한다 (M11b S12): 목장 일꾼이 그 아침에 가져온 재료를 바로 칸에 넣고, 어제 넣은 것을 상자로 꺼낸다 (설계 §2.7 의 표).
    /// 며칠을 자든 꺼 두든 건너뛰든 장부와 상자와 재화가 같고, 할 일이 없거나 상자가 가득 찼거나 공방이 없으면 일당이 나가지 않는다.
    /// 정산 (S18): "일꾼이 가져온 것" 은 그 아침에 받는 상자에 실제로 늘어난 수고, "공방에서 기다리는 것" 은 일꾼의 몫이 끝난 뒤 설비에 남아 손을 기다리는 수다 (0 이면 줄이 없다).
    /// 어느 쪽이 아침의 이벤트를 먼저 듣든 같다. 하루치는 그 아침의 저장에 함께 실린다.
    /// 배정은 저장으로 심는다 (창에서 맡기는 길은 WorkAutoFillTests 와 WorkBoardTests 가 본다). 전부 [정지] 다.
    /// </summary>
    public sealed class WorkAtelierTests : SceneTestBase
    {
        private const string QuestSectionId = "quest";
        private const string RanchSectionId = "ranch";
        private const string EconomySectionId = "economy";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";

        // 일의 번호 (하루치의 순서다. 창의 줄은 채우는 순서라 다르다).
        private const int RanchJob = 1;
        private const int AtelierJob = 3;
        private const int MochiColumn = 0;
        private const int NabiColumn = 1;

        // 설비의 번호.
        private const int CheeseVat = 0;
        private const int PickleJar = 1;

        private const int FirstLevel = 1;
        private const int MaxLevel = 2;
        private const int FirstLevelSlots = 2;

        // 축사를 되살린 날, 심는 날, 그 다음 날.
        private const int FirstDay = 1;
        private const int StartDay = 3;
        private const int NextDay = 4;

        // 재화. 하루의 일당은 목장 60 + 공방 50 이다.
        private const int SeededCoins = 1000;
        private const int AtelierWage = 50;
        private const int WagesPerDay = 110;
        private const int CoinsForRanchOnly = 100;
        private const int CoinsAfterRanchWage = 40;

        private const string BroughtPrefix = "Workers brought: ";

        // 빈 공방에 목장·공방 일꾼을 둔 채 비운 사흘 동안 상자에 늘어나는 수 (아침마다 0, 3, 3).
        private const int AwayCrateGain = 6;
        private const string WagesPrefix = "Wages: ";
        private const string WagesLabel = "Wages";
        private const string SkippedPrefix = "Skipped (no coins): ";
        private const string SkippedLabel = "Skipped";
        private const string ReadyPrefix = "Waiting at the workshop: ";

        private const string AwayFileNamePrefix = "m11b-s12-away-";
        private const string MorningFileNamePrefix = "m11b-s12-morning-";
        private const string WindowFileNamePrefix = "m11b-s12-window-";
        private const string PngExtension = ".png";

        private static readonly string[] s_settledSections =
        {
            PlayModeTestHelpers.AtelierSectionId, PlayModeTestHelpers.WorkSectionId, RanchSectionId, EconomySectionId,
        };

        // 집의 일꾼 게시판 앞에 서는 칸. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _boardFront = new Vector2Int(4, 5);

        // 목장에서 치즈 통의 왼쪽 칸.
        private readonly Vector2Int _besideStations = new Vector2Int(11, 5);

        [UnityTest]
        public IEnumerator Sleep_ThreeMorningsWithRanchWorker_MatchesTheDesignTable()
        {
            yield return LoadShift(SeededCoins, EmptyAtelier(), RanchAndAtelier());
            int[] cheeseAfter = { 0, 1, 2 };
            int[] pickledAfter = { 0, 2, 4 };

            // 정산의 "기다리는 것": 일꾼이 다 된 것을 전부 상자로 꺼내 가므로 손을 기다리는 것이 없다.
            int[] readyThatMorning = { 0, 0, 0 };

            // 정산의 "가져온 것": 그 아침에 상자에 실제로 늘어난 수. 첫 아침은 목장의 셋이 그대로 칸에 들어가 늘어난 것이 없고,
            // 그 뒤로는 목장의 셋이 칸에 들어가고 어제 넣은 셋이 가공품으로 나온다.
            int[] broughtThatMorning = { 0, 3, 3 };

            for (int morning = 0; morning < cheeseAfter.Length; morning++)
            {
                string where = "아침 " + Text(morning + 1);
                yield return SleepToSummary();
                string body = SummaryPanel.BodyText;
                yield return DismissSummary();

                Assert.AreEqual(StartDay + morning + 1, Cycle.Day, "전제: 날짜, " + where);
                Assert.AreEqual(cheeseAfter[morning], Work.CountInCrate(PlayModeTestHelpers.CheeseItemId), "상자의 치즈, " + where);
                Assert.AreEqual(pickledAfter[morning], Work.CountInCrate(PlayModeTestHelpers.PickledEggItemId), "상자의 절임 달걀, " + where);
                Assert.AreEqual(cheeseAfter[morning] + pickledAfter[morning], Work.CrateCount, "그 아침의 재료는 그 아침에 칸에 든다, " + where);

                // 우유 하나와 달걀 둘이 만드는 중이다.
                Assert.AreEqual(FirstLevelSlots - 1, Atelier.CountFree(CheeseVat), "치즈 통의 빈 칸, " + where);
                Assert.AreEqual(0, Atelier.CountFree(PickleJar), "절임 항아리의 빈 칸, " + where);
                Assert.AreEqual(0, Atelier.CountReady(CheeseVat) + Atelier.CountReady(PickleJar), "셋 다 만드는 중이다, " + where);
                Assert.AreEqual(SeededCoins - WagesPerDay * (morning + 1), Economy.Coins, "일당, " + where);
                Assert.AreEqual(WorkStatus.Worked, Work.GetStatus(AtelierJob), where);

                // 일꾼의 줄은 늘지 않는다: 가져온 것과 일당에 합친다.
                if (broughtThatMorning[morning] == 0)
                {
                    StringAssert.DoesNotContain(BroughtPrefix, body, where);
                }
                else
                {
                    StringAssert.Contains(BroughtPrefix + Text(broughtThatMorning[morning]), body, where);
                }

                StringAssert.Contains(WagesPrefix + Text(WagesPerDay), body, where);
                if (readyThatMorning[morning] == 0)
                {
                    StringAssert.DoesNotContain(ReadyPrefix, body, where);
                }
                else
                {
                    StringAssert.Contains(ReadyPrefix + Text(readyThatMorning[morning]), body, where);
                }
            }
        }

        // 떠나기 전에 손으로 넣어 둔 치즈 하나와 만드는 중인 것까지 심는다. 어느 길로 며칠을 지나도 네 섹션이 글자까지 같다.
        [UnityTest]
        public IEnumerator DaysPassing_AsleepAwayOrSkipped_SettleTheSame([Values(1, 2, 3)] int days)
        {
            string atelier = PlayModeTestHelpers.AtelierJson(
                FirstLevel, Cheese(StartDay), Cheese(NextDay), Pickled(NextDay));

            yield return LoadShift(SeededCoins, atelier, RanchAndAtelier());
            for (int night = 0; night < days; night++)
            {
                yield return Sleep();
            }

            Assert.AreEqual(StartDay + days, Cycle.Day, "전제: 잔 길의 날짜");
            Assert.AreEqual(SeededCoins - WagesPerDay * days, Economy.Coins, "잔 길의 일당");
            string[] slept = SaveAndReadSettledSections();

            yield return LoadShift(SeededCoins, atelier, RanchAndAtelier());
            Now += days * (long)PlayModeTestHelpers.AwayDaySeconds;
            Cycle.Advance(0f);
            yield return WaitForAwaySummary();
            yield return DismissSummary();
            Assert.AreEqual(StartDay + days, Cycle.Day, "전제: 비운 길의 날짜");
            AssertSameSections(slept, SaveAndReadSettledSections(), "비운 길");

            yield return LoadShift(SeededCoins, atelier, RanchAndAtelier());
            Assert.IsTrue(Cycle.SkipAhead(days, false), "한가한데 날을 넘기지 못했다");
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "날을 넘긴 뒤 정산 패널이 열림");
            yield return DismissSummary();
            Assert.AreEqual(StartDay + days, Cycle.Day, "전제: 건너뛴 길의 날짜");
            AssertSameSections(slept, SaveAndReadSettledSections(), "건너뛴 길");
        }

        // 비운 사흘의 아침이 한 정산에 모인다 (S18): "가져온 것" 은 마지막 아침의 수도 아침마다의 줄도 아니고 그동안 상자에 늘어난 수 하나다 (0 + 3 + 3).
        [UnityTest]
        public IEnumerator Away_ThreeMorningsInOneSummary_BroughtIsWhatTheCrateGainedOverAll()
        {
            yield return LoadShift(SeededCoins, EmptyAtelier(), RanchAndAtelier());
            Assert.AreEqual(0, Work.CrateCount, "전제: 빈 상자");

            Now += PlayModeTestHelpers.MaxAwayDays * (long)PlayModeTestHelpers.AwayDaySeconds;
            Cycle.Advance(0f);
            yield return WaitForAwaySummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            Assert.AreEqual(StartDay + PlayModeTestHelpers.MaxAwayDays, Cycle.Day, "전제: 사흘이 지났다");
            Assert.AreEqual(AwayCrateGain, Work.CrateCount, "전제: 사흘 동안 상자에 늘어난 수");
            StringAssert.Contains(BroughtPrefix + Text(AwayCrateGain), body, "가져온 것이 그동안 상자에 늘어난 수가 아니다");
            Assert.AreEqual(
                body.IndexOf(BroughtPrefix, StringComparison.Ordinal), body.LastIndexOf(BroughtPrefix, StringComparison.Ordinal),
                "가져온 것의 줄이 둘이다");
            StringAssert.Contains(WagesPrefix + Text(WagesPerDay * PlayModeTestHelpers.MaxAwayDays), body, "일당은 사흘치가 합쳐진다");
            StringAssert.DoesNotContain(ReadyPrefix, body, "일꾼이 다 꺼내 갔는데 기다리는 것이 있다");
        }

        // 기준 B5.3: 같은 날에 같은 재료를 손으로 넣든 일꾼이 넣든 칸의 기록 (다 되는 날) 이 글자까지 같다.
        [UnityTest]
        public IEnumerator SameDay_LoadedByHandOrByWorker_BecomesReadyTheSameDay()
        {
            yield return LoadShift(SeededCoins, EmptyAtelier(), RanchAndAtelier());
            yield return Sleep();
            Assert.AreEqual(NextDay, Cycle.Day, "전제: 일꾼이 넣은 날");
            string byWorker = SaveAndReadSettledSections()[0];

            yield return LoadWork(
                true,
                PlayModeTestHelpers.RanchRegionId,
                _besideStations,
                NextDay,
                PlayModeTestHelpers.InventoryJson(
                    -1, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 1), PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.EggItemId, 2)),
                null,
                null,
                PlayModeTestHelpers.WorkJson(null),
                QuestSectionId,
                PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                PlayModeTestHelpers.AtelierSectionId,
                EmptyAtelier());
            Assert.IsTrue(Atelier.Use(CheeseVat), "손으로 우유를 넣지 못했다");
            Assert.IsTrue(Atelier.Use(PickleJar), "손으로 달걀을 넣지 못했다");
            Assert.IsTrue(Atelier.Use(PickleJar), "손으로 둘째 달걀을 넣지 못했다");

            Assert.AreEqual(byWorker, SaveAndReadSettledSections()[0]);
        }

        [UnityTest]
        public IEnumerator Sleep_NothingToDo_PaysNothing()
        {
            // 칸은 비어 있고 상자에 재료가 없다 (목장 일꾼이 없다).
            yield return LoadShift(SeededCoins, EmptyAtelier(), AtelierOnly());

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            Assert.AreEqual(NextDay, Cycle.Day, "전제: 날이 넘어갔다");
            Assert.AreEqual(SeededCoins, Economy.Coins, "할 일이 없었는데 일당이 나갔다");
            Assert.AreEqual(WorkStatus.NoRancher, Work.GetStatus(AtelierJob));
            StringAssert.DoesNotContain(WagesLabel, body);
            StringAssert.DoesNotContain(SkippedLabel, body);
        }

        [UnityTest]
        public IEnumerator Sleep_WithoutRanchWorker_TakesReadyOnceThenRests()
        {
            yield return LoadShift(SeededCoins, PlayModeTestHelpers.AtelierJson(FirstLevel, Cheese(StartDay), Pickled(NextDay)), AtelierOnly());

            yield return Sleep();
            Assert.AreEqual(1, Work.CountInCrate(PlayModeTestHelpers.CheeseItemId));
            Assert.AreEqual(1, Work.CountInCrate(PlayModeTestHelpers.PickledEggItemId));
            Assert.AreEqual(FirstLevelSlots, Atelier.CountFree(CheeseVat), "넣을 재료가 없는데 칸이 찼다");
            Assert.AreEqual(SeededCoins - AtelierWage, Economy.Coins);

            yield return Sleep();
            Assert.AreEqual(SeededCoins - AtelierWage, Economy.Coins, "재료가 없는 둘째 날에 일당이 나갔다");

            // 쉰 까닭을 알린다: 재료를 가져올 목장 일꾼이 없다.
            Assert.AreEqual(WorkStatus.NoRancher, Work.GetStatus(AtelierJob));
        }

        [UnityTest]
        public IEnumerator Sleep_CrateFull_RestsUnpaidAndKeepsTheSlots()
        {
            yield return LoadShift(
                SeededCoins,
                PlayModeTestHelpers.AtelierJson(FirstLevel, Cheese(StartDay), Cheese(StartDay)),
                AtelierOnly(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, PlayModeTestHelpers.CrateCapacity)));

            yield return Sleep();

            Assert.AreEqual(SeededCoins, Economy.Coins, "쉬었는데 일당이 나갔다");
            Assert.AreEqual(FirstLevelSlots, Atelier.CountReady(CheeseVat), "꺼내지 못한 치즈가 사라졌다");
            Assert.AreEqual(PlayModeTestHelpers.CrateCapacity, Work.CrateCount);
            Assert.AreEqual(WorkStatus.BoxFull, Work.GetStatus(AtelierJob));
        }

        [UnityTest]
        public IEnumerator Sleep_CoinsForRanchOnly_AtelierIsUnpaidAndUntouched()
        {
            yield return LoadShift(CoinsForRanchOnly, PlayModeTestHelpers.AtelierJson(FirstLevel, Cheese(StartDay)), RanchAndAtelier());

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            // 앞의 일이 먼저 받는다. 목장이 가져온 재료는 상자에 그대로 있고 칸도 그대로다. 배정은 풀리지 않는다.
            Assert.AreEqual(CoinsAfterRanchWage, Economy.Coins);
            Assert.AreEqual(WorkStatus.Unpaid, Work.GetStatus(AtelierJob));
            Assert.AreEqual(NabiId, Work.GetWorkerId(AtelierJob));
            Assert.AreEqual(1, Atelier.CountReady(CheeseVat));
            Assert.AreEqual(1, Work.CountInCrate(PlayModeTestHelpers.MilkItemId));
            Assert.AreEqual(2, Work.CountInCrate(PlayModeTestHelpers.EggItemId));
            StringAssert.Contains(SkippedPrefix + "1", body);
        }

        [UnityTest]
        public IEnumerator Atelier_NotBuilt_CannotBeAssignedAndNeverPays()
        {
            yield return LoadShift(SeededCoins, PlayModeTestHelpers.AtelierJson(0), AtelierOnly());
            Assert.AreEqual(WorkStatus.NoAtelier, Work.GetStatus(AtelierJob));

            yield return Sleep();
            Assert.AreEqual(SeededCoins, Economy.Coins, "공방이 없는데 일당이 나갔다");

            // 맡은 주민이 없을 때 창의 요청이 와도 주인이 거절한다. 지은 뒤에는 같은 요청이 통한다.
            yield return LoadShift(SeededCoins, PlayModeTestHelpers.AtelierJson(0), PlayModeTestHelpers.WorkJson(null));
            Assert.AreEqual(string.Empty, Work.GetWorkerId(AtelierJob), "전제: 맡은 주민이 없다");
            RequestAssign(AtelierJob, MochiColumn);
            Assert.AreEqual(string.Empty, Work.GetWorkerId(AtelierJob), "없는 공방의 일이 맡겨졌다");
            Assert.IsTrue(Atelier.Expand(), "전제: 짓는다");
            RequestAssign(AtelierJob, MochiColumn);
            Assert.AreEqual(MochiId, Work.GetWorkerId(AtelierJob), "지은 공방의 일을 맡기지 못했다");
        }

        [UnityTest]
        public IEnumerator Status_AssignedToday_SaysNoRancherUntilOneIsAssigned()
        {
            // 공방만 맡긴 날: 빈 칸이 있고 재료가 없다. 목장을 맡기면 오늘은 그냥 쉬는 날이다 (내일 가져온다).
            yield return LoadShift(SeededCoins, EmptyAtelier(), AtelierOnly());
            Assert.AreEqual(WorkStatus.NoRancher, Work.GetStatus(AtelierJob));

            RequestAssign(RanchJob, MochiColumn);
            Assert.AreEqual(MochiId, Work.GetWorkerId(RanchJob), "전제: 목장을 맡겼다");
            Assert.AreEqual(WorkStatus.DayOff, Work.GetStatus(AtelierJob));

            // 상자에 재료가 있으면 목장 일꾼이 없어도 내일 할 일이 있다. 까닭이 재료가 아니다.
            yield return LoadShift(
                SeededCoins, EmptyAtelier(), AtelierOnly(PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MilkItemId, 1)));
            Assert.AreEqual(WorkStatus.DayOff, Work.GetStatus(AtelierJob));

            // 칸이 전부 만드는 중이면 넣을 것이 없어 쉬는 것이다.
            yield return LoadShift(
                SeededCoins,
                PlayModeTestHelpers.AtelierJson(FirstLevel, Cheese(NextDay), Cheese(NextDay), Pickled(NextDay), Pickled(NextDay)),
                AtelierOnly());
            Assert.AreEqual(WorkStatus.DayOff, Work.GetStatus(AtelierJob));
        }

        [UnityTest]
        public IEnumerator Sleep_RancherBringsNothing_SaysNoIngredients()
        {
            // 동물을 어제 돌보지 않아 목장 일꾼이 일했는데 가져온 것이 없는 아침.
            yield return LoadShift(SeededCoins, EmptyAtelier(), RanchAndAtelier(), 0);

            yield return Sleep();

            Assert.AreEqual(WorkStatus.Worked, Work.GetStatus(RanchJob), "전제: 목장 일꾼이 일했다");
            Assert.AreEqual(0, Work.CrateCount, "전제: 가져온 것이 없다");
            Assert.AreEqual(WorkStatus.NoIngredients, Work.GetStatus(AtelierJob));
            Assert.AreEqual(SeededCoins - PlayModeTestHelpers.RanchWage, Economy.Coins, "쉰 공방 일꾼의 일당이 나갔다");

            // 다음 아침에는 목장 일꾼이 돌본 동물이 재료를 낸다.
            yield return Sleep();
            Assert.AreEqual(WorkStatus.Worked, Work.GetStatus(AtelierJob));
        }

        // 같은 아침의 이벤트를 누가 먼저 듣는지는 켜진 순서에 달렸다. 어느 쪽이 먼저여도 "공방에서 기다리는 것 N" 과 하루치가 같다.
        // 일꾼이 맡는 설비의 셋은 일꾼이 상자로 꺼내고, 손으로만 쓰는 숙성 선반의 하나만 손을 기다린다.
        // 두 순서는 가드다: 지금은 일꾼의 주인이 하루치를 마친 뒤 공방의 줄을 직접 적게 해 (AtelierController.ReportWaiting) 듣는 순서가
        // 결과에 닿는 길이 없고, 그래서 두 경우는 같은 길을 밟는다. 그 줄을 다시 공방이 제 구독에서 적게 되면 (S18 앞의 모양) 한쪽 순서에서
        // 일꾼이 꺼내 가기 전의 수가 적힌다. 그 되돌림을 잡으려고 매개변수를 둔다.
        [UnityTest]
        public IEnumerator Sleep_EitherListenerFirst_ReportsTheSameWaitingCount([Values(true, false)] bool isWorkFirst)
        {
            yield return LoadShift(
                SeededCoins,
                PlayModeTestHelpers.AtelierJson(MaxLevel, Cheese(NextDay), Pickled(NextDay), Pickled(NextDay), Aged(NextDay)),
                RanchAndAtelier());

            // 나중에 켠 쪽이 나중에 듣는다.
            MonoBehaviour later = isWorkFirst ? Atelier : (MonoBehaviour)Work;
            later.enabled = false;
            later.enabled = true;

            yield return SleepToSummary();
            string body = SummaryPanel.BodyText;
            yield return DismissSummary();

            StringAssert.Contains(ReadyPrefix + "1", body, "일꾼이 꺼내 간 것까지 기다린다고 적었다");
            StringAssert.Contains(BroughtPrefix + "3", body, "칸에 들어간 재료까지 가져온 것으로 셌다");
            Assert.AreEqual(3, Work.CrateCount, "상자에는 꺼낸 셋만 있다");
            Assert.AreEqual(1, Atelier.CountWaiting(NextDay), "숙성 선반의 하나가 손을 기다린다");
        }

        [UnityTest]
        public IEnumerator Sleep_ThenRelaunchWithoutSaving_ShiftWasInThatMorningsSave()
        {
            yield return LoadShift(SeededCoins, PlayModeTestHelpers.AtelierJson(FirstLevel, Cheese(StartDay)), RanchAndAtelier());

            // 정산 창이 열린 때 파일에 이미 하루치가 전부 있다: 재화, 상자, 칸. 여기서 앱이 꺼져도 두 번 일하거나 잃지 않는다.
            yield return SleepToSummary();
            string[] atSummary = ReadSettledSections();
            Assert.AreEqual(NextDay, SavedWorkJob(PlayModeTestHelpers.AtelierJobId).WorkedDay);
            StringAssert.Contains(PlayModeTestHelpers.CheeseItemId, atSummary[1], "꺼낸 치즈가 그 아침의 저장에 없다");
            yield return DismissSummary();

            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(NextDay, Cycle.Day);
            Assert.AreEqual(SeededCoins - WagesPerDay, Economy.Coins);
            Assert.AreEqual(1, Work.CountInCrate(PlayModeTestHelpers.CheeseItemId));
            Assert.AreEqual(1, Work.CrateCount);
            Assert.AreEqual(0, Atelier.CountFree(PickleJar));
            AssertSameSections(atSummary, SaveAndReadSettledSections(), "다시 켠 뒤");
        }

        [UnityTest]
        public IEnumerator Window_WithAtelier_ShowsEveryJobInFillOrderWithoutErrors()
        {
            yield return LoadShift(SeededCoins, EmptyAtelier(), RanchAndAtelier());
            yield return OpenWorkBoard();

            Assert.AreEqual(WorkData.JobCount, WorkWindow.RowCount);
            Assert.IsTrue(WorkWindow.IsCellAssigned(FindWorkRow(RanchJob), MochiColumn));
            Assert.IsTrue(WorkWindow.IsCellAssigned(FindWorkRow(AtelierJob), NabiColumn));
            Assert.AreEqual(Text(AtelierWage), WorkWindow.GetWageText(FindWorkRow(AtelierJob)), "공방의 줄에 다른 일의 일당이 있다");
            LogAssert.NoUnexpectedReceived();
            yield return CloseWorkBoard();
        }

        [UnityTest]
        public IEnumerator Capture_AtelierWorker_AwayMorningAndWindow([Values(EnglishCode, KoreanCode)] string locale)
        {
            string directory = Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            yield return LoadShift(SeededCoins, PlayModeTestHelpers.AtelierJson(MaxLevel, Cheese(StartDay), Pickled(NextDay)), RanchAndAtelier());
            SelectLocale(locale);
            yield return null;

            yield return SleepToSummary();
            yield return null;
            SaveShot(directory, MorningFileNamePrefix + locale + PngExtension);
            yield return DismissSummary();

            yield return OpenWorkBoard();
            SaveShot(directory, WindowFileNamePrefix + locale + PngExtension);
            yield return CloseWorkBoard();

            Now += PlayModeTestHelpers.MaxAwayDays * (long)PlayModeTestHelpers.AwayDaySeconds;
            Cycle.Advance(0f);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "그동안 화면이 열림");
            yield return null;
            SaveShot(directory, AwayFileNamePrefix + locale + PngExtension);
            yield return DismissSummary();
        }

        // [정지] 로 날 3, 집의 게시판 앞에서 시작한다. 축사는 날 1 에 되살렸고 동물 셋을 날 3 에 돌봤다 (다음 아침에 달걀 둘과 우유 하나). 주민 셋 다 문턱의 호감도.
        // tendedDay 가 0 이면 동물을 한 번도 돌보지 않았다 (다음 아침에 나는 것이 없다).
        private IEnumerator LoadShift(int coins, string atelierJson, string workJson, int tendedDay = StartDay)
        {
            yield return LoadWork(
                true,
                PlayModeTestHelpers.HomeRegionId,
                _boardFront,
                StartDay,
                null,
                PlayModeTestHelpers.EconomyJson(coins),
                null,
                workJson,
                QuestSectionId,
                PlayModeTestHelpers.CompletedQuestJson(FirstDay),
                RanchSectionId,
                PlayModeTestHelpers.RanchJson(
                    PlayModeTestHelpers.RanchAnimalJson(tendedDay, 0, 0),
                    PlayModeTestHelpers.RanchAnimalJson(tendedDay, 0, 0),
                    PlayModeTestHelpers.RanchAnimalJson(tendedDay, 0, 0)),
                PlayModeTestHelpers.AtelierSectionId,
                atelierJson);
        }

        private string[] SaveAndReadSettledSections()
        {
            // 바뀐 것이 없으면 파일을 새로 쓰지 않는다 (false). 그래서 답은 보지 않고 파일을 읽는다.
            Saver.SaveNow();
            return ReadSettledSections();
        }

        // 하루치가 바꾸는 네 섹션의 글자 (s_settledSections 의 순서).
        private string[] ReadSettledSections()
        {
            var texts = new string[s_settledSections.Length];
            for (int i = 0; i < texts.Length; i++)
            {
                texts[i] = PlayModeTestHelpers.ReadSection(SaveDirectory, s_settledSections[i]);
                Assert.IsNotEmpty(texts[i], "섹션이 없다: " + s_settledSections[i]);
            }

            return texts;
        }

        private static void AssertSameSections(string[] expected, string[] actual, string where)
        {
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], actual[i], where + ": " + s_settledSections[i]);
            }
        }

        private static string EmptyAtelier()
        {
            return PlayModeTestHelpers.AtelierJson(FirstLevel);
        }

        private static string Cheese(int readyDay)
        {
            return PlayModeTestHelpers.AtelierSlotJson(PlayModeTestHelpers.CheeseVatStationId, PlayModeTestHelpers.CheeseItemId, readyDay);
        }

        private static string Aged(int readyDay)
        {
            return PlayModeTestHelpers.AtelierSlotJson(PlayModeTestHelpers.AgingShelfStationId, PlayModeTestHelpers.AgedCheeseItemId, readyDay);
        }

        private static string Pickled(int readyDay)
        {
            return PlayModeTestHelpers.AtelierSlotJson(PlayModeTestHelpers.PickleJarStationId, PlayModeTestHelpers.PickledEggItemId, readyDay);
        }

        // Mochi 가 동물을, Nabi 가 공방을 맡았다.
        private static string RanchAndAtelier()
        {
            return PlayModeTestHelpers.WorkJson(new[]
            {
                PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.RanchJobId, MochiId, 0, 0),
                PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.AtelierJobId, NabiId, 0, 0),
            });
        }

        private static string AtelierOnly(params string[] crateEntryJsons)
        {
            return PlayModeTestHelpers.WorkJson(
                new[] { PlayModeTestHelpers.WorkJobJson(PlayModeTestHelpers.AtelierJobId, NabiId, 0, 0) }, crateEntryJsons);
        }

        private static void SaveShot(string directory, string fileName)
        {
            string path = Path.Combine(directory, fileName);
            PlayModeTestHelpers.Capture(path, true);
            Assert.IsTrue(File.Exists(path), "캡처 파일이 없다: " + path);
        }

        private static string Text(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
