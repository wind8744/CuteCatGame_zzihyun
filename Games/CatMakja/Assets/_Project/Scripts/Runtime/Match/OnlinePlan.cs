using System;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 온라인 경기 하나의 조건: 사람 2–4명이 두 팀으로 겨룬다 (M2 D4). 방의 자리 넷 (0·1 이 팀 0, 2·3 이 팀 1) 에 사람이나 AI 고양이가 앉는다:
    /// 1:1 (팀마다 사람 하나와 AI 짝꿍), 2:2, 둘 대 하나와 AI, 협동 (둘 대 AI 둘). 방이 정해 모든 기기가 같은 값을 쥐고 (S6),
    /// 턴마다의 차림 (TurnSetup) 이 여기서 나온다. 관점이 없다: 팀 0 과 팀 1 이고 "나" 는 기기 번호로 찾는다.
    /// 번호는 온라인 경기의 SimConfig 의 것이다. 성격 0 은 주인공 (사람이 앉는 몸이고, 사람이 나가면 대신 뛰는 두뇌다),
    /// 1 부터는 고를 수 있는 고양이 (MatchMenuAsset 의 차례), 코스와 수준은 MatchMenuAsset 의 차례 그대로다.
    /// <para>
    /// 판 위의 자리는 셋이다: 달리는 팀에서 이 판에 달리는 자리 (Runner) 가 0, 막는 팀의 둘이 1 과 2 (사람이 먼저, 그다음은 방의 자리 차례).
    /// 달리는 팀의 남은 하나는 판에 없다: 결승선 너머에서 응원한다. 그 자리가 사람이면 그 턴을 쉰다 (입력 자리가 아니다).
    /// </para>
    /// </summary>
    public sealed class OnlinePlan
    {
        public const int TeamCount = 2;

        /// <summary>방의 자리: 팀마다 둘, 모두 넷 (RoomState 의 자리와 같은 차례다).</summary>
        public const int PlacesPerTeam = 2;
        public const int PlaceCount = TeamCount * PlacesPerTeam;

        /// <summary>판에 없는 자리 (SeatOf), 방에 없는 사람 (PlaceOf).</summary>
        public const int NoSeat = -1;
        public const int NoPlace = -1;

        /// <summary>사람이 앉는 몸의 성격 번호.</summary>
        public const int HeroPersona = 0;

        /// <summary>고를 수 있는 고양이의 성격 번호가 시작하는 자리.</summary>
        public const int FirstMatePersona = 1;

        /// <summary>판 위의 자리: 달리는 고양이, 막는 팀의 첫째 (사람이 있으면 사람), 막는 팀의 둘째.</summary>
        public const int RunnerSeat = World.RunnerIndex;
        public const int BlockerSeat = 1;
        public const int MateSeat = 2;
        public const int SeatCount = 3;

        private readonly int[] _owner = { TurnSetup.NoOwner, TurnSetup.NoOwner, TurnSetup.NoOwner, TurnSetup.NoOwner };
        private readonly int[] _fur = new int[PlaceCount];
        private readonly int[] _mate = new int[PlaceCount];
        private readonly ItemKind[] _item = new ItemKind[PlaceCount];
        private readonly int[] _runner = { 0, PlacesPerTeam };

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

        /// <summary>그 방의 자리가 든 팀.</summary>
        public static int TeamOfPlace(int place)
        {
            return place / PlacesPerTeam;
        }

        /// <summary>방의 자리 하나에 사람을 앉힌다: 기기 번호, 고른 털 (그림만. 판은 모른다), 들고 가는 소품.</summary>
        public void SetHuman(int place, int owner, int fur, ItemKind item)
        {
            if (owner < 0) throw new ArgumentOutOfRangeException(nameof(owner));
            _owner[place] = owner;
            _fur[place] = fur;
            _mate[place] = 0;
            _item[place] = item;
        }

        /// <summary>방의 자리 하나에 AI 고양이를 앉힌다: 고양이 (MatchMenuAsset 의 차례) 와 소품.</summary>
        public void SetAi(int place, int mate, ItemKind item)
        {
            _owner[place] = TurnSetup.NoOwner;
            _fur[place] = 0;
            _mate[place] = mate;
            _item[place] = item;
        }

        /// <summary>그 팀에서 이 경기에 달리는 자리 (방의 자리). 방이 판마다 정한다 (RoomMatch.Runner).</summary>
        public void SetRunner(int team, int place)
        {
            if (place < 0 || place >= PlaceCount || TeamOfPlace(place) != team) throw new ArgumentOutOfRangeException(nameof(place));
            _runner[team] = place;
        }

        /// <summary>
        /// 1:1 의 팀 하나를 한 번에 적는다: 팀의 첫 자리에 사람 (기기 번호, 털, 소품), 둘째 자리에 AI 짝꿍 (고양이, 소품). 달리는 자리는 사람이다.
        /// </summary>
        public void SetTeam(int team, int owner, int fur, int mate, ItemKind item, ItemKind mateItem)
        {
            int first = team * PlacesPerTeam;
            SetHuman(first, owner, fur, item);
            SetAi(first + 1, mate, mateItem);
            _runner[team] = first;
        }

        /// <summary>그 자리의 사람 (기기 번호). AI 면 TurnSetup.NoOwner.</summary>
        public int Owner(int place)
        {
            return _owner[place];
        }

        public bool IsHuman(int place)
        {
            return _owner[place] != TurnSetup.NoOwner;
        }

        /// <summary>그 자리의 사람이 고른 털.</summary>
        public int Fur(int place)
        {
            return _fur[place];
        }

        /// <summary>그 자리의 AI 고양이 (사람의 자리에서는 뜻이 없다).</summary>
        public int Mate(int place)
        {
            return _mate[place];
        }

        public ItemKind Item(int place)
        {
            return _item[place];
        }

        /// <summary>그 자리가 가져갈 소품을 바꾼다 (대진 카드의 고르기). 차림에는 방장이 턴을 열 때의 값이 실린다.</summary>
        public void SetItem(int place, ItemKind item)
        {
            _item[place] = item;
        }

        /// <summary>그 팀에서 이 경기에 달리는 자리.</summary>
        public int Runner(int team)
        {
            return _runner[team];
        }

        /// <summary>그 팀의 사람 수.</summary>
        public int PeopleOn(int team)
        {
            int first = team * PlacesPerTeam;
            return (IsHuman(first) ? 1 : 0) + (IsHuman(first + 1) ? 1 : 0);
        }

        /// <summary>그 기기의 사람이 앉은 방의 자리. 없으면 NoPlace 다.</summary>
        public int PlaceOf(int peer)
        {
            if (peer < 0) return NoPlace;
            for (int place = 0; place < PlaceCount; place++)
            {
                if (_owner[place] == peer) return place;
            }

            return NoPlace;
        }

        /// <summary>그 기기의 사람이 든 팀. 없으면 −1 이다.</summary>
        public int TeamOf(int peer)
        {
            int place = PlaceOf(peer);
            return place == NoPlace ? -1 : TeamOfPlace(place);
        }

        /// <summary>runs 팀이 달리는 턴에 판의 그 자리에 서는 방의 자리.</summary>
        public int PlaceAt(int runs, int seat)
        {
            if (seat == RunnerSeat) return _runner[runs];
            int first = (1 - runs) * PlacesPerTeam;

            // 막는 팀의 사람이 앞자리다. 둘 다 사람이거나 둘 다 AI 면 방의 자리 차례다.
            bool isSwapped = !IsHuman(first) && IsHuman(first + 1);
            return (seat == BlockerSeat) == isSwapped ? first + 1 : first;
        }

        /// <summary>runs 팀이 달리는 턴에 그 방의 자리가 서는 판의 자리. 판에 없으면 (달리는 팀의 쉬는 자리) NoSeat 다.</summary>
        public int SeatOf(int runs, int place)
        {
            for (int seat = 0; seat < SeatCount; seat++)
            {
                if (PlaceAt(runs, seat) == place) return seat;
            }

            return NoSeat;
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

        /// <summary>
        /// 값이 그 목록들의 범위 안이고 앞뒤가 맞는가: 사람이 하나는 있고, 같은 기기가 두 자리에 앉지 않고, 달리는 자리가 제 팀의 자리이고,
        /// 사람이 있는 팀에서는 사람이 달린다.
        /// </summary>
        public bool IsValid(int courses, int mates, int levels, int furs)
        {
            if (Course < 0 || Course >= courses || Level < 0 || Level >= levels || FirstTeam < 0 || FirstTeam >= TeamCount) return false;
            if (FirstTurn < 0 || FirstTurn > TurnSetup.MaxTurn) return false;
            int people = 0;
            for (int place = 0; place < PlaceCount; place++)
            {
                if (!IsHuman(place))
                {
                    if (_mate[place] < 0 || _mate[place] >= mates) return false;
                    continue;
                }

                people++;
                if (_owner[place] >= NetLimits.MaxPeers || _fur[place] < 0 || _fur[place] >= furs) return false;
                for (int other = 0; other < place; other++)
                {
                    if (_owner[other] == _owner[place]) return false;
                }
            }

            for (int team = 0; team < TeamCount; team++)
            {
                int runner = _runner[team];
                if (runner < 0 || runner >= PlaceCount || TeamOfPlace(runner) != team) return false;
                if (!IsHuman(runner) && PeopleOn(team) > 0) return false;
            }

            return people > 0;
        }

        /// <summary>
        /// 그 반의 차림을 적는다. first 는 방장이 확정한 전반 기록이다 (후반에만 쓴다). gone 의 비트가 선 기기는 나간 사람이라 그 자리는 처음부터 두뇌가 맡는다.
        /// 같은 값을 쥔 모든 기기에서 같은 차림이 나온다: 방장은 이것을 보내고, 손님은 받기 전의 화면을 이것으로 차린다.
        /// </summary>
        public void Fill(TurnSetup setup, int half, TurnRecord first, int gone)
        {
            if (setup == null) throw new ArgumentNullException(nameof(setup));
            int runs = RunningTeam(half);
            setup.Turn = TurnOf(half);
            setup.Seed = SimRandom.Mix(Seed, (uint)half + 1u);
            setup.Delay = Delay;
            setup.SeatCount = SeatCount;
            setup.Course = Course;
            setup.HasChallenge = half == 1;
            setup.Challenge = half == 1 ? first : default;
            for (int seat = 0; seat < SeatCount; seat++)
            {
                int place = PlaceAt(runs, seat);
                bool isHuman = IsHuman(place);
                setup.SetSeat(seat, Seated(place, gone), isHuman ? HeroPersona : FirstMatePersona + _mate[place], Level, _item[place]);
            }
        }

        private int Seated(int place, int gone)
        {
            int owner = _owner[place];
            return owner >= 0 && (gone & (1 << owner)) == 0 ? owner : TurnSetup.NoOwner;
        }
    }
}
