using System;
using System.Globalization;
using System.Text;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.UI
{
    /// <summary>하루 정산 화면과 "그동안" 화면의 문장을 만드는 순수 함수. 정산 문장은 전부 여기서 만든다.</summary>
    public static class DaySummaryFormatter
    {
        private const string TitleFormat = "Day {0} complete";
        private const string DateTitleFormat = "{0}, Year {1}";
        private const string SeasonLineFormat = "{0} has come.";
        private const string SleptFormat = "Fell asleep at {0}.";
        private const string ForcedText = "Dozed off. A neighbor carried you home.";
        private const string AwayTitle = "While you were away";
        private const string AwayOneDayText = "1 day passed.";
        private const string AwayDaysFormat = "{0} days passed.";
        private const int SingularDayCount = 1;
        private const int NextDayOffset = 1;
        private const string LineSeparator = ": ";

        /// <summary>"Day N complete". 앱을 꺼 둔 사이의 정산이면 "While you were away" (날짜가 들어가지 않는다).</summary>
        public static string FormatTitle(DaySummary summary)
        {
            if (summary == null)
            {
                throw new ArgumentNullException(nameof(summary));
            }

            if (summary.IsAway)
            {
                return AwayTitle;
            }

            return string.Format(CultureInfo.InvariantCulture, TitleFormat, summary.EndedDay);
        }

        /// <summary>"Spring 3, Year 1" (끝난 날의 계절, 계절 안의 날, 해). 앱을 꺼 둔 사이의 정산이면 "While you were away". daysPerSeason 이 1 보다 작으면 예외를 던진다.</summary>
        public static string FormatTitle(DaySummary summary, int daysPerSeason)
        {
            if (summary == null)
            {
                throw new ArgumentNullException(nameof(summary));
            }

            // 날짜가 들어가지 않는 그동안 정산이어도 먼저 본다.
            if (daysPerSeason < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(daysPerSeason));
            }

            if (summary.IsAway)
            {
                return AwayTitle;
            }

            int day = summary.EndedDay;
            string date = ClockTextFormatter.FormatDate(
                GameCalendar.GetSeason(day, daysPerSeason), GameCalendar.GetDayOfSeason(day, daysPerSeason));
            return string.Format(
                CultureInfo.InvariantCulture, DateTitleFormat, date, GameCalendar.GetYear(day, daysPerSeason));
        }

        /// <summary>
        /// 첫 줄은 잠든 시각(시계와 같은 표시 단위로 내림한다)이나 강제 취침 문구, 그 아래로 더해진 줄이 한 줄씩 온다.
        /// 앱을 꺼 둔 사이의 정산이면 첫 줄이 "1 day passed." 나 "N days passed." 다 (잠든 시각도 강제 취침 문구도 없다).
        /// 줄은 "\n" 으로 나눈다. stepMinutes 가 1 보다 작으면 예외를 던진다.
        /// </summary>
        public static string FormatBody(DaySummary summary, int stepMinutes)
        {
            if (summary == null)
            {
                throw new ArgumentNullException(nameof(summary));
            }

            if (stepMinutes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(stepMinutes));
            }

            var builder = new StringBuilder();
            if (summary.IsAway)
            {
                if (summary.AwayDays == SingularDayCount)
                {
                    builder.Append(AwayOneDayText);
                }
                else
                {
                    builder.AppendFormat(CultureInfo.InvariantCulture, AwayDaysFormat, summary.AwayDays);
                }
            }
            else if (summary.WasForced)
            {
                builder.Append(ForcedText);
            }
            else
            {
                int shownMinute = ClockTextFormatter.FloorToStep(summary.SleptAtMinute, stepMinutes);
                builder.AppendFormat(CultureInfo.InvariantCulture, SleptFormat, ClockTextFormatter.FormatTime(shownMinute));
            }

            for (int i = 0; i < summary.Lines.Count; i++)
            {
                DaySummaryLine line = summary.Lines[i];
                builder.Append('\n').Append(line.Label);
                if (!string.IsNullOrEmpty(line.Value))
                {
                    builder.Append(LineSeparator).Append(line.Value);
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// FormatBody(summary, stepMinutes) 의 결과에, 이 정산이 끝난 뒤 맞는 날이 다른 계절이면 끝줄 "Summer has come." 을 붙인다.
        /// 맞는 날은 끝난 날 + 1 이고, 앱을 꺼 둔 사이의 정산이면 끝난 날 + AwayDays 다. daysPerSeason 이 1 보다 작으면 예외를 던진다.
        /// </summary>
        public static string FormatBody(DaySummary summary, int stepMinutes, int daysPerSeason)
        {
            string body = FormatBody(summary, stepMinutes);
            if (daysPerSeason < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(daysPerSeason));
            }

            int resumedDay = summary.EndedDay + (summary.IsAway ? summary.AwayDays : NextDayOffset);
            if (GameCalendar.GetSeasonIndex(resumedDay, daysPerSeason)
                == GameCalendar.GetSeasonIndex(summary.EndedDay, daysPerSeason))
            {
                return body;
            }

            string season = ClockTextFormatter.FormatSeason(GameCalendar.GetSeason(resumedDay, daysPerSeason));
            return body + "\n" + string.Format(CultureInfo.InvariantCulture, SeasonLineFormat, season);
        }
    }
}
