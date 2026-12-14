namespace CatGames.CatVillage.Core
{
    /// <summary>가게 창에서 그 아이템의 Buy (1개) 나 여러 개 버튼이 눌렸다. Count 개를 전부 아니면 하나도 사지 않게 해 달라는 요청이다.</summary>
    public readonly struct ShopBuyRequested
    {
        // 수를 말하지 않은 요청이 사는 수 (Buy 한 번).
        private const int SingleCount = 1;

        public ShopBuyRequested(string itemId)
            : this(itemId, SingleCount)
        {
        }

        public ShopBuyRequested(string itemId, int count)
        {
            ItemId = itemId;
            Count = count;
        }

        /// <summary>사려는 아이템의 id.</summary>
        public string ItemId { get; }

        /// <summary>사려는 수. 1 보다 작으면 주인이 무시한다.</summary>
        public int Count { get; }
    }
}
