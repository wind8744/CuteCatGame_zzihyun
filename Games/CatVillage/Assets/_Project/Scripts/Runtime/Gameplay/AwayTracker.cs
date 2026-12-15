using System;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>실제 시각의 틈을 넘길 날 수로 바꾼다. 하루에 못 미치는 틈은 버리고, 넘길 날은 가져갈 때까지 상한 안에서 쌓아 둔다.</summary>
    public sealed class AwayTracker
    {
        // 본 적이 있는 기준 시각의 가장 이른 값. 0 은 "없음"이라 쓰지 않는다.
        private const long EarliestAnchorUnix = 1L;

        private readonly int _secondsPerDay;
        private readonly int _maxDays;

        // 0 이면 "본 적 없음"이다 (새 게임). 그때는 틈을 세지 않는다.
        private long _lastSeenUnix;
        private int _pendingDays;

        public AwayTracker(int secondsPerDay, int maxDays)
        {
            if (secondsPerDay < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(secondsPerDay));
            }

            if (maxDays < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDays));
            }

            _secondsPerDay = secondsPerDay;
            _maxDays = maxDays;
        }

        /// <summary>넘기려고 쌓아 둔 날 수. 0 이상 상한 이하다.</summary>
        public int PendingDays => _pendingDays;

        /// <summary>마지막으로 본 시각 (UTC 유닉스 초). 본 적이 없으면 0.</summary>
        public long LastSeenUnix => _lastSeenUnix;

        /// <summary>
        /// 틈의 기준 시각 (UTC 유닉스 초) = 마지막으로 본 시각 − 대기 중인 날 × 하루. 본 적이 없으면 0 ("없음").
        /// 새 AwayTracker 가 Restart 로 이 값에서 시작해 한 번 Observe 하면 대기 중이던 날과 그 뒤의 틈이 함께 세어진다:
        /// floor((p·D + g) / D) = p + floor(g / D). 저장에는 이 한 칸만 싣는다 (세이브 섹션 "clock" 버전 2).
        /// </summary>
        public long AnchorUnix
        {
            get
            {
                if (_lastSeenUnix <= 0L)
                {
                    return 0L;
                }

                // 본 적이 있으면 0 이하로 내려가지 않는다. 0 은 "본 적 없음"으로 읽힌다 (유닉스 0 초 언저리의 시계에서만 닿는다).
                long anchor = _lastSeenUnix - ((long)_pendingDays * _secondsPerDay);
                return Math.Max(EarliestAnchorUnix, anchor);
            }
        }

        /// <summary>
        /// 마지막으로 본 시각을 정하고 대기를 비운다. 세이브의 기준 시각(없으면 저장 시각)으로 부른다. 0 이하면 "본 적 없음"이다 (새 게임).
        /// 대기 중이던 날은 기준 시각에 들어 있어 다음 Observe 가 다시 센다.
        /// </summary>
        public void Restart(long lastSeenUnix)
        {
            _lastSeenUnix = Math.Max(0L, lastSeenUnix);
            _pendingDays = 0;
        }

        /// <summary>지금 시각을 알린다. 마지막으로 본 시각과의 틈에서 온전한 하루들을 세어 대기에 더하고, 지금을 마지막으로 본 시각으로 삼는다.</summary>
        public void Observe(long nowUnix)
        {
            long now = Math.Max(0L, nowUnix);

            // 본 적이 있을 때만 틈을 센다. 시계를 뒤로 돌린 음수의 틈은 0 일이다.
            if (_lastSeenUnix > 0L)
            {
                int days = CountDays(now - _lastSeenUnix, _secondsPerDay, _maxDays);
                if (days > 0)
                {
                    // 뺄셈으로 견준다. 더한 뒤에 상한과 비교하면 int 가 넘칠 수 있다.
                    _pendingDays = days >= _maxDays - _pendingDays ? _maxDays : _pendingDays + days;
                }
            }

            // 틈은 여기서 소비된다. 하루에 못 미친 나머지도 함께 버려지고, 같은 틈을 다시 세지 않는다.
            _lastSeenUnix = now;
        }

        /// <summary>대기 중인 날 수를 돌려주고 0 으로 만든다.</summary>
        public int TakePending()
        {
            int days = _pendingDays;
            _pendingDays = 0;
            return days;
        }

        /// <summary>min(maxDays, floor(elapsedSeconds / secondsPerDay)). elapsedSeconds 가 0 이하면 0. 순수 함수다.</summary>
        public static int CountDays(long elapsedSeconds, int secondsPerDay, int maxDays)
        {
            if (secondsPerDay < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(secondsPerDay));
            }

            if (maxDays < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxDays));
            }

            if (elapsedSeconds <= 0L)
            {
                return 0;
            }

            // long 으로 나누고 상한과 견준 뒤에 int 로 줄인다. 아주 긴 틈도 상한이 답이다.
            long days = elapsedSeconds / secondsPerDay;
            return days >= maxDays ? maxDays : (int)days;
        }
    }
}
