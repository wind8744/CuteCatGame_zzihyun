using CatGames.CatMakja.Sim;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 방의 상태 (M2 §3.7). 방장의 것이 진실이고 손님은 방장이 통째로 보낸 것을 그대로 쥔다. 자리는 넷이다: 팀 둘에 둘씩 (자리 0·1 이 팀 0, 2·3 이 팀 1).
    /// 자리마다 사람 (기기 번호, 털, 준비, 결과 뒤의 뜻) 이나 AI (고양이) 가 앉는다. AI 의 고양이는 서로 겹치지 않는다.
    /// 화면은 읽기만 한다. 바꾸는 것은 방장의 방 (Room) 이 규칙 (RoomRules) 으로만 한다.
    /// </summary>
    public sealed class RoomState
    {
        public const int SeatCount = 4;
        public const int TeamCount = 2;
        public const int SeatsPerTeam = 2;

        /// <summary>사람이 없는 자리의 기기 번호, 사람이 앉은 자리의 고양이, 찾지 못한 자리.</summary>
        public const int NoPeer = -1;
        public const int NoMate = -1;
        public const int NoSeat = -1;

        /// <summary>코스 "아무거나": 시작할 때 방장이 씨앗으로 고른다.</summary>
        public const int AnyCourse = 255;

        private const int ReadyBit = 1;
        private const int VoteShift = 1;
        private const int VoteMask = 3;
        private const int LoadedBit = 1 << 3;
        private const int FlagsMask = ReadyBit | (VoteMask << VoteShift) | LoadedBit;

        private readonly int[] _peer = { NoPeer, NoPeer, NoPeer, NoPeer };
        private readonly int[] _fur = new int[SeatCount];
        private readonly int[] _mate = new int[SeatCount];
        private readonly bool[] _ready = new bool[SeatCount];
        private readonly RoomVote[] _vote = new RoomVote[SeatCount];
        private readonly bool[] _loaded = new bool[SeatCount];

        /// <summary>방장이 상태를 바꿀 때마다 오른다. 손님은 더 새것만 받는다.</summary>
        public uint Revision { get; internal set; }

        public RoomPhase Phase { get; internal set; }

        /// <summary>
        /// 설정의 도장: 경기에 닿는 설정 (자리, 짝꿍, 코스) 이 바뀔 때마다 달라지고 그때 모두의 준비가 풀린다.
        /// 준비는 "이 도장의 설정을 보고 준비했다" 로 보낸다: 그 사이 설정이 바뀌었으면 방장이 받지 않는다.
        /// </summary>
        public int Stamp { get; internal set; }

        /// <summary>고른 코스의 번호나 AnyCourse.</summary>
        public int Course { get; internal set; } = AnyCourse;

        /// <summary>
        /// 협동의 AI 를 순한 수준으로 두는가 (방장이 고른다. M2 D4). 협동으로 시작할 때만 쓰인다 (IsCoop): 사람끼리 겨루는 경기의 AI 는 늘 보통이다.
        /// </summary>
        public bool IsGentle { get; internal set; }

        /// <summary>시작한 경기의 조건. Phase 가 Lobby 가 아닐 때만 뜻이 있다.</summary>
        public RoomMatch Match { get; } = new RoomMatch();

        /// <summary>그 자리의 팀.</summary>
        public static int TeamOf(int seat)
        {
            return seat / SeatsPerTeam;
        }

        /// <summary>그 자리의 사람 (기기 번호). AI 면 NoPeer.</summary>
        public int Peer(int seat)
        {
            return _peer[seat];
        }

        public bool IsHuman(int seat)
        {
            return _peer[seat] != NoPeer;
        }

        /// <summary>그 자리의 사람이 고른 털.</summary>
        public int Fur(int seat)
        {
            return _fur[seat];
        }

        /// <summary>그 자리의 AI 고양이. 사람이면 NoMate.</summary>
        public int Mate(int seat)
        {
            return _mate[seat];
        }

        public bool IsReady(int seat)
        {
            return _ready[seat];
        }

        public RoomVote Vote(int seat)
        {
            return _vote[seat];
        }

        /// <summary>그 자리의 사람이 시작한 경기를 다 열었는가 (Phase 가 Match 일 때만 뜻이 있다).</summary>
        public bool IsLoaded(int seat)
        {
            return _loaded[seat];
        }

        /// <summary>
        /// 시작한 경기가 흐르는가: 방의 사람이 모두 그 경기를 열었다. 그 전에는 누구도 경기를 시작하지 않는다 (먼저 연 기기는 기다린다).
        /// </summary>
        public bool IsLive
        {
            get
            {
                if (Phase != RoomPhase.Match) return false;
                for (int seat = 0; seat < SeatCount; seat++)
                {
                    if (_peer[seat] != NoPeer && !_loaded[seat]) return false;
                }

                return true;
            }
        }

        /// <summary>그 기기의 사람이 앉은 자리. 방에 없으면 NoSeat.</summary>
        public int SeatOf(int peer)
        {
            if (peer == NoPeer) return NoSeat;
            for (int seat = 0; seat < SeatCount; seat++)
            {
                if (_peer[seat] == peer) return seat;
            }

            return NoSeat;
        }

        /// <summary>그 고양이를 쥔 AI 의 자리. 없으면 NoSeat.</summary>
        public int SeatOfMate(int mate)
        {
            if (mate == NoMate) return NoSeat;
            for (int seat = 0; seat < SeatCount; seat++)
            {
                if (_peer[seat] == NoPeer && _mate[seat] == mate) return seat;
            }

            return NoSeat;
        }

        public int PeopleCount => PeopleOn(0) + PeopleOn(1);

        /// <summary>협동의 모양인가: 사람들이 모두 한 팀이고 다른 팀은 AI 둘이다.</summary>
        public bool IsCoop => PeopleCount > 1 && (PeopleOn(0) == 0 || PeopleOn(1) == 0);

        /// <summary>그 팀의 사람 수.</summary>
        public int PeopleOn(int team)
        {
            int count = 0;
            for (int seat = team * SeatsPerTeam; seat < (team + 1) * SeatsPerTeam; seat++)
            {
                if (_peer[seat] != NoPeer) count++;
            }

            return count;
        }

        /// <summary>두 상태가 같은 값인가 (모인 것을 견줄 때).</summary>
        public bool SameAs(RoomState other)
        {
            if (other == null || Revision != other.Revision || Phase != other.Phase || Stamp != other.Stamp || Course != other.Course) return false;
            if (IsGentle != other.IsGentle) return false;
            for (int seat = 0; seat < SeatCount; seat++)
            {
                if (_peer[seat] != other._peer[seat] || _fur[seat] != other._fur[seat] || _mate[seat] != other._mate[seat]) return false;
                if (_ready[seat] != other._ready[seat] || _vote[seat] != other._vote[seat] || _loaded[seat] != other._loaded[seat]) return false;
            }

            if (Phase == RoomPhase.Lobby) return true;
            RoomMatch a = Match;
            RoomMatch b = other.Match;
            if (a.Number != b.Number || a.Seed != b.Seed || a.Course != b.Course || a.Level != b.Level) return false;
            if (a.FirstTeam != b.FirstTeam || a.FirstTurn != b.FirstTurn || a.Delay != b.Delay || !a.SameSeries(b)) return false;
            for (int seat = 0; seat < SeatCount; seat++)
            {
                if (a.Peer(seat) != b.Peer(seat) || a.Fur(seat) != b.Fur(seat) || a.Mate(seat) != b.Mate(seat) || a.Item(seat) != b.Item(seat)) return false;
            }

            return true;
        }

        internal void SetHuman(int seat, int peer, int fur)
        {
            _peer[seat] = peer;
            _fur[seat] = fur;
            _mate[seat] = NoMate;
            _ready[seat] = false;
            _vote[seat] = RoomVote.None;
            _loaded[seat] = false;
        }

        internal void SetAi(int seat, int mate)
        {
            _peer[seat] = NoPeer;
            _fur[seat] = 0;
            _mate[seat] = mate;
            _ready[seat] = false;
            _vote[seat] = RoomVote.None;
            _loaded[seat] = false;
        }

        internal void SetFur(int seat, int fur)
        {
            _fur[seat] = fur;
        }

        internal void SetReady(int seat, bool ready)
        {
            _ready[seat] = ready;
        }

        internal void SetVote(int seat, RoomVote vote)
        {
            _vote[seat] = vote;
        }

        internal void SetLoaded(int seat, bool loaded)
        {
            _loaded[seat] = loaded;
        }

        // 새 경기가 시작됐다: 아직 아무도 열지 않았다 (isOpen 이면 기다리지 않는 방이라 사람은 모두 연 것으로 친다)
        internal void ResetLoaded(bool isOpen)
        {
            for (int seat = 0; seat < SeatCount; seat++)
            {
                _loaded[seat] = isOpen && _peer[seat] != NoPeer;
            }
        }

        // 경기에 닿는 설정이 바뀌었다: 도장을 바꾸고 모두의 준비를 푼다
        internal void Restamp()
        {
            Stamp = (Stamp + 1) & byte.MaxValue;
            for (int seat = 0; seat < SeatCount; seat++)
            {
                _ready[seat] = false;
            }
        }

        internal void ClearVotes()
        {
            for (int seat = 0; seat < SeatCount; seat++)
            {
                _vote[seat] = RoomVote.None;
            }
        }

        internal void CopyFrom(RoomState other)
        {
            Revision = other.Revision;
            Phase = other.Phase;
            Stamp = other.Stamp;
            Course = other.Course;
            IsGentle = other.IsGentle;
            for (int seat = 0; seat < SeatCount; seat++)
            {
                _peer[seat] = other._peer[seat];
                _fur[seat] = other._fur[seat];
                _mate[seat] = other._mate[seat];
                _ready[seat] = other._ready[seat];
                _vote[seat] = other._vote[seat];
                _loaded[seat] = other._loaded[seat];
            }

            Match.CopyFrom(other.Match);
        }

        internal void Write(ref NetWriter w)
        {
            w.UInt(Revision);
            w.Byte((int)Phase);
            w.Byte(Stamp);
            w.Byte(Course);
            w.Byte(IsGentle ? 1 : 0);
            for (int seat = 0; seat < SeatCount; seat++)
            {
                w.Byte(_peer[seat] == NoPeer ? RoomWire.Nobody : _peer[seat]);
                w.Byte(_fur[seat]);
                w.Byte(_mate[seat] == NoMate ? RoomWire.Nobody : _mate[seat]);
                w.Byte((_ready[seat] ? ReadyBit : 0) | ((int)_vote[seat] << VoteShift) | (_loaded[seat] ? LoadedBit : 0));
            }

            if (Phase == RoomPhase.Lobby) return;
            RoomMatch m = Match;
            w.Int(m.Number);
            w.UInt(m.Seed);
            w.Byte(m.Course);
            w.Byte(m.Level);
            w.Byte(m.FirstTeam);
            w.Byte(m.FirstTurn);
            w.Byte(m.Delay);
            w.Byte(m.Games);
            w.Byte(m.Game);
            w.Byte(m.Wins(0));
            w.Byte(m.Wins(1));
            w.Byte(m.Winner == RoomMatch.Undecided ? RoomWire.Nobody : m.Winner);
            w.Byte(m.Runner(0));
            w.Byte(m.Runner(1));
            for (int seat = 0; seat < SeatCount; seat++)
            {
                w.Byte(m.Peer(seat) == NoPeer ? RoomWire.Nobody : m.Peer(seat));
                w.Byte(m.Fur(seat));
                w.Byte(m.Mate(seat) == NoMate ? RoomWire.Nobody : m.Mate(seat));
                w.Byte((int)m.Item(seat));
            }
        }

        // 방장이 보낸 상태를 읽는다. 남이 보낸 값이라 믿지 않는다: 모자라거나, 남거나, 목록을 벗어나거나, 앞뒤가 안 맞으면 거짓이다
        // (그때 이 객체의 값은 쓰지 않는다).
        internal bool TryRead(ref NetReader r, RoomLimits limits)
        {
            Revision = r.UInt();
            int phase = r.Byte();
            Stamp = r.Byte();
            Course = r.Byte();
            int gentle = r.Byte();
            if (r.IsBroken || phase > (int)RoomPhase.Result || gentle > 1) return false;
            IsGentle = gentle == 1;
            if (Course != AnyCourse && !limits.HasCourse(Course)) return false;
            Phase = (RoomPhase)phase;
            for (int seat = 0; seat < SeatCount; seat++)
            {
                int peer = r.Byte();
                int fur = r.Byte();
                int mate = r.Byte();
                int flags = r.Byte();
                if (r.IsBroken || !IsSeat(peer, fur, mate, limits) || (flags & ~FlagsMask) != 0) return false;
                var vote = (RoomVote)((flags >> VoteShift) & VoteMask);
                if (vote > RoomVote.Follow || (peer == RoomWire.Nobody && flags != 0)) return false;
                _peer[seat] = peer == RoomWire.Nobody ? NoPeer : peer;
                _fur[seat] = fur;
                _mate[seat] = mate == RoomWire.Nobody ? NoMate : mate;
                _ready[seat] = (flags & ReadyBit) != 0;
                _vote[seat] = vote;
                _loaded[seat] = (flags & LoadedBit) != 0;
            }

            if (!IsDistinct(_peer, _mate)) return false;
            if (Phase != RoomPhase.Lobby && !TryReadMatch(ref r, limits)) return false;
            return !r.IsBroken && r.Left == 0;
        }

        private bool TryReadMatch(ref NetReader r, RoomLimits limits)
        {
            RoomMatch m = Match;
            m.Number = r.Int();
            m.Seed = r.UInt();
            m.Course = r.Byte();
            m.Level = r.Byte();
            m.FirstTeam = r.Byte();
            m.FirstTurn = r.Byte();
            m.Delay = r.Byte();
            int games = r.Byte();
            int game = r.Byte();
            int winsA = r.Byte();
            int winsB = r.Byte();
            int winner = r.Byte();
            m.SetSeries(games, game, winsA, winsB, winner == RoomWire.Nobody ? RoomMatch.Undecided : winner);
            m.SetRunner(0, r.Byte());
            m.SetRunner(1, r.Byte());
            if (r.IsBroken || m.Number < 0 || !limits.HasCourse(m.Course)) return false;

            // AI 의 수준은 보통이고, 협동으로 시작한 경기만 방장이 고른 순한 수준일 수 있다
            if (m.Level != limits.Level && (m.Level != limits.GentleLevel || !IsGentle)) return false;
            if (m.FirstTeam >= TeamCount || m.Delay > RoomMatch.MaxDelay) return false;
            for (int seat = 0; seat < SeatCount; seat++)
            {
                int peer = r.Byte();
                int fur = r.Byte();
                int mate = r.Byte();
                int item = r.Byte();
                if (r.IsBroken || !IsSeat(peer, fur, mate, limits) || item >= limits.ItemCount) return false;
                m.SetSeat(seat, peer == RoomWire.Nobody ? NoPeer : peer, fur, mate == RoomWire.Nobody ? NoMate : mate, (ItemKind)item);
            }

            for (int a = 0; a < SeatCount; a++)
            {
                for (int b = a + 1; b < SeatCount; b++)
                {
                    if (m.Peer(a) != NoPeer && m.Peer(a) == m.Peer(b)) return false;
                    if (m.Mate(a) != NoMate && m.Mate(a) == m.Mate(b)) return false;
                }
            }

            return m.IsSound(Phase == RoomPhase.Result);
        }

        // 선 위의 자리 하나: 사람이면 기기 번호와 털이 범위 안이고 고양이가 없다, AI 면 고양이가 범위 안이고 털이 0 이다
        private static bool IsSeat(int peer, int fur, int mate, RoomLimits limits)
        {
            if (peer == RoomWire.Nobody) return mate < limits.MateCount && fur == 0;
            return peer < NetLimits.MaxPeers && fur < limits.FurCount && mate == RoomWire.Nobody;
        }

        // 같은 사람이 두 자리에 앉지 않고 같은 고양이가 두 자리에 없다
        private static bool IsDistinct(int[] peers, int[] mates)
        {
            for (int a = 0; a < SeatCount; a++)
            {
                for (int b = a + 1; b < SeatCount; b++)
                {
                    if (peers[a] != NoPeer && peers[a] == peers[b]) return false;
                    if (mates[a] != NoMate && mates[a] == mates[b]) return false;
                }
            }

            return true;
        }
    }
}
