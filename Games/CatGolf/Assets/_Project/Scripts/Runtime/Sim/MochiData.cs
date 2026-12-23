namespace CatGames.CatGolf.Sim
{
    /// <summary>자는 모찌. 공을 배에 품는다.</summary>
    public readonly struct MochiData
    {
        public MochiData(double x, double y, double radius)
        {
            X = x;
            Y = y;
            Radius = radius;
        }

        public double X { get; }
        public double Y { get; }
        public double Radius { get; }
    }
}
