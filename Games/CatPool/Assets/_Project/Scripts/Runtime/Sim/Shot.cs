using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>샷 하나의 입력: 방향의 단위 벡터와 빠르기. 각도는 받지 않는다 (삼각함수가 기기마다 달라서 돌리기는 화면이 한다).</summary>
    public readonly struct Shot
    {
        private Shot(double directionX, double directionY, double speed)
        {
            DirectionX = directionX;
            DirectionY = directionY;
            Speed = speed;
        }

        public double DirectionX { get; }
        public double DirectionY { get; }
        public double Speed { get; }

        /// <summary>그 벡터 쪽으로 친다. 길이는 여기서 1 로 맞춘다. 길이가 없거나 수가 아니면 예외다.</summary>
        public static Shot Toward(double x, double y, double speed)
        {
            double length = Math.Sqrt(x * x + y * y);
            if (!(length > 0.0) || double.IsInfinity(length)) throw new ArgumentException("방향이 없는 샷이다");
            if (!(speed > 0.0) || double.IsInfinity(speed)) throw new ArgumentException("빠르기가 없는 샷이다");
            return new Shot(x / length, y / length, speed);
        }

        /// <summary>손이 떨린 샷: 방향에 수직 성분을 더하고 길이를 1 로 맞춘다. 빠르기에는 1 + speedError 를 곱하고 범위 안에 둔다.</summary>
        public Shot Trembled(double sideways, double speedError, PoolTuning tuning)
        {
            double speed = Math.Max(tuning.MinSpeed, Math.Min(tuning.MaxSpeed, Speed * (1.0 + speedError)));
            return Toward(DirectionX - DirectionY * sideways, DirectionY + DirectionX * sideways, speed);
        }
    }
}
