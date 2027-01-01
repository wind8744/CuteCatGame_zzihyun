namespace CatGames.CatPool.Sim
{
    /// <summary>앞발 하나가 한 일 (M2 §3.2): 고른 공과 끌어온 길. 길이 막혔거나 이미 앞에 있으면 고르기만 한다.</summary>
    public readonly struct CaromPull
    {
        internal CaromPull(int ball, double fromX, double fromY, double toX, double toY)
        {
            Ball = ball;
            FromX = fromX;
            FromY = fromY;
            ToX = toX;
            ToY = toY;
        }

        internal static CaromPull Nothing => new CaromPull(CaromBalls.None, 0.0, 0.0, 0.0, 0.0);

        /// <summary>고른 공. 닿는 공이 없으면 None 이다.</summary>
        public int Ball { get; }
        public double FromX { get; }
        public double FromY { get; }
        public double ToX { get; }
        public double ToY { get; }

        /// <summary>공이 정말 움직였나.</summary>
        public bool IsMoved => FromX != ToX || FromY != ToY;
    }
}
