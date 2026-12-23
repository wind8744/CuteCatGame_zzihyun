namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 가방이 가득 찬 채 출하 상자를 눌렀는데 저절로 넣을 수확물도, 팔려고 고른 것도 없다 (M10f S1 나). 핫바가 판을 펼치고 팔 수 있는 칸만 또렷하게 보이고, 안내가 고르라고 한 줄 말한다.
    /// </summary>
    public readonly struct ShipChoiceRequested
    {
        public ShipChoiceRequested(int slotMask)
        {
            SlotMask = slotMask;
        }

        /// <summary>고를 수 있는 칸들. i 번째 비트가 켜져 있으면 칸 i 에 상자가 받는 씨앗이나 가구가 있다.</summary>
        public int SlotMask { get; }
    }
}
