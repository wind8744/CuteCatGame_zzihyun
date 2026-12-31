namespace CatGames.CatPool.Play
{
    /// <summary>방금 일어난 일 하나. 자리는 당구대의 것이다.</summary>
    public readonly struct PlayMoment
    {
        public PlayMoment(PlayMomentKind kind, int side, int ball = -1, int other = -1, double x = 0.0, double y = 0.0, double speed = 0.0, bool hasMoved = false)
        {
            Kind = kind;
            Side = side;
            Ball = ball;
            Other = other;
            X = x;
            Y = y;
            Speed = speed;
            HasMoved = hasMoved;
        }

        public PlayMomentKind Kind { get; }

        /// <summary>한 쪽. 앞발이면 그 고양이의 편, 이겼으면 이긴 편이다.</summary>
        public int Side { get; }
        public int Ball { get; }

        /// <summary>맞은 공이나 구멍. 자리를 정한 것이면 떠난 구멍이다.</summary>
        public int Other { get; }
        public double X { get; }
        public double Y { get; }
        public double Speed { get; }

        /// <summary>자리를 정한 것이면 다른 구멍으로 옮겼나.</summary>
        public bool HasMoved { get; }
    }
}
