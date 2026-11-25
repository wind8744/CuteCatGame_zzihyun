namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 핫바 칸 하나의 내용. 가방이나 선택이 바뀔 때마다 모든 칸의 것이 번호 순서로 발행된다.
    /// Game 씬이 시작할 때도 현재 값으로 한 번 발행된다.
    /// </summary>
    public readonly struct HotbarSlotChanged
    {
        public HotbarSlotChanged(int index, string itemId, int count)
        {
            Index = index;
            ItemId = itemId;
            Count = count;
        }

        /// <summary>0 부터 세는 칸 번호.</summary>
        public int Index { get; }

        /// <summary>그 칸의 아이템 id. 빈 칸은 빈 문자열.</summary>
        public string ItemId { get; }

        /// <summary>그 칸의 수량. 빈 칸은 0.</summary>
        public int Count { get; }
    }
}
