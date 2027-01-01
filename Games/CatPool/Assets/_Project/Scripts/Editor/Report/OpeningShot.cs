namespace CatGames.CatPool.Editor
{
    /// <summary>첫 샷 하나와 그것이 들어갈 확률.</summary>
    internal readonly struct OpeningShot
    {
        public OpeningShot(double degrees, double power, double percent)
        {
            Degrees = degrees;
            Power = power;
            Percent = percent;
        }

        /// <summary>정면에서 오른쪽으로 돈 각도.</summary>
        public double Degrees { get; }

        /// <summary>가장 센 샷의 몫.</summary>
        public double Power { get; }

        /// <summary>바로 들어가고 흰 공이 산 비율.</summary>
        public double Percent { get; }
    }
}
