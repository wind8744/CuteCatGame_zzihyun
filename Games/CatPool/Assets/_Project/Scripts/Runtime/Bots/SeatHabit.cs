namespace CatGames.CatPool.Bots
{
    /// <summary>차례가 끝났을 때 앉는 버릇 (허브 §8.1, M1 §7.1).</summary>
    public enum SeatHabit
    {
        /// <summary>요령: 앞발에 색 공이 가장 가까이 닿는 구멍, 없으면 상대가 넣기 가장 쉬운 구멍.</summary>
        ReachOrBlock = 0,

        /// <summary>앞발에 닿는 공이 생길 때만 옮긴다.</summary>
        ReachOnly = 1,

        /// <summary>늘 상대가 넣기 가장 쉬운 구멍을 막는다.</summary>
        Block = 2,

        /// <summary>안 옮긴다.</summary>
        Stay = 3,

        /// <summary>시계 방향으로 다음 열린 구멍.</summary>
        Clockwise = 4,

        /// <summary>되는 대로.</summary>
        Random = 5,

        /// <summary>자리마다 상대의 가장 좋은 답을 내다보고 그것이 가장 나쁜 곳.</summary>
        LookAhead = 6,

        /// <summary>내다보고 둘째로 좋은 곳. 자리의 무게를 재는 데만 쓴다.</summary>
        SecondBest = 7,
    }
}
