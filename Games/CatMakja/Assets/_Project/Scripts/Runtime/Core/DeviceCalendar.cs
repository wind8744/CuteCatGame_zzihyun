using System;

namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 기기의 시계와 시간대로 본 오늘. 사람이 폰에서 보는 날짜와 같다: 시간대를 바꾸면 그 나라의 오늘이고, 시계를 돌리면 돌린 날이다.
    /// 막거나 벌하지 않는다. 걸린 것이 없는 달력이라 속여서 얻을 것도 없다.
    /// </summary>
    public sealed class DeviceCalendar : ITodaySource
    {
        private readonly Func<DateTime> _utcNow;
        private readonly Func<TimeZoneInfo> _zone;

        public DeviceCalendar()
            : this(() => DateTime.UtcNow, ReadZone)
        {
        }

        /// <summary>시계와 시간대를 넣어 만든다 (시험).</summary>
        public DeviceCalendar(Func<DateTime> utcNow, Func<TimeZoneInfo> zone)
        {
            _utcNow = utcNow ?? throw new ArgumentNullException(nameof(utcNow));
            _zone = zone ?? throw new ArgumentNullException(nameof(zone));
        }

        public CalendarDay Today => CalendarDay.From(TimeZoneInfo.ConvertTimeFromUtc(_utcNow(), _zone()));

        // .NET 은 시간대를 한 번 읽고 기억한다. 앱을 켜 둔 채 비행기에서 내린 사람의 오늘이 맞게 다시 읽는다.
        private static TimeZoneInfo ReadZone()
        {
            TimeZoneInfo.ClearCachedData();
            return TimeZoneInfo.Local;
        }
    }
}
