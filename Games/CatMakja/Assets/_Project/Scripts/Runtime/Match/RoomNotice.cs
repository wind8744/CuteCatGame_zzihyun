namespace CatGames.CatMakja.Match
{
    /// <summary>방 안에서 잠깐 알릴 일 (방 화면의 한 줄). None 의 자리는 비어 있다.</summary>
    public enum RoomNotice
    {
        None,

        /// <summary>친구가 들어왔다.</summary>
        FriendJoined,

        /// <summary>친구가 나갔다.</summary>
        FriendLeft,

        /// <summary>시작한 경기를 열지 못해 방으로 돌아왔다.</summary>
        MatchCanceled,

        /// <summary>방금 한 일을 방장이 받지 않았다 (그 사이 방이 달라졌다).</summary>
        AskRejected,

        /// <summary>들어오려던 기기의 게임이 옛 버전이다 (방장에게).</summary>
        GuestOutdated,

        /// <summary>들어오려던 기기의 게임이 더 새 버전이다: 내가 업데이트한다 (방장에게).</summary>
        HostOutdated,

        /// <summary>들어오려던 기기가 함께 할 수 없는 부류다 (방장에게).</summary>
        GuestOtherClass,

        /// <summary>코드를 복사했다.</summary>
        CodeCopied,
    }
}
