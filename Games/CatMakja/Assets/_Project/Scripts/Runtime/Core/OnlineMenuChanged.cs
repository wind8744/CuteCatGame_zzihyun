namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 온라인 경기의 나가기 창이 열렸거나 닫혔다. 멈춤 (PauseChanged) 이 아니다: 경기는 뒤에서 계속 돌고 소리도 그대로 난다.
    /// 열려 있는 동안 내 손은 빈 입력이다.
    /// </summary>
    public readonly struct OnlineMenuChanged
    {
        public OnlineMenuChanged(bool isOpen, bool hasMate = false)
        {
            IsOpen = isOpen;
            HasMate = hasMate;
        }

        public bool IsOpen { get; }

        /// <summary>같은 편에 다른 사람이 있는 경기인가 (2:2, 협동): 내가 나가면 남는 것은 상대만이 아니다. 창의 한 줄이 그렇게 말한다.</summary>
        public bool HasMate { get; }
    }
}
