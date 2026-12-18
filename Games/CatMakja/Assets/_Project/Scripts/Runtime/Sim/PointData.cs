namespace CatGames.CatMakja.Sim
{
    /// <summary>코스 위의 한 자리 (u).</summary>
    public readonly struct PointData
    {
        public PointData(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }
        public float Y { get; }
    }
}
