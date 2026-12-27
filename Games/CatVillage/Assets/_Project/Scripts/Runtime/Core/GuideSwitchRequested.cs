namespace CatGames.CatVillage.Core
{
    /// <summary>설정 창에서 안내의 스위치를 눌렀다 (M10f S7). 안내의 주인이 켜거나 끄고 GuideSwitched 로 답한다. 기기가 아니라 이 저장의 값이라 창이 스스로 저장하지 않는다.</summary>
    public readonly struct GuideSwitchRequested
    {
        public GuideSwitchRequested(bool isOn)
        {
            IsOn = isOn;
        }

        /// <summary>켜 달라고 하면 true.</summary>
        public bool IsOn { get; }
    }
}
