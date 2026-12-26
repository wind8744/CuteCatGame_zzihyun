using System;

namespace CatGames.Net.TestSupport
{
    /// <summary>가짜 방의 자리 하나. FakeNet.AddPeer 가 만든다.</summary>
    public sealed class FakeNetChannel : INetChannel
    {
        private readonly FakeNet _net;
        private bool _isClosed;

        internal FakeNetChannel(FakeNet net, int id)
        {
            _net = net;
            LocalId = id;
        }

        public NetChannelState State => _isClosed || _net.IsGone(LocalId) ? NetChannelState.Closed : NetChannelState.Open;
        public int LocalId { get; }
        public int HostId => 0;
        public bool IsHost => LocalId == 0;

        public int MaxPayload(NetDelivery delivery)
        {
            return _net.MaxPayload;
        }

        public void Pump()
        {
            _net.Pump(LocalId);
        }

        public NetSendResult Send(int toPeer, NetDelivery delivery, ReadOnlySpan<byte> payload)
        {
            return _net.Send(LocalId, toPeer, delivery, payload);
        }

        public bool Poll(byte[] buffer, out NetEvent netEvent)
        {
            return _net.Poll(LocalId, buffer, out netEvent);
        }

        public void Flush()
        {
            _net.Flush(LocalId);
        }

        public void Disconnect(int peer)
        {
            if (_isClosed) return;
            _net.Disconnect(LocalId, peer);
        }

        public void Close()
        {
            _isClosed = true;
            _net.Close(LocalId);
        }
    }
}
