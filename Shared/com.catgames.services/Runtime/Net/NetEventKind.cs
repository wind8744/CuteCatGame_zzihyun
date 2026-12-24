namespace CatGames.Net
{
    /// <summary>채널에서 끌어온 것의 종류.</summary>
    public enum NetEventKind : byte
    {
        None = 0,

        /// <summary>남이 보낸 바이트.</summary>
        Data,

        /// <summary>누가 들어왔다 (방장에게는 손님마다, 손님에게는 방장).</summary>
        PeerJoined,

        /// <summary>누가 나갔다. 전송이 알아챈 때에만 온다: 조용히 죽은 연결은 게임 규약이 자기 시계로 잰다.</summary>
        PeerLeft,
    }
}
