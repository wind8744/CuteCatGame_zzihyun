using System;
using System.Collections.Generic;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 야생의 작은 동물이 오는 날을 정하는 식을 Unity 없이 확인한다: 날 1 에는 아무도 없고, 달력의 한 주에 종마다 정확히 이틀이다.
    /// 골든 값은 한 번 정해지면 고치지 않는다: 값이 바뀌면 모든 날의 나타남이 바뀐다.
    /// </summary>
    public sealed class PetVisitsTests
    {
        // 빌더가 쓰는 씨앗. 여기서는 테스트의 상수다.
        private const int BuilderSeed = 9003;
        private const int OtherSeed = 9004;

        private const int PetCount = 3;
        private const int ScannedPetCount = 6;
        private const int ScannedSeedCount = 200;

        private const int FirstDay = 1;
        private const int DaysPerWeek = 7;
        private const int VisitsPerWeek = 2;

        // 3번: 주 1 부터 주 63 까지 (날 8 ~ 448).
        private const int LastScannedWeek = 63;

        // 5번: 골든을 견주는 날 (첫 세 주).
        private const int LastGoldenDay = 21;

        // 6·7번: 두 일정을 견주는 날 (열여섯 주).
        private const int LastComparedDay = 112;

        // 8번: 예순네 주. 종마다 128번 오고 이웃한 오는 날의 틈은 많아야 11일이다 (한 주의 첫 이틀과 다음 주의 끝 이틀).
        private const int LastLongDay = 448;
        private const int LongVisitCount = 128;
        private const int MaxGapDays = 11;

        [Test]
        public void IsVisitDay_DayOne_IsFalseForEveryPetAndSeed()
        {
            for (int seed = 0; seed < ScannedSeedCount; seed++)
            {
                for (int pet = 0; pet < ScannedPetCount; pet++)
                {
                    Assert.IsFalse(PetVisits.IsVisitDay(FirstDay, pet, seed), "씨앗 " + seed + ", 종 " + pet);
                }
            }

            Assert.AreEqual(FirstDay + 1, PetVisits.FirstVisitDay);
        }

        [Test]
        public void IsVisitDay_DayBelowOne_IsFalse()
        {
            int[] days = { 0, -1, int.MinValue };

            foreach (int day in days)
            {
                for (int pet = 0; pet < PetCount; pet++)
                {
                    Assert.IsFalse(PetVisits.IsVisitDay(day, pet, BuilderSeed), "날 " + day + ", 종 " + pet);
                }
            }
        }

        [Test]
        public void IsVisitDay_EveryLaterWeek_HasExactlyTwoDays()
        {
            int[] seeds = { 1, 2, BuilderSeed };

            foreach (int seed in seeds)
            {
                for (int pet = 0; pet < PetCount; pet++)
                {
                    for (int week = 1; week <= LastScannedWeek; week++)
                    {
                        Assert.AreEqual(
                            VisitsPerWeek, CountVisits(week * DaysPerWeek + 1, (week + 1) * DaysPerWeek, pet, seed),
                            "씨앗 " + seed + ", 종 " + pet + ", 주 " + week);
                    }
                }
            }

            Assert.AreEqual(DaysPerWeek, PetVisits.DaysPerWeek);
            Assert.AreEqual(VisitsPerWeek, PetVisits.VisitsPerWeek);
        }

        [Test]
        public void IsVisitDay_FirstWeek_HasAtMostTwoAndNeverDayOne()
        {
            for (int seed = 0; seed < ScannedSeedCount; seed++)
            {
                for (int pet = 0; pet < PetCount; pet++)
                {
                    // 첫 주의 이틀 가운데 하나가 날 1 에 걸리면 그날은 빠진다. 그래서 하루이거나 이틀이다.
                    int visits = CountVisits(FirstDay, DaysPerWeek, pet, seed);
                    Assert.IsTrue(visits == 1 || visits == VisitsPerWeek, "씨앗 " + seed + ", 종 " + pet + " = " + visits);
                    Assert.IsFalse(PetVisits.IsVisitDay(FirstDay, pet, seed), "씨앗 " + seed + ", 종 " + pet);
                }
            }
        }

        [Test]
        public void IsVisitDay_BuilderSeed_MatchesGoldenDays()
        {
            // 한 번 통과한 뒤에는 고치지 않는다. 연산의 순서나 주사위의 자리가 바뀌면 여기가 깨진다.
            CollectionAssert.AreEqual(new[] { 2, 4, 9, 14, 16, 17 }, ListVisits(FirstDay, LastGoldenDay, 0, BuilderSeed));
            CollectionAssert.AreEqual(new[] { 5, 6, 11, 14, 17, 20 }, ListVisits(FirstDay, LastGoldenDay, 1, BuilderSeed));
            CollectionAssert.AreEqual(new[] { 3, 7, 8, 9, 19, 20 }, ListVisits(FirstDay, LastGoldenDay, 2, BuilderSeed));
        }

        [Test]
        public void IsVisitDay_DifferentSeeds_GiveDifferentSchedules()
        {
            List<int> first = ListVisits(FirstDay, LastComparedDay, 0, BuilderSeed);
            List<int> second = ListVisits(FirstDay, LastComparedDay, 0, OtherSeed);

            CollectionAssert.AreNotEqual(first, second);
        }

        [Test]
        public void IsVisitDay_DifferentPets_UseDifferentDice()
        {
            List<int> sparrow = ListVisits(FirstDay, LastComparedDay, 0, BuilderSeed);
            List<int> squirrel = ListVisits(FirstDay, LastComparedDay, 1, BuilderSeed);
            List<int> otter = ListVisits(FirstDay, LastComparedDay, 2, BuilderSeed);

            CollectionAssert.AreNotEqual(sparrow, squirrel);
            CollectionAssert.AreNotEqual(sparrow, otter);
            CollectionAssert.AreNotEqual(squirrel, otter);
        }

        [Test]
        public void IsVisitDay_BuilderSeed_LongestGapIsAtMostEleven()
        {
            for (int pet = 0; pet < PetCount; pet++)
            {
                List<int> days = ListVisits(FirstDay, LastLongDay, pet, BuilderSeed);

                Assert.AreEqual(LongVisitCount, days.Count, "종 " + pet + " 의 오는 날의 수");
                for (int i = 1; i < days.Count; i++)
                {
                    Assert.LessOrEqual(days[i] - days[i - 1], MaxGapDays, "종 " + pet + ": 날 " + days[i - 1] + " → " + days[i]);
                }
            }
        }

        [Test]
        public void IsVisitDay_NegativePetIndex_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PetVisits.IsVisitDay(2, -1, BuilderSeed));

            // 날짜보다 번호를 먼저 본다.
            Assert.Throws<ArgumentOutOfRangeException>(() => PetVisits.IsVisitDay(FirstDay, -1, BuilderSeed));
        }

        [Test]
        public void IsVisitDay_HugeDay_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => PetVisits.IsVisitDay(int.MaxValue, 0, BuilderSeed));
            Assert.DoesNotThrow(() => PetVisits.IsVisitDay(int.MaxValue, 2, BuilderSeed));

            // 같은 입력은 같은 답이다.
            Assert.AreEqual(
                PetVisits.IsVisitDay(int.MaxValue, 2, BuilderSeed), PetVisits.IsVisitDay(int.MaxValue, 2, BuilderSeed));
        }

        // fromDay 부터 toDay 까지(둘 다 포함) 오는 날의 목록.
        private static List<int> ListVisits(int fromDay, int toDay, int petIndex, int seed)
        {
            var days = new List<int>();
            for (int day = fromDay; day <= toDay; day++)
            {
                if (PetVisits.IsVisitDay(day, petIndex, seed))
                {
                    days.Add(day);
                }
            }

            return days;
        }

        private static int CountVisits(int fromDay, int toDay, int petIndex, int seed)
        {
            return ListVisits(fromDay, toDay, petIndex, seed).Count;
        }
    }
}
