namespace CatGames.Sharing
{
    /// <summary>지금 플랫폼의 공유 창을 고른다. 전처리기로 가르는 곳은 여기와 iOS 구현뿐이다.</summary>
    public static class ShareSheetFactory
    {
        /// <summary>iOS 기기면 UIKit 의 공유 시트, 아니면 없는 것 (IsSupported 가 false).</summary>
        public static IShareSheet Create()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return new IosShareSheet();
#else
            return new NullShareSheet();
#endif
        }
    }
}
