using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>놓아 둔 한 수를 허브 §9 의 기준마다 다시 재어 찍는다.</summary>
    internal static class OneShotTable
    {
        /// <summary>모두 다시 재어 기준을 벗어난 것을 찍는다. stampPath 를 주면 도장도 쓴다. 다 맞으면 true 다.</summary>
        public static bool Print(PoolData data, string stampPath)
        {
            List<OneShot> problems = data.AllOneShots();
            int faulty = 0;
            OneShotMeasure[] measured = Measure(data, problems);
            for (int i = 0; i < problems.Count; i++)
            {
                OneShot problem = problems[i];
                OneShotMeasure m = measured[i];
                List<string> faults = OneShotLimits.FindFaults(problem.Kind, problem.IsLesson, m);
                Console.WriteLine($"{problem.Number} {problem.Kind}: 자리 {m.Seats}, 알고 {m.Hand:F0}, 아무렇게나 {m.Blind:F2}, 첫 생각 {m.Naive:F0}, 고양이 없이 {m.WithoutCat}, 묶음 {m.UsesKind}, 부딪힘 {m.Knocks}, 꺾임 {m.CueCushions}+{m.BallCushions}, {m.Seconds:F1} s {string.Join(", ", faults)}");
                if (faults.Count > 0) faulty++;
            }

            Console.WriteLine($"{problems.Count} 문제, 기준을 벗어난 것 {faulty}");
            if (stampPath != null) OneShotStamp.Write(stampPath, OneShotStamp.PrintOf(data, problems), problems, measured);
            return faulty == 0;
        }

        /// <summary>답의 지도부터 새로 만들어 모두 잰다.</summary>
        public static OneShotMeasure[] Measure(PoolData data, List<OneShot> problems)
        {
            var bed = new OneShotBed(data);
            var measured = new OneShotMeasure[problems.Count];
            Parallel.For(0, problems.Count, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, i =>
            {
                var survey = new OneShotSurvey(bed, problems[i].Kind, problems[i]);
                survey.MapAll(false);
                measured[i] = survey.Measure();
            });
            return measured;
        }
    }
}
