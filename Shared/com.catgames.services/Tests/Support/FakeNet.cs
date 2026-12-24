using System;
using System.Collections.Generic;

namespace CatGames.Net.TestSupport
{
    /// <summary>
    /// 한 프로세스 안의 가짜 방 (M2 §3.6). 가상 시계 위에서 지연, 흔들림, 손실, 중복, 순서 바뀜, 한 방향이나 양쪽의 끊김, 조용히 죽는 연결,
    /// 신뢰 창의 거절을 씨앗으로 재현한다. 별 모양만 허락한다 (손님끼리 보내면 NotAllowed). 방장을 먼저 더한다.
    /// 꾸준한 상태에서 할당하지 않는다 (묶음은 돌려 쓴다): 세션의 할당 시험이 이 위에서 돈다.
    /// </summary>
    public sealed class FakeNet
    {
        /// <summary>끊김이 풀리지 않는다.</summary>
        public const double Forever = double.PositiveInfinity;

        /// <summary>신뢰 묶음 하나가 다시 보내지는 횟수의 상한. 손실 1 인 링크 (비신뢰는 모두 사라진다) 에서도 신뢰 묶음은 늦게나마 닿는다.</summary>
        public const int MaxResends = 8;

        private const int MaxPeers = 8;
        private const int DefaultMaxPayload = 1200;
        private const int DefaultReliableWindow = 32;

        private readonly List<FakeNetChannel> _peers = new List<FakeNetChannel>();
        private readonly List<Packet> _flying = new List<Packet>();
        private readonly Stack<Packet> _pool = new Stack<Packet>();
        private readonly FakeLinkProfile[] _profiles = new FakeLinkProfile[MaxPeers];

        // [보내는 쪽, 받는 쪽]: 이 시각까지 그 방향은 끊겨 있다
        private readonly double[,] _blackoutUntil = new double[MaxPeers, MaxPeers];

        // [보내는 쪽, 받는 쪽]: 마지막 신뢰 묶음이 닿는 시각 (보낸 순서를 지킨다)
        private readonly double[,] _reliableTail = new double[MaxPeers, MaxPeers];
        private readonly int[,] _reliableFlying = new int[MaxPeers, MaxPeers];
        private readonly bool[] _gone = new bool[MaxPeers];
        private readonly bool[] _knownGone = new bool[MaxPeers];
        private FakeRandom _random;
        private long _order;

        public FakeNet(uint seed)
        {
            _random = new FakeRandom(seed);
            for (int i = 0; i < MaxPeers; i++)
            {
                _profiles[i] = FakeLinkProfile.Perfect;
            }
        }

        /// <summary>가상 시각 (초).</summary>
        public double Now { get; private set; }

        /// <summary>두 길의 최대 크기 (바이트).</summary>
        public int MaxPayload { get; set; } = DefaultMaxPayload;

        /// <summary>한 방향에 아직 닿지 않은 신뢰 묶음이 이만큼이면 보내기를 거절한다 (Busy).</summary>
        public int ReliableWindow { get; set; } = DefaultReliableWindow;

        /// <summary>비신뢰로 보낸 묶음, 사라진 묶음, 겹쳐 닿은 묶음의 수.</summary>
        public int SentUnreliable { get; private set; }
        public int Lost { get; private set; }
        public int Duplicated { get; private set; }

        /// <summary>자리를 하나 더한다. 처음 더한 것이 방장 (번호 0), 그 뒤는 손님 (1, 2, …) 이다. 서로에게 PeerJoined 가 간다.</summary>
        public FakeNetChannel AddPeer()
        {
            if (_peers.Count >= MaxPeers) throw new InvalidOperationException("가짜 방은 " + MaxPeers + " 자리까지다");
            var channel = new FakeNetChannel(this, _peers.Count);
            _peers.Add(channel);
            if (channel.LocalId != 0)
            {
                Notify(NetEventKind.PeerJoined, channel.LocalId, 0);
                Notify(NetEventKind.PeerJoined, 0, channel.LocalId);
            }

            return channel;
        }

        /// <summary>가상 시계를 그 시각으로 옮긴다 (뒤로는 가지 않는다).</summary>
        public void AdvanceTo(double now)
        {
            if (now > Now) Now = now;
        }

        /// <summary>손님 guest 와 방장 사이 링크의 사정을 정한다. 이미 날아가는 묶음은 그대로다.</summary>
        public void SetProfile(int guest, FakeLinkProfile profile)
        {
            _profiles[guest] = profile;
        }

        /// <summary>
        /// from → to 방향을 until 시각까지 끊는다. 그동안 보낸 비신뢰 묶음은 사라지고, 신뢰 묶음은 풀린 뒤에 닿는다 (Forever 면 영영 닿지 않는다).
        /// </summary>
        public void Block(int from, int to, double until)
        {
            _blackoutUntil[from, to] = until;
        }

        /// <summary>손님 guest 와 방장 사이를 두 방향 모두 until 까지 끊는다.</summary>
        public void BlockBoth(int guest, double until)
        {
            Block(guest, 0, until);
            Block(0, guest, until);
        }

        /// <summary>
        /// 그 자리가 사라진다. notify 면 전송이 알아챈 것이다: 남은 쪽이 PeerLeft 를 받는다. 아니면 조용히 죽는다 (보내는 쪽은 Sent 를 받고 아무것도 닿지 않는다).
        /// </summary>
        public void Kill(int peer, bool notify)
        {
            if (_gone[peer]) return;
            _gone[peer] = true;
            if (!notify) return;
            _knownGone[peer] = true;
            if (peer == 0)
            {
                for (int i = 1; i < _peers.Count; i++)
                {
                    Notify(NetEventKind.PeerLeft, 0, i);
                }
            }
            else
            {
                Notify(NetEventKind.PeerLeft, peer, 0);
            }
        }

        internal NetSendResult Send(int from, int to, NetDelivery delivery, ReadOnlySpan<byte> payload)
        {
            if (_gone[from]) return NetSendResult.NotConnected;
            if (to == from || to < 0 || to >= _peers.Count) return NetSendResult.NotConnected;
            if (from != 0 && to != 0) return NetSendResult.NotAllowed;
            if (payload.Length > MaxPayload) return NetSendResult.TooLarge;

            // 조용히 죽은 자리로 보낸 것은 아무 데도 닿지 않는다. 전송이 알아챈 뒤에는 보내기가 거절된다.
            if (_gone[to])
            {
                if (_knownGone[to]) return NetSendResult.NotConnected;
                if (delivery == NetDelivery.Unreliable) SentUnreliable++;
                Lost++;
                return NetSendResult.Sent;
            }

            int guest = from == 0 ? to : from;
            FakeLinkProfile profile = _profiles[guest];
            double blackout = _blackoutUntil[from, to];
            double delay = profile.Delay + (from != 0 ? profile.UpDelay : profile.DownDelay);
            if (delivery == NetDelivery.Reliable)
            {
                if (_reliableFlying[from, to] >= ReliableWindow) return NetSendResult.Busy;
                double at = Now + delay + _random.Range(0.0, profile.Jitter);
                for (int tries = 0; tries < MaxResends && _random.Chance(profile.Loss); tries++) at += profile.Resend;
                if (blackout > Now) at = blackout + delay + profile.Resend;
                if (at < _reliableTail[from, to]) at = _reliableTail[from, to];
                _reliableTail[from, to] = at;
                _reliableFlying[from, to]++;
                Launch(NetEventKind.Data, from, to, delivery, payload, at);
                return NetSendResult.Sent;
            }

            SentUnreliable++;
            if (blackout > Now || _random.Chance(profile.Loss))
            {
                Lost++;
                return NetSendResult.Sent;
            }

            double arrive = Now + delay + _random.Range(0.0, profile.Jitter);
            if (_random.Chance(profile.Reorder)) arrive += profile.ReorderDelay;
            Launch(NetEventKind.Data, from, to, delivery, payload, arrive);
            if (_random.Chance(profile.Duplicate))
            {
                Duplicated++;
                Launch(NetEventKind.Data, from, to, delivery, payload, arrive + _random.Range(0.0, profile.Jitter + delay));
            }

            return NetSendResult.Sent;
        }

        internal bool Poll(int to, byte[] buffer, out NetEvent netEvent)
        {
            netEvent = default;
            if (_gone[to]) return false;
            int best = -1;
            for (int i = 0; i < _flying.Count; i++)
            {
                Packet p = _flying[i];
                if (p.To != to || p.At > Now) continue;
                if (best < 0 || p.At < _flying[best].At || (p.At == _flying[best].At && p.Order < _flying[best].Order)) best = i;
            }

            if (best < 0) return false;
            Packet packet = _flying[best];
            _flying[best] = _flying[_flying.Count - 1];
            _flying.RemoveAt(_flying.Count - 1);
            if (packet.Kind == NetEventKind.Data)
            {
                if (packet.Delivery == NetDelivery.Reliable) _reliableFlying[packet.From, packet.To]--;
                Buffer.BlockCopy(packet.Data, 0, buffer, 0, packet.Length);
            }

            netEvent = new NetEvent(packet.Kind, packet.From, packet.Length, packet.Delivery);
            _pool.Push(packet);

            // 죽은 자리가 죽기 전에 보낸 것은 닿는다. 죽은 뒤에는 Send 가 막는다.
            return true;
        }

        internal void Close(int peer)
        {
            Kill(peer, true);
        }

        private void Notify(NetEventKind kind, int about, int to)
        {
            Launch(kind, about, to, NetDelivery.Reliable, ReadOnlySpan<byte>.Empty, Now);
        }

        private void Launch(NetEventKind kind, int from, int to, NetDelivery delivery, ReadOnlySpan<byte> payload, double at)
        {
            Packet packet = _pool.Count > 0 ? _pool.Pop() : new Packet();
            if (packet.Data == null || packet.Data.Length < payload.Length) packet.Data = new byte[Math.Max(payload.Length, MaxPayload)];
            payload.CopyTo(packet.Data);
            packet.Kind = kind;
            packet.From = from;
            packet.To = to;
            packet.Delivery = delivery;
            packet.Length = payload.Length;
            packet.At = at;
            packet.Order = _order++;
            _flying.Add(packet);
        }

        private sealed class Packet
        {
            public NetEventKind Kind { get; set; }
            public int From { get; set; }
            public int To { get; set; }
            public NetDelivery Delivery { get; set; }
            public byte[] Data { get; set; }
            public int Length { get; set; }
            public double At { get; set; }
            public long Order { get; set; }
        }
    }
}
