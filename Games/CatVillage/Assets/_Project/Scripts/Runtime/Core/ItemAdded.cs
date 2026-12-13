namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 가방에 아이템이 들어왔다 (수확, 채집, 구매, 낚시, 받는 상자 등 가방의 TryAdd 가 성공한 때). 칸의 내용(HotbarSlotChanged)을 낸 뒤에 발행된다.
    /// 저장을 불러오거나 시작 물품을 넣을 때는 나지 않는다.
    /// </summary>
    public readonly struct ItemAdded
    {
        public ItemAdded(string itemId, int count)
        {
            ItemId = itemId;
            Count = count;
        }

        /// <summary>들어온 아이템의 id.</summary>
        public string ItemId { get; }

        /// <summary>들어온 수.</summary>
        public int Count { get; }
    }
}
