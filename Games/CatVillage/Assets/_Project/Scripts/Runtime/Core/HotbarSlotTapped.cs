namespace CatGames.CatVillage.Core
{
    /// <summary>핫바의 칸이 눌렸다. 가방의 주인이 받아 그 칸의 선택을 뒤집는다.</summary>
    public readonly struct HotbarSlotTapped
    {
        public HotbarSlotTapped(int index)
        {
            Index = index;
        }

        /// <summary>0 부터 세는 칸 번호.</summary>
        public int Index { get; }
    }
}
