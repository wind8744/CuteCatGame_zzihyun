#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace CatGames.Sharing
{
    /// <summary>
    /// iOS 의 공유 시트 (UIActivityViewController). 네이티브 쪽은 Plugins/iOS/CatGamesShare.mm 이다: 떠 있는지는 그쪽이 진짜 창을 보고 답한다.
    /// </summary>
    internal sealed class IosShareSheet : IShareSheet
    {
        public bool IsSupported => true;
        public bool IsOpen => CatGamesShareIsOpen() != 0;

        public bool Share(string text, ShareAnchor anchor)
        {
            if (string.IsNullOrEmpty(text)) return false;
            return CatGamesShareText(text, anchor.X, anchor.Y, anchor.Width, anchor.Height) != 0;
        }

        public void Dismiss()
        {
            CatGamesShareDismiss();
        }

        [DllImport("__Internal")]
        private static extern int CatGamesShareText(string text, float x, float y, float width, float height);

        [DllImport("__Internal")]
        private static extern int CatGamesShareIsOpen();

        [DllImport("__Internal")]
        private static extern void CatGamesShareDismiss();
    }
}
#endif
