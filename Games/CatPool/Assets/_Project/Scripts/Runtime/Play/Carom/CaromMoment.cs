namespace CatGames.CatPool.Play
{
    /// <summary>옆 당구대에서 방금 일어난 일 하나. 자리는 당구대의 것이다.</summary>
    public readonly struct CaromMoment
    {
        public CaromMoment(CaromMomentKind kind, int side, int ball = -1, int other = -1, double x = 0.0, double y = 0.0, double speed = 0.0, int worth = 0, int cushions = 0)
        {
            Kind = kind;
            Side = side;
            Ball = ball;
            Other = other;
            X = x;
            Y = y;
            Speed = speed;
            Worth = worth;
            Cushions = cushions;
        }

        public CaromMomentKind Kind { get; }

        /// <summary>한 쪽. 앞발이면 그 고양이의 편, 이겼으면 이긴 편이다.</summary>
        public int Side { get; }
        public int Ball { get; }

        /// <summary>맞은 공. 자리를 정한 것이면 떠난 자리다.</summary>
        public int Other { get; }
        public double X { get; }
        public double Y { get; }

        /// <summary>부딪힌 빠르기. 쳤으면 친 빠르기다.</summary>
        public double Speed { get; }

        /// <summary>쿠션을 셌을 때: 이번 것이 몇이고 지금까지 몇인가.</summary>
        public int Worth { get; }
        public int Cushions { get; }
    }
}
