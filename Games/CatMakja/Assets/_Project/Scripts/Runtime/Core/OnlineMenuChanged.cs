namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 온라인 경기의 나가기 창이 열렸거나 닫혔다. 멈춤 (PauseChanged) 이 아니다: 경기는 뒤에서 계속 돌고 소리도 그대로 난다.
    /// 열려 있는 동안 내 손은 빈 입력이다.
    /// </summary>
    public readonly struct OnlineMenuChanged
    {
        public OnlineMenuChanged(bool isOpen)
        {
            IsOpen = isOpen;
        }

        public bool IsOpen { get; }
    }
}
