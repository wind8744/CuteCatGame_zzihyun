using System;
using System.Globalization;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.UI
{
    /// <summary>시계 글자를 만드는 순수 함수. 화면에 보이는 시각 표기는 전부 여기서 만든다.</summary>
    public static class ClockTextFormatter
    {
        private const int MinutesPerHour = 60;
        private const string DateFormat = "{0} {1}";
        private const string ClockFormat = "{0}  {1}";
        private const string SpringName = "Spring";
        private const string SummerName = "Summer";
        private const string AutumnName = "Autumn";
        private const string WinterName = "Winter";

        /// <summary>표시 단위로 내림한 분. stepMinutes 가 1 보다 작으면 예외를 던진다.</summary>
        public static int FloorToStep(int minuteOfDay, int stepMinutes)
        {
            if (stepMinutes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(stepMinutes));
            }

            int clamped = Math.Max(0, minuteOfDay);
            return clamped - clamped % stepMinutes;
        }

        /// <summary>"HH:MM". 1440 은 "24:00" 이다. 음수는 0 으로 본다.</summary>
        public static string FormatTime(int minuteOfDay)
        {
            int clamped = Math.Max(0, minuteOfDay);
            return string.Format(
                CultureInfo.InvariantCulture, "{0:00}:{1:00}", clamped / MinutesPerHour, clamped % MinutesPerHour);
        }

        /// <summary>HUD 의 "Day N  HH:MM". 분은 표시 단위로 내림한다.</summary>
        public static string FormatClock(int day, int minuteOfDay, int stepMinutes)
        {
            return string.Format(
                CultureInfo.InvariantCulture, "Day {0}  {1}", day, FormatTime(FloorToStep(minuteOfDay, stepMinutes)));
        }

        /// <summary>계절의 영어 이름 ("Spring", "Summer", "Autumn", "Winter"). 모르는 값이면 ArgumentOutOfRangeException.</summary>
        public static string FormatSeason(Season season)
        {
            switch (season)
            {
                case Season.Spring:
                    return SpringName;
                case Season.Summer:
                    return SummerName;
                case Season.Autumn:
                    return AutumnName;
                case Season.Winter:
                    return WinterName;
                default:
                    throw new ArgumentOutOfRangeException(nameof(season));
            }
        }

        /// <summary>"Spring 3". 계절과 계절 안의 날.</summary>
        public static string FormatDate(Season season, int dayOfSeason)
        {
            return string.Format(CultureInfo.InvariantCulture, DateFormat, FormatSeason(season), dayOfSeason);
        }

        /// <summary>HUD 의 "Spring 3  06:00". 분은 표시 단위로 내림한다.</summary>
        public static string FormatClock(Season season, int dayOfSeason, int minuteOfDay, int stepMinutes)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                ClockFormat,
                FormatDate(season, dayOfSeason),
                FormatTime(FloorToStep(minuteOfDay, stepMinutes)));
        }
    }
}
