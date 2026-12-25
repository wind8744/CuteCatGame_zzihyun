using System;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Ai;
using CatGames.CatMakja.Sim.Headless;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 온라인 경기 하나의 진행 (M2 §3.5): 롤백 세션을 턴마다 하나씩 돌리고, 경기를 읽는 창 (IMatchState) 을 채운다.
    /// 화면은 예측 세계를 보고, 판정과 구간 넘김은 방장이 확정한 결과 (세션의 Finished) 를 받은 뒤에만 난다.
    /// 느낌의 사건은 사건 장부가 거른 것만, 기록의 사건은 확정 세계의 것만 낸다. 판정의 사건은 결과가 올 때까지 쥐고 있다가 한 번 낸다.
    /// 멈춤, 넘기기, 다시 하기가 없다: 시간은 방장의 시계가 정한다. 저장을 모른다.
    /// 매 프레임 Tick 을 부른다. 링크의 Pump 와 Flush 도 그 안에서 한다 (경기 동안에는 방이 따로 돌리지 않는다). 달리는 동안의 Tick 은 할당하지 않는다.
    /// 방장이면 카드의 시간이 다 됐을 때 턴을 열고, 손님이면 방장이 연 턴이 시작하는 순간 그 턴으로 넘어간다.
    /// 방장과 끊기면 하던 턴은 세션이 혼자 끝내고 (FinishedAlone), 남은 턴은 여기서 두뇌들과 혼자 돈다: 경기가 결과 카드까지 간다.
    /// </summary>
    public sealed class OnlineDirector : IMatchState, ISessionSink
    {
        private const int NoCat = -1;
        private const int MaxHeld = 8;
        private const int Percent = 100;
        private const double FramesPerSecond = 60.0;

        // 한 틱에 이보다 멀리 간 것은 옮겨진 것이다 (DrawTrail 과 같은 값). 되감기가 이보다 멀리 고친 자리도 잇지 않고 바로 그린다.
        private const float JumpDistance = 1f;

        // 되감기가 고친 자리를 화면이 따라잡는 빠르기 (이 시간마다 남은 차이가 1/e 가 된다)
        private const float EaseSeconds = 0.05f;

        // 미리 보인 시동은 진짜 시동이 올 때까지다. 오지 않으면 (그사이에 맞았다) 지연에 이만큼을 더한 프레임 뒤에 거둔다.
        private const int StartSlackFrames = 2;

        // 혼자 도는 턴이 한 갱신에 따라잡는 프레임
        private const int MaxAloneSteps = 8;

        private readonly OnlinePlan _plan;
        private readonly NetLink _link;
        private readonly RollbackTuning _tuning;
        private readonly NetStepFactory _factory;
        private readonly FeelSettingsAsset _feel;
        private readonly FeelTuning _feelTuning = new FeelTuning();
        private readonly int _myTeam;
        private readonly int _rival;
        private readonly TurnSetup _setup = new TurnSetup();
        private readonly int[] _guests = new int[1];
        private readonly RunTrack[] _tracks = new RunTrack[OnlinePlan.TeamCount];
        private readonly uint[] _endHash = new uint[OnlinePlan.TeamCount];
        private readonly HighlightWatch _highlights;
        private readonly SimEvent[] _held = new SimEvent[MaxHeld];
        private readonly PackedInput[] _hands = new PackedInput[World.MaxCats];

        // 그리기: 앞 틱의 자리, 지난 갱신에 본 마지막 틱의 자리, 되감기가 고친 만큼 진 빚
        private readonly float[] _fromX = new float[World.MaxCats];
        private readonly float[] _fromY = new float[World.MaxCats];
        private readonly float[] _lastX = new float[World.MaxCats];
        private readonly float[] _lastY = new float[World.MaxCats];
        private readonly float[] _offX = new float[World.MaxCats];
        private readonly float[] _offY = new float[World.MaxCats];
        private readonly bool[] _isSettled = new bool[World.MaxCats];

        private MatchStage _stage;
        private float _stageTime;
        private int _half;
        private double _now;

        // 지금 턴의 세션과 방장이 열기를 기다리는 다음 턴의 세션. 끝난 세션은 다음 턴이 시작할 때까지 쥔다 (끝난 세계를 그린다).
        private RollbackSession _session;
        private RollbackSession _next;
        private int _nextHalf;

        // 방장과 끊긴 뒤 혼자 도는 턴
        private NetStep _alone;
        private double _aloneEpoch;
        private bool _isAlone;
        private bool _isRivalGone;
        private bool _isRivalNoticed;
        private bool _isListening;

        private NetStep _shown;
        private NetStep _confirmed;
        private float _blend = 1f;
        private int _lastTick;
        private bool _isTurnOver;
        private bool _hasFirst;
        private bool _hasSecond;
        private TurnRecord _first;
        private TurnRecord _second;
        private bool _playerWon;
        private int _heldCount;
        private bool _pressQueued;
        private bool _itemQueued;
        private bool _isStarting;
        private int _startingUntil;
        private SlowLatch _slow;
        private EdgeLatch _ready;

        public OnlineDirector(OnlineTicket ticket, SimConfig config, FeelSettingsAsset feel)
        {
            if (ticket == null) throw new ArgumentNullException(nameof(ticket));
            if (config == null) throw new ArgumentNullException(nameof(config));
            _feel = feel != null ? feel : throw new ArgumentNullException(nameof(feel));
            _plan = ticket.Plan;
            _link = ticket.Link;
            _tuning = ticket.Tuning;
            _myTeam = _plan.TeamOf(_link.LocalId);
            if (_myTeam < 0) throw new ArgumentException("이 기기의 사람이 경기에 없다", nameof(ticket));
            _rival = _plan.Owner(1 - _myTeam);
            feel.CopyTo(_feelTuning);
            _factory = new NetStepFactory(config, _feelTuning);
            _highlights = new HighlightWatch(feel.ReplayPlayerScale);
            Arrange();
            for (int i = 0; i < _tracks.Length; i++) _tracks[i] = new RunTrack(_shown.World.LimitTicks);
            _link.Emotes.Heard += OnEmoteHeard;
            _isListening = true;
        }

        /// <summary>느낌의 사건: 사건 장부를 지난 예측 세계의 것과, 결과가 온 뒤의 판정. 그림과 소리와 진동이 듣는다.</summary>
        public event Action<SimEvent> FeelRaised;

        /// <summary>기록의 사건: 확정 세계의 것이 빠짐없이 한 번씩. 판정은 결과가 온 뒤에 온다.</summary>
        public event Action<SimEvent> RecordRaised;

        /// <summary>앞서 느낀 사건이 일어나지 않은 것으로 확정됐다.</summary>
        public event Action<SimEvent> Retracted;

        /// <summary>새 턴이 차려졌다 (전반과 후반의 시작). 세계가 새것이다.</summary>
        public event Action TurnStarted;

        /// <summary>구간이 바뀌었다. 부를 때 Stage 는 이미 새 구간이다.</summary>
        public event Action StageChanged;

        /// <summary>승패가 났다. 부를 때 Stage 는 이미 Result 다.</summary>
        public event Action MatchEnded;

        /// <summary>경기를 끝까지 갈 수 없어 접었다 (어긋남, 방장을 잃음, 내 자리를 넘겨받음). 까닭은 FoldReason 에 있다.</summary>
        public event Action Folded;

        /// <summary>사람에게 일이 생겼다: 상대의 자리를 AI 가 이어받았다, 방장을 잃어 혼자 끝낸다. 경기마다 한 번씩만 온다.</summary>
        public event Action<MatchNotice> Noticed;

        /// <summary>상대가 이모트를 보냈다. 보낼 수 없는 구간 (달리는 동안) 에 온 것은 알리지 않는다.</summary>
        public event Action<EmoteKind> EmoteHeard;

        public World World => _shown.World;
        public World Confirmed => _confirmed.World;
        public MatchStage Stage => _stage;

        /// <summary>온라인에는 넘기기가 없다: 카드와 훑기의 길이는 모든 기기가 같아야 한다.</summary>
        public bool CanSkip => false;

        /// <summary>이모트는 손이 쉬는 구간의 것이다: 대진 카드, 전반의 끝과 교대 카드, 경기의 끝과 결과 (M2 §3.7). 훑기와 준비와 달리는 동안에는 없다.</summary>
        public bool CanEmote => !IsFolded && _stage != MatchStage.Sweep && !IsWalking;

        /// <summary>
        /// 남을 기다리느라 서 있는가: 달리는 중에 남의 입력이 오지 않거나 (IsStalled), 카드의 시간이 다 됐는데 턴이 아직 열리지 않았다.
        /// 짧은 것까지 그대로 참이다: 얼마나 이어져야 화면에 알릴지는 듣는 쪽이 정한다.
        /// </summary>
        public bool IsWaiting => !IsFolded && (IsStalled || (IsCard && _alone == null && _stageTime > StageSeconds()));

        /// <summary>참이면 내 손을 빈 입력으로 본다 (나가기 창이 떠 있는 동안). 경기는 멈추지 않는다.</summary>
        public bool IsHandsOff { get; set; }

        public int Half => _half;
        public bool PlayerRunsFirst => _plan.FirstTeam == _myTeam;
        public bool PlayerRuns => _plan.RunningTeam(_half) == _myTeam;
        public int PlayerCat => PlayerRuns ? OnlinePlan.RunnerSeat : OnlinePlan.BlockerSeat;
        public int FocusCat => PlayerCat;

        /// <summary>세계에서는 달리는 쪽이 늘 팀 0 이다.</summary>
        public int PlayerTeam => PlayerRuns ? 0 : 1;

        public int PartnerCat => PlayerRuns ? NoCat : OnlinePlan.MateSeat;
        public float PartnerPostX => _shown.Runner.BrainOf(OnlinePlan.MateSeat) is BlockerBrain brain ? brain.PostX : 0f;
        public float PartnerPostY => _shown.Runner.BrainOf(OnlinePlan.MateSeat) is BlockerBrain brain ? brain.PostY : 0f;
        public float StageTime => _stageTime;
        public float CardLeft => _stage == MatchStage.Lineup || _stage == MatchStage.Swap ? Math.Max(0f, 1f - _stageTime / StageSeconds()) : 0f;
        public bool HitStopActive => IsWalking && _shown.IsStopped;

        /// <summary>화면이 느끼는 슬로모션. 예측이 걸었다 물려도 켜짐과 꺼짐이 한 번씩이다 (SlowLatch).</summary>
        public bool IsSlow => _slow.IsOn;

        public float TimeScale => _stage == MatchStage.Run && _slow.IsOn ? _feel.SlowScale : 1f;

        /// <summary>내 고양이의 기 모음이 준비됐는가. 되감기에 깜빡여도 한 번만 켜진다 (EdgeLatch).</summary>
        public bool IsChargeReady => _ready.IsOn;

        public Highlight BestMoment => _highlights.Best;

        /// <summary>온라인의 다시 보기는 아직 없다.</summary>
        public ReplayScene Replay => null;

        public bool IsTurnOver => _isTurnOver;
        public bool HasFirstRecord => _hasFirst;
        public bool HasSecondRecord => _hasSecond;
        public TurnRecord FirstRecord => _first;
        public TurnRecord SecondRecord => _second;
        public bool PlayerWon => _playerWon;
        public ItemKind PlayerItem => _plan.Item(_myTeam);
        public RunTrack PlayerTrack => _tracks[PlayerRunsFirst ? 0 : 1];
        public RunTrack EnemyTrack => _tracks[PlayerRunsFirst ? 1 : 0];
        public float GhostProgress => _half == 0 ? 0f : _tracks[0].At(_shown.World.ClockTicks);
        public float DrawLag => (1f - _blend) * SimTuning.Dt;

        /// <summary>이 경기의 조건.</summary>
        public OnlinePlan Plan => _plan;

        /// <summary>지금 턴의 세션 (시험과 개발용 표시가 본다). 턴을 열기 전과 혼자 도는 턴에는 null 이다.</summary>
        public RollbackSession Session => _session;

        /// <summary>접었는가, 그 까닭.</summary>
        public bool IsFolded { get; private set; }
        public SessionOutcome FoldReason { get; private set; }

        /// <summary>방장과 끊겨 혼자 끝내는 경기인가. 결과는 이 기기만의 것이다.</summary>
        public bool IsAlone => _isAlone;

        /// <summary>상대가 자리를 비워 AI 가 이어받았는가.</summary>
        public bool IsRivalGone => _isRivalNoticed;

        /// <summary>남의 입력을 기다리느라 판이 서 있는가.</summary>
        public bool IsStalled => _session != null && _session.Phase == SessionPhase.Running && _session.IsStalled;

        private bool IsHost => _link.IsHost;
        private bool IsWalking => _stage == MatchStage.Prep || _stage == MatchStage.Run;
        private bool IsCard => _stage == MatchStage.Lineup || _stage == MatchStage.Swap;
        private double TurnEpoch => _alone != null ? _aloneEpoch : _session.Epoch;
        private int TurnFrame => _alone != null ? _alone.Frame : _session.Frame;

        // 이번 턴에 상대 사람이 앉은 자리
        private int RivalSeat => _plan.RunningTeam(_half) == _myTeam ? OnlinePlan.BlockerSeat : OnlinePlan.RunnerSeat;

        /// <summary>그 반의 확정 세계가 끝난 순간의 해시. 두 기기가 같은 판을 봤는지 견준다.</summary>
        public uint EndHash(int half)
        {
            return _endHash[half];
        }

        public float DrawX(int cat)
        {
            return _fromX[cat] + (_shown.World.GetCat(cat).X - _fromX[cat]) * _blend + _offX[cat];
        }

        public float DrawY(int cat)
        {
            return _fromY[cat] + (_shown.World.GetCat(cat).Y - _fromY[cat]) * _blend + _offY[cat];
        }

        /// <summary>졸음과 한눈팔기는 확정 세계의 두뇌에서 읽는다: 몇 프레임 늦지만 되감기에 깜빡이지 않아, 그 가장자리의 소리가 한 번만 난다.</summary>
        public bool IsDozing(int cat)
        {
            return _confirmed.Runner.BrainOf(cat) is BlockerBrain brain && brain.Dozing;
        }

        public bool IsGazing(int cat)
        {
            return _confirmed.Runner.BrainOf(cat) is BrainBase brain && brain.Gazing;
        }

        /// <summary>
        /// 내 고양이가 미리 보인 시동 중인가: 누른 프레임부터 진짜 시동 (입력 지연 D 프레임 뒤) 까지. 보기만 한다 (세계는 아직 서 있는 고양이다).
        /// </summary>
        public bool IsStarting(int cat)
        {
            return _isStarting && cat == PlayerCat;
        }

        /// <summary>새 경기를 시작한다. now 는 이 기기의 단조 시계 (초) 이고 Tick 에 주는 것과 같은 시계다.</summary>
        public void Begin(double now)
        {
            _now = now;
            _half = 0;
            _session = null;
            _next = null;
            _alone = null;
            _isAlone = false;
            _isRivalGone = false;
            _isRivalNoticed = false;
            IsHandsOff = false;
            IsFolded = false;
            FoldReason = SessionOutcome.None;
            _hasFirst = false;
            _hasSecond = false;
            _first = default;
            _second = default;
            _playerWon = false;
            for (int i = 0; i < _tracks.Length; i++)
            {
                _tracks[i].Clear();
                _endHash[i] = 0u;
            }

            Arrange();
            if (!IsHost) Open(0);
            TurnStarted?.Invoke();
            Enter(MatchStage.Lineup);
        }

        /// <summary>이번 프레임에 밀치기 단추가 눌렸다. 한 프레임 안에 눌렀다 뗀 탭도 다음 Tick 의 입력에 한 번 든다.</summary>
        public void QueuePress()
        {
            if (IsWalking && !IsHandsOff) _pressQueued = true;
        }

        /// <summary>소품 단추가 눌렸다.</summary>
        public void QueueItem()
        {
            if (_stage == MatchStage.Run && !IsHandsOff) _itemQueued = true;
        }

        /// <summary>이모트 하나를 보낸다. 보낼 수 없는 구간이거나 앞의 것을 보낸 지 얼마 안 됐으면 (1 초에 하나) 보내지 않고 거짓이다.</summary>
        public bool SendEmote(EmoteKind emote)
        {
            return CanEmote && _link.Emotes.Send((int)emote);
        }

        /// <summary>경기에서 나간다. 남은 기기에 알린다 (링크는 닫지 않는다: 방의 것이다).</summary>
        public void Leave()
        {
            _session?.Leave();
            _next?.Leave();
            _next = null;
            _link.Flush();
            Release();
        }

        /// <summary>링크에서 귀를 뗀다. 링크는 방의 것이라 이 경기보다 오래 산다. 여러 번 불러도 된다.</summary>
        public void Release()
        {
            if (_isListening) _link.Emotes.Heard -= OnEmoteHeard;
            _isListening = false;
        }

        /// <summary>한 프레임. deltaTime 은 화면의 시간, now 는 이 기기의 단조 시계 (초), player 는 지금 손의 입력이다.</summary>
        public void Tick(float deltaTime, double now, SimInput player)
        {
            if (now < _now) now = _now;
            _now = now;
            _stageTime += deltaTime;
            _link.Pump(now);
            if (!IsFolded)
            {
                if (IsHandsOff) player = default;
                Drive(player);
                if (!IsFolded) Advance();
            }

            _link.Flush();
            Follow(deltaTime);
        }

        void ISessionSink.OnConfirmedFrame(int frame)
        {
            Note(_confirmed);
        }

        void ISessionSink.OnConfirmedEvent(in SimEvent e, int tick, int frame)
        {
            Record(e);
        }

        void ISessionSink.OnFeltEvent(in SimEvent e, int tick, int frame)
        {
            // 판정은 확정 세계가 끝났다고 내는 것이 아니라 방장의 결과가 온 뒤에 낸다 (ReleaseVerdict)
            if (EventLedger.IsVerdict(e.Type)) return;
            Feel(e);
        }

        void ISessionSink.OnRetractedEvent(in SimEvent e, int tick, int frame)
        {
            Retracted?.Invoke(e);
        }

        // 세션을 돌린다: 받은 것은 링크의 Pump 가 이미 넘겼다
        private void Drive(SimInput player)
        {
            PackedInput input = Hand(player);
            if (_next != null && _next.Phase == SessionPhase.Barrier) _next.Update(_now, input);

            // 손님은 방장의 시작 신호를 Pump 에서 받고, 방장은 위의 Update 에서 모두가 차린 것을 본다
            if (_next != null && _next.Phase == SessionPhase.Running) Promote();
            if (_next != null && _next.Phase == SessionPhase.Ended)
            {
                if (_next.Outcome != SessionOutcome.HostLost || _nextHalf == 0)
                {
                    Fold(_next.Outcome);
                    return;
                }

                // 후반을 기다리다 방장을 잃었다. 교대 카드가 끝나면 혼자 돈다.
                GoAlone();
                _next = null;
            }

            if (_isTurnOver) return;
            if (_alone != null)
            {
                RunAlone(input);
                return;
            }

            if (_session == null) return;
            if (_session.Phase == SessionPhase.Running)
            {
                Preview();
                _session.Update(_now, input);
                _pressQueued = false;
                _itemQueued = false;

                // 방장을 잃은 손님의 세션은 남의 자리를 스스로 AI 로 바꾸고 끝까지 간다: 그것은 상대가 나간 것이 아니다
                if (_session.IsSolo) GoAlone();
                else if (!_isRivalNoticed && _session.Log.AiFrom(RivalSeat) != InputLog.NoTakeOver) NoticeRivalGone();
            }

            // 받은 말이 턴을 끝냈을 수도 있다 (방장이 내 자리를 넘겼다, 어긋났다): 그때는 위의 갱신을 거치지 않고 여기로 온다
            if (_session.Phase != SessionPhase.Ended) return;
            SessionOutcome outcome = _session.Outcome;
            if (outcome == SessionOutcome.FinishedAlone) GoAlone();
            if (outcome == SessionOutcome.Finished || outcome == SessionOutcome.FinishedAlone) EndTurn(_session.Result);
            else Fold(outcome);
        }

        private PackedInput Hand(SimInput player)
        {
            if (_pressQueued) player.Shove = true;
            if (_itemQueued) player.ItemPress = true;
            return PackedInput.Pack(player);
        }

        // 내 누름의 시동을 누른 프레임에 보인다 (소리와 자세만). 밀치기가 설 수 없는 때의 누름에는 보이지 않는다.
        // 장부에 적어 두므로 D 프레임 뒤의 진짜 시동이 같은 소리를 또 내지 않는다.
        private void Preview()
        {
            // 같은 순간에 소품도 눌렀으면 세계는 소품을 먼저 쓴다 (밀치기가 서지 않을 수 있다): 보이지 않는다
            if (!_pressQueued || _itemQueued || _isStarting || _shown.IsStopped || !_shown.World.CanStartShove(PlayerCat)) return;
            CatBody me = _shown.World.GetCat(PlayerCat);
            _isStarting = true;
            _startingUntil = _session.Frame + _session.Setup.Delay + StartSlackFrames;
            _session.Preview(new SimEvent { Type = SimEventType.ShoveStart, Actor = PlayerCat, Target = NoCat, X = me.X, Y = me.Y });
        }

        // 구간을 넘긴다
        private void Advance()
        {
            switch (_stage)
            {
                case MatchStage.Lineup:
                case MatchStage.Swap:
                    if (_stageTime < StageSeconds() || _next != null) break;
                    int half = _stage == MatchStage.Lineup ? 0 : 1;
                    if (_isAlone) OpenAlone(half);
                    else if (IsHost) Open(half);
                    break;
                case MatchStage.Sweep:
                    // 프레임 0 의 순간까지 훑는다: 방장이 시작을 그만큼 뒤로 잡는다 (RollbackTuning.StartLeadSeconds)
                    double left = TurnEpoch - _now;
                    _stageTime = Math.Max(0f, _feel.SweepSeconds - (float)left);
                    if (left <= 0.0 || TurnFrame > 0) Enter(MatchStage.Prep);
                    break;
                case MatchStage.Prep:
                    // 한 번 달리기 시작하면 되감기가 준비로 되돌리지 않는다
                    if (_shown.World.Phase != TurnPhase.Prep) Enter(MatchStage.Run);
                    break;
                case MatchStage.HalfEnd:
                    if (_stageTime >= StageSeconds()) Enter(MatchStage.Swap);
                    break;
                case MatchStage.MatchEnd:
                    if (_stageTime < StageSeconds()) break;
                    Enter(MatchStage.Result);
                    MatchEnded?.Invoke();
                    break;
            }
        }

        // 시뮬레이션이 서 있는 구간의 길이. 다시 보기가 없어 끝난 순간에는 중계 한 줄을 읽을 만큼 더 머문다 (혼자 하는 경기와 같다).
        private float StageSeconds()
        {
            switch (_stage)
            {
                case MatchStage.Lineup:
                    return _feel.LineupSeconds;
                case MatchStage.Swap:
                    return _feel.SwapSeconds;
                case MatchStage.HalfEnd:
                    return _feel.HalfEndSeconds + _feel.EndLineSeconds;
                default:
                    return _feel.MatchEndSeconds + _feel.EndLineSeconds;
            }
        }

        // 그 반의 턴을 연다: 방장은 차림을 보내고, 손님은 방장이 열기를 기다린다
        private void Open(int half)
        {
            _nextHalf = half;
            _next = new RollbackSession(_link, _factory, _tuning, this);
            if (!IsHost)
            {
                _next.Join(_plan.TurnOf(half), _now);
                return;
            }

            bool isHere = !_isRivalGone && _link.IsConnected(_rival);
            if (!isHere) NoticeRivalGone();
            _plan.Fill(_setup, half, _first, isHere ? 0 : 1 << _rival);
            _guests[0] = _rival;
            _next.Host(_setup, _guests, isHere ? 1 : 0, _now);
        }

        // 방장이 없다. 남은 턴은 상대 자리까지 두뇌에 맡기고 이 기기에서만 돈다.
        private void OpenAlone(int half)
        {
            _plan.Fill(_setup, half, _first, 1 << _rival);
            _alone = (NetStep)_factory.Create(_setup);
            _aloneEpoch = _now + _feel.SweepSeconds;
            _session = null;
            _half = half;
            BeginTurn(_alone, _alone);
        }

        // 다음 턴의 프레임이 흐르기로 정해졌다: 그 턴의 세계로 넘어간다
        private void Promote()
        {
            _session = _next;
            _next = null;
            bool isNew = _nextHalf != _half;
            _half = _nextHalf;
            if (isNew)
            {
                BeginTurn((NetStep)_session.Predicted, (NetStep)_session.Confirmed);
                return;
            }

            // 전반은 대진 카드 때부터 같은 차림의 세계를 그리고 있었다
            Show((NetStep)_session.Predicted, (NetStep)_session.Confirmed);
            Enter(MatchStage.Sweep);
        }

        private void BeginTurn(NetStep shown, NetStep confirmed)
        {
            Show(shown, confirmed);
            TurnStarted?.Invoke();
            Enter(MatchStage.Sweep);
        }

        // 대진 카드 뒤에 그릴 세계: 전반의 차림 그대로다 (방장이 보낼 것과 같다)
        private void Arrange()
        {
            _plan.Fill(_setup, 0, default, 0);
            var step = (NetStep)_factory.Create(_setup);
            if (step == null) throw new InvalidOperationException("이 기기의 데이터로 차릴 수 없는 경기다");
            Show(step, step);
        }

        // 그릴 세계를 바꾼다. 턴마다의 것 (끝, 쥔 판정, 누름, 그리기의 빚, 가장자리) 을 처음으로 돌린다.
        private void Show(NetStep shown, NetStep confirmed)
        {
            _shown = shown;
            _confirmed = confirmed;
            _isTurnOver = false;
            _heldCount = 0;
            _pressQueued = false;
            _itemQueued = false;
            _highlights.BeginTurn(PlayerCat);
            Rest();
        }

        // 그리기를 세계의 지금 자리에 붙인다
        private void Rest()
        {
            _blend = 1f;
            _isStarting = false;
            _slow.Reset();
            _ready.Reset();
            World world = _shown.World;
            _lastTick = world.Tick;
            for (int i = 0; i < world.CatCount; i++)
            {
                CatBody cat = world.GetCat(i);
                _fromX[i] = cat.X;
                _fromY[i] = cat.Y;
                CatSnapshot last = world.Observe(i, 0);
                _lastX[i] = last.X;
                _lastY[i] = last.Y;
                _offX[i] = 0f;
                _offY[i] = 0f;
                _isSettled[i] = false;
            }
        }

        private void RunAlone(PackedInput input)
        {
            int me = PlayerCat;
            int due = (int)Math.Floor((_now - _aloneEpoch) * FramesPerSecond) - _alone.Frame;
            if (due > MaxAloneSteps)
            {
                _aloneEpoch += (due - MaxAloneSteps) / FramesPerSecond;
                due = MaxAloneSteps;
            }

            for (int i = 0; i < due && !_alone.IsDone; i++)
            {
                // 누름은 이 갱신이 만든 첫 프레임에만 든다 (세션과 같다)
                _hands[me] = i == 0 ? input : input.Predicted;
                _alone.Advance(_hands, 1 << me, 0);
                int count = _alone.EventCount;
                for (int k = 0; k < count; k++)
                {
                    SimEvent e = _alone.GetEvent(k);
                    if (!EventLedger.IsVerdict(e.Type)) Feel(e);
                    Record(e);
                }

                Note(_alone);
                _pressQueued = false;
                _itemQueued = false;
            }

            if (_alone.IsDone) EndTurn(_alone.Record);
        }

        // 확정 세계가 한 프레임을 지났다: 달린 길과 큰 장면을 적는다
        private void Note(NetStep step)
        {
            if (!step.Walked) return;
            World world = step.World;
            if (world.Phase != TurnPhase.Prep) _tracks[_half].Add(world.ClockTicks, world.Progress);
            _highlights.Observe(world, world.Tick);
        }

        private void Feel(in SimEvent e)
        {
            // 맞는 순간은 진짜 자리에서 보인다: 그 둘이 갚던 빚은 여기서 턴다 (튐은 맞는 효과에 묻힌다)
            if (e.Type == SimEventType.Hit)
            {
                Settle(e.Actor);
                Settle(e.Target);
            }

            FeelRaised?.Invoke(e);
        }

        private void Settle(int cat)
        {
            if (cat < 0 || cat >= World.MaxCats) return;
            _isSettled[cat] = true;
            _offX[cat] = 0f;
            _offY[cat] = 0f;
        }

        private void Record(in SimEvent e)
        {
            if (!EventLedger.IsVerdict(e.Type))
            {
                RecordRaised?.Invoke(e);
                return;
            }

            if (_heldCount < MaxHeld) _held[_heldCount++] = e;
        }

        // 턴이 끝난 것이 확정됐다: record 는 방장이 확정한 기록이다 (혼자 끝냈으면 이 기기의 것)
        private void EndTurn(TurnRecord record)
        {
            _endHash[_half] = _confirmed.Hash();
            if (IsHost && _session != null && _session.Log.AiFrom(RivalSeat) != InputLog.NoTakeOver)
            {
                // 상대가 나갔거나 끊겼다. 다음 턴은 부르지 않고 처음부터 두뇌에 맡긴다.
                _isRivalGone = true;
            }

            // 끝난 뒤에는 확정 세계를 그린다 (예측 세계와 같은 끝이다)
            _shown = _confirmed;
            Rest();
            _isTurnOver = true;
            if (_half == 0)
            {
                _first = record;
                _hasFirst = true;
            }
            else
            {
                _second = record;
                _hasSecond = true;
                bool firstWins = MatchRules.FirstTeamWinsOnline(_first, _second);
                _playerWon = firstWins == PlayerRunsFirst;
            }

            ReleaseVerdict();
            if (_half == 0)
            {
                Enter(MatchStage.HalfEnd);
                // 손님은 끝나자마자 다음 턴을 기다린다: 방장이 교대 카드 뒤에 연다
                if (!IsHost && !_isAlone) Open(1);
                return;
            }

            Enter(MatchStage.MatchEnd);
        }

        // 쥐고 있던 판정을 낸다: 느낌이 먼저, 기록이 다음 (혼자 하는 경기와 같은 차례)
        private void ReleaseVerdict()
        {
            for (int i = 0; i < _heldCount; i++)
            {
                SimEvent e = _held[i];
                FeelRaised?.Invoke(e);
                RecordRaised?.Invoke(e);
            }

            _heldCount = 0;
        }

        private void Fold(SessionOutcome reason)
        {
            IsFolded = true;
            FoldReason = reason;
            _session?.Leave();
            _next?.Leave();
            _next = null;
            Folded?.Invoke();
        }

        // 방장을 잃었다: 남은 경기는 이 기기에서 혼자 끝낸다
        private void GoAlone()
        {
            if (_isAlone) return;
            _isAlone = true;
            Noticed?.Invoke(MatchNotice.HostGone);
        }

        // 상대의 자리가 두뇌로 넘어갔다 (나갔거나, 끊겨 유예를 넘겼거나, 다음 턴을 열 때 없었다)
        private void NoticeRivalGone()
        {
            if (_isRivalNoticed) return;
            _isRivalNoticed = true;
            Noticed?.Invoke(MatchNotice.RivalGone);
        }

        // 1:1 에서 이모트를 보내는 남은 상대 하나다. 손이 바쁜 구간에 온 것은 보이지 않는다 (규칙을 지키는 기기는 그때 보내지 않는다).
        private void OnEmoteHeard(int peer, int emote)
        {
            if (peer == _rival && CanEmote) EmoteHeard?.Invoke((EmoteKind)emote);
        }

        // 그리기와 가장자리를 예측 세계에 맞춘다
        private void Follow(float deltaTime)
        {
            if (!IsWalking || _isTurnOver || IsFolded || (_alone == null && _session == null)) return;
            World world = _shown.World;
            int frame = TurnFrame;
            // 첫 걸음 전에는 견줄 기록이 없다
            bool canCompare = _lastTick > 0;
            int walked = world.Tick - _lastTick;
            _lastTick = world.Tick;
            float keep = (float)Math.Exp(-deltaTime / EaseSeconds);
            for (int i = 0; i < world.CatCount; i++)
            {
                CatBody cat = world.GetCat(i);
                CatSnapshot last = world.Observe(i, 0);
                if (canCompare && !_isSettled[i])
                {
                    // 지난 갱신에 본 틱의 자리가 달라졌으면 되감기가 고친 것이다. 그만큼을 빚으로 지고 조금씩 갚아, 튀지 않고 미끄러진다.
                    CatSnapshot same = walked > 0 ? world.Observe(i, walked) : last;
                    _offX[i] = (_offX[i] + _lastX[i] - same.X) * keep;
                    _offY[i] = (_offY[i] + _lastY[i] - same.Y) * keep;
                    if (_offX[i] * _offX[i] + _offY[i] * _offY[i] > JumpDistance * JumpDistance)
                    {
                        _offX[i] = 0f;
                        _offY[i] = 0f;
                    }
                }

                _isSettled[i] = false;
                _lastX[i] = last.X;
                _lastY[i] = last.Y;
                CatSnapshot from = world.Observe(i, 1);
                float dx = cat.X - from.X;
                float dy = cat.Y - from.Y;
                bool isJump = dx * dx + dy * dy > JumpDistance * JumpDistance;
                _fromX[i] = isJump ? cat.X : from.X;
                _fromY[i] = isJump ? cat.Y : from.Y;
            }

            // 화면 프레임과 60 Hz 의 프레임 사이: 멈춘 동안에는 그대로 두고, 늦춘 동안에는 다음 걸음까지 모인 몫이다
            if (!_shown.IsStopped)
            {
                double part = (_now - TurnEpoch) * FramesPerSecond - frame;
                part = part < 0.0 ? 0.0 : (part > 1.0 ? 1.0 : part);
                if (_shown.IsSlow) part = (_shown.SlowSum + part * _shown.SlowPercent) / Percent;
                _blend = part > 1.0 ? 1f : (float)part;
            }

            CatBody me = world.GetCat(PlayerCat);
            if (_isStarting && (me.State != CatState.Free || frame > _startingUntil)) _isStarting = false;
            int window = _tuning.Window < 1 ? 1 : _tuning.Window;
            _ready.Follow(me.State == CatState.Charge && me.HoldTime >= world.Tuning.ChargeMinHold, frame, window);
            _slow.Follow(_shown.IsSlow, _shown.SlowUsed, _confirmed.SlowUsed, _confirmed.Frame, frame, window);
        }

        private void Enter(MatchStage stage)
        {
            _stage = stage;
            _stageTime = 0f;
            StageChanged?.Invoke();
        }
    }
}
