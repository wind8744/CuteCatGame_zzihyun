using System;

namespace CatGames.CatVillage.Core
{
    /// <summary>축제의 날과 시간. 상태가 없고 엔진을 모른다.</summary>
    public static class FestivalCalendar
    {
        /// <summary>그 날이 계절의 dayOfSeason 일이면 true. day 가 1 보다 작으면 false.</summary>
        public static bool IsFestivalDay(int day, int daysPerSeason, int dayOfSeason)
        {
            RequireSeasonDay(daysPerSeason, dayOfSeason);
            return day >= GameCalendar.FirstDay && GameCalendar.GetDayOfSeason(day, daysPerSeason) == dayOfSeason;
        }

        /// <summary>축제 날이 아니면 None. 축제 날의 openMinute 전은 Soon, openMinute 이상 closeMinute 미만은 Open, 그 뒤는 Over.</summary>
        public static FestivalPhase GetPhase(
            int day, int minuteOfDay, int daysPerSeason, int dayOfSeason, int openMinute, int closeMinute)
        {
            RequireSeasonDay(daysPerSeason, dayOfSeason);
            if (closeMinute <= openMinute)
            {
                throw new ArgumentOutOfRangeException(nameof(closeMinute));
            }

            if (!IsFestivalDay(day, daysPerSeason, dayOfSeason))
            {
                return FestivalPhase.None;
            }

            if (minuteOfDay < openMinute)
            {
                return FestivalPhase.Soon;
            }

            return minuteOfDay < closeMinute ? FestivalPhase.Open : FestivalPhase.Over;
        }

        /// <summary>day 이후(그날 포함)의 첫 축제 날. day 가 1 보다 작으면 첫 해 봄의 축제 날.</summary>
        public static int GetNextFestivalDay(int day, int daysPerSeason, int dayOfSeason)
        {
            RequireSeasonDay(daysPerSeason, dayOfSeason);
            int today = Math.Max(day, GameCalendar.FirstDay);
            int seasonStart = today - GameCalendar.GetDayOfSeason(today, daysPerSeason) + 1;
            int thisSeason = seasonStart + dayOfSeason - 1;
            return today <= thisSeason ? thisSeason : thisSeason + daysPerSeason;
        }

        /// <summary>그 날의 다음 날이 축제 날이면 true (축제의 전날). day 가 1 보다 작으면 false.</summary>
        public static bool IsFestivalEve(int day, int daysPerSeason, int dayOfSeason)
        {
            RequireSeasonDay(daysPerSeason, dayOfSeason);

            // 내일을 본다. 축제가 계절의 첫날이면 전날은 앞 계절의 마지막 날이다.
            return day >= GameCalendar.FirstDay && IsFestivalDay(day + 1, daysPerSeason, dayOfSeason);
        }

        private static void RequireSeasonDay(int daysPerSeason, int dayOfSeason)
        {
            if (daysPerSeason < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(daysPerSeason));
            }

            if (dayOfSeason < 1 || dayOfSeason > daysPerSeason)
            {
                throw new ArgumentOutOfRangeException(nameof(dayOfSeason));
            }
        }
    }
}
