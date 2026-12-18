namespace CatGames.CatMakja.Sim
{
    /// <summary>길목 하나: 벽의 가운데 y, 틈들, 무너지는 상자 더미들.</summary>
    public sealed class ChokeData
    {
        public float Y { get; set; }
        public GapData[] Gaps { get; set; }
        public GapData[] Boxes { get; set; }
    }
}
