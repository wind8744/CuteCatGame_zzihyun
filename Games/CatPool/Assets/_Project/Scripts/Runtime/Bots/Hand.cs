using System;

namespace CatGames.CatPool.Bots
{
    /// <summary>손의 오차 한 벌 (허브 §6.5). 겨눔의 오차는 sqrt(바탕² + (공마다 × 공 지름 ÷ 첫 공까지의 거리)²) 도, 세기는 곱하는 오차다.</summary>
    public readonly struct Hand
    {
        private const double ToRadians = 0.017453292519943295;

        public Hand(double aimBase, double aimAtBall, double power)
        {
            AimBase = aimBase;
            AimAtBall = aimAtBall;
            Power = power;
        }

        /// <summary>겨누는 손의 오차 (도).</summary>
        public double AimBase { get; }

        /// <summary>갈라지는 짧은 선을 눈으로 잇는 오차 (도).</summary>
        public double AimAtBall { get; }

        /// <summary>세기의 오차 (비율).</summary>
        public double Power { get; }

        /// <summary>오차를 모두 times 배 한 손. 난이도는 이것 하나다.</summary>
        public Hand Times(double times)
        {
            return new Hand(AimBase * times, AimAtBall * times, Power * times);
        }

        /// <summary>첫 공까지의 거리가 distance 일 때 겨눔 오차의 표준편차 (라디안).</summary>
        public double AimError(double distance, double ballRadius)
        {
            double atBall = AimAtBall * 2.0 * ballRadius / Math.Max(distance, 2.0 * ballRadius);
            return Math.Sqrt(AimBase * AimBase + atBall * atBall) * ToRadians;
        }
    }
}
