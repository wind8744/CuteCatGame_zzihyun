using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 시계와 정산의 날짜 표기(계절, 계절 안의 날, 해), 날을 건너뛰는 SkipAhead, 새 날의 이벤트 DayStarted 의 순서를 확인한다.
    /// 전부 [정지] 다.
    /// </summary>
    public sealed class SeasonClockTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string HomeRegionId = "Home";
        private const string ClockSectionId = "clock";

        // 강제 취침의 정산 첫 줄.
        private const string ForcedLine = "Dozed off. A neighbor carried you home.";

        private const int FirstDay = 1;
        private const int WakeMinute = 360;
        private const int MidMorningMinute = 600;
        private const int LateNightMinute = 1430;

        // 첫해 봄의 마지막 날, 첫해의 마지막 날, 날짜의 상한 (가을 7일, 해 8929).
        private const int LastSpringDay = 28;
        private const int LastDayOfFirstYear = 112;
        private const int MaxDay = 999999;

        // SkipAhead 에 넘기는 "자리를 비운 사이에 지난 날인가". 오프라인처럼 넘기면 true, 디버그 메뉴처럼(깨어서 맞은 날로) 넘기면 false 다.
        private const bool WhileAway = true;
        private const bool AsAwake = false;

        // SkipAhead 로 넘기는 날 수. 마지막 것은 오프라인의 상한(3일)보다 많다.
        private const int TwoDays = 2;
        private const int ThreeDays = 3;
        private const int SevenDays = 7;

        // 목록에 적는 이벤트의 이름.
        private const string EndedMark = "End";
        private const string StartedMarkPrefix = "Start ";
        private const string ClockMarkPrefix = "Clock ";

        // Village 의 스폰 Start, Home 의 침대 옆 (스폰 BedSide).
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);

        [UnityTest]
        public IEnumerator SetTime_SeasonBoundaries_ShowSeasonAndDayOfSeason()
        {
            yield return LoadGameFrozen();
            Assert.AreEqual("Spring 1  06:00", ClockDisplay.Text, "새 게임의 시계");

            // 프레임을 넘기지 않는다. 글자는 SetTime 이 낸 ClockChanged 안에서 바뀐다.
            Cycle.SetTime(LastSpringDay, MidMorningMinute);
            Assert.AreEqual("Spring 28  10:00", ClockDisplay.Text);
            Cycle.SetTime(PlayModeTestHelpers.FirstSummerDay, WakeMinute);
            Assert.AreEqual("Summer 1  06:00", ClockDisplay.Text);
            Cycle.SetTime(PlayModeTestHelpers.FirstAutumnDay, WakeMinute);
            Assert.AreEqual("Autumn 1  06:00", ClockDisplay.Text);
            Cycle.SetTime(PlayModeTestHelpers.FirstWinterDay, WakeMinute);
            Assert.AreEqual("Winter 1  06:00", ClockDisplay.Text);
            Cycle.SetTime(LastDayOfFirstYear, LateNightMinute);
            Assert.AreEqual("Winter 28  23:50", ClockDisplay.Text);
            Cycle.SetTime(PlayModeTestHelpers.FirstDayOfSecondYear, WakeMinute);
            Assert.AreEqual("Spring 1  06:00", ClockDisplay.Text, "둘째 해의 봄");
        }

        [UnityTest]
        public IEnumerator Sleep_LastDayOfSpring_ShowsDateTitleSeasonLineAndSummerHud()
        {
            yield return LoadVillageOnDay(LastSpringDay);

            yield return SleepToSummary();

            Assert.AreEqual("Spring 28, Year 1", SummaryPanel.TitleText);
            Assert.AreEqual(ForcedLine + "\nSummer has come.", SummaryText);
            yield return DismissSummary();
            AssertClock(PlayModeTestHelpers.FirstSummerDay, WakeMinute);
            Assert.AreEqual("Summer 1  06:00", ClockDisplay.Text);
        }

        [UnityTest]
        public IEnumerator Sleep_WithinSeason_ShowsDateTitleWithoutSeasonLine()
        {
            yield return LoadGameFrozen();

            yield return SleepToSummary();

            Assert.AreEqual("Spring 1, Year 1", SummaryPanel.TitleText);
            Assert.AreEqual(ForcedLine + PlayModeTestHelpers.WelcomeGiftLine, SummaryText, "계절이 바뀌지 않았는데 줄이 붙었다");
            yield return DismissSummary();
            Assert.AreEqual("Spring 2  06:00", ClockDisplay.Text);
        }

        [UnityTest]
        public IEnumerator Sleep_LastDayOfYear_StartsSpringOfSecondYear()
        {
            yield return LoadVillageOnDay(LastDayOfFirstYear);

            yield return SleepToSummary();

            Assert.AreEqual("Winter 28, Year 1", SummaryPanel.TitleText);
            Assert.AreEqual(ForcedLine + "\nSpring has come.", SummaryText);
            yield return DismissSummary();
            AssertClock(PlayModeTestHelpers.FirstDayOfSecondYear, WakeMinute);
            Assert.AreEqual("Spring 1  06:00", ClockDisplay.Text);

            yield return SleepToSummary();

            Assert.AreEqual("Spring 1, Year 2", SummaryPanel.TitleText, "둘째 해의 첫날을 마친 정산");
            Assert.AreEqual(ForcedLine, SummaryText);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Sleep_AtMaxDay_KeepsDateAndShowsNoSeasonLine()
        {
            // 상한과 같은 날짜는 잘리지 않는다 (로그가 없다).
            yield return LoadVillageOnDay(MaxDay);
            Assert.AreEqual("Autumn 7  10:00", ClockDisplay.Text);

            yield return SleepToSummary();

            Assert.AreEqual("Autumn 7, Year 8929", SummaryPanel.TitleText);
            Assert.AreEqual(ForcedLine, SummaryText, "날짜가 넘어가지 않았는데 계절의 줄이 붙었다");
            yield return DismissSummary();
            AssertClock(MaxDay, WakeMinute);
        }

        [UnityTest]
        public IEnumerator SkipAhead_Idle_PassesDaysThroughAwayFlow()
        {
            yield return LoadGameFrozen();

            Assert.IsTrue(Cycle.SkipAhead(TwoDays, WhileAway), "한가한데 건너뛰지 못했다");
            yield return WaitForAwaySummary();

            Assert.AreEqual("2 days passed." + PlayModeTestHelpers.WelcomeGiftLine, SummaryText);
            AssertClock(FirstDay + TwoDays, WakeMinute);
            Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id, "건너뛴 뒤에 집에서 깨지 않았다");
            Assert.AreEqual(_bedSide, PlayerCell, "침대 옆에서 깨지 않았다");
            Assert.IsTrue(Cycle.IsBusy, "그동안 화면이 떠 있는데 흐름이 끝났다");
            yield return DismissSummary();
            Assert.AreEqual(
                PlayModeTestHelpers.ClockJson(FirstDay + TwoDays, WakeMinute, Now),
                PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId),
                "건너뛴 날짜가 저장되지 않았다");
        }

        [UnityTest]
        public IEnumerator SkipAhead_WhileShopOpenOrZeroDays_ChangesNothing()
        {
            yield return LoadGameFrozen();
            yield return OpenShop();

            Assert.IsFalse(Cycle.SkipAhead(1, WhileAway), "가게 창이 떠 있는데 건너뛰었다");
            AssertClock(FirstDay, WakeMinute);
            yield return CloseShop();

            Assert.Throws<ArgumentOutOfRangeException>(() => Cycle.SkipAhead(0, WhileAway));
            AssertClock(FirstDay, WakeMinute);
            Assert.IsFalse(Cycle.IsBusy, "예외를 던진 호출이 흐름을 시작했다");
        }

        [UnityTest]
        public IEnumerator SkipAhead_MoreDaysThanAwayCap_PassesEveryDay()
        {
            yield return LoadGameFrozen();
            Assert.Greater(SevenDays, PlayModeTestHelpers.MaxAwayDays, "전제: 오프라인의 상한보다 많은 날을 넘긴다");

            Assert.IsTrue(Cycle.SkipAhead(SevenDays, WhileAway));
            yield return WaitForAwaySummary();

            // 상한 3일은 실제 시각의 틈을 세는 쪽의 것이다. 건너뛰기는 받은 날 수를 다 넘긴다.
            Assert.AreEqual("7 days passed." + PlayModeTestHelpers.WelcomeGiftLine, SummaryText);
            AssertClock(FirstDay + SevenDays, WakeMinute);
            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator DayStarted_SleepAndSkip_FollowsEachDayEndedBeforeSave()
        {
            yield return LoadGameFrozen();
            EventBus bus = Services.Get<EventBus>();
            var marks = new List<string>();
            var daysInHandler = new List<int>();
            var clockOnDiskInHandler = new List<string>();
            var whileAwayInHandler = new List<bool>();
            Action<DayEnded> onDayEnded = message => marks.Add(EndedMark);
            Action<DayStarted> onDayStarted = message =>
            {
                marks.Add(StartedMark(message.Day));
                whileAwayInHandler.Add(message.WhileAway);
                daysInHandler.Add(Cycle.Day);
                clockOnDiskInHandler.Add(PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId));
            };
            Action<ClockChanged> onClockChanged = message => marks.Add(ClockMark(message.Day, message.MinuteOfDay));
            bus.Subscribe(onDayEnded);
            bus.Subscribe(onDayStarted);
            bus.Subscribe(onClockChanged);
            try
            {
                yield return SleepToSummary();

                int secondDay = FirstDay + 1;
                string secondMorning = PlayModeTestHelpers.ClockJson(secondDay, WakeMinute, Now);
                CollectionAssert.AreEqual(
                    new[] { EndedMark, StartedMark(secondDay), ClockMark(secondDay, WakeMinute) },
                    marks,
                    "잠의 순서가 하루의 끝, 새 날의 시작, 시계가 아니다");
                Assert.AreEqual(secondDay, daysInHandler[0], "새 날의 시작이 날짜가 넘어가기 전에 나갔다");
                CollectionAssert.AreEqual(new[] { false }, whileAwayInHandler, "잠으로 맞은 날이 자리를 비운 사이의 날로 나갔다");
                Assert.AreNotEqual(secondMorning, clockOnDiskInHandler[0], "새 날의 시작이 저장보다 늦게 나갔다");
                Assert.AreEqual(
                    secondMorning,
                    PlayModeTestHelpers.ReadSection(SaveDirectory, ClockSectionId),
                    "새 날이 저장되지 않았다");
                yield return DismissSummary();

                marks.Clear();
                whileAwayInHandler.Clear();
                Assert.IsTrue(Cycle.SkipAhead(ThreeDays, WhileAway));
                yield return WaitForAwaySummary();

                // 날마다 하루의 끝과 새 날의 시작이 짝으로 나가고, 시계는 고리 뒤에 한 번이다.
                int lastDay = secondDay + ThreeDays;
                CollectionAssert.AreEqual(
                    new[]
                    {
                        EndedMark, StartedMark(secondDay + 1),
                        EndedMark, StartedMark(secondDay + TwoDays),
                        EndedMark, StartedMark(lastDay),
                        ClockMark(lastDay, WakeMinute),
                    },
                    marks,
                    "건너뛴 날마다 하루의 끝과 새 날의 시작이 한 번씩이 아니다");
                CollectionAssert.AreEqual(
                    new[] { true, true, true }, whileAwayInHandler, "자리를 비운 사이의 날이 깨어서 맞은 날로 나갔다");
                yield return DismissSummary();
            }
            finally
            {
                bus.Unsubscribe(onDayEnded);
                bus.Unsubscribe(onDayStarted);
                bus.Unsubscribe(onClockChanged);
            }
        }

        [UnityTest]
        public IEnumerator SkipAhead_AsAwake_StartsEachDayAsNotAway()
        {
            yield return LoadGameFrozen();
            EventBus bus = Services.Get<EventBus>();
            var whileAwayInHandler = new List<bool>();
            Action<DayStarted> onDayStarted = message => whileAwayInHandler.Add(message.WhileAway);
            bus.Subscribe(onDayStarted);
            try
            {
                Assert.IsTrue(Cycle.SkipAhead(TwoDays, AsAwake), "한가한데 건너뛰지 못했다");
                yield return WaitForAwaySummary();

                // 디버그 메뉴의 길이다. 화면과 정산은 그동안의 것이고, 새 날만 깨어서 맞은 날로 알린다 (밭이 계절의 정리를 한다).
                CollectionAssert.AreEqual(new[] { false, false }, whileAwayInHandler, "깨어서 맞은 날로 넘겼는데 자리를 비운 사이의 날로 나갔다");
                Assert.AreEqual("2 days passed." + PlayModeTestHelpers.WelcomeGiftLine, SummaryText);
                AssertClock(FirstDay + TwoDays, WakeMinute);
                Assert.AreEqual(HomeRegionId, World.CurrentRegion.Id, "건너뛴 뒤에 집에서 깨지 않았다");
                yield return DismissSummary();
            }
            finally
            {
                bus.Unsubscribe(onDayStarted);
            }
        }

        [UnityTest]
        public IEnumerator Load_NewGameAndSavedGame_PublishNoDayStarted()
        {
            yield return LoadGameFrozen();
            EventBus bus = Services.Get<EventBus>();
            int startedCount = 0;
            Action<DayStarted> onDayStarted = message => startedCount++;
            bus.Subscribe(onDayStarted);
            try
            {
                // 새 게임을 다시 불러온다.
                yield return Relaunch(SceneNames.Game);
                Assert.AreSame(bus, Services.Get<EventBus>(), "전제: 씬을 다시 불러와도 같은 버스다");
                Assert.AreEqual(0, startedCount, "새 게임의 첫날에 새 날의 시작이 나갔다");

                // 비 오는 날의 저장에서 이어 한다. 이어 하는 날에는 새 날의 일이 없다.
                WriteDaySave(
                    PlayModeTestHelpers.FirstRainyDay, MidMorningMinute, VillageRegionId, _villageStart, null, null, null);
                yield return Relaunch(SceneNames.Game);
                Assert.AreSame(bus, Services.Get<EventBus>(), "전제: 씬을 다시 불러와도 같은 버스다");
                Assert.AreEqual(0, startedCount, "저장에서 이어 하는 날에 새 날의 시작이 나갔다");
                AssertClock(PlayModeTestHelpers.FirstRainyDay, MidMorningMinute);
            }
            finally
            {
                bus.Unsubscribe(onDayStarted);
            }
        }

        // [정지] 로, 그날 10:00 의 Village 에서 시작한다.
        private IEnumerator LoadVillageOnDay(int day)
        {
            yield return LoadGameOnDay(true, day, MidMorningMinute, VillageRegionId, _villageStart, null, null, null);
        }

        private static string StartedMark(int day)
        {
            return StartedMarkPrefix + day.ToString(CultureInfo.InvariantCulture);
        }

        private static string ClockMark(int day, int minuteOfDay)
        {
            return ClockMarkPrefix + day.ToString(CultureInfo.InvariantCulture)
                + " " + minuteOfDay.ToString(CultureInfo.InvariantCulture);
        }
    }
}
