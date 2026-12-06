namespace CatGames.CatVillage.Core
{
    /// <summary>축제 가게의 Buy 가 눌렸다. 살 수 있는가는 받는 쪽이 정한다.</summary>
    public readonly struct FestivalBuyRequested
    {
        public FestivalBuyRequested(int row)
        {
            Row = row;
        }

        /// <summary>가게의 줄 번호 (0 부터).</summary>
        public int Row { get; }
    }
}
