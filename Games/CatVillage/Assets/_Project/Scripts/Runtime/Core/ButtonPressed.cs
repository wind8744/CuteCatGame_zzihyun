namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 화면의 단추가 눌렸다 (M10e S4). 켜진 단추를 누른 한 번에 한 번 온다. 무엇을 하는 단추인지는 싣지 않는다 (그 일을 한 주인의 사건이 따로 온다).
    /// </summary>
    public readonly struct ButtonPressed
    {
        public ButtonPressed(ButtonKind kind)
        {
            Kind = kind;
        }

        /// <summary>단추의 갈래.</summary>
        public ButtonKind Kind { get; }
    }
}
