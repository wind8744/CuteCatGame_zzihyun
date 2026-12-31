using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Progress;
using CatGames.CatPool.Sim;
using CatGames.CatPool.UI;
using CatGames.Core.Calendar;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>한 수의 목록과 달력이 셈하는 것 (M1 S6b): 열린 묶음, 얻은 천, 날짜를 어디로 옮겨도 하나인 오늘의 문제.</summary>
    public sealed class ShelfTests
    {
        private const long Hour = 3_600L;
        private const long Day = 24L * Hour;

        private static readonly DateTime s_first = new DateTime(2000, 1, 1);

        [Test]
        public void Today_WhereverTheClockIsTurned_IsOneProblemOfThatWeekday([Values(0, 9, -10, 14)] int zone)
        {
            var shelf = AssetDatabase.LoadAssetAtPath<OneShotShelfAsset>(PoolPaths.OneShotShelf);
            TimeZoneInfo place = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(zone), "Test", "Test");
            long start = new DateTimeOffset(2026, 12, 31, 13, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();
            long now = start;
            var clock = new DayClock(() => now, () => place);

            // 하루씩 두 해, 뒤로, 일흔 해 뒤, 1999년
            foreach (long days in new[] { 0L, 1L, -1L, 2L, 7L, -7L, 363L, 364L, 365L, 730L, -400L, 25_567L, 25_568L, 25_931L, -10_000L })
            {
                now = start + days * Day;
                DateTime local = DateTimeOffset.FromUnixTimeSeconds(now).UtcDateTime.AddHours(zone).Date;
                Assert.AreEqual((local - s_first).Days, clock.Today, local.ToString("d"));
                OneShot problem = shelf.OfDay(clock.Today);
                Assert.AreEqual(KindOn(local.DayOfWeek), problem.Kind, local.ToString("D"));
                Assert.Greater(problem.Number, OneShot.BookCount);
                Assert.IsNotNull(shelf.ToTable(problem));
            }
        }

        [Test]
        public void Calendar_StartsOnMonday_AndHasTodayInItsLastWeek()
        {
            for (int today = -800; today < 26_000; today++)
            {
                int first = DayCalendar.FirstOf(today);
                if (s_first.AddDays(first).DayOfWeek != DayOfWeek.Monday) Assert.Fail("월요일이 아니다: " + today);
                int place = today - first;
                if (place < DayCalendar.Count - OneShotDays.DaysPerWeek || place >= DayCalendar.Count) Assert.Fail("오늘이 마지막 주에 없다: " + today);
            }
        }

        [Test]
        public void HasReached_FollowsTheNight()
        {
            using var bed = new SaveBed();
            Assert.IsTrue(bed.Night.HasReached(9));
            Assert.IsFalse(bed.Night.HasReached(10));
            bed.Night.Finish(9, true, Array.Empty<Footprint>());
            Assert.IsTrue(bed.Night.HasReached(9));
            Assert.IsTrue(bed.Night.HasReached(10));
            for (int i = 0; i < NightBook.LossesToSkip; i++) bed.Night.Finish(10, false, Array.Empty<Footprint>());
            bed.Night.Skip();
            Assert.IsTrue(bed.Night.HasReached(10), "두고 간 시각도 닿은 것이다");
            Assert.IsTrue(bed.Night.HasReached(11));
            Assert.IsFalse(bed.Night.HasReached(1));
        }

        [Test]
        public void FindNext_TakesTheNextOpenUnsolved_ThenStartsOver_ThenNothing()
        {
            using var bed = new SaveBed();
            var shelf = AssetDatabase.LoadAssetAtPath<OneShotShelfAsset>(PoolPaths.OneShotShelf);
            int Next(int number)
            {
                OneShotAsset next = ShelfPath.FindNext(shelf, number, bed.Night, bed.OneShots);
                return next == null ? 0 : Array.IndexOf(shelf.Problems.ToArray(), next) + 1;
            }

            // 새 밤에는 첫 묶음만 열려 있다
            Assert.IsTrue(ShelfPath.IsOpen(shelf, 0, bed.Night, bed.OneShots));
            Assert.IsFalse(ShelfPath.IsOpen(shelf, 1, bed.Night, bed.OneShots));
            Assert.AreEqual(2, Next(1));
            Assert.AreEqual(1, Next(OneShot.PerKind), "다음 묶음은 잠겨 있다");
            for (int number = 1; number <= OneShot.PerKind; number++) bed.OneShots.Solve(number);
            Assert.AreEqual(0, Next(OneShot.PerKind), "열린 것을 다 풀었다");
        }

        [Test]
        public void EarnedCloth_ComesFromWhatIsSaved_AndSurvivesRestart()
        {
            using var bed = new SaveBed();
            void Agree(bool navy, bool brick, bool violet)
            {
                Assert.IsTrue(EarnedLooks.Has(ClothChoice.Green, bed.Night, bed.OneShots));
                Assert.AreEqual(navy, EarnedLooks.Has(ClothChoice.Navy, bed.Night, bed.OneShots));
                Assert.AreEqual(brick, EarnedLooks.Has(ClothChoice.Brick, bed.Night, bed.OneShots));
                Assert.AreEqual(violet, EarnedLooks.Has(ClothChoice.DawnViolet, bed.Night, bed.OneShots));
            }

            Agree(false, false, false);
            for (int i = 1; i < EarnedLooks.SolvedForBrick; i++) bed.OneShots.Solve(i);
            bed.OneShots.Try(30);
            bed.OneShots.SolveDay(9_861);
            Assert.AreEqual(EarnedLooks.SolvedForBrick - 1, bed.OneShots.SolvedCount, "못 푼 것과 오늘의 한 수는 들지 않는다");
            Agree(false, false, false);
            bed.OneShots.Solve(EarnedLooks.SolvedForBrick);
            bed.Night.SeeEnding();
            Agree(true, true, false);
            for (int i = 1; i <= OneShotBook.ProblemCount; i++) bed.OneShots.Solve(i);
            bed.Saves.Save();
            bed.Open();
            Agree(true, true, true);
        }

        private static OneShotKind KindOn(DayOfWeek day)
        {
            switch (day)
            {
                case DayOfWeek.Monday: return OneShotKind.Pot;
                case DayOfWeek.Tuesday: return OneShotKind.Catch;
                case DayOfWeek.Wednesday: return OneShotKind.CueBall;
                case DayOfWeek.Thursday: return OneShotKind.Sleeper;
                case DayOfWeek.Friday: return OneShotKind.Steal;
                case DayOfWeek.Saturday: return OneShotKind.Two;
                default: return OneShotKind.MouseHole;
            }
        }
    }
}
