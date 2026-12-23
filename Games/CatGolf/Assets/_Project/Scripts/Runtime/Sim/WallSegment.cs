namespace CatGames.CatGolf.Sim
{
    /// <summary>벽 한 토막. 낮은 것(책 더미, 화분)은 뜬 공과 고양이가 넘는다.</summary>
    public readonly struct WallSegment
    {
        public WallSegment(double x1, double y1, double x2, double y2, bool isHigh)
        {
            X1 = x1;
            Y1 = y1;
            X2 = x2;
            Y2 = y2;
            IsHigh = isHigh;
        }

        public double X1 { get; }
        public double Y1 { get; }
        public double X2 { get; }
        public double Y2 { get; }
        public bool IsHigh { get; }
    }
}
