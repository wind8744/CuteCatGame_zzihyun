using System;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 온라인 경기 하나의 조건: 사람 둘이 서로 다른 팀에서 각자 AI 짝꿍과 겨루는 1:1 (M2 §1). 방이 정해 모든 기기가 같은 값을 쥐고 (S6),
    /// 턴마다의 차림 (TurnSetup) 이 여기서 나온다. 관점이 없다: 팀 0 과 팀 1 이고 "나" 는 기기 번호로 찾는다.
    /// 번호는 온라인 경기의 SimConfig 의 것이다. 성격 0 은 주인공 (사람이 앉는 몸이고, 사람이 나가면 대신 뛰는 두뇌다),
    /// 1 부터는 고를 수 있는 고양이 (MatchMenuAsset 의 차례), 코스와 수준은 MatchMenuAsset 의 차례 그대로다.
    /// 자리는 달리는 팀의 사람이 0, 막는 팀의 사람이 1, 막는 팀의 짝꿍이 2 다. 달리는 팀의 짝꿍은 결승선 너머에서 응원한다.
    /// </summary>
    public sealed class OnlinePlan
    {
        public const int TeamCount = 2;

        /// <summary>사람이 앉는 몸의 성격 번호.</summary>
        public const int HeroPersona = 0;

        /// <summary>고를 수 있는 고양이의 성격 번호가 시작하는 자리.</summary>
        public const int FirstMatePersona = 1;

        /// <summary>자리: 달리는 사람, 막는 사람, 막는 팀의 짝꿍.</summary>
        public const int RunnerSeat = World.RunnerIndex;
        public const int BlockerSeat = 1;
        public const int MateSeat = 2;
        public const int SeatCount = 3;

        private readonly int[] _owner = { TurnSetup.NoOwner, TurnSetup.NoOwner };
        private readonly int[] _fur = new int[TeamCount];
        private readonly int[] _mate = new int[TeamCount];
        private readonly ItemKind[] _item = new ItemKind[TeamCount];
        private readonly ItemKind[] _mateItem = new ItemKind[TeamCount];

        /// <summary>경기의 씨앗. 턴의 씨앗과 중계 주머니의 씨앗이 여기서 나온다.</summary>
        public uint Seed { get; set; }

        /// <summary>코스의 번호.</summary>
        public int Course { get; set; }

        /// <summary>AI 짝꿍과, 나간 사람을 대신하는 두뇌의 수준 번호 (공정하게 모두 같다).</summary>
        public int Level { get; set; }

        /// <summary>전반에 달리는 팀.</summary>
        public int FirstTeam { get; set; }

        /// <summary>입력 지연 D (프레임). 방이 가장 먼 쌍의 지연에서 고른다 (RollbackTuning.DelayFor).</summary>
        public int Delay { get; set; } = 1;

        /// <summary>전반의 턴 번호. 방이 경기마다 이어서 올린다 (후반은 그다음 번호).</summary>
        public int FirstTurn { get; set; }

        /// <summary>팀 하나: 사람의 기기 번호, 그 사람이 고른 털 (그림만. 판은 모른다), 고른 짝꿍 (MatchMenuAsset 의 차례), 사람과 짝꿍의 소품.</summary>
        public void SetTeam(int team, int owner, int fur, int mate, ItemKind item, ItemKind mateItem)
        {
            _owner[team] = owner;
            _fur[team] = fur;
            _mate[team] = mate;
            _item[team] = item;
            _mateItem[team] = mateItem;
        }

        public int Owner(int team)
        {
            return _owner[team];
        }

        public int Fur(int team)
        {
            return _fur[team];
        }

        public int Mate(int team)
        {
            return _mate[team];
        }

        public ItemKind Item(int team)
        {
            return _item[team];
        }

        /// <summary>그 팀의 사람이 가져갈 소품을 바꾼다 (대진 카드의 고르기). 차림에는 방장이 턴을 열 때의 값이 실린다.</summary>
        public void SetItem(int team, ItemKind item)
        {
            _item[team] = item;
        }

        /// <summary>그 기기의 사람이 든 팀. 없으면 −1 이다.</summary>
        public int TeamOf(int peer)
        {
            for (int team = 0; team < TeamCount; team++)
            {
                if (_owner[team] == peer) return team;
            }

            return -1;
        }

        /// <summary>그 반 (0 = 전반, 1 = 후반) 에 달리는 팀.</summary>
        public int RunningTeam(int half)
        {
            return half == 0 ? FirstTeam : 1 - FirstTeam;
        }

        /// <summary>그 반의 턴 번호.</summary>
        public int TurnOf(int half)
        {
            return (FirstTurn + half) % (TurnSetup.MaxTurn + 1);
        }

        /// <summary>값이 그 목록들의 범위 안이고 두 팀의 사람이 서로 다른 기기인가.</summary>
        public bool IsValid(int courses, int mates, int levels, int furs)
        {
            if (Course < 0 || Course >= courses || Level < 0 || Level >= levels || FirstTeam < 0 || FirstTeam >= TeamCount) return false;
            if (FirstTurn < 0 || FirstTurn > TurnSetup.MaxTurn || _owner[0] == _owner[1]) return false;
            for (int team = 0; team < TeamCount; team++)
            {
                if (_owner[team] < 0 || _mate[team] < 0 || _mate[team] >= mates || _fur[team] < 0 || _fur[team] >= furs) return false;
            }

            return true;
        }

        /// <summary>
        /// 그 반의 차림을 적는다. first 는 방장이 확정한 전반 기록이다 (후반에만 쓴다). gone 의 비트가 선 기기는 나간 사람이라 그 자리는 처음부터 두뇌가 맡는다.
        /// 같은 값을 쥔 모든 기기에서 같은 차림이 나온다: 방장은 이것을 보내고, 손님은 받기 전의 화면을 이것으로 차린다.
        /// </summary>
        public void Fill(TurnSetup setup, int half, TurnRecord first, int gone)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));
            int runs = RunningTeam(half);
            int blocks = 1 - runs;
            setup.Turn = TurnOf(half);
            setup.Seed = SimRandom.Mix(Seed, (uint)half + 1u);
            setup.Delay = Delay;
            setup.SeatCount = SeatCount;
            setup.Course = Course;
            setup.HasChallenge = half == 1;
            setup.Challenge = half == 1 ? first : default;
            setup.SetSeat(RunnerSeat, Seated(runs, gone), HeroPersona, Level, _item[runs]);
            setup.SetSeat(BlockerSeat, Seated(blocks, gone), HeroPersona, Level, _item[blocks]);
            setup.SetSeat(MateSeat, TurnSetup.NoOwner, FirstMatePersona + _mate[blocks], Level, _mateItem[blocks]);
        }

        private int Seated(int team, int gone)
        {
            int owner = _owner[team];
            return owner >= 0 && (gone & (1 << owner)) == 0 ? owner : TurnSetup.NoOwner;
        }
    }
}
