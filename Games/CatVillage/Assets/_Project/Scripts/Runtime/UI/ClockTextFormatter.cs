using System;
using System.Globalization;

namespace CatGames.CatVillage.UI
{
    /// <summary>시계 글자를 만드는 순수 함수. 화면에 보이는 시각 표기는 전부 여기서 만든다.</summary>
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

        /// <summary>HUD 의 "Day N  HH:MM". 분은 표시 단위로 내림한다.</summary>
        public static string FormatClock(int day, int minuteOfDay, int stepMinutes)
        {
            return string.Format(
                CultureInfo.InvariantCulture, "Day {0}  {1}", day, FormatTime(FloorToStep(minuteOfDay, stepMinutes)));
        }
    }
}
