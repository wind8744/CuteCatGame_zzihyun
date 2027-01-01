using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>
    /// 진짜 연출의 때로 한 판을 화면 없이 틀어, 상대의 차례와 보기만 하는 시간을 잰다 (M1 관문 C). 판을 끝낸 상대의 차례도 센다.
    /// 내가 생각하는 때(샷 9 s, 자리 2.5 s)는 추정이다: S1 의 표와 같은 값을 쓴다. 많은 판은 CATPOOL_WAIT_MATCHES 로 준다.
    /// </summary>
    public sealed class WaitingTests
    {
        private const string MatchesVariable = "CATPOOL_WAIT_MATCHES";
        private const double Frame = 1.0 / 60.0;
        private const double MyShotSeconds = 9.0;
        private const double MySeatSeconds = 2.5;
        private static readonly string[] s_rivals = { "01_Nine", "02_Ten", "03_Eleven", "04_Twelve", "10_Six", "06_Two" };
        private static readonly string[] s_hands = { "Novice", "Normal", "Expert" };

        [Test]
        [Timeout(3600000)]
        public void RivalTurns_WithTheRealTimes_AreShortEnough()
        {
            string wanted = Environment.GetEnvironmentVariable(MatchesVariable);
            int matches = string.IsNullOrEmpty(wanted) ? 6 : int.Parse(wanted);
            var feel = AssetDatabase.LoadAssetAtPath<PoolFeelAsset>(PoolPaths.PoolFeel);
            var data = new PoolData(PoolPaths.DataSources);
            var report = new StringBuilder();
            var everyTurn = new List<double>();
            foreach (string name in s_rivals)
            {
                foreach (string hand in s_hands)
                {
                    var results = new Result[matches];
                    Rival rival = data.Rival(name);
                    Parallel.For(0, matches, i => results[i] = Play(data, rival, data.Hand(hand), feel, i));
                    double[] turns = results.SelectMany(result => result.Turns).OrderBy(turn => turn).ToArray();
                    everyTurn.AddRange(turns);
                    double watched = results.Sum(result => result.Watched);
                    double all = watched + results.Sum(result => result.Mine);
                    report.AppendLine($"{name} {hand}: 판 {matches}, 상대 차례 {turns.Length}개, 평균 {turns.Average():F2} s, 90 % {At(turns, 0.9):F2} s, 10 s 아래 {100.0 * turns.Count(t => t < 10.0) / turns.Length:F1} %, 판마다 가장 긴 차례의 평균 {results.Average(r => r.Turns.DefaultIfEmpty().Max()):F2} s, 보기만 {100.0 * watched / all:F1} %, 한 판 {all / matches:F0} s");
                    Assert.Greater(turns.Length, 0);
                    if (matches >= 100) Assert.Less(watched / all, 0.45, name + " " + hand);
                }
            }

            double[] sorted = everyTurn.OrderBy(turn => turn).ToArray();
            report.AppendLine($"모두: {sorted.Length}개, 90 % {At(sorted, 0.9):F2} s");
            TestContext.WriteLine(report.ToString());
            Assert.Less(At(sorted, 0.9), 10.0, "상대 차례의 90 % 가 10 s 아래여야 한다 (M1 관문 C)");
        }

        private static double At(double[] sorted, double share) => sorted[Math.Min(sorted.Length - 1, (int)(sorted.Length * share))];

        private static Result Play(PoolData data, Rival rival, Hand hand, PoolFeelAsset feel, int index)
        {
            const int MostFrames = 60 * 3600;
            MatchSetup setup = data.Setup(rival);
            var play = new MatchPlay(setup, new RivalMind(setup, rival, data.Hand(PoolData.NormalHand), false), feel);
            var me = new PoolBot(setup, BotStyle.Sight(), hand);
            var result = new Result();
            play.Open((ulong)(index / PoolMatch.Sides) + 1000UL, index % PoolMatch.Sides);
            double turn = -1.0;
            for (int i = 0; i < MostFrames && play.Stage != PlayStage.Over; i++)
            {
                if (play.Stage == PlayStage.Aim)
                {
                    Shot shot = me.Tremble(play.Match, me.ChooseShot(play.Match));
                    play.Aim(shot.DirectionX, shot.DirectionY);
                    play.Shoot(shot.Speed / setup.Tuning.MaxSpeed);
                    result.Mine += MyShotSeconds;
                }
                else if (play.Stage == PlayStage.Seat)
                {
                    play.Sit(me.ChooseSeat(play.Match));
                    result.Mine += MySeatSeconds;
                }

                if (play.Stage == PlayStage.RivalThink && turn < 0.0) turn = play.WatchTime;
                play.Tick(Frame);
                bool isOver = play.Stage == PlayStage.Aim || play.Stage == PlayStage.Over;
                if (!isOver || turn < 0.0) continue;
                result.Turns.Add(play.WatchTime - turn);
                turn = -1.0;
            }

            Assert.AreEqual(PlayStage.Over, play.Stage, "판이 끝나지 않는다");
            result.Watched = play.WatchTime;
            return result;
        }

        private sealed class Result
        {
            public List<double> Turns { get; } = new List<double>();
            public double Mine { get; set; }
            public double Watched { get; set; }
        }
    }
}
