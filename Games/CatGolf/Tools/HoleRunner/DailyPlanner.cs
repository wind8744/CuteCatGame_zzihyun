using System;
using System.Collections.Generic;
using CatGames.CatGolf.Bots;

namespace CatGames.CatGolf.HoleRunner
{
    /// <summary>찾은 변형을 여덟 주로 놓는다 (DailyWeeks 의 짜임). 다 못 채우면 빈 자리를 뺀 짧은 목록이 나오고, 실행기가 실패로 끝난다.</summary>
    internal sealed class DailyPlanner
    {
        // 남은 수가 같은 방은 코스를 건너뛰며 고른다
        private const int CourseLeap = 11;
        private const int MostSteps = 2000000;

        private readonly Func<string, HoleScore> _scoreOf;
        private int _steps;

        public DailyPlanner(Func<string, HoleScore> scoreOf)
        {
            _scoreOf = scoreOf;
        }

        /// <summary>방마다의 목록을 받는다. 앞의 방, 앞의 변형부터 쓴다.</summary>
        public List<DailyHole> Arrange(List<List<DailyHole>> longs, List<List<DailyHole>> reversed, List<List<DailyHole>> shifted)
        {
            var days = new DailyHole[DailyWeeks.Count];
            List<DailyHole> saturdays = Deal(longs, DailyWeeks.Weeks, 1);
            List<DailyHole> sundays = Deal(reversed, DailyWeeks.Weeks, 1);
            for (int week = 0; week < DailyWeeks.Weeks; week++)
            {
                if (week < saturdays.Count) days[week * DailyWeeks.WeekLength] = saturdays[week];

                // 거꾸로 치는 방이 모자라면 기준을 낮추지 않고 있는 것을 되풀이한다
                if (sundays.Count > 0) days[week * DailyWeeks.WeekLength + 1] = sundays[week % sundays.Count];
            }

            // 쉬운 것부터 여덟씩 월, 화, 수, 목, 금에 준다. 그러면 어느 주나 금요일로 갈수록 어렵다.
            List<DailyHole> weekdays = Deal(shifted, DailyWeeks.Weeks * DailyWeeks.WeekdayCount, CourseLeap);
            if (weekdays.Count == DailyWeeks.Weeks * DailyWeeks.WeekdayCount)
            {
                weekdays.Sort((a, b) =>
                {
                    int order = _scoreOf(b.Name).Human.CompareTo(_scoreOf(a.Name).Human);
                    return order != 0 ? order : string.CompareOrdinal(a.Name, b.Name);
                });
                _steps = 0;
                if (!Fill(days, weekdays, new bool[weekdays.Count], 0)) Console.Error.WriteLine("같은 방을 일주일씩 떼어 놓을 수 없다");
            }

            return new List<DailyHole>(Array.FindAll(days, day => day != null));
        }

        // place 는 평일의 차례다. 요일마다 제 여덟 가운데서 골라 보고, 막히면 되돌린다.
        private bool Fill(DailyHole[] days, List<DailyHole> weekdays, bool[] isUsed, int place)
        {
            if (place == weekdays.Count) return true;
            if (_steps++ > MostSteps) return false;
            int weekday = place % DailyWeeks.WeekdayCount;
            int day = place / DailyWeeks.WeekdayCount * DailyWeeks.WeekLength + DailyWeeks.WeekLength - DailyWeeks.WeekdayCount + weekday;
            for (int i = 0; i < DailyWeeks.Weeks; i++)
            {
                int pick = weekday * DailyWeeks.Weeks + i;
                if (isUsed[pick] || !DailyWeeks.CanPlace(days, day, weekdays[pick].Variant.Number)) continue;
                isUsed[pick] = true;
                days[day] = weekdays[pick];
                if (Fill(days, weekdays, isUsed, place + 1)) return true;
                days[day] = null;
                isUsed[pick] = false;
            }

            return false;
        }

        // 방마다 하나씩 돌려 가며 count 개까지 고른다
        private static List<DailyHole> Deal(List<List<DailyHole>> rooms, int count, int leap)
        {
            var dealt = new List<DailyHole>();
            for (int round = 0; dealt.Count < count; round++)
            {
                int before = dealt.Count;
                for (int i = 0; i < rooms.Count && dealt.Count < count; i++)
                {
                    List<DailyHole> room = rooms[i * leap % rooms.Count];
                    if (room.Count > round) dealt.Add(room[round]);
                }

                if (dealt.Count == before) break;
            }

            return dealt;
        }
    }
}
