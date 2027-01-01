using System;
using System.Collections.Generic;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>그림마다 첫 샷에 보이는 곧은 길을 모두 적고, 초보/보통/전문의 손으로 쳤을 때 되는 비율을 잰다 (허브 §7).</summary>
    internal static class FirstLineTable
    {
        public static void Print(PoolData data)
        {
            foreach (KeyValuePair<string, string> pair in PoolSurvey.Openings) Print(data, pair.Key, pair.Value);
            Print(data, "Jelly", PoolData.PlainTable);
        }

        private static void Print(PoolData data, string rack, string table)
        {
            MatchSetup setup = data.Setup(table, rack);
            Console.WriteLine($"{rack} ({table})");
            foreach (OpeningLine line in OpeningLines.All(setup, data.Hand("Expert")))
            {
                string row = $"  공 {line.Ball} → 구멍 {line.Pocket} {(line.IsCatch ? "받기" : "바로")}, 맞는 두께 {line.Aim.Cut:F2}, 흰 공까지 {line.Aim.CueDistance:F2}, 구멍까지 {line.Aim.BallDistance:F2}:";
                foreach (string person in new[] { "Novice", PoolData.NormalHand, "Expert" }) row += $" {OpeningLines.Rate(setup, line, data.Hand(person)):F0}";
                Console.WriteLine(row);
            }
        }
    }
}
