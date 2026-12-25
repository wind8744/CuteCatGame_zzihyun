namespace CatGames.Sharing
{
    /// <summary>공유 창이 없는 곳 (에디터, 아직 구현이 없는 플랫폼). 아무것도 열지 않는다.</summary>
    public sealed class NullShareSheet : IShareSheet
    {
        public bool IsSupported => false;
        public bool IsOpen => false;

        public bool Share(string text, ShareAnchor anchor)
        {
            return false;
        }

        public void Dismiss()
        {
        }
    }
}
