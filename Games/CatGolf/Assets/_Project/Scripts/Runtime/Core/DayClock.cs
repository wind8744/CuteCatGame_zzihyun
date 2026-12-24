using System;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.Core
{
    /// <summary>
    /// 기기의 시계와 시간대로 본 오늘 (DailyCalendar 의 번호). 사람이 폰에서 보는 날짜와 같다. 시계는 저장(SaveSystem)과 같은 것을 받는다.
    /// 시계를 돌리면 돌린 날이다. 막거나 벌하지 않는다: 연속 보상이 없어 속여서 얻을 것도 없다.
    /// </summary>
    public sealed class DayClock
    {
        private readonly Func<long> _utcNow;
        private readonly Func<TimeZoneInfo> _zone;

        /// <param name="utcNow">지금의 유닉스 시각 (초).</param>
        /// <param name="zone">기기의 시간대. null 이면 기기에서 읽는다.</param>
        public DayClock(Func<long> utcNow, Func<TimeZoneInfo> zone = null)
        {
            _utcNow = utcNow ?? throw new ArgumentNullException(nameof(utcNow));
            _zone = zone ?? ReadZone;
        }

        public int Today => DailyCalendar.DayOf(DateTimeOffset.FromUnixTimeSeconds(_utcNow()), _zone());

        // .NET 은 시간대를 한 번 읽고 기억한다. 앱을 켜 둔 채 비행기에서 내린 사람의 오늘이 맞게 다시 읽는다.
        private static TimeZoneInfo ReadZone()
        {
            TimeZoneInfo.ClearCachedData();
            return TimeZoneInfo.Local;
        }
    }
}
