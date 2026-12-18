namespace CatGames.CatMakja.Sim
{
    /// <summary>장화가 가로지르는 줄. Dir 은 가는 쪽(−1 왼쪽, 1 오른쪽), Offset 은 첫 예고까지의 시간(초)이다.</summary>
    public readonly struct BootData
    {
        public BootData(float y, int dir, float offset)
        {
            Y = y;
            Dir = dir;
            Offset = offset;
        }

        public float Y { get; }
        public int Dir { get; }
        public float Offset { get; }
    }
}
