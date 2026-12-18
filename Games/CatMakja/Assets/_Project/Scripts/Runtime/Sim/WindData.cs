namespace CatGames.CatMakja.Sim
{
    /// <summary>실외기 바람이 부는 구간. Dir 은 미는 쪽(−1 왼쪽, 1 오른쪽), Offset 은 첫 예고까지의 시간(초)이다.</summary>
    public readonly struct WindData
    {
        public WindData(float y0, float y1, int dir, float offset)
        {
            Y0 = y0;
            Y1 = y1;
            Dir = dir;
            Offset = offset;
        }

        public float Y0 { get; }
        public float Y1 { get; }
        public int Dir { get; }
        public float Offset { get; }
    }
}
