namespace CatGames.CatMakja.Match
{
    /// <summary>방의 주인 (RoomDesk) 이 지금 어디에 있는가. 화면이 이것으로 무엇을 보일지 고른다.</summary>
    public enum DeskStage
    {
        /// <summary>방이 없다.</summary>
        Idle,

        /// <summary>이 빌드의 지문을 재는 중이다 (온라인에 처음 들어설 때 한 번). 끝나면 곧바로 방을 만들거나 찾는다.</summary>
        Preparing,

        /// <summary>방 서비스가 방을 만들거나 찾는 중이다.</summary>
        Entering,

        /// <summary>방장의 답을 기다리는 중이다 (손님).</summary>
        Greeting,

        /// <summary>방 안이다. 고르는 중인지, 경기인지, 결과인지는 방의 상태 (Room.State.Phase) 가 말한다.</summary>
        Joined,

        /// <summary>들어가지 못했거나 방이 닫혔다. 까닭은 RoomDesk.Trouble 이고, 화면이 읽은 뒤 Dismiss 로 치운다.</summary>
        Failed,
    }
}
