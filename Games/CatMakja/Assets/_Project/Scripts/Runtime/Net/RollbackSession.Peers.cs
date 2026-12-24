using System;
using CatGames.CatMakja.Sim;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>롤백 세션의 시계 맞추기, 턴 장벽, 살아 있음, 넘겨받기, 턴의 끝과 마지막 그물 (M2 §3.1, §3.8).</summary>
    public sealed partial class RollbackSession
    {
        // 방장은 손님마다, 손님은 방장의 칸만 쓴다
        private readonly bool[] _present = new bool[MaxPeers];
        private readonly bool[] _gone = new bool[MaxPeers];
        private readonly bool[] _ready = new bool[MaxPeers];

        // 그 기기에게서 이 턴의 말을 마지막으로 들은 때 (턴을 연 때부터 센다). 링크의 살아 있음과 다르다: 링크는 살아 있어도 이 턴에 없을 수 있다.
        private readonly double[] _lastHeard = new double[MaxPeers];

        // 그 기기가 그 자리의 입력을 어디까지 이어 받았는가 (그 기기가 알려 온 값을 내 기록의 끝 안으로 자른 것). 거기서부터 보낸다.
        private readonly int[] _peerKnown = new int[MaxPeers * TurnSetup.MaxSeats];
        private readonly int[] _peerFrame = new int[MaxPeers];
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
            double target = _link.Clock(_host).ToLocal(_hostEpochMicros * Micro);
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

                // 마지막 그물 (이 기기가 깨어 있던 시간으로 잰다): 방장이 이 턴을 열지 않는다, 또는 차렸다고 답했는데 시작도 접음도 오지 않는다
                // (방장은 장벽의 기한 안에 어느 쪽이든 정한다). 링크는 살아 있으니 방장에게 빠진다고 알리고 끝낸다.
                _idle += _idleStep;
                if (_idle > (_sentReady ? _tuning.BarrierSeconds + _stallFold : _tuning.OpenWaitSeconds))
                {
                    _link.SendMatch(_host, Message(MessageKind.Leave));
                    End(SessionOutcome.HostLost);
                    return;
                }

                if (_sentReady || (!_hasSetup && !_isSetupBroken)) return;

                if (_link.Clock(_host).Samples < _tuning.MinClockSamples) return;
                _sentReady = true;
                _idle = 0.0;
                NetWriter ready = Message(MessageKind.Ready);
                ready.Bool(!_isSetupBroken);
                ready.UInt(_hash0);
                _link.SendMatch(_host, ready);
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
                NetWriter start = Message(MessageKind.StartAt);
                start.Long(micros);
                _link.SendMatch(p, start);
            }

            _idle = 0.0;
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
                    // 전송이 끊겼다고 아는 기기 (이 세션이 붙기 전에 나갔다) 는 유예를 기다리지 않는다
                    if (IsLive(p) && (!_link.IsConnected(p) || _now - Heard(p) > _tuning.GraceSeconds)) DropGuest(p);
                }
            }
            else if (!_isSolo && (!_link.IsConnected(_host) || _now - Heard(_host) > _tuning.GraceSeconds))
            {
                LoseHost();
            }
        }

        // 걷는 동안은 이 턴의 말을 들은 때만 친다 (링크는 살아 있어도 이 턴에서 사라진 기기를 기다리지 않는다).
        // 상대가 이 턴의 말을 할 차례가 아닌 동안은 링크가 살아 있으면 된다: 장벽 (방장이 턴을 늦게 열거나 손님이 늦게 들어온다) 과,
        // 끝난 손님이 방장의 확정을 기다리는 동안 (방장은 턴을 마쳤고 결과는 링크의 신뢰 줄에 있다).
        private double Heard(int peer)
        {
            double heard = _lastHeard[peer];
            bool isWaitingOnLink = Phase == SessionPhase.Barrier || (!_isHost && _c != null && _c.IsDone);
            if (!isWaitingOnLink) return heard;
            double link = _link.LastHeard(peer);
            return link > heard ? link : heard;
        }

        /// <summary>
        /// 방장: 그 손님을 이 턴에서 뺀다. 빠진 손님에게는 차림이 없어도 읽을 수 있는 말을 보낸다 (살아 있으면 자기가 빠진 것을 안다).
        /// 앉아 있었으면 그 자리는 방장이 이어 받은 끝 (F) 부터 AI 다. 방장만 정하고 번복하지 않는다.
        /// </summary>
        private void DropGuest(int peer)
        {
            if (!IsLive(peer)) return;
            _gone[peer] = true;
            _hasProgress = true;
            NetWriter notice = Message(MessageKind.Abort);
            notice.Byte((int)SessionOutcome.Replaced);
            _link.SendMatch(peer, notice);
            int seat = _setup.SeatOf(peer);
            if (seat >= 0) HandOver(seat);
        }

        // 그 자리를 방장이 가진 끝 (F) 부터 AI 가 맡는다. F 는 입력 기록의 일부로 남은 손님 모두에게 간다 (꼬리 입력과 함께).
        private void HandOver(int seat)
        {
            int from = _log.Known(seat);
            if (!_log.SetAiFrom(seat, from)) return;
            MarkWrong(from);
            for (int p = 0; p < MaxPeers; p++)
            {
                if (!IsLive(p)) continue;
                int start = _peerKnown[(p * TurnSetup.MaxSeats) + seat];
                NetWriter w = Message(MessageKind.SeatToAi);
                w.Byte(seat);
                w.Int(from);
                int count = start >= from ? 0 : from - start;
                int room = (_link.MaxReliable - w.Length - TailHeadBytes) / PackedInput.Bytes;
                if (count > room) count = room;
                if (count > byte.MaxValue) count = byte.MaxValue;
                w.Int(start);
                w.Byte(count);
                _log.CopyRun(seat, start, count, ref w);
                _link.SendMatch(p, w);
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

            _link.SendMatch(_host, Message(MessageKind.Leave));
        }

        // 턴의 끝. 갱신마다 다시 본다: 끝 프레임과 해시를 서로 견주고, 판정은 방장의 기록 하나다.
        private void CheckEnd()
        {
            if (_isSolo)
            {
                if (!_c.IsDone) return;
                Result = _c.Record;
                Finish(SessionOutcome.FinishedAlone);
                return;
            }

            // 시작 순간 전 (카메라 훑기) 은 프레임이 흐르지 않는 것이 맞다
            bool hasMoved = _c.Frame != _progressFrame || _hasProgress || _now < _epoch;
            _progressFrame = _c.Frame;
            _hasProgress = false;
            if (_c.IsDone && !_sentEnd)
            {
                // 내 확정 세계가 끝났다. 곧바로 알린다: 방장은 끝 알림을 (확정 결과가 아니다), 손님은 제 끝과 기록을.
                _sentEnd = true;
                _endHash = _c.Hash();
                hasMoved = true;
                if (_isHost)
                {
                    for (int p = 0; p < MaxPeers; p++)
                    {
                        if (IsLive(p)) SendEnd(MessageKind.HostEnd, p);
                    }
                }
                else
                {
                    SendEnd(MessageKind.TurnEnd, _host);
                }
            }

            // 진전 없이 흐른 시간. 이 기기가 멎어 있던 시간은 세지 않는다 (갱신 하나가 보태는 양에 상한이 있다).
            _idle = hasMoved ? 0.0 : _idle + _idleStep;
            if (_c.IsDone) _endWait += _idleStep;
            if (_isHost) CheckEndAsHost();
            else CheckEndAsGuest();
        }

        private void CheckEndAsGuest()
        {
            bool isDone = _c.IsDone;
            if (_hasHostEnd)
            {
                if (isDone)
                {
                    if (_hostEndFrame != _c.Frame || _hostEndHash != _endHash)
                    {
                        Dispute(_hostEndFrame < _c.Frame ? _hostEndFrame : _c.Frame, _endHash, _hostEndHash, DesyncCause.End);
                        return;
                    }
                }
                else if (_c.Frame >= _hostEndFrame)
                {
                    // 방장은 끝났는데 나는 그 프레임에 닿고도 끝나지 않았다
                    TryHashAt(_hostEndFrame, out uint mine);
                    Dispute(_hostEndFrame, mine, _hostEndHash, DesyncCause.End);
                    return;
                }
            }

            if (isDone && _hasResult)
            {
                Result = _resultRecord;
                Finish(SessionOutcome.Finished);
                return;
            }

            // 마지막 그물. 방장이 같은 것을 먼저 보고 접을 틈을 준다 (그러면 모두가 방장의 말로 접는다).
            double grace = _tuning.GraceSeconds;
            bool isLate = isDone ? _endWait > _endCap + (2.0 * _stallFold) : _idle > _stallFold + grace;
            if (isLate) Dispute(_c.Frame, isDone ? _endHash : 0u, 0u, DesyncCause.Stalled);
        }

        private void CheckEndAsHost()
        {
            bool isDone = _c.IsDone;
            bool hasEveryoneEnded = true;
            int waitingOn = -1;
            for (int p = 0; p < MaxPeers; p++)
            {
                if (!IsLive(p)) continue;
                if (isDone && TryReportPast(p, _c.Frame, out uint past))
                {
                    // 내 끝을 지난 프레임의 해시를 보고했다: 그 손님의 확정 세계는 끝나지 않고 지나갔다
                    Fold(_c.Frame, p, _endHash, past, DesyncCause.End);
                    return;
                }

                if (!_peerEnded[p])
                {
                    hasEveryoneEnded = false;
                    if (waitingOn < 0) waitingOn = p;
                    continue;
                }

                if (isDone)
                {
                    if (_peerEndFrame[p] == _c.Frame && _peerEndHash[p] == _endHash) continue;
                    Fold(_peerEndFrame[p] < _c.Frame ? _peerEndFrame[p] : _c.Frame, p, _endHash, _peerEndHash[p], DesyncCause.End);
                    return;
                }

                if (_c.Frame >= _peerEndFrame[p])
                {
                    // 손님은 끝났는데 나는 그 프레임에 닿고도 끝나지 않았다
                    TryHashAt(_peerEndFrame[p], out uint mine);
                    Fold(_peerEndFrame[p], p, mine, _peerEndHash[p], DesyncCause.End);
                    return;
                }
            }

            if (isDone && hasEveryoneEnded)
            {
                // 남은 손님 모두의 끝이 내 것과 같다. 이제야 판정을 알린다: 한 손님이라도 어긋났으면 아무도 이 턴을 끝난 것으로 보지 않는다.
                for (int p = 0; p < MaxPeers; p++)
                {
                    if (IsLive(p)) SendEnd(MessageKind.TurnResult, p);
                }

                Result = _c.Record;
                Finish(SessionOutcome.Finished);
                return;
            }

            // 마지막 그물: 링크는 살아 있는데 (조용한 손님은 유예가 먼저 내보냈다) 진전이 없다. 어긋남과 같이 적고 접는다.
            if (_idle <= _stallFold && (!isDone || _endWait <= _endCap)) return;
            if (!isDone) waitingOn = WaitedPeer();
            Fold(_c.Frame, waitingOn < 0 ? _link.LocalId : waitingOn, isDone ? _endHash : 0u, 0u, DesyncCause.Stalled);
        }

        // 확정 세계가 입력을 기다리는 자리의 주인 (살아 있는 손님이면)
        private int WaitedPeer()
        {
            int waiting = _log.WaitingMask(_c.Frame);
            for (int s = 0; s < _log.SeatCount; s++)
            {
                if ((waiting & (1 << s)) == 0) continue;
                int owner = _setup.Owner(s);
                if (owner >= 0 && owner < MaxPeers && IsLive(owner)) return owner;
            }

            return -1;
        }

        private void SendEnd(MessageKind kind, int to)
        {
            NetWriter w = Message(kind);
            w.Int(_c.Frame);
            w.UInt(_endHash);
            if (kind != MessageKind.HostEnd) WriteRecord(ref w, _c.Record);
            _link.SendMatch(to, w);
        }

        private void Finish(SessionOutcome outcome)
        {
            // 끝까지 확정되지 않은 예측의 사건은 일어나지 않은 일이다
            _ledger.Flush();
            End(outcome);
        }

        // 방장: 확정 세계가 어긋났다 (또는 기한이 지났다). 적고, 모두에게 알리고, 접는다 (상태를 보내 고치지 않는다).
        private void Fold(int frame, int peer, uint mine, uint theirs, DesyncCause cause)
        {
            Desync = new DesyncInfo(frame, peer, mine, theirs, cause);
            for (int p = 0; p < MaxPeers; p++)
            {
                if (!IsLive(p)) continue;
                NetWriter w = Message(MessageKind.Desync);
                w.Int(frame);
                w.UInt(mine);
                w.UInt(theirs);
                w.Byte(peer);
                w.Byte((int)cause);
                _link.SendMatch(p, w);
            }

            End(SessionOutcome.Desync);
        }

        // 손님: 내 확정 세계가 방장의 끝과 맞지 않는다 (또는 기한이 지났다). 방장에게 알리고 접는다: 방장이 남은 기기를 같은 방식으로 접는다.
        private void Dispute(int frame, uint mine, uint theirs, DesyncCause cause)
        {
            NetWriter w = Message(MessageKind.Mismatch);
            w.Int(frame);
            w.UInt(mine);
            w.Byte((int)cause);
            _link.SendMatch(_host, w);
            Desync = new DesyncInfo(frame, _host, mine, theirs, cause);
            End(SessionOutcome.Desync);
        }

        // 방장: 손님이 보고한 확정 해시를 내 것과 견준다
        private void OnHashReport(int peer, int frame, uint hash)
        {
            if (frame <= _checkedUpTo[peer]) return;
            if (frame > _c.Frame)
            {
                // 내 확정 세계가 아직 가지 못한 프레임이다. 닿으면 견준다 (끝난 뒤라면 CheckEnd 가 "끝을 지났다" 로 본다).
                int slot = (peer * ReportCount) + ((frame / _hashEvery) % ReportCount);
                _heldFrames[slot] = frame;
                _heldHashes[slot] = hash;
                return;
            }

            CompareHash(peer, frame, hash);
        }

        // 그 손님이 frame 을 지난 프레임의 해시를 보고한 적이 있는가
        private bool TryReportPast(int peer, int frame, out uint hash)
        {
            hash = 0u;
            for (int i = 0; i < ReportCount; i++)
            {
                int slot = (peer * ReportCount) + i;
                if (_heldFrames[slot] <= frame) continue;
                hash = _heldHashes[slot];
                return true;
            }

            return false;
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
            if (mine != hash) Fold(frame, peer, mine, hash, DesyncCause.Hash);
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
