namespace CatGames.CatVillage.Core
{
    /// <summary>핫바에서 고른 칸. 모든 칸의 HotbarSlotChanged 가 나간 뒤에 한 번 발행된다.</summary>
    public readonly struct HotbarSelectionChanged
    {
        public HotbarSelectionChanged(int selectedIndex)
        {
            SelectedIndex = selectedIndex;
        }

        /// <summary>고른 칸의 번호. 고른 칸이 없으면 -1. 빈 칸도 고를 수 있다.</summary>
        public int SelectedIndex { get; }
    }
}
