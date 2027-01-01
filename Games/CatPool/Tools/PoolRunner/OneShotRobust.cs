using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>손으로 되는 답 하나: 앉은 구멍, 답의 지도에서의 칸, 그 샷의 셈.</summary>
    internal readonly struct OneShotRobust
    {
        public OneShotRobust(int seat, int turn, int push, ShotOutcome outcome)
        {
            Seat = seat;
            Turn = turn;
            Push = push;
            Outcome = outcome;
        }

        public int Seat { get; }

        /// <summary>방향의 칸 (0.4도씩).</summary>
        public int Turn { get; }

        /// <summary>세기의 칸 (1부터 14).</summary>
        public int Push { get; }
        public ShotOutcome Outcome { get; }
    }
}
