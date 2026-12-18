#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace CatGames.Haptics
{
    /// <summary>iOS 의 진동 (UIFeedbackGenerator). 네이티브 쪽은 Plugins/iOS/CatGamesHaptics.mm 이다.</summary>
    internal sealed class IosHaptics : IHaptics
    {
        public IosHaptics()
        {
            IsSupported = CatGamesHapticsPrepare() != 0;
        }

        public bool IsSupported { get; }

        public void Play(HapticKind kind)
        {
            if (IsSupported) CatGamesHapticsPlay((int)kind);
        }

        [DllImport("__Internal")]
        private static extern int CatGamesHapticsPrepare();

        [DllImport("__Internal")]
        private static extern void CatGamesHapticsPlay(int kind);
    }
}
#endif
