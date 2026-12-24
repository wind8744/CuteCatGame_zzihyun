namespace CatGames.Net
{
    /// <summary>채널에서 끌어온 것 하나. Data 면 받은 바이트가 부른 쪽의 버퍼 앞 Length 만큼에 있다.</summary>
    public readonly struct NetEvent
    {
        public NetEvent(NetEventKind kind, int peer, int length, NetDelivery delivery)
            : this(kind, peer, length, delivery, NetLeaveReason.Unknown)
        {
        }

        public NetEvent(NetEventKind kind, int peer, int length, NetDelivery delivery, NetLeaveReason reason)
        {
            Kind = kind;
            Peer = peer;
            Length = length;
            Delivery = delivery;
            Reason = reason;
        }

        public NetEventKind Kind { get; }

        /// <summary>보낸 (또는 들어오고 나간) 쪽의 번호. 0 이상이고 NetLimits.MaxPeers 보다 작다.</summary>
        public int Peer { get; }
        public int Length { get; }

        /// <summary>Data 가 온 길. 전송이 아는 값이다 (보낸 쪽이 적은 값이 아니다).</summary>
        public NetDelivery Delivery { get; }

        /// <summary>PeerLeft 의 까닭.</summary>
        public NetLeaveReason Reason { get; }
    }
}
