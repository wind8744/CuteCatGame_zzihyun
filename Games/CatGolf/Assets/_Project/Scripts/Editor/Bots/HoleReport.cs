using System;
using System.Collections.Generic;
using System.Diagnostics;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>홀 하나를 봇 넷으로 푼 결과. M1 §7.4 의 한 줄이다. 비율은 0–1, 안 잰 것은 NaN 이다.</summary>
    public sealed class HoleReport
    {
        /// <summary>전문이 스무 번에 한 번도 한 타에 못 넣으면 긴 홀로 본다.</summary>
        public const double LongHoleChance = 0.05;

        // 장치를 뺀 판과 견줄 길의 수. 셋만 보면 똑같이 쉬운 길들에 가려 새로 생긴 길을 놓친다.
        private const int ComparedRoutes = 8;
        private const double Hundred = 100.0;

        private HoleReport(string name, int par)
        {
            Name = name;
            Par = par;
        }

        public string Name { get; }
        public int Par { get; }

        /// <summary>한 타로는 못 끝내는 홀.</summary>
        public bool IsLong => ExpertAce < LongHoleChance;
        public double ExpertWithoutPounce { get; private set; }
        public double HumanWithoutPounce { get; private set; }
        public double ExpertAce { get; private set; }
        public double HumanAce { get; private set; }
        public double NoviceAce { get; private set; }

        /// <summary>장치를 하나씩 뺐을 때 (%).</summary>
        public List<GimmickScore> Gimmicks { get; } = new List<GimmickScore>();

        /// <summary>고양이가 어디에나 있다면 들어갈 톡 가운데 진짜 고양이가 못 따라가는 비율.</summary>
        public double FilteredByCat { get; private set; }
        public SightResult SightWithoutPounce { get; private set; }
        public SightResult Sight { get; private set; }
        public IReadOnlyList<AceRoute> Routes { get; private set; }

        /// <summary>고양이가 못 가는 데에 공이 서는 톡의 수.</summary>
        public int Stranded { get; private set; }

        /// <summary>오늘의 홀에서만 (DailySolver): 바탕 홀의 첫 톡이 아직 통하는 비율.</summary>
        public double OldTap { get; set; } = double.NaN;

        /// <summary>계획하는 봇의 결과. PlanPolicy 의 차례이고, 안 돌린 것은 null 이다.</summary>
        public PlanResult[] Plans { get; } = new PlanResult[Enum.GetValues(typeof(PlanPolicy)).Length];
        public double Seconds { get; private set; }

        /// <summary>홀의 글을 읽어 푼다. 홀 하나에 몇 초에서 몇 분쯤 걸린다. change 가 있으면 읽은 배치를 그것으로 바꿔 푼다 (오늘의 홀의 변형).</summary>
        public static HoleReport Solve(string name, string text, ShotTuning tuning, ReportOptions options, Func<HoleData, HoleData> change = null)
        {
            Stopwatch clock = Stopwatch.StartNew();
            var field = new Field(Read(text, change), tuning);
            var map = new WalkMap(field);
            var drops = new DropTable(field, map);
            var expert = new AceSearch(field, map, BotNoise.Expert, drops);
            var human = new AceSearch(field, map, BotNoise.Human, drops);
            var report = new HoleReport(name, field.Hole.Par)
            {
                ExpertWithoutPounce = BestChance(new AceSearch(field, map, BotNoise.Expert, null)),
                HumanWithoutPounce = BestChance(new AceSearch(field, map, BotNoise.Human, null)),
                HumanAce = BestChance(human),
                NoviceAce = BestChance(new AceSearch(field, map, BotNoise.Novice, drops)),
                FilteredByCat = MeasureFilter(new AceSearch(field, map, BotNoise.Human, drops, true), human),
                SightWithoutPounce = new SightBot(field, map, BotNoise.Novice, false).Play(options.SightEpisodes),
                Sight = new SightBot(field, map, BotNoise.Novice, true).Play(options.SightEpisodes),
                Routes = expert.FindRoutes(options.Routes),
                Stranded = expert.CountStranded(),
            };
            report.ExpertAce = report.Routes.Count > 0 ? report.Routes[0].Chance : 0.0;
            foreach (string gimmick in HoleGimmicks.Of(text)) report.SolveWithout(gimmick, new Field(Read(HoleGimmicks.Without(text, gimmick), change), tuning), expert, options);

            foreach (PlanPolicy policy in Enum.GetValues(typeof(PlanPolicy)))
            {
                bool isNeeded = options.WithAllPlans || (report.IsLong && (policy == PlanPolicy.NoPounce || policy == PlanPolicy.Full));
                if (!isNeeded) continue;
                report.Plans[(int)policy] = PlayPlan(field, map, policy, options);
            }

            report.Seconds = clock.Elapsed.TotalSeconds;
            return report;
        }

        /// <summary>계획하는 봇의 결과. 안 돌렸으면 null 이다.</summary>
        public PlanResult Plan(PlanPolicy policy)
        {
            return Plans[(int)policy];
        }

        /// <summary>합격 기준이 읽는 값만 모은 것 (도장에 적는 것).</summary>
        public HoleScore ToScore()
        {
            PlanResult full = Plan(PlanPolicy.Full);
            PlanResult plain = Plan(PlanPolicy.NoPounce);
            var score = new HoleScore
            {
                Par = Par,
                Long = IsLong ? 1.0 : 0.0,
                Expert = Hundred * ExpertAce,
                Human = Hundred * HumanAce,
                Novice = Hundred * NoviceAce,
                Plain = Hundred * HumanWithoutPounce,
                Filtered = Hundred * FilteredByCat,
                SightPlain = SightWithoutPounce.AverageStrokes,
                Sight = Sight.AverageStrokes,
                FirstTry = Hundred * Sight.OneStrokeShare,
                Safe = Hundred * Sight.SafeShare,
                Unfinished = SightWithoutPounce.Unfinished + Sight.Unfinished,
                Slow = SightWithoutPounce.Slow + Sight.Slow,
                Stranded = Stranded,
                OldTap = Hundred * OldTap,
            };
            score.Gimmicks.AddRange(Gimmicks);
            if (IsLong)
            {
                score.Two = Hundred * full.TwoStrokeShare;
                score.Plan = full.AverageStrokes;
                score.PlanPlain = plain.AverageStrokes;
                score.Bounces = full.TwoStrokeBounces;
                return score;
            }

            score.Ways = 0.0;
            foreach (AceRoute route in Routes)
            {
                if (Hundred * route.Chance >= HoleVerdict.LeastExpert) score.Ways++;
                if (route.Chance > 0.0 && !(route.Bounces >= score.Bounces)) score.Bounces = route.Bounces;
            }

            return score;
        }

        private static HoleData Read(string text, Func<HoleData, HoleData> change)
        {
            HoleData hole = HoleText.Parse(text);
            return change != null ? change(hole) : hole;
        }

        private void SolveWithout(string gimmick, Field bare, AceSearch withGimmick, ReportOptions options)
        {
            var map = new WalkMap(bare);
            var drops = new DropTable(bare, map);
            var expert = new AceSearch(bare, map, BotNoise.Expert, drops);
            List<AceRoute> routes = expert.FindRoutes(ComparedRoutes);
            double change = 0.0;
            foreach (AceRoute route in routes) change = Math.Max(change, route.Chance - withGimmick.Reaim(route).Chance);
            foreach (AceRoute route in withGimmick.FindRoutes(ComparedRoutes)) change = Math.Max(change, route.Chance - expert.Reaim(route).Chance);
            Gimmicks.Add(new GimmickScore(gimmick)
            {
                Expert = Hundred * (routes.Count > 0 ? routes[0].Chance : 0.0),
                Human = Hundred * BestChance(new AceSearch(bare, map, BotNoise.Human, drops)),
                Plain = Hundred * BestChance(new AceSearch(bare, map, BotNoise.Human, null)),
                RouteChange = Hundred * change,
                Two = IsLong ? Hundred * PlayPlan(bare, map, PlanPolicy.Full, options).TwoStrokeShare : double.NaN,
            });
        }

        private static PlanResult PlayPlan(Field field, WalkMap map, PlanPolicy policy, ReportOptions options)
        {
            var bot = new PlannerBot(field, map, policy, BotNoise.Human);
            bot.Learn(options.PlanPasses);
            return bot.Play(options.PlanEpisodes);
        }

        private static double BestChance(AceSearch search)
        {
            List<AceRoute> routes = search.FindRoutes(1);
            return routes.Count > 0 ? routes[0].Chance : 0.0;
        }

        private static double MeasureFilter(AceSearch everywhere, AceSearch here)
        {
            bool[] anywhere = everywhere.FindGoodShots();
            bool[] real = here.FindGoodShots();
            int good = 0;
            int kept = 0;
            for (int i = 0; i < anywhere.Length; i++)
            {
                if (!anywhere[i]) continue;
                good++;
                if (real[i]) kept++;
            }

            return good > 0 ? 1.0 - kept / (double)good : double.NaN;
        }
    }
}
