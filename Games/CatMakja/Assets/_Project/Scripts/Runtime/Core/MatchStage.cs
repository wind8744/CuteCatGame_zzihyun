namespace CatGames.CatMakja.Core
{
    /// <summary>경기의 구간 (허브 §4.2). Sweep 부터 HalfEnd(후반은 MatchEnd)까지가 전반과 후반에 한 번씩 온다.</summary>
    public enum MatchStage
    {
        /// <summary>대진 카드.</summary>
        Lineup,

        /// <summary>카메라가 결승선에서 출발선으로 훑는다.</summary>
        Sweep,

        /// <summary>출발 신호를 기다린다.</summary>
        Prep,
        Run,

        /// <summary>전반이 끝난 순간을 본다.</summary>
        HalfEnd,

        /// <summary>공수 교대 카드.</summary>
        Swap,

        /// <summary>후반이 끝난 순간을 본다. 승패는 정해져 있다.</summary>
        MatchEnd,
        Result,

        /// <summary>그 턴의 가장 큰 장면을 다시 본다 (HalfEnd 나 MatchEnd 뒤. 볼 만한 것이 없으면 오지 않는다).</summary>
        Replay,
    }
}
