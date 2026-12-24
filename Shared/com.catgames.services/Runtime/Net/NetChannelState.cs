namespace CatGames.Net
{
    /// <summary>채널의 상태. 번호와 최대 크기는 Open 일 때만 뜻이 있다.</summary>
    public enum NetChannelState : byte
    {
        /// <summary>아직 이어지지 않았다 (손님은 방장에게서 제 번호를 받기 전). 번호는 −1 이고 보내기는 NotConnected 다.</summary>
        Connecting = 0,

        /// <summary>이어졌다. LocalId, HostId, MaxPayload 가 정해졌고 닫힐 때까지 바뀌지 않는다.</summary>
        Open,

        /// <summary>닫혔다 (Close 를 불렀거나, 손님이 방장을 잃었다). 다시 열리지 않는다.</summary>
        Closed,
    }
}
