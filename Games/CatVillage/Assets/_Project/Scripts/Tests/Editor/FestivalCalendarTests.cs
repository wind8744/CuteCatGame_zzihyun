using System;
using System.Collections.Generic;
using System.Globalization;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 축제의 날과 시간을 Unity 오브젝트 없이 확인한다: 계절의 20일, 10:00 이상 20:00 미만, 다음 축제의 날, 전날.
    /// 값은 에셋에서 읽지 않고 여기에 적는다 (설계의 값과 같다).
    /// </summary>
    public sealed class FestivalCalendarTests
    {
        private const int DaysPerSeason = 28;
        private const int DayOfSeason = 20;
        private const int OpenMinute = 600;
        private const int CloseMinute = 1200;

        private const int DaysPerYear = 112;
        private const int MiddayMinute = 900;
        private const int FirstDayOfSeason = 1;
        private const int LastDayOfSeason = 28;
        private const int DayBeforeFirst = 0;

        [Test]
        public void IsFestivalDay_OnTwentiethOfEachSeason_IsTrue()
        {
            int[] days = { 20, 48, 76, 104, 132, 468 };
            foreach (int day in days)
            {
                Assert.IsTrue(IsFestivalDay(day), Text(day));
            }
        }

        [Test]
        public void IsFestivalDay_OnOtherDays_IsFalse()
        {
            int[] days = { 1, 19, 21, 28, 29, 47, 112, 113 };
            foreach (int day in days)
            {
                Assert.IsFalse(IsFestivalDay(day), Text(day));
            }
        }

        [Test]
        public void IsFestivalDay_BeforeFirstDay_IsFalse()
        {
            Assert.IsFalse(IsFestivalDay(0));
            Assert.IsFalse(IsFestivalDay(-8));
        }

        [Test]
        public void GetPhase_OnOrdinaryDay_IsNone()
        {
            Assert.AreEqual(FestivalPhase.None, GetPhase(19, 600));
            Assert.AreEqual(FestivalPhase.None, GetPhase(21, 600));
            Assert.AreEqual(FestivalPhase.None, GetPhase(1, 0));
            Assert.AreEqual(FestivalPhase.None, GetPhase(112, 1439));
        }

        [Test]
        public void GetPhase_BeforeOpen_IsSoon()
        {
            Assert.AreEqual(FestivalPhase.Soon, GetPhase(20, 0));
            Assert.AreEqual(FestivalPhase.Soon, GetPhase(20, 360));
            Assert.AreEqual(FestivalPhase.Soon, GetPhase(20, 599));
        }

        [Test]
        public void GetPhase_AtOpenMinute_IsOpen()
        {
            Assert.AreEqual(FestivalPhase.Open, GetPhase(20, OpenMinute));
            Assert.AreNotEqual(FestivalPhase.Open, GetPhase(20, OpenMinute - 1));
        }

        [Test]
        public void GetPhase_LastOpenMinute_IsOpen()
        {
            Assert.AreEqual(FestivalPhase.Open, GetPhase(20, CloseMinute - 1));
        }

        [Test]
        public void GetPhase_AtCloseMinute_IsOver()
        {
            Assert.AreEqual(FestivalPhase.Over, GetPhase(20, CloseMinute));
            Assert.AreEqual(FestivalPhase.Over, GetPhase(20, 1440));
        }

        [Test]
        public void GetPhase_WholeYear_IsOpenOnlyOnFourDays()
        {
            var openDays = new List<int>();
            for (int day = 1; day <= DaysPerYear; day++)
            {
                if (GetPhase(day, MiddayMinute) == FestivalPhase.Open)
                {
                    openDays.Add(day);
                }
            }

            CollectionAssert.AreEqual(new[] { 20, 48, 76, 104 }, openDays);
        }

        [Test]
        public void GetNextFestivalDay_BeforeFair_IsThisSeason()
        {
            Assert.AreEqual(20, GetNextFestivalDay(1));
            Assert.AreEqual(20, GetNextFestivalDay(19));
            Assert.AreEqual(48, GetNextFestivalDay(29));
        }

        [Test]
        public void GetNextFestivalDay_OnFairDay_IsToday()
        {
            Assert.AreEqual(20, GetNextFestivalDay(20));
            Assert.AreEqual(104, GetNextFestivalDay(104));
        }

        [Test]
        public void GetNextFestivalDay_AfterFair_IsNextSeason()
        {
            Assert.AreEqual(48, GetNextFestivalDay(21));
            Assert.AreEqual(48, GetNextFestivalDay(28));
            Assert.AreEqual(104, GetNextFestivalDay(77));
        }

        [Test]
        public void GetNextFestivalDay_AfterWinterFair_IsNextYearSpring()
        {
            Assert.AreEqual(132, GetNextFestivalDay(105));
            Assert.AreEqual(132, GetNextFestivalDay(112));

            // 첫날보다 앞은 첫 해 봄의 축제다.
            Assert.AreEqual(20, GetNextFestivalDay(0));
            Assert.AreEqual(20, GetNextFestivalDay(-3));
        }

        [Test]
        public void Methods_WithBadArguments_Throw()
        {
            const int day = 20;
            const int zeroDaysPerSeason = 0;
            const int zeroDayOfSeason = 0;
            const int dayPastSeason = DaysPerSeason + 1;

            // 계절의 길이가 0.
            Assert.Throws<ArgumentOutOfRangeException>(
                () => FestivalCalendar.IsFestivalDay(day, zeroDaysPerSeason, DayOfSeason));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => FestivalCalendar.GetPhase(day, OpenMinute, zeroDaysPerSeason, DayOfSeason, OpenMinute, CloseMinute));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => FestivalCalendar.GetNextFestivalDay(day, zeroDaysPerSeason, DayOfSeason));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => FestivalCalendar.IsFestivalEve(day, zeroDaysPerSeason, DayOfSeason));

            // 축제의 날이 계절 밖 (0 과 29).
            int[] badDaysOfSeason = { zeroDayOfSeason, dayPastSeason };
            foreach (int bad in badDaysOfSeason)
            {
                Assert.Throws<ArgumentOutOfRangeException>(
                    () => FestivalCalendar.IsFestivalDay(day, DaysPerSeason, bad), Text(bad));
                Assert.Throws<ArgumentOutOfRangeException>(
                    () => FestivalCalendar.GetPhase(day, OpenMinute, DaysPerSeason, bad, OpenMinute, CloseMinute), Text(bad));
                Assert.Throws<ArgumentOutOfRangeException>(
                    () => FestivalCalendar.GetNextFestivalDay(day, DaysPerSeason, bad), Text(bad));
                Assert.Throws<ArgumentOutOfRangeException>(
                    () => FestivalCalendar.IsFestivalEve(day, DaysPerSeason, bad), Text(bad));
            }

            // 닫는 시간이 여는 시간과 같거나 앞이다.
            Assert.Throws<ArgumentOutOfRangeException>(
                () => FestivalCalendar.GetPhase(day, OpenMinute, DaysPerSeason, DayOfSeason, OpenMinute, OpenMinute));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => FestivalCalendar.GetPhase(day, OpenMinute, DaysPerSeason, DayOfSeason, CloseMinute, OpenMinute));

            // 축제 날이 아니어도 인자를 먼저 본다.
            Assert.Throws<ArgumentOutOfRangeException>(
                () => FestivalCalendar.GetPhase(DayBeforeFirst, OpenMinute, DaysPerSeason, DayOfSeason, CloseMinute, OpenMinute));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => FestivalCalendar.IsFestivalEve(DayBeforeFirst, DaysPerSeason, dayPastSeason));
        }

        [Test]
        public void IsFestivalEve_OnNineteenthOfEachSeason_IsTrue()
        {
            int[] days = { 19, 47, 75, 103, 131, 467 };
            foreach (int day in days)
            {
                Assert.IsTrue(IsFestivalEve(day), Text(day));
            }
        }

        [Test]
        public void IsFestivalEve_OnOtherDays_IsFalse()
        {
            int[] days = { 1, 18, 20, 21, 28, 29, 46, 48, 112, 113 };
            foreach (int day in days)
            {
                Assert.IsFalse(IsFestivalEve(day), Text(day));
            }

            // 첫날보다 앞은 던지지 않고 false 다.
            Assert.IsFalse(IsFestivalEve(0));
            Assert.IsFalse(IsFestivalEve(-8));

            var eves = new List<int>();
            for (int day = 1; day <= DaysPerYear; day++)
            {
                if (IsFestivalEve(day))
                {
                    eves.Add(day);
                }
            }

            CollectionAssert.AreEqual(new[] { 19, 47, 75, 103 }, eves);
            foreach (int eve in eves)
            {
                Assert.IsTrue(IsFestivalDay(eve + 1), Text(eve));
            }
        }

        [Test]
        public void IsFestivalEve_FairOnFirstOfSeason_IsLastDayOfPreviousSeason()
        {
            int[] eves = { 28, 56, 84, 112 };
            foreach (int day in eves)
            {
                Assert.IsTrue(FestivalCalendar.IsFestivalEve(day, DaysPerSeason, FirstDayOfSeason), Text(day));
            }

            int[] others = { 1, 27, 29 };
            foreach (int day in others)
            {
                Assert.IsFalse(FestivalCalendar.IsFestivalEve(day, DaysPerSeason, FirstDayOfSeason), Text(day));
            }

            // 내일이 날 1 의 축제여도 첫날보다 앞은 전날이 아니다.
            Assert.IsTrue(FestivalCalendar.IsFestivalDay(DayBeforeFirst + 1, DaysPerSeason, FirstDayOfSeason));
            Assert.IsFalse(FestivalCalendar.IsFestivalEve(DayBeforeFirst, DaysPerSeason, FirstDayOfSeason));

            // 축제가 계절의 마지막 날이면 전날은 27일이다.
            Assert.IsTrue(FestivalCalendar.IsFestivalEve(27, DaysPerSeason, LastDayOfSeason));
            Assert.IsTrue(FestivalCalendar.IsFestivalEve(55, DaysPerSeason, LastDayOfSeason));
        }

        private static bool IsFestivalDay(int day)
        {
            return FestivalCalendar.IsFestivalDay(day, DaysPerSeason, DayOfSeason);
        }

        private static bool IsFestivalEve(int day)
        {
            return FestivalCalendar.IsFestivalEve(day, DaysPerSeason, DayOfSeason);
        }

        private static FestivalPhase GetPhase(int day, int minuteOfDay)
        {
            return FestivalCalendar.GetPhase(day, minuteOfDay, DaysPerSeason, DayOfSeason, OpenMinute, CloseMinute);
        }

        private static int GetNextFestivalDay(int day)
        {
            return FestivalCalendar.GetNextFestivalDay(day, DaysPerSeason, DayOfSeason);
        }

        private static string Text(int value)
        {
            return "값 " + value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
