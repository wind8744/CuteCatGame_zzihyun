using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>
    /// 보기만 하는 몫과 상대 차례의 길이를 진짜 판의 시각으로 잰다 (M2 §3.6). 실행기(CaromPlayer)는 때를 어림으로 더하고, 여기서는 CaromPlay 를 60 프레임으로 튼다.
    /// 가장 늘어지는 짝은 초보의 까미다. 내 겨눔 9초와 자리 2.5초는 실행기와 같은 어림이다.
    /// </summary>
    public sealed class CaromClockTests
    {
        private const double Frame = 1.0 / 60.0;
        private const double AimSeconds = 9.0;
        private const double SeatSeconds = 2.5;
        private const double MostWatchShare = 0.47;
        private const double LongestTurn = 10.0;
        private const double Ninetieth = 0.9;

        [Test]
        public void Novice_AgainstTheStrongest_IsNotLeftWatching([Values] CaromGame game)
        {
            const int Matches = 200;
            var hall = AssetDatabase.LoadAssetAtPath<CaromHallAsset>(CaromPaths.Hall);
            var feel = AssetDatabase.LoadAssetAtPath<CaromFeelAsset>(CaromPaths.Feel);
            var hurry = AssetDatabase.LoadAssetAtPath<PoolFeelAsset>(PoolPaths.PoolFeel);
            var data = new CaromData(new PoolData(PoolPaths.DataSources), PoolPaths.DataSources);
            CaromPerson novice = CaromPerson.Novice(data);
            CaromRival rival = hall.Rivals[hall.Rivals.Count - 1].ToRival();
            CaromSetup setup = rival.ToSetup(hall.Tuning.ToTuning(), hall.Table.ToTable(), game, 1);
            CaromHand hand = hall.NormalHand.ToHand();
            double watched = 0.0;
            double decided = 0.0;
            var turns = new List<double>();
            Parallel.For(0, Matches, match =>
            {
                using var mind = new CaromRivalMind(setup, rival, hand, false);
                var play = new CaromPlay(setup, mind, feel, hurry);
                var me = new CaromBot(setup, novice.StyleIn(game), novice.Hand, hand);
                play.Open((ulong)(match / CaromMatch.Sides) + 1, match % CaromMatch.Sides);
                double mine = 0.0;
                double turn = 0.0;
                var ended = new List<double>();
                while (play.Stage != CaromStage.Over)
                {
                    if (play.Stage == CaromStage.Aim)
                    {
                        CaromShot shot = me.Tremble(play.Match, me.ChooseShot(play.Match));
                        play.Aim(shot.DirectionX, shot.DirectionY);
                        play.SetTip(shot.TipX, shot.TipY);
                        mine += AimSeconds;
                        play.Shoot(shot.Power);
                    }
                    else if (play.Stage == CaromStage.Seat)
                    {
                        mine += SeatSeconds;
                        play.Sit(me.ChooseSeat(play.Match));
                    }

                    // 상대는 공이 구르는 몇 초 사이에 생각을 마친다. 여기서는 그 몇 초가 순식간이라 기다려 준다.
                    while (play.Stage == CaromStage.RivalThink)
                    {
                        play.Tick(0.0);
                        Thread.Yield();
                    }

                    while (play.Stage == CaromStage.RivalSeat && play.Match.Shooter == CaromPlay.Rival && play.Match.Phase == CaromPhase.Seat && !mind.TryGetSeat(out _)) Thread.Yield();
                    bool isRival = play.Turn == CaromPlay.Rival && play.Stage != CaromStage.Opening;
                    double before = play.WatchTime;
                    play.Tick(Frame);
                    if (isRival) turn += play.WatchTime - before;
                    if (turn == 0.0 || (play.Turn == CaromPlay.Rival && play.Stage != CaromStage.Over)) continue;
                    ended.Add(turn);
                    turn = 0.0;
                }

                lock (turns)
                {
                    watched += play.WatchTime;
                    decided += mine;
                    turns.AddRange(ended);
                }
            });

            turns.Sort();
            double longest = turns[(int)(turns.Count * Ninetieth)];
            double share = watched / (watched + decided);
            TestContext.WriteLine($"초보 대 까미 {game}, {Matches}판: 보기만 하는 몫 {100.0 * share:F1} %, 한 판 {(watched + decided) / Matches / 60.0:F1}분, 상대 차례 {turns.Count}번의 평균 {turns.Average():F1}초, 90 % {longest:F1}초");
            Assert.LessOrEqual(share, MostWatchShare);
            Assert.LessOrEqual(longest, LongestTurn);
        }
    }
}
