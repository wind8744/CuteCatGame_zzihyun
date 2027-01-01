namespace CatGames.CatPool.Sim
{
    /// <summary>샷에서 일어난 일 하나. 화면은 이것을 보고 소리와 연출을 튼다.</summary>
    public readonly struct ShotEvent
    {
        internal ShotEvent(ShotEventKind kind, double time, int ball, int other, double x, double y, double speed)
        {
            Kind = kind;
            Time = time;
            Ball = ball;
            Other = other;
            X = x;
            Y = y;
            Speed = speed;
        }

        public ShotEventKind Kind { get; }

        /// <summary>친 때부터 잰 초. 앞발과 흰 공의 돌아옴은 다 멎은 때로 적는다.</summary>
        public double Time { get; }
        public int Ball { get; }

        /// <summary>맞은 공, 구멍, 자는 고양이의 번호. 쿠션이면 None 이다.</summary>
        public int Other { get; }

        /// <summary>그때 Ball 의 중심.</summary>
        public double X { get; }
        public double Y { get; }

        /// <summary>부딪힌 정면 빠르기. 빠지거나 집힌 때는 공의 빠르기다.</summary>
        public double Speed { get; }
    }
}
