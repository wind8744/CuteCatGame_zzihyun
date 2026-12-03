using System;

namespace CatGames.CatVillage.Core
{
    /// <summary>야생의 작은 동물이 오는 날을 정하는 순수 함수. 상태가 없고 엔진을 모른다. 저장되는 것이 없다.</summary>
    public static class PetVisits
    {
        /// <summary>한 주의 날 수. 날 1~7 이 주 0 이다.</summary>
        public const int DaysPerWeek = 7;

        /// <summary>종마다 한 주에 오는 날의 수.</summary>
        public const int VisitsPerWeek = 2;

        /// <summary>가장 이른 오는 날. 이보다 앞의 날에는 아무도 오지 않는다.</summary>
        public const int FirstVisitDay = 2;

        /// <summary>그 종(번호)이 그날 오는 날이면 true. day 가 FirstVisitDay 보다 작으면 false. petIndex 가 음수면 ArgumentOutOfRangeException.</summary>
        public static bool IsVisitDay(int day, int petIndex, int seed)
        {
            if (petIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(petIndex));
            }

            if (day < FirstVisitDay)
            {
                return false;
            }

            // 값과 연산의 순서가 모든 날의 나타남을 정한다. 바꾸지 않는다.
            // 주사위의 첫 인자는 날짜가 아니라 주의 번호이고, 자리는 종 × 2 와 그다음이다.
            int week = (day - 1) / DaysPerWeek;
            int offset = (day - 1) % DaysPerWeek;
            int first = DailyRoll.Roll(week, petIndex * VisitsPerWeek, seed, DaysPerWeek);

            // 첫 날에서 1~6 칸 떨어진 날이라 첫 날과 겹치지 않는다.
            int second = (first + 1 + DailyRoll.Roll(week, petIndex * VisitsPerWeek + 1, seed, DaysPerWeek - 1)) % DaysPerWeek;
            return offset == first || offset == second;
        }
    }
}
