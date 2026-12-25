using System;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 온라인 1:1 의 배역: 나, 내 짝꿍, 상대 사람, 상대의 짝꿍. 사람은 둘 다 주인공의 몸이고 그림만 각자 고른 털이다.
    /// 자리는 OnlinePlan 의 차례다: 달리는 사람이 0, 막는 사람이 1, 막는 팀의 짝꿍이 2.
    /// </summary>
    public sealed class OnlineCast : IMatchCast
    {
        /// <summary>Get 의 번호로 본 두 사람의 자리.</summary>
        public const int MyIndex = 0;
        public const int RivalIndex = 2;

        private const int Me = MyIndex;
        private const int MyMate = 1;
        private const int Rival = RivalIndex;
        private const int RivalMate = 3;

        private readonly PersonaAsset[] _cats;
        private readonly CatLookAsset _myLook;
        private readonly CatLookAsset _rivalLook;
        private readonly CastName _myName;
        private readonly CastName _rivalName;
        private IMatchScene _scene;

        /// <summary>
        /// myLook 과 rivalLook 은 두 사람이 고른 털이다. null 이면 주인공의 기본 그림이다. myFur 와 rivalFur 는 그 털의 이름 (HeroFursAsset),
        /// myTeam 은 내 팀의 번호 (OnlinePlan): 두 사람의 털이 같으면 팀의 차례로 번호를 붙인다 (모든 기기에서 같은 번호다).
        /// </summary>
        public OnlineCast(
            PersonaAsset hero, CatLookAsset myLook, string myFur, int myTeam, PersonaAsset myMate, CatLookAsset rivalLook, string rivalFur, PersonaAsset rivalMate)
        {
            if (hero == null) throw new ArgumentNullException(nameof(hero));
            _cats = new[] { hero, myMate, hero, rivalMate };
            _myLook = myLook != null ? myLook : hero.Look;
            _rivalLook = rivalLook != null ? rivalLook : hero.Look;
            bool isShared = myFur == rivalFur;
            _myName = new CastName(CastSide.Me, myFur, isShared ? myTeam + 1 : 0);
            _rivalName = new CastName(CastSide.Rival, rivalFur, isShared ? OnlinePlan.TeamCount - myTeam : 0);
        }

        public int Count => _cats.Length;

        /// <summary>상대 사람이 고른 털의 그림.</summary>
        public CatLookAsset RivalLook => _rivalLook;

        public CatLookAsset CheerLook => _cats[_scene.PlayerRuns ? MyMate : RivalMate].Look;

        /// <summary>어느 경기의 자리를 답할지 정한다. 누가 달리는 턴인지를 거기서 읽는다.</summary>
        public void Watch(IMatchScene scene)
        {
            _scene = scene ?? throw new ArgumentNullException(nameof(scene));
        }

        public PersonaAsset Get(int index)
        {
            return _cats[index];
        }

        public CastName NameOf(int index)
        {
            switch (index)
            {
                case Me:
                    return _myName;
                case Rival:
                    return _rivalName;
                default:
                    return default;
            }
        }

        public int IndexOf(int cat)
        {
            return RoleOf(cat);
        }

        public PersonaAsset PersonaOf(int cat)
        {
            return _cats[RoleOf(cat)];
        }

        public CatLookAsset LookOf(int cat)
        {
            switch (RoleOf(cat))
            {
                case Me:
                    return _myLook;
                case Rival:
                    return _rivalLook;
                default:
                    return _cats[RoleOf(cat)].Look;
            }
        }

        private int RoleOf(int cat)
        {
            bool playerRuns = _scene.PlayerRuns;
            switch (cat)
            {
                case OnlinePlan.RunnerSeat:
                    return playerRuns ? Me : Rival;
                case OnlinePlan.BlockerSeat:
                    return playerRuns ? Rival : Me;
                default:
                    return playerRuns ? RivalMate : MyMate;
            }
        }
    }
}
