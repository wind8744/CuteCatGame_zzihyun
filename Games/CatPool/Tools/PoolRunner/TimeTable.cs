using System;
using System.Collections.Generic;
using System.Diagnostics;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>한 스레드에서 샷, 미리보기, 봇의 생각에 드는 때 (ms). 내다보는 봇끼리의 판에서 잰다.</summary>
    internal static class TimeTable
    {
        private const int Matches = 40;

        public static void Print(PoolData data)
        {
            var shots = new List<double>();
            var previews = new List<double>();
            var thoughts = new List<double>();
            var seats = new List<double>();
            Hand hand = data.Hand(PoolData.NormalHand);
            foreach (string table in data.NamesOf(PoolDataKind.Tables))
            {
                MatchSetup setup = data.Setup(table, "Face");
                var match = new PoolMatch(setup);
                var record = new ShotRecord(setup);
                var preview = new ShotPreview(setup);
                var bot = new PoolBot(setup, BotStyle.Planner(), hand);
                for (int i = 0; i < Matches; i++)
                {
                    match.Open((ulong)i, 0);
                    while (match.Phase != MatchPhase.Over)
                    {
                        if (match.Phase == MatchPhase.Seat)
                        {
                            int seat = 0;
                            seats.Add(Time(() => seat = bot.ChooseSeat(match)));
                            match.Sit(seat);
                            continue;
                        }

                        BotShot chosen = default;
                        thoughts.Add(Time(() => chosen = bot.ChooseShot(match)));
                        Shot shot = bot.Tremble(match, chosen);
                        previews.Add(Time(() => preview.Compute(match, shot.DirectionX, shot.DirectionY)));
                        shots.Add(Time(() => match.Shoot(shot, record)));
                    }
                }
            }

            Tell("샷", shots);
            Tell("미리보기", previews);
            Tell("내다보는 봇의 샷", thoughts);
            Tell("내다보는 봇의 자리", seats);
        }

        private static double Time(Action work)
        {
            long start = Stopwatch.GetTimestamp();
            work();
            return (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
        }

        private static void Tell(string name, List<double> times)
        {
            const double Most = 0.99;
            times.Sort();
            Console.WriteLine($"{name}: 가운데 {times[times.Count / 2]:F3} ms, 99 % {times[(int)(times.Count * Most)]:F3} ms, 가장 긴 {times[^1]:F3} ms ({times.Count}번)");
        }
    }
}
