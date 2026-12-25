using System;
using System.Diagnostics;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net;
using CatGames.Net.Transport;

namespace CatGames.CatMakja.AutoDuel
{
    /// <summary>
    /// 자동 대전의 한 기기 (M2 S5a). 방 화면이 할 일을 사람 없이 한다: 방을 만들거나 코드로 들어가고, 준비하고, 방장이 시작하면 차림으로 경기를 열고,
    /// 손 (DuelHand) 이 끝까지 하고, 결과에서 한 판 더를 골라 정한 경기 수만큼 되풀이한다. 본 것은 결과 글 (DuelReport) 에 판마다 적는다.
    /// 사람은 2–4명이다 (M2 S7a): 방장은 정한 수가 모일 때까지 기다리고, 한 팀에 사람이 둘이면 시리즈 (3판 2선승) 하나를 한 경기로 센다.
    /// 어느 단계든 기한이 있다: 상대가 오지 않거나, 죽거나, 말이 없어도 적고 끝난다.
    /// 차례는 방 화면 (S6b) 이 따를 것과 같다: 입장을 돌리고 → 링크와 방 → 프레임마다 Pump·Tick·Flush (경기 중에는 감독이 링크를 돌린다) → 시작 알림에서 차림.
    /// </summary>
    public sealed class DuelPeer
    {
        private const double PrepareSeconds = 60.0;
        private const double OpenSeconds = 30.0;
        private const double MatchSeconds = 300.0;
        private const double ResultSeconds = 30.0;
        private const double RetrySeconds = 0.5;
        private const double HostLingerSeconds = 3.0;
        private const double GuestLingerSeconds = 5.0;
        private const double FoldLingerSeconds = 0.5;
        private const float HostLockAt = 1.2f;
        private const float GuestLockAt = 1.7f;
        private const int ItemKinds = 5;
        private const int GuestItemShift = 2;
        private const int EmoteKinds = 4;

        // 한 프레임의 비용을 0.05 ms 칸으로 센다 (25 ms 넘는 것은 마지막 칸)
        private const double CostBucketMs = 0.05;
        private const int CostBuckets = 500;
        private const double Percentile = 0.95;
        private const double MsPerSecond = 1000.0;

        private readonly DuelArgs _args;
        private readonly IDuelBoard _board;
        private readonly IRoomService _service;
        private readonly DuelReport _report;
        private readonly RollbackTuning _tuning;
        private readonly Stopwatch _watch = new Stopwatch();
        private readonly int[] _costs = new int[CostBuckets + 1];
        private readonly SessionStats[] _halves = new SessionStats[OnlinePlan.TeamCount];
        private readonly Func<double> _clock;

        private IRoomEntry _entry;
        private TransportChannel _transport;
        private NetLink _link;
        private Room _room;
        private OnlinePlan _plan;
        private OnlinePlan _pending;
        private double _now;
        private double _startedAt = double.NaN;
        private double _phaseAt;
        private double _retryAt;
        private double _meetFrom;
        private RoomEnd _closed;
        private bool _isMet;
        private bool _isLost;
        private bool _hasAskedStart;
        private bool _hasToldLoaded;
        private bool _hasVoted;
        private bool _hasEmoted;

        // 방금 끝난 판을 방의 결과 (시리즈의 승수) 로 셌는가
        private bool _isCounted = true;
        private int _matches;
        private int _games;
        private int _runs;
        private int _steps;
        private double _costSum;
        private double _costMax;
        private double _frameMax;
        private double _matchAt;
        private double _foldedAt = double.NaN;
        private long _badWords;
        private int _exceptions;
        private string _firstException;

        public DuelPeer(DuelArgs args, IDuelBoard board, IRoomService service, DuelReport report)
        {
            _args = args ?? throw new ArgumentNullException(nameof(args));
            _board = board ?? throw new ArgumentNullException(nameof(board));
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _report = report ?? throw new ArgumentNullException(nameof(report));
            if (args.Role == DuelRole.Probe) throw new ArgumentException("재기는 대전하지 않는다", nameof(args));
            _tuning = new RollbackTuning { HashEvery = args.HashEvery };
            _clock = () => _now;
            _report.Begin("args").Add("role", IsHost ? "host" : "guest").Add("tag", args.Tag).Add("port", args.Port).Add("matches", args.Matches)
                .Add("seed", args.Seed).Add("delay", args.DelayMs).Add("jitter", args.JitterMs).Add("loss", args.LossPercent)
                .Add("deadline", args.DeadlineSeconds).Add("meet", args.MeetSeconds).Add("hashEvery", args.HashEvery)
                .Add("people", args.People).Add("seat", args.Seat).End();
        }

        public DuelPhase Phase { get; private set; }
        public bool IsDone => Phase == DuelPhase.Done;
        public DuelVerdict Verdict => _report.Verdict;
        public DuelReport Report => _report;

        /// <summary>방 코드. 방이 열리기 전에는 null 이다.</summary>
        public string Code => _entry?.Code;

        /// <summary>끝까지 간 경기의 수 (시리즈면 시리즈의 수).</summary>
        public int MatchesDone => _matches;

        /// <summary>결과까지 간 판의 수, 그 가운데 이 기기의 사람이 달린 판의 수.</summary>
        public int GamesDone => _games;
        public int RunsDone => _runs;

        /// <summary>이 기기의 방 (시험이 본다). 들어가기 전에는 null 이다.</summary>
        public Room Room => _room;

        private bool IsHost => _args.Role == DuelRole.Host;
        private double Elapsed => _now - _startedAt;
        private double InPhase => _now - _phaseAt;

        /// <summary>한 프레임. now 는 이 기기의 단조 시계 (초), deltaTime 은 화면의 시간이다. 끝난 뒤에는 아무 일도 하지 않는다.</summary>
        public void Update(double now, float deltaTime)
        {
            if (IsDone) return;
            if (double.IsNaN(_startedAt))
            {
                _startedAt = now;
                _phaseAt = now;
            }

            _now = now;
            if (Elapsed > _args.DeadlineSeconds)
            {
                Finish(_isMet ? DuelVerdict.Timeout : DuelVerdict.NoPeer, "deadline in " + Phase);
                return;
            }

            switch (Phase)
            {
                case DuelPhase.Preparing:
                    Prepare();
                    break;
                case DuelPhase.Entering:
                    Enter();
                    break;
                case DuelPhase.Lobby:
                    Lobby();
                    break;
                case DuelPhase.Opening:
                    Opening();
                    break;
                case DuelPhase.Playing:
                    Playing(deltaTime);
                    break;
                case DuelPhase.Result:
                    Result(deltaTime);
                    break;
            }
        }

        /// <summary>앱이 낸 예외를 센다 (러너가 로그에서 듣는다). 하나라도 있으면 통과가 아니다.</summary>
        public void NoteException(string message)
        {
            _exceptions++;
            if (_firstException == null) _firstException = message;
        }

        /// <summary>밖에서 끝낸다 (러너가 예외를 잡았을 때). 이미 끝났으면 아무 일도 없다.</summary>
        public void Stop(DuelVerdict verdict, string note)
        {
            if (!IsDone) Finish(verdict, note);
        }

        private void Prepare()
        {
            _board.Poll();
            if (!_board.IsReady)
            {
                if (InPhase > PrepareSeconds) Finish(DuelVerdict.Error, "board not ready");
                return;
            }

            RoomIdentity identity = _board.Identity;
            _report.Begin("identity").AddHex("sim", identity.SimPrint).AddHex("class", identity.FloatClass).Add("build", identity.Build)
                .AddHex("limits", _board.Limits.Print()).Add("fuses", FloatProbe.FusesMultiplyAdd()).Add("widens", FloatProbe.WidensIntermediates())
                .Add("seconds", Elapsed).End();
            // 만날 기한은 문을 두드리기 시작한 때부터 잰다 (앱이 켜지고 지문을 재는 시간은 기기마다 다르다)
            _meetFrom = _now;
            Knock();
            Go(DuelPhase.Entering);
        }

        // 방을 만들거나 그 코드를 두드린다
        private void Knock()
        {
            var request = new RoomRequest(_args.People, Room.RequestProtocol);
            _entry = IsHost ? _service.Create(request) : _service.Join(LoopbackRoomService.CodeOf(_args.Port), request);
        }

        private void Enter()
        {
            if (_entry == null)
            {
                // 손님: 방장이 아직 뜨지 않았을 수 있다. 만날 기한까지 다시 두드린다.
                if (_now >= _retryAt) Knock();
                return;
            }

            _entry.Update(_now);
            if (_entry.State == RoomEntryState.Entering) return;
            if (_entry.State == RoomEntryState.Closed)
            {
                RoomFailure failure = _entry.Failure;
                int detail = _entry.Detail;
                _entry = null;
                bool isNoRoomYet = !IsHost && (failure == RoomFailure.BadCode || failure == RoomFailure.TimedOut);
                if (isNoRoomYet && _now - _meetFrom < _args.MeetSeconds)
                {
                    _retryAt = _now + RetrySeconds;
                    return;
                }

                Finish(isNoRoomYet ? DuelVerdict.NoPeer : DuelVerdict.Error, "enter " + failure + " " + detail);
                return;
            }

            _transport = _entry.Channel as TransportChannel;
            _link = new NetLink(_entry.Channel);
            uint seed = _args.Seed != 0u ? _args.Seed : (uint)Stopwatch.GetTimestamp() | 1u;

            // 털은 기기 번호로 돌려 쓴다: 사람이 털의 가짓수보다 많으면 같은 털이 둘 나온다 (중계가 번호로 가른다)
            var setup = new RoomSetup(_board.Limits, _board.Identity)
            {
                Seed = seed,
                Fur = _link.LocalId % _board.Limits.FurCount,
                Rollback = _tuning,
                Rules = new RoomRules { MaxPeople = _args.People, MaxPerTeam = RoomState.SeatsPerTeam },
            };
            _room = new Room(_link, setup);
            _room.MatchStarted += OnMatchStarted;
            _room.Closed += OnClosed;
            _room.TurnedAway += OnTurnedAway;
            _report.Begin("entered").Add("code", _entry.Code).Add("host", _room.IsHost).Add("local", _room.LocalId).Add("seconds", Elapsed).End();
            Go(DuelPhase.Lobby);
        }

        private void Lobby()
        {
            TurnRoom();
            if (StopIfTurnedAwayOrLost()) return;
            if (!_isMet && _now - _meetFrom > _args.MeetSeconds)
            {
                Finish(DuelVerdict.NoPeer, "nobody came, turned away " + _room.Stats.TurnedAway);
                return;
            }

            if (_room.Status != RoomStatus.Joined) return;
            if (_pending != null)
            {
                Open();
                return;
            }

            if (_room.State.Phase != RoomPhase.Lobby) return;
            if (_args.Seat >= 0 && _room.MySeat != _args.Seat)
            {
                // 정해 준 자리로 옮긴다 (준비하기 전에). 남이 앉아 있으면 그 자리가 빌 때까지 다시 청한다.
                if (!_room.IsPending) _room.AskSeat(_args.Seat);
                return;
            }

            if (IsHost)
            {
                // 정한 수가 모여야 시작한다: 둘만 와도 열 수 있는 모양이라 먼저 시작해 버린다
                bool isFull = _room.State.PeopleCount >= _args.People;
                if (!_hasAskedStart && isFull && _room.StartBlock == RoomStartBlock.None) _hasAskedStart = _room.Start() == RoomStartBlock.None;
            }
            else if (!_room.State.IsReady(_room.MySeat) && !_room.IsPending)
            {
                // 설정이 바뀌어 준비가 풀리면 (도장) 다시 청한다
                _room.AskReady(true);
            }
        }

        private void Opening()
        {
            _board.Poll();
            TurnRoom();
            if (_board.IsOpen)
            {
                // 판을 차렸다고 방에 알리고, 모두가 차리면 함께 시작한다 (M2 S6b): 한쪽의 씬이 늦게 열려도 먼저 연 쪽이 혼자 턴을 열고 접지 않는다
                if (!_hasToldLoaded) _hasToldLoaded = _room.AskLoaded() != RoomAnswer.Busy;
                if (_room.State.IsLive)
                {
                    _board.Begin();
                    BeginMatch();
                    return;
                }
            }

            if (StopIfTurnedAwayOrLost()) return;
            if (InPhase > OpenSeconds) Finish(DuelVerdict.Timeout, "match did not open");
        }

        private void Playing(float deltaTime)
        {
            OnlineDirector match = _board.Match;
            Pick(match);
            if (!_hasEmoted && match.CanEmote) _hasEmoted = match.SendEmote((EmoteKind)(_plan.FirstTurn / OnlinePlan.TeamCount % EmoteKinds));
            Step(deltaTime);
            _steps++;
            if (match.Session != null) _halves[match.Half] = match.Session.Stats;
            Watch();

            if (match.IsFolded)
            {
                // 접힌 까닭을 적고, 접었다는 말이 상대에게 건너갈 틈을 준 뒤에 닫는다 (곧바로 닫으면 상대는 까닭 대신 끊김을 본다)
                if (double.IsNaN(_foldedAt))
                {
                    Record(match);
                    _foldedAt = _now;
                }

                if (_now - _foldedAt < FoldLingerSeconds) return;
                Finish(match.FoldReason == SessionOutcome.Desync ? DuelVerdict.Desync : (_isLost ? DuelVerdict.PeerLost : DuelVerdict.Folded), "folded " + match.FoldReason);
                return;
            }

            if (match.Stage == MatchStage.Result)
            {
                Record(match);
                _games++;
                if (_plan.Runner(match.MyTeam) == match.MyPlace) _runs++;

                // 남 없이 끝낸 판이다: 방장과 끊겨 혼자 끝냈거나, 누가 자리를 비워 AI 가 이어받았다
                if (match.IsAlone || match.IsAnyoneGone) _isLost = true;
                if (IsHost && _room.State.Phase == RoomPhase.Match) _room.EndMatch(match.WinnerTeam);
                _hasVoted = false;
                _isCounted = false;
                Go(DuelPhase.Result);
                return;
            }

            if (InPhase > MatchSeconds) Finish(DuelVerdict.Timeout, "match " + _games + " did not end, stage " + match.Stage);
        }

        private void Result(float deltaTime)
        {
            // 결과 화면에서도 경기가 링크를 돌린다 (받고 보낸다)
            Step(deltaTime);
            Watch();
            if (_isLost)
            {
                Finish(DuelVerdict.PeerLost, IsHost ? "guest gone" : "room " + _closed);
                return;
            }

            if (!_isCounted)
            {
                // 방이 결과 단계로 넘어와야 그 판이 시리즈의 어디였는지 안다 (방장이 끝을 알린다. 승수는 방의 것이다)
                if (_closed == RoomEnd.None && _room.State.Phase != RoomPhase.Result)
                {
                    if (InPhase > ResultSeconds) Finish(DuelVerdict.Timeout, "no room result, room " + _room.State.Phase);
                    return;
                }

                _isCounted = true;
                if (_closed == RoomEnd.None) Count(_room.State.Match);
            }

            if (_matches >= _args.Matches)
            {
                // 마지막 경기: 손님은 방장이 끝을 알린 것을 보고 나가고, 방장은 손님들이 나간 것을 보고 닫는다
                bool isSeen = !IsHost || _room.State.PeopleCount < RoomRules.OpenPeople;
                if (isSeen || InPhase > (IsHost ? HostLingerSeconds : GuestLingerSeconds)) Finish(DuelVerdict.Pass, "done");
                return;
            }

            if (_closed != RoomEnd.None || (IsHost && _room.State.PeopleCount < _args.People))
            {
                Finish(DuelVerdict.PeerLost, IsHost ? "guest gone" : "room " + _closed);
                return;
            }

            if (_pending != null)
            {
                Open();
                return;
            }

            if (_room.State.Phase == RoomPhase.Lobby)
            {
                // 한 판 더가 서지 않아 방으로 돌아왔다: 방에서 다시 준비하고 시작한다
                _hasAskedStart = false;
                Go(DuelPhase.Lobby);
                return;
            }

            if (!_hasVoted && _room.State.Phase == RoomPhase.Result && !_room.IsPending)
            {
                RoomAnswer answer = _room.AskVote(RoomVote.Again);
                _hasVoted = answer == RoomAnswer.Ok || answer == RoomAnswer.Sent;
            }

            if (InPhase > ResultSeconds) Finish(DuelVerdict.Timeout, "no next match, room " + _room.State.Phase);
        }

        // 방에 있는 동안의 한 프레임: 받고, 방이 돌고, 보낸다. 입장은 방이 살아 있는지 본다.
        private void TurnRoom()
        {
            _link.Pump(_now);
            _room.Tick(_now);
            _link.Flush();
            _entry.Update(_now);
            if (_room.State.PeopleCount >= _args.People) _isMet = true;
        }

        // 경기 중의 방: 링크는 경기가 돌렸다. 방은 알림을 내고, 입장은 방이 살아 있는지 본다.
        private void Watch()
        {
            _room.Tick(_now);
            _entry.Update(_now);
            // 마지막 판의 결과까지 간 뒤에 상대가 나가는 것은 끝난 것이지 잃은 것이 아니다
            if (_matches >= _args.Matches) return;
            if (_closed != RoomEnd.None || (IsHost && _isMet && _room.State.PeopleCount < _args.People)) _isLost = true;
        }

        private bool StopIfTurnedAwayOrLost()
        {
            // 방장이 받지 않으면 손님의 방은 그 까닭으로 닫힌다 (버전, 결정성 부류, 방이 참, 경기 중)
            if (_closed >= RoomEnd.Version && _closed <= RoomEnd.MatchRunning)
            {
                Finish(DuelVerdict.TurnedAway, _closed + " hostBuild " + _room.HostBuild);
                return true;
            }

            if (_closed != RoomEnd.None)
            {
                Finish(_isMet ? DuelVerdict.PeerLost : DuelVerdict.NoPeer, "room " + _closed);
                return true;
            }

            if (IsHost && _isMet && _room.State.PeopleCount < _args.People)
            {
                Finish(DuelVerdict.PeerLost, "guest gone");
                return true;
            }

            return false;
        }

        private void Open()
        {
            _plan = _pending;
            _pending = null;
            _report.Begin("match").Add("number", _games).Add("seed", _plan.Seed).Add("course", _plan.Course).Add("level", _plan.Level)
                .Add("first", _plan.FirstTeam).Add("delay", _plan.Delay).Add("turn", _plan.FirstTurn).Add("seconds", Elapsed).End();
            _board.Open(_plan, _link, _tuning, _clock);
            _hasToldLoaded = false;
            Go(DuelPhase.Opening);
        }

        private void BeginMatch()
        {
            Array.Clear(_costs, 0, _costs.Length);
            Array.Clear(_halves, 0, _halves.Length);
            _steps = 0;
            _costSum = 0.0;
            _costMax = 0.0;
            _frameMax = 0.0;
            _hasEmoted = false;
            _foldedAt = double.NaN;
            _matchAt = _now;
            Go(DuelPhase.Playing);
        }

        private void Step(float deltaTime)
        {
            _watch.Restart();
            _board.Step(deltaTime, _now);
            _watch.Stop();
            if (Phase != DuelPhase.Playing) return;
            double ms = _watch.Elapsed.TotalMilliseconds;
            int bucket = (int)(ms / CostBucketMs);
            _costs[bucket > CostBuckets ? CostBuckets : bucket]++;
            _costSum += ms;
            if (ms > _costMax) _costMax = ms;
            if (deltaTime * MsPerSecond > _frameMax) _frameMax = deltaTime * MsPerSecond;
        }

        // 대진 카드의 사람: 판마다 다른 소품을 고르고 때가 되면 잠근다 (다섯 가지가 고루 나온다)
        private void Pick(OnlineDirector match)
        {
            if (!match.IsPicking || match.IsPickLocked) return;
            int shift = IsHost ? 0 : GuestItemShift + _link.LocalId - 1;
            var pick = (ItemKind)(1 + (((_plan.FirstTurn / OnlinePlan.TeamCount) + shift) % ItemKinds));
            if (match.PlayerItem != pick) match.PickItem(pick);
            if (match.StageTime >= (IsHost ? HostLockAt : GuestLockAt)) match.LockPick();
        }

        private void Record(OnlineDirector match)
        {
            for (int half = 0; half < _halves.Length; half++)
            {
                SessionStats stats = _halves[half];
                if (stats == null) continue;
                _badWords += stats.Broken;
                _report.Begin("half").Add("match", _games).Add("half", half).AddHex("end", match.EndHash(half))
                    .Add("frames", stats.Frames).Add("updates", stats.Updates)
                    .Add("rollbacks", stats.Rollbacks).Add("resim", stats.ResimulatedFrames).Add("deepest", stats.DeepestRollback)
                    .Add("stalls", stats.Stalls).Add("stalledUpdates", stats.StalledUpdates).Add("stalledSec", stats.StalledSeconds).Add("longestStall", stats.LongestStall)
                    .Add("windowEnd", stats.WindowEndUpdates).Add("snaps", stats.ClockSnaps).Add("droppedFrames", stats.DroppedFrames)
                    .Add("hashes", stats.HashesChecked).Add("hashesSkipped", stats.HashesSkipped).Add("unacked", stats.LongestUnacked)
                    .Add("felt", stats.EventsFelt).Add("late", stats.EventsLate).Add("retracted", stats.EventsRetracted)
                    .Add("broken", stats.Broken).Add("deferred", stats.InputsDeferred).Add("packets", stats.PacketsSent).Add("bytes", stats.BytesSent).End();
            }

            _report.Begin("result").Add("match", _games).Add("seed", _plan.Seed).Add("course", _plan.Course).Add("delay", _plan.Delay)
                .AddHex("hash0", match.EndHash(0)).AddHex("hash1", match.EndHash(1)).Add("won", match.PlayerWon)
                .Add("alone", match.IsAlone).Add("gone", match.IsAnyoneGone).Add("folded", match.IsFolded ? match.FoldReason.ToString() : "-")
                .Add("item", match.PlayerItem.ToString()).Add("rival", match.RivalItem.ToString())
                .Add("place", match.MyPlace).Add("ran", _plan.Runner(match.MyTeam) == match.MyPlace).Add("winner", match.IsFolded ? -1 : match.WinnerTeam)
                .Add("steps", _steps).Add("matchSec", _now - _matchAt)
                .Add("stepMsAvg", _steps > 0 ? _costSum / _steps : 0.0).Add("stepMsP95", CostAt(Percentile)).Add("stepMsMax", _costMax).Add("frameMsMax", _frameMax)
                .Add("seconds", Elapsed).End();
        }

        // 방이 알린 그 판의 자리: 시리즈의 몇째 판이었고 승수가 어떻게 됐는가. 시리즈가 끝났으면 한 경기를 마친 것이다.
        private void Count(RoomMatch match)
        {
            _report.Begin("series").Add("match", _games - 1).Add("number", match.Number).Add("games", match.Games).Add("game", match.Game)
                .Add("winner", match.Winner).Add("wins0", match.Wins(0)).Add("wins1", match.Wins(1))
                .Add("runner0", match.Runner(0)).Add("runner1", match.Runner(1)).Add("over", match.IsSeriesOver)
                .Add("runs", _runs).Add("seconds", Elapsed).End();
            if (match.IsSeriesOver) _matches++;
        }

        private double CostAt(double share)
        {
            long want = (long)Math.Ceiling(_steps * share);
            long seen = 0;
            for (int i = 0; i < _costs.Length; i++)
            {
                seen += _costs[i];
                if (seen >= want) return (i + 1) * CostBucketMs;
            }

            return 0.0;
        }

        private void Finish(DuelVerdict verdict, string note)
        {
            DuelPhase was = Phase;
            Phase = DuelPhase.Done;
            if (_room != null)
            {
                RoomStats room = _room.Stats;
                _badWords += room.Broken + room.Unknown + room.Unwelcome;
                _report.Begin("room").Add("status", _room.Status.ToString()).Add("end", _closed.ToString()).Add("phase", _room.State.Phase.ToString())
                    .Add("people", _room.State.PeopleCount).Add("broken", room.Broken).Add("unknown", room.Unknown).Add("unwelcome", room.Unwelcome)
                    .Add("rejected", room.Rejected).Add("stale", room.Stale).Add("statesSent", room.StatesSent).Add("statesApplied", room.StatesApplied)
                    .Add("turnedAway", room.TurnedAway).Add("dropped", room.Dropped).Add("departed", room.Departed).End();
            }

            if (_link != null)
            {
                LinkStats link = _link.Stats;
                _badWords += link.Broken + link.Stray;
                _report.Begin("link").Add("sent", link.PacketsSent).Add("bytes", link.BytesSent).Add("received", link.PacketsReceived)
                    .Add("broken", link.Broken).Add("stray", link.Stray).Add("held", link.Held).Add("heldExpired", link.HeldExpired).Add("heldEvicted", link.HeldEvicted)
                    .Add("offTurn", link.OffTurnDropped).Add("staleDropped", link.StaleDropped).Add("roomDropped", link.RoomDropped)
                    .Add("retries", link.ReliableRetries).Add("reliableDropped", link.ReliableDropped).Add("overflowed", link.ReliableOverflowed)
                    .Add("longestQueue", link.LongestQueue).Add("emotes", link.EmotesHeard).Add("picks", link.PicksHeard).End();
            }

            if (_transport != null && _entry != null && _entry.State == RoomEntryState.Open)
            {
                TransportStats wire = _transport.ReadStats();
                _report.Begin("transport").Add("packetsSent", wire.PacketsSent).Add("bytesSent", wire.BytesSent).Add("packetsReceived", wire.PacketsReceived)
                    .Add("bytesReceived", wire.BytesReceived).Add("busy", wire.Busy).Add("oversized", wire.Oversized).Add("earlyDropped", wire.EarlyDropped)
                    .Add("stray", wire.Stray).Add("refused", wire.Refused).End();
            }

            _report.Begin("errors").Add("exceptions", _exceptions).Add("badWords", _badWords).Add("first", _firstException).End();
            if (verdict == DuelVerdict.Pass && _exceptions > 0) verdict = DuelVerdict.Error;
            if (verdict == DuelVerdict.Pass && _badWords > 0) verdict = DuelVerdict.BadWords;
            if (verdict == DuelVerdict.Pass && _matches < _args.Matches) verdict = DuelVerdict.Error;
            _report.Close(verdict, note + " (in " + was + ", matches " + _matches + "/" + _args.Matches + ")", Elapsed);

            if (_room != null)
            {
                _room.MatchStarted -= OnMatchStarted;
                _room.Closed -= OnClosed;
                _room.TurnedAway -= OnTurnedAway;
                if (_room.Status != RoomStatus.Closed) _room.Leave();
            }

            _entry?.Close();
        }

        private void Go(DuelPhase phase)
        {
            Phase = phase;
            _phaseAt = _now;
        }

        private void OnMatchStarted(RoomMatch match)
        {
            // 조건은 방의 것이라 다음 상태에 덮인다: 알림 안에서 차림으로 옮긴다
            _pending = RoomPlans.PlanOf(match);
            _hasAskedStart = false;
        }

        private void OnClosed(RoomEnd end)
        {
            _closed = end;
        }

        // 방장만 듣는다: 받지 않은 기기와 그 까닭을 적어 둔다 (방장은 다음 손님을 기다린다)
        private void OnTurnedAway(RoomEnd reason, int build)
        {
            _report.Begin("turnedAway").Add("reason", reason.ToString()).Add("build", build).Add("seconds", Elapsed).End();
        }
    }
}
