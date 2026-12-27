namespace CatGames.CatVillage.Core
{
    /// <summary>갈린 빈 흙 앞에서 동작 버튼을 눌렀는데 심을 수 있는 씨앗이 둘 이상이다 (M10f S1). 핫바가 판을 펼치고 그 칸들만 또렷하게 보인다.</summary>
    public readonly struct SeedChoiceRequested
    {
        public SeedChoiceRequested(int slotMask)
        {
            SlotMask = slotMask;
        }

        /// <summary>고를 수 있는 칸들. i 번째 비트가 켜져 있으면 칸 i 에 지금 심을 수 있는 씨앗이 있다.</summary>
        public int SlotMask { get; }
    }
}
