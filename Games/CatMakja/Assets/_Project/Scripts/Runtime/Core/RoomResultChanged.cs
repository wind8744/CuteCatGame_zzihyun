namespace CatGames.CatMakja.Core
{
    /// <summary>
    /// 방에서 한 경기의 결과 카드가 떠 있는 동안 방의 사정이 바뀌었다: 누가 한 판 더를 눌렀는가, 친구가 나갔는가, 방이 닫혔는가.
    /// 결과 카드가 큰 단추와 한마디를 다시 차린다.
    /// </summary>
    public readonly struct RoomResultChanged
    {
        public RoomResultChanged(ResultNext next, ResultNote note, bool isWaiting, bool isFriendWaiting)
        {
            Next = next;
            Note = note;
            IsWaiting = isWaiting;
            IsFriendWaiting = isFriendWaiting;
        }

        /// <summary>큰 단추가 하는 일: OnlineAgain (한 판 더), Room (방으로), Leave (나가기).</summary>
        public ResultNext Next { get; }

        /// <summary>한 판 더를 할 수 없게 된 까닭의 한마디.</summary>
        public ResultNote Note { get; }

        /// <summary>내가 한 판 더를 눌렀고 친구를 기다린다.</summary>
        public bool IsWaiting { get; }

        /// <summary>친구가 한 판 더를 눌렀고 나를 기다린다.</summary>
        public bool IsFriendWaiting { get; }
    }
}
