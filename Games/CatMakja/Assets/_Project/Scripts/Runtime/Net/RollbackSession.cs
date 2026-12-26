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
    /// 턴마다 하나를 만든다. 채널을 스스로 끌어오지 않는다: 방이 사는 동안 사는 링크 (NetLink) 에 붙어 이 턴의 메시지만 받고, 보낼 것도 링크에 맡긴다.
    /// 그래서 주인이 렌더 프레임마다 링크의 Pump(now) → 이 세션의 Update(now, 입력) → 링크의 Flush() 를 부른다.
    /// 끝나면 링크에서 떨어진다: 끝 기록 같은 남은 말은 링크가 마저 보내고, 다음 턴의 메시지는 다음 세션의 것이다.
    /// </summary>
    public sealed partial class RollbackSession : IMatchListener
    {
        private const int MaxPeers = NetLimits.MaxPeers;
        private const int MaxWindow = 32;
        private const int UsedRing = 64;
        private const int HashRing = 64;
        private const int ReportCount = 8;
        private const int NoFrame = int.MaxValue;
        private const double FramesPerSecond = 60.0;
        private const double Micro = 1e-6;
        private const double ToMicro = 1e6;

        // 진전 없는 시간을 셀 때 갱신 하나가 보탤 수 있는 가장 긴 시간: 이 기기가 멎어 있던 시간은 남의 탓이 아니다
        private const double MaxIdleStep = 0.25;

        private readonly NetLink _link;
        private readonly INetSimFactory _factory;
        private readonly RollbackTuning _tuning;
        private readonly ISessionSink _sink;
        private readonly EventLedger _ledger;
        private readonly InputLog _log;
        private readonly TurnSetup _setup = new TurnSetup();
        private readonly PackedInput[] _inputs = new PackedInput[TurnSetup.MaxSeats];
        private readonly PackedInput[] _used = new PackedInput[TurnSetup.MaxSeats * UsedRing];
        private readonly int[] _ringFrames = new int[HashRing];
        private readonly uint[] _ringHashes = new uint[HashRing];
        private readonly int _window;
        // 해시를 견주는 간격: 방장의 수치가 정하고 손님은 차림에서 받는다 (기기마다 다르면 같은 프레임의 해시가 만나지 않는다)
        private int _hashEvery;
        private readonly int _maxRun;
        private readonly int _maxCatchUp;
        private readonly int _lead;
        private readonly double _stallFold;
        private readonly double _endCap;
        private readonly bool _isHost;
        private readonly int _host;

        private INetSim _c;
        private INetSim _p;
        private int _turn;
        private int _mySeat = -1;
        private int _delay;
        private int _frame;
        private int _firstWrong = NoFrame;
        private int _lastHashFrame;
        private int _carry;
        private bool _wasShoving;
        private bool _isShovePress;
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

        // 끝: 내 끝, 방장이 알려 온 끝 (끝 알림 HostEnd 나 확정 결과 TurnResult), 방장이 확정한 결과
        private bool _sentEnd;
        private bool _hasHostEnd;
        private bool _hasResult;
        private int _hostEndFrame;
        private uint _hostEndHash;
        private uint _endHash;
        private TurnRecord _resultRecord;

        // 마지막 그물: 진전 없이 흐른 시간 (이 기기가 깨어 있던 시간만), 확정 세계가 끝난 뒤 기다린 시간
        private double _idleStep;
        private double _idle;
        private double _endWait;
        private int _progressFrame;
        private bool _hasProgress;

        public RollbackSession(NetLink link, INetSimFactory factory, RollbackTuning tuning, ISessionSink sink)
        {
            _link = link ?? throw new ArgumentNullException(nameof(link));
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _sink = sink;
            _isHost = link.IsHost;
            _host = link.HostId;

            // 수치는 여기서 한 번 쓸 수 있는 범위로 고쳐 읽는다: 0 이하의 값이 나눗셈이나 "한 프레임도 못 만든다" 로 이어지지 않는다
            _window = tuning.Window < 0 ? 0 : (tuning.Window > MaxWindow ? MaxWindow : tuning.Window);
            _hashEvery = tuning.HashEvery < 1 ? 1 : tuning.HashEvery;
            _maxCatchUp = tuning.MaxCatchUp < 1 ? 1 : tuning.MaxCatchUp;
            _lead = tuning.MaxLeadFrames < 1 ? 1 : tuning.MaxLeadFrames;
            _stallFold = Math.Max(tuning.StallFoldSeconds, 2.0 * tuning.GraceSeconds);
            _endCap = Math.Max(tuning.EndCapSeconds, _stallFold);
            int most = tuning.MaxRunFrames < 1 ? 1 : (tuning.MaxRunFrames > byte.MaxValue ? byte.MaxValue : tuning.MaxRunFrames);
            _maxRun = (link.MaxUnreliable - BundleFixedBytes) / (PackedInput.Bytes * TurnSetup.MaxSeats);
            if (_maxRun > most) _maxRun = most;
            if (_maxRun < 1 || link.MaxReliable < ReliableFixedBytes) throw new ArgumentException("채널의 최대 크기가 경기 규약에 모자란다", nameof(link));
            _log = new InputLog(tuning.LogFrames < 1 ? 1 : tuning.LogFrames);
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

        /// <summary>그 손님이 아직 이 턴에 있는가 (방장이 묻는다): 턴을 열 때 불렀고, 나가거나 끊겨 빠지지 않았다. 쉬는 손님에게도 답한다.</summary>
        public bool Has(int peer)
        {
            return peer >= 0 && peer < MaxPeers && IsLive(peer);
        }

        /// <summary>프레임 0 의 순간 (이 기기의 시계, 초). 프레임이 흐르기 시작한 뒤에 뜻이 있다.</summary>
        public double Epoch => _epoch;

        /// <summary>
        /// 방장으로 턴을 연다. guests 는 이 턴을 함께하는 손님의 번호다 (자리에 앉은 손님과 쉬는 손님). 차림은 옮겨 적는다 (참조로 쥐지 않는다).
        /// 차림의 자리 주인이 guests 에 없으면 (방의 명단이 한 박자 늦었다) 그 자리는 장벽에서 빠진 손님의 자리처럼 처음부터 AI 다:
        /// 아무도 입력을 내지 않는 사람 자리를 기다리며 서지 않는다.
        /// </summary>
        public void Host(TurnSetup setup, int[] guests, int guestCount, double now)
        {
            if (Phase != SessionPhase.Idle) throw new InvalidOperationException("세션은 턴 하나에 한 번만 쓴다");
            if (!_isHost) throw new InvalidOperationException("방장만 턴을 연다");
            if (setup == null || !setup.IsValid()) throw new ArgumentException("차림이 규약의 범위를 벗어났다", nameof(setup));
            if (guestCount < 0 || guestCount > MaxPeers || (guestCount > 0 && (guests == null || guests.Length < guestCount))) throw new ArgumentOutOfRangeException(nameof(guestCount));
            int seen = 0;
            for (int i = 0; i < guestCount; i++)
            {
                int peer = guests[i];
                if (peer < 0 || peer >= MaxPeers || peer == _link.LocalId || (seen & (1 << peer)) != 0) throw new ArgumentOutOfRangeException(nameof(guests));
                seen |= 1 << peer;
            }

            _setup.CopyFrom(setup);
            if (_setup.HashEvery < 1) _setup.HashEvery = _hashEvery;
            _hashEvery = _setup.HashEvery;
            if (!Begin()) throw new ArgumentException("이 기기의 데이터로 차릴 수 없는 턴이다", nameof(setup));
            _now = now;
            _barrierStart = now;
            for (int i = 0; i < guestCount; i++)
            {
                int peer = guests[i];
                _present[peer] = true;
                _lastHeard[peer] = now;
                NetWriter w = Message(MessageKind.TurnStart);
                _setup.Write(ref w);
                _link.SendMatch(peer, w);
            }

            for (int s = 0; s < _log.SeatCount; s++)
            {
                int owner = _setup.Owner(s);
                if (owner != TurnSetup.NoOwner && owner != _link.LocalId && !_present[owner]) HandOver(s);
            }

            Phase = SessionPhase.Barrier;
            _link.Attach(this);
        }

        /// <summary>
        /// 손님으로 그 번호의 턴을 기다린다. 방장이 아직 열지 않았어도 된다: 링크가 살아 있는 동안은 기다린다 (그만둘 때는 Leave).
        /// 이 세션이 생기기 전에 닿은 그 턴의 메시지 (TurnStart) 는 링크가 들고 있다가 다음 Pump 에 넘긴다.
        /// </summary>
        public void Join(int turn, double now)
        {
            if (Phase != SessionPhase.Idle) throw new InvalidOperationException("세션은 턴 하나에 한 번만 쓴다");
            if (_isHost) throw new InvalidOperationException("방장은 Host 로 연다");
            if (turn < 0 || turn > TurnSetup.MaxTurn) throw new ArgumentOutOfRangeException(nameof(turn));
            _turn = turn;
            _now = now;
            _lastHeard[_host] = now;
            Phase = SessionPhase.Barrier;
            _link.Attach(this);
        }

        /// <summary>
        /// 갱신 하나. now 는 이 기기의 단조 시계 (초) 이고 이 프레임에 링크의 Pump 에 준 값과 같다. input 은 지금 손의 입력이다.
        /// 받은 것은 링크의 Pump 가 이미 넘겼다. 시계가 허락하는 만큼 프레임을 만들고 보낼 것을 링크에 맡긴다 (나가는 것은 링크의 Flush 때다).
        /// 프레임을 못 만든 갱신의 누름은 다음에 찍히는 프레임에 든다.
        /// </summary>
        public void Update(double now, PackedInput input)
        {
            if (Phase == SessionPhase.Idle || Phase == SessionPhase.Ended) return;
            if (now < _now) now = _now;
            double dt = now - _now;
            _now = now;
            _idleStep = dt > MaxIdleStep ? MaxIdleStep : dt;

            // 밀치기를 막 눌렀는가 (쥐고 있는 것과 다르다). 걷기 전부터 쥐고 있던 것은 누름이 아니다.
            _isShovePress = input.Shove && !_wasShoving;
            _wasShoving = input.Shove;
            if (dt > _tuning.GraceSeconds) OnAway();
            CheckSilence();
            if (Phase == SessionPhase.Barrier) UpdateBarrier();
            if (Phase == SessionPhase.Running) UpdateRunning(dt, input);
        }

        /// <summary>나간다. 남은 기기에 알리고 끝낸다 (알림은 링크의 줄에 있다: 링크를 닫기 전에 Flush 가 보낸다).</summary>
        public void Leave()
        {
            if (Phase == SessionPhase.Idle || Phase == SessionPhase.Ended) return;
            if (_isHost)
            {
                for (int p = 0; p < MaxPeers; p++)
                {
                    if (IsLive(p)) _link.SendMatch(p, Message(MessageKind.Leave));
                }
            }
            else if (!_isSolo)
            {
                _link.SendMatch(_host, Message(MessageKind.Leave));
            }

            End(SessionOutcome.Left);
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
            _mySeat = _setup.SeatOf(_link.LocalId);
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
            // 프레임을 못 만든 갱신의 누름은 다음에 찍히는 프레임에 든다: 소품 단추와, 밀치기를 막 누른 순간.
            // 쥐고 있음은 들지 않는다 (찍히는 갱신의 값 그대로다): 그사이에 손을 뗐으면 뗀 것이다. 오프라인의 "누른 순간만 줄 세운다" 와 같다.
            if (input.ItemPress) _carry |= PackedInput.ItemPressBit;
            if (_isShovePress) _carry |= PackedInput.ShoveBit;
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
            if (due > _maxCatchUp)
            {
                // 오래 멎었다. 방장은 넘는 시간을 버리고 (모두가 함께 잃는다), 손님은 갱신마다 이만큼씩 따라간다.
                if (OwnsClock) Drop(due - _maxCatchUp);
                due = _maxCatchUp;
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

            // 남은 말은 링크가 마저 보낸다. 이 턴의 늦은 메시지는 더 받지 않고, 다음 턴의 메시지는 링크가 다음 세션에 넘긴다.
            _link.Detach(this);
        }
    }
}
