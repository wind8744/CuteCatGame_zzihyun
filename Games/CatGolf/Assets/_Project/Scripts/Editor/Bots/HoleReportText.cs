using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CatGames.CatGolf.Bots
{
    /// <summary>홀 보고를 M1 §7.3–7.4 와 같은 모양의 표로 적는다.</summary>
    public static class HoleReportText
    {
        private const string Missing = "–";

        /// <summary>홀마다 한 줄. M1 §7.4 의 열과, 길 셋, 못 끝낸 판이 붙는다.</summary>
        public static string FormatHoles(IReadOnlyList<HoleReport> reports)
        {
            var text = new StringBuilder();
            text.Append("| 홀 | 덮치기 없이 (전문/사람) | 한 수 (전문/사람/초보) | 장치 없이 (전문/사람) | 고양이가 거른 톡 | 보이는 봇 (타수, 첫 판 홀인원) | 파 (잰 것) | 파+1 안 | 못 끝낸 판 | 길: 방향 세기 확률 | 초 |\n");
            text.Append("|---|---|---|---|---|---|---|---|---|---|---|\n");
            foreach (HoleReport report in reports) text.Append(FormatHole(report)).Append('\n');
            return text.ToString();
        }

        public static string FormatHole(HoleReport report)
        {
            string ace = Percent(report.ExpertAce) + " / " + Percent(report.HumanAce) + " / " + Percent(report.NoviceAce);
            PlanResult plain = report.Plan(PlanPolicy.NoPounce);
            PlanResult full = report.Plan(PlanPolicy.Full);
            if (report.IsLong && plain != null && full != null)
            {
                ace = "긴 홀: 두 타 " + Percent(full.TwoStrokeShare) + " (덮치기 없이 " + Percent(plain.TwoStrokeShare) + ")";
            }

            var routes = new List<string>();
            foreach (AceRoute route in report.Routes)
            {
                routes.Add(Number(route.Angle * 180.0 / Math.PI, "F0") + "° " + Number(route.Range, "F1") + " " + Percent(route.Chance));
            }

            string[] cells =
            {
                report.Name,
                Percent(report.ExpertWithoutPounce) + " / " + Percent(report.HumanWithoutPounce),
                ace,
                double.IsNaN(report.ExpertWithoutGimmick) ? Missing : Percent(report.ExpertWithoutGimmick) + " / " + Percent(report.HumanWithoutGimmick),
                double.IsNaN(report.FilteredByCat) ? Missing : Percent(report.FilteredByCat),
                Number(report.SightWithoutPounce.AverageStrokes, "F2") + " → " + Number(report.Sight.AverageStrokes, "F2") + ", " + Percent(report.Sight.OneStrokeShare),
                report.Par + " (" + Number(report.SightWithoutPounce.AverageStrokes, "F0") + ")",
                Percent(report.Sight.SafeShare),
                (report.SightWithoutPounce.Unfinished + report.Sight.Unfinished).ToString(CultureInfo.InvariantCulture),
                routes.Count > 0 ? string.Join(" · ", routes) : Missing,
                Number(report.Seconds, "F0"),
            };
            return "| " + string.Join(" | ", cells) + " |";
        }

        /// <summary>검증 도장 옆에 적는 잰 값 한 줄 (StampBook).</summary>
        public static string FormatNote(HoleReport report)
        {
            PlanResult full = report.Plan(PlanPolicy.Full);
            string ace = report.IsLong && full != null
                ? "두 타 " + Percent(full.TwoStrokeShare)
                : "한 수 " + Percent(report.ExpertAce) + "/" + Percent(report.HumanAce) + "/" + Percent(report.NoviceAce);
            return "파 " + report.Par + ", " + ace + ", 덮치기 없이 " + Percent(report.HumanWithoutPounce) + ", 파+1 안 " + Percent(report.Sight.SafeShare)
                + ", 못 끝낸 판 " + (report.SightWithoutPounce.Unfinished + report.Sight.Unfinished);
        }

        /// <summary>덮치기가 하는 일 (M1 §7.3): 계획하는 봇 다섯의 평균. 첫 톡의 홀처럼 덮치기 없이도 한 타에 되는 홀은 names 로 뺀다.</summary>
        public static string FormatPlans(IReadOnlyList<HoleReport> reports, Predicate<string> isSkipped)
        {
            var text = new StringBuilder();
            text.Append("| | 짧은 홀: 평균 타수 | 홀인원 | 긴 홀: 평균 타수 | 두 타 안 | 좋은 때 (s, 홀마다의 가장 짧은 것 – 긴 것) |\n|---|---|---|---|---|---|\n");
            foreach (PlanPolicy policy in Enum.GetValues(typeof(PlanPolicy)))
            {
                var shorts = new List<PlanResult>();
                var longs = new List<PlanResult>();
                foreach (HoleReport report in reports)
                {
                    if (report.Plan(policy) == null || isSkipped(report.Name)) continue;
                    (report.IsLong ? longs : shorts).Add(report.Plan(policy));
                }

                double least = double.MaxValue;
                double most = 0.0;
                foreach (PlanResult result in shorts)
                {
                    least = Math.Min(least, result.PounceWindow);
                    most = Math.Max(most, result.PounceWindow);
                }

                text.Append("| ").Append(Label(policy))
                    .Append(" | ").Append(Average(shorts, r => r.AverageStrokes, "F2"))
                    .Append(" | ").Append(Average(shorts, r => 100.0 * r.OneStrokeShare, "F0"))
                    .Append(" % | ").Append(Average(longs, r => r.AverageStrokes, "F2"))
                    .Append(" | ").Append(Average(longs, r => 100.0 * r.TwoStrokeShare, "F0"))
                    .Append(" % | ").Append(most > 0.0 ? Number(least, "F2") + " – " + Number(most, "F2") : Missing).Append(" |\n");
            }

            return text.ToString();
        }

        private static string Label(PlanPolicy policy)
        {
            switch (policy)
            {
                case PlanPolicy.NoPounce: return "덮치기 없음";
                case PlanPolicy.RecklessCatch: return "되는 대로 잡기";
                case PlanPolicy.RecklessBat: return "되는 대로 컵 쪽으로 치기";
                case PlanPolicy.CatchOnly: return "잡기만, 때를 골라";
                default: return "때와 방향을 골라";
            }
        }

        private static string Average(List<PlanResult> results, Func<PlanResult, double> read, string format)
        {
            if (results.Count == 0) return Missing;
            double sum = 0.0;
            foreach (PlanResult result in results) sum += read(result);
            return Number(sum / results.Count, format);
        }

        private static string Percent(double share)
        {
            return Number(100.0 * share, "F0");
        }

        private static string Number(double value, string format)
        {
            return value.ToString(format, CultureInfo.InvariantCulture);
        }
    }
}
