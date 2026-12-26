namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 방의 규칙 (M2 §3.7): 누가 무엇을 할 수 있는가, 하면 상태가 어떻게 바뀌는가, 어떤 모양일 때 시작할 수 있는가.
    /// 방장은 모든 청 (제 것도) 을 Judge 로 검사한 뒤 Apply 한다. 손님은 제 상태의 사본에 같은 Judge 를 물어 단추를 켜고 끈다.
    /// 상태를 쥐지 않는다.
    /// <para>
    /// 모양은 사람 2–4명의 아무 조합이다 (M2 D4): 1:1, 2:2, 둘 대 하나와 AI, 협동 (둘 대 AI 팀). 빈자리는 AI 가 앉는다.
    /// 어디까지 여는가는 방을 만드는 쪽이 MaxPeople 과 MaxPerTeam 으로 정한다 (기본은 1:1 이다).
    /// </para>
    /// </summary>
    public sealed class RoomRules
    {
        /// <summary>경기를 열 수 있는 가장 적은 사람 수.</summary>
        public const int OpenPeople = 2;

        /// <summary>
        /// 방에 들어올 수 있는 사람 수 (방장 포함, 자리 수 이하). 방 서비스에 청하는 기기 수도 이것이다. 넘는 손님은 방장이 받지 않는다 (RoomEnd.RoomFull).
        /// </summary>
        public int MaxPeople { get; set; } = OpenPeople;

        /// <summary>
        /// 한 팀에 사람이 이만큼까지 앉은 모양으로 시작할 수 있다 (1 이나 2). 1 이면 1:1 만 열린다. 2 면 모든 조합이 열린다:
        /// 한 팀에 사람이 둘인 경기는 3판 2선승의 시리즈가 되고 (RoomMatch), 사람이 없는 팀은 AI 둘이 한다 (협동).
        /// </summary>
        public int MaxPerTeam { get; set; } = 1;

        /// <summary>
        /// 지금의 자리 모양으로 경기를 열 수 있는가. 사람이 모자라면 NeedPeople, 한 팀에 사람이 MaxPerTeam 보다 많으면 ModeClosed.
        /// </summary>
        public RoomStartBlock ShapeBlock(RoomState state)
        {
            int a = state.PeopleOn(0);
            int b = state.PeopleOn(1);
            if (a + b < OpenPeople) return RoomStartBlock.NeedPeople;
            return a <= MaxPerTeam && b <= MaxPerTeam ? RoomStartBlock.None : RoomStartBlock.ModeClosed;
        }

        /// <summary>
        /// 그 기기가 그 일을 해도 되는가. 방장의 판정이 진실이고 (hostId 는 방장의 기기 번호), 값은 남이 보낸 것이라 범위부터 본다.
        /// Start 는 방장인지와 단계만 본다: 모양과 준비는 방의 StartBlock 이 따로 말한다.
        /// </summary>
        public RoomAnswer Judge(RoomState state, RoomLimits limits, int peer, int hostId, RoomAsk ask, int a, int b)
        {
            int seat = state.SeatOf(peer);
            if (seat == RoomState.NoSeat) return RoomAnswer.NotJoined;
            bool isHost = peer == hostId;
            switch (ask)
            {
                case RoomAsk.Seat:
                    if (state.Phase != RoomPhase.Lobby) return RoomAnswer.WrongPhase;
                    if (a < 0 || a >= RoomState.SeatCount) return RoomAnswer.Invalid;
                    if (state.IsReady(seat)) return RoomAnswer.Locked;
                    return a != seat && state.IsHuman(a) ? RoomAnswer.SeatTaken : RoomAnswer.Ok;
                case RoomAsk.Fur:
                    if (state.Phase != RoomPhase.Lobby) return RoomAnswer.WrongPhase;
                    if (a < 0 || a >= limits.FurCount) return RoomAnswer.Invalid;
                    return state.IsReady(seat) ? RoomAnswer.Locked : RoomAnswer.Ok;
                case RoomAsk.Mate:
                    if (state.Phase != RoomPhase.Lobby) return RoomAnswer.WrongPhase;
                    if (a < 0 || a >= RoomState.SeatCount || b < 0 || b >= limits.MateCount) return RoomAnswer.Invalid;
                    if (state.IsHuman(a) || Chooser(state, a, hostId) != peer) return RoomAnswer.NotYours;
                    if (state.IsReady(seat)) return RoomAnswer.Locked;
                    int holder = state.SeatOfMate(b);
                    return holder != RoomState.NoSeat && holder != a && Chooser(state, holder, hostId) != peer && HasPerson(state, holder)
                        ? RoomAnswer.MateTaken
                        : RoomAnswer.Ok;
                case RoomAsk.Ready:
                    if (state.Phase != RoomPhase.Lobby) return RoomAnswer.WrongPhase;

                    // 방장에게는 준비가 없다
                    if (a < 0 || a > 1 || isHost) return RoomAnswer.Invalid;
                    return a == 1 && b != state.Stamp ? RoomAnswer.Stale : RoomAnswer.Ok;
                case RoomAsk.Vote:
                    if (state.Phase != RoomPhase.Result) return RoomAnswer.WrongPhase;
                    return a >= (int)RoomVote.Again && a <= (int)RoomVote.Follow ? RoomAnswer.Ok : RoomAnswer.Invalid;
                case RoomAsk.Course:
                    if (!isHost) return RoomAnswer.NotHost;
                    if (state.Phase != RoomPhase.Lobby) return RoomAnswer.WrongPhase;
                    return a == RoomState.AnyCourse || limits.HasCourse(a) ? RoomAnswer.Ok : RoomAnswer.Invalid;
                case RoomAsk.Gentle:
                    if (!isHost) return RoomAnswer.NotHost;
                    if (state.Phase != RoomPhase.Lobby) return RoomAnswer.WrongPhase;
                    return a == 0 || a == 1 ? RoomAnswer.Ok : RoomAnswer.Invalid;
                case RoomAsk.Start:
                    if (!isHost) return RoomAnswer.NotHost;
                    return state.Phase == RoomPhase.Lobby ? RoomAnswer.Ok : RoomAnswer.WrongPhase;
                case RoomAsk.EndMatch:
                    if (!isHost) return RoomAnswer.NotHost;
                    if (state.Phase != RoomPhase.Match) return RoomAnswer.WrongPhase;
                    return a >= 0 && a <= RoomMatch.Voided ? RoomAnswer.Ok : RoomAnswer.Invalid;
                case RoomAsk.Loaded:
                    if (state.Phase != RoomPhase.Match) return RoomAnswer.WrongPhase;

                    // 앞 경기를 열었다는 말이 새 경기가 시작된 뒤에 닿았다
                    return a == (state.Match.Number & byte.MaxValue) ? RoomAnswer.Ok : RoomAnswer.Stale;
                default:
                    return RoomAnswer.Invalid;
            }
        }

        /// <summary>
        /// Judge 가 Ok 라고 한 일을 상태에 넣는다 (Seat, Fur, Mate, Ready, Vote, Course, Gentle, Loaded). 경기에 닿는 설정이 바뀌면 도장이 바뀌고 모두의 준비가 풀린다.
        /// 바뀐 것이 있으면 참이다 (같은 값을 다시 고른 것은 거짓).
        /// </summary>
        public bool Apply(RoomState state, int peer, RoomAsk ask, int a, int b)
        {
            int seat = state.SeatOf(peer);
            switch (ask)
            {
                case RoomAsk.Seat:
                    if (a == seat) return false;

                    // 자리를 맞바꾼다: 가는 자리의 AI 가 내가 있던 자리로 온다 (고양이가 겹치지 않는다)
                    int mate = state.Mate(a);
                    state.SetHuman(a, peer, state.Fur(seat));
                    state.SetAi(seat, mate);
                    state.Restamp();
                    return true;
                case RoomAsk.Fur:
                    if (state.Fur(seat) == a) return false;
                    state.SetFur(seat, a);
                    return true;
                case RoomAsk.Mate:
                    if (state.Mate(a) == b) return false;

                    // 그 고양이를 다른 AI 자리가 쥐고 있으면 맞바꾼다 (Judge 가 남의 짝꿍은 이미 걸렀다)
                    int holder = state.SeatOfMate(b);
                    if (holder != RoomState.NoSeat) state.SetAi(holder, state.Mate(a));
                    state.SetAi(a, b);
                    state.Restamp();
                    return true;
                case RoomAsk.Ready:
                    if (state.IsReady(seat) == (a == 1)) return false;
                    state.SetReady(seat, a == 1);
                    return true;
                case RoomAsk.Vote:
                    if (state.Vote(seat) == (RoomVote)a) return false;
                    state.SetVote(seat, (RoomVote)a);
                    return true;
                case RoomAsk.Course:
                    if (state.Course == a) return false;
                    state.Course = a;
                    state.Restamp();
                    return true;
                case RoomAsk.Gentle:
                    if (state.IsGentle == (a == 1)) return false;
                    state.IsGentle = a == 1;
                    state.Restamp();
                    return true;
                case RoomAsk.Loaded:
                    if (state.IsLoaded(seat)) return false;
                    state.SetLoaded(seat, true);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>새로 들어온 사람이 앉을 자리: 팀을 번갈아 채운다 (0, 2, 1, 3). 둘이 들어오면 서로 다른 팀이 된다. 없으면 NoSeat.</summary>
        public int FreeSeat(RoomState state)
        {
            for (int i = 0; i < RoomState.SeatCount; i++)
            {
                int seat = ((i % RoomState.TeamCount) * RoomState.SeatsPerTeam) + (i / RoomState.TeamCount);
                if (!state.IsHuman(seat)) return seat;
            }

            return RoomState.NoSeat;
        }

        /// <summary>어느 AI 자리도 쥐지 않은 가장 앞의 고양이.</summary>
        public int FreeMate(RoomState state, RoomLimits limits)
        {
            for (int mate = 0; mate < limits.MateCount; mate++)
            {
                if (state.SeatOfMate(mate) == RoomState.NoSeat) return mate;
            }

            return RoomState.NoMate;
        }

        // 그 AI 자리의 고양이를 고르는 사람: 같은 팀의 사람, 그 팀에 사람이 없으면 방장
        private static int Chooser(RoomState state, int aiSeat, int hostId)
        {
            int team = RoomState.TeamOf(aiSeat);
            for (int seat = team * RoomState.SeatsPerTeam; seat < (team + 1) * RoomState.SeatsPerTeam; seat++)
            {
                if (state.IsHuman(seat)) return state.Peer(seat);
            }

            return hostId;
        }

        // 그 AI 자리의 팀에 사람이 있는가 (누군가의 짝꿍인가)
        private static bool HasPerson(RoomState state, int aiSeat)
        {
            return state.PeopleOn(RoomState.TeamOf(aiSeat)) > 0;
        }
    }
}
