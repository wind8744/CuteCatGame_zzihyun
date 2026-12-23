using System;
using System.Collections.Generic;
using System.Diagnostics;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>홀 하나를 봇 넷으로 푼 결과. M1 §7.4 의 한 줄이다. 비율은 0–1, 안 잰 것은 NaN 이다.</summary>
    public sealed class HoleReport
    {
        // 전문이 스무 번에 한 번도 한 타에 못 넣으면 긴 홀로 본다
        private const double LongHoleChance = 0.05;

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

        /// <summary>계획하는 봇의 결과. PlanPolicy 의 차례이고, 안 돌린 것은 null 이다.</summary>
        public PlanResult[] Plans { get; } = new PlanResult[Enum.GetValues(typeof(PlanPolicy)).Length];
        public double Seconds { get; private set; }

        /// <summary>홀의 글을 읽어 푼다. 홀 하나에 몇 초에서 1분쯤 걸린다.</summary>
        public static HoleReport Solve(string name, string text, ShotTuning tuning, ReportOptions options)
        {
            Stopwatch clock = Stopwatch.StartNew();
            var field = new Field(HoleText.Parse(text), tuning);
            var map = new WalkMap(field);
            var report = new HoleReport(name, field.Hole.Par)
            {
                ExpertWithoutPounce = BestChance(field, map, BotNoise.Expert, false),
                HumanWithoutPounce = BestChance(field, map, BotNoise.Human, false),
                HumanAce = BestChance(field, map, BotNoise.Human, true),
                NoviceAce = BestChance(field, map, BotNoise.Novice, true),
                FilteredByCat = MeasureFilter(field, map),
                SightWithoutPounce = new SightBot(field, map, BotNoise.Novice, false).Play(options.SightEpisodes),
                Sight = new SightBot(field, map, BotNoise.Novice, true).Play(options.SightEpisodes),
                Routes = new AceSearch(field, map, BotNoise.Expert, true).FindRoutes(options.Routes),
            };
            report.ExpertAce = report.Routes.Count > 0 ? report.Routes[0].Chance : 0.0;

            if (HoleText.HasGimmick(text))
            {
                var bare = new Field(HoleText.Parse(text, true), tuning);
                var bareMap = new WalkMap(bare);
                report.ExpertWithoutGimmick = BestChance(bare, bareMap, BotNoise.Expert, true);
                report.HumanWithoutGimmick = BestChance(bare, bareMap, BotNoise.Human, true);
            }

            foreach (PlanPolicy policy in Enum.GetValues(typeof(PlanPolicy)))
            {
                bool isNeeded = options.WithAllPlans || (report.IsLong && (policy == PlanPolicy.NoPounce || policy == PlanPolicy.Full));
                if (!isNeeded) continue;
                var bot = new PlannerBot(field, map, policy, BotNoise.Human);
                bot.Learn(options.PlanPasses);
                report.Plans[(int)policy] = bot.Play(options.PlanEpisodes);
            }

            report.Seconds = clock.Elapsed.TotalSeconds;
            return report;
        }

        /// <summary>계획하는 봇의 결과. 안 돌렸으면 null 이다.</summary>
        public PlanResult Plan(PlanPolicy policy)
        {
            return Plans[(int)policy];
        }

        private static double BestChance(Field field, WalkMap map, BotNoise noise, bool usesPounce)
        {
            List<AceRoute> routes = new AceSearch(field, map, noise, usesPounce).FindRoutes(1);
            return routes.Count > 0 ? routes[0].Chance : 0.0;
        }

        private static double MeasureFilter(Field field, WalkMap map)
        {
            bool[] anywhere = new AceSearch(field, map, BotNoise.Human, true, true).FindGoodShots();
            bool[] real = new AceSearch(field, map, BotNoise.Human, true).FindGoodShots();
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
