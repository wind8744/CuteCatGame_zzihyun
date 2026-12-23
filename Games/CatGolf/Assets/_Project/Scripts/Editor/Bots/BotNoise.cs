using System;

namespace CatGames.CatGolf.Bots
{
    /// <summary>사람 흉내의 오차 한 벌 (M1 §7.1). 각도는 라디안, 때는 시뮬레이션 시간(초)이다.</summary>
    public sealed class BotNoise
    {
        private const double ToRadians = Math.PI / 180.0;

        private BotNoise(string name, double aimDegrees, double power, double time, double pounceDegrees, double bounceDegrees)
        {
            Name = name;
            Aim = aimDegrees * ToRadians;
            Power = power;
            Time = time;
            PounceAim = pounceDegrees * ToRadians;
            Bounce = bounceDegrees * ToRadians;
        }

        public static BotNoise Expert => new BotNoise("전문", 0.7, 0.03, 0.017, 2.5, 1.5);
        public static BotNoise Human => new BotNoise("사람", 1.4, 0.06, 0.035, 5.0, 5.0);
        public static BotNoise Novice => new BotNoise("초보", 2.8, 0.11, 0.07, 9.0, 10.0);

        public string Name { get; }

        /// <summary>겨누는 방향의 오차.</summary>
        public double Aim { get; }

        /// <summary>세기의 오차 (비율).</summary>
        public double Power { get; }

        /// <summary>덮치는 때의 오차.</summary>
        public double Time { get; }

        /// <summary>덮쳐 치는 방향의 오차.</summary>
        public double PounceAim { get; }

        /// <summary>두 번째 튕김부터의 어림 오차. 첫 튕김은 미리보기가 보여 준다.</summary>
        public double Bounce { get; }
    }
}
