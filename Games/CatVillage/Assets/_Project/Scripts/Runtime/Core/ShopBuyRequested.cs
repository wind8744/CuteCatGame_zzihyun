namespace CatGames.CatVillage.Core
{
    /// <summary>가게 창에서 그 아이템의 Buy 가 눌렸다. 한 번에 1개를 사 달라는 요청이다.</summary>
    public readonly struct ShopBuyRequested
    {
        public ShopBuyRequested(string itemId)
        {
            ItemId = itemId;
        }

        /// <summary>사려는 아이템의 id.</summary>
        public string ItemId { get; }
    }
}
