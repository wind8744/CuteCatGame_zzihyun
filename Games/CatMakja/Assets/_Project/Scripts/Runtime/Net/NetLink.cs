using System;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 방 하나의 링크 (M2 §3.6). 채널을 끌어오는 주인은 이것 하나다: 방이 사는 동안 살고, 턴마다의 세션은 여기에 붙었다 떨어진다.
    /// 쥐는 것: 채널, 기기별 시계 (PeerClock), 기기별 마지막으로 들은 때, 신뢰 메시지 줄. 그래서 살아 있음과 시계는 턴 사이에도 재고,
    /// 앞 턴의 신뢰 메시지는 세션이 바뀌어도 넣은 차례대로 간다.
    /// 받은 것은 첫 바이트의 층으로 가른다 (Wire): 링크의 것은 스스로 쓰고, 경기의 것은 그 턴의 세션에, 방의 것은 방에 넘긴다.
    /// 받을 세션이 아직 없는 턴의 신뢰 메시지 (다음 턴의 TurnStart) 는 한도 안에서 들고 있다가 그 세션이 붙으면 온 차례대로 넘긴다.
    /// 주인이 렌더 프레임마다 Pump(now) → (방, 세션의 Update) → Flush() 를 부른다. 엔진을 모르고 꾸준한 상태에서 할당하지 않는다.
    /// </summary>
    public sealed class NetLink
    {
        private const int MaxPeers = NetLimits.MaxPeers;
        private const int NoTurn = -1;
        private const int MinPayload = 64;

        private readonly INetChannel _channel;
        private readonly LinkTuning _tuning;
        private readonly PeerClocks _clocks = new PeerClocks();
        private readonly ReliableOutbox _outbox;
        private readonly byte[] _recv;
        private readonly byte[] _reliable;
        private readonly byte[] _unreliable;
        private readonly bool[] _connected = new bool[MaxPeers];
        private readonly double[] _lastHeard = new double[MaxPeers];
        private readonly double[] _lastTimed = new double[MaxPeers];

        // 신뢰 줄의 몫이 찬 상대 (다음 Pump 가 잃은 것으로 다룬다), 그렇게 잃은 방장 (손님)
        private readonly bool[] _clogged = new bool[MaxPeers];
        private bool _hasClog;

        // 받을 세션이 아직 없는 턴의 신뢰 메시지 (온 차례대로)
        private readonly byte[][] _heldBytes;
        private readonly int[] _heldLength;
        private readonly int[] _heldFrom;
        private readonly double[] _heldAt;
        private int _heldCount;

        private IMatchListener _match;
        private int _closedTurn = NoTurn;
        private bool _isClosed;

        public NetLink(INetChannel channel, LinkTuning tuning = null)
        {
            _channel = channel ?? throw new ArgumentNullException(nameof(channel));
            _tuning = tuning ?? new LinkTuning();
            if (channel.State != NetChannelState.Open) throw new ArgumentException("채널이 열린 뒤에 링크를 만든다 (번호와 최대 크기가 그때 정해진다)", nameof(channel));
            LocalId = channel.LocalId;
            HostId = channel.HostId;
            IsHost = channel.IsHost;
            if (LocalId < 0 || LocalId >= MaxPeers || HostId < 0 || HostId >= MaxPeers || IsHost != (LocalId == HostId))
            {
                throw new ArgumentException("채널의 번호가 규약의 범위 (0.." + (MaxPeers - 1) + ") 밖이다", nameof(channel));
            }

            MaxReliable = channel.MaxPayload(NetDelivery.Reliable);
            MaxUnreliable = channel.MaxPayload(NetDelivery.Unreliable);
            if (MaxReliable < MinPayload || MaxUnreliable < MinPayload) throw new ArgumentException("채널의 최대 크기가 너무 작다", nameof(channel));
            if (_tuning.HoldCapacity < 1) throw new ArgumentOutOfRangeException(nameof(tuning));
            _recv = new byte[MaxReliable > MaxUnreliable ? MaxReliable : MaxUnreliable];
            _reliable = new byte[MaxReliable];
            _unreliable = new byte[MaxUnreliable];
            Stats = new LinkStats();
            Emotes = new EmoteLine(this, _tuning);
            Picks = new PickLine(this, _tuning);
            _outbox = new ReliableOutbox(MaxReliable, _tuning.OutboxCapacity, IsHost && _tuning.OutboxPeers > 1 ? _tuning.OutboxPeers : 1, Stats);
            _heldBytes = new byte[_tuning.HoldCapacity][];
            _heldLength = new int[_tuning.HoldCapacity];
            _heldFrom = new int[_tuning.HoldCapacity];
            _heldAt = new double[_tuning.HoldCapacity];
            for (int i = 0; i < _heldBytes.Length; i++)
            {
                _heldBytes[i] = new byte[MaxReliable];
            }

            for (int i = 0; i < MaxPeers; i++)
            {
                _lastHeard[i] = double.NegativeInfinity;
                _lastTimed[i] = double.NegativeInfinity;
            }

            // 손님의 채널이 열렸다는 것은 방장과 이어졌다는 뜻이다
            if (!IsHost) _connected[HostId] = true;
        }

        public int LocalId { get; }
        public int HostId { get; }
        public bool IsHost { get; }

        /// <summary>두 길의 최대 크기 (링크의 머리를 포함한 메시지 전체). 채널이 사는 동안 바뀌지 않는다.</summary>
        public int MaxReliable { get; }
        public int MaxUnreliable { get; }
        public LinkStats Stats { get; }

        /// <summary>마지막 Pump 의 시각 (이 기기의 단조 시계, 초).</summary>
        public double Now { get; private set; }

        /// <summary>이모트의 줄. 링크가 사는 동안 (방, 턴, 턴 사이, 경기가 끝난 뒤) 오간다.</summary>
        public EmoteLine Emotes { get; }

        /// <summary>소품 고르기의 줄. 대진 카드 동안 (턴이 열리기 전) 사람마다의 상태가 오간다.</summary>
        public PickLine Picks { get; }

        /// <summary>방의 것을 듣는 쪽 (S6 의 방). 없으면 방의 메시지는 세고 버린다.</summary>
        public IRoomListener Room { get; set; }

        /// <summary>아직 전송에 넘기지 못한 신뢰 메시지의 수. 닫기 전에 0 이 되기를 기다릴 수 있다.</summary>
        public int PendingReliable => _outbox.Count;

        /// <summary>그 기기와의 시계 (왕복 시간, 시계의 차). 방에 있는 동안 내내 잰다.</summary>
        public PeerClock Clock(int peer)
        {
            return _clocks.For(peer);
        }

        /// <summary>전송이 그 기기와 이어져 있다고 아는가 (들어옴을 들었고 나감은 못 들었다).</summary>
        public bool IsConnected(int peer)
        {
            return peer >= 0 && peer < MaxPeers && _connected[peer];
        }

        /// <summary>
        /// 그 기기가 이 링크의 말 상대인가: 이어져 있고, 방이 있으면 방 안의 기기다. 방장의 채널에는 방에 받지 않은 기기 (인사 전, 거절한 뒤) 도 잠깐 이어져 있다:
        /// 그런 기기의 이모트와 소품 고르기와 경기의 말은 듣지도 넘기지도 않고, 방의 것을 그 기기에 보내지도 않는다.
        /// </summary>
        public bool IsPeer(int peer)
        {
            return IsConnected(peer) && (Room == null || Room.IsMember(peer));
        }

        /// <summary>그 상대에게 갈 신뢰 메시지가 아직 줄에 있는가.</summary>
        public bool HasPendingFor(int peer)
        {
            return peer >= 0 && peer < MaxPeers && _outbox.HasFor(peer);
        }

        /// <summary>그 상대의 신뢰 줄이 차서 잃은 것으로 봤는가 (손님이 방장을: 방이 이것을 보고 닫는다).</summary>
        public bool IsClogged(int peer)
        {
            return peer >= 0 && peer < MaxPeers && _clogged[peer];
        }

        /// <summary>
        /// 방장이 한 상대를 끊는다 (INetChannel.Disconnect). 줄에 남은 그 상대의 몫은 버린다. 나감은 채널이 알리는 대로 (다음 Pump 까지) 온다.
        /// 꼭 전할 말 (거절의 까닭) 은 먼저 보내고 HasPendingFor 가 거짓이 된 뒤 잠깐 기다렸다가 부른다.
        /// </summary>
        public void Disconnect(int peer)
        {
            if (_isClosed || !IsHost || peer < 0 || peer >= MaxPeers || peer == LocalId) return;
            _outbox.Purge(peer);
            _channel.Disconnect(peer);
        }

        /// <summary>그 상대에게 가려던 신뢰 메시지를 버린다 (방이 그 손님을 내보냈다: 뒤에 넣는 거절의 까닭만 간다).</summary>
        public void DropPendingFor(int peer)
        {
            if (peer >= 0 && peer < MaxPeers) _outbox.Purge(peer);
        }

        /// <summary>그 기기에게서 마지막으로 무엇이든 들은 때 (Pump 의 시각). 들은 적이 없으면 음의 무한대.</summary>
        public double LastHeard(int peer)
        {
            return peer >= 0 && peer < MaxPeers ? _lastHeard[peer] : double.NegativeInfinity;
        }

        /// <summary>
        /// 프레임의 앞에서 한 번. 채널에 닿은 것을 모두 끌어와 층대로 넘긴다. now 는 이 기기의 단조 시계 (초) 이고 세션의 Update 에 주는 값과 같다.
        /// </summary>
        public void Pump(double now)
        {
            if (_isClosed) return;
            if (now > Now) Now = now;
            _channel.Pump();
            DeliverHeld();
            while (_channel.Poll(_recv, out NetEvent e))
            {
                int peer = e.Peer;
                if (peer < 0 || peer >= MaxPeers || peer == LocalId)
                {
                    Stats.Stray++;
                    continue;
                }

                switch (e.Kind)
                {
                    case NetEventKind.Data:
                        OnData(peer, e.Length, e.Delivery);
                        break;
                    case NetEventKind.PeerJoined:
                        // 번호를 다시 쓰는 새 기기일 수 있다: 앞 기기의 시계를 물려받지 않는다
                        _connected[peer] = true;
                        _clogged[peer] = false;
                        _clocks.For(peer).Reset();
                        _lastHeard[peer] = Now;
                        _lastTimed[peer] = double.NegativeInfinity;
                        DropHeldFrom(peer);
                        Room?.OnPeerJoined(peer);
                        break;
                    case NetEventKind.PeerLeft:
                        _connected[peer] = false;
                        _clogged[peer] = false;
                        _outbox.Purge(peer);
                        _match?.OnPeerLeft(peer);
                        Room?.OnPeerLeft(peer, e.Reason);
                        break;
                }
            }

            if (_hasClog) LoseClogged();
        }

        /// <summary>
        /// 프레임의 뒤에서 한 번. 신뢰 줄을 보낼 수 있는 만큼 보내고, 조용했던 상대에게 빈 묶음을 보내고, 채널을 밀어낸다:
        /// 이 프레임에 받은 것에 대한 답이 이 프레임에 나간다.
        /// </summary>
        public void Flush()
        {
            if (_isClosed) return;
            _outbox.Flush(_channel);
            if (IsHost)
            {
                for (int p = 0; p < MaxPeers; p++)
                {
                    if (_connected[p]) KeepAlive(p);
                }
            }
            else if (_connected[HostId])
            {
                KeepAlive(HostId);
            }

            _channel.Flush();
        }

        /// <summary>
        /// 링크와 채널을 닫는다. 줄에 남은 신뢰 메시지를 한 번 더 밀어내 보지만 창이 차 있으면 가지 않는다:
        /// 꼭 전할 말이 있으면 PendingReliable 이 0 이 될 때까지 Pump·Flush 를 돌린 뒤에 닫는다.
        /// </summary>
        public void Close()
        {
            if (_isClosed) return;
            _outbox.Flush(_channel);
            _channel.Flush();
            _isClosed = true;
            _match = null;
            _channel.Close();
        }

        /// <summary>방의 신뢰 메시지를 쓰기 시작한다. kind 는 방 층 안의 종류 (0..63). 돌려준 것에 몸을 쓰고 SendRoom 에 넘긴다.</summary>
        public NetWriter BeginRoom(int kind)
        {
            if (kind < 0 || kind > Wire.KindMask) throw new ArgumentOutOfRangeException(nameof(kind));
            var w = new NetWriter(_reliable);
            w.Byte(Wire.Head(Wire.RoomLayer, kind));
            return w;
        }

        /// <summary>BeginRoom 으로 쓴 메시지를 신뢰 줄에 넣는다. 줄이 차서 넣지 못했으면 거짓.</summary>
        public bool SendRoom(int to, in NetWriter message)
        {
            return Queue(to, message.AsSpan(), ReliableOutbox.NoTag, false);
        }

        /// <summary>
        /// 통째로 보내는 방의 메시지 (상태) 를 신뢰 줄에 넣는다: 그 상대에게 아직 못 보낸 같은 종류의 옛것은 버리고 가장 새것 하나만 간다.
        /// 받는 쪽이 느려도 줄이 상태로 차지 않는다.
        /// </summary>
        public bool SendRoomLatest(int to, in NetWriter message)
        {
            ReadOnlySpan<byte> bytes = message.AsSpan();
            return bytes.Length > 0 && Queue(to, bytes, bytes[0], false);
        }

        // 세션이 붙는다: 그 턴의 메시지를 받는다. 들고 있던 그 턴의 메시지는 다음 Pump 가 먼저 넘긴다.
        internal void Attach(IMatchListener match)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            // 앞 세션이 이미 떨어졌으면 Detach 가 적어 둔 턴을 그대로 둔다: 지우면 그 턴의 늦은 메시지가 든 자리를 기한까지 차지한다
            if (_match != null && !ReferenceEquals(_match, match)) _closedTurn = _match.Turn;
            _match = match;
            if (_closedTurn == match.Turn) _closedTurn = NoTurn;
        }

        // 세션이 끝났다. 그 턴의 늦은 메시지는 받을 곳이 없다 (들고 있던 것은 다음 Pump 가 버린다).
        internal void Detach(IMatchListener match)
        {
            if (!ReferenceEquals(_match, match)) return;
            _closedTurn = match.Turn;
            _match = null;
        }

        internal NetWriter BeginMatch(int kind, int turn)
        {
            var w = new NetWriter(_reliable);
            w.Byte(Wire.Head(Wire.MatchLayer, kind));
            w.Byte(turn);
            return w;
        }

        // 경기의 신뢰 메시지는 하나도 빠지면 안 된다 (턴의 시작, 끝 기록, 자리를 넘긴다는 말): 줄이 차서 싣지 못하면 그 상대를 잃은 것으로 다룬다.
        // 방의 메시지는 방이 스스로 다시 보낸다 (상태는 통째로, 인사와 거절은 빚으로 적어 둔다).
        internal bool SendMatch(int to, in NetWriter message)
        {
            return Queue(to, message.AsSpan(), ReliableOutbox.NoTag, true);
        }

        // 비신뢰 묶음은 모두 시각 머리를 싣는다: 링크가 받는 쪽에서 왕복 시간과 시계의 차를 잰다
        internal NetWriter BeginMatchUnreliable(int to, int kind, int turn)
        {
            var w = new NetWriter(_unreliable);
            w.Byte(Wire.Head(Wire.MatchLayer, kind));
            _clocks.For(to).WriteHeader(ref w, Now);
            w.Byte(turn);
            return w;
        }

        // 링크 층의 비신뢰 묶음 (종류, 시각 머리). 몸은 돌려준 것에 이어 쓴다.
        internal NetWriter BeginLinkUnreliable(int to, int kind)
        {
            var w = new NetWriter(_unreliable);
            w.Byte(Wire.Head(Wire.LinkLayer, kind));
            _clocks.For(to).WriteHeader(ref w, Now);
            return w;
        }

        internal NetSendResult SendUnreliable(int to, in NetWriter message)
        {
            if (_isClosed) return NetSendResult.NotConnected;
            NetSendResult result = _channel.Send(to, NetDelivery.Unreliable, message.AsSpan());
            if (result != NetSendResult.Sent) return result;
            _lastTimed[to] = Now;
            Stats.PacketsSent++;
            Stats.BytesSent += message.Length;
            return result;
        }

        private bool Queue(int to, ReadOnlySpan<byte> message, int tag, bool isVital)
        {
            if (_isClosed || to < 0 || to >= MaxPeers || to == LocalId) return false;
            if (_outbox.Add(to, message, tag)) return true;

            // 빠지면 안 되는 말을 싣지 못했다 (그 상대의 몫이 찼다: 앞의 말을 오래 받지 못했다. 줄 전체가 찼거나 너무 큰 말이어도 같다).
            // 버리고 이어 가지 않는다: 까닭이 무엇이든 그 상대의 판은 이 말 없이 서지 못한다 (다음 Pump 에서 잃은 것으로 다룬다).
            if (isVital && _connected[to] && !_clogged[to])
            {
                _clogged[to] = true;
                _hasClog = true;
            }

            return false;
        }

        // 신뢰 줄이 찬 상대를 잃은 것으로 다룬다. 방장은 그 손님을 끊는다 (나감이 채널에서 와 세션과 방이 여느 나감처럼 다룬다).
        // 손님에게는 방장뿐이다: 세션에 방장을 잃었다고 알리고, 방은 IsClogged 를 보고 닫는다.
        private void LoseClogged()
        {
            _hasClog = false;
            for (int peer = 0; peer < MaxPeers; peer++)
            {
                if (!_clogged[peer] || !_connected[peer]) continue;
                Stats.Clogged++;
                if (IsHost)
                {
                    _clogged[peer] = false;
                    Disconnect(peer);
                    continue;
                }

                _outbox.Purge(peer);
                _match?.OnPeerLeft(peer);
            }
        }

        private void KeepAlive(int peer)
        {
            if (Now - _lastTimed[peer] < _tuning.KeepAliveSeconds) return;
            NetWriter w = BeginLinkUnreliable(peer, Wire.LinkProbe);
            if (SendUnreliable(peer, w) == NetSendResult.Sent) Stats.KeepAlives++;

            // 닿지 않는 상대 (전송이 이미 끊었다) 에게 프레임마다 다시 두드리지 않는다
            _lastTimed[peer] = Now;
        }

        private void OnData(int from, int length, NetDelivery delivery)
        {
            Stats.PacketsReceived++;

            // 별 모양: 손님은 방장의 말만 듣는다
            if (!IsHost && from != HostId)
            {
                Stats.Stray++;
                return;
            }

            var r = new NetReader(_recv, length);
            int head = r.Byte();
            if (delivery == NetDelivery.Unreliable) _clocks.For(from).ReadHeader(ref r, Now);
            if (r.IsBroken)
            {
                Stats.Broken++;
                return;
            }

            _lastHeard[from] = Now;
            int kind = head & Wire.KindMask;
            switch (head >> Wire.LayerShift)
            {
                case Wire.LinkLayer:
                    // 이모트와 소품 고르기는 시각 머리를 실은 비신뢰 묶음으로만 온다: 신뢰 길로 온 것은 규약에 없는 모양이다
                    if (kind == Wire.LinkProbe) break;
                    if (delivery != NetDelivery.Unreliable || (kind != Wire.LinkEmote && kind != Wire.LinkPick)) Stats.Broken++;
                    else if (!IsPeer(from)) Stats.Stray++;
                    else if (kind == Wire.LinkEmote) Emotes.OnMessage(from, ref r);
                    else Picks.OnMessage(from, ref r);
                    break;
                case Wire.MatchLayer:
                    // 방에 받지 않은 기기 (인사 전, 거절한 뒤) 의 경기 말은 듣지도 들고 있지도 않는다: 든 자리를 채워 방 사람의 말을 밀어내지 못한다
                    if (!IsPeer(from)) Stats.Stray++;
                    else OnMatchData(from, kind, length, delivery, ref r);
                    break;
                case Wire.RoomLayer:
                    if (Room == null) Stats.RoomDropped++;
                    else Room.OnRoomMessage(from, kind, ref r);
                    break;
                default:
                    Stats.Broken++;
                    break;
            }
        }

        private void OnMatchData(int from, int kind, int length, NetDelivery delivery, ref NetReader r)
        {
            int turn = r.Byte();
            if (r.IsBroken)
            {
                Stats.Broken++;
                return;
            }

            if (_match != null && _match.Turn == turn)
            {
                _match.OnMatchMessage(from, kind, ref r);
                return;
            }

            if (delivery == NetDelivery.Unreliable)
            {
                // 겹쳐 보내는 것이라 들고 있을 까닭이 없다
                Stats.OffTurnDropped++;
                return;
            }

            if (turn == _closedTurn)
            {
                Stats.StaleDropped++;
                return;
            }

            if (_heldCount == _heldBytes.Length)
            {
                // 가장 오래된 것을 버린다 (버퍼는 맨 뒤로 돌아가 다시 쓰인다)
                for (int i = 1; i < _heldCount; i++)
                {
                    MoveHeld(i, i - 1);
                }

                _heldCount--;
                Stats.HeldEvicted++;
            }

            Buffer.BlockCopy(_recv, 0, _heldBytes[_heldCount], 0, length);
            _heldLength[_heldCount] = length;
            _heldFrom[_heldCount] = from;
            _heldAt[_heldCount] = Now;
            _heldCount++;
            Stats.Held++;
        }

        // 들고 있던 것 가운데 붙은 세션의 턴의 것을 온 차례대로 넘기고, 기한이 지난 것을 버린다
        private void DeliverHeld()
        {
            if (_heldCount == 0) return;
            int count = _heldCount;
            int kept = 0;
            for (int i = 0; i < count; i++)
            {
                // 넘기는 도중에 세션이 끝나 떨어질 수 있다: 갱신마다 다시 본다
                IMatchListener match = _match;
                int turn = HeldTurn(i);
                if (turn == _closedTurn)
                {
                    Stats.StaleDropped++;
                    continue;
                }

                if (match != null && turn == match.Turn)
                {
                    var r = new NetReader(_heldBytes[i], _heldLength[i]);
                    int kind = r.Byte() & Wire.KindMask;
                    r.Byte();
                    Stats.HeldDelivered++;
                    match.OnMatchMessage(_heldFrom[i], kind, ref r);
                    continue;
                }

                if (Now - _heldAt[i] > _tuning.HoldSeconds)
                {
                    Stats.HeldExpired++;
                    continue;
                }

                MoveHeld(i, kept++);
            }

            _heldCount = kept;
        }

        private void DropHeldFrom(int peer)
        {
            int kept = 0;
            for (int i = 0; i < _heldCount; i++)
            {
                if (_heldFrom[i] == peer)
                {
                    Stats.StaleDropped++;
                    continue;
                }

                MoveHeld(i, kept++);
            }

            _heldCount = kept;
        }

        // 든 메시지의 둘째 바이트가 턴 번호다 (신뢰 길이라 시각 머리가 없다)
        private int HeldTurn(int index)
        {
            return _heldBytes[index][1];
        }

        private void MoveHeld(int from, int to)
        {
            if (from == to) return;
            byte[] swap = _heldBytes[to];
            _heldBytes[to] = _heldBytes[from];
            _heldBytes[from] = swap;
            _heldLength[to] = _heldLength[from];
            _heldFrom[to] = _heldFrom[from];
            _heldAt[to] = _heldAt[from];
        }
    }
}
