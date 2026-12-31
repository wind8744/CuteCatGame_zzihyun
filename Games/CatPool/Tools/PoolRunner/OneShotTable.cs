using System;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.PoolRunner
{
    /// <summary>놓아 둔 한 수가 정말 풀리는지, 답을 치면 무슨 일이 일어나는지 찍는다 (허브 §9).</summary>
    internal static class OneShotTable
    {
        public static void Print(PoolData data)
        {
            foreach (string name in data.NamesOf(PoolDataKind.OneShots))
            {
                OneShot problem = data.OneShot(name);
                PoolTable table = data.Table(problem.Table);
                var check = new OneShotCheck(problem, data.Tuning, table);
                var record = new ShotRecord(problem.ToSetup(data.Tuning, table));
                ShotOutcome outcome = check.PlayAnswer(record);
                Console.WriteLine($"{name}: 이웃까지 답 {check.IsAnswerRobust()}, 알고 치면 {check.HandRate():F0} %, 아무렇게나 {check.BlindRate():F2} %, 바로 {outcome.Direct}, 앞발 {outcome.OwnPawBall}, 흰 공 {outcome.CueLoss}, {record.Duration:F1} s");
                for (int i = 0; i < record.EventCount; i++)
                {
                    ref readonly ShotEvent happened = ref record.EventAt(i);
                    Console.WriteLine($"  {happened.Time:F2} {happened.Kind} 공 {happened.Ball} ({happened.X:F2}, {happened.Y:F2}) → {happened.Other}");
                }
            }
        }
    }
}
