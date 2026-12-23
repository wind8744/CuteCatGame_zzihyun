namespace CatGames.CatVillage.Core
{
    /// <summary>
    /// 이 저장의 안내가 켜졌는지 (M10f S7). 씬이 시작할 때 한 번, 그 뒤에는 바뀔 때만 온다. 설정 창의 스위치가 이것을 보인다.
    /// 꺼지면 안내의 글과 기다리던 것은 그 자리에서 거둔다. 목표 판과 가리킴은 GuideGoalChanged 와 GuidePointerChanged 가 따로 내린다.
    /// </summary>
    public readonly struct GuideSwitched
    {
        public GuideSwitched(bool isOn)
        {
            IsOn = isOn;
        }

        /// <summary>켜져 있으면 true.</summary>
        public bool IsOn { get; }
    }
}
