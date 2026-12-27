using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 제철의 날을 세는 순수 함수. 제철은 계절마다 한 비트인 묶음(봄이 가장 낮은 비트)으로 받는다: 판정마다 델리게이트도 배열도 만들지 않는다.
    /// </summary>
    public static class GuideSeasons
    {
        /// <summary>네 계절이 모두 제철일 때의 남은 날.</summary>
        public const int Always = int.MaxValue;

        /// <summary>묶음에 그 계절을 더한다.</summary>
        public static int Add(int mask, Season season)
        {
            return mask | (1 << (int)season);
        }

        /// <summary>그 계절이 묶음에 있으면 true.</summary>
        public static bool Contains(int mask, Season season)
        {
            return (mask & (1 << (int)season)) != 0;
        }

        /// <summary>오늘을 넣어 제철이 이어지는 날의 수. 지금 제철이 아니면 0, 한 해 내내 제철이면 Always.</summary>
        public static int CountDaysLeft(int mask, int day, int daysPerSeason)
        {
            int season = (int)GameCalendar.GetSeason(day, daysPerSeason);
            int days = daysPerSeason - GameCalendar.GetDayOfSeason(day, daysPerSeason) + 1;
            for (int i = 0; i < GameCalendar.SeasonCount; i++)
            {
                if (!Contains(mask, (Season)((season + i) % GameCalendar.SeasonCount)))
                {
                    return i == 0 ? 0 : days + (i - 1) * daysPerSeason;
                }
            }

            return Always;
        }

        /// <summary>
        /// 자랄 날이 daysToRipen 만큼 남은 작물이 오늘부터 날마다 물을 받으면 철이 가기 전에 다 자라는지.
        /// 다 자란 작물은 계절이 바뀌어도 남으므로 (FarmField.ClearOutOfSeason) 마지막으로 자라는 날까지만 제철이면 된다.
        /// </summary>
        public static bool CanRipen(int mask, int day, int daysPerSeason, int daysToRipen)
        {
            return CountDaysLeft(mask, day, daysPerSeason) >= daysToRipen;
        }
    }
}
