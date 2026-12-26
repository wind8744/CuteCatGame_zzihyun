using System;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 방 하나 (M2 §3.7): 링크의 방 층 위에서 자리, 털, AI 짝꿍, 코스, 준비, 시작, 시리즈의 판과 승수, 결과 뒤의 한 판 더를 맞춘다. 화면이 없다: 방 화면 (S6b) 이 이 창을 읽는다.
    /// <para>
    /// 방장이 진실을 쥔다. 손님은 청하고 (Ask), 방장이 규칙 (RoomRules) 으로 검사해 넣은 뒤 상태를 통째로 돌린다. 방장의 제 일도 같은 검사를 지난다.
    /// 상대가 보낸 값은 믿지 않는다: 모자란 메시지, 모르는 종류, 범위 밖의 값은 세고 (Stats) 버린다. 던지지 않는다.
    /// </para>
    /// <para>
    /// 쓰는 법: 열린 채널로 링크를 만들고 방을 만든다. 프레임마다 링크의 Pump(now) 뒤에 Tick(now) 를 부른다 (경기 중에는 감독이 링크를 돌리니 Tick 만 부른다).
    /// 방의 상태 (State) 는 메시지를 받는 대로 바뀌고, 알림 (Changed, Answered, MatchStarted, TurnedAway, Closed) 은 Tick 안에서만 난다 (스스로 나갈 때의 Closed 만 Leave 가 낸다):
    /// 받는 쪽이 그 자리에서 방의 일을 해도, 링크를 닫아도 된다. 방은 링크를 닫지 않는다 (만든 쪽이 닫는다).
    /// </para>
    /// <para>
    /// 멈춰 서지 않는다: 방장이 나가거나 오래 말이 없으면 손님의 방이 닫히고 (End 가 까닭), 손님이 나가거나 오래 말이 없으면 방장이 그 자리를 AI 로 돌린다.
    /// 엔진과 시계를 모르고 (시각은 Tick 의 인자), 턴이 도는 동안의 Tick 은 할당하지 않는다.
    /// </para>
    /// </summary>
    public sealed partial class Room : IRoomListener
    {
        /// <summary>
        /// 방 서비스에 청할 때 주는 앱의 규약 번호 (RoomRequest.Protocol). 링크와 세션의 선 모양이 달라지면 올린다: 번호가 다른 빌드는 채널이 열리기 전에
        /// 갈린다 (RoomFailure.VersionMismatch). 방 규약의 번호와 시뮬의 지문은 그 뒤에 방장이 인사에서 견준다 (RoomEnd.Version).
        /// </summary>
        public const uint RequestProtocol = 0x4D4B0002u;

        private const int MaxPeers = NetLimits.MaxPeers;
        private const int NoNumber = -1;

        // 한 번의 Tick 이 세는 시간의 상한 (초): 이 기기가 멎어 있던 시간으로 남을 잃은 것으로 보지 않는다
        private const double MaxTickSeconds = 0.25;

        private readonly NetLink _link;
        private readonly RoomSetup _setup;
        private readonly RoomLimits _limits;
        private readonly RoomRules _rules;
        private double _lastTick;
        private bool _hasTicked;

        // Tick 이 낼 알림
        private bool _changed;
        private bool _started;
        private bool _answered;
        private RoomAnswer _answer;
        private bool _canceled;
        private bool _turnedAway;
        private RoomEnd _awayReason;
        private int _awayBuild;
        private bool _closedRaised;

        /// <summary>
        /// 링크 위에 방을 연다. 방장의 링크면 방이 곧바로 선다 (자리 0 에 방장, 나머지는 AI). 손님의 링크면 인사를 보내고 방장의 답을 기다린다 (Greeting).
        /// 링크의 방 층을 이 방이 듣는다 (링크 하나에 방 하나).
        /// </summary>
        public Room(NetLink link, RoomSetup setup)
        {
            _link = link ?? throw new ArgumentNullException(nameof(link));
            _setup = setup ?? throw new ArgumentNullException(nameof(setup));
            _limits = setup.Limits;
            _rules = setup.Rules ?? throw new ArgumentException("규칙이 없다", nameof(setup));
            if (setup.Rollback == null) throw new ArgumentException("롤백 수치가 없다", nameof(setup));
            if (_rules.MaxPeople < 1 || _rules.MaxPeople > RoomState.SeatCount) throw new ArgumentException("사람 수가 자리 수를 넘는다", nameof(setup));
            if (setup.Fur < 0 || setup.Fur >= _limits.FurCount) throw new ArgumentException("없는 털이다", nameof(setup));
            if (link.Room != null) throw new InvalidOperationException("링크에 이미 방이 있다");
            if (link.IsHost && setup.Seed == 0u) throw new ArgumentException("방장은 방의 씨앗을 준다 (0 이 아닌 값)", nameof(setup));
            IsHost = link.IsHost;
            LocalId = link.LocalId;
            link.Room = this;
            if (IsHost) OpenAsHost();
            else Greet();
        }

        public bool IsHost { get; }
        public int LocalId { get; }
        public RoomLimits Limits => _limits;

        /// <summary>방장의 기기 번호.</summary>
        public int HostId => _link.HostId;
        public RoomStats Stats { get; } = new RoomStats();

        /// <summary>이 기기와 방의 사이. Joined 일 때만 State 에 뜻이 있다.</summary>
        public RoomStatus Status { get; private set; }

        /// <summary>닫힌 까닭. 닫히지 않았으면 None.</summary>
        public RoomEnd End { get; private set; }

        /// <summary>방장이 받지 않으며 알려 준 방장의 빌드 번호 (End 가 Version 일 때 견준다). 모르면 0.</summary>
        public int HostBuild { get; private set; }

        /// <summary>방의 지금 상태. 같은 객체가 그 자리에서 바뀐다: 읽기만 한다.</summary>
        public RoomState State { get; } = new RoomState();

        /// <summary>내 자리. 방 안에 없으면 RoomState.NoSeat.</summary>
        public int MySeat => Status == RoomStatus.Joined ? State.SeatOf(LocalId) : RoomState.NoSeat;

        /// <summary>방장에게 보낸 청의 답을 아직 못 받았는가 (손님). 그동안 화면이 단추를 잠가 둘 수 있다.</summary>
        public bool IsPending => !IsHost && Status == RoomStatus.Joined && _isAsking;

        /// <summary>
        /// 지금 경기를 시작하지 못하는 까닭 (손님도 같은 까닭을 본다: 누구를 기다리는지 보일 수 있다). None 이면 방장이 시작할 수 있다.
        /// 지연을 쟀는지 (Measuring) 는 방장만 안다.
        /// </summary>
        public RoomStartBlock StartBlock
        {
            get
            {
                if (Status != RoomStatus.Joined || State.Phase != RoomPhase.Lobby) return RoomStartBlock.WrongPhase;
                RoomStartBlock shape = _rules.ShapeBlock(State);
                if (shape != RoomStartBlock.None) return shape;
                for (int seat = 0; seat < RoomState.SeatCount; seat++)
                {
                    if (State.IsHuman(seat) && State.Peer(seat) != _link.HostId && !State.IsReady(seat)) return RoomStartBlock.NotReady;
                }

                return IsHost && !IsMeasured() ? RoomStartBlock.Measuring : RoomStartBlock.None;
            }
        }

        /// <summary>방의 상태가 바뀌었다 (한 Tick 에 한 번으로 모아 알린다).</summary>
        public event Action Changed;

        /// <summary>방장에게 보낸 마지막 청의 답이 왔다 (손님). 한 Tick 에 답이 여럿 오면 마지막 것만 알린다.</summary>
        public event Action<RoomAnswer> Answered;

        /// <summary>
        /// 방장이 경기를 시작했다 (첫 경기든 한 판 더든). 받은 조건으로 온라인 경기를 차린다 (게임 쪽 RoomPlans). 모든 기기가 같은 조건을 받는다.
        /// </summary>
        public event Action<RoomMatch> MatchStarted;

        /// <summary>
        /// 시작한 경기가 흐르기 전에 거둬졌다 (모든 기기에서 난다): 누군가 기한 안에 열지 못했거나 여는 동안 방을 떠났다. 방은 다시 고르는 단계 (Lobby) 다.
        /// </summary>
        public event Action MatchCanceled;

        /// <summary>방장이 들어오려는 기기를 받지 않았다 (방장에게만 난다): 까닭과 그 기기의 빌드 번호 (모르면 0).</summary>
        public event Action<RoomEnd, int> TurnedAway;

        /// <summary>방이 닫혔다. 한 번만 나고 그 뒤로 다른 알림은 없다.</summary>
        public event Action<RoomEnd> Closed;

        /// <summary>
        /// 내가 지금 그 일을 할 수 있는가 (화면이 단추를 켜고 끈다). 내가 쥔 상태로 미리 보는 것이라 방장의 답은 다를 수 있다.
        /// Ready 의 b 는 주지 않는다 (지금의 도장으로 본다).
        /// </summary>
        public RoomAnswer Can(RoomAsk ask, int a = 0, int b = 0)
        {
            if (Status != RoomStatus.Joined) return RoomAnswer.NotJoined;
            return _rules.Judge(State, _limits, LocalId, _link.HostId, ask, a, ask == RoomAsk.Ready ? State.Stamp : b);
        }

        /// <summary>자리를 옮긴다 (사람이 없는 자리로). 방장이면 Ok 나 까닭이 곧바로 나오고, 손님이면 Sent 뒤에 Answered 가 온다. 아래의 일들도 같다.</summary>
        public RoomAnswer AskSeat(int seat)
        {
            return Act(RoomAsk.Seat, seat, 0);
        }

        /// <summary>내 털을 고른다.</summary>
        public RoomAnswer AskFur(int fur)
        {
            return Act(RoomAsk.Fur, fur, 0);
        }

        /// <summary>그 AI 자리의 고양이를 고른다 (내 팀의 AI, 사람이 없는 팀의 AI 는 방장).</summary>
        public RoomAnswer AskMate(int seat, int mate)
        {
            return Act(RoomAsk.Mate, seat, mate);
        }

        /// <summary>준비한다·푼다 (손님). 지금 보고 있는 설정으로 준비한다: 그 사이 설정이 바뀌었으면 방장이 받지 않는다 (Stale).</summary>
        public RoomAnswer AskReady(bool isReady)
        {
            return Act(RoomAsk.Ready, isReady ? 1 : 0, State.Stamp);
        }

        /// <summary>결과 뒤의 뜻을 낸다: 한 판 더, 방으로.</summary>
        public RoomAnswer AskVote(RoomVote vote)
        {
            return Act(RoomAsk.Vote, (int)vote, 0);
        }

        /// <summary>코스를 고른다 (방장만). course 는 Limits 의 코스 번호나 RoomState.AnyCourse.</summary>
        public RoomAnswer SetCourse(int course)
        {
            return Act(RoomAsk.Course, course, 0);
        }

        /// <summary>협동의 AI 를 순한 수준으로 둔다·푼다 (방장만). 협동으로 시작하는 경기에만 쓰인다 (RoomState.IsCoop).</summary>
        public RoomAnswer SetGentle(bool isGentle)
        {
            return Act(RoomAsk.Gentle, isGentle ? 1 : 0, 0);
        }

        /// <summary>경기를 시작한다 (방장만). 시작했으면 None, 아니면 못 하는 까닭이다. 시작하면 모든 기기에서 MatchStarted 가 난다.</summary>
        public RoomStartBlock Start()
        {
            if (!IsHost) return RoomStartBlock.NotHost;
            RoomStartBlock block = StartBlock;
            if (block != RoomStartBlock.None) return block;
            Begin();
            return RoomStartBlock.None;
        }

        /// <summary>
        /// 시작한 경기를 이 기기가 다 열었다고 알린다 (씬을 읽고 경기를 차린 뒤에 한 번). 방의 사람이 모두 알리면 경기가 흐른다 (State.IsLive):
        /// 그때 각자 경기를 시작한다. 기한 (RoomSetup.LoadSeconds) 안에 알리지 못한 손님은 방장이 자리를 비우고 경기를 거둔다.
        /// </summary>
        public RoomAnswer AskLoaded()
        {
            return Act(RoomAsk.Loaded, State.Match.Number & byte.MaxValue, 0);
        }

        /// <summary>
        /// 경기가 끝났다 (방장만. 방장의 경기가 결과에 닿았거나 접혔을 때 부른다). winner 는 이긴 팀 (0·1) 이고, 이긴 팀 없이 끝났으면 (접혔다)
        /// RoomMatch.Voided 다. 방이 결과 단계로 가고, 시리즈의 승수가 모든 기기에서 같이 오른다 (State.Match).
        /// </summary>
        public RoomAnswer EndMatch(int winner)
        {
            return Act(RoomAsk.EndMatch, winner, 0);
        }

        /// <summary>그 자리의 사람에게서 아무것도 못 들은 시간 (초). 방장은 손님들의 것을, 손님은 방장의 것만 안다 (모르면 0).</summary>
        public double QuietSeconds(int seat)
        {
            if (Status != RoomStatus.Joined || seat < 0 || seat >= RoomState.SeatCount) return 0.0;
            int peer = State.Peer(seat);
            if (peer == RoomState.NoPeer || peer == LocalId) return 0.0;
            if (IsHost) return _quiet[peer];
            return peer == _link.HostId ? _hostQuiet : 0.0;
        }

        /// <summary>
        /// 프레임마다 한 번, 링크의 Pump 뒤에. now 는 링크에 주는 것과 같은 단조 시계 (초) 다. 못 보낸 것을 다시 보내고, 침묵과 기한을 보고, 알림을 낸다.
        /// </summary>
        public void Tick(double now)
        {
            double step = _hasTicked ? now - _lastTick : 0.0;
            _hasTicked = true;
            _lastTick = now;
            if (step < 0.0) step = 0.0;
            else if (step > MaxTickSeconds) step = MaxTickSeconds;
            if (Status != RoomStatus.Closed)
            {
                if (IsHost) TickHost(step);
                else TickGuest(step);
            }

            Raise();
        }

        /// <summary>
        /// 방에서 나간다 (End 가 Left). 스스로 한 일이라 Closed 를 그 자리에서 낸다 (다음 Tick 을 기다리지 않는다).
        /// 링크는 부른 쪽이 닫는다: 방장이 닫으면 손님들의 방도 닫힌다.
        /// </summary>
        public void Leave()
        {
            if (Status == RoomStatus.Closed) return;
            Close(RoomEnd.Left);
            _closedRaised = true;
            Closed?.Invoke(End);
        }

        void IRoomListener.OnRoomMessage(int from, int kind, ref NetReader r)
        {
            if (Status == RoomStatus.Closed) return;
            if (IsHost) HostHears(from, kind, ref r);
            else GuestHears(kind, ref r);
        }

        bool IRoomListener.IsMember(int peer)
        {
            if (Status == RoomStatus.Closed || peer < 0 || peer >= MaxPeers) return false;
            return IsHost ? _member[peer] : peer == _link.HostId;
        }

        void IRoomListener.OnPeerJoined(int peer)
        {
            if (Status == RoomStatus.Closed || !IsHost || peer < 0 || peer >= MaxPeers) return;

            // 번호를 다시 쓰는 새 기기일 수 있다: 앞 기기의 것을 물려받지 않는다
            if (_member[peer]) Remove(peer);
            Forget(peer);
        }

        void IRoomListener.OnPeerLeft(int peer, NetLeaveReason reason)
        {
            if (Status == RoomStatus.Closed || peer < 0 || peer >= MaxPeers) return;

            // 손님은 방장의 끊김을 Tick 에서 본다 (링크에 방장이 이어져 있는가)
            if (!IsHost) return;
            if (_member[peer])
            {
                Stats.Departed++;
                Remove(peer);
            }

            Forget(peer);
        }

        private RoomAnswer Act(RoomAsk ask, int a, int b)
        {
            if (Status != RoomStatus.Joined) return RoomAnswer.NotJoined;
            RoomAnswer verdict = _rules.Judge(State, _limits, LocalId, _link.HostId, ask, a, b);
            if (verdict != RoomAnswer.Ok) return verdict;
            if (!IsHost) return SendAsk(ask, a, b);
            Take(LocalId, ask, a, b);
            return RoomAnswer.Ok;
        }

        private void Close(RoomEnd reason)
        {
            if (Status == RoomStatus.Closed) return;
            Status = RoomStatus.Closed;
            End = reason;
            if (ReferenceEquals(_link.Room, this)) _link.Room = null;
        }

        private void Raise()
        {
            if (Status != RoomStatus.Closed)
            {
                if (_changed)
                {
                    _changed = false;
                    Changed?.Invoke();
                }

                if (_answered && Status != RoomStatus.Closed)
                {
                    _answered = false;
                    Answered?.Invoke(_answer);
                }

                if (_started && Status != RoomStatus.Closed)
                {
                    _started = false;
                    MatchStarted?.Invoke(State.Match);
                }

                if (_canceled && Status != RoomStatus.Closed)
                {
                    _canceled = false;
                    MatchCanceled?.Invoke();
                }

                if (_turnedAway && Status != RoomStatus.Closed)
                {
                    _turnedAway = false;
                    TurnedAway?.Invoke(_awayReason, _awayBuild);
                }
            }

            if (Status == RoomStatus.Closed && !_closedRaised)
            {
                _closedRaised = true;
                Closed?.Invoke(End);
            }
        }
    }
}
