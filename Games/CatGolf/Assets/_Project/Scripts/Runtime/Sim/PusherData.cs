namespace CatGames.CatGolf.Sim
{
    /// <summary>보고 있는 쪽으로 공을 보내는 고양이: 나비는 지나가는 공, 까미는 멈춘 공.</summary>
    public readonly struct PusherData
    {
        public PusherData(double x, double y, double radius, double directionDegrees, double speed)
        {
            X = x;
            Y = y;
            Radius = radius;
            DirectionDegrees = directionDegrees;
            Speed = speed;
            DetMath.UnitFromDegrees(directionDegrees, out double dx, out double dy);
            VelocityX = dx * speed;
            VelocityY = dy * speed;
        }

        public double X { get; }
        public double Y { get; }
        public double Radius { get; }
        public double DirectionDegrees { get; }
        public double Speed { get; }
        public double VelocityX { get; }
        public double VelocityY { get; }

        /// <summary>공이 앞발이 닿는 자리에 있는가.</summary>
        public bool Touches(double x, double y)
        {
            double dx = x - X;
            double dy = y - Y;
            return dx * dx + dy * dy <= Radius * Radius;
        }
    }
}
