namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// HUD 전체가 보이지 않게 됐거나 다시 다 보인다 (M10h S4). 정산 판이 떠 있는 동안 방은 어둡고 HUD 는 꺼져 있다 (NightBackdrop).
    /// 잠깐 떴다 사라지는 것(안내, 가방의 "+N")이 듣는다: 가려진 사이에는 시간을 흘리지 않아, 밤사이 온 알림이 보이지 않은 채 지나가지 않는다.
    /// </summary>
    public readonly struct HudShownChanged
    {
        public HudShownChanged(bool isShown)
        {
            IsShown = isShown;
        }

        /// <summary>다시 다 보이면 true, 가려졌으면 false.</summary>
        public bool IsShown { get; }
    }
}
