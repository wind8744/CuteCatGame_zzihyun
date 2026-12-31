using System;
using System.Threading.Tasks;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>
    /// 고양이가 고르는 샷을 바꾸나 (M1 의 관문 A, §7.4). 내다보는 봇끼리의 판에서 샷마다 세 번 고르게 한다: 정말로 칠 것, 운만 바꿔 한 번 더, 고양이가 없는 규칙으로.
    /// 두 번째가 첫 번째와 같은 비율에서 세 번째가 같은 비율을 뺀 것이 고양이의 몫이다.
    /// </summary>
    internal static class AgainTable
    {
        private const ulong Series = 77;
        private const ulong AgainStream = 101;
        private const ulong NoCatStream = 102;

        private const int Counts = 7;

        // 설계 모델이 46 % 와 16 % 를 잴 때의 "같은 샷" (M1 §7.7): 방향이 3도 안, 세기가 25 % 안
        private const double SameDegrees = 3.0;
        private const double SameSpeedShare = 0.25;

        public static void Print(PoolData data, int games)
        {
            var total = new int[Counts];
            foreach (string rack in PoolSurvey.Racks)
            {
                MatchSetup setup = data.Setup(PoolData.PlainTable, rack);
                MatchSetup bare = data.Setup(PoolData.PlainTable, rack, false);
                Parallel.For(0, games, i =>
                {
                    int[] counts = Play(setup, bare, data.Hand(PoolData.NormalHand), Series + (ulong)i, i % PoolMatch.Sides);
                    lock (total)
                    {
                        for (int k = 0; k < total.Length; k++) total[k] += counts[k];
                    }
                });
            }

            double Percent(int count) => 100.0 * count / total[0];
            Console.WriteLine($"샷 {total[0]}개. 같은 샷(3도, 세기 25 % 안)을 다시: 고양이가 있으면 {Percent(total[1]):F1} %, 빼면 {Percent(total[2]):F1} %, 차 {Percent(total[1] - total[2]):F1} %p");
            Console.WriteLine($"같은 공을 다시: 있으면 {Percent(total[3]):F1} %, 빼면 {Percent(total[4]):F1} %, 차 {Percent(total[3] - total[4]):F1} %p");
            Console.WriteLine($"후보까지 꼭 같은 샷을 다시: 있으면 {Percent(total[5]):F1} %, 빼면 {Percent(total[6]):F1} %, 차 {Percent(total[5] - total[6]):F1} %p");
        }

        // 샷의 수, 다시 고른 같은 샷, 고양이 없이 고른 같은 샷, 다시 고른 같은 공, 고양이 없이 고른 같은 공, 후보까지 꼭 같은 것 둘
        private static int[] Play(MatchSetup setup, MatchSetup bare, Hand hand, ulong seed, int first)
        {
            var counts = new int[Counts];
            var match = new PoolMatch(setup);
            var bareMatch = new PoolMatch(bare);
            var bot = new PoolBot(setup, BotStyle.Planner(), hand);
            var again = new PlanMind(setup, new Sight(setup));
            var without = new PlanMind(bare, new Sight(bare));
            match.Open(seed, first);
            while (match.Phase != MatchPhase.Over)
            {
                if (match.Phase == MatchPhase.Seat)
                {
                    match.Sit(bot.ChooseSeat(match));
                    continue;
                }

                BotShot chosen = bot.ChooseShot(match);
                PoolRandom random = PoolRandom.Of(match.Fingerprint(), AgainStream);
                BotShot second = again.Think(match, bot.Style, hand, PlanDepth.Full, ref random);
                bareMatch.CopyFrom(match);
                bareMatch.Arrange(match.Shooter, PoolMatch.NoSeat, PoolMatch.NoSeat, match.ScoreOf(0), match.ScoreOf(1));
                random = PoolRandom.Of(match.Fingerprint(), NoCatStream);
                BotShot third = without.Think(bareMatch, bot.Style, hand, PlanDepth.Full, ref random);
                counts[0]++;
                if (IsSame(chosen, second)) counts[1]++;
                if (IsSame(chosen, third)) counts[2]++;
                if (chosen.Ball == second.Ball) counts[3]++;
                if (chosen.Ball == third.Ball) counts[4]++;
                if (IsExact(chosen, second)) counts[5]++;
                if (IsExact(chosen, third)) counts[6]++;
                match.Shoot(bot.Tremble(match, chosen));
            }

            return counts;
        }

        private static bool IsSame(in BotShot a, in BotShot b)
        {
            double cosine = a.Shot.DirectionX * b.Shot.DirectionX + a.Shot.DirectionY * b.Shot.DirectionY;
            double gap = Math.Abs(a.Shot.Speed - b.Shot.Speed);
            return cosine > Math.Cos(SameDegrees * Math.PI / 180.0) && gap < SameSpeedShare * Math.Max(a.Shot.Speed, b.Shot.Speed);
        }

        // 후보는 공과 구멍의 짝마다 같은 식으로 만들어서, 같은 후보면 방향과 빠르기도 꼭 같다
        private static bool IsExact(in BotShot a, in BotShot b)
        {
            return a.Ball == b.Ball && a.Pocket == b.Pocket && a.Shot.Speed == b.Shot.Speed && a.Shot.DirectionX == b.Shot.DirectionX;
        }
    }
}
