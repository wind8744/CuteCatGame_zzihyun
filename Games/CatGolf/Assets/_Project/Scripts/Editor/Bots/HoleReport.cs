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

        /// <summary>장치를 뺐을 때.</summary>
        public double ExpertWithoutGimmick { get; private set; } = double.NaN;
        public double HumanWithoutGimmick { get; private set; } = double.NaN;

        /// <summary>고양이가 어디에나 있다면 들어갈 톡 가운데 진짜 고양이가 못 따라가는 비율.</summary>
        public double FilteredByCat { get; private set; }
        public SightResult SightWithoutPounce { get; private set; }
        public SightResult Sight { get; private set; }
        public IReadOnlyList<AceRoute> Routes { get; private set; }

        /// <summary>고양이가 못 가는 데에 공이 서는 톡의 수.</summary>
        public int Stranded { get; private set; }

        /// <summary>긴 홀에서 장치를 뺐을 때, 고르는 봇이 두 타 안에 끝낸 비율.</summary>
        public double TwoStrokesWithoutGimmick { get; private set; } = double.NaN;

        /// <summary>장치를 빼면 새로 생기거나 사라지는 길: 두 판의 길 여덟씩을 서로의 판에서 쳐 본 확률의 차이 가운데 가장 큰 것.</summary>
        public double RouteChange { get; private set; } = double.NaN;

        /// <summary>장치를 뺐을 때, 덮치기 없는 사람의 한 수.</summary>
        public double PlainWithoutGimmick { get; private set; } = double.NaN;

        /// <summary>계획하는 봇의 결과. PlanPolicy 의 차례이고, 안 돌린 것은 null 이다.</summary>
        public PlanResult[] Plans { get; } = new PlanResult[Enum.GetValues(typeof(PlanPolicy)).Length];
        public double Seconds { get; private set; }

        /// <summary>홀의 글을 읽어 푼다. 홀 하나에 몇 초에서 1분쯤 걸린다.</summary>
        public static HoleReport Solve(string name, string text, ShotTuning tuning, ReportOptions options)
        {
            return Solve(name, HoleText.Parse(text), HoleText.HasGimmick(text) ? HoleText.Parse(text, true) : null, tuning, options);
        }

        /// <summary>배치로 푼다. bare 는 장치를 뺀 홀이고, 빼 볼 장치가 없으면 null 이다.</summary>
        public static HoleReport Solve(string name, HoleData hole, HoleData bare, ShotTuning tuning, ReportOptions options)
        {
            Stopwatch clock = Stopwatch.StartNew();
            var field = new Field(hole, tuning);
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
            if (bare != null) report.SolveWithoutGimmick(new Field(bare, tuning), expert, options);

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
            const double Hundred = 100.0;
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
                BareExpert = Hundred * ExpertWithoutGimmick,
                BareHuman = Hundred * HumanWithoutGimmick,
                BarePlain = Hundred * PlainWithoutGimmick,
                RouteChange = Hundred * RouteChange,
            };
            if (IsLong)
            {
                score.Two = Hundred * full.TwoStrokeShare;
                score.Plan = full.AverageStrokes;
                score.PlanPlain = plain.AverageStrokes;
                score.BareTwo = Hundred * TwoStrokesWithoutGimmick;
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

        private void SolveWithoutGimmick(Field bare, AceSearch withGimmick, ReportOptions options)
        {
            var map = new WalkMap(bare);
            var drops = new DropTable(bare, map);
            var expert = new AceSearch(bare, map, BotNoise.Expert, drops);
            List<AceRoute> routes = expert.FindRoutes(ComparedRoutes);
            ExpertWithoutGimmick = routes.Count > 0 ? routes[0].Chance : 0.0;
            RouteChange = 0.0;
            foreach (AceRoute route in routes) RouteChange = Math.Max(RouteChange, route.Chance - withGimmick.Reaim(route).Chance);
            foreach (AceRoute route in withGimmick.FindRoutes(ComparedRoutes)) RouteChange = Math.Max(RouteChange, route.Chance - expert.Reaim(route).Chance);
            HumanWithoutGimmick = BestChance(new AceSearch(bare, map, BotNoise.Human, drops));
            PlainWithoutGimmick = BestChance(new AceSearch(bare, map, BotNoise.Human, null));
            if (IsLong) TwoStrokesWithoutGimmick = PlayPlan(bare, map, PlanPolicy.Full, options).TwoStrokeShare;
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
