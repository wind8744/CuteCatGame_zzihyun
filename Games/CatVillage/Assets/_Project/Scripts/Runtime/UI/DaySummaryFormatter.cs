using System;
using System.Globalization;
using System.Text;
using UnityEngine.Localization.Tables;
using CatGames.CatVillage.Core;

namespace CatGames.CatVillage.UI
{
    /// <summary>하루 정산 화면과 "그동안" 화면의 문장을 만드는 순수 함수. 정산 문장은 전부 여기서 만들고, 낱말과 어순은 받은 표에서 온다.</summary>
    public static class DaySummaryFormatter
    {
        private const int SingularDayCount = 1;
        private const int NextDayOffset = 1;

        /// <summary>"Spring 3, Year 1" (끝난 날의 계절, 계절 안의 날, 해). 앱을 꺼 둔 사이의 정산이면 "While you were away". daysPerSeason 이 1 보다 작으면 예외를 던진다.</summary>
        public static string FormatTitle(StringTable table, DaySummary summary, int daysPerSeason)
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
                return GameText.Get(table, TextKeys.SummaryAwayTitle);
            }

            int day = summary.EndedDay;
            string date = ClockTextFormatter.FormatDate(
                table, GameCalendar.GetSeason(day, daysPerSeason), GameCalendar.GetDayOfSeason(day, daysPerSeason));
            return GameText.Format(
                table,
                TextKeys.SummaryTitle,
                date,
                GameCalendar.GetYear(day, daysPerSeason).ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// 첫 줄은 잠든 시각(시계와 같은 표시 단위로 내림한다)이나 강제 취침 문구, 그 아래로 더해진 줄이 한 줄씩 온다.
        /// 앱을 꺼 둔 사이의 정산이면 첫 줄이 "1 day passed." 나 "N days passed." 다 (잠든 시각도 강제 취침 문구도 없다).
        /// 줄은 "\n" 으로 나눈다. stepMinutes 가 1 보다 작으면 예외를 던진다.
        /// </summary>
        public static string FormatBody(StringTable table, DaySummary summary, int stepMinutes)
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
                    builder.Append(GameText.Get(table, TextKeys.SummaryAwayOne));
                }
                else
                {
                    builder.Append(GameText.Format(
                        table, TextKeys.SummaryAwayDays, summary.AwayDays.ToString(CultureInfo.InvariantCulture)));
                }
            }
            else if (summary.WasForced)
            {
                builder.Append(GameText.Get(table, TextKeys.SummaryForced));
            }
            else
            {
                int shownMinute = ClockTextFormatter.FloorToStep(summary.SleptAtMinute, stepMinutes);
                builder.Append(GameText.Format(table, TextKeys.SummarySlept, ClockTextFormatter.FormatTime(shownMinute)));
            }

            for (int i = 0; i < summary.Lines.Count; i++)
            {
                DaySummaryLine line = summary.Lines[i];
                builder.Append('\n');

                // 줄의 라벨은 이미 표에서 꺼낸 글자다. 값이 있으면 표의 서식으로 잇는다.
                if (string.IsNullOrEmpty(line.Value))
                {
                    builder.Append(line.Label);
                }
                else
                {
                    builder.Append(GameText.Format(table, TextKeys.SummaryLine, line.Label, line.Value));
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// FormatBody(summary, stepMinutes) 의 결과에, 이 정산이 끝난 뒤 맞는 날이 다른 계절이면 끝줄 "Summer has come." 을 붙인다.
        /// 맞는 날은 끝난 날 + 1 이고, 앱을 꺼 둔 사이의 정산이면 끝난 날 + AwayDays 다. daysPerSeason 이 1 보다 작으면 예외를 던진다.
        /// </summary>
        public static string FormatBody(StringTable table, DaySummary summary, int stepMinutes, int daysPerSeason)
        {
            string body = FormatBody(table, summary, stepMinutes);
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

            string season = ClockTextFormatter.FormatSeason(table, GameCalendar.GetSeason(resumedDay, daysPerSeason));
            return body + "\n" + GameText.Format(table, TextKeys.SummarySeasonCome, season);
        }
    }
}
