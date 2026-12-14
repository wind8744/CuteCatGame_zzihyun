namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 플레이어의 조작이 잠기거나 풀렸다 (M10d S6a). 흐름(창·대사·지도·잠·전환 뒤 흐름)이 시작되면 잠기고 끝나면 풀린다.
    /// HUD 는 이것으로 조이스틱과 동작 버튼을 숨기고 HUD 단축키를 멈춘다. 게임플레이를 직접 보지 않는다.
    /// </summary>
    public readonly struct ControlsLockChanged
    {
        public ControlsLockChanged(bool isLocked)
        {
            IsLocked = isLocked;
        }

        /// <summary>잠겼으면 true.</summary>
        public bool IsLocked { get; }
    }
}
