using System;
using System.Collections.Generic;
using CatGames.Net;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 손으로 움직이는 채널: 시험이 받을 것을 줄 세우고 보낸 것을 본다. 링크만 따로 볼 때 쓴다 (가짜 방은 번호를 다시 쓰지 못하고 범위 밖 번호를 못 준다).
    /// </summary>
    internal sealed class StubChannel : INetChannel
    {
        private readonly Queue<KeyValuePair<NetEvent, byte[]>> _incoming = new Queue<KeyValuePair<NetEvent, byte[]>>();

        public StubChannel(int localId, int hostId)
        {
            LocalId = localId;
            HostId = hostId;
        }

        public NetChannelState State { get; set; } = NetChannelState.Open;
        public int LocalId { get; set; }
        public int HostId { get; set; }
        public bool IsHost => LocalId == HostId;
        public int Payload { get; set; } = 1200;

        /// <summary>신뢰 길의 Send 가 돌려줄 값 (Busy 로 두면 창이 찬 것이다).</summary>
        public NetSendResult ReliableResult { get; set; } = NetSendResult.Sent;

        /// <summary>보낸 것: (받는 기기, 길, 바이트).</summary>
        public List<Sent> Outgoing { get; } = new List<Sent>();
        public int Pumps { get; private set; }
        public int Flushes { get; private set; }
        public bool IsClosed { get; private set; }

        public void Arrive(int from, NetDelivery delivery, byte[] bytes)
        {
            _incoming.Enqueue(new KeyValuePair<NetEvent, byte[]>(new NetEvent(NetEventKind.Data, from, bytes.Length, delivery), bytes));
        }

        public void Arrive(NetEventKind kind, int peer, NetLeaveReason reason = NetLeaveReason.Unknown)
        {
            _incoming.Enqueue(new KeyValuePair<NetEvent, byte[]>(new NetEvent(kind, peer, 0, NetDelivery.Reliable, reason), new byte[0]));
        }

        public int MaxPayload(NetDelivery delivery)
        {
            return Payload;
        }

        public void Pump()
        {
            Pumps++;
        }

        public NetSendResult Send(int toPeer, NetDelivery delivery, ReadOnlySpan<byte> payload)
        {
            if (delivery == NetDelivery.Reliable && ReliableResult != NetSendResult.Sent) return ReliableResult;
            Outgoing.Add(new Sent(toPeer, delivery, payload.ToArray()));
            return NetSendResult.Sent;
        }

        public bool Poll(byte[] buffer, out NetEvent netEvent)
        {
            netEvent = default;
            if (_incoming.Count == 0) return false;
            KeyValuePair<NetEvent, byte[]> next = _incoming.Dequeue();
            Buffer.BlockCopy(next.Value, 0, buffer, 0, next.Value.Length);
            netEvent = next.Key;
            return true;
        }

        public void Flush()
        {
            Flushes++;
        }

        /// <summary>끊으라고 한 번호 (차례대로).</summary>
        public List<int> Disconnected { get; } = new List<int>();

        public void Disconnect(int peer)
        {
            Disconnected.Add(peer);
        }

        public void Close()
        {
            IsClosed = true;
            State = NetChannelState.Closed;
        }

        internal readonly struct Sent
        {
            public Sent(int to, NetDelivery delivery, byte[] bytes)
            {
                To = to;
                Delivery = delivery;
                Bytes = bytes;
            }

            public int To { get; }
            public NetDelivery Delivery { get; }
            public byte[] Bytes { get; }
        }
    }
}
