using System;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 날짜에서 계절, 계절 안의 날, 해, 날씨를 구하는 순수 함수를 확인한다.
    /// 날씨의 주사위는 기준 구현을 돌린 값(골든)과 견준다. 이 값이 바뀌면 모든 날의 날씨가 바뀐 것이다.
    /// </summary>
    public sealed class GameCalendarTests
    {
        private const int DaysPerSeason = 28;
        private const int ShortSeasonLength = 7;

        // 빌더가 에셋에 넣는 날씨의 씨앗. 골든은 이 씨앗의 값이다.
        private const int WeatherSeed = 289633;
        private const int OtherSeed = -7;

        private const int LastGoldenRunDay = 14;
        private const int FirstRainySeasonStartDay = 449;
        private const int ClampedSaveDay = 999999;
        private const int NegativeDay = -5;

        private const int ManyDays = 2000;
        private const int MinDistinctRolls = 90;

        // 문턱을 보는 테스트가 쓰는 날. 첫날이 아니면 된다.
        private const int OrdinaryDay = 5;
        private const int SecondDay = 2;

        private const int MeasuredCallCount = 200;

        [TestCase(1, Season.Spring)]
        [TestCase(28, Season.Spring)]
        [TestCase(29, Season.Summer)]
        [TestCase(56, Season.Summer)]
        [TestCase(57, Season.Autumn)]
        [TestCase(84, Season.Autumn)]
        [TestCase(85, Season.Winter)]
        [TestCase(112, Season.Winter)]
        [TestCase(113, Season.Spring)]
        [TestCase(999999, Season.Autumn)]
        public void GetSeason_Day_ReturnsSeasonOfThatDay(int day, Season expected)
        {
            Assert.AreEqual(expected, GameCalendar.GetSeason(day, DaysPerSeason));
        }

        [TestCase(1, 1)]
        [TestCase(28, 28)]
        [TestCase(29, 1)]
        [TestCase(112, 28)]
        [TestCase(113, 1)]
        [TestCase(999999, 7)]
        public void GetDayOfSeason_Day_CountsFromOne(int day, int expected)
        {
            Assert.AreEqual(expected, GameCalendar.GetDayOfSeason(day, DaysPerSeason));
        }

        [TestCase(1, 1)]
        [TestCase(112, 1)]
        [TestCase(113, 2)]
        [TestCase(224, 2)]
        [TestCase(999999, 8929)]
        public void GetYear_Day_CountsFromOne(int day, int expected)
        {
            Assert.AreEqual(expected, GameCalendar.GetYear(day, DaysPerSeason));
        }

        [TestCase(1, 0)]
        [TestCase(29, 1)]
        [TestCase(113, 4)]
        [TestCase(449, 16)]
        public void GetSeasonIndex_Day_KeepsCountingAcrossYears(int day, int expected)
        {
            Assert.AreEqual(expected, GameCalendar.GetSeasonIndex(day, DaysPerSeason));
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void Calendar_DayBelowOne_IsTreatedAsFirstDay(int day)
        {
            // HUD 가 던지지 않게 첫날로 본다.
            Assert.AreEqual(Season.Spring, GameCalendar.GetSeason(day, DaysPerSeason));
            Assert.AreEqual(1, GameCalendar.GetDayOfSeason(day, DaysPerSeason));
            Assert.AreEqual(1, GameCalendar.GetYear(day, DaysPerSeason));
            Assert.AreEqual(0, GameCalendar.GetSeasonIndex(day, DaysPerSeason));
        }

        [Test]
        public void Calendar_OtherSeasonLength_UsesGivenLength()
        {
            Assert.AreEqual(Season.Summer, GameCalendar.GetSeason(8, ShortSeasonLength));
            Assert.AreEqual(1, GameCalendar.GetDayOfSeason(8, ShortSeasonLength));

            // 계절이 이레면 한 해가 28일이다. 28 을 코드에 박은 구현은 날 29 를 여름의 첫날로 본다.
            Assert.AreEqual(Season.Spring, GameCalendar.GetSeason(29, ShortSeasonLength));
            Assert.AreEqual(1, GameCalendar.GetDayOfSeason(29, ShortSeasonLength));
            Assert.AreEqual(2, GameCalendar.GetYear(29, ShortSeasonLength));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Calendar_InvalidSeasonLength_Throws(int daysPerSeason)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.GetSeasonIndex(OrdinaryDay, daysPerSeason));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.GetSeason(OrdinaryDay, daysPerSeason));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.GetDayOfSeason(OrdinaryDay, daysPerSeason));
            Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.GetYear(OrdinaryDay, daysPerSeason));
        }

        [Test]
        public void RollWeather_KnownInputs_MatchGoldenValues()
        {
            int[] firstDays = { 94, 52, 85, 90, 75, 62, 69, 56, 61, 57, 35, 14, 57, 93 };
            Assert.AreEqual(LastGoldenRunDay, firstDays.Length, "준비: 날 1 부터 14 까지의 골든");
            for (int i = 0; i < firstDays.Length; i++)
            {
                int day = GameCalendar.FirstDay + i;
                Assert.AreEqual(firstDays[i], GameCalendar.RollWeather(day, WeatherSeed), "날 " + day);
            }

            Assert.AreEqual(3, GameCalendar.RollWeather(FirstRainySeasonStartDay, WeatherSeed));
            Assert.AreEqual(39, GameCalendar.RollWeather(ClampedSaveDay, WeatherSeed));
            Assert.AreEqual(24, GameCalendar.RollWeather(NegativeDay, WeatherSeed));
            Assert.AreEqual(2, GameCalendar.RollWeather(int.MaxValue, WeatherSeed));
            Assert.AreEqual(95, GameCalendar.RollWeather(3, OtherSeed));
        }

        [Test]
        public void RollWeather_ManyDays_StaysInRangeAndVaries()
        {
            int[] seeds = { 0, 1, WeatherSeed };
            foreach (int seed in seeds)
            {
                var seen = new bool[GameCalendar.PercentScale];
                int distinct = 0;
                for (int day = GameCalendar.FirstDay; day <= ManyDays; day++)
                {
                    int roll = GameCalendar.RollWeather(day, seed);
                    Assert.GreaterOrEqual(roll, 0, "씨앗 " + seed + ", 날 " + day);
                    Assert.Less(roll, GameCalendar.PercentScale, "씨앗 " + seed + ", 날 " + day);
                    if (!seen[roll])
                    {
                        seen[roll] = true;
                        distinct++;
                    }
                }

                // 상수를 돌려주는 구현을 잡는다.
                Assert.GreaterOrEqual(distinct, MinDistinctRolls, "씨앗 " + seed + " 의 주사위가 고르게 나오지 않는다");
            }
        }

        [TestCase(24, 25, 0, Weather.Rain)]
        [TestCase(25, 25, 0, Weather.Clear)]
        [TestCase(0, 0, 30, Weather.Snow)]
        [TestCase(29, 0, 30, Weather.Snow)]
        [TestCase(30, 0, 30, Weather.Clear)]
        [TestCase(19, 20, 30, Weather.Rain)]
        [TestCase(20, 20, 30, Weather.Snow)]
        public void PickWeather_RollAroundThresholds_FollowsInequalities(
            int roll, int rainPercent, int snowPercent, Weather expected)
        {
            Assert.AreEqual(expected, GameCalendar.PickWeather(OrdinaryDay, roll, rainPercent, snowPercent));
        }

        [TestCase(1)]
        [TestCase(0)]
        public void PickWeather_FirstDay_IsAlwaysClear(int day)
        {
            Assert.AreEqual(Weather.Clear, GameCalendar.PickWeather(day, 0, GameCalendar.PercentScale, 0));

            // 같은 주사위와 확률로 둘째 날은 비다. 맑은 것은 첫날이라서다.
            Assert.AreEqual(Weather.Rain, GameCalendar.PickWeather(SecondDay, 0, GameCalendar.PercentScale, 0));
        }

        [TestCase(0, -5, 0, Weather.Clear)]
        [TestCase(99, 250, 0, Weather.Rain)]
        [TestCase(99, 60, 80, Weather.Snow)]
        public void PickWeather_PercentOutOfRange_IsClamped(int roll, int rainPercent, int snowPercent, Weather expected)
        {
            Assert.AreEqual(expected, GameCalendar.PickWeather(OrdinaryDay, roll, rainPercent, snowPercent));
        }

        [Test]
        public void Calendar_RepeatedCalls_DoNotAllocate()
        {
            int day = 0;
            int checksum = 0;
            TestDelegate measured = () =>
            {
                for (int i = 0; i < MeasuredCallCount; i++)
                {
                    day++;
                    int roll = GameCalendar.RollWeather(day, WeatherSeed);
                    checksum += GameCalendar.GetSeasonIndex(day, DaysPerSeason);
                    checksum += (int)GameCalendar.GetSeason(day, DaysPerSeason);
                    checksum += GameCalendar.GetDayOfSeason(day, DaysPerSeason);
                    checksum += GameCalendar.GetYear(day, DaysPerSeason);
                    checksum += roll;
                    checksum += (int)GameCalendar.PickWeather(day, roll, 25, 30);
                }
            };

            // 재는 델리게이트를 미리 한 번 부른다. 처음 불릴 때 한 번만 생기는 할당을 재는 구간 밖으로 뺀다.
            measured();
            Assert.AreEqual(MeasuredCallCount, day, "준비: 미리 부른 호출이 날을 올렸다");

            Assert.That(measured, Is.Not.AllocatingGCMemory());

            Assert.AreEqual(MeasuredCallCount * 2, day, "재는 호출이 여섯 함수를 부르지 않았다");
            Assert.Greater(checksum, 0);
        }
    }
}
