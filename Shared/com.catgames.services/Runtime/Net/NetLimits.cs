namespace CatGames.Net
{
    /// <summary>채널과 그 위의 규약이 함께 쓰는 한도. 번호를 배열의 색인으로 쓰는 쪽은 이 값 하나만 본다.</summary>
    public static class NetLimits
    {
        /// <summary>방 하나의 기기 수의 상한. 채널의 번호 (LocalId, HostId, NetEvent.Peer) 는 0 이상이고 이 값보다 작다.</summary>
        public const int MaxPeers = 16;
    }
}
