namespace CatGames.Net
{
    /// <summary>방을 만들거나 들어갈 때의 조건. 만드는 쪽과 들어가는 쪽이 같은 Protocol 을 줘야 만난다.</summary>
    public readonly struct RoomRequest
    {
        /// <summary>
        /// maxPeers 는 방의 기기 수의 상한 (방장 포함, 2 이상 NetLimits.MaxPeers 이하. 만드는 쪽의 값이 쓰인다), protocol 은 앱의 규약 번호,
        /// timeoutSeconds 는 답을 기다리는 기한 (청한 쪽의 시계로 잰다. 0 이하면 구현의 기본) 이다.
        /// </summary>
        public RoomRequest(int maxPeers, uint protocol, double timeoutSeconds = 0.0)
        {
            MaxPeers = maxPeers;
            Protocol = protocol;
            TimeoutSeconds = timeoutSeconds;
        }

        public int MaxPeers { get; }
        public uint Protocol { get; }
        public double TimeoutSeconds { get; }
    }
}
