namespace CatGames.Net
{
    /// <summary>채널에서 끌어온 것 하나. Data 면 받은 바이트가 부른 쪽의 버퍼 앞 Length 만큼에 있다.</summary>
    public readonly struct NetEvent
    {
        public NetEvent(NetEventKind kind, int peer, int length, NetDelivery delivery)
        {
            Kind = kind;
            Peer = peer;
            Length = length;
            Delivery = delivery;
        }

        public NetEventKind Kind { get; }

        /// <summary>보낸 (또는 들어오고 나간) 쪽의 번호.</summary>
        public int Peer { get; }
        public int Length { get; }
        public NetDelivery Delivery { get; }
    }
}
