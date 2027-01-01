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
        public void Play_ManyMatches_TellsExactlyWhatTheRulesDecided([Values] CaromGame game, [Values(0, 1, 2)] int against)
        {
            const int Matches = 12;
            const int Steps = 3;
            CaromHallAsset hall = Load<CaromHallAsset>(CaromPaths.Hall);
            var feel = Load<CaromFeelAsset>(CaromPaths.Feel);
            CaromRival rival = hall.Rivals[against].ToRival();
            CaromHand hand = hall.NormalHand.ToHand();
            int shots = 0;
            double watched = 0.0;
            int missed = 0;
            for (int match = 0; match < Matches; match++)
            {
                CaromSetup setup = rival.ToSetup(hall.Tuning.ToTuning(), hall.Table.ToTable(), game, match % Steps);
                CaromBot me = CaromBot.Of(hall.Rivals[1].ToRival(), setup, hand);
                using var mind = new CaromRivalMind(setup, rival, hand, false);
                var play = new CaromPlay(setup, mind, feel, Load<PoolFeelAsset>(PoolPaths.PoolFeel));
                var points = new int[CaromMatch.Sides];
                int winner = CaromMatch.NoSide;
                int cushions = 0;
                play.Happened += moment =>
                {
                    if (moment.Kind == CaromMomentKind.Scored) points[moment.Side]++;
                    if (moment.Kind == CaromMomentKind.Won) winner = moment.Side;
                    if (moment.Kind == CaromMomentKind.Struck) cushions = 0;
                    if (moment.Kind == CaromMomentKind.CushionCounted)
                    {
                        cushions += moment.Worth;
                        Assert.AreEqual(cushions, moment.Cushions, "센 쿠션이 건너뛰었다");
                    }

                    if (moment.Kind != CaromMomentKind.Hushed) return;
                    shots++;
                    if (game == CaromGame.Three) Assert.AreEqual(play.Match.LastShot.Cushions, play.CushionsNow, "멎었을 때 센 쿠션");
                    else Assert.AreEqual(0, cushions, "사구는 쿠션을 안 센다");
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
                        if (game == CaromGame.Three)
                        {
                            int seat = me.ChooseSeat(play.Match);
                            Assert.AreEqual(seat != play.Match.SeatOf(CaromPlay.Me), play.Sit(seat), "겨누며 옮겨 앉기");
                        }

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

            TestContext.WriteLine($"{game} {rival.Cat} {Matches}판: 샷 {shots}, 그 가운데 점수 없음 {missed}, 한 판에 보기만 한 시간 {watched / Matches:F1}초, 한 샷에 {watched / shots:F2}초");
            Assert.Greater(missed, 0);
        }

        /// <summary>삼구의 상대는 자리부터 고르고 그 자리에서 친다. 재는 실행기(CaromPlayer)와 같은 차례라야 잰 승률이 진짜 판의 것이다.</summary>
        [Test]
        public void Rival_InThree_ChoosesTheSeatAndThenTheShot([Values(0, 1, 2)] int against)
        {
            const int Matches = 8;
            CaromHallAsset hall = Load<CaromHallAsset>(CaromPaths.Hall);
            CaromRival rival = hall.Rivals[against].ToRival();
            CaromSetup setup = rival.ToSetup(hall.Tuning.ToTuning(), hall.Table.ToTable(), CaromGame.Three, 1);
            CaromHand hand = hall.NormalHand.ToHand();
            CaromBot bot = CaromBot.Of(rival, setup, hand);
            using var mind = new CaromRivalMind(setup, rival, hand, false);
            for (int seed = 1; seed <= Matches; seed++)
            {
                var match = new CaromMatch(setup);
                match.Open((ulong)seed, CaromPlay.Rival);
                mind.AskShot(match);
                CaromBotShot chosen;
                CaromShot shot;
                int seat;
                while (!mind.TryGetShot(out chosen, out shot, out seat)) System.Threading.Thread.Yield();
                int expected = bot.ChooseSeat(match);
                match.Sit(expected);
                CaromBotShot best = bot.ChooseShot(match);
                CaromShot trembled = bot.Tremble(match, best);

                Assert.AreEqual(expected, seat);
                Assert.AreEqual((best.Shot.DirectionX, best.Shot.DirectionY, best.Shot.Power), (chosen.Shot.DirectionX, chosen.Shot.DirectionY, chosen.Shot.Power));
                Assert.AreEqual((trembled.DirectionX, trembled.DirectionY, trembled.Power, trembled.TipX, trembled.TipY), (shot.DirectionX, shot.DirectionY, shot.Power, shot.TipX, shot.TipY));
            }
        }

        /// <summary>"조금 약했다" 는 말은 정말로 굴려 본 결과다: 판마다 치기 바로 앞의 판을 베껴 따로 세어 본 것과 같다.</summary>
        [Test]
        public void WasSoft_IsTrueOnlyWhenALittleMorePowerScores([Values] CaromGame game)
        {
            const int Matches = 12;
            CaromHallAsset hall = Load<CaromHallAsset>(CaromPaths.Hall);
            var feel = Load<CaromFeelAsset>(CaromPaths.Feel);
            CaromRival rival = hall.Rivals[0].ToRival();
            CaromSetup setup = rival.ToSetup(hall.Tuning.ToTuning(), hall.Table.ToTable(), game, 1);
            CaromHand hand = hall.NormalHand.ToHand();
            CaromBot me = CaromBot.Of(hall.Rivals[1].ToRival(), setup, hand);
            var struckOn = new CaromMatch(setup);
            var trial = new CaromTrial(setup);
            int softs = 0;
            int misses = 0;
            for (int match = 0; match < Matches; match++)
            {
                using var mind = new CaromRivalMind(setup, rival, hand, false);
                var play = new CaromPlay(setup, mind, feel, Load<PoolFeelAsset>(PoolPaths.PoolFeel));
                CaromShot shot = default;
                play.Happened += moment =>
                {
                    if (moment.Kind != CaromMomentKind.Hushed) return;
                    CaromOutcome outcome = play.Match.LastShot;
                    if (outcome.Shooter != CaromPlay.Me || outcome.IsPoint || outcome.Miss == CaromMiss.RivalBall || outcome.Miss == CaromMiss.HeldBall)
                    {
                        Assert.IsFalse(play.WasSoft, outcome.Shooter + " " + outcome.Miss + ": 세기의 탓이 아니다");
                        return;
                    }

                    misses++;
                    bool isSoft = false;
                    for (int i = 1; i <= 3; i++) isSoft |= trial.Scores(struckOn, CaromShot.Toward(shot.DirectionX, shot.DirectionY, shot.Power * (1.0 + feel.SoftMore * i / 3.0), shot.TipX, shot.TipY));
                    Assert.AreEqual(isSoft, play.WasSoft, $"{outcome.Miss} 세기 {shot.Power:F3}");
                    if (isSoft) softs++;
                };
                play.Open((ulong)match + 1, CaromPlay.Me);
                while (play.Stage != CaromStage.Over)
                {
                    if (play.Stage == CaromStage.Aim)
                    {
                        // 모자란 세기로 친다: 약했던 것이 충분히 나온다
                        const double Weaker = 0.9;
                        CaromShot chosen = me.ChooseShot(play.Match).Shot;
                        shot = CaromShot.Toward(chosen.DirectionX, chosen.DirectionY, chosen.Power * Weaker, chosen.TipX, chosen.TipY);
                        struckOn.CopyFrom(play.Match);
                        play.Aim(shot.DirectionX, shot.DirectionY);
                        play.SetTip(shot.TipX, shot.TipY);
                        play.Shoot(shot.Power);
                    }
                    else if (play.Stage == CaromStage.Seat)
                    {
                        play.Sit(play.Match.SeatOf(CaromPlay.Me));
                    }

                    play.Tick(Frame);
                }
            }

            TestContext.WriteLine($"{game}: 놓친 샷 {misses}, 그 가운데 조금 약했던 것 {softs}");
            Assert.Greater(softs, 0, "전제: 약했던 것이 있다");
            Assert.Less(softs, misses, "전제: 아닌 것도 있다");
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
