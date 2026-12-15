namespace CatGames.CatMakja.Sim
{
    /// <summary>난간 없는 옆 가장자리 한 구간 (옥상). Side 는 −1 왼쪽, 1 오른쪽이다.</summary>
    public readonly struct EdgeData
    {
        public EdgeData(int side, float y0, float y1)
        {
            Side = side;
            Y0 = y0;
            Y1 = y1;
        }

        public int Side { get; }
        public float Y0 { get; }
        public float Y1 { get; }
    }
}
