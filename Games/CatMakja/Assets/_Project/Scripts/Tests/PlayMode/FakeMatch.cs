using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Match;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Tests.PlayMode
{
    /// <summary>
    /// 시험용 경기: 듣는 쪽이 읽는 창 (IMatchState) 과 배역 (IMatchCast) 을 적어 준 값 그대로 돌려준다.
    /// 온라인 경기의 모양을 낼 수 있다: 보이는 세계와 확정된 세계가 따로이고, 내 고양이가 어느 자리든 (또는 없든), 내 팀이 어느 번호든 된다.
    /// </summary>
    internal sealed class FakeMatch : IMatchState, IMatchCast
    {
        private readonly PersonaAsset[] _all;
        private readonly PersonaAsset[] _seats = new PersonaAsset[World.MaxCats];

        /// <summary>all 은 경기에 나오는 고양이 모두다.</summary>
        public FakeMatch(PersonaAsset[] all)
        {
            _all = all;
        }

        public World World { get; set; }
        public World Confirmed { get; set; }
        public MatchStage Stage { get; set; }
        public int Half { get; set; }
        public int PlayerCat { get; set; }
        public int FocusCat { get; set; }
        public int PlayerTeam { get; set; }
        public bool IsTurnOver { get; set; }
        public bool PlayerWon { get; set; }
        public bool PlayerRunsFirst { get; set; }
        public TurnRecord FirstRecord { get; set; }
        public TurnRecord SecondRecord { get; set; }
        public float StageTime { get; set; }
        public CatLookAsset CheerLook { get; set; }

        public bool PlayerRuns => World.Runner.Team == PlayerTeam;
        public bool CanEmote => false;
        public bool IsWaiting => false;
        public int PartnerCat => -1;
        public float PartnerPostX => 0f;
        public float PartnerPostY => 0f;
        public float TimeScale => 1f;
        public bool HitStopActive => false;
        public float DrawLag => 0f;
        public bool CanSkip => false;
        public float CardLeft => 0f;
        public bool IsSlow => false;

        // 혼자 하는 경기의 감독과 같은 셈이다
        public bool IsChargeReady => PlayerCat >= 0 && World.GetCat(PlayerCat).State == CatState.Charge && World.GetCat(PlayerCat).HoldTime >= World.Tuning.ChargeMinHold;

        /// <summary>미리 보이는 시동 중인 고양이. 없으면 −1.</summary>
        public int StartingCat { get; set; } = -1;
        public bool HasFirstRecord => Half > 0 || IsTurnOver;
        public bool HasSecondRecord => Half == 1 && IsTurnOver;
        public float GhostProgress => 0f;
        public ItemKind PlayerItem => ItemKind.None;
        public RunTrack PlayerTrack { get; } = new RunTrack(1);
        public RunTrack EnemyTrack { get; } = new RunTrack(1);
        public Highlight BestMoment => default;
        public ReplayScene Replay => null;
        public int Count => _all.Length;

        /// <summary>이번 턴에 그 자리에 설 고양이를 정한다.</summary>
        public void Seat(int cat, PersonaAsset persona)
        {
            _seats[cat] = persona;
        }

        public float DrawX(int cat)
        {
            return World.GetCat(cat).X;
        }

        public float DrawY(int cat)
        {
            return World.GetCat(cat).Y;
        }

        public bool IsDozing(int cat)
        {
            return false;
        }

        public bool IsGazing(int cat)
        {
            return false;
        }

        public bool IsStarting(int cat)
        {
            return cat == StartingCat;
        }

        public PersonaAsset Get(int index)
        {
            return _all[index];
        }

        public CastName NameOf(int index)
        {
            return default;
        }

        public int IndexOf(int cat)
        {
            return System.Array.IndexOf(_all, _seats[cat]);
        }

        public PersonaAsset PersonaOf(int cat)
        {
            return _seats[cat];
        }

        public CatLookAsset LookOf(int cat)
        {
            return _seats[cat].Look;
        }
    }
}
