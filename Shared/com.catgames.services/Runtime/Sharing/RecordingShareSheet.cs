namespace CatGames.Sharing
{
    /// <summary>
    /// 공유 창을 열지 않고 건넨 글과 자리를 적어 둔다. 테스트가 끼운다: 진짜처럼 떠 있는 동안에는 다시 열리지 않고, Close 가 사람이 닫은 것이다.
    /// </summary>
    public sealed class RecordingShareSheet : IShareSheet
    {
        /// <summary>공유 창이 있는 플랫폼인 척할지 정해 만든다.</summary>
        public RecordingShareSheet(bool isSupported = true)
        {
            IsSupported = isSupported;
        }

        public bool IsSupported { get; }
        public bool IsOpen { get; private set; }

        /// <summary>마지막으로 건넨 글. 연 적이 없으면 null.</summary>
        public string Text { get; private set; }

        /// <summary>마지막으로 건넨 자리.</summary>
        public ShareAnchor Anchor { get; private set; }

        /// <summary>창을 연 횟수 (받지 않은 청은 세지 않는다).</summary>
        public int Opens { get; private set; }

        /// <summary>코드가 닫은 횟수 (떠 있던 창을 Dismiss 로 닫은 것).</summary>
        public int Dismissals { get; private set; }

        public bool Share(string text, ShareAnchor anchor)
        {
            if (!IsSupported || IsOpen || string.IsNullOrEmpty(text)) return false;
            IsOpen = true;
            Text = text;
            Anchor = anchor;
            Opens++;
            return true;
        }

        public void Dismiss()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Dismissals++;
        }

        /// <summary>사람이 창을 닫았다 (보냈든 그냥 닫았든).</summary>
        public void Close()
        {
            IsOpen = false;
        }
    }
}
