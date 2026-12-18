namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 동작 버튼 한 번이 가방의 아이템을 확인 창 없이 썼다 (M11b S18: 공방의 설비에 재료를 넣었다). 가방의 칸 (HotbarSlotChanged) 이 바뀐 뒤에 발행된다.
    /// 접힌 핫바 위의 "-N" 딱지가 듣는다. 팔기·출하·요리·선물처럼 창에서 고른 것은 내지 않는다.
    /// </summary>
    public readonly struct ItemSpent
    {
        public ItemSpent(string itemId, int count)
        {
            ItemId = itemId;
            Count = count;
        }

        /// <summary>나간 아이템의 id.</summary>
        public string ItemId { get; }

        /// <summary>나간 수.</summary>
        public int Count { get; }
    }
}
