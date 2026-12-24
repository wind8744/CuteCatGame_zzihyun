using System;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.Core
{
    /// <summary>
    /// 기기의 시계와 시간대로 본 오늘 (DailyCalendar 의 번호). 사람이 폰에서 보는 날짜와 같다. 시계는 저장(SaveSystem)과 같은 것을 받는다.
    /// 시계를 돌리면 돌린 날이다. 막거나 벌하지 않는다: 연속 보상이 없어 속여서 얻을 것도 없다.
    /// 시간대를 읽는 것은 느릴 수 있어 Refresh 와 날이 바뀔 때만 읽는다. Today 는 초를 견주기만 하므로 되풀이해 물어도 된다.
    /// </summary>
    public sealed class DayClock
    {
        private const long DaySeconds = 86_400L;

        // 이만큼 지나면 한 번 더 읽는다: 켜 둔 채 여름 시간이 시작되면 자정이 한 시간 당겨진다
        private const long LongestTrust = 3_600L;

        private readonly Func<long> _utcNow;
        private readonly Func<long, int> _readOffset;

        // _today 가 맞는 동안 (유닉스 초, 끝은 들지 않는다). 처음에는 비어 있어 첫 물음에 읽는다.
        private long _from;
        private long _until;
        private int _today;

        /// <param name="utcNow">지금의 유닉스 시각 (초).</param>
        /// <param name="zone">기기의 시간대. null 이면 기기에서 읽는다.</param>
        public DayClock(Func<long> utcNow, Func<TimeZoneInfo> zone = null)
        {
            _utcNow = utcNow ?? throw new ArgumentNullException(nameof(utcNow));
            _readOffset = zone == null ? DeviceZone.ReadOffset : utc => DeviceZone.OffsetOf(zone(), utc);
        }

        public int Today
        {
            get
            {
                long now = _utcNow();
                if (now < _from || now >= _until) Read(now);
                return _today;
            }
        }

        /// <summary>시간대를 다시 읽는다: 창을 열 때, 앱이 앞으로 돌아왔을 때, 오늘의 홀을 시작할 때.</summary>
        public void Refresh()
        {
            Read(_utcNow());
        }

        private void Read(long now)
        {
            long offset = _readOffset(now);
            DateTime local = DateTimeOffset.FromUnixTimeSeconds(now + offset).UtcDateTime;
            _today = DailyCalendar.DayOf(local);
            long midnight = now - (long)local.TimeOfDay.TotalSeconds;
            _from = midnight;
            _until = Math.Min(midnight + DaySeconds, now + LongestTrust);
        }
    }
}
