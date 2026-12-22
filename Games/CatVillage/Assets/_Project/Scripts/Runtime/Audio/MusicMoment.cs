using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.Audio
{
    /// <summary>곡과 환경음을 정하는 데 드는 것 전부 (MusicPlan 이 읽는다).</summary>
    public readonly struct MusicMoment
    {
        public MusicMoment(int day, int dayOfSeason, int minuteOfDay, Season season, Weather weather, bool isIndoor, bool isAtFestival)
        {
            Day = day;
            DayOfSeason = dayOfSeason;
            MinuteOfDay = minuteOfDay;
            Season = season;
            Weather = weather;
            IsIndoor = isIndoor;
            IsAtFestival = isAtFestival;
        }

        public int Day { get; }

        /// <summary>계절 안의 날 (1 부터).</summary>
        public int DayOfSeason { get; }

        public int MinuteOfDay { get; }

        public Season Season { get; }

        public Weather Weather { get; }

        public bool IsIndoor { get; }

        /// <summary>축제가 열려 있고 그 지역에 있으면 true.</summary>
        public bool IsAtFestival { get; }
    }
}
