namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 온라인 경기가 접혔다. 화면이 까닭을 보이고 나가기를 청한다 (LeaveMatchRequested). 창이 떠 있는 동안 갈 곳이 바뀌면 (방이 닫혔다) 다시 온다.
    /// </summary>
    public readonly struct MatchFolded
    {
        public MatchFolded(FoldCause cause, bool goesToRoom = false, bool canRetry = false, bool isRetryWaiting = false)
        {
            Cause = cause;
            GoesToRoom = goesToRoom;
            CanRetry = canRetry;
            IsRetryWaiting = isRetryWaiting;
        }

        public FoldCause Cause { get; }

        /// <summary>단추를 누르면 방으로 돌아가는가 (방이 살아 있다). 아니면 방 밖으로 나간다. 단추의 글이 하는 일과 같아야 한다.</summary>
        public bool GoesToRoom { get; }

        /// <summary>같은 판을 다시 할 수 있는가: 그 판이 방에서 이긴 팀 없이 끝났다 (방장 쪽이 접혔다). "다시 하기" 단추가 보인다 (RematchRequested 를 청한다).</summary>
        public bool CanRetry { get; }

        /// <summary>"다시 하기" 를 이미 골랐는가: 남은 사람들이 고르기를 기다린다.</summary>
        public bool IsRetryWaiting { get; }
    }
}
