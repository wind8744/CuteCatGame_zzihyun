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
        /// 제목 아래의 첫 줄: 잠든 시각(시계와 같은 표시 단위로 내림한다)이나 강제 취침 문구.
        /// 앱을 꺼 둔 사이의 정산이면 "1 day passed." 나 "N days passed." 다 (잠든 시각도 강제 취침 문구도 없다).
        /// stepMinutes 가 1 보다 작으면 예외를 던진다.
        /// </summary>
        public static string FormatLead(StringTable table, DaySummary summary, int stepMinutes)
        {
            if (summary == null)
            {
                throw new ArgumentNullException(nameof(summary));
            }

            if (stepMinutes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(stepMinutes));
            }

            if (summary.IsAway)
            {
                return summary.AwayDays == SingularDayCount
                    ? GameText.Get(table, TextKeys.SummaryAwayOne)
                    : GameText.Format(table, TextKeys.SummaryAwayDays, summary.AwayDays.ToString(CultureInfo.InvariantCulture));
            }

            if (summary.WasForced)
            {
                return GameText.Get(table, TextKeys.SummaryForced);
            }

            int shownMinute = ClockTextFormatter.FloorToStep(summary.SleptAtMinute, stepMinutes);
            return GameText.Format(table, TextKeys.SummarySlept, ClockTextFormatter.FormatTime(shownMinute));
        }

        /// <summary>
        /// 더해진 줄을 한 줄씩 "\n" 으로 잇는다. 보일 것이 없는 날(IsRestful)은 "A restful day." 한 줄이다. 번 재화와 받은 선물은 줄이 아니다 (판이 그림 옆의 제 줄로 보인다).
        /// 이 정산이 끝난 뒤 맞는 날이 다른 계절이면 끝줄 "Summer has come." 을 붙인다. 맞는 날은 끝난 날 + 1 이고, 앱을 꺼 둔 사이의 정산이면 끝난 날 + AwayDays 다.
        /// daysPerSeason 이 1 보다 작으면 예외를 던진다.
        /// </summary>
        public static string FormatLines(StringTable table, DaySummary summary, int daysPerSeason)
        {
            if (summary == null)
            {
                throw new ArgumentNullException(nameof(summary));
            }

            if (daysPerSeason < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(daysPerSeason));
            }

            var builder = new StringBuilder();
            if (IsRestful(summary))
            {
                AppendLine(builder, GameText.Get(table, TextKeys.SummaryRest));
            }

            for (int i = 0; i < summary.Lines.Count; i++)
            {
                DaySummaryLine line = summary.Lines[i];

                // 줄의 라벨은 이미 표에서 꺼낸 글자다. 값이 있으면 표의 서식으로 잇는다.
                AppendLine(
                    builder,
                    string.IsNullOrEmpty(line.Value) ? line.Label : GameText.Format(table, TextKeys.SummaryLine, line.Label, line.Value));
            }

            int resumedDay = summary.EndedDay + (summary.IsAway ? summary.AwayDays : NextDayOffset);
            if (GameCalendar.GetSeasonIndex(resumedDay, daysPerSeason)
                != GameCalendar.GetSeasonIndex(summary.EndedDay, daysPerSeason))
            {
                string season = ClockTextFormatter.FormatSeason(table, GameCalendar.GetSeason(resumedDay, daysPerSeason));
                AppendLine(builder, GameText.Format(table, TextKeys.SummarySeasonCome, season));
            }

            return builder.ToString();
        }

        /// <summary>
        /// 쉰 날인가: 스스로 잤고, 더해진 줄도 번 재화도 받은 선물도 없다. 쉰 날도 하루라 빈 판 대신 한 줄을 보인다. 계절이 바뀐 것은 세지 않는다.
        /// 억지 잠과 그동안에는 아니다: 쓰러져 잠든 밤이나 비운 며칠에 "푹 쉬었어요" 는 맞지 않고, 첫 줄이 이미 그날을 말한다.
        /// </summary>
        public static bool IsRestful(DaySummary summary)
        {
            return !summary.WasForced && !summary.IsAway && summary.Lines.Count == 0 && summary.CoinsEarned == 0 && !summary.HasGift;
        }

        /// <summary>값이 있는 줄 ("거둔 것: 3") 이 하나라도 있는가. 문장뿐이면 (선물, 쉰 날, 계절) 판이 줄을 가운데에 놓고 가르지 않는다.</summary>
        public static bool HasCounts(DaySummary summary)
        {
            for (int i = 0; i < summary.Lines.Count; i++)
            {
                if (!string.IsNullOrEmpty(summary.Lines[i].Value))
                {
                    return true;
                }
            }

            return false;
        }

        private static void AppendLine(StringBuilder builder, string line)
        {
            if (builder.Length > 0)
            {
                builder.Append('\n');
            }

            builder.Append(line);
        }
    }
}
