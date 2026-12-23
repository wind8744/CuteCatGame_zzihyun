namespace CatGames.CatGolf.Sim
{
    /// <summary>한 틱의 공. 시간은 틱으로 센다.</summary>
    public struct BallState
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double VelocityX { get; set; }
        public double VelocityY { get; set; }

        /// <summary>덮쳐 친 공이 앞으로 떠 있을 틱.</summary>
        public int AirTicks { get; set; }

        /// <summary>모찌가 앞으로 품고 있을 틱. 그동안 빠르기는 들어온 그대로 남아 있다.</summary>
        public int HoldTicks { get; set; }

        /// <summary>나비가 다시 칠 수 있을 때까지의 틱.</summary>
        public int NabiRestTicks { get; set; }

        /// <summary>상자에 다시 들어갈 수 있을 때까지의 틱.</summary>
        public int BoxRestTicks { get; set; }

        /// <summary>이번 타에 까미가 이미 밀었나.</summary>
        public bool IsKkamiDone { get; set; }

        /// <summary>벽과 모찌에 튕긴 수.</summary>
        public int Bounces { get; set; }

        /// <summary>이번 틱에 닿은 것.</summary>
        public BallTouch Touch { get; set; }

        // 떨며 끼었는지 보려고 기억하는 자리와, 거기서 벗어나지 못한 틱
        internal double AnchorX { get; set; }
        internal double AnchorY { get; set; }
        internal int StuckTicks { get; set; }

        /// <summary>자리와 빠르기만 있는 공.</summary>
        public static BallState At(double x, double y, double velocityX, double velocityY)
        {
            return new BallState { X = x, Y = y, VelocityX = velocityX, VelocityY = velocityY, AnchorX = x, AnchorY = y };
        }
    }
}
