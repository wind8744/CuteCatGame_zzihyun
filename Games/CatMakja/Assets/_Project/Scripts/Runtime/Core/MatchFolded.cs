namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 온라인 경기가 접혔다. 화면이 까닭을 보이고 나가기를 청한다 (LeaveMatchRequested). 창이 떠 있는 동안 갈 곳이 바뀌면 (방이 닫혔다) 다시 온다.
    /// </summary>
    public readonly struct MatchFolded
    {
        public MatchFolded(FoldCause cause, bool goesToRoom = false)
        {
            Cause = cause;
            GoesToRoom = goesToRoom;
        }

        public FoldCause Cause { get; }

        /// <summary>단추를 누르면 방으로 돌아가는가 (방이 살아 있다). 아니면 방 밖으로 나간다. 단추의 글이 하는 일과 같아야 한다.</summary>
        public bool GoesToRoom { get; }
    }
}
