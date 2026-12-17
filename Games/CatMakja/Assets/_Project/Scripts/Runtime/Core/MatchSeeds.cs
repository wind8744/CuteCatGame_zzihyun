namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 경기의 씨앗이 나오는 흐름. 앱을 켜 둔 동안 씬을 넘어 이어지고 경기마다 전진한다. 저장하지 않는다: 앱을 다시 켜면 다른 판이다.
    /// 오늘의 골목처럼 조건이 씨앗을 정한 경기는 이 흐름을 쓰지 않는다. 테스트는 정한 값으로 만들어 등록한다.
    /// </summary>
    public sealed class MatchSeeds
    {
        private const uint Step = 7919u;

        private uint _next;

        /// <summary>first 부터 시작한다. 0 은 "정하지 않음" 으로 읽히므로 쓰지 않는다.</summary>
        public MatchSeeds(uint first)
        {
            _next = first == 0u ? Step : first;
        }

        /// <summary>이번 경기의 씨앗을 꺼내고 다음으로 넘어간다. 0 은 나오지 않는다.</summary>
        public uint Next()
        {
            uint seed = _next;
            _next += Step;
            if (_next == 0u) _next = Step;
            return seed;
        }
    }
}
