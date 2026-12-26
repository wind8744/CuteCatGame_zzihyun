using System;
using CatGames.CatMakja.Data;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 온라인 경기의 배역 넷 (M2 D4): 나, 같은 편의 다른 자리, 상대 편의 둘 (사람이 먼저). 사람은 모두 주인공의 몸이고 그림만 각자 고른 털이다.
    /// AI 의 자리는 방에서 고른 고양이다. 판 위의 자리가 누구인지는 차림 (OnlinePlan) 이 턴마다 정한다: 달리는 팀의 쉬는 하나는 결승선 너머에서 응원한다.
    /// 같은 털을 고른 사람이 둘 이상이면 방의 자리 차례로 1 부터 번호를 붙인다: 같은 편의 두 사람도 갈리고, 모든 기기에서 같은 번호다.
    /// </summary>
    public sealed class OnlineCast : IMatchCast
    {
        /// <summary>Get 의 번호: 나, 같은 편의 다른 자리, 상대 편의 첫째 (사람이 있으면 사람), 상대 편의 둘째.</summary>
        public const int MyIndex = 0;
        public const int AllyIndex = 1;
        public const int RivalIndex = 2;
        public const int RivalMateIndex = 3;

        private readonly OnlinePlan _plan;
        private readonly int _myTeam;
        private readonly int[] _place = new int[OnlinePlan.PlaceCount];
        private readonly int[] _index = new int[OnlinePlan.PlaceCount];
        private readonly PersonaAsset[] _cats = new PersonaAsset[OnlinePlan.PlaceCount];
        private readonly CatLookAsset[] _looks = new CatLookAsset[OnlinePlan.PlaceCount];
        private readonly CastName[] _names = new CastName[OnlinePlan.PlaceCount];
        private IMatchScene _scene;

        /// <summary>
        /// plan 은 이 경기의 조건, myPlace 는 내가 앉은 방의 자리다. hero 는 사람이 앉는 몸이고, AI 의 고양이는 menu 의 차례, 털은 furs 의 차례다.
        /// </summary>
        public OnlineCast(OnlinePlan plan, int myPlace, PersonaAsset hero, MatchMenuAsset menu, HeroFursAsset furs)
        {
            _plan = plan ?? throw new ArgumentNullException(nameof(plan));
            if (hero == null) throw new ArgumentNullException(nameof(hero));
            if (menu == null) throw new ArgumentNullException(nameof(menu));
            if (furs == null) throw new ArgumentNullException(nameof(furs));
            if (myPlace < 0 || myPlace >= OnlinePlan.PlaceCount || !plan.IsHuman(myPlace)) throw new ArgumentOutOfRangeException(nameof(myPlace));
            _myTeam = OnlinePlan.TeamOfPlace(myPlace);
            _place[MyIndex] = myPlace;
            _place[AllyIndex] = myPlace ^ 1;
            _place[RivalIndex] = plan.PlaceAt(_myTeam, OnlinePlan.BlockerSeat);
            _place[RivalMateIndex] = plan.PlaceAt(_myTeam, OnlinePlan.MateSeat);
            for (int i = 0; i < _place.Length; i++)
            {
                int place = _place[i];
                _index[place] = i;
                if (!plan.IsHuman(place))
                {
                    _cats[i] = menu.GetCat(plan.Mate(place));
                    _looks[i] = _cats[i].Look;
                    continue;
                }

                string fur = furs.GetId(plan.Fur(place));
                CatLookAsset look = furs.GetLook(fur);
                _cats[i] = hero;
                _looks[i] = look != null ? look : hero.Look;
                CastSide side = i == MyIndex ? CastSide.Me : (i == AllyIndex ? CastSide.Ally : CastSide.Rival);
                _names[i] = new CastName(side, fur, NumberOf(plan, place));
            }
        }

        public int Count => _cats.Length;

        /// <summary>상대 편의 첫째의 그림: 사람이면 그 사람이 고른 털이다.</summary>
        public CatLookAsset RivalLook => _looks[RivalIndex];

        public CatLookAsset CheerLook
        {
            get
            {
                // 달리는 팀에서 이 판에 달리지 않는 자리
                int runs = RunningTeam();
                return _looks[_index[_plan.Runner(runs) ^ 1]];
            }
        }

        /// <summary>
        /// 이 판에 달리는 자리들 (Get 의 번호의 비트). 사람이 둘인 팀만 센다: 달리는 사람이 판마다 바뀌는 팀이다.
        /// 사람이 하나인 팀은 늘 그 사람이 달리고 AI 뿐인 팀은 알릴 사람이 없어 표시하지 않는다.
        /// </summary>
        public int RunnerMask
        {
            get
            {
                int mask = 0;
                for (int i = 0; i < _place.Length; i++)
                {
                    int team = OnlinePlan.TeamOfPlace(_place[i]);
                    if (_plan.PeopleOn(team) == OnlinePlan.PlacesPerTeam && _plan.Runner(team) == _place[i]) mask |= 1 << i;
                }

                return mask;
            }
        }

        /// <summary>
        /// 같은 털을 고른 사람들 사이에서 그 자리의 번호 (1 부터, 방의 자리 차례). 그 털이 혼자면 0 이다. 방 화면 (RoomPage) 도 같은 법으로 센다.
        /// </summary>
        public static int NumberOf(OnlinePlan plan, int place)
        {
            int before = 0;
            int others = 0;
            for (int other = 0; other < OnlinePlan.PlaceCount; other++)
            {
                if (other == place || !plan.IsHuman(other) || plan.Fur(other) != plan.Fur(place)) continue;
                others++;
                if (other < place) before++;
            }

            return others > 0 ? before + 1 : 0;
        }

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
            return _names[index];
        }

        /// <summary>그 배역 (Get 의 번호) 의 그림. 사람이면 고른 털이다.</summary>
        public CatLookAsset LookAt(int index)
        {
            return _looks[index];
        }

        /// <summary>그 배역 (Get 의 번호) 을 사람이 모는가.</summary>
        public bool IsHumanAt(int index)
        {
            return _plan.IsHuman(_place[index]);
        }

        /// <summary>방의 그 자리에 앉은 고양이의 그림 (이모트를 보낸 사람의 얼굴).</summary>
        public CatLookAsset LookOfPlace(int place)
        {
            return _looks[_index[place]];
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
            return _looks[RoleOf(cat)];
        }

        private int RunningTeam()
        {
            return _scene.PlayerRuns ? _myTeam : 1 - _myTeam;
        }

        private int RoleOf(int cat)
        {
            return _index[_plan.PlaceAt(RunningTeam(), cat)];
        }
    }
}
