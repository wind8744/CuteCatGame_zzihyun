namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 가게에서 무언가를 샀다 (M10e S3). 산 한 번 (여러 개를 한꺼번에 사도) 에 한 번 온다. 값이 모자라거나 가방이 가득 차 못 샀으면 오지 않는다.
    /// CoinsChanged 는 출하·축제 등 여러 곳에서 나므로 가게의 동전 소리는 이것을 듣는다.
    /// </summary>
    public readonly struct ShopBought
    {
        public ShopBought(string itemId, int count)
        {
            ItemId = itemId;
            Count = count;
        }

        /// <summary>산 아이템의 id.</summary>
        public string ItemId { get; }

        /// <summary>산 수.</summary>
        public int Count { get; }
    }
}
