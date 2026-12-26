namespace CatGames.Sharing
{
    /// <summary>
    /// 글을 다른 앱으로 건네는 시스템의 공유 창 (iOS 의 공유 시트). 방 코드를 친구에게 보내는 데 쓴다. 플랫폼의 구현은 ShareSheetFactory 가 고른다.
    /// 무엇을 골랐는지, 보냈는지는 알려 주지 않는다 (시스템이 믿을 만하게 알려 주지 않는다): 닫혔다는 것만 안다.
    /// </summary>
    public interface IShareSheet
    {
        /// <summary>이 플랫폼에 공유 창이 있으면 true. 없으면 화면이 공유 단추를 내지 않는다.</summary>
        bool IsSupported { get; }

        /// <summary>공유 창이 떠 있으면 true. 보냈든 그냥 닫았든 닫히면 false 다.</summary>
        bool IsOpen { get; }

        /// <summary>
        /// text 를 건네는 공유 창을 연다. anchor 는 창이 가리킬 화면의 자리다 (iPad 에서는 말풍선이 그 자리에서 나온다. 자리가 없으면 화면 가운데에 뜬다).
        /// 열었으면 true. 이미 떠 있거나, 글이 비었거나, 이 플랫폼에 창이 없으면 아무것도 하지 않고 false 다: 두 번 눌러도 창은 하나다.
        /// </summary>
        bool Share(string text, ShareAnchor anchor);

        /// <summary>
        /// 떠 있는 창을 닫는다 (그 화면을 떠날 때). 떠 있지 않으면 아무것도 하지 않는다.
        /// 아직 뜨는 중이면 다 뜬 직후에 닫힌다: 그때까지 IsOpen 은 true 이고 Share 는 받지 않는다.
        /// </summary>
        void Dismiss();
    }
}
