namespace CatGames.CatPool.Sim
{
    /// <summary>옆 당구대의 샷에서 일어난 일 하나. 화면은 이것을 보고 소리와 연출을 튼다.</summary>
    public readonly struct CaromEvent
    {
        internal CaromEvent(CaromEventKind kind, double time, int ball, int other, double x, double y, double otherX, double otherY, double speed, int worth, int cushions)
        {
            Kind = kind;
            Time = time;
            Ball = ball;
            Other = other;
            X = x;
            Y = y;
            OtherX = otherX;
            OtherY = otherY;
            Speed = speed;
            Worth = worth;
            Cushions = cushions;
        }

        public CaromEventKind Kind { get; }

        /// <summary>친 때부터 잰 초.</summary>
        public double Time { get; }
        public int Ball { get; }

        /// <summary>맞은 공. 쿠션이면 None 이다.</summary>
        public int Other { get; }

        /// <summary>그때 Ball 의 중심.</summary>
        public double X { get; }
        public double Y { get; }

        /// <summary>그때 Other 의 중심. 쿠션이면 Ball 의 중심이다.</summary>
        public double OtherX { get; }
        public double OtherY { get; }

        /// <summary>부딪힌 정면 빠르기.</summary>
        public double Speed { get; }

        /// <summary>친 공이 둘째 공에 닿기 전에 맞힌 쿠션이면 몇으로 세나 (치는 쪽 고양이의 앞이면 둘). 그 밖에는 0 이다.</summary>
        public int Worth { get; }

        /// <summary>이 일까지 센 쿠션의 수.</summary>
        public int Cushions { get; }
    }
}
