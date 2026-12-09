using System;
using System.Globalization;
using UnityEngine.Localization.Tables;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.UI
{
    /// <summary>시계 글자를 만드는 순수 함수. 화면에 보이는 시각 표기는 전부 여기서 만들고, 낱말과 어순은 받은 표에서 온다.</summary>
    public static class ClockTextFormatter
    {
        private const int MinutesPerHour = 60;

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


        /// <summary>계절의 이름 (표의 글자). 모르는 값이면 ArgumentOutOfRangeException.</summary>
        public static string FormatSeason(StringTable table, Season season)
        {
            return GameText.Get(table, TextKeys.SeasonName(season));
        }

        /// <summary>"Spring 3" 꼴의 날짜. 계절과 계절 안의 날을 표의 어순대로 잇는다.</summary>
        public static string FormatDate(StringTable table, Season season, int dayOfSeason)
        {
            return GameText.Format(
                table,
                TextKeys.ClockDate,
                FormatSeason(table, season),
                dayOfSeason.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>HUD 의 "Spring 3  06:00". 분은 표시 단위로 내림한다.</summary>
        public static string FormatClock(StringTable table, Season season, int dayOfSeason, int minuteOfDay, int stepMinutes)
        {
            return GameText.Format(
                table,
                TextKeys.ClockHud,
                FormatDate(table, season, dayOfSeason),
                FormatTime(FloorToStep(minuteOfDay, stepMinutes)));
        }
    }
}
