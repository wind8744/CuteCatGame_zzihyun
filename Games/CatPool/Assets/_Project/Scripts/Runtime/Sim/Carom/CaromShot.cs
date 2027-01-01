using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>옆 당구대의 샷 하나: 방향의 단위 벡터, 세기(0–1), 당점. 각도는 받지 않는다 (삼각함수가 기기마다 다르다).</summary>
    public readonly struct CaromShot
    {
        private CaromShot(double directionX, double directionY, double power, double tipX, double tipY)
        {
            DirectionX = directionX;
            DirectionY = directionY;
            Power = power;
            TipX = tipX;
            TipY = tipY;
        }

        public double DirectionX { get; }
        public double DirectionY { get; }

        /// <summary>가장 센 것이 1 이다.</summary>
        public double Power { get; }

        /// <summary>당점: 공의 뒤에서 본 원판 안의 자리. 오른쪽이 +, 끝이 1 이다.</summary>
        public double TipX { get; }

        /// <summary>위가 + (밀기), 아래가 - (끌기).</summary>
        public double TipY { get; }

        /// <summary>한가운데를 치나. 그러면 회전이 정확히 0 이다.</summary>
        public bool IsCentre => TipX == 0.0 && TipY == 0.0;

        /// <summary>그 벡터 쪽으로 친다. 방향의 길이는 1 로, 원판 밖의 당점은 끝으로 맞춘다. 방향이나 세기가 없거나 수가 아니면 예외다.</summary>
        public static CaromShot Toward(double x, double y, double power, double tipX = 0.0, double tipY = 0.0)
        {
            double length = Math.Sqrt(x * x + y * y);
            if (!(length > 0.0) || double.IsInfinity(length)) throw new ArgumentException("방향이 없는 샷이다");
            if (!(power > 0.0) || double.IsInfinity(power)) throw new ArgumentException("세기가 없는 샷이다");
            double far = Math.Sqrt(tipX * tipX + tipY * tipY);
            if (double.IsNaN(far) || double.IsInfinity(far)) throw new ArgumentException("당점이 수가 아니다");
            double tip = far > 1.0 ? 1.0 / far : 1.0;
            return new CaromShot(x / length, y / length, Math.Min(1.0, power), tipX * tip, tipY * tip);
        }

        /// <summary>손이 떨린 샷: 방향에 수직 성분을, 세기에 1 + powerError 를, 당점에 두 오차를 준다. 한가운데는 떨지 않는다 (누르지 않은 당점이다).</summary>
        public CaromShot Trembled(double sideways, double powerError, double tipErrorX, double tipErrorY, CaromTuning tuning)
        {
            double power = Math.Max(tuning.LeastPower, Power * (1.0 + powerError));
            double tipX = IsCentre ? 0.0 : TipX + tipErrorX;
            double tipY = IsCentre ? 0.0 : TipY + tipErrorY;
            return Toward(DirectionX - DirectionY * sideways, DirectionY + DirectionX * sideways, power, tipX, tipY);
        }
    }
}
