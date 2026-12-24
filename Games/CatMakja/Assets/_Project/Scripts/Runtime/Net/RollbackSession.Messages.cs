using System;
using CatGames.CatMakja.Sim;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>롤백 세션이 주고받는 메시지 (M2 §3.6 경기 규약). 남이 보낸 바이트는 믿지 않는다: 모자라거나 범위를 벗어나면 버린다.</summary>
    public sealed partial class RollbackSession
    {
        // 입력 묶음에서 입력을 뺀 자리: 종류와 턴, 시각 머리, 시작 순간, 프레임, 해시 보고, 자리마다의 머리
        private const int SeatHeadBytes = 9;
        private const int TailHeadBytes = 5;
        private const int ReportBytes = 8;
        private const int BundleFixedBytes = 2 + PeerClock.HeaderBytes + 8 + 4 + 1 + (ReportCount * ReportBytes) + (TurnSetup.MaxSeats * SeatHeadBytes);
        private const int ReliableFixedBytes = 64;

        private NetWriter Message(MessageKind kind)
        {
            var w = new NetWriter(_send);
            w.Byte((int)kind);
            w.Byte(_turn);
            return w;
        }

        private void Receive()
        {
            while (Phase != SessionPhase.Ended && _channel.Poll(_recv, out NetEvent e))
            {
                if (e.Kind == NetEventKind.PeerLeft) OnPeerLeft(e.Peer);
                else if (e.Kind == NetEventKind.Data) OnData(e.Peer, e.Length);
            }
        }

        // 전송이 끊김을 알렸다. 유예를 기다리지 않는다.
        private void OnPeerLeft(int peer)
        {
            if (_isHost)
            {
                if (peer >= 0 && peer < MaxPeers) DropGuest(peer);
            }
            else if (peer == _host)
            {
                LoseHost();
            }
        }

        private void OnData(int from, int length)
        {
            // 별 모양: 손님은 방장의 말만, 방장은 이 턴에 남아 있는 손님의 말만 듣는다. 혼자 끝내는 손님은 아무 말도 듣지 않는다.
            if (_isSolo || from < 0 || from >= MaxPeers || (_isHost ? !IsLive(from) : from != _host)) return;
            var r = new NetReader(_recv, length);
            var kind = (MessageKind)r.Byte();
            int turn = r.Byte();
            if (r.IsBroken)
            {
                Stats.Broken++;
                return;
            }

            _lastHeard[from] = _now;
            if (kind == MessageKind.Probe || kind == MessageKind.Input)
            {
                // 시계는 링크의 것이라 턴과 상관없이 잰다
                _clocks.For(from).ReadHeader(ref r, _now);
                if (r.IsBroken)
                {
                    Stats.Broken++;
                    return;
                }
            }

            if (turn != _turn)
            {
                Stats.WrongTurn++;
                return;
            }

            switch (kind)
            {
                case MessageKind.Probe:
                    break;
                case MessageKind.Input:
                    OnInput(from, ref r);
                    break;
                case MessageKind.TurnStart:
                    OnTurnStart(ref r);
                    break;
                case MessageKind.Ready:
                    OnReady(from, ref r);
                    break;
                case MessageKind.StartAt:
                    OnStartAt(ref r);
                    break;
                case MessageKind.Abort:
                    OnAbort(ref r);
                    break;
                case MessageKind.SeatToAi:
                    OnSeatToAi(ref r);
                    break;
                case MessageKind.Leave:
                    if (_isHost) DropGuest(from);
                    else LoseHost();
                    break;
                case MessageKind.TurnEnd:
                    OnTurnEnd(from, ref r);
                    break;
                case MessageKind.TurnResult:
                    OnTurnResult(ref r);
                    break;
                case MessageKind.Desync:
                    OnDesync(ref r);
                    break;
                default:
                    Stats.Broken++;
                    break;
            }
        }

        private void OnTurnStart(ref NetReader r)
        {
            if (_isHost || _hasSetup || _isSetupBroken || Phase != SessionPhase.Barrier) return;

            // 읽을 수 없는 차림이거나 이 기기의 데이터로 차릴 수 없으면 그렇다고 답한다: 방장이 턴을 접는다
            if (!_setup.Read(ref r) || _setup.Turn != _turn || !Begin()) _isSetupBroken = true;
        }

        private void OnReady(int from, ref NetReader r)
        {
            bool isOk = r.Bool();
            uint hash = r.UInt();
            if (!_isHost || r.IsBroken || Phase != SessionPhase.Barrier) return;
            if (isOk && hash == _hash0)
            {
                _ready[from] = true;
                return;
            }

            // 프레임 0 부터 다르다 (데이터나 빌드가 다르다). 걷기 전에 접는다.
            for (int p = 0; p < MaxPeers; p++)
            {
                if (!IsLive(p)) continue;
                var w = Message(MessageKind.Abort);
                w.Byte((int)SessionOutcome.SetupMismatch);
                _outbox.Add(p, w.AsSpan());
            }

            Desync = new DesyncInfo(0, from, _hash0, hash);
            End(SessionOutcome.SetupMismatch);
        }

        private void OnStartAt(ref NetReader r)
        {
            long micros = r.Long();
            if (_isHost || r.IsBroken || Phase != SessionPhase.Barrier || !_hasSetup || !_sentReady) return;
            if (micros > _hostEpochMicros) _hostEpochMicros = micros;
            _epoch = _clocks.For(_host).ToLocal(_hostEpochMicros * Micro);
            Phase = SessionPhase.Running;
        }

        private void OnAbort(ref NetReader r)
        {
            int reason = r.Byte();
            if (_isHost || r.IsBroken) return;
            End(reason == (int)SessionOutcome.Replaced ? SessionOutcome.Replaced : SessionOutcome.SetupMismatch);
        }

        private void OnSeatToAi(ref NetReader r)
        {
            int seat = r.Byte();
            int from = r.Int();
            int start = r.Int();
            int count = r.Byte();
            ReadOnlySpan<byte> bytes = r.Bytes(count * PackedInput.Bytes);
            if (_isHost || r.IsBroken || !_hasSetup || seat >= _log.SeatCount || !_log.IsInputSeat(seat) || from < 0)
            {
                Stats.Broken++;
                return;
            }

            if (seat == _mySeat)
            {
                // 방장이 나를 끊긴 것으로 봤다. 번복은 없다: 이 턴은 AI 가 마저 뛴다.
                End(SessionOutcome.Replaced);
                return;
            }

            AcceptRun(seat, start, count, bytes);
            if (_log.SetAiFrom(seat, from)) MarkWrong(from);
        }

        private void OnTurnEnd(int from, ref NetReader r)
        {
            int frame = r.Int();
            uint hash = r.UInt();
            if (!_isHost || r.IsBroken || Phase != SessionPhase.Running) return;
            _peerEnded[from] = true;
            _peerEndFrame[from] = frame;
            _peerEndHash[from] = hash;

            // 손님은 끝났는데 나는 그 프레임을 지나고도 끝나지 않았다
            if (!_c.IsDone && _c.Frame > frame) Fold(frame, from, 0u, hash);
        }

        private void OnTurnResult(ref NetReader r)
        {
            int frame = r.Int();
            uint hash = r.UInt();
            TurnRecord record = ReadRecord(ref r);
            if (_isHost || r.IsBroken || !_hasSetup) return;
            _hasResult = true;
            _resultFrame = frame;
            _resultHash = hash;
            _resultRecord = record;
        }

        private void OnDesync(ref NetReader r)
        {
            int frame = r.Int();
            uint hostHash = r.UInt();
            uint guestHash = r.UInt();
            int peer = r.Byte();
            if (_isHost || r.IsBroken) return;
            uint mine = 0u;
            if (_hasSetup) TryHashAt(frame, out mine);
            Desync = new DesyncInfo(frame, peer == _channel.LocalId ? _host : peer, peer == _channel.LocalId ? guestHash : mine, hostHash);
            End(SessionOutcome.Desync);
        }

        private void OnInput(int from, ref NetReader r)
        {
            long epoch = r.Long();
            int frame = r.Int();
            int reports = r.Byte();
            if (r.IsBroken || reports > ReportCount || !_hasSetup)
            {
                if (_hasSetup) Stats.Broken++;
                return;
            }

            for (int i = 0; i < reports; i++)
            {
                int at = r.Int();
                uint hash = r.UInt();
                if (r.IsBroken) break;
                if (_isHost && Phase == SessionPhase.Running) OnHashReport(from, at, hash);
                if (Phase == SessionPhase.Ended) return;
            }

            if (!_isHost)
            {
                // 방장의 시작 순간은 뒤로만 밀린다 (버린 시간). 그래서 순서가 바뀐 묶음에도 큰 값이 맞다.
                if (epoch > _hostEpochMicros) _hostEpochMicros = epoch;
                if (frame > _hostFrame) _hostFrame = frame;
            }

            for (int s = 0; s < _log.SeatCount; s++)
            {
                if (!_log.IsInputSeat(s)) continue;
                int known = r.Int();
                int start = r.Int();
                int count = r.Byte();
                ReadOnlySpan<byte> bytes = r.Bytes(count * PackedInput.Bytes);
                if (r.IsBroken)
                {
                    Stats.Broken++;
                    return;
                }

                int slot = (from * TurnSetup.MaxSeats) + s;
                if (known > _peerKnown[slot]) _peerKnown[slot] = known;

                // 손님은 제 자리의 입력만 낸다. 방장은 남의 자리의 입력을 넘겨준다.
                bool isTheirs = _isHost ? _setup.Owner(s) == from : s != _mySeat;
                if (count > 0 && isTheirs) AcceptRun(s, start, count, bytes);
            }
        }

        private void SendProbe(int to)
        {
            var w = Message(MessageKind.Probe);
            _clocks.For(to).WriteHeader(ref w, _now);
            Count(_channel.Send(to, NetDelivery.Unreliable, w.AsSpan()), w.Length);
        }

        // 걷든 멈추든 갱신마다 보낸다: 멈춘 쪽이 입력을 보내지 않으면 서로 기다리다 함께 선다
        private void SendBundles()
        {
            if (!_isHost)
            {
                SendBundle(_host);
                return;
            }

            for (int p = 0; p < MaxPeers; p++)
            {
                if (IsLive(p)) SendBundle(p);
            }
        }

        private void SendBundle(int to)
        {
            var w = Message(MessageKind.Input);
            _clocks.For(to).WriteHeader(ref w, _now);
            w.Long(_isHost ? (long)Math.Round(_epoch * ToMicro) : 0L);
            w.Int(_frame);
            int countAt = w.Length;
            w.Byte(0);
            if (!_isHost)
            {
                // 최근의 확정 해시 몇 개를 묶음마다 겹쳐 싣는다 (묶음이 사라져도 다음 것이 싣는다). 오래된 것부터.
                int reports = 0;
                for (int i = ReportCount - 1; i >= 0; i--)
                {
                    int at = _lastHashFrame - (i * _hashEvery);
                    if (at <= 0 || !TryHashAt(at, out uint hash)) continue;
                    w.Int(at);
                    w.UInt(hash);
                    reports++;
                }

                w.SetByte(countAt, reports);
            }

            int theirSeat = _isHost ? _setup.SeatOf(to) : -1;
            for (int s = 0; s < _log.SeatCount; s++)
            {
                if (!_log.IsInputSeat(s)) continue;
                int known = _log.Known(s);
                int start = _peerKnown[(to * TurnSetup.MaxSeats) + s];
                int count = 0;
                bool isMineToSend = _isHost ? s != theirSeat : s == _mySeat;
                if (isMineToSend && known > start) count = known - start > _maxRun ? _maxRun : known - start;
                w.Int(known);
                w.Int(start);
                w.Byte(count);
                _log.CopyRun(s, start, count, ref w);
                if (s == _mySeat && known - start > Stats.LongestUnacked) Stats.LongestUnacked = known - start;
            }

            Count(_channel.Send(to, NetDelivery.Unreliable, w.AsSpan()), w.Length);
        }

        private void Count(NetSendResult result, int bytes)
        {
            if (result != NetSendResult.Sent) return;
            Stats.PacketsSent++;
            Stats.BytesSent += bytes;
        }
    }
}
