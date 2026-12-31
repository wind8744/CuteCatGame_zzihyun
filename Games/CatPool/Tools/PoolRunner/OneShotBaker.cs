using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>한 묶음을 원하는 수가 모일 때까지 굽는다. 덩어리째 나란히 돌리고 번호 순서로 모아, 코어의 수가 달라도 결과가 같다.</summary>
    internal static class OneShotBaker
    {
        private const int Batch = 512;

        // 같은 씨앗에서도 쓰임새마다 다른 배치가 나온다
        private const ulong StreamStep = 250;
        private static readonly string[] s_scopes = { "book", "first", "days" };

        /// <param name="scope">book 이면 서른여섯의 후보 (묶음의 상대만), first 면 그 첫 문제의 후보, days 면 오늘의 한 수의 후보다.</param>
        public static void Bake(PoolData data, OneShotKind kind, string scope, int wanted, ulong seed, string path)
        {
            var bed = new OneShotBed(data);
            int stream = Array.IndexOf(s_scopes, scope);
            if (stream < 0) throw new ArgumentException("book, first, days 가운데 하나다: " + scope);
            var maker = new OneShotMaker(bed, kind, scope == "days" ? OneShotHost.OfDays(data, kind) : OneShotHost.OfBook(data, kind), seed + StreamStep * (ulong)stream, scope == "first");
            var found = new List<OneShotCandidate>();
            var faults = new SortedDictionary<string, int>(StringComparer.Ordinal);
            var options = new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount };
            Stopwatch watch = Stopwatch.StartNew();
            int laid = 0;
            while (found.Count < wanted)
            {
                var made = new OneShotCandidate[Batch];
                var why = new string[Batch];
                int from = laid;
                Parallel.For(0, Batch, options, i => made[i] = maker.Make(from + i, out why[i]));
                laid += Batch;
                foreach (OneShotCandidate candidate in made) if (candidate != null) found.Add(candidate);
                foreach (string fault in why) if (fault != null) faults[fault] = faults.TryGetValue(fault, out int count) ? count + 1 : 1;
            }

            string title = $"{kind} {scope} 씨앗 {seed}: 놓은 것 {laid}, 합격 {found.Count} ({100.0 * found.Count / laid:F2} %)";
            OneShotCandidate.Write(path, title, found);
            Console.WriteLine($"{title}, {watch.Elapsed.TotalSeconds:F0} s");
            foreach (KeyValuePair<string, int> fault in faults) Console.WriteLine($"  {fault.Key}: {fault.Value} ({100.0 * fault.Value / laid:F1} %)");
        }
    }
}
