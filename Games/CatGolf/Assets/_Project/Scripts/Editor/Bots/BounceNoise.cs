using System;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>튕긴 뒤를 잘못 어림하는 것의 흉내: 두 번째 튕김부터 공의 방향을 조금씩 튼다.</summary>
    public sealed class BounceNoise : IRollDisturbance
    {
        private readonly double _sigma;
        private BotRandom _random;

        public BounceNoise(double sigma)
        {
            _sigma = sigma;
        }

        /// <summary>이 난수로 흔든다.</summary>
        public BounceNoise With(BotRandom random)
        {
            _random = random;
            return this;
        }

        public void AfterTick(int bouncesBefore, ref BallState ball)
        {
            if (ball.Bounces <= bouncesBefore || ball.Bounces <= 1) return;
            double angle = _random.Gauss() * _sigma;
            double cos = Math.Cos(angle);
            double sin = Math.Sin(angle);
            double vx = ball.VelocityX * cos - ball.VelocityY * sin;
            ball.VelocityY = ball.VelocityX * sin + ball.VelocityY * cos;
            ball.VelocityX = vx;
        }
    }
}
