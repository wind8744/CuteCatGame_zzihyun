using System;

namespace CatGames.CatVillage.Core
{
    /// <summary>지금의 실제 시각을 주는 앱 수명 서비스. 이 게임에서 실제 시각을 읽는 유일한 곳이다. 테스트는 시각을 주는 함수를 넣은 것을 먼저 올린다.</summary>
    public sealed class WallClock
    {
        private readonly Func<long> _utcNow;

        /// <summary>utcNow 는 UTC 유닉스 초를 돌려준다. null 이면 기기의 시계를 읽는다.</summary>
        public WallClock(Func<long> utcNow = null)
        {
            _utcNow = utcNow ?? GetSystemUnixSeconds;
        }

        /// <summary>지금의 UTC 유닉스 초. 음수는 0 으로 돌려준다. 할당이 없다.</summary>
        public long GetUtcNowUnix()
        {
            return Math.Max(0L, _utcNow());
        }

        // 세이브 시스템의 기본 시계와 같은 식이다. 저장 시각과 "지금"이 같은 눈금에서 나온다.
        private static long GetSystemUnixSeconds()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }
}
