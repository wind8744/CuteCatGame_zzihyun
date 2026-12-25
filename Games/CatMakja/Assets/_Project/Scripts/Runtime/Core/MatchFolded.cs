namespace CatGames.CatMakja.Core
{
    /// <summary>온라인 경기가 접혔다. 화면이 까닭을 보이고 나가기를 청한다 (LeaveMatchRequested).</summary>
    public readonly struct MatchFolded
    {
        public MatchFolded(FoldCause cause)
        {
            Cause = cause;
        }

        public FoldCause Cause { get; }
    }
}
