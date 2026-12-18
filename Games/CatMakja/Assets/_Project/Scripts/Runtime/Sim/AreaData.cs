namespace CatGames.CatMakja.Sim
{
    /// <summary>코스 위의 네모난 자리 (젖은 바닥).</summary>
    public readonly struct AreaData
    {
        public AreaData(float x0, float x1, float y0, float y1)
        {
            X0 = x0;
            X1 = x1;
            Y0 = y0;
            Y1 = y1;
        }

        public float X0 { get; }
        public float X1 { get; }
        public float Y0 { get; }
        public float Y1 { get; }

        public bool Contains(float x, float y)
        {
            return x > X0 && x < X1 && y > Y0 && y < Y1;
        }
    }
}
