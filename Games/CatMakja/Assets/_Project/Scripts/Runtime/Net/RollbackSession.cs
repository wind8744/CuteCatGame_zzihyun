using System;
using CatGames.CatMakja.Sim;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 턴 하나의 롤백 세션 (M2 §3.1, 계약은 M2-review 부록). 확정 세계 C 는 모든 자리의 입력이 모인 프레임까지만 가고,
    /// 예측 세계 P 는 "C 를 복사해 지금 프레임까지 예측 입력으로 다시 돈 것" 이다. 창 W 가 0 이면 예측하지 않는 지연 락스텝이다.
    /// 지키는 것: C ≤ P ≤ C + W. C 는 입력 기록만의 함수다 (도착 순서, 손실, 시계와 무관). 걷든 멈추든 갱신마다 보낸다.
    /// 한 번 보낸 프레임의 입력은 바뀌지 않는다. 시각은 밖에서 받고 (단조 시계, 초), 엔진, 설정, 저장, "나" 의 관점을 읽지 않는다.
    /// 턴마다 하나를 만든다. 갱신마다 Update 를 한 번 부른다.
    /// </summary>
    public sealed partial class RollbackSession
    {
        private const int MaxPeers = 16;
        private const int MaxWindow = 32;
        private const int UsedRing = 64;
        private const int HashRing = 64;
        private const int ReportCount = 8;
        private const int NoFrame = int.MaxValue;
        private const int CarryBits = 3;
        private const double FramesPerSecond = 60.0;
        private const double Micro = 1e-6;
        private const double ToMicro = 1e6;

        private readonly INetChannel _channel;
        private readonly INetSimFactory _factory;
        private readonly RollbackTuning _tuning;
        private readonly PeerClocks _clocks;
        private readonly ISessionSink _sink;
        private readonly EventLedger _ledger;
        private readonly InputLog _log;
        private readonly ReliableOutbox _outbox;
        private readonly byte[] _recv;
        private readonly byte[] _send;
        private readonly PackedInput[] _inputs = new PackedInput[TurnSetup.MaxSeats];
        private readonly PackedInput[] _used = new PackedInput[TurnSetup.MaxSeats * UsedRing];
        private readonly int[] _ringFrames = new int[HashRing];
        private readonly uint[] _ringHashes = new uint[HashRing];
        private readonly int _window;
        private readonly int _hashEvery;
        private readonly int _maxRun;
        private readonly bool _isHost;
        private readonly int _host;

        private TurnSetup _setup;
        private INetSim _c;
        private INetSim _p;
        private int _turn;
        private int _mySeat = -1;
        private int _delay;
        private int _frame;
        private int _firstWrong = NoFrame;
        private int _lastHashFrame;
        private int _carry;
        private uint _hash0;
        private bool _hasSetup;
        private bool _isSolo;

        // 시계
        private double _now;
        private double _epoch;
        private double _holdUntil;
        private double _stallSince = -1.0;
        private long _hostEpochMicros;
        private int _hostFrame;

        // 끝
        private bool _sentEnd;
        private bool _hasResult;
        private int _resultFrame;
        private uint _resultHash;
        private uint _endHash;
        private TurnRecord _resultRecord;

        public RollbackSession(INetChannel channel, INetSimFactory factory, RollbackTuning tuning, PeerClocks clocks, ISessionSink sink)
        {
            _channel = channel ?? throw new ArgumentNullException(nameof(channel));
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _clocks = clocks ?? throw new ArgumentNullException(nameof(clocks));
            _sink = sink;
            _isHost = channel.IsHost;
            _host = channel.HostId;
            _window = tuning.Window < 0 ? 0 : (tuning.Window > MaxWindow ? MaxWindow : tuning.Window);
            _hashEvery = tuning.HashEvery < 1 ? 1 : tuning.HashEvery;
            int unreliable = channel.MaxPayload(NetDelivery.Unreliable);
            int reliable = channel.MaxPayload(NetDelivery.Reliable);
            _maxRun = (unreliable - BundleFixedBytes) / (PackedInput.Bytes * TurnSetup.MaxSeats);
            if (_maxRun > tuning.MaxRunFrames) _maxRun = tuning.MaxRunFrames;
            if (_maxRun > byte.MaxValue) _maxRun = byte.MaxValue;
            if (_maxRun < 1 || reliable < ReliableFixedBytes) throw new ArgumentException("채널의 최대 크기가 경기 규약에 모자란다", nameof(channel));
            _recv = new byte[unreliable > reliable ? unreliable : reliable];
            _send = new byte[unreliable > reliable ? unreliable : reliable];
            _outbox = new ReliableOutbox(reliable);
            _log = new InputLog(tuning.LogFrames);
            Stats = new SessionStats();
            _ledger = new EventLedger(sink, Stats);
        }

        public SessionPhase Phase { get; private set; }
        public SessionOutcome Outcome { get; private set; }
        public SessionStats Stats { get; }

        /// <summary>Outcome 이 Desync 일 때 어긋난 자리.</summary>
        public DesyncInfo Desync { get; private set; }

        /// <summary>끝난 턴의 기록. Finished 면 방장이 확정한 값이다 (판정은 이 값만 쓴다).</summary>
        public TurnRecord Result { get; private set; }

        /// <summary>이 턴의 차림. 손님은 TurnStart 를 받은 뒤에 있다.</summary>
        public TurnSetup Setup => _hasSetup ? _setup : null;
        public InputLog Log => _log;

        /// <summary>확정 세계와 예측 세계. 화면은 예측 세계를, 중계와 판정은 확정 세계를 본다. 읽기만 한다.</summary>
        public INetSim Confirmed => _c;
        public INetSim Predicted => _p;

        /// <summary>지금 프레임: 예측 세계가 지난 프레임 수.</summary>
        public int Frame => _frame;

        /// <summary>내가 앉은 자리 (쉬면 −1).</summary>
        public int MySeat => _mySeat;

        /// <summary>창이 차서 프레임이 멈춰 있는가 ("연결을 기다리는 중").</summary>
        public bool IsStalled => _stallSince >= 0.0;

        /// <summary>확정 세계가 기다리는 자리의 비트.</summary>
        public int WaitingMask => _hasSetup && _c != null && !_c.IsDone ? _log.WaitingMask(_c.Frame) : 0;

        /// <summary>방장과 끊겨 혼자 끝내는 중인가.</summary>
        public bool IsSolo => _isSolo;

        /// <summary>프레임 0 의 순간 (이 기기의 시계, 초). 프레임이 흐르기 시작한 뒤에 뜻이 있다.</summary>
        public double Epoch => _epoch;

        /// <summary>방장으로 턴을 연다. guests 는 이 턴을 함께하는 손님의 번호다 (자리에 앉은 손님과 쉬는 손님).</summary>
        public void Host(TurnSetup setup, int[] guests, int guestCount, double now)
        {
            if (Phase != SessionPhase.Idle) throw new InvalidOperationException("세션은 턴 하나에 한 번만 쓴다");
            if (!_isHost) throw new InvalidOperationException("방장만 턴을 연다");
            if (setup == null || !setup.IsValid()) throw new ArgumentException("차림이 규약의 범위를 벗어났다", nameof(setup));
            _setup = setup;
            if (!Begin()) throw new ArgumentException("이 기기의 데이터로 차릴 수 없는 턴이다", nameof(setup));
            _now = now;
            _barrierStart = now;
            for (int i = 0; i < guestCount; i++)
            {
                int peer = guests[i];
                if (peer < 0 || peer >= MaxPeers || peer == _channel.LocalId) throw new ArgumentOutOfRangeException(nameof(guests));
                _present[peer] = true;
                _lastHeard[peer] = now;
                var w = Message(MessageKind.TurnStart);
                _setup.Write(ref w);
                _outbox.Add(peer, w.AsSpan());
            }

            Phase = SessionPhase.Barrier;
            _outbox.Flush(_channel);
        }

        /// <summary>손님으로 그 번호의 턴을 기다린다. 다른 턴의 메시지는 버린다.</summary>
        public void Join(int turn, double now)
        {
            if (Phase != SessionPhase.Idle) throw new InvalidOperationException("세션은 턴 하나에 한 번만 쓴다");
            if (_isHost) throw new InvalidOperationException("방장은 Host 로 연다");
            _turn = turn;
            _now = now;
            _lastHeard[_host] = now;
            _setup = new TurnSetup();
            Phase = SessionPhase.Barrier;
        }

        /// <summary>
        /// 갱신 하나. now 는 이 기기의 단조 시계 (초), input 은 지금 손의 입력이다. 받고, 시계가 허락하는 만큼 프레임을 만들고, 보낸다.
        /// 프레임을 못 만든 갱신의 누름은 다음에 찍히는 프레임에 든다.
        /// </summary>
        public void Update(double now, PackedInput input)
        {
            if (Phase == SessionPhase.Idle) return;
            if (Phase == SessionPhase.Ended)
            {
                // 남은 말 (끝 기록, 나간다는 말) 만 마저 보낸다. 받지 않는다: 다음 턴의 메시지는 다음 세션의 것이다.
                _outbox.Flush(_channel);
                return;
            }

            if (now < _now) now = _now;
            double dt = now - _now;
            _now = now;
            Receive();
            if (Phase != SessionPhase.Ended && dt > _tuning.GraceSeconds) OnAway();
            if (Phase != SessionPhase.Ended) CheckSilence();
            if (Phase == SessionPhase.Barrier) UpdateBarrier();
            if (Phase == SessionPhase.Running) UpdateRunning(dt, input);
            _outbox.Flush(_channel);
        }

        /// <summary>나간다. 남은 기기에 알리고 끝낸다 (알림은 그 뒤의 Update 가 마저 보낸다).</summary>
        public void Leave()
        {
            if (Phase == SessionPhase.Idle || Phase == SessionPhase.Ended) return;
            if (_isHost)
            {
                for (int p = 0; p < MaxPeers; p++)
                {
                    if (IsLive(p)) _outbox.Add(p, Message(MessageKind.Leave).AsSpan());
                }
            }
            else if (!_isSolo)
            {
                _outbox.Add(_host, Message(MessageKind.Leave).AsSpan());
            }

            End(SessionOutcome.Left);
            _outbox.Flush(_channel);
        }

        /// <summary>
        /// 시뮬보다 먼저 보여 준 사건을 장부에 적는다 (내 누름의 시동: 누른 프레임에 보기만, 시뮬에는 D 프레임 뒤에 든다).
        /// 뒤에 오는 진짜 사건이 이것과 짝지어져 두 번 나지 않는다.
        /// </summary>
        public void Preview(in SimEvent e)
        {
            if (Phase != SessionPhase.Running || _p == null) return;
            _ledger.Preview(e, _p.Tick, _frame);
        }

        // 차림으로 두 세계와 기록을 차린다. 이 기기의 데이터로 만들 수 없으면 거짓.
        private bool Begin()
        {
            _turn = _setup.Turn;
            _c = _factory.Create(_setup);
            _p = _c == null ? null : _factory.Create(_setup);
            if (_p == null) return false;
            _mySeat = _setup.SeatOf(_channel.LocalId);
            _delay = _setup.Delay;
            _log.Begin(_setup);
            _ledger.Begin(_window);
            _frame = 0;
            _firstWrong = NoFrame;
            _lastHashFrame = 0;
            for (int i = 0; i < _peerKnown.Length; i++)
            {
                _peerKnown[i] = _delay;
            }

            for (int i = 0; i < HashRing; i++)
            {
                _ringFrames[i] = -1;
            }

            _hash0 = _c.Hash();
            _ringFrames[0] = 0;
            _ringHashes[0] = _hash0;
            _hasSetup = true;
            return true;
        }

        private void UpdateRunning(double dt, PackedInput input)
        {
            _carry |= input.Bits & CarryBits;
            if (!_c.IsDone)
            {
                if (!OwnsClock) FollowHost(dt);
                AdvanceConfirmed();
                StepFrames(input);
                SyncPredicted();
                if (_now >= _epoch)
                {
                    Stats.Updates++;
                    if (_window > 0 && _frame - _c.Frame >= _window) Stats.WindowEndUpdates++;
                }
            }

            if (Phase != SessionPhase.Running) return;
            if (!_isSolo) SendBundles();
            CheckEnd();
        }

        // 시계가 허락하는 만큼 프레임을 만든다. 창이 차면 멈춘다.
        private void StepFrames(PackedInput input)
        {
            int due = (int)Math.Floor((_now - _epoch) * FramesPerSecond) - _frame;
            if (!OwnsClock)
            {
                // 방장이 지나간 프레임까지는 시계가 뭐라 하든 간다: 시계의 차를 잘못 재도 방장이 나를 기다리다 함께 서지 않는다
                int behind = _hostFrame - _frame;
                if (behind > due) due = behind;
                if (_now < _holdUntil) due = 0;
            }

            if (due <= 0) return;
            if (due > _tuning.MaxCatchUp)
            {
                // 오래 멎었다. 방장은 넘는 시간을 버리고 (모두가 함께 잃는다), 손님은 갱신마다 이만큼씩 따라간다.
                if (OwnsClock) Drop(due - _tuning.MaxCatchUp);
                due = _tuning.MaxCatchUp;
            }

            int made = 0;
            bool isFirst = true;
            while (made < due && !_c.IsDone)
            {
                Stamp(input, ref isFirst);
                bool canStep = _frame - _c.Frame < _window || (_c.Frame == _frame && _log.IsConfirmed(_frame));
                if (!canStep) break;
                _frame++;
                made++;
                AdvanceConfirmed();
            }

            Stats.Frames += made;
            if (made == due || _c.IsDone)
            {
                EndStall();
                return;
            }

            // 창이 찼다: 남의 입력을 기다린다. 방장은 못 걸은 시간을 버린다.
            if (OwnsClock) Drop(due - made);
            if (made == 0) Stats.StalledUpdates++;
            if (_stallSince >= 0.0) return;
            _stallSince = _now;
            Stats.Stalls++;
        }

        // 내 입력을 프레임 + D 에 찍는다. 한 갱신에 여러 프레임을 만들면 누름은 첫 프레임에만 든다.
        private void Stamp(PackedInput input, ref bool isFirst)
        {
            if (_mySeat < 0) return;
            int frame = _frame + _delay;
            if (_log.Known(_mySeat) != frame) return;
            PackedInput stamped = isFirst ? new PackedInput(input.X, input.Y, (byte)(input.Bits | _carry)) : input.Predicted;
            if (!_log.Append(_mySeat, frame, stamped)) return;
            if (!isFirst) return;
            isFirst = false;
            _carry = 0;
        }

        // 확정 세계를 입력이 모인 데까지 보낸다. 지금 프레임은 넘지 않는다 (C ≤ P).
        private void AdvanceConfirmed()
        {
            bool hasMoved = false;
            while (!_c.IsDone && _c.Frame < _frame && _log.IsConfirmed(_c.Frame))
            {
                int frame = _c.Frame;
                int hands = _log.HandMask(frame);
                for (int s = 0; s < _log.SeatCount; s++)
                {
                    if ((hands & (1 << s)) != 0) _inputs[s] = _log.Get(s, frame);
                }

                _c.Advance(_inputs, hands, _log.TakeOverMask(frame));
                int count = _c.EventCount;
                for (int i = 0; i < count; i++)
                {
                    SimEvent e = _c.GetEvent(i);
                    _ledger.Confirmed(e, _c.Tick, frame, _p.Frame);
                }

                NoteHash();
                _sink?.OnConfirmedFrame(frame);
                hasMoved = true;
            }

            if (!hasMoved) return;
            _ledger.Retire(_c.Tick, _c.Frame);
            if (_isHost) CheckHeldReports();
        }

        // 예측 세계를 지금 프레임에 맞춘다. 예측이 틀렸거나 확정 세계가 앞질렀으면 확정 세계에서 다시 돈다.
        private void SyncPredicted()
        {
            int was = _p.Frame;
            bool isWrong = _firstWrong < was;
            if (isWrong || was < _c.Frame || _tuning.AlwaysResimulate)
            {
                _p.CopyFrom(_c);
                _ledger.BeginPass();
                if (isWrong) Stats.AddRollback(was - _firstWrong, _frame - _c.Frame);
            }

            _firstWrong = NoFrame;
            while (_p.Frame < _frame)
            {
                int frame = _p.Frame;
                int hands = _log.HandMask(frame);
                for (int s = 0; s < _log.SeatCount; s++)
                {
                    if ((hands & (1 << s)) == 0) continue;
                    PackedInput input = _log.Predict(s, frame);
                    _inputs[s] = input;
                    _used[(s * UsedRing) + (frame % UsedRing)] = input;
                }

                _p.Advance(_inputs, hands, _log.TakeOverMask(frame));
                int count = _p.EventCount;
                for (int i = 0; i < count; i++)
                {
                    SimEvent e = _p.GetEvent(i);
                    _ledger.Predicted(e, _p.Tick, frame, _c.Frame);
                }
            }
        }

        // 그 자리의 입력이 새로 닿았다. 예측 세계가 이미 지난 프레임이고 쓴 값과 다르면 거기서부터 다시 돈다.
        private void AcceptRun(int seat, int start, int count, ReadOnlySpan<byte> bytes)
        {
            int before = _log.Known(seat);
            if (_log.Accept(seat, start, count, bytes) == 0) return;
            int limit = _log.Known(seat) < _p.Frame ? _log.Known(seat) : _p.Frame;
            for (int f = before; f < limit; f++)
            {
                if (_used[(seat * UsedRing) + (f % UsedRing)].Equals(_log.Get(seat, f))) continue;
                MarkWrong(f);
                return;
            }
        }

        private void MarkWrong(int frame)
        {
            if (frame < _p.Frame && frame < _firstWrong) _firstWrong = frame;
        }

        private void NoteHash()
        {
            int frame = _c.Frame;
            if (frame % _hashEvery != 0) return;
            int slot = (frame / _hashEvery) % HashRing;
            _ringFrames[slot] = frame;
            _ringHashes[slot] = _c.Hash();
            _lastHashFrame = frame;
        }

        private bool TryHashAt(int frame, out uint hash)
        {
            hash = 0u;
            if (frame < 0 || frame % _hashEvery != 0) return false;
            int slot = (frame / _hashEvery) % HashRing;
            hash = _ringHashes[slot];
            return _ringFrames[slot] == frame;
        }

        private void Drop(int frames)
        {
            _epoch += frames / FramesPerSecond;
            Stats.DroppedFrames += frames;
        }

        private void EndStall()
        {
            if (_stallSince < 0.0) return;
            double seconds = _now - _stallSince;
            Stats.StalledSeconds += seconds;
            if (seconds > Stats.LongestStall) Stats.LongestStall = seconds;
            _stallSince = -1.0;
        }

        private void End(SessionOutcome outcome)
        {
            if (Phase == SessionPhase.Ended) return;
            EndStall();
            Phase = SessionPhase.Ended;
            Outcome = outcome;
        }
    }
}
