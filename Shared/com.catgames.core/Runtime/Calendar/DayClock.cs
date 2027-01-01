using System;

namespace CatGames.Core.Calendar
{
    /// <summary>
    /// 기기의 시계와 시간대로 본 오늘. 사람이 폰에서 보는 날짜와 같고, 2000-01-01 이 0 인 번호다 (그 앞은 음수). 시계는 저장(SaveSystem)과 같은 것을 받는다.
    /// 시계를 돌리면 돌린 날이다. 막을지는 게임이 정한다.
    /// 시간대를 읽는 것은 느릴 수 있어 Refresh 와 날이 바뀔 때만 읽는다. Today 는 초를 견주기만 하므로 되풀이해 물어도 된다.
    /// </summary>
    public sealed class DayClock
    {
        private const long DaySeconds = 86_400L;

        // 1970-01-01 부터 2000-01-01 까지의 날
        private const long FirstDay = 10_957L;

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

        /// <summary>시간대를 다시 읽는다: 날짜를 보이는 화면을 열 때와 앱이 앞으로 돌아왔을 때.</summary>
        public void Refresh()
        {
            Read(_utcNow());
        }

        private void Read(long now)
        {
            long local = now + _readOffset(now);
            long day = local / DaySeconds;

            // 나눗셈은 0 쪽으로 자른다. 1970년 앞에서도 그날의 처음으로 내린다.
            if (local % DaySeconds < 0L) day--;
            _today = (int)(day - FirstDay);
            long midnight = now - (local - day * DaySeconds);
            _from = Math.Max(midnight, now - LongestTrust);
            _until = Math.Min(midnight + DaySeconds, now + LongestTrust);
        }
    }
}
