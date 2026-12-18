namespace CatGames.Haptics
{
    /// <summary>지금 플랫폼의 진동을 고른다. 전처리기로 가르는 곳은 여기와 iOS 구현뿐이다.</summary>
    public static class HapticsFactory
    {
        /// <summary>iOS 기기면 UIKit 의 진동, 아니면 아무것도 하지 않는 것.</summary>
        public static IHaptics Create()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return new IosHaptics();
#else
            return new NullHaptics();
#endif
        }
    }
}
