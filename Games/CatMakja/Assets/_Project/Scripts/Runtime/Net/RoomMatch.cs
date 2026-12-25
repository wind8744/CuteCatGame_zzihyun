using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 방장이 시작한 경기 하나의 조건 (M2 §3.7). 시작하는 순간의 방을 굳힌 것이라, 그 뒤에 누가 나가 자리가 바뀌어도 그대로다.
    /// 방의 상태에 실려 모든 기기가 같은 값을 받고, 게임 쪽 (RoomPlans) 이 여기서 온라인 경기의 차림 (OnlinePlan) 을 만든다.
    /// </summary>
    public sealed class RoomMatch
    {
        /// <summary>선에 실리는 입력 지연의 한도 (프레임).</summary>
        public const int MaxDelay = 15;

        private readonly int[] _peer = new int[RoomState.SeatCount];
        private readonly int[] _fur = new int[RoomState.SeatCount];
        private readonly int[] _mate = new int[RoomState.SeatCount];
        private readonly ItemKind[] _item = new ItemKind[RoomState.SeatCount];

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

        internal void CopyFrom(RoomMatch other)
        {
            Number = other.Number;
            Seed = other.Seed;
            Course = other.Course;
            Level = other.Level;
            FirstTeam = other.FirstTeam;
            FirstTurn = other.FirstTurn;
            Delay = other.Delay;
            for (int seat = 0; seat < RoomState.SeatCount; seat++)
            {
                SetSeat(seat, other._peer[seat], other._fur[seat], other._mate[seat], other._item[seat]);
            }
        }
    }
}
