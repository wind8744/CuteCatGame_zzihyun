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

        // 허브 §17.3
        private const double LeastWindow = 0.15;
        private const double LearnedGain = 0.15;
        private const double FilteredEnough = 0.3;
        private const double MostLaterSeconds = 3.0;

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
                routes.Add(Number(route.Angle * 180.0 / Math.PI, "F0") + "° " + Number(route.Range, "F1") + " " + Percent(route.Chance) + " 튕김 " + Number(route.Bounces, "F0"));
            }

            string[] cells =
            {
                report.Name,
                Percent(report.ExpertWithoutPounce) + " / " + Percent(report.HumanWithoutPounce),
                ace,
                report.Gimmicks.Count == 0 ? Missing : string.Join(" · ", report.Gimmicks.ConvertAll(bare => FormatBare(bare))),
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

        private static string FormatBare(GimmickScore bare)
        {
            string ace = Number(bare.Expert, "F0") + " / " + Number(bare.Human, "F0");
            return bare.Gimmick + " " + (double.IsNaN(bare.Two) ? ace : "두 타 " + Number(bare.Two, "F0"));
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

        /// <summary>덮치기의 목표 (허브 §17.3) 를 한 표로. 계획하는 봇 다섯을 모두 돌린 보고여야 한다.</summary>
        public static string FormatGoals(IReadOnlyList<HoleReport> reports, Predicate<string> isSkipped)
        {
            var shorts = new List<HoleReport>();
            foreach (HoleReport report in reports)
            {
                if (!report.IsLong && !isSkipped(report.Name)) shorts.Add(report);
            }

            double none = Mean(PlanPolicy.NoPounce);
            double reckless = Math.Min(Mean(PlanPolicy.RecklessCatch), Mean(PlanPolicy.RecklessBat));
            List<HoleReport> hasty = shorts.FindAll(r => r.Plan(PlanPolicy.Full).PounceWindow < LeastWindow);
            List<HoleReport> learned = shorts.FindAll(r => r.NoviceAce - r.Sight.OneStrokeShare >= LearnedGain);
            List<HoleReport> filtered = shorts.FindAll(r => r.FilteredByCat > FilteredEnough);
            List<HoleReport> slow = shorts.FindAll(r => r.Plan(PlanPolicy.Full).LaterSeconds > MostLaterSeconds);
            var text = new StringBuilder("| 목표 | 잰 값 | 됐나 |\n|---|---|---|\n");
            Row("되는 대로 덮치면 0.3타 넘게 나쁘다", "+" + Number(reckless - none, "F2") + "타", reckless - none >= 0.3);
            Row("때와 방향을 고르면 0.5타 넘게 좋다", Number(Mean(PlanPolicy.Full) - none, "F2") + "타", none - Mean(PlanPolicy.Full) >= 0.5);
            Row("잡기만으로는 거의 달라지지 않는다 (0.3타 안)", Number(Mean(PlanPolicy.CatchOnly) - none, "F2") + "타", Math.Abs(Mean(PlanPolicy.CatchOnly) - none) <= 0.3);
            Row("좋은 때가 0.15초보다 길다", "짧은 홀: " + Names(hasty), hasty.Count == 0);
            Row("알아내는 홀이 셋에 하나 넘는다", learned.Count + "/" + shorts.Count + ": " + Names(learned), 3 * learned.Count >= shorts.Count);
            Row("고양이가 거른 톡이 30 % 넘는 홀이 코스마다 둘 이상이다", Names(filtered), HoleVerdict.HasEnoughPerCourse(shorts.ConvertAll(NumberOf), filtered.ConvertAll(NumberOf)));
            Row("둘째 톡부터 컵까지 3초 안", "넘는 홀: " + Names(slow), slow.Count == 0);
            return text.ToString();

            double Mean(PlanPolicy policy)
            {
                double sum = 0.0;
                foreach (HoleReport report in shorts) sum += report.Plan(policy).AverageStrokes;
                return sum / shorts.Count;
            }

            void Row(string goal, string value, bool isMet)
            {
                text.Append("| ").Append(goal).Append(" | ").Append(value).Append(" | ").Append(isMet ? "예" : "아니오").Append(" |\n");
            }
        }

        private static int NumberOf(HoleReport report)
        {
            return int.Parse(report.Name.Split('_')[0], CultureInfo.InvariantCulture);
        }

        private static string Names(List<HoleReport> reports)
        {
            return reports.Count > 0 ? string.Join(", ", reports.ConvertAll(report => report.Name.Split('_')[0])) : "없음";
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
