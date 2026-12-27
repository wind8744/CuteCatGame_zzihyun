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
    /// 사람은 2–4명이다 (M2 D4). 같은 편의 사람이 달리는 턴에는 내가 판에 없다 (PlayerCat 이 MatchSeat.Absent): 세션에는 쉬는 손님으로 들어 같은 판을 본다.
    /// 대진 카드에서는 사람마다 가져갈 소품을 고른다 (PickLine). 방장이 그 표를 보고 차림을 정해 턴을 열고, 그 차림만이 판의 진실이다.
    /// 턴이 끝나면 확정된 입력 (NetTape) 으로 가장 큰 장면을 함께 다시 본다: 고르는 눈이 모든 기기에서 같아 (내 고양이를 더 쳐주지 않는다) 같은 장면이다.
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

        // 다시 볼 장면의 앞까지는 끝난 순간을 보는 시간의 이만큼 안에 돌려 둔다 (혼자 하는 경기와 같다)
        private const float PrepareShare = 0.8f;

        // 함께 보는 장면은 모든 기기에서 같아야 한다: 내 고양이가 낀 사건을 더 쳐주지 않는다
        private const float SharedScale = 1f;

        private readonly OnlinePlan _plan;
        private readonly NetLink _link;
        private readonly RollbackTuning _tuning;
        private readonly NetStepFactory _factory;
        private readonly FeelSettingsAsset _feel;
        private readonly FeelTuning _feelTuning = new FeelTuning();
        private readonly int _myPlace;
        private readonly int _myTeam;

        // 나 말고 이 경기의 사람들 (기기 번호와 방의 자리). 차례는 방의 자리 차례다.
        private readonly int[] _others = new int[OnlinePlan.PlaceCount - 1];
        private readonly int[] _otherPlaces = new int[OnlinePlan.PlaceCount - 1];
        private readonly int _otherCount;

        // 고르기 화면에 보일 상대: 상대 편의 첫 사람. 상대 편이 모두 AI 면 (협동) 없다.
        private readonly int _rivalPlace;
        private readonly int _rivalMatePlace;
        private readonly int _allyPlace;
        private readonly TurnSetup _setup = new TurnSetup();

        // 지금 턴의 차림. 다시 보기가 같은 차림으로 세계를 새로 차린다 (_setup 은 다음 턴을 열 때 다시 쓴다).
        private readonly TurnSetup _turnSetup = new TurnSetup();
        private readonly int[] _guests = new int[OnlinePlan.PlaceCount - 1];
        private readonly RunTrack[] _tracks = new RunTrack[OnlinePlan.TeamCount];
        private readonly uint[] _endHash = new uint[OnlinePlan.TeamCount];
        private readonly HighlightWatch _highlights;
        private readonly Highlight[] _moments = new Highlight[OnlinePlan.TeamCount];
        private readonly uint[] _replayHash = new uint[OnlinePlan.TeamCount];
        private readonly NetTape _tape;
        private readonly NetReel _reel;
        private readonly ReplayScene _replay;
        private readonly int _prepTicks;
        private readonly bool _hasPicks;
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

        // 자리를 비운 사람들 (기기 번호의 비트): 방장이 다음 턴을 열 때 부르지 않는다. 알린 사람들 (방의 자리의 비트), 마지막으로 알린 사람의 자리.
        private int _goneMask;
        private bool _hasLeft;

        // 마지막 턴이 끝난 순간 나 말고 사람이 남아 있었는가
        private bool _endedTogether;
        private int _noticedMask;
        private int _gonePlace = OnlinePlan.NoPlace;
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
        private bool _hasReplay;

        // 소품 고르기 (대진 카드): 열려 있는가, 내가 잠갔는가, 상대가 잠갔다고 들었는가, 닫힌 때 (구간의 시간), 화면에 보일 상대의 소품
        private bool _isPickOpen;
        private bool _isPickMine;
        private bool _isMyPickLocked;
        private bool _isRivalPickLocked;
        private float _pickClosedAt;
        private ItemKind _rivalItem;
        private ItemKind _rivalMateItem;
        private bool _isAllyPickLocked;
        private ItemKind _allyItem;

        public OnlineDirector(OnlineTicket ticket, SimConfig config, FeelSettingsAsset feel)
        {
            if (ticket == null) throw new ArgumentNullException(nameof(ticket));
            if (config == null) throw new ArgumentNullException(nameof(config));
            _feel = feel != null ? feel : throw new ArgumentNullException(nameof(feel));
            _plan = ticket.Plan;
            _link = ticket.Link;
            _tuning = ticket.Tuning;
            _myPlace = _plan.PlaceOf(_link.LocalId);
            if (_myPlace == OnlinePlan.NoPlace) throw new ArgumentException("이 기기의 사람이 경기에 없다", nameof(ticket));
            _myTeam = OnlinePlan.TeamOfPlace(_myPlace);
            _rivalPlace = OnlinePlan.NoPlace;
            _rivalMatePlace = OnlinePlan.NoPlace;
            _allyPlace = OnlinePlan.NoPlace;
            _hasPicks = true;
            for (int place = 0; place < OnlinePlan.PlaceCount; place++)
            {
                if (!_plan.IsHuman(place)) continue;

                // 소품이 없는 경기 (방이 그렇게 정했다) 에는 고를 것이 없다
                if (_plan.Item(place) == ItemKind.None) _hasPicks = false;
                if (place == _myPlace) continue;
                _others[_otherCount] = _plan.Owner(place);
                _otherPlaces[_otherCount++] = place;
                if (OnlinePlan.TeamOfPlace(place) == _myTeam) _allyPlace = place;
                else if (_rivalPlace == OnlinePlan.NoPlace) _rivalPlace = place;
                else _rivalMatePlace = place;
            }

            feel.CopyTo(_feelTuning);
            _factory = new NetStepFactory(config, _feelTuning);
            _highlights = new HighlightWatch(SharedScale);
            _prepTicks = SimTuning.Ticks(config.Tuning.PrepSeconds);
            _tape = new NetTape(_tuning.LogFrames);
            Arrange();
            _reel = new NetReel(_tape, _shown);
            _replay = new ReplayScene(this, _reel, feel);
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

        /// <summary>
        /// 사람에게 일이 생겼다: 누군가의 자리를 AI 가 이어받았다 (사람마다 한 번. 누구인지는 GoneCat), 방장을 잃어 혼자 끝낸다 (경기마다 한 번).
        /// </summary>
        public event Action<MatchNotice> Noticed;

        /// <summary>다른 사람이 이모트를 보냈다: (그 사람이 앉은 방의 자리, 이모트). 보낼 수 없는 구간 (달리는 동안) 에 온 것은 알리지 않는다.</summary>
        public event Action<int, EmoteKind> EmoteHeard;

        /// <summary>소품 고르기의 모습이 바뀌었다: 내가 고른 것, 나와 남들의 잠금, 닫힘과 드러난 상대의 소품.</summary>
        public event Action PicksChanged;

        public World World => _shown.World;
        public World Confirmed => _confirmed.World;
        public MatchStage Stage => _stage;

        /// <summary>온라인에는 넘기기가 없다: 카드와 훑기의 길이는 모든 기기가 같아야 한다.</summary>
        public bool CanSkip => false;

        /// <summary>
        /// 이모트는 손이 쉬는 구간의 것이다: 대진 카드, 전반의 끝과 다시 보기와 교대 카드, 경기의 끝과 결과 (M2 §3.7). 훑기와 준비와 달리는 동안에는 없다.
        /// 이번 턴을 쉬는 사람 (IsResting) 은 손이 내내 쉰다: 준비와 달리는 동안에도 응원을 보낸다 (M2 S7b). 판의 입력과는 다른 길이라 결과에 닿지 않는다.
        /// 받을 사람이 없으면 없다: 남은 사람이 모두 자리를 비웠거나 끊겼거나, 방장을 잃어 혼자 끝내는 경기다.
        /// </summary>
        public bool CanEmote => !IsFolded && _stage != MatchStage.Sweep && (!IsWalking || IsResting) && HasCompany;

        /// <summary>이번 턴에 내가 판에 없는가: 같은 편의 다른 사람이 달리는 턴이다.</summary>
        public bool IsResting => PlayerCat == MatchSeat.Absent;

        /// <summary>이 경기에서 우리가 달리는 턴에 내가 쉬는가 (이 판에 달리는 사람은 같은 편의 다른 사람이다).</summary>
        public bool RestsOnRun => _plan.Runner(_myTeam) != _myPlace;

        /// <summary>
        /// 남을 기다리느라 서 있는가: 달리는 중에 남의 입력이 오지 않거나 (IsStalled), 카드의 시간이 다 됐는데 턴이 아직 열리지 않았다.
        /// 짧은 것까지 그대로 참이다: 얼마나 이어져야 화면에 알릴지는 듣는 쪽이 정한다.
        /// </summary>
        public bool IsWaiting => !IsFolded && (IsStalled || (IsCard && _alone == null && !_isPickOpen && _stageTime > OpenAt()));

        /// <summary>참이면 내 손을 빈 입력으로 본다 (나가기 창이 떠 있는 동안). 경기는 멈추지 않는다.</summary>
        public bool IsHandsOff { get; set; }

        public int Half => _half;
        public bool PlayerRunsFirst => _plan.FirstTeam == _myTeam;
        public bool PlayerRuns => _plan.RunningTeam(_half) == _myTeam;

        /// <summary>판 위의 내 자리. 같은 편의 다른 사람이 달리는 턴에는 판에 없다 (MatchSeat.Absent).</summary>
        public int PlayerCat
        {
            get
            {
                int seat = _plan.SeatOf(_plan.RunningTeam(_half), _myPlace);
                return seat == OnlinePlan.NoSeat ? MatchSeat.Absent : seat;
            }
        }

        /// <summary>내가 판에 없으면 우리 편의 달리는 고양이를 본다.</summary>
        public int FocusCat
        {
            get
            {
                int seat = PlayerCat;
                return seat >= 0 ? seat : OnlinePlan.RunnerSeat;
            }
        }

        /// <summary>세계에서는 달리는 쪽이 늘 팀 0 이다.</summary>
        public int PlayerTeam => PlayerRuns ? 0 : 1;

        /// <summary>함께 막는 AI 짝꿍. 내가 막지 않는 턴이거나 함께 막는 쪽이 사람이면 없다 (사람은 지키러 가는 자리를 알리지 않는다).</summary>
        public int PartnerCat
        {
            get
            {
                int runs = _plan.RunningTeam(_half);
                if (runs == _myTeam) return NoCat;
                int seat = _plan.SeatOf(runs, _myPlace ^ 1);
                return _plan.IsHuman(_myPlace ^ 1) ? NoCat : seat;
            }
        }

        public float PartnerPostX => PartnerCat >= 0 && _shown.Runner.BrainOf(PartnerCat) is BlockerBrain brain ? brain.PostX : 0f;
        public float PartnerPostY => PartnerCat >= 0 && _shown.Runner.BrainOf(PartnerCat) is BlockerBrain brain ? brain.PostY : 0f;
        public float StageTime => _stageTime;
        /// <summary>카드가 저절로 넘어가기까지 남은 몫. 대진 카드에서는 고르는 시간이고, 모두 골라 닫히면 0 이다.</summary>
        public float CardLeft => IsCard && (_stage == MatchStage.Swap || _isPickOpen || !_hasPicks) ? Math.Max(0f, 1f - _stageTime / StageSeconds()) : 0f;
        public bool HitStopActive => IsWalking && _shown.IsStopped;

        /// <summary>화면이 느끼는 슬로모션. 예측이 걸었다 물려도 켜짐과 꺼짐이 한 번씩이다 (SlowLatch).</summary>
        public bool IsSlow => _slow.IsOn;

        public float TimeScale => _stage == MatchStage.Run && _slow.IsOn ? _feel.SlowScale : 1f;

        /// <summary>내 고양이의 기 모음이 준비됐는가. 되감기에 깜빡여도 한 번만 켜진다 (EdgeLatch).</summary>
        public bool IsChargeReady => _ready.IsOn;

        public Highlight BestMoment => _highlights.Best;

        /// <summary>함께 보는 다시 보기. 볼 만한 장면이 있던 턴의 끝에만 Replay 구간이 온다.</summary>
        public ReplayScene Replay => _replay;

        public bool IsTurnOver => _isTurnOver;
        public bool HasFirstRecord => _hasFirst;
        public bool HasSecondRecord => _hasSecond;
        public TurnRecord FirstRecord => _first;
        public TurnRecord SecondRecord => _second;
        public bool PlayerWon => _playerWon;
        public ItemKind PlayerItem => _plan.Item(_myPlace);
        public RunTrack PlayerTrack => _tracks[PlayerRunsFirst ? 0 : 1];
        public RunTrack EnemyTrack => _tracks[PlayerRunsFirst ? 1 : 0];
        public float GhostProgress => _half == 0 ? 0f : _tracks[0].At(_shown.World.ClockTicks);
        public float DrawLag => (1f - _blend) * SimTuning.Dt;

        /// <summary>이 경기의 조건.</summary>
        public OnlinePlan Plan => _plan;

        /// <summary>내가 앉은 방의 자리와 내 팀 (OnlinePlan).</summary>
        public int MyPlace => _myPlace;
        public int MyTeam => _myTeam;

        /// <summary>이긴 팀 (OnlinePlan 의 팀 번호). 후반의 기록이 정해진 뒤에만 뜻이 있다. 방장의 것이 방의 진실이 된다.</summary>
        public int WinnerTeam => _playerWon ? _myTeam : 1 - _myTeam;

        /// <summary>지금 턴의 세션 (시험과 개발용 표시가 본다). 턴을 열기 전과 혼자 도는 턴에는 null 이다.</summary>
        public RollbackSession Session => _session;

        /// <summary>접었는가, 그 까닭.</summary>
        public bool IsFolded { get; private set; }
        public SessionOutcome FoldReason { get; private set; }

        /// <summary>방장과 끊겨 혼자 끝내는 경기인가. 결과는 이 기기만의 것이다.</summary>
        public bool IsAlone => _isAlone;

        /// <summary>상대 편의 사람이 자리를 비워 AI 가 이어받았는가.</summary>
        public bool IsRivalGone => (_noticedMask & TeamMask(1 - _myTeam)) != 0;

        /// <summary>같은 편의 다른 사람이 자리를 비워 AI 가 이어받았는가.</summary>
        public bool IsAllyGone => (_noticedMask & TeamMask(_myTeam)) != 0;

        /// <summary>마지막으로 자리를 비운 사람이 같은 편인가 (GoneCat 이 가리키는 사람).</summary>
        public bool IsGoneAlly => _gonePlace != OnlinePlan.NoPlace && OnlinePlan.TeamOfPlace(_gonePlace) == _myTeam;

        /// <summary>누구든 다른 사람이 자리를 비워 AI 가 이어받았는가.</summary>
        public bool IsAnyoneGone => _noticedMask != 0;

        /// <summary>
        /// 마지막으로 자리를 비운 사람이 이번 턴에 섰을 판 위의 자리 (지금은 AI 가 맡았다). 아무도 비우지 않았거나 그 자리가 이번 턴의 판에 없으면 −1 이다.
        /// </summary>
        public int GoneCat => _gonePlace == OnlinePlan.NoPlace ? NoCat : _plan.SeatOf(_plan.RunningTeam(_half), _gonePlace);

        /// <summary>남의 입력을 기다리느라 판이 서 있는가.</summary>
        public bool IsStalled => _session != null && _session.Phase == SessionPhase.Running && _session.IsStalled;

        /// <summary>대진 카드에서 소품을 고르는 중인가. 모두 골랐거나 시간이 다 되면 닫힌다.</summary>
        public bool IsPicking => _isPickOpen && !IsFolded;

        /// <summary>내가 다 골랐다고 잠갔는가, 상대 편의 사람들이 모두 잠갔다고 들었는가 (자리를 비운 사람은 잠근 것으로 친다. 상대 편에 사람이 없으면 참이다).</summary>
        public bool IsPickLocked => _isMyPickLocked;
        public bool IsRivalPickLocked => _isRivalPickLocked;

        /// <summary>상대 편에 사람이 있는가 (없으면 협동이다).</summary>
        public bool HasRival => _rivalPlace != OnlinePlan.NoPlace;

        /// <summary>같은 편의 다른 사람이 잠갔다고 들었는가 (자리를 비웠으면 잠근 것으로 친다). 그런 사람이 없으면 거짓이다.</summary>
        public bool IsAllyPickLocked => _isAllyPickLocked;

        /// <summary>같은 편의 다른 사람이 지금 고른 소품. 같은 편의 것은 가리지 않는다. 그 자리가 AI 면 None 이다.</summary>
        public ItemKind AllyItem => _allyItem;

        /// <summary>상대 편의 둘째 사람이 가져갈 소품 (2:2). RivalItem 처럼 닫힐 때까지 None 이다.</summary>
        public ItemKind RivalMateItem => _rivalMateItem;

        /// <summary>
        /// 상대 (상대 편의 첫 사람) 가 가져갈 소품. 고르는 동안에는 None 이다 (가려 둔다): 먼저 보이면 늦게 고르는 쪽이 받아칠 수 있다. 닫히면 드러난다.
        /// 상대 편이 모두 AI 면 (협동) 늘 None 이다.
        /// </summary>
        public ItemKind RivalItem => _rivalItem;

        /// <summary>
        /// 이 경기에 나 말고 사람이 지금 하나라도 남아 있는가 (이모트를 받을 사람). 혼자 끝내는 중이면 거짓이다. 읽기만 한다.
        /// </summary>
        public bool HasCompany
        {
            get
            {
                if (_isAlone) return false;
                for (int i = 0; i < _otherCount; i++)
                {
                    if (IsHere(i)) return true;
                }

                return false;
            }
        }

        /// <summary>
        /// 마지막 턴이 끝난 순간 나 말고 사람이 하나라도 남아 있었는가 (끝까지 함께한 사람). 그때 굳는다: 그 뒤 결과 카드가 뜨기 전에 (끝난 순간, 다시 보기)
        /// 나간 사람도 끝까지 함께한 사람이다. 방장은 이것으로 그 판을 세는지 정한다: 없었으면 그 판은 이 기기만의 것이다.
        /// </summary>
        public bool EndedTogether => _endedTogether;

        private bool IsHost => _link.IsHost;
        private bool IsWalking => _stage == MatchStage.Prep || _stage == MatchStage.Run;
        private bool IsCard => _stage == MatchStage.Lineup || _stage == MatchStage.Swap;
        private double TurnEpoch => _alone != null ? _aloneEpoch : _session.Epoch;
        private int TurnFrame => _alone != null ? _alone.Frame : _session.Frame;

        /// <summary>그 반의 확정 세계가 끝난 순간의 해시. 두 기기가 같은 판을 봤는지 견준다.</summary>
        public uint EndHash(int half)
        {
            return _endHash[half];
        }

        /// <summary>그 반의 끝에 함께 본 장면. 볼 만한 것이 없어 지나갔으면 점수가 0 이다.</summary>
        public Highlight Moment(int half)
        {
            return _moments[half];
        }

        /// <summary>그 반의 다시 보기가 끝난 순간, 되살린 세계의 해시 (다 보지 못했으면 0). 두 기기가 같은 장면을 봤는지 견준다.</summary>
        public uint ReplayHash(int half)
        {
            return _replayHash[half];
        }

        /// <summary>
        /// 시험이 본다: 적어 둔 입력을 끝까지 돌린 세계의 해시. 그 반의 EndHash 와 같아야 테이프가 확정 세계를 그대로 되살린 것이다.
        /// 다시 보기를 본 턴이면 그 다시 보기가 멈춘 자리에서 이어 돌린다 (본 장면이 확정 세계의 길 위에 있었다는 것까지 본다).
        /// 보지 않은 턴이면 같은 차림의 새 세계에서 처음부터 돌린다. 테이프가 온전하지 않으면 0 이다.
        /// 턴이 끝난 뒤 (다시 보기가 있으면 그것도 끝난 뒤), 다음 턴이 시작하기 전에만 부른다.
        /// </summary>
        internal uint ReelEndHash()
        {
            if (!_tape.IsWhole) return 0u;
            if (_moments[_half].Score <= 0f)
            {
                var step = (NetStep)_factory.Create(_turnSetup);
                if (step == null) return 0u;
                _reel.Load(step);
            }

            _reel.Finish();
            return _reel.Hash();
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
            _hasLeft = false;
            _endedTogether = false;
            _goneMask = 0;
            _noticedMask = 0;
            _gonePlace = OnlinePlan.NoPlace;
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
                _replayHash[i] = 0u;
                _moments[i] = default;
            }

            Arrange();
            BeginPicks();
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

        /// <summary>대진 카드에서 가져갈 소품을 고른다. 잠그기 전에는 바꿀 수 있다. 고르는 중이 아니거나 잠근 뒤면 거짓이다.</summary>
        public bool PickItem(ItemKind kind)
        {
            if (!IsPicking || !_link.Picks.Choose(kind)) return false;
            if (_plan.Item(_myPlace) == kind) return true;
            _plan.SetItem(_myPlace, kind);
            PicksChanged?.Invoke();
            return true;
        }

        /// <summary>다 골랐다고 잠근다. 되돌릴 수 없다. 모두 잠그면 시간을 기다리지 않고 넘어간다.</summary>
        public bool LockPick()
        {
            if (!IsPicking || !_link.Picks.Lock()) return false;
            _isMyPickLocked = true;
            PicksChanged?.Invoke();
            return true;
        }

        /// <summary>경기에서 나간다. 남은 기기에 알린다 (링크는 닫지 않는다: 방의 것이다).</summary>
        public void Leave()
        {
            // 나간 뒤에는 세션을 더 돌리지 않는다: 씬이 내려가는 사이의 갱신이 "나간" 세션을 접힌 것으로 읽어 접힘 창을 띄우지 않는다
            _hasLeft = true;

            // 턴이 열리기 전에는 알릴 세션이 없다: 고르기의 줄로 알린다
            if (_isPickMine && _session == null) _link.Picks.Leave();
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
            EndPicks();
        }

        /// <summary>한 프레임. deltaTime 은 화면의 시간, now 는 이 기기의 단조 시계 (초), player 는 지금 손의 입력이다.</summary>
        public void Tick(float deltaTime, double now, SimInput player)
        {
            if (now < _now) now = _now;
            _now = now;
            _stageTime += deltaTime;
            _link.Pump(now);
            if (IsHost) NoteGone();
            if (!IsFolded && !_hasLeft)
            {
                if (IsHandsOff) player = default;
                Drive(player);
                if (!IsFolded) Advance(deltaTime);
            }

            _link.Flush();
            Follow(deltaTime);
        }

        void ISessionSink.OnConfirmedFrame(int frame)
        {
            // 다시 보기의 테이프는 확정된 프레임에서만 적는다 (예측 세계의 입력은 틀렸을 수 있다)
            if (_session != null) _tape.Add(_session.Log, frame, _confirmed.Walked);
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

                // 방장을 잃은 손님의 세션은 남의 자리를 스스로 AI 로 바꾸고 끝까지 간다: 그것은 남이 나간 것이 아니다
                if (_session.IsSolo) GoAlone();
                else NoticeTakenOver();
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
            int seat = PlayerCat;
            if (seat < 0 || !_pressQueued || _itemQueued || _isStarting || _shown.IsStopped || !_shown.World.CanStartShove(seat)) return;
            CatBody me = _shown.World.GetCat(seat);
            _isStarting = true;
            _startingUntil = _session.Frame + _session.Setup.Delay + StartSlackFrames;
            _session.Preview(new SimEvent { Type = SimEventType.ShoveStart, Actor = seat, Target = NoCat, X = me.X, Y = me.Y });
        }

        // 구간을 넘긴다
        private void Advance(float deltaTime)
        {
            switch (_stage)
            {
                case MatchStage.Lineup:
                    if (_isPickMine) WatchPicks();
                    if (IsFolded || _isPickOpen || _next != null || _stageTime < OpenAt()) break;
                    if (IsHost) Open(0);
                    break;
                case MatchStage.Swap:
                    if (_stageTime < OpenAt() || _next != null) break;
                    if (_isAlone) OpenAlone(1);
                    else if (IsHost) Open(1);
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
                case MatchStage.MatchEnd:
                    // 끝난 순간을 보는 동안 다시 볼 장면의 앞까지 조금씩 돌려 둔다
                    if (_hasReplay && !_replay.IsReady) _replay.Prepare(_stageTime / (StageSeconds() * PrepareShare));
                    if (_stageTime < StageSeconds()) break;
                    if (!_hasReplay)
                    {
                        LeaveEnd();
                        break;
                    }

                    _hasReplay = false;
                    _replay.Prepare(1f);
                    Enter(MatchStage.Replay);
                    break;
                case MatchStage.Replay:
                    // 넘기기가 없다: 모든 기기가 같은 길이를 본다
                    _replay.Advance(deltaTime);
                    if (!_replay.IsDone) break;
                    _replayHash[_half] = _reel.Hash();
                    LeaveEnd();
                    break;
            }
        }

        // 끝난 순간 (과 다시 보기) 을 다 봤다: 전반이면 교대 카드, 후반이면 결과다
        private void LeaveEnd()
        {
            if (_half == 0)
            {
                Enter(MatchStage.Swap);
                return;
            }

            Enter(MatchStage.Result);
            MatchEnded?.Invoke();
        }

        // 시뮬레이션이 서 있는 구간의 길이. 다시 보기가 없으면 끝난 순간에 중계 한 줄을 읽을 만큼 더 머문다 (혼자 하는 경기와 같다).
        private float StageSeconds()
        {
            switch (_stage)
            {
                case MatchStage.Lineup:
                    return _hasPicks ? _feel.ItemLineupSeconds : _feel.LineupSeconds;
                case MatchStage.Swap:
                    return _feel.SwapSeconds;
                case MatchStage.HalfEnd:
                    return _feel.HalfEndSeconds + (_hasReplay ? 0f : _feel.EndLineSeconds);
                default:
                    return _feel.MatchEndSeconds + (_hasReplay ? 0f : _feel.EndLineSeconds);
            }
        }

        // 카드에서 턴을 여는 때 (구간의 시간). 고르는 대진 카드는 닫힌 뒤 서로의 소품을 보는 박자를 두고 연다.
        private float OpenAt()
        {
            return _stage == MatchStage.Lineup && _hasPicks ? _pickClosedAt + _feel.PickRevealSeconds : StageSeconds();
        }

        // 고르기를 연다: 내 처음 것은 방이 정해 준 소품이다
        private void BeginPicks()
        {
            _isPickOpen = _hasPicks;
            _isMyPickLocked = false;
            _isRivalPickLocked = false;
            _isAllyPickLocked = false;
            _pickClosedAt = 0f;
            _rivalItem = ItemKind.None;
            _rivalMateItem = ItemKind.None;
            _allyItem = _hasPicks && _allyPlace != OnlinePlan.NoPlace ? _plan.Item(_allyPlace) : ItemKind.None;
            if (!_hasPicks) return;
            _isPickMine = true;
            _link.Picks.Begin(_plan.TurnOf(0), _plan.Item(_myPlace));
        }

        // 링크의 줄을 닫는다. 링크는 이 경기보다 오래 산다: 내가 연 것만 닫는다.
        private void EndPicks()
        {
            if (_isPickMine) _link.Picks.End();
            _isPickMine = false;
            _isPickOpen = false;
        }

        // 대진 카드 동안 프레임마다 (턴이 시작할 때까지): 줄의 되풀이, 나간 사람, 내 기한, 남들의 상태, 닫을 때
        private void WatchPicks()
        {
            PickLine picks = _link.Picks;
            picks.Update();
            if (!IsHost && picks.State(_link.HostId) == PickState.Gone)
            {
                // 방장이 턴을 열기 전에 나갔다: 열어 줄 사람이 없다
                Fold(SessionOutcome.HostLost);
                return;
            }

            // 턴을 열기 전에 나간 사람의 자리는 처음부터 두뇌가 맡는다 (Open). 나갔거나 끊긴 사람은 기다리지 않는다.
            bool isEveryoneLocked = true;
            bool isRivalLocked = true;
            bool isAllyLocked = _allyPlace != OnlinePlan.NoPlace;
            for (int i = 0; i < _otherCount; i++)
            {
                PickState state = picks.State(_others[i]);
                if (IsHost && state == PickState.Gone) _goneMask |= 1 << _others[i];
                if (state >= PickState.Locked || !IsHere(i)) continue;
                isEveryoneLocked = false;
                if (_otherPlaces[i] == _allyPlace) isAllyLocked = false;
                else isRivalLocked = false;
            }

            if (!_isPickOpen) return;

            // 시간이 다 되면 지금 골라 둔 것으로 간다. 기기마다 제 시계로 잠근다.
            if (!_isMyPickLocked && _stageTime >= _feel.ItemLineupSeconds) LockPick();

            // 같은 편의 것은 고르는 동안에도 보인다 (들은 것이 없으면 방이 정해 준 그대로다)
            ItemKind allyItem = _allyItem;
            if (_allyPlace != OnlinePlan.NoPlace && picks.State(_plan.Owner(_allyPlace)) != PickState.None) allyItem = picks.Pick(_plan.Owner(_allyPlace));
            if (isRivalLocked != _isRivalPickLocked || isAllyLocked != _isAllyPickLocked || allyItem != _allyItem)
            {
                _isRivalPickLocked = isRivalLocked;
                _isAllyPickLocked = isAllyLocked;
                _allyItem = allyItem;
                PicksChanged?.Invoke();
            }

            // 방장은 손님의 마지막 말이 닿을 틈을 두고 닫는다. 손님은 방장이 턴을 열었으면 (차림이 왔다) 더 기다리지 않는다.
            bool isLate = _stageTime >= _feel.ItemLineupSeconds + _feel.PickGraceSeconds;
            bool isOpened = !IsHost && _next != null && _next.Setup != null;
            if ((_isMyPickLocked && isEveryoneLocked) || isLate || isOpened) ClosePicks();
        }

        // 고르기가 닫혔다. 방장은 여기서 차림을 정한다: 그 뒤에 온 말은 읽지 않는다.
        private void ClosePicks()
        {
            _isPickOpen = false;
            _pickClosedAt = _stageTime;
            PickLine picks = _link.Picks;
            if (IsHost)
            {
                // 남의 것은 마지막으로 들은 것이다. 한 번도 못 들었으면 방이 정해 준 그대로다.
                for (int i = 0; i < _otherCount; i++)
                {
                    if (picks.State(_others[i]) != PickState.None) _plan.SetItem(_otherPlaces[i], picks.Pick(_others[i]));
                }

                if (_rivalPlace != OnlinePlan.NoPlace) _rivalItem = _plan.Item(_rivalPlace);
                if (_rivalMatePlace != OnlinePlan.NoPlace) _rivalMateItem = _plan.Item(_rivalMatePlace);
                if (_allyPlace != OnlinePlan.NoPlace) _allyItem = _plan.Item(_allyPlace);
            }
            else
            {
                // 손님이 보는 것은 잠근 것이다 (바뀌지 않는다). 못 들었으면 가린 채 두고 차림이 오면 안다.
                if (_rivalPlace != OnlinePlan.NoPlace && picks.State(_plan.Owner(_rivalPlace)) == PickState.Locked) _rivalItem = picks.Pick(_plan.Owner(_rivalPlace));
                if (_rivalMatePlace != OnlinePlan.NoPlace && picks.State(_plan.Owner(_rivalMatePlace)) == PickState.Locked)
                {
                    _rivalMateItem = picks.Pick(_plan.Owner(_rivalMatePlace));
                }
            }

            PicksChanged?.Invoke();
        }

        // 방장이 보낸 차림에서 판 위에 선 사람들의 소품을 받아 적는다: 그것이 판의 진실이다 (내 말이 늦게 닿았으면 내가 고른 것과 다를 수 있다).
        // 전반에 쉰 사람의 것은 후반의 차림에 실려 온다.
        private void Adopt(TurnSetup setup, int half)
        {
            if (!_hasPicks) return;
            if (_isPickOpen) ClosePicks();
            int runs = _plan.RunningTeam(half);
            ItemKind mine = _plan.Item(_myPlace);
            ItemKind rival = _rivalItem;
            ItemKind rivalMate = _rivalMateItem;
            ItemKind ally = _allyItem;
            for (int seat = 0; seat < OnlinePlan.SeatCount; seat++)
            {
                int place = _plan.PlaceAt(runs, seat);
                if (!_plan.IsHuman(place)) continue;
                _plan.SetItem(place, setup.Item(seat));

                // 이 차림에 선 사람의 것만 고친다: 이번 턴을 쉬는 사람의 것은 아직 실려 오지 않았다 (들은 것을 그대로 둔다)
                if (place == _rivalPlace) rival = setup.Item(seat);
                else if (place == _rivalMatePlace) rivalMate = setup.Item(seat);
                else if (place == _allyPlace) ally = setup.Item(seat);
            }

            bool isSame = mine == _plan.Item(_myPlace) && _rivalItem == rival && _rivalMateItem == rivalMate && _allyItem == ally;
            _rivalItem = rival;
            _rivalMateItem = rivalMate;
            _allyItem = ally;
            EndPicks();

            // 고르기의 화면은 대진 카드의 것이다: 후반의 차림이 고친 것은 판만 안다
            if (!isSame && half == 0) PicksChanged?.Invoke();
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

            // 여기 없는 사람은 부르지 않는다: 앉을 자리였으면 처음부터 두뇌가 맡는다. 쉬는 사람도 손님으로 부른다 (같은 판을 본다).
            int count = 0;
            for (int i = 0; i < _otherCount; i++)
            {
                if (IsHere(i)) _guests[count++] = _others[i];
                else _goneMask |= 1 << _others[i];
            }

            _plan.Fill(_setup, half, _first, _goneMask);
            NoticeEmpty(_setup, half);
            _next.Host(_setup, _guests, count, _now);
        }

        // 방장이 없다. 남은 턴은 남의 자리를 모두 두뇌에 맡기고 이 기기에서만 돈다.
        private void OpenAlone(int half)
        {
            _plan.Fill(_setup, half, _first, ~(1 << _link.LocalId));
            _alone = (NetStep)_factory.Create(_setup);
            _aloneEpoch = _now + _feel.SweepSeconds;
            _session = null;
            _half = half;
            _turnSetup.CopyFrom(_setup);
            BeginTurn(_alone, _alone);
        }

        // 다음 턴의 프레임이 흐르기로 정해졌다: 그 턴의 세계로 넘어간다
        private void Promote()
        {
            _session = _next;
            _next = null;
            bool isNew = _nextHalf != _half;
            _half = _nextHalf;
            _turnSetup.CopyFrom(_session.Setup);
            Adopt(_turnSetup, _half);
            if (!IsHost) NoticeEmpty(_turnSetup, _half);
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
            _hasReplay = false;
            _tape.Clear();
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
            // 내가 판에 없는 턴이면 손이 없다: 모두 두뇌다
            int me = PlayerCat;
            int mine = me >= 0 ? 1 << me : 0;
            int due = (int)Math.Floor((_now - _aloneEpoch) * FramesPerSecond) - _alone.Frame;
            if (due > MaxAloneSteps)
            {
                _aloneEpoch += (due - MaxAloneSteps) / FramesPerSecond;
                due = MaxAloneSteps;
            }

            for (int i = 0; i < due && !_alone.IsDone; i++)
            {
                // 누름은 이 갱신이 만든 첫 프레임에만 든다 (세션과 같다)
                if (me >= 0) _hands[me] = i == 0 ? input : input.Predicted;
                _alone.Advance(_hands, mine, 0);
                _tape.Add(_hands, mine, 0, _alone.Walked);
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
            if (IsHost && _session != null)
            {
                // 이 턴에서 빠진 사람 (나갔거나 끊겼다. 쉬는 사람도) 은 다음 턴에 부르지 않는다: 앉을 자리였으면 처음부터 두뇌에 맡긴다.
                for (int i = 0; i < _otherCount; i++)
                {
                    if (!_session.Has(_others[i])) _goneMask |= 1 << _others[i];
                }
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
                _endedTogether = HasCompany;
                bool firstWins = MatchRules.FirstTeamWinsOnline(_first, _second);
                _playerWon = firstWins == PlayerRunsFirst;
            }

            ReleaseVerdict();
            ArmReplay();
            if (_half == 0)
            {
                Enter(MatchStage.HalfEnd);
                // 손님은 끝나자마자 다음 턴을 기다린다: 방장이 교대 카드 뒤에 연다
                if (!IsHost && !_isAlone) Open(1);
                return;
            }

            Enter(MatchStage.MatchEnd);
        }

        // 볼 만한 장면이 있었으면 같은 차림의 새 세계에 다시 보기를 건다. 없으면 지금처럼 지나간다.
        private void ArmReplay()
        {
            Highlight best = _highlights.Best;
            _moments[_half] = default;
            _hasReplay = false;
            if (!_tape.IsWhole || best.Score < _feel.ReplayMinScore) return;
            var step = (NetStep)_factory.Create(_turnSetup);
            if (step == null) return;
            _reel.Load(step);
            _replay.Arm(best, _prepTicks);
            _moments[_half] = best;
            _hasReplay = true;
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
            if (_hasLeft) return;
            IsFolded = true;
            FoldReason = reason;
            _session?.Leave();
            _next?.Leave();
            _next = null;
            EndPicks();
            Folded?.Invoke();
        }

        // 방장을 잃었다: 남은 경기는 이 기기에서 혼자 끝낸다
        private void GoAlone()
        {
            if (_isAlone) return;
            _isAlone = true;
            Noticed?.Invoke(MatchNotice.HostGone);
        }

        // 달리는 동안 프레임마다: 판 위의 사람 자리가 두뇌로 넘어갔는가 (나갔거나, 끊겨 유예를 넘겼다)
        private void NoticeTakenOver()
        {
            int runs = _plan.RunningTeam(_half);
            InputLog log = _session.Log;
            for (int seat = 0; seat < OnlinePlan.SeatCount; seat++)
            {
                if (log.AiFrom(seat) == InputLog.NoTakeOver) continue;
                int place = _plan.PlaceAt(runs, seat);
                if (place != _myPlace && _plan.IsHuman(place)) NoticeGone(place);
            }
        }

        // 그 반의 차림이 사람의 자리를 처음부터 두뇌에 맡겼는가 (턴을 열 때 그 사람이 없었다)
        private void NoticeEmpty(TurnSetup setup, int half)
        {
            int runs = _plan.RunningTeam(half);
            for (int seat = 0; seat < OnlinePlan.SeatCount; seat++)
            {
                int place = _plan.PlaceAt(runs, seat);
                if (place != _myPlace && _plan.IsHuman(place) && setup.Owner(seat) == TurnSetup.NoOwner) NoticeGone(place);
            }
        }

        // 그 사람의 자리가 두뇌로 넘어갔다. 사람마다 한 번 알린다.
        private void NoticeGone(int place)
        {
            int bit = 1 << place;
            if ((_noticedMask & bit) != 0) return;
            _noticedMask |= bit;
            _gonePlace = place;
            Noticed?.Invoke(MatchNotice.RivalGone);
        }

        // 그 사람 (_others 의 번호) 이 아직 이 경기에 있는가. 손님은 남의 전송을 모른다: 방장과 이어져 있는 동안은 나갔다고 들은 사람만 뺀다.
        // 방장은 방 안의 기기만 부른다. 읽기만 한다: 빠진 번호는 NoteGone 이 적는다.
        private bool IsHere(int other)
        {
            int peer = _others[other];
            if ((_goneMask & (1 << peer)) != 0 || (_noticedMask & (1 << _otherPlaces[other])) != 0) return false;
            if (!IsHost) return _link.Picks.State(peer) != PickState.Gone && _link.IsConnected(_link.HostId);
            return _link.IsPeer(peer);
        }

        // 방장이 프레임마다 (링크가 받은 것을 넘긴 바로 뒤에): 방에서 빠진 번호를 적는다. 한 번 빠진 번호는 이 경기에서 돌아오지 않는다:
        // 그 번호를 물려받은 새 기기 (방에 받지 않은 채 이어져 있다) 를 부르지 않는다.
        private void NoteGone()
        {
            for (int i = 0; i < _otherCount; i++)
            {
                int peer = _others[i];
                if (!_link.IsPeer(peer)) _goneMask |= 1 << peer;
            }
        }

        // 그 팀의 자리들 (방의 자리의 비트)
        private static int TeamMask(int team)
        {
            int first = team * OnlinePlan.PlacesPerTeam;
            return (1 << first) | (1 << (first + 1));
        }

        // 이모트는 이 경기의 사람이 보낸 것만 듣는다. 손이 바쁜 구간에 온 것은 보이지 않는다 (규칙을 지키는 기기는 그때 보내지 않는다).
        // 이번 턴을 쉬는 사람의 응원은 달리는 동안에도 듣는다: 보이는 자리와 소리의 크기는 화면이 정한다 (뛰는 사람을 가리지 않게).
        private void OnEmoteHeard(int peer, int emote)
        {
            int place = peer == _link.LocalId ? OnlinePlan.NoPlace : _plan.PlaceOf(peer);
            if (place == OnlinePlan.NoPlace) return;
            bool isCheer = IsWalking && !IsFolded && _plan.SeatOf(_plan.RunningTeam(_half), place) == OnlinePlan.NoSeat;
            if (CanEmote || isCheer) EmoteHeard?.Invoke(place, (EmoteKind)emote);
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

            // 내가 판에 없는 턴에는 내 손의 것 (시동, 기 모음) 이 없다
            int seat = PlayerCat;
            CatBody me = seat >= 0 ? world.GetCat(seat) : null;
            if (_isStarting && (me == null || me.State != CatState.Free || frame > _startingUntil)) _isStarting = false;
            int window = _tuning.Window < 1 ? 1 : _tuning.Window;
            _ready.Follow(me != null && me.State == CatState.Charge && me.HoldTime >= world.Tuning.ChargeMinHold, frame, window);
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
