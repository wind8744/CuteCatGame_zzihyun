using System;
using System.Threading.Tasks;
using UnityEngine;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim.Headless;
using CatGames.CatMakja.Progress;
using CatGames.CatMakja.Sim;
using CatGames.Core;
using CatGames.Net;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 방의 주인 (M2 S6b): 방 서비스의 입장, 그 위의 링크, 방을 씬 사이에서 쥐고 프레임마다 돌린다. 서비스 (Services) 로 닿고, 화면은 이 창과 EventBus 만 안다.
    /// <para>
    /// 차례 (OnlineRoomTests 가 걷는 것과 같다): Create·Join → 입장이 열리면 링크와 방을 세운다 → 프레임마다 링크의 Pump, 방의 Tick, 링크의 Flush, 입장의 Update
    /// → 방장이 시작하면 (MatchReady) 씬의 주인이 맵을 읽고 OpenMatch 로 표를 올린 뒤 Game 씬을 연다 → 판이 차려지면 방에 알리고 (AskLoaded),
    /// 모두가 열었을 때 표의 붙듦을 풀어 함께 시작한다 → 경기가 도는 동안은 감독이 링크를 돌리니 방의 Tick 과 입장의 Update 만 한다
    /// → 방장의 경기가 결과에 닿거나 접히면 EndMatch → 각자의 뜻 (한 판 더, 방으로).
    /// </para>
    /// <para>
    /// 지문은 온라인에 처음 들어설 때 한 번 잰다 (골든 판을 통째로 돈다): 재료는 타이틀이 준 OnlineKitAsset 이고 재는 일은 다른 스레드가 한다 (화면이 멎지 않는다).
    /// 저장을 모른다: 방에 들어갔다 나오는 것으로 저장 파일이 바뀌지 않는다. 방에 있는 동안 화면이 꺼지지 않게 하고 나올 때 되돌린다.
    /// </para>
    /// </summary>
    public sealed class RoomDesk
    {
        /// <summary>이 빌드의 번호 (RoomIdentity.Build). 판에는 닿지 않는다: 버전이 다를 때 어느 쪽이 업데이트할지 가르는 데만 쓴다.</summary>
        public const int BuildNumber = 1;

        // 나간 뒤 채널을 이만큼 (초) 더 돌리고 닫는다: 곧바로 닫으면 마지막 말 (경기에서 나간다) 이 건너가기 전에 끊겨 상대가 까닭 대신 끊김을 본다
        private const double LingerSeconds = 0.5;

        private readonly Func<double> _clock;
        private readonly RollbackTuning _tuning = new RollbackTuning();
        private OnlineKitAsset _kit;
        private Task<RoomIdentity> _measuring;
        private RoomIdentity _identity;
        private bool _hasIdentity;
        private IRoomEntry _entry;
        private NetLink _link;
        private string _wantedCode;
        private OnlinePlan _pending;
        private OnlineTicket _ticket;

        // 쥔 표가 방의 지금 경기의 것인가. 거둬진 경기와 앞 경기의 표는 쥐고만 있다 (누구의 표인지 알아보려고): 붙듦을 풀지도, 열었다고 알리지도 않는다.
        private bool _isTicketCurrent;
        private bool _owesLoaded;
        private RoomVote _wish;
        private bool _isDirty;
        private int _people;
        private RoomNotice _missed;
        private bool _isAwake;
        private int _sleepBefore;

        // 나간 방의 채널: 마지막 말이 건너갈 때까지 잠깐 더 돌린다
        private IRoomEntry _lingerEntry;
        private NetLink _lingerLink;
        private double _lingerUntil;

        /// <summary>clock 은 이 기기의 단조 시계 (초) 다. 없으면 앱이 켜진 뒤의 실제 시간을 쓴다. 경기에도 같은 시계를 준다.</summary>
        public RoomDesk(Func<double> clock = null)
        {
            _clock = clock ?? (() => Time.realtimeSinceStartupAsDouble);
            if (Debug.isDebugBuild) _tuning.HashEvery = 1;
        }

        /// <summary>
        /// 온라인으로 들어가는 문이 있는가: 이 빌드에 길이 있고 (BuildFeatures.HasOnlineMatch) 쓸 수 있는 방 서비스가 올라와 있다.
        /// 배포 빌드에는 방 서비스를 올리는 어셈블리가 없어 늘 거짓이다.
        /// </summary>
        public static bool IsAvailable => BuildFeatures.HasOnlineMatch && Services.TryGet(out IRoomService service) && service.IsAvailable;

        public DeskStage Stage { get; private set; }

        /// <summary>방이 닫혔거나 들어가지 못한 까닭 (Stage 가 Failed 일 때).</summary>
        public RoomTrouble Trouble { get; private set; }

        /// <summary>내가 만든 방인가.</summary>
        public bool IsHost { get; private set; }

        /// <summary>방의 코드. 방 서비스가 준 글자 그대로다 (표에서 오지 않는다). 아직 없으면 빈 글.</summary>
        public string Code { get; private set; } = string.Empty;

        /// <summary>마지막으로 들어가려던 코드 (다시 들어가기와 다시 적기에 쓴다).</summary>
        public string LastCode => _wantedCode ?? string.Empty;

        /// <summary>방. Stage 가 Joined 일 때만 뜻이 있다: 화면이 상태를 읽고 고르는 일을 청한다.</summary>
        public Room Room { get; private set; }

        /// <summary>온라인 경기의 데이터 (고를 수 있는 것의 목록을 화면이 읽는다).</summary>
        public OnlineKitAsset Kit => _kit;

        /// <summary>처음 안내를 이미 보였는가. 앱을 켜 둔 동안만 산다 (저장하지 않는다).</summary>
        public bool IsIntroSeen { get; set; }

        /// <summary>방 서비스의 코드 모양.</summary>
        public RoomCodeShape CodeShape => Services.Get<IRoomService>().CodeShape;

        /// <summary>방에 있는 동안 화면이 꺼지지 않게 해 두었는가.</summary>
        public bool KeepsAwake => _isAwake;

        /// <summary>프레임마다 돌려 주는 것 (RoomDeskRunner) 이 붙어 있는가.</summary>
        internal bool IsDriven { get; set; }

        /// <summary>방장이 시작한 경기가 Game 씬을 기다리고 있는가.</summary>
        public bool HasPendingMatch => _pending != null && Stage == DeskStage.Joined;

        /// <summary>기다리는 경기의 맵 (씬의 주인이 미리 읽는다).</summary>
        public MapKind PendingMap => _kit.Menu.GetCourse(_pending.Course).Map;

        /// <summary>올린 표가 모두가 열기를 기다리며 붙들려 있는가 (Game 씬이 기다림을 보인다).</summary>
        public bool IsHolding => _isTicketCurrent && _ticket.IsHeld && Stage == DeskStage.Joined && Room.State.Phase == RoomPhase.Match;

        /// <summary>방 안에서 상대 (나 말고 사람) 가 있는가.</summary>
        public bool HasFriend => Stage == DeskStage.Joined && Room.State.PeopleCount > 1;

        /// <summary>단계나 방의 상태가 바뀌었다 (한 Update 에 한 번으로 모은다).</summary>
        public event Action Changed;

        /// <summary>방 안에서 잠깐 알릴 일.</summary>
        public event Action<RoomNotice> Noticed;

        /// <summary>방장이 경기를 시작했다 (첫 경기든 한 판 더든). 지금 선 씬의 주인이 맵을 읽고 OpenMatch 뒤에 Game 씬을 연다.</summary>
        public event Action MatchReady;

        /// <summary>온라인 경기의 데이터를 받는다 (타이틀이 열릴 때마다). 처음 받은 것으로 지문을 잰다.</summary>
        public void Equip(OnlineKitAsset kit)
        {
            if (kit == null) throw new ArgumentNullException(nameof(kit));
            if (_kit == kit) return;
            if (Stage != DeskStage.Idle && Stage != DeskStage.Failed) throw new InvalidOperationException("방에 있는 동안에는 데이터를 바꾸지 않는다");
            _kit = kit;
            _hasIdentity = false;
            _measuring = null;
        }

        /// <summary>방을 만든다.</summary>
        public void Create()
        {
            Enter(true, null);
        }

        /// <summary>코드의 방에 들어간다. 앞뒤 빈칸은 서비스가 고친다.</summary>
        public void Join(string code)
        {
            Enter(false, code ?? string.Empty);
        }

        /// <summary>
        /// 방에서 나간다 (들어가는 중이면 그만둔다). 방장이 나가면 손님들의 방도 닫힌다. 여러 번 불러도 된다.
        /// </summary>
        public void Leave()
        {
            if (Stage == DeskStage.Idle) return;
            Room?.Leave();
            Release(true);
            Trouble = RoomTrouble.None;
            Go(DeskStage.Idle);
        }

        /// <summary>닫힌 까닭을 읽었다: 치운다.</summary>
        public void Dismiss()
        {
            if (Stage != DeskStage.Failed) return;
            Trouble = RoomTrouble.None;
            Go(DeskStage.Idle);
        }

        /// <summary>
        /// 기다리는 경기의 표를 올린다 (씬의 주인이 맵을 읽은 뒤, Game 씬을 열기 바로 전에). 표는 붙들린 채다: 모두가 열면 풀린다.
        /// 그 사이 방이 닫혔거나 경기가 거둬졌으면 거짓이고 올리지 않는다.
        /// </summary>
        public bool OpenMatch()
        {
            if (!HasPendingMatch) return false;
            Services.Unregister<OnlineTicket>();
            _ticket = new OnlineTicket(_pending, _link, _tuning, _clock) { IsHeld = true };
            Services.Register(_ticket);
            _isTicketCurrent = true;
            _pending = null;
            _owesLoaded = true;
            _wish = RoomVote.None;
            return true;
        }

        /// <summary>올린 표를 거둔다: 경기 씬이 열리지 못했다. 이미 읽힌 표면 아무 일도 없다.</summary>
        public void DropMatch()
        {
            if (_ticket != null && !_ticket.IsBuilt) Services.Unregister<OnlineTicket>();
        }

        /// <summary>
        /// 그 표가 방의 지금 경기의 것인가. 방이 다음 경기를 시작했거나 (씬이 넘어가는 사이다) 경기를 거뒀거나 닫혔으면 거짓이다:
        /// 앞 경기의 씬이 내려가기 전에 한 일 (눌린 결과 단추, 뒤늦게 접힌 경기) 이 새 경기에 닿지 않는다.
        /// </summary>
        public bool IsCurrent(OnlineTicket ticket)
        {
            return ticket != null && ticket == _ticket && _isTicketCurrent && Stage == DeskStage.Joined;
        }

        /// <summary>그 표의 경기가 방에서 이긴 팀 없이 끝났는가 (방장 쪽이 접혔거나 방장이 혼자 끝냈다): 같은 판을 다시 할 수 있다.</summary>
        public bool IsVoided(OnlineTicket ticket)
        {
            return IsCurrent(ticket) && Room.State.Phase == RoomPhase.Result && Room.State.Match.Winner == RoomMatch.Voided;
        }

        /// <summary>방장의 경기 (그 표의 것) 가 결과에 닿았거나 접혔다: 방을 결과 단계로 넘긴다. 손님이 부르면 아무 일도 없다.</summary>
        public void EndMatch(OnlineTicket ticket, int winner)
        {
            if (IsCurrent(ticket) && IsHost && Room.State.Phase == RoomPhase.Match) Room.EndMatch(winner);
        }

        /// <summary>
        /// 결과 뒤의 뜻을 품는다 (한 판 더, 방으로, 남들을 따른다). 방이 결과 단계가 되는 대로 방장에게 낸다: 방장의 경기가 아직 돌고 있으면
        /// (접힌 경기에서 먼저 나왔다) 끝날 때까지 품고 기다린다. 방이 고르는 단계로 돌아가거나 새 경기가 시작되면 잊는다.
        /// 뜻은 그 표의 경기의 것이다: 방이 이미 다른 경기로 넘어갔으면 받지 않는다 (다음 경기의 결과에 앞 경기의 뜻을 내지 않는다).
        /// </summary>
        public void Vote(OnlineTicket ticket, RoomVote vote)
        {
            if (!IsCurrent(ticket) || Room.State.Phase == RoomPhase.Lobby || _wish == vote) return;
            _wish = vote;
            _isDirty = true;
        }

        /// <summary>내가 품은 뜻 (아직 방장에게 닿지 않았을 수 있다).</summary>
        public RoomVote Wish => _wish;

        /// <summary>그 표가 이 방이 올린 것인가 (Game 씬이 방에서 온 경기인지 가른다).</summary>
        public bool Owns(OnlineTicket ticket)
        {
            return ticket != null && ticket == _ticket;
        }

        /// <summary>코드를 복사했다고 알린다 (화면이 복사한 뒤에 부른다).</summary>
        public void Notify(RoomNotice notice)
        {
            Raise(notice);
        }

        /// <summary>방 화면이 듣지 않는 사이 (경기 씬에 있었다) 난 마지막 알림을 꺼낸다: 돌아온 방 화면이 왜 돌아왔는지 보인다. 없으면 None.</summary>
        public RoomNotice TakeMissedNotice()
        {
            RoomNotice missed = _missed;
            _missed = RoomNotice.None;
            return missed;
        }

        /// <summary>프레임마다 한 번 (RoomDeskRunner 가 부른다). 할당하지 않는다 (알림이 나는 프레임만 듣는 쪽이 할당할 수 있다).</summary>
        public void Update()
        {
            double now = _clock();
            Linger(now);
            switch (Stage)
            {
                case DeskStage.Preparing:
                    WatchMeasure();
                    break;
                case DeskStage.Entering:
                    WatchEntry(now);
                    break;
                case DeskStage.Greeting:
                case DeskStage.Joined:
                    Turn(now);
                    break;
            }

            if (!_isDirty) return;
            _isDirty = false;
            Changed?.Invoke();
        }

        /// <summary>앱이 내려간다 (또는 시험이 치운다): 쥔 것을 모두 닫는다.</summary>
        public void Shutdown()
        {
            Room?.Leave();
            Release(false);
            CloseLinger();
            Trouble = RoomTrouble.None;

            // 방에 있는 동안 꺼 둔 화면 잠금을 돌려놓는다 (Go 가 하는 일이다: 여기서는 듣는 쪽에 알리지 않는다)
            StayAwake(false);
            Stage = DeskStage.Idle;
        }

        private void Enter(bool asHost, string code)
        {
            if (Stage != DeskStage.Idle && Stage != DeskStage.Failed) return;
            if (_kit == null) throw new InvalidOperationException("온라인 경기의 데이터를 먼저 준다 (Equip)");

            // 나간 방의 채널이 아직 돌고 있으면 지금 닫는다 (같은 포트를 다시 쓸 수 있다)
            CloseLinger();
            IsHost = asHost;
            _wantedCode = code;
            Code = string.Empty;
            Trouble = RoomTrouble.None;
            if (!IsAvailable)
            {
                Fail(RoomTrouble.Broken);
                return;
            }

            StayAwake(true);
            if (_hasIdentity)
            {
                Ask();
                return;
            }

            // 골든 판을 통째로 도는 일이라 화면이 멎지 않게 다른 스레드에 맡긴다. 재료 (SO 의 값) 는 여기서 읽어 건넨다.
            if (_measuring == null)
            {
                SimConfig config = _kit.BuildConfig();
                var feel = new FeelTuning();
                _kit.Feel.CopyTo(feel);
                _measuring = Task.Run(() => RoomIdentity.Measure(config, feel, BuildNumber));
            }

            Go(DeskStage.Preparing);
        }

        private void WatchMeasure()
        {
            if (!_measuring.IsCompleted) return;
            if (_measuring.IsFaulted || _measuring.IsCanceled)
            {
                if (_measuring.Exception != null) CatLog.Exception(_measuring.Exception);
                _measuring = null;
                Fail(RoomTrouble.Broken);
                return;
            }

            _identity = _measuring.Result;
            _hasIdentity = true;
            _measuring = null;
            Ask();
        }

        private void Ask()
        {
            var service = Services.Get<IRoomService>();
            var request = new RoomRequest(RoomPlans.MaxPeople, Room.RequestProtocol);
            _entry = IsHost ? service.Create(request) : service.Join(_wantedCode, request);
            Go(DeskStage.Entering);
        }

        private void WatchEntry(double now)
        {
            _entry.Update(now);
            if (_entry.State == RoomEntryState.Closed)
            {
                Fail(RoomTroubles.Of(_entry.Failure, IsHost, false));
                return;
            }

            if (_entry.State != RoomEntryState.Open) return;
            Code = _entry.Code ?? string.Empty;
            _link = new NetLink(_entry.Channel);
            HeroFursAsset furs = _kit.Furs;
            uint seed = IsHost ? Services.Get<MatchSeeds>().Next() : 0u;
            var setup = new RoomSetup(RoomPlans.LimitsOf(_kit.Menu, furs, ItemKind.Yarn), _identity)
            {
                Seed = IsHost && seed == 0u ? 1u : seed,
                Fur = furs.IndexOf(Services.Get<PlayerProfile>().Fur),
                Rollback = _tuning,
                Rules = RoomPlans.OpenRules(),
            };
            Room = new Room(_link, setup);
            Room.Changed += OnRoomChanged;
            Room.Answered += OnRoomAnswered;
            Room.MatchStarted += OnMatchStarted;
            Room.MatchCanceled += OnMatchCanceled;
            Room.TurnedAway += OnTurnedAway;
            Room.Closed += OnRoomClosed;
            _people = Room.State.PeopleCount;
            Go(Room.Status == RoomStatus.Joined ? DeskStage.Joined : DeskStage.Greeting);
        }

        // 방을 한 프레임 돌린다. 경기가 도는 동안은 감독이 링크를 돌린다 (받은 것은 감독의 Pump 가 이미 방에 넘겼다).
        private void Turn(double now)
        {
            bool isMatchTurning = _ticket != null && _ticket.IsRunning;
            if (!isMatchTurning) _link.Pump(now);
            Room room = Room;
            room.Tick(now);

            // 알림을 들은 쪽이 방을 닫았을 수 있다
            if (Room != room) return;
            if (Stage == DeskStage.Greeting && room.Status == RoomStatus.Joined)
            {
                _people = room.State.PeopleCount;
                Go(DeskStage.Joined);
            }

            if (Stage == DeskStage.Joined) Serve(room);
            if (!isMatchTurning) _link.Flush();
            _entry.Update(now);
            if (_entry.State == RoomEntryState.Closed) Fail(RoomTroubles.Of(_entry.Failure == RoomFailure.None ? RoomFailure.Lost : _entry.Failure, IsHost, true));
        }

        // 방 안에서 이 기기가 스스로 하는 일: 판을 다 차렸다고 알리기, 모두가 열면 붙듦 풀기, 방으로 돌아가려는 뜻 내기
        private void Serve(Room room)
        {
            RoomState state = room.State;
            if (_isTicketCurrent && state.Phase == RoomPhase.Match)
            {
                // 판을 다 차렸다는 말은 방의 상태에 적힐 때까지 빚이다 (S7d): 보내는 줄이 찼거나 방장이 받지 않았으면 (Busy) 답이 온 뒤에 다시 낸다.
                // 한 번에 하나만 내고 (IsPending), 방장은 이 말에 청의 몫을 쓰지 않는다.
                if (_owesLoaded && _ticket.IsBuilt)
                {
                    if (state.IsLoaded(room.MySeat)) _owesLoaded = false;
                    else if (!room.IsPending) room.AskLoaded();
                }

                if (_ticket.IsHeld && state.IsLive)
                {
                    _ticket.IsHeld = false;
                    _isDirty = true;
                }
            }

            if (state.Phase == RoomPhase.Lobby) _wish = RoomVote.None;
            else if (_wish != RoomVote.None && _isTicketCurrent && state.Phase == RoomPhase.Result && state.Vote(room.MySeat) != _wish && !room.IsPending) room.AskVote(_wish);
        }

        private void OnRoomChanged()
        {
            _isDirty = true;
            if (Stage != DeskStage.Joined) return;
            int people = Room.State.PeopleCount;
            if (people > _people) Raise(RoomNotice.FriendJoined);
            else if (people < _people) Raise(RoomNotice.FriendLeft);
            _people = people;
        }

        private void Raise(RoomNotice notice)
        {
            if (Noticed != null) Noticed.Invoke(notice);
            else _missed = notice;
        }

        private void OnRoomAnswered(RoomAnswer answer)
        {
            if (answer != RoomAnswer.Ok) Raise(RoomNotice.AskRejected);
        }

        private void OnMatchStarted(RoomMatch match)
        {
            // 목록의 지문이 같아야 방에 들어오므로 차릴 수 없는 조건은 오지 않는다. 그래도 왔으면 이 방에서는 경기를 할 수 없다.
            if (!RoomPlans.CanPlan(match))
            {
                Room.Leave();
                Release(true);
                Fail(RoomTrouble.UpdateBoth);
                return;
            }

            // 앞 경기의 표는 그 씬이 내려갈 때까지 쥐고 있다 (그 감독이 아직 링크를 돌린다). OpenMatch 가 새 표로 바꾼다.
            _pending = RoomPlans.PlanOf(match);
            _isTicketCurrent = false;
            _owesLoaded = false;
            _wish = RoomVote.None;
            _isDirty = true;
            MatchReady?.Invoke();
        }

        private void OnMatchCanceled()
        {
            // 표는 쥔 채다: 열리던 씬이 그 표를 읽고 방이 고르는 단계로 돌아간 것을 보고 스스로 나온다 (표를 거두면 혼자 하는 경기로 열린다)
            _pending = null;
            _isTicketCurrent = false;
            _owesLoaded = false;
            _isDirty = true;
            Raise(RoomNotice.MatchCanceled);
        }

        private void OnTurnedAway(RoomEnd reason, int build)
        {
            if (reason == RoomEnd.DeviceClass) Raise(RoomNotice.GuestOtherClass);
            else if (reason == RoomEnd.Version && build > BuildNumber) Raise(RoomNotice.HostOutdated);
            else if (reason == RoomEnd.Version) Raise(RoomNotice.GuestOutdated);
        }

        private void OnRoomClosed(RoomEnd end)
        {
            // 스스로 나간 것은 Leave 가 치운다
            if (end == RoomEnd.Left) return;
            Fail(RoomTroubles.Of(end, BuildNumber, Room.HostBuild));
        }

        private void Fail(RoomTrouble trouble)
        {
            Release(false);
            Trouble = trouble;
            Go(DeskStage.Failed);
        }

        private void Go(DeskStage stage)
        {
            Stage = stage;
            _isDirty = true;
            if (stage == DeskStage.Idle || stage == DeskStage.Failed) StayAwake(false);
        }

        // 쥔 것을 내려놓는다. 스스로 나가는 길이면 채널을 잠깐 더 돌린 뒤 닫는다 (마지막 말이 건너가게).
        private void Release(bool lingers)
        {
            if (Room != null)
            {
                Room.Changed -= OnRoomChanged;
                Room.Answered -= OnRoomAnswered;
                Room.MatchStarted -= OnMatchStarted;
                Room.MatchCanceled -= OnMatchCanceled;
                Room.TurnedAway -= OnTurnedAway;
                Room.Closed -= OnRoomClosed;
                Room = null;
            }

            // 올린 표는 거두지 않고 누구의 것인지도 잊지 않는다: 열리던 씬이 그 표를 읽고 방이 닫힌 것을 보고 스스로 나온다
            _pending = null;
            _isTicketCurrent = false;
            _owesLoaded = false;
            _wish = RoomVote.None;
            _missed = RoomNotice.None;
            if (_entry != null)
            {
                if (lingers && _link != null && _entry.State == RoomEntryState.Open)
                {
                    CloseLinger();
                    _link.Flush();
                    _lingerEntry = _entry;
                    _lingerLink = _link;
                    _lingerUntil = _clock() + LingerSeconds;
                }
                else
                {
                    _entry.Close();
                }
            }

            _entry = null;
            _link = null;
        }

        private void Linger(double now)
        {
            if (_lingerEntry == null) return;
            if (now >= _lingerUntil || _lingerEntry.State != RoomEntryState.Open)
            {
                CloseLinger();
                return;
            }

            _lingerLink.Pump(now);
            _lingerLink.Flush();
            _lingerEntry.Update(now);
        }

        private void CloseLinger()
        {
            _lingerEntry?.Close();
            _lingerEntry = null;
            _lingerLink = null;
        }

        // 코드를 보내러 나갔다 오는 동안 화면이 꺼져 방이 죽지 않게 한다 (M2 검토 6.1). 나올 때 앞의 값으로 되돌린다.
        private void StayAwake(bool isOn)
        {
            if (isOn == _isAwake) return;
            _isAwake = isOn;
            if (isOn)
            {
                _sleepBefore = Screen.sleepTimeout;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
            else
            {
                Screen.sleepTimeout = _sleepBefore;
            }
        }
    }
}
