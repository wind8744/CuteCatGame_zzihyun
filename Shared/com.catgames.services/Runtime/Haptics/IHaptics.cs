namespace CatGames.Haptics
{
    /// <summary>기기의 짧은 진동. 게임은 이것만 알고 플랫폼의 구현은 HapticsFactory 가 고른다. 설정(진동 끄기)은 부르는 쪽이 지킨다.</summary>
    public interface IHaptics
    {
        /// <summary>이 기기가 진동을 낼 수 있으면 true.</summary>
        bool IsSupported { get; }

        /// <summary>진동 하나를 낸다. 못 내는 기기에서는 아무 일도 하지 않는다. 할당이 없다.</summary>
        void Play(HapticKind kind);
    }
}
