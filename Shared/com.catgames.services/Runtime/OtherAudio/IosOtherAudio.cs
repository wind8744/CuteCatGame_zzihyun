#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace CatGames.OtherAudio
{
    /// <summary>
    /// iOS 의 다른 앱 소리 (AVAudioSession 의 secondary audio hint). 네이티브 쪽은 Plugins/iOS/CatGamesOtherAudio.mm 이고, 알림을 들어 둔 값을 읽기만 한다.
    /// Unity 의 AudioSettings.Mobile 은 기기의 음량이 0 인지만 알려 주어 쓰지 못한다.
    /// </summary>
    internal sealed class IosOtherAudio : IOtherAudio
    {
        public IosOtherAudio()
        {
            CatGamesOtherAudioWatch();
            IsPlaying = CatGamesOtherAudioIsPlaying() != 0;
        }

        public bool IsSupported => true;
        public bool IsPlaying { get; private set; }

        public bool Refresh()
        {
            bool isPlaying = CatGamesOtherAudioIsPlaying() != 0;
            if (isPlaying == IsPlaying) return false;
            IsPlaying = isPlaying;
            return true;
        }

        [DllImport("__Internal")]
        private static extern void CatGamesOtherAudioWatch();

        [DllImport("__Internal")]
        private static extern int CatGamesOtherAudioIsPlaying();
    }
}
#endif
