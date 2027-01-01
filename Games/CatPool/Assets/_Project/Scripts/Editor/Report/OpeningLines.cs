using System.Collections.Generic;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>
    /// 첫 샷에 눈으로 보이는 곧은 길 (허브 §7): 공마다 구멍마다 하나. 그대로 겨눠 떨리는 손으로 쳤을 때 정말 되는 비율을 잰다.
    /// OpeningSearch 가 "너무 좋은 첫 샷이 없나" 를 보면 이것은 "처음 앉은 사람이 노려 볼 것이 있나" 를 본다.
    /// </summary>
    internal static class OpeningLines
    {
        // 이보다 비끼는 길은 봇에게는 보여도 사람의 눈에는 길이 아니다 (맞는 각의 코사인, 63도)
        private const double LeastCut = 0.45;
        private const double DirectTravel = 1.8;
        private const double CatchTravel = 1.25;
        private const int Times = 4000;
        private const ulong Series = 9;
        private const ulong SeriesStride = 100003UL;

        /// <summary>그 그림에서 먼저 치는 사람에게 보이는 길들. 확률이 조금이라도 있는 것만.</summary>
        public static List<OpeningLine> All(MatchSetup setup, Hand hand)
        {
            var found = new List<OpeningLine>();
            var match = new PoolMatch(setup);
            var sight = new Sight(setup);
            match.Open(0, 0);
            for (int ball = 1; ball < match.Balls.Count; ball++)
            {
                for (int pocket = 0; pocket < setup.Table.PocketCount; pocket++)
                {
                    if (pocket == match.SeatOf(1) || !sight.TryAim(match.Balls, ball, pocket, out AimLine line)) continue;
                    bool isCatch = pocket == match.SeatOf(0);
                    double chance = isCatch
                        ? sight.CatchChance(match.Balls, ball, pocket, line, hand, setup.ReachOf(0))
                        : sight.PotChance(match.Balls, ball, pocket, line, hand);
                    if (chance > 0.0) found.Add(new OpeningLine(ball, pocket, isCatch, line, sight.SpeedToSend(line, line.BallDistance * (isCatch ? CatchTravel : DirectTravel))));
                }
            }

            return found;
        }

        /// <summary>한눈에 보이는 길 가운데 가장 잘 되는 것의 비율 (%). 없으면 0 이다.</summary>
        public static double Best(MatchSetup setup, Hand hand)
        {
            double best = 0.0;
            foreach (OpeningLine line in All(setup, hand)) if (line.Aim.Cut >= LeastCut) best = System.Math.Max(best, Rate(setup, line, hand));
            return best;
        }

        /// <summary>그 길을 그 손으로 겨눠 쳤을 때 되는 비율 (%): 받기는 내 앞발이 색 공을 얻고, 바로 넣기는 들어가고 흰 공이 산다.</summary>
        public static double Rate(MatchSetup setup, in OpeningLine line, Hand hand)
        {
            var match = new PoolMatch(setup);
            PoolRandom random = PoolRandom.Of(Series, SeriesStride);
            Shot aimed = Shot.Toward(line.Aim.AimX, line.Aim.AimY, line.Speed);
            double error = hand.AimError(line.Aim.CueDistance, setup.Tuning.BallRadius);
            int good = 0;
            for (int i = 0; i < Times; i++)
            {
                match.Open((ulong)i, 0);
                double sideways = error * random.NextGauss();
                match.Shoot(aimed.Trembled(sideways, hand.Power * random.NextGauss(), setup.Tuning));
                if (line.IsCatch ? match.LastShot.OwnPawBall > BallSet.Cue : match.LastShot.Direct > 0 && match.LastShot.CueLoss == CueLoss.None) good++;
            }

            return 100.0 * good / Times;
        }
    }
}
