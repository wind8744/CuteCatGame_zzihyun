using System;
using CatGames.CatMakja.Sim;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 롤백 세션이 주고받는 메시지 (M2 §3.6 경기 규약). 링크가 이 턴의 것만 넘겨준다. 남이 보낸 바이트는 믿지 않는다:
    /// 모자라거나 범위를 벗어나면 세고 버리고, 남이 보낸 수를 그대로 색인으로 쓰지 않는다 (내 기록의 범위 안으로 자른다).
    /// </summary>
    public sealed partial class RollbackSession
    {
        // 입력 묶음에서 입력을 뺀 자리: 종류와 턴, 시각 머리, 시작 순간, 프레임, 해시 보고, 자리마다의 머리
        private const int SeatHeadBytes = 9;
        private const int TailHeadBytes = 5;
        private const int ReportBytes = 8;
        private const int BundleFixedBytes = 2 + PeerClock.HeaderBytes + 8 + 4 + 1 + (ReportCount * ReportBytes) + (TurnSetup.MaxSeats * SeatHeadBytes);
        private const int ReliableFixedBytes = 64;

        int IMatchListener.Turn => _turn;

        void IMatchListener.OnPeerLeft(int peer)
        {
            // 전송이 끊김을 알렸다. 유예를 기다리지 않는다.
            if (Phase == SessionPhase.Idle || Phase == SessionPhase.Ended) return;
            if (_isHost)
            {
                if (peer >= 0 && peer < MaxPeers) DropGuest(peer);
            }
            else if (peer == _host)
            {
                LoseHost();
            }
        }

        void IMatchListener.OnMatchMessage(int from, int kind, ref NetReader r)
        {
            if (Phase == SessionPhase.Idle || Phase == SessionPhase.Ended) return;

            // 별 모양: 손님은 방장의 말만, 방장은 이 턴에 남아 있는 손님의 말만 듣는다. 혼자 끝내는 손님은 아무 말도 듣지 않는다.
            if (_isSolo || from < 0 || from >= MaxPeers || (_isHost ? !IsLive(from) : from != _host)) return;

            // 이 턴의 말을 들었다 (다른 턴의 말은 여기 오지 않는다: 링크의 살아 있음과 턴의 살아 있음은 다르다)
            _lastHeard[from] = _link.Now;
            switch ((MessageKind)kind)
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
                case MessageKind.HostEnd:
                    OnHostEnd(ref r);
                    break;
                case MessageKind.Mismatch:
                    OnMismatch(from, ref r);
                    break;
                default:
                    Stats.Broken++;
                    break;
            }
        }

        private NetWriter Message(MessageKind kind)
        {
            return _link.BeginMatch((int)kind, _turn);
        }

        private void OnTurnStart(ref NetReader r)
        {
            if (_isHost || _hasSetup || _isSetupBroken || Phase != SessionPhase.Barrier) return;

            // 읽을 수 없는 차림이거나 이 기기의 데이터로 차릴 수 없으면 그렇다고 답한다: 방장이 턴을 접는다
            if (!_setup.Read(ref r) || _setup.Turn != _turn)
            {
                _isSetupBroken = true;
                return;
            }

            _hashEvery = _setup.HashEvery;
            if (!Begin()) _isSetupBroken = true;
        }

        private void OnReady(int from, ref NetReader r)
        {
            bool isOk = r.Bool();
            uint hash = r.UInt();
            if (!_isHost || r.IsBroken || Phase != SessionPhase.Barrier)
            {
                if (r.IsBroken) Stats.Broken++;
                return;
            }

            if (isOk && hash == _hash0)
            {
                _ready[from] = true;
                return;
            }

            // 프레임 0 부터 다르다 (데이터나 빌드가 다르다). 걷기 전에 접는다.
            for (int p = 0; p < MaxPeers; p++)
            {
                if (!IsLive(p)) continue;
                NetWriter w = Message(MessageKind.Abort);
                w.Byte((int)SessionOutcome.SetupMismatch);
                _link.SendMatch(p, w);
            }

            Desync = new DesyncInfo(0, from, _hash0, hash, DesyncCause.Hash);
            End(SessionOutcome.SetupMismatch);
        }

        private void OnStartAt(ref NetReader r)
        {
            long micros = r.Long();
            if (_isHost || r.IsBroken || Phase != SessionPhase.Barrier || !_hasSetup || !_sentReady)
            {
                if (r.IsBroken) Stats.Broken++;
                return;
            }

            if (micros > _hostEpochMicros) _hostEpochMicros = micros;
            _epoch = _link.Clock(_host).ToLocal(_hostEpochMicros * Micro);
            _idle = 0.0;
            Phase = SessionPhase.Running;
        }

        private void OnAbort(ref NetReader r)
        {
            int reason = r.Byte();
            if (_isHost || r.IsBroken)
            {
                Stats.Broken++;
                return;
            }

            if (reason == (int)SessionOutcome.Replaced)
            {
                // 방장이 나를 이 턴에서 뺐다 (제때 차리지 못했거나 끊긴 것으로 봤다). 차림을 받지 못했어도, 걷는 중이어도 안다.
                End(SessionOutcome.Replaced);
                return;
            }

            // 차림이 달라 시작하지 않는다는 말은 걷기 전에만 뜻이 있다
            if (reason == (int)SessionOutcome.SetupMismatch && Phase == SessionPhase.Barrier) End(SessionOutcome.SetupMismatch);
            else Stats.Broken++;
        }

        private void OnSeatToAi(ref NetReader r)
        {
            int seat = r.Byte();
            int from = r.Int();
            int start = r.Int();
            int count = r.Byte();
            ReadOnlySpan<byte> bytes = r.Bytes(count * PackedInput.Bytes);

            // F 는 방장이 가진 그 자리의 끝이고 꼬리는 거기서 끝난다. 그보다 뒤까지 실은 꼬리는 규약 밖이다.
            if (_isHost || r.IsBroken || !_hasSetup || seat >= _log.SeatCount || !_log.IsInputSeat(seat) || from < 0 || start < 0 || start > from || count > from - start)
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

            if (_log.AiFrom(seat) != InputLog.NoTakeOver) return;
            AcceptRun(seat, start, count, bytes);

            // 그 자리의 입력은 방장을 거쳐서만 온다: 내가 이미 받은 것보다 앞선 F 는 있을 수 없다
            if (from < _log.Known(seat))
            {
                Stats.Broken++;
                return;
            }

            if (_log.SetAiFrom(seat, from)) MarkWrong(from);
        }

        private void OnTurnEnd(int from, ref NetReader r)
        {
            int frame = r.Int();
            uint hash = r.UInt();
            if (!_isHost || r.IsBroken || Phase != SessionPhase.Running)
            {
                if (r.IsBroken) Stats.Broken++;
                return;
            }

            // 견주는 것은 갱신마다 한다 (CheckEnd): 받은 순간에 내 확정 세계가 거기 닿지 않았을 수 있다
            _peerEnded[from] = true;
            _peerEndFrame[from] = frame;
            _peerEndHash[from] = hash;
            _hasProgress = true;
        }

        // 방장의 끝 알림. 확정 결과가 아니다: 내 끝과 견주기만 한다.
        private void OnHostEnd(ref NetReader r)
        {
            int frame = r.Int();
            uint hash = r.UInt();
            if (_isHost || r.IsBroken || !_hasSetup)
            {
                Stats.Broken++;
                return;
            }

            _hasHostEnd = true;
            _hostEndFrame = frame;
            _hostEndHash = hash;
        }

        private void OnTurnResult(ref NetReader r)
        {
            int frame = r.Int();
            uint hash = r.UInt();
            TurnRecord record = ReadRecord(ref r);
            if (_isHost || r.IsBroken || !_hasSetup)
            {
                Stats.Broken++;
                return;
            }

            _hasHostEnd = true;
            _hostEndFrame = frame;
            _hostEndHash = hash;
            _hasResult = true;
            _resultRecord = record;
        }

        private void OnDesync(ref NetReader r)
        {
            int frame = r.Int();
            uint hostHash = r.UInt();
            uint guestHash = r.UInt();
            int peer = r.Byte();
            int cause = r.Byte();
            if (_isHost || r.IsBroken)
            {
                Stats.Broken++;
                return;
            }

            uint mine = 0u;
            if (_hasSetup) TryHashAt(frame, out mine);
            bool isMe = peer == _link.LocalId;
            Desync = new DesyncInfo(frame, isMe ? _host : peer, isMe ? guestHash : mine, hostHash, CauseOf(cause));
            End(SessionOutcome.Desync);
        }

        // 손님이 제 확정 세계가 방장의 끝과 맞지 않는다고 (또는 기한이 지났다고) 알렸다. 그 손님은 이미 접었다: 모두 같은 방식으로 접는다.
        private void OnMismatch(int from, ref NetReader r)
        {
            int frame = r.Int();
            uint hash = r.UInt();
            int cause = r.Byte();
            if (!_isHost || r.IsBroken || Phase != SessionPhase.Running)
            {
                if (r.IsBroken) Stats.Broken++;
                return;
            }

            TryHashAt(frame, out uint mine);
            if (_c.IsDone && frame == _c.Frame) mine = _c.Hash();
            Fold(frame, from, mine, hash, CauseOf(cause));
        }

        private static DesyncCause CauseOf(int value)
        {
            return value == (int)DesyncCause.End || value == (int)DesyncCause.Stalled ? (DesyncCause)value : DesyncCause.Hash;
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

            if (_isHost)
            {
                // 끝을 기다리는 동안은 손님의 프레임이 나아가는 것이 진전이다 (느리지만 오고 있다)
                if (frame > _peerFrame[from])
                {
                    _peerFrame[from] = frame;
                    if (_c.IsDone) _hasProgress = true;
                }
            }
            else
            {
                // 방장의 시작 순간은 뒤로만 밀린다 (버린 시간). 그래서 순서가 바뀐 묶음에도 큰 값이 맞다.
                if (epoch > _hostEpochMicros) _hostEpochMicros = epoch;
                if (frame > _hostFrame) _hostFrame = frame;
            }

            // 너무 먼 앞의 입력은 이번에는 받지 않는다. 받지 않은 것은 확인에 들지 않아 보낸 쪽이 다시 보낸다.
            int limit = _frame + _delay + _lead;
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

                // 상대가 "여기까지 받았다" 고 한 값은 내가 가진 끝을 넘을 수 없다 (넘으면 제 자리의 것이거나 지어낸 값이다).
                // 이 값이 보낼 묶음의 시작이 되니 내 기록 안으로 자른다.
                if (known > _log.Known(s)) known = _log.Known(s);
                int slot = (from * TurnSetup.MaxSeats) + s;
                if (known > _peerKnown[slot])
                {
                    _peerKnown[slot] = known;
                    if (_isHost && _c.IsDone) _hasProgress = true;
                }

                // 손님은 제 자리의 입력만 낸다. 방장은 남의 자리의 입력을 넘겨준다.
                bool isTheirs = _isHost ? _setup.Owner(s) == from : s != _mySeat;
                if (count == 0 || !isTheirs || start < 0) continue;
                if (start > limit - count)
                {
                    int most = start >= limit ? 0 : limit - start;
                    Stats.InputsDeferred += count - most;
                    count = most;
                }

                if (count > 0) AcceptRun(s, start, count, bytes);
            }
        }

        private void SendProbe(int to)
        {
            NetWriter w = _link.BeginMatchUnreliable(to, (int)MessageKind.Probe, _turn);
            Count(_link.SendUnreliable(to, w), w.Length);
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
            NetWriter w = _link.BeginMatchUnreliable(to, (int)MessageKind.Input, _turn);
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

                // 받을 때 내 기록 안으로 잘라 둔 값이다 (0 ≤ start ≤ known)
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

            Count(_link.SendUnreliable(to, w), w.Length);
        }

        private void Count(NetSendResult result, int bytes)
        {
            if (result != NetSendResult.Sent) return;
            Stats.PacketsSent++;
            Stats.BytesSent += bytes;
        }
    }
}
