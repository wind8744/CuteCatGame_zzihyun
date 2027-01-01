using System;
using NUnit.Framework;
using CatGames.Core.Calendar;

namespace CatGames.Core.Editor.Tests
{
    /// <summary>오늘을 아는 시계: 시간대를 드물게 읽어도 날짜는 언제나 달력과 같다.</summary>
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

        [TestCase(1969, 12, 31)]
        [TestCase(1999, 12, 31)]
        [TestCase(2000, 1, 1)]
        [TestCase(2028, 2, 29)]
        [TestCase(2096, 12, 31)]
        public void Today_CountsFromTheFirstDayOf2000(int year, int month, int day)
        {
            int expected = (new DateTime(year, month, day) - new DateTime(2000, 1, 1)).Days;
            foreach (int hour in new[] { 0, 12, 23 })
            {
                _now = At(year, month, day, hour, 59);
                _clock.Refresh();
                Assert.AreEqual(expected, _clock.Today, hour + "시");
            }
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
        public void Today_WhenTheClockIsTurned_IsTheDayItWasTurnedTo([Values(-400, -3, -1, 1, 3, 400)] int days)
        {
            int today = _clock.Today;
            _now += days * Day;
            Assert.AreEqual(today + days, _clock.Today);
        }

        [Test]
        public void Refresh_AfterFlyingAway_IsTheDateOfThatPlace()
        {
            _now = At(2026, 6, 10, 20, 0);
            int today = _clock.Today;
            _zone = Zone(9);
            _clock.Refresh();
            Assert.AreEqual(today + 1, _clock.Today);
            _now = At(2026, 6, 10, 5, 0);
            _zone = Zone(-10);
            _clock.Refresh();
            Assert.AreEqual(today - 1, _clock.Today);
        }

        /// <summary>봄에 시계가 한 시간 앞으로 가면 그날의 자정은 한 시간 일찍 온다. 화면을 연 채 새벽을 넘겨도 맞다. 시계를 거꾸로 돌려도 그렇다.</summary>
        [Test]
        public void Today_AllThroughTheYearOfAZoneWithSummerTime_IsTheDateOfTheCalendar([Values(1, -1)] int way)
        {
            TimeZoneInfo.TransitionTime spring = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 29);
            TimeZoneInfo.TransitionTime autumn = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 3, 0, 0), 10, 25);
            TimeZoneInfo.AdjustmentRule rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(new DateTime(2020, 1, 1), new DateTime(2030, 12, 31), TimeSpan.FromHours(1), spring, autumn);
            _zone = TimeZoneInfo.CreateCustomTimeZone("Test+1", TimeSpan.FromHours(1), "Test+1", "Test+1", "Test+2", new[] { rule });
            long first = At(2026, 1, 1, 0, 0);
            long last = At(2027, 1, 1, 0, 0);
            for (_now = way > 0 ? first : last; _now >= first && _now <= last; _now += way * Hour / 2L)
            {
                DateTime local = TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(_now), _zone).DateTime;
                Assert.AreEqual((local.Date - new DateTime(2000, 1, 1)).Days, _clock.Today, DateTimeOffset.FromUnixTimeSeconds(_now).ToString("u"));
            }
        }

        [Test]
        public void Today_WithoutAZone_IsTheDateOfThisMachine()
        {
            DateTime local = DateTimeOffset.FromUnixTimeSeconds(_now).LocalDateTime;
            Assert.AreEqual((local.Date - new DateTime(2000, 1, 1)).Days, new DayClock(() => _now).Today);
            Assert.AreEqual((int)TimeZoneInfo.Local.GetUtcOffset(DateTimeOffset.FromUnixTimeSeconds(_now)).TotalSeconds, DeviceZone.ReadOffset(_now));
        }

        private static TimeZoneInfo Zone(int hours) => TimeZoneInfo.CreateCustomTimeZone("Test" + hours, TimeSpan.FromHours(hours), "Test", "Test");

        private static long At(int year, int month, int day, int hour, int minute)
        {
            return new DateTimeOffset(year, month, day, hour, minute, 0, TimeSpan.Zero).ToUnixTimeSeconds();
        }
    }
}
