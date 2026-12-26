namespace CatGames.CatMakja.Core
{
    /// <summary>온라인 경기의 결과에 붙는 한마디: 이 결과가 어떻게 난 것인가.</summary>
    public enum ResultNote
    {
        None,

        /// <summary>방장과 끊겨 이 기기에서 혼자 끝냈다. 결과는 이 기기만의 것이다.</summary>
        FinishedAlone,

        /// <summary>상대가 나가 AI 가 이어 뛰었다.</summary>
        RivalGone,

        /// <summary>결과를 보는 사이 친구가 방을 나갔다.</summary>
        FriendLeft,

        /// <summary>결과를 보는 사이 방이 닫혔다 (방장이 나갔다, 연결이 끊겼다).</summary>
        RoomClosed,

        /// <summary>같은 편의 사람이 나가 AI 가 이어 뛰었다 (상대는 그대로다).</summary>
        AllyGone,

        /// <summary>방장인 내가 끝까지 함께한 사람 없이 끝낸 시리즈의 판이다: 승수에 세지 않는다 (같은 판을 다시 할 수 있다).</summary>
        NotCounted,
    }
}
