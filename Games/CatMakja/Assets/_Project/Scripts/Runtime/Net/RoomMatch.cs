using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 방장이 시작한 경기 하나의 조건 (M2 §3.7). 시작하는 순간의 방을 굳힌 것이라, 그 뒤에 누가 나가 자리가 바뀌어도 그대로다.
    /// 방의 상태에 실려 모든 기기가 같은 값을 받고, 게임 쪽 (RoomPlans) 이 여기서 온라인 경기의 차림 (OnlinePlan) 을 만든다.
    /// <para>
    /// 경기는 시리즈의 한 판이다 (M2 D5). 시작할 때 어느 팀이든 사람이 둘이면 3판 2선승이고 아니면 한 판이다. 길이는 시리즈가 시작될 때 굳는다:
    /// 도중에 누가 나가도 그대로다. 판마다 팀에서 달리는 자리 (Runner) 가 바뀐다: 사람이 있는 팀은 사람끼리, 없는 팀은 AI 둘이 번갈아 달린다.
    /// 몇째 판인지, 승수, 달리는 자리는 방장만 정해 싣는다 (모든 기기에서 같다).
    /// </para>
    /// </summary>
    public sealed class RoomMatch
    {
        /// <summary>선에 실리는 입력 지연의 한도 (프레임).</summary>
        public const int MaxDelay = 15;

        /// <summary>시리즈의 길이: 한 판이거나 (팀마다 사람이 하나 이하), 3판 2선승이다 (한 팀에 사람이 둘).</summary>
        public const int SingleGame = 1;
        public const int SeriesGames = 3;

        /// <summary>이긴 팀의 자리에 오는 값: 아직 하는 중, 이긴 팀 없이 끝났다 (접혔다. 그 판은 다시 한다).</summary>
        public const int Undecided = -1;
        public const int Voided = 2;

        private readonly int[] _peer = new int[RoomState.SeatCount];
        private readonly int[] _fur = new int[RoomState.SeatCount];
        private readonly int[] _mate = new int[RoomState.SeatCount];
        private readonly ItemKind[] _item = new ItemKind[RoomState.SeatCount];
        private readonly int[] _wins = new int[RoomState.TeamCount];
        private readonly int[] _runner = { 0, RoomState.SeatsPerTeam };

        /// <summary>이 방의 몇째 경기인가 (0 부터). 한 판 더마다 하나씩 오른다.</summary>
        public int Number { get; internal set; }

        /// <summary>경기의 씨앗. 방의 씨앗과 경기 번호에서 나와 경기마다 다르다.</summary>
        public uint Seed { get; internal set; }

        /// <summary>코스 번호 ("아무거나" 는 방장이 씨앗으로 골라 여기에 적는다).</summary>
        public int Course { get; internal set; }

        /// <summary>AI 의 수준 번호.</summary>
        public int Level { get; internal set; }

        /// <summary>전반에 달리는 팀. 한 판 더마다 바뀐다.</summary>
        public int FirstTeam { get; internal set; }

        /// <summary>전반의 턴 번호 (0..255). 경기마다 둘씩 올라 앞 경기와 겹치지 않는다. 소품 고르기의 판 번호도 이것이다.</summary>
        public int FirstTurn { get; internal set; }

        /// <summary>입력 지연 D (프레임).</summary>
        public int Delay { get; internal set; }

        /// <summary>이 시리즈가 몇 판까지 가는가 (SingleGame 이나 SeriesGames).</summary>
        public int Games { get; internal set; } = SingleGame;

        /// <summary>이 시리즈의 몇째 판인가 (0 부터). 접힌 판은 같은 번호로 다시 한다.</summary>
        public int Game { get; internal set; }

        /// <summary>이 판을 이긴 팀. 하는 중이면 Undecided, 이긴 팀 없이 끝났으면 Voided. 방장이 경기를 끝내며 적는다.</summary>
        public int Winner { get; internal set; } = Undecided;

        /// <summary>시리즈를 가져가는 승수.</summary>
        public int WinsNeeded => (Games / 2) + 1;

        /// <summary>시리즈가 끝났는가 (어느 팀이 필요한 만큼 이겼다).</summary>
        public bool IsSeriesOver => _wins[0] >= WinsNeeded || _wins[1] >= WinsNeeded;

        /// <summary>그 팀이 이 시리즈에서 이긴 판 수 (끝난 이 판까지).</summary>
        public int Wins(int team)
        {
            return _wins[team];
        }

        /// <summary>이 판에 그 팀에서 달리는 자리 (방의 자리 번호). 같은 팀의 다른 자리는 막기만 하고, 그 자리가 사람이면 팀이 달리는 턴에 쉰다.</summary>
        public int Runner(int team)
        {
            return _runner[team];
        }

        /// <summary>그 자리의 사람 (기기 번호). AI 면 RoomState.NoPeer.</summary>
        public int Peer(int seat)
        {
            return _peer[seat];
        }

        /// <summary>그 자리의 사람이 고른 털.</summary>
        public int Fur(int seat)
        {
            return _fur[seat];
        }

        /// <summary>그 자리의 AI 고양이. 사람이면 RoomState.NoMate.</summary>
        public int Mate(int seat)
        {
            return _mate[seat];
        }

        /// <summary>그 자리가 들고 가는 소품.</summary>
        public ItemKind Item(int seat)
        {
            return _item[seat];
        }

        /// <summary>그 팀의 사람 수.</summary>
        public int PeopleOn(int team)
        {
            int count = 0;
            for (int seat = 0; seat < RoomState.SeatCount; seat++)
            {
                if (RoomState.TeamOf(seat) == team && _peer[seat] != RoomState.NoPeer) count++;
            }

            return count;
        }

        internal void SetSeat(int seat, int peer, int fur, int mate, ItemKind item)
        {
            _peer[seat] = peer;
            _fur[seat] = fur;
            _mate[seat] = mate;
            _item[seat] = item;
        }

        internal void SetSeries(int games, int game, int winsA, int winsB, int winner)
        {
            Games = games;
            Game = game;
            _wins[0] = winsA;
            _wins[1] = winsB;
            Winner = winner;
        }

        internal void SetRunner(int team, int seat)
        {
            _runner[team] = seat;
        }

        /// <summary>
        /// 시리즈의 칸들이 서로 맞는가 (남이 보낸 값을 읽은 뒤에 본다). isOver 는 그 판이 끝난 단계 (Result) 인가다.
        /// 길이는 둘 중 하나, 승수는 필요한 만큼까지, 판 번호는 끝난 판 수와 같다. 달리는 자리는 제 팀의 자리이고, 팀에 사람이 있으면 사람이다.
        /// </summary>
        internal bool IsSound(bool isOver)
        {
            if (Games != SingleGame && Games != SeriesGames) return false;
            int need = WinsNeeded;
            int played = _wins[0] + _wins[1];
            if (_wins[0] > need || _wins[1] > need || (_wins[0] == need && _wins[1] == need)) return false;
            if (isOver)
            {
                if (Winner == Voided)
                {
                    if (IsSeriesOver || Game != played) return false;
                }
                else
                {
                    // 이 판을 이긴 팀이 마지막 한 판을 가져갔다: 그 전에는 누구도 다 이기지 않았다
                    if (Winner != 0 && Winner != 1) return false;
                    if (_wins[Winner] < 1 || _wins[1 - Winner] >= need || Game != played - 1) return false;
                }
            }
            else if (Winner != Undecided || IsSeriesOver || Game != played)
            {
                return false;
            }

            for (int team = 0; team < RoomState.TeamCount; team++)
            {
                int seat = _runner[team];
                if (seat < 0 || seat >= RoomState.SeatCount || RoomState.TeamOf(seat) != team) return false;
                if (_peer[seat] == RoomState.NoPeer && PeopleOn(team) > 0) return false;
            }

            return true;
        }

        internal bool SameSeries(RoomMatch other)
        {
            return Games == other.Games && Game == other.Game && Winner == other.Winner && _wins[0] == other._wins[0] && _wins[1] == other._wins[1]
                && _runner[0] == other._runner[0] && _runner[1] == other._runner[1];
        }

        internal void CopyFrom(RoomMatch other)
        {
            Number = other.Number;
            Seed = other.Seed;
            Course = other.Course;
            Level = other.Level;
            FirstTeam = other.FirstTeam;
            FirstTurn = other.FirstTurn;
            Delay = other.Delay;
            SetSeries(other.Games, other.Game, other._wins[0], other._wins[1], other.Winner);
            _runner[0] = other._runner[0];
            _runner[1] = other._runner[1];
            for (int seat = 0; seat < RoomState.SeatCount; seat++)
            {
                SetSeat(seat, other._peer[seat], other._fur[seat], other._mate[seat], other._item[seat]);
            }
        }
    }
}
