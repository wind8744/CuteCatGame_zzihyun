using System;
using System.IO;
using NUnit.Framework;
using Unity.Scripting.LifecycleManagement;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Editor;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Progress;
using CatGames.Core.Save;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>오늘의 골목의 날짜 (허브 §11.2): 기기 시간대의 오늘, 자정, 시계를 돌린 경우, 시간대를 바꾼 경우, 28일의 달력.</summary>
    public sealed class DailyTests
    {
        private const string Course = "AlleyA";

        [NoAutoStaticsCleanup] private static readonly TimeZoneInfo s_seoul = TimeZoneInfo.CreateCustomTimeZone("Seoul", TimeSpan.FromHours(9), "Seoul", "Seoul");
        [NoAutoStaticsCleanup] private static readonly TimeZoneInfo s_losAngeles = TimeZoneInfo.CreateCustomTimeZone("LA", TimeSpan.FromHours(-8), "LA", "LA");

        private string _folder;
        private DateTime _utc;
        private TimeZoneInfo _zone;
        private MatchMenuAsset _menu;

        [SetUp]
        public void SetUp()
        {
            _folder = Path.Combine(Path.GetTempPath(), "CatMakjaTests", Guid.NewGuid().ToString("N"));
            _utc = new DateTime(2026, 12, 16, 3, 0, 0, DateTimeKind.Utc);
            _zone = s_seoul;
            _menu = MakjaDataBuilder.LoadRequired<MatchMenuAsset>(MakjaPaths.MatchMenu);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Test]
        public void Today_IsTheDateOnThePhone()
        {
            DeviceCalendar calendar = Calendar();
            Assert.AreEqual(20261216, calendar.Today.Key);

            _zone = s_losAngeles;
            Assert.AreEqual(20261215, calendar.Today.Key, "비행기에서 내리면 그 나라의 오늘이다");
        }

        [Test]
        public void Today_ChangesExactlyAtLocalMidnight()
        {
            DeviceCalendar calendar = Calendar();
            _utc = new DateTime(2026, 12, 31, 14, 59, 59, DateTimeKind.Utc);
            Assert.AreEqual(20261231, calendar.Today.Key);
            _utc = _utc.AddSeconds(1);
            Assert.AreEqual(20270101, calendar.Today.Key);
        }

        [Test]
        public void Today_OnAnAbsurdClock_IsStillADayThatCanBeSaved()
        {
            DeviceCalendar calendar = Calendar();
            foreach (int year in new[] { 1970, 9999 })
            {
                _utc = new DateTime(year, 6, 1, 0, 0, 0, DateTimeKind.Utc);
                Assert.IsTrue(CalendarDay.TryParse(calendar.Today.Key, out CalendarDay day), year.ToString());
                Assert.AreEqual(calendar.Today, day);
            }
        }

        [TestCase(20260229, false)]
        [TestCase(20280229, true)]
        [TestCase(20261301, false)]
        [TestCase(20260100, false)]
        [TestCase(0, false)]
        [TestCase(-20260101, false)]
        [TestCase(int.MaxValue, false)]
        public void TryParse_OnlyRealDays(int key, bool isDay)
        {
            Assert.AreEqual(isDay, CalendarDay.TryParse(key, out _));
        }

        [Test]
        public void Number_GrowsByOneADayAcrossMonthsAndLeapYears()
        {
            CalendarDay day = Day(20271230);
            for (int i = 0; i < 800; i++)
            {
                Assert.AreEqual(day.Number + 1, day.AddDays(1).Number);
                Assert.AreEqual(day, day.AddDays(1).AddDays(-1));
                day = day.AddDays(1);
            }
        }

        [Test]
        public void Plan_SameDay_IsTheSameMatch_NextDay_IsAnother()
        {
            CalendarDay today = Day(20261216);
            MatchPlan plan = MatchPlan.ForDay(_menu, today);
            MatchPlan again = MatchPlan.ForDay(_menu, Day(20261216));
            AssertSame(plan, again);
            Assert.AreNotEqual(0u, plan.Seed, "씨앗이 없으면 할 때마다 다르다");

            MatchPlan tomorrow = MatchPlan.ForDay(_menu, today.AddDays(1));
            Assert.AreNotSame(plan.Course, tomorrow.Course);
            Assert.AreNotSame(plan.Mutator, tomorrow.Mutator);
            Assert.AreNotEqual(plan.Seed, tomorrow.Seed);
        }

        [Test]
        public void Plan_EveryDay_HasThreeDifferentCats()
        {
            CalendarDay day = Day(20261216);
            for (int i = 0; i < 400; i++, day = day.AddDays(1))
            {
                MatchPlan plan = MatchPlan.ForDay(_menu, day);
                Assert.IsNotNull(plan.Course);
                Assert.AreNotSame(plan.Partner, plan.EnemyRunner);
                Assert.AreNotSame(plan.Partner, plan.EnemyMate);
                Assert.AreNotSame(plan.EnemyRunner, plan.EnemyMate);
            }
        }

        [Test]
        public void Flow_MidnightDuringTheMatch_BelongsToTheDayItStarted()
        {
            var flow = new GameFlow();
            flow.ChooseDay(Calendar().Today);
            _utc = _utc.AddDays(1);
            Assert.AreEqual(20261216, flow.Day.Key);
        }

        [Test]
        public void Offer_KeepsTheBestOfTheDay()
        {
            DailyDiary diary = Diary();
            CalendarDay day = Day(20261216);
            Assert.IsTrue(diary.Offer(day, new DailyResult(Course, false, 0, 400)), "처음");
            Assert.IsFalse(diary.Offer(day, new DailyResult(Course, false, 0, 400)), "같으면 바꾸지 않는다");
            Assert.IsTrue(diary.Offer(day, new DailyResult(Course, false, 0, 600)), "더 멀리");
            Assert.IsTrue(diary.Offer(day, new DailyResult(Course, false, 2400, 1000)), "완주");
            Assert.IsTrue(diary.Offer(day, new DailyResult(Course, true, 0, 700)), "이긴 것이 완주보다 낫다");
            Assert.IsFalse(diary.Offer(day, new DailyResult(Course, false, 1200, 1000)), "발도장은 지워지지 않는다");
            Assert.IsTrue(diary.Offer(day, new DailyResult(Course, true, 2000, 1000)));
            Assert.IsFalse(diary.Offer(day, new DailyResult(Course, true, 2001, 1000)));
            Assert.IsTrue(diary.Offer(day, new DailyResult(Course, true, 1999, 1000)));

            Assert.IsTrue(diary.TryGet(day, out DailyResult best));
            Assert.IsTrue(best.IsWon);
            Assert.AreEqual(1999, best.Ticks);
            Assert.IsFalse(diary.TryGet(day.AddDays(1), out _));
        }

        [Test]
        public void ClockMovedBackAndForth_KeepsEveryDayThatWasPlayed()
        {
            DailyDiary diary = Diary();
            CalendarDay today = Day(20261216);
            int[] order = { 0, -3, 5, -1, 30, 0 };
            foreach (int offset in order) diary.Offer(today.AddDays(offset), new DailyResult(Course, true, 2000, 1000));
            foreach (int offset in order) Assert.IsTrue(diary.TryGet(today.AddDays(offset), out _), offset.ToString());

            // 차례가 어긋난 날들도 저장하고 다시 읽힌다
            DailyDiary reopened = Diary();
            Assert.DoesNotThrow(() => reopened.RestoreState(DailyDiary.Version, diary.CaptureState()));
            foreach (int offset in order) Assert.IsTrue(reopened.TryGet(today.AddDays(offset), out _), offset.ToString());
        }

        [Test]
        public void ClockFarAhead_ThenBack_DoesNotPushOutTheRealCalendar()
        {
            DailyDiary diary = Diary();
            CalendarDay future = Day(20301231);
            for (int i = 0; i < DailyDiary.MaxDays; i++) diary.Offer(future.AddDays(i), new DailyResult(Course, true, 2000, 1000));

            CalendarDay today = Day(20261216);
            for (int i = 0; i < DailyDiary.CalendarDays; i++) diary.Offer(today.AddDays(i), new DailyResult(Course, true, 2000, 1000));
            for (int i = 0; i < DailyDiary.CalendarDays; i++) Assert.IsTrue(diary.TryGet(today.AddDays(i), out _), "날 " + i);
        }

        [Test]
        public void Diary_AfterYears_StaysSmallAndHoldsTheCalendar()
        {
            DailyDiary diary = Diary();
            CalendarDay day = Day(20261216);
            for (int i = 0; i < 1000; i++, day = day.AddDays(1)) diary.Offer(day, new DailyResult(Course, i % 2 == 0, 2000, 1000));

            for (int i = 1; i <= DailyDiary.CalendarDays; i++) Assert.IsTrue(diary.TryGet(day.AddDays(-i), out _));
            Assert.AreEqual(DailyDiary.MaxDays, diary.CaptureState().Split(new[] { "_day\"" }, StringSplitOptions.None).Length - 1);
        }

        [Test]
        public void DayOfACourseThisBuildDoesNotKnow_StaysStamped()
        {
            // 나중 버전에서 맵이 늘면 같은 날의 뽑기가 달라진다. 적힌 것은 그날 한 그대로다.
            DailyDiary diary = Diary();
            diary.RestoreState(1, "{\"_days\":[{\"_day\":20261215,\"_course\":\"GardenC\",\"_won\":1,\"_run\":2222,\"_reach\":1000}]}");
            Assert.IsTrue(diary.TryGet(Day(20261215), out DailyResult result));
            Assert.IsTrue(result.IsWon);
            Assert.AreEqual("GardenC", result.Course);
            StringAssert.Contains("GardenC", diary.CaptureState());
        }

        private static void AssertSame(MatchPlan a, MatchPlan b)
        {
            Assert.AreSame(a.Course, b.Course);
            Assert.AreSame(a.Mutator, b.Mutator);
            Assert.AreSame(a.Partner, b.Partner);
            Assert.AreSame(a.EnemyRunner, b.EnemyRunner);
            Assert.AreSame(a.EnemyMate, b.EnemyMate);
            Assert.AreEqual(a.PlayerRunsFirst, b.PlayerRunsFirst);
            Assert.AreEqual(a.Seed, b.Seed);
        }

        private static CalendarDay Day(int key)
        {
            Assert.IsTrue(CalendarDay.TryParse(key, out CalendarDay day));
            return day;
        }

        private DeviceCalendar Calendar()
        {
            return new DeviceCalendar(() => _utc, () => _zone);
        }

        private DailyDiary Diary()
        {
            return new DailyDiary(new SaveSystem(Path.Combine(_folder, Guid.NewGuid().ToString("N"))));
        }
    }
}
