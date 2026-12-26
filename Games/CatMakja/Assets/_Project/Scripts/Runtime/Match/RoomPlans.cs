using System;
using System.Collections.Generic;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 방 (Net 의 Room) 과 게임의 데이터 사이 (M2 S6a): 이 빌드의 목록에서 방의 한도를 만들고, 방장이 시작한 경기의 조건에서 온라인 경기의 차림을 만든다.
    /// 방은 에셋을 모르고 경기는 방을 모른다. 방의 자리 넷이 차림의 자리 넷으로 그대로 간다: 사람 2–4명의 아무 조합이다 (M2 D4).
    /// </summary>
    public static class RoomPlans
    {
        /// <summary>게임이 여는 방에 모일 수 있는 사람 수 (방장 포함, M2 D4). 방 서비스에 청하는 기기 수도 이것이다.</summary>
        public const int MaxPeople = RoomState.SeatCount;

        /// <summary>게임이 여는 방의 규칙: 넷까지 모이고 한 팀에 둘까지 앉는다. 1:1, 2:2, 둘 대 하나와 AI, 협동이 모두 열린다.</summary>
        public static RoomRules OpenRules()
        {
            return new RoomRules { MaxPeople = MaxPeople, MaxPerTeam = RoomState.SeatsPerTeam };
        }

        /// <summary>방에 모인 사람들의 모양. 방 화면이 지금 무엇으로 열리는지 보이는 데 쓴다.</summary>
        public static RoomShape ShapeOf(RoomState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            int a = state.PeopleOn(0);
            int b = state.PeopleOn(1);
            if (a + b < RoomRules.OpenPeople) return RoomShape.Alone;
            if (a == 0 || b == 0) return RoomShape.Coop;
            if (a + b == RoomRules.OpenPeople) return RoomShape.Duel;
            return a + b < RoomState.SeatCount ? RoomShape.TwoOnOne : RoomShape.TwoOnTwo;
        }

        /// <summary>
        /// 방에서 고를 수 있는 것: 맵마다 첫 코스 (A 코스) 와 "아무거나", menu 의 고양이와 수준, furs 의 털. AI 의 수준은 보통이고,
        /// 협동의 상대만 방장이 순한 맛으로 바꿀 수 있다.
        /// startItem 은 사람이 방에서 들고 가는 소품이다 (대진 카드에서 바꾼다. None 이면 고르기가 없다). AI 짝꿍은 소품을 들지 않는다.
        /// </summary>
        public static RoomLimits LimitsOf(MatchMenuAsset menu, HeroFursAsset furs, ItemKind startItem)
        {
            if (menu == null) throw new ArgumentNullException(nameof(menu));
            if (furs == null) throw new ArgumentNullException(nameof(furs));
            var courses = new List<int>();
            int course = 0;
            do
            {
                courses.Add(course);
                course = menu.NextMap(course);
            }
            while (course != 0 && courses.Count < menu.CourseCount);
            return new RoomLimits(courses.ToArray(), menu.CatCount, furs.Count, menu.LevelCount, menu.NormalLevel, startItem, ItemKind.None, menu.GentleLevel);
        }

        /// <summary>그 조건을 감독이 차릴 수 있는가: 사람이 하나는 있다 (나머지 자리는 AI 다).</summary>
        public static bool CanPlan(RoomMatch match)
        {
            return match != null && match.PeopleOn(0) + match.PeopleOn(1) > 0;
        }

        /// <summary>
        /// 방장이 시작한 경기의 조건에서 온라인 경기의 차림을 만든다. 같은 조건을 받은 모든 기기에서 같은 차림이 나온다.
        /// 차릴 수 없는 조건이면 던진다 (방의 규칙이 먼저 막는다).
        /// </summary>
        public static OnlinePlan PlanOf(RoomMatch match)
        {
            if (!CanPlan(match)) throw new InvalidOperationException("사람이 없는 경기는 차리지 않는다");
            var plan = new OnlinePlan
            {
                Seed = match.Seed,
                Course = match.Course,
                Level = match.Level,
                FirstTeam = match.FirstTeam,
                Delay = match.Delay,
                FirstTurn = match.FirstTurn,
            };
            for (int place = 0; place < OnlinePlan.PlaceCount; place++)
            {
                if (match.Peer(place) != RoomState.NoPeer) plan.SetHuman(place, match.Peer(place), match.Fur(place), match.Item(place));
                else plan.SetAi(place, match.Mate(place), match.Item(place));
            }

            for (int team = 0; team < OnlinePlan.TeamCount; team++)
            {
                plan.SetRunner(team, match.Runner(team));
            }

            return plan;
        }
    }
}
