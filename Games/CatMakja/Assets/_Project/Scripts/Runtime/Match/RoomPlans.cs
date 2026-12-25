using System;
using System.Collections.Generic;
using CatGames.CatMakja.Data;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;

namespace CatGames.CatMakja.Match
{
    /// <summary>
    /// 방 (Net 의 Room) 과 게임의 데이터 사이 (M2 S6a): 이 빌드의 목록에서 방의 한도를 만들고, 방장이 시작한 경기의 조건에서 온라인 경기의 차림을 만든다.
    /// 방은 에셋을 모르고 경기는 방을 모른다. 지금 차릴 수 있는 것은 1:1 이다 (팀마다 사람 하나와 AI 짝꿍): 2:2 와 협동은 방의 규칙 (RoomRules) 이 시작을 막고,
    /// 여는 단계 (S7) 가 여기의 PlanOf 를 함께 넓힌다.
    /// </summary>
    public static class RoomPlans
    {
        /// <summary>
        /// 방에서 고를 수 있는 것: 맵마다 첫 코스 (A 코스) 와 "아무거나", menu 의 고양이와 수준, furs 의 털. AI 의 수준은 보통이다.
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
            return new RoomLimits(courses.ToArray(), menu.CatCount, furs.Count, menu.LevelCount, menu.NormalLevel, startItem, ItemKind.None);
        }

        /// <summary>그 조건을 지금의 감독이 차릴 수 있는가: 팀마다 사람이 하나다.</summary>
        public static bool CanPlan(RoomMatch match)
        {
            return match != null && match.PeopleOn(0) == 1 && match.PeopleOn(1) == 1;
        }

        /// <summary>
        /// 방장이 시작한 경기의 조건에서 온라인 경기의 차림을 만든다. 같은 조건을 받은 모든 기기에서 같은 차림이 나온다.
        /// 차릴 수 없는 모양이면 던진다 (방의 규칙이 먼저 막는다).
        /// </summary>
        public static OnlinePlan PlanOf(RoomMatch match)
        {
            if (!CanPlan(match)) throw new InvalidOperationException("지금은 팀마다 사람이 하나인 경기만 차린다");
            var plan = new OnlinePlan
            {
                Seed = match.Seed,
                Course = match.Course,
                Level = match.Level,
                FirstTeam = match.FirstTeam,
                Delay = match.Delay,
                FirstTurn = match.FirstTurn,
            };
            for (int team = 0; team < OnlinePlan.TeamCount; team++)
            {
                int first = team * RoomState.SeatsPerTeam;
                int person = match.Peer(first) != RoomState.NoPeer ? first : first + 1;
                int mate = person == first ? first + 1 : first;
                plan.SetTeam(team, match.Peer(person), match.Fur(person), match.Mate(mate), match.Item(person), match.Item(mate));
            }

            return plan;
        }
    }
}
