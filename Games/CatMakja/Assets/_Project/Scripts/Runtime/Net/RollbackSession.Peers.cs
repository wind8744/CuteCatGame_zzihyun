using System;
using CatGames.CatMakja.Sim;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>롤백 세션의 시계 맞추기, 턴 장벽, 살아 있음, 넘겨받기, 턴의 끝 (M2 §3.1, §3.8).</summary>
    public sealed partial class RollbackSession
    {
        // 방장은 손님마다, 손님은 방장의 칸만 쓴다
        private readonly bool[] _present = new bool[MaxPeers];
        private readonly bool[] _gone = new bool[MaxPeers];
        private readonly bool[] _ready = new bool[MaxPeers];
        private readonly double[] _lastHeard = new double[MaxPeers];

        // 그 기기가 그 자리의 입력을 어디까지 이어 받았는가 (그 기기가 알려 온 값). 거기서부터 보낸다.
        private readonly int[] _peerKnown = new int[MaxPeers * TurnSetup.MaxSeats];
        private readonly bool[] _peerEnded = new bool[MaxPeers];
        private readonly int[] _peerEndFrame = new int[MaxPeers];
        private readonly uint[] _peerEndHash = new uint[MaxPeers];

        // 방장의 확정 세계가 아직 가지 못한 프레임의 해시 보고. 거기 닿으면 견준다.
        private readonly int[] _heldFrames = new int[MaxPeers * ReportCount];
        private readonly uint[] _heldHashes = new uint[MaxPeers * ReportCount];
        private readonly int[] _checkedUpTo = new int[MaxPeers];
        private double _barrierStart;
        private bool _sentReady;
        private bool _isSetupBroken;

        // 프레임의 박자를 스스로 정하는가. 방장, 그리고 방장을 잃고 혼자 끝내는 손님.
        private bool OwnsClock => _isHost || _isSolo;

        private bool IsLive(int peer)
        {
            return _present[peer] && !_gone[peer];
        }

        // 손님: 방장이 알려 온 시작 순간을 내 시계로 옮겨 따라간다. 크게 어긋나면 한꺼번에, 아니면 조금씩.
        private void FollowHost(double dt)
        {
            double target = _clocks.For(_host).ToLocal(_hostEpochMicros * Micro);
            double diff = target - _epoch;
            if (Math.Abs(diff) * FramesPerSecond > _tuning.SnapFrames)
            {
                _epoch = target;
                Stats.ClockSnaps++;
                return;
            }

            double step = _tuning.SlewRate * dt;
            _epoch += diff > step ? step : (diff < -step ? -step : diff);
        }

        private void UpdateBarrier()
        {
            if (!_isHost)
            {
                SendProbe(_host);
                if (!_hasSetup && !_isSetupBroken) return;
                if (_sentReady || _clocks.For(_host).Samples < _tuning.MinClockSamples) return;
                _sentReady = true;
                var ready = Message(MessageKind.Ready);
                ready.Bool(!_isSetupBroken);
                ready.UInt(_hash0);
                _outbox.Add(_host, ready.AsSpan());
                return;
            }

            bool isEveryoneReady = true;
            for (int p = 0; p < MaxPeers; p++)
            {
                if (!IsLive(p)) continue;
                SendProbe(p);
                if (!_ready[p]) isEveryoneReady = false;
            }

            if (!isEveryoneReady && _now - _barrierStart <= _tuning.BarrierSeconds) return;
            for (int p = 0; p < MaxPeers; p++)
            {
                // 제때 차리지 못한 손님은 두고 간다. 그 자리는 처음부터 AI 다.
                if (IsLive(p) && !_ready[p]) DropGuest(p);
            }

            long micros = (long)Math.Round((_now + _tuning.StartLeadSeconds) * ToMicro);
            _epoch = micros * Micro;
            for (int p = 0; p < MaxPeers; p++)
            {
                if (!IsLive(p)) continue;
                var start = Message(MessageKind.StartAt);
                start.Long(micros);
                _outbox.Add(p, start.AsSpan());
            }

            Phase = SessionPhase.Running;
        }

        // 한 번의 갱신에 유예보다 오래 흘렀다: 이 기기가 자리를 비웠다.
        private void OnAway()
        {
            if (_isHost)
            {
                // 손님들은 이미 방장을 잃었다고 보고 혼자 끝내는 중이다
                for (int p = 0; p < MaxPeers; p++)
                {
                    if (IsLive(p)) DropGuest(p);
                }

                return;
            }

            if (_isSolo) return;

            // 방장이 내 자리를 넘겼을 수 있다. 걷지 않고 잠깐 방장의 말을 기다린다.
            _holdUntil = _now + _tuning.VerdictWaitSeconds;
            double floor = _now - _tuning.GraceSeconds + _tuning.VerdictWaitSeconds;
            if (_lastHeard[_host] < floor) _lastHeard[_host] = floor;
        }

        // 살아 있음은 자기 시계로 잰 "마지막으로 들은 때" 다
        private void CheckSilence()
        {
            if (_isHost)
            {
                for (int p = 0; p < MaxPeers; p++)
                {
                    if (IsLive(p) && _now - _lastHeard[p] > _tuning.GraceSeconds) DropGuest(p);
                }
            }
            else if (!_isSolo && _now - _lastHeard[_host] > _tuning.GraceSeconds)
            {
                LoseHost();
            }
        }

        /// <summary>
        /// 방장: 그 손님을 내보낸다. 앉아 있었으면 그 자리는 방장이 이어 받은 끝 (F) 부터 AI 다. 방장만 정하고 번복하지 않는다.
        /// F 는 입력 기록의 일부로 모두에게 간다 (나간 손님에게도: 살아 있으면 자기가 빠진 것을 안다).
        /// </summary>
        private void DropGuest(int peer)
        {
            if (!IsLive(peer)) return;
            _gone[peer] = true;
            int seat = _setup.SeatOf(peer);
            if (seat < 0)
            {
                var notice = Message(MessageKind.Abort);
                notice.Byte((int)SessionOutcome.Replaced);
                _outbox.Add(peer, notice.AsSpan());
                return;
            }

            int from = _log.Known(seat);
            if (!_log.SetAiFrom(seat, from)) return;
            MarkWrong(from);
            for (int p = 0; p < MaxPeers; p++)
            {
                if (!IsLive(p) && p != peer) continue;
                int start = _peerKnown[(p * TurnSetup.MaxSeats) + seat];
                var w = Message(MessageKind.SeatToAi);
                w.Byte(seat);
                w.Int(from);
                int count = p == peer || start >= from ? 0 : from - start;
                int room = (_channel.MaxPayload(NetDelivery.Reliable) - w.Length - TailHeadBytes) / PackedInput.Bytes;
                if (count > room) count = room;
                if (count > byte.MaxValue) count = byte.MaxValue;
                w.Int(start);
                w.Byte(count);
                _log.CopyRun(seat, start, count, ref w);
                _outbox.Add(p, w.AsSpan());
            }
        }

        private void LoseHost()
        {
            if (_isHost || _isSolo) return;
            if (Phase == SessionPhase.Barrier)
            {
                End(SessionOutcome.HostLost);
                return;
            }

            // 혼자 끝낸다: 남의 자리는 내가 이어 받은 끝부터 AI 다. 결과는 이 기기만의 것이다.
            _isSolo = true;
            _holdUntil = 0.0;
            for (int s = 0; s < _log.SeatCount; s++)
            {
                if (s == _mySeat || !_log.IsInputSeat(s) || _log.AiFrom(s) != InputLog.NoTakeOver) continue;
                int from = _log.Known(s);
                _log.SetAiFrom(s, from);
                MarkWrong(from);
            }

            _outbox.Add(_host, Message(MessageKind.Leave).AsSpan());
        }

        // 턴의 끝: 끝 프레임과 해시를 방장의 것과 견준다. 판정은 방장의 기록 하나다.
        private void CheckEnd()
        {
            if (!_c.IsDone)
            {
                // 방장은 끝났는데 나는 그 프레임을 지나고도 끝나지 않았다
                if (_hasResult && _c.Frame > _resultFrame) FoldAsGuest(_resultFrame, 0u, _resultHash);
                return;
            }

            if (_isSolo)
            {
                Result = _c.Record;
                Finish(SessionOutcome.FinishedAlone);
                return;
            }

            if (!_sentEnd)
            {
                _sentEnd = true;
                _endHash = _c.Hash();
                if (!_isHost) SendEnd(MessageKind.TurnEnd, _host);
            }

            if (!_isHost)
            {
                if (!_hasResult) return;
                if (_resultFrame != _c.Frame || _resultHash != _endHash)
                {
                    FoldAsGuest(_resultFrame < _c.Frame ? _resultFrame : _c.Frame, _endHash, _resultHash);
                    return;
                }

                Result = _resultRecord;
                Finish(SessionOutcome.Finished);
                return;
            }

            bool hasEveryoneEnded = true;
            for (int p = 0; p < MaxPeers; p++)
            {
                if (!IsLive(p)) continue;
                if (!_peerEnded[p])
                {
                    hasEveryoneEnded = false;
                    continue;
                }

                if (_peerEndFrame[p] == _c.Frame && _peerEndHash[p] == _endHash) continue;
                Fold(_peerEndFrame[p] < _c.Frame ? _peerEndFrame[p] : _c.Frame, p, _endHash, _peerEndHash[p]);
                return;
            }

            if (!hasEveryoneEnded) return;

            // 남은 손님 모두의 끝이 내 것과 같다. 이제야 판정을 알린다: 한 손님이라도 어긋났으면 아무도 이 턴을 끝난 것으로 보지 않는다.
            for (int p = 0; p < MaxPeers; p++)
            {
                if (IsLive(p)) SendEnd(MessageKind.TurnResult, p);
            }

            Result = _c.Record;
            Finish(SessionOutcome.Finished);
        }

        private void SendEnd(MessageKind kind, int to)
        {
            var w = Message(kind);
            w.Int(_c.Frame);
            w.UInt(_endHash);
            WriteRecord(ref w, _c.Record);
            _outbox.Add(to, w.AsSpan());
        }

        private void Finish(SessionOutcome outcome)
        {
            // 끝까지 확정되지 않은 예측의 사건은 일어나지 않은 일이다
            _ledger.Flush();
            End(outcome);
        }

        // 방장: 확정 해시가 어긋났다. 적고, 모두에게 알리고, 접는다 (상태를 보내 고치지 않는다).
        private void Fold(int frame, int peer, uint mine, uint theirs)
        {
            Desync = new DesyncInfo(frame, peer, mine, theirs);
            for (int p = 0; p < MaxPeers; p++)
            {
                if (!IsLive(p)) continue;
                var w = Message(MessageKind.Desync);
                w.Int(frame);
                w.UInt(mine);
                w.UInt(theirs);
                w.Byte(peer);
                _outbox.Add(p, w.AsSpan());
            }

            End(SessionOutcome.Desync);
        }

        private void FoldAsGuest(int frame, uint mine, uint theirs)
        {
            Desync = new DesyncInfo(frame, _host, mine, theirs);
            End(SessionOutcome.Desync);
        }

        // 방장: 손님이 보고한 확정 해시를 내 것과 견준다
        private void OnHashReport(int peer, int frame, uint hash)
        {
            if (frame <= _checkedUpTo[peer]) return;
            if (frame > _c.Frame)
            {
                int slot = (peer * ReportCount) + ((frame / _hashEvery) % ReportCount);
                _heldFrames[slot] = frame;
                _heldHashes[slot] = hash;
                return;
            }

            CompareHash(peer, frame, hash);
        }

        private void CheckHeldReports()
        {
            for (int p = 0; p < MaxPeers; p++)
            {
                if (!IsLive(p)) continue;
                for (int pass = 0; pass < ReportCount; pass++)
                {
                    // 오래된 것부터 본다: 어긋난 첫 프레임이 나온다
                    int best = -1;
                    int bestFrame = NoFrame;
                    for (int i = 0; i < ReportCount; i++)
                    {
                        int frame = _heldFrames[(p * ReportCount) + i];
                        if (frame <= _checkedUpTo[p] || frame > _c.Frame || frame >= bestFrame) continue;
                        best = i;
                        bestFrame = frame;
                    }

                    if (best < 0) break;
                    CompareHash(p, bestFrame, _heldHashes[(p * ReportCount) + best]);
                    if (Phase == SessionPhase.Ended) return;
                }
            }
        }

        private void CompareHash(int peer, int frame, uint hash)
        {
            if (frame > _checkedUpTo[peer]) _checkedUpTo[peer] = frame;
            if (!TryHashAt(frame, out uint mine))
            {
                // 내 고리에서 이미 밀려난 프레임이다. 뒤의 프레임이 잡는다.
                Stats.HashesSkipped++;
                return;
            }

            Stats.HashesChecked++;
            if (mine != hash) Fold(frame, peer, mine, hash);
        }

        private static void WriteRecord(ref NetWriter w, TurnRecord record)
        {
            w.Bool(record.Finished);
            w.Int(record.Ticks);
            w.Int(BitConverter.SingleToInt32Bits(record.Progress));
        }

        private static TurnRecord ReadRecord(ref NetReader r)
        {
            bool finished = r.Bool();
            int ticks = r.Int();
            float progress = BitConverter.Int32BitsToSingle(r.Int());
            return new TurnRecord(finished, ticks, progress);
        }
    }
}
