namespace CatGames.OtherAudio
{
    /// <summary>지금 플랫폼의 다른 앱 소리 알림을 고른다. 전처리기로 가르는 곳은 여기와 iOS 구현뿐이다.</summary>
    public static class OtherAudioFactory
    {
        /// <summary>iOS 기기면 AVAudioSession 을 듣는 것, 아니면 늘 나지 않는다고 답하는 것.</summary>
        public static IOtherAudio Create()
        {
#if UNITY_IOS && !UNITY_EDITOR
            return new IosOtherAudio();
#else
            return new NullOtherAudio();
#endif
        }
    }
}
