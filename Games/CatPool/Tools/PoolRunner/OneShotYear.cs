using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>
    /// 오늘의 한 수 364 를 후보에서 고른다 (허브 §9). 요일의 묶음마다 눈으로 따라가기 좋고 손으로 잘 되는 것부터 쉰둘을 뽑되 같은 답이 몰리지 않게 하고, "흰 공도 공이다" 는 흰 공이 내 배에 맞고 사는 것만 쓴다. 요일마다 절반은 되는 자리가 하나다.
    /// 씨앗으로 섞은 뒤 2주 안에 비슷한 짝이 없을 때까지 같은 요일끼리 바꾼다. 마지막 두 주와 처음 두 주도 이어서 본다.
    /// </summary>
    internal static class OneShotYear
    {
        private const int Weeks = OneShotDays.Count / OneShotDays.DaysPerWeek;

        // 안 보이는 꺾임이 많은 답은 눈으로 이을 수 없다
        private const int MostCueCushions = 1;
        private const int MostCushions = 2;
        private const double LeastHand = 50.0;

        // 이만큼 잘 되면 더 잘 되는 것이 더 좋지는 않다
        private const double EnoughHand = 85.0;
        private const double BallCushionCost = 4.0;
        private const double CueCushionCost = 25.0;

        // 가장 센 샷만 쳐서 되는 것은 조금 뒤로
        private const double FullPower = 0.99;
        private const double FullPowerCost = 8.0;

        // 바로 넣기는 봇이 늘 넣는 것이 너무 많다. 그런 것은 뒤로 미룬다.
        private const double TooPlain = 60.0;
        private const double PlainCost = 25.0;

        // 같은 자리, 같은 쪽의 답이 한 해에 이만큼까지
        private const int MostAlike = 3;
        private const ulong OrderStream = 52;
        private const int Swaps = 100000;

        public static void Pick(PoolData data, string folder, ulong seed, string path)
        {
            var bed = new OneShotBed(data);
            var chosen = new List<Entry>[OneShotDays.DaysPerWeek];
            for (int day = 0; day < chosen.Length; day++)
            {
                OneShotKind kind = OneShotDays.KindOf(day);
                List<OneShotCandidate> candidates = OneShotCandidate.Read(Path.Combine(folder, "days_" + kind + ".txt"));
                chosen[day] = Best(bed, kind, candidates, out int fit);
                Console.WriteLine($"{kind}: 후보 {candidates.Count}, 눈으로 따라갈 만한 것 {fit}, 고른 것 {chosen[day].Count}");
            }

            Entry[] year = Arrange(chosen, seed);
            var lines = new List<string>
            {
                "# 오늘의 한 수 364 (허브 §9). 손으로 고치지 않는다: Tools/PoolRunner/run.sh bake 로 후보를, run.sh year 로 이 파일을 만든다.",
                "# 월요일부터 넣기, 받기, 흰 공, 자는 고양이, 찜 뺏기, 둘을 한 번에, 쥐구멍 대에서 둘. 줄의 모양은 OneShotText 에 있다.",
            };
            lines.AddRange(year.Select(entry => OneShotWriter.ToLine(entry.Problem)));
            File.WriteAllText(path, string.Join("\n", lines) + "\n");
        }

        private static List<Entry> Best(OneShotBed bed, OneShotKind kind, List<OneShotCandidate> candidates, out int fit)
        {
            Entry[] ranked = candidates
                .Where(one => one.Measure.CueCushions <= MostCueCushions && one.Measure.CueCushions + one.Measure.BallCushions <= MostCushions && one.Measure.Hand >= LeastHand)
                .Where(one => kind != OneShotKind.CueBall || new OneShotSurvey(bed, OneShotKind.CueBall, one.Problem).IsCueSavedByMe())
                .OrderByDescending(Worth).ThenBy(one => one.Index)
                .Select(one => new Entry(one.Problem, FirstHitOf(bed, one.Problem), one.Measure.Seats)).ToArray();
            fit = ranked.Length;
            var best = new List<Entry>();
            Take(ranked.Where(entry => entry.Seats == 1), Weeks / 2, best);
            if (best.Count < Weeks / 2) throw new InvalidOperationException(kind + ": 자리가 하나인 것이 절반이 안 된다: " + best.Count);
            Take(ranked, Weeks, best);
            return best.Count == Weeks ? best : throw new InvalidOperationException("쉰둘이 안 된다: " + best.Count);
        }

        private static void Take(IEnumerable<Entry> ranked, int upTo, List<Entry> best)
        {
            foreach (Entry entry in ranked)
            {
                if (best.Count >= upTo) return;
                if (!best.Contains(entry) && best.Count(other => entry.IsLike(other)) < MostAlike) best.Add(entry);
            }
        }

        private static double Worth(OneShotCandidate one)
        {
            OneShotMeasure m = one.Measure;
            double worth = Math.Min(EnoughHand, m.Hand) - BallCushionCost * m.BallCushions - CueCushionCost * m.CueCushions;
            if (one.Problem.AnswerPower > FullPower) worth -= FullPowerCost;
            return m.Naive > TooPlain ? worth - PlainCost : worth;
        }

        // 섞어 놓은 뒤, 가까이에 비슷한 짝이 있는 날을 하나씩 집어 다른 주의 같은 요일과 바꾼다. 짝이 늘지 않을 때만 바꾸고, 하나도 없으면 끝난다.
        private static Entry[] Arrange(List<Entry>[] chosen, ulong seed)
        {
            PoolRandom random = PoolRandom.Of(seed, OrderStream);
            var year = new Entry[OneShotDays.Count];
            for (int day = 0; day < year.Length; day++)
            {
                List<Entry> free = chosen[day % OneShotDays.DaysPerWeek];
                int pick = random.Next(free.Count);
                year[day] = free[pick];
                free.RemoveAt(pick);
            }

            for (int step = 0; step < Swaps; step++)
            {
                int[] crowded = Enumerable.Range(0, year.Length).Where(day => CountNear(year, day) > 0).ToArray();
                if (crowded.Length == 0)
                {
                    Console.WriteLine($"{step}번 바꿔 비슷한 짝이 없어졌다");
                    return year;
                }

                int one = crowded[random.Next(crowded.Length)];
                int other = (one + OneShotDays.DaysPerWeek * (1 + random.Next(Weeks - 1))) % year.Length;
                int before = CountNear(year, one) + CountNear(year, other);
                (year[one], year[other]) = (year[other], year[one]);
                if (CountNear(year, one) + CountNear(year, other) > before) (year[one], year[other]) = (year[other], year[one]);
            }

            throw new InvalidOperationException("비슷한 짝 없이 늘어놓지 못했다");
        }

        /// <summary>그날의 앞뒤 2주에 있는 비슷한 짝의 수. 해의 끝과 처음은 이어진다.</summary>
        private static int CountNear(Entry[] year, int day)
        {
            int near = 0;
            for (int apart = 1; apart <= OneShotLimits.AlikeDays; apart++)
            {
                if (year[(day + apart) % year.Length].IsLike(year[day])) near++;
                if (year[(day - apart + year.Length) % year.Length].IsLike(year[day])) near++;
            }

            return near;
        }

        private static int FirstHitOf(OneShotBed bed, OneShot problem)
        {
            return new OneShotCheck(problem, bed.Tuning, bed.Table(problem.Table)).PlayAnswer().FirstHit;
        }

        private sealed class Entry
        {
            private readonly int _firstHit;

            public Entry(OneShot problem, int firstHit, int seats)
            {
                Seats = seats;
                Problem = problem;
                _firstHit = firstHit;
            }

            public OneShot Problem { get; }

            /// <summary>되는 자리의 수.</summary>
            public int Seats { get; }

            public bool IsLike(Entry other) => OneShotLimits.AreAlike(Problem, _firstHit, other.Problem, other._firstHit);
        }
    }
}
