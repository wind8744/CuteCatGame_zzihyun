using System;
using NUnit.Framework;
using UnityEditor;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Data;
using CatGames.CatPool.Editor;
using CatGames.CatPool.Play;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Editor
{
    /// <summary>옆 당구대의 한 판을 화면 없이 끝까지 튼다: 멈추지 않고, 알린 일이 규칙의 결과와 같고, 공이 순간 이동하지 않는다.</summary>
    public sealed class CaromPlayTests
    {
        private const double Frame = 1.0 / 60.0;

        [Test]
        public void Play_ManyMatches_TellsExactlyWhatTheRulesDecided()
        {
            const int Matches = 12;
            CaromHallAsset hall = Load<CaromHallAsset>(CaromPaths.Hall);
            var feel = Load<CaromFeelAsset>(CaromPaths.Feel);
            CaromRival rival = hall.Rivals[0].ToRival();
            CaromSetup setup = rival.ToSetup(hall.Tuning.ToTuning(), hall.Table.ToTable(), CaromGame.Four, 1);
            CaromHand hand = hall.NormalHand.ToHand();
            CaromBot me = CaromBot.Of(hall.Rivals[1].ToRival(), setup, hand);
            int shots = 0;
            double watched = 0.0;
            int missed = 0;
            for (int match = 0; match < Matches; match++)
            {
                using var mind = new CaromRivalMind(setup, rival, hand, false);
                var play = new CaromPlay(setup, mind, feel, Load<PoolFeelAsset>(PoolPaths.PoolFeel));
                var points = new int[CaromMatch.Sides];
                int winner = CaromMatch.NoSide;
                play.Happened += moment =>
                {
                    if (moment.Kind == CaromMomentKind.Scored) points[moment.Side]++;
                    if (moment.Kind == CaromMomentKind.Won) winner = moment.Side;
                    if (moment.Kind != CaromMomentKind.Hushed) return;
                    shots++;
                    for (int side = 0; side < CaromMatch.Sides; side++) Assert.AreEqual(play.Match.ScoreOf(side), points[side], "멎었을 때 알린 점수");
                    if (!play.Match.LastShot.IsPoint) missed++;
                };
                play.Open((ulong)match + 1, match % CaromMatch.Sides);
                var before = new (double X, double Y)[setup.BallCount];
                for (int ball = 0; ball < before.Length; ball++) play.BallAt(ball, out before[ball].X, out before[ball].Y);
                for (int frame = 0; play.Stage != CaromStage.Over; frame++)
                {
                    Assert.Less(frame, 200000, "판이 끝나지 않는다");
                    if (play.Stage == CaromStage.Aim)
                    {
                        CaromShot shot = me.Tremble(play.Match, me.ChooseShot(play.Match));
                        play.Aim(shot.DirectionX, shot.DirectionY);
                        play.SetTip(shot.TipX, shot.TipY);
                        play.Shoot(shot.Power);
                    }
                    else if (play.Stage == CaromStage.Seat)
                    {
                        play.Sit(me.ChooseSeat(play.Match));
                    }

                    play.Tick(Frame);
                    for (int ball = 0; ball < before.Length; ball++)
                    {
                        play.BallAt(ball, out double x, out double y);
                        double apart = Math.Sqrt((x - before[ball].X) * (x - before[ball].X) + (y - before[ball].Y) * (y - before[ball].Y));
                        Assert.Less(apart, setup.Tuning.TopSpeed * Frame * 2.0 * 1.05, play.Stage + ": 공이 튀었다");
                        before[ball] = (x, y);
                    }
                }

                Assert.AreEqual(play.Match.Winner, winner);
                watched += play.WatchTime;
            }

            TestContext.WriteLine($"{Matches}판: 샷 {shots}, 그 가운데 점수 없음 {missed}, 한 판에 보기만 한 시간 {watched / Matches:F1}초, 한 샷에 {watched / shots:F2}초");
            Assert.Greater(missed, 0);
        }

        private static T Load<T>(string path)
            where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }
    }
}
