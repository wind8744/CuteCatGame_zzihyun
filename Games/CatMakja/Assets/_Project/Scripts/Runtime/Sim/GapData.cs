namespace CatGames.CatMakja.Sim
{
    /// <summary>길목 벽의 한 구간 (틈이나 상자 더미). 가운데 x 와 폭.</summary>
    public readonly struct GapData
    {
        public GapData(float center, float width)
        {
            Center = center;
            Width = width;
        }

        public float Center { get; }
        public float Width { get; }
        public float Left => Center - Width * 0.5f;
        public float Right => Center + Width * 0.5f;
    }
}
