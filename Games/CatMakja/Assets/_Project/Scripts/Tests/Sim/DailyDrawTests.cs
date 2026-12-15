using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.Sim
{
    /// <summary>오늘의 골목의 뽑기: 같은 날은 언제 어디서나 같고, 이틀 내리 같은 코스가 나오지 않고, 모든 것이 고루 나온다.</summary>
    public sealed class DailyDrawTests
    {
        private const int Courses = 8;
        private const int Mutators = 4;
        private const int Partners = 3;
        private const int ManyDays = 4000;

        // 기대값을 고정한다. 바뀌었다면 이미 깔린 게임과 다른 골목이 같은 날에 나온다는 뜻이다.
        [TestCase(0, "4 1 1 1 1 745929746")]
        [TestCase(9845, "2 2 0 0 0 362335057")]
        [TestCase(9846, "4 1 2 0 0 2790066783")]
        [TestCase(9847, "5 3 0 1 0 388072045")]
        [TestCase(-1, "1 0 2 0 1 2207452462")]
        public void For_FixedDay_NeverChanges(int day, string expected)
        {
            Assert.AreEqual(expected, Text(DailyDraw.For(day, Courses, Mutators, Partners)));
        }

        [Test]
        public void For_ConsecutiveDays_NeverRepeatCourseOrRule()
        {
            DailyDraw before = Draw(-ManyDays);
            for (int day = -ManyDays + 1; day < ManyDays; day++)
            {
                DailyDraw now = Draw(day);
                Assert.AreNotEqual(before.Course, now.Course, "날 " + day);
                Assert.AreNotEqual(before.Mutator, now.Mutator, "날 " + day);
                Assert.AreNotEqual(before.Seed, now.Seed, "날 " + day);
                before = now;
            }
        }

        [Test]
        public void For_EveryBag_HoldsEverythingOnce()
        {
            for (int bag = 0; bag < 200; bag++)
            {
                var courses = new HashSet<int>();
                for (int i = 0; i < Courses; i++) courses.Add(Draw(bag * Courses + i).Course);
                Assert.AreEqual(Courses, courses.Count, "주머니 " + bag);
            }
        }

        [Test]
        public void For_OverTheYears_TurnsAndRunnersAreEven()
        {
            int first = 0;
            int swaps = 0;
            for (int day = 0; day < ManyDays; day++)
            {
                if (Draw(day).PlayerRunsFirst) first++;
                if (Draw(day).SwapsEnemies) swaps++;
            }

            Assert.AreEqual(0.5f, (float)first / ManyDays, 0.05f);
            Assert.AreEqual(0.5f, (float)swaps / ManyDays, 0.05f);
        }

        [Test]
        public void For_NothingToDraw_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => DailyDraw.For(0, 0, Mutators, Partners));
        }

        [Test]
        public void For_SmallLists_StayInside()
        {
            for (int day = -20; day < 20; day++)
            {
                DailyDraw draw = DailyDraw.For(day, 2, 0, 1);
                Assert.That(draw.Course, Is.InRange(0, 1));
                Assert.AreEqual(0, draw.Mutator);
                Assert.AreEqual(0, draw.Partner);
            }
        }

        private static DailyDraw Draw(int day)
        {
            return DailyDraw.For(day, Courses, Mutators, Partners);
        }

        private static string Text(DailyDraw draw)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4} {5}", draw.Course, draw.Mutator, draw.Partner, draw.SwapsEnemies ? 1 : 0, draw.PlayerRunsFirst ? 1 : 0, draw.Seed);
        }
    }
}
