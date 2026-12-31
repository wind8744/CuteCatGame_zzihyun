using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>
    /// 상대가 예고한 공을 정말 겨누나 (M1 §7.9): 고른 샷의 곧은 길이 처음 맞는 것이 예고한 공인가, 손이 떨린 뒤에는 어떤가. 상대마다 보통 솜씨와 겨룬다.
    /// </summary>
    internal static class ForetoldTable
    {
        private const ulong Series = 92;

        public static void Print(PoolData data, int games)
        {
            Hand hand = data.Hand(PoolData.NormalHand);
            foreach (string name in data.NamesOf(PoolDataKind.Rivals))
            {
                Rival rival = data.Rival(name);
                var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
                Parallel.For(0, rival.Style.IsPlanner ? games / 8 : games, i => Play(data, rival, hand, Series + (ulong)i, i % PoolMatch.Sides, counts));
                string row = name + ":";
                foreach (KeyValuePair<string, int> pair in counts) row += $" {pair.Key} {pair.Value}";
                Console.WriteLine(row);
            }
        }

        private static void Play(PoolData data, Rival rival, Hand hand, ulong seed, int first, IDictionary<string, int> counts)
        {
            MatchSetup setup = data.Setup(rival);
            var match = new PoolMatch(setup);
            var preview = new ShotPreview(setup);
            var rolled = new PoolMatch(setup);
            var bots = new[] { new PoolBot(setup, BotStyle.Sight(), hand), new PoolBot(setup, rival.Style, hand.Times(rival.HandScale)) };
            match.Open(seed, first);
            while (match.Phase != MatchPhase.Over)
            {
                PoolBot bot = bots[match.Shooter];
                if (match.Phase == MatchPhase.Seat)
                {
                    match.Sit(bot.ChooseSeat(match));
                    continue;
                }

                BotShot chosen = bot.ChooseShot(match);
                Shot shot = bot.Tremble(match, chosen);
                if (match.Shooter == 1)
                {
                    rolled.CopyFrom(match);
                    rolled.Shoot(chosen.Shot);
                    bool isAimed = rolled.LastShot.FirstHit == chosen.Ball;
                    preview.Compute(match, shot.DirectionX, shot.DirectionY);
                    bool isHit = preview.Hit == ShotEventKind.Ball && preview.HitIndex == chosen.Ball;
                    lock (counts)
                    {
                        Add(counts, "샷");
                        if (chosen.Ball == BallSet.None) Add(counts, "맞는공없음");
                        if (!isAimed) Add(counts, "겨눔부터다름." + chosen.Kind);
                        if (!isHit) Add(counts, "떨린뒤다름");
                    }
                }

                match.Shoot(shot);
            }
        }

        private static void Add(IDictionary<string, int> counts, string key)
        {
            counts.TryGetValue(key, out int count);
            counts[key] = count + 1;
        }
    }
}
