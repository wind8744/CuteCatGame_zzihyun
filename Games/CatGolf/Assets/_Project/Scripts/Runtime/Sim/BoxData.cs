namespace CatGames.CatGolf.Sim
{
    /// <summary>이어진 상자 둘. 들어가는 쪽으로 들어가면 나오는 쪽에서 정해진 방향으로 나온다.</summary>
    public readonly struct BoxData
    {
        // 나온 공과 고양이가 상자 가운데에서 떨어져 서는 거리
        private const double BallExitDistance = 0.5;
        private const double CatExitDistance = 0.6;

        public BoxData(double inX, double inY, double outX, double outY, double outDegrees)
        {
            InX = inX;
            InY = inY;
            OutX = outX;
            OutY = outY;
            OutDegrees = outDegrees;
            DetMath.UnitFromDegrees(outDegrees, out double dx, out double dy);
            DirectionX = dx;
            DirectionY = dy;
        }

        public double InX { get; }
        public double InY { get; }
        public double OutX { get; }
        public double OutY { get; }
        public double OutDegrees { get; }
        public double DirectionX { get; }
        public double DirectionY { get; }
        public double BallOutX => OutX + DirectionX * BallExitDistance;
        public double BallOutY => OutY + DirectionY * BallExitDistance;
        public double CatOutX => OutX + DirectionX * CatExitDistance;
        public double CatOutY => OutY + DirectionY * CatExitDistance;
    }
}
