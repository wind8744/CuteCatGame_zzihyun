using System;
using System.Collections.Generic;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.CatMakja.Sim.Headless;
using CatGames.Net;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 방 화면 시험의 상대 기기 (M2 S6b): 화면 없이 방에 들어와 고르고, 경기를 열고, 한다. 내 기기는 진짜 씬과 진짜 단추다.
    /// 친구가 하는 일을 시험이 시킨다 (준비, 시작, 한 판 더, 나가기) 그리고 기기가 겪는 일을 정한다 (경기를 늦게 연다, 멎는다).
    /// </summary>
    internal sealed class RoomPeer
    {
        private readonly RoomSetup _setup;
        private readonly Func<SimConfig> _config;
        private readonly FeelSettingsAsset _feel;
        private OnlinePlan _plan;
        private double _startedAt;
        private bool _hasToldLoaded;
        private bool _hasBegun;
        private double _now;

        public RoomPeer(RoomSetup setup, Func<SimConfig> config, FeelSettingsAsset feel)
        {
            _setup = setup;
            _config = config;
            _feel = feel;
        }

        public IRoomEntry Entry { get; private set; }
        public NetLink Link { get; private set; }
        public Room Room { get; private set; }

        /// <summary>이 기기의 경기. 열기 전과 방으로 돌아간 뒤에는 없다.</summary>
        public OnlineDirector Match { get; private set; }

        public List<RoomEnd> Ends { get; } = new List<RoomEnd>();
        public List<OnlinePlan> Plans { get; } = new List<OnlinePlan>();
        public int Cancels { get; private set; }

        /// <summary>대진 카드에서 고를 소품.</summary>
        public ItemKind Pick { get; set; } = ItemKind.None;

        /// <summary>참이면 이 기기가 멎는다: 아무것도 받지도 보내지도 않는다 (앱이 뒤로 갔다, 죽었다).</summary>
        public bool IsFrozen { get; set; }

        /// <summary>경기 씬을 여는 데 걸리는 시간 (초). 무한이면 영영 열지 못한다.</summary>
        public double LoadSeconds { get; set; }

        /// <summary>방 서비스에 청하는 사람 수 (방장 포함). 게임의 문과 같다 (M2 S7b: 넷까지).</summary>
        public int People { get; set; } = RoomPlans.MaxPeople;

        public bool IsJoined => Room != null && Room.Status == RoomStatus.Joined;
        public bool IsPlaying => Match != null && _hasBegun;

        public void Create(IRoomService service)
        {
            Entry = service.Create(new RoomRequest(People, Room.RequestProtocol));
        }

        public void Join(IRoomService service, string code)
        {
            Entry = service.Join(code, new RoomRequest(People, Room.RequestProtocol));
        }

        /// <summary>이 기기의 한 프레임. 경기가 도는 동안은 감독이 링크를 돌린다.</summary>
        public void Step(float deltaTime, double now)
        {
            if (IsFrozen || Entry == null) return;
            _now = now;
            if (Room == null)
            {
                Entry.Update(now);
                if (Entry.State == RoomEntryState.Open) Enter();
                return;
            }

            bool isPlaying = IsPlaying;
            if (isPlaying)
            {
                Choose();

                // 쉬는 턴 (판에 내 고양이가 없다) 에는 손을 뗀다
                bool isPressing = false;
                SimInput input = Match.PlayerCat == MatchSeat.Absent ? default : ScriptedPlayer.Think(Match, out isPressing);
                if (isPressing) Match.QueuePress();
                Match.Tick(deltaTime, now, input);
            }
            else
            {
                Link.Pump(now);
            }

            Room.Tick(now);
            if (Room == null) return;
            Open(now);
            if (IsPlaying && Room.IsHost && Room.State.Phase == RoomPhase.Match && (Match.Stage == MatchStage.Result || Match.IsFolded)) Room.EndMatch(Match.IsFolded ? RoomMatch.Voided : Match.WinnerTeam);
            if (Room.State.Phase == RoomPhase.Lobby) DropMatch();
            if (!isPlaying) Link.Flush();
            Entry.Update(now);
        }

        /// <summary>방에서 나간다 (방장이면 방이 닫힌다). 마지막 말을 내보내고 연결을 닫는다.</summary>
        public void Leave()
        {
            if (Room == null) return;
            if (IsPlaying) Match.Leave();
            Room.Leave();
            Link.Flush();
            DropMatch();
            Entry.Close();
        }

        public void Release()
        {
            DropMatch();
            Entry?.Close();
        }

        private void Enter()
        {
            Link = new NetLink(Entry.Channel);
            Room = new Room(Link, _setup);
            Room.MatchStarted += OnMatchStarted;
            Room.MatchCanceled += OnMatchCanceled;
            Room.Closed += OnClosed;
        }

        // 경기 씬이 열리는 데 LoadSeconds 가 걸린다. 열리면 판을 차렸다고 알리고, 모두가 차렸으면 시작한다.
        private void Open(double now)
        {
            if (_plan == null || Room.State.Phase != RoomPhase.Match) return;
            if (Match == null)
            {
                if (now - _startedAt < LoadSeconds) return;
                var tuning = new RollbackTuning { StartLeadSeconds = _feel.SweepSeconds };
                Match = new OnlineDirector(new OnlineTicket(_plan, Link, tuning), _config(), _feel);
            }

            if (!_hasToldLoaded) _hasToldLoaded = Room.AskLoaded() != RoomAnswer.Busy;
            if (_hasBegun || !Room.State.IsLive) return;
            Match.Begin(now);
            _hasBegun = true;
        }

        private void Choose()
        {
            if (!Match.IsPicking || Match.IsPickLocked) return;
            if (Pick != ItemKind.None && Match.PlayerItem != Pick) Match.PickItem(Pick);
            if (Match.StageTime >= 1.7f) Match.LockPick();
        }

        private void DropMatch()
        {
            Match?.Release();
            Match = null;
            _plan = null;
            _hasBegun = false;
            _hasToldLoaded = false;
        }

        private void OnMatchStarted(RoomMatch match)
        {
            DropMatch();
            _plan = RoomPlans.PlanOf(match);
            Plans.Add(_plan);
            _startedAt = _now;
        }

        private void OnMatchCanceled()
        {
            Cancels++;
            DropMatch();
        }

        private void OnClosed(RoomEnd end)
        {
            Ends.Add(end);
            DropMatch();
            Entry.Close();
            Room = null;
        }
    }
}
