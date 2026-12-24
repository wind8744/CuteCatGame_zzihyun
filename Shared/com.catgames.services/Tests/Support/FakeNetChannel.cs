using System;

namespace CatGames.Net.TestSupport
{
    /// <summary>가짜 방의 자리 하나. FakeNet.AddPeer 가 만든다.</summary>
    public sealed class FakeNetChannel : INetChannel
    {
        private readonly FakeNet _net;

        internal FakeNetChannel(FakeNet net, int id)
        {
            _net = net;
            LocalId = id;
        }

        public int LocalId { get; }
        public int HostId => 0;
        public bool IsHost => LocalId == 0;

        public int MaxPayload(NetDelivery delivery)
        {
            return _net.MaxPayload;
        }

        public NetSendResult Send(int toPeer, NetDelivery delivery, ReadOnlySpan<byte> payload)
        {
            return _net.Send(LocalId, toPeer, delivery, payload);
        }

        public bool Poll(byte[] buffer, out NetEvent netEvent)
        {
            return _net.Poll(LocalId, buffer, out netEvent);
        }

        public void Close()
        {
            _net.Close(LocalId);
        }
    }
}
