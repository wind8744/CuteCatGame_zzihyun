using System;
using NUnit.Framework;
using CatGames.CatGolf.Core;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>오늘을 아는 시계: 시간대를 드물게 읽어도 (iOS 에서는 한 번에 화면이 멎을 만큼 걸렸다) 날짜는 언제나 맞다.</summary>
    public sealed class DayClockTests
    {
        private const long Hour = 3_600L;
        private const long Day = 24L * Hour;

        private long _now;
        private TimeZoneInfo _zone;
        private int _reads;
        private DayClock _clock;

        [SetUp]
        public void SetUp()
        {
            _now = At(2026, 6, 10, 9, 0);
            _zone = TimeZoneInfo.Utc;
            _reads = 0;
            _clock = new DayClock(() => _now, () =>
            {
                _reads++;
                return _zone;
            });
        }

        [Test]
        public void Today_AskedAgainAndAgain_ReadsTheZoneOnce()
        {
            int today = _clock.Today;
            for (int i = 0; i < 1_000; i++)
            {
                _now++;
                Assert.AreEqual(today, _clock.Today);
            }

            Assert.AreEqual(1, _reads);
        }

        [Test]
        public void Today_AcrossMidnight_ChangesInThatVerySecond()
        {
            _now = At(2026, 6, 10, 23, 59);
            int today = _clock.Today;
            _now = At(2026, 6, 11, 0, 0) - 1L;
            Assert.AreEqual(today, _clock.Today);
            _now++;
            Assert.AreEqual(today + 1, _clock.Today);
        }

        [Test]
        public void Today_WhenTheClockIsTurnedBack_IsTheEarlierDay()
        {
            int today = _clock.Today;
            _now -= 3L * Day;
            Assert.AreEqual(today - 3, _clock.Today);
        }

        [Test]
        public void Refresh_AfterFlyingAway_IsTheDateOfThatPlace()
        {
            _now = At(2026, 6, 10, 20, 0);
            int today = _clock.Today;
            _zone = TimeZoneInfo.CreateCustomTimeZone("Test+9", TimeSpan.FromHours(9), "Test+9", "Test+9");
            _clock.Refresh();
            Assert.AreEqual(today + 1, _clock.Today);
        }

        /// <summary>봄에 시계가 한 시간 앞으로 가면 그날의 자정은 한 시간 일찍 온다. 창을 연 채 새벽을 넘겨도 한 시간 안에는 맞다.</summary>
        [Test]
        public void Today_AllThroughTheYearOfAZoneWithSummerTime_IsTheDateOfTheCalendar()
        {
            TimeZoneInfo.TransitionTime spring = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 29);
            TimeZoneInfo.TransitionTime autumn = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 3, 0, 0), 10, 25);
            TimeZoneInfo.AdjustmentRule rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(new DateTime(2020, 1, 1), new DateTime(2030, 12, 31), TimeSpan.FromHours(1), spring, autumn);
            _zone = TimeZoneInfo.CreateCustomTimeZone("Test+1", TimeSpan.FromHours(1), "Test+1", "Test+1", "Test+2", new[] { rule });
            for (_now = At(2026, 1, 1, 0, 0); _now < At(2027, 1, 1, 0, 0); _now += Hour / 2L)
            {
                Assert.AreEqual(DailyCalendar.DayOf(DateTimeOffset.FromUnixTimeSeconds(_now), _zone), _clock.Today, DateTimeOffset.FromUnixTimeSeconds(_now).ToString("u"));
            }
        }

        [Test]
        public void DeviceZone_HasTheOffsetOfThisMachine()
        {
            Assert.AreEqual((int)TimeZoneInfo.Local.GetUtcOffset(DateTimeOffset.FromUnixTimeSeconds(_now)).TotalSeconds, DeviceZone.ReadOffset(_now));
        }

        private static long At(int year, int month, int day, int hour, int minute)
        {
            return new DateTimeOffset(year, month, day, hour, minute, 0, TimeSpan.Zero).ToUnixTimeSeconds();
        }
    }
}
