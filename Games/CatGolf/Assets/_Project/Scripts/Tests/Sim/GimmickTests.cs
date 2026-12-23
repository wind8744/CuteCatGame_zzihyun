using NUnit.Framework;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Sim
{
    /// <summary>장치마다의 규칙 (허브 §7). 책 더미는 BallTests, 은박지·볕·캣닢이 고양이에게 하는 일은 CatTests 에 있다.</summary>
    public sealed class GimmickTests
    {
        [Test]
        public void Water_SwallowsRollingBall_ButAirborneBallFliesOver()
        {
            Field field = GolfBed.Room("water rect -5 5 5 6");

            Roll(field, field.Tap(0, 4, GolfBed.Shot(90, 6)), out BallEnd rolled);
            BallState flown = Roll(field, field.Bat(BallState.At(0, 4.5, 0, 6), 0, 1), out BallEnd batted);

            Assert.AreEqual(BallEnd.Water, rolled);
            Assert.AreEqual(BallEnd.Stopped, batted);
            Assert.Greater(flown.Y, 6);
        }

        [Test]
        public void Water_WhenAirEndsAboveIt_SwallowsBall()
        {
            Field field = GolfBed.Room("water rect -5 5 5 12");

            Roll(field, field.Bat(BallState.At(0, 4.5, 0, 6), 0, 1), out BallEnd end);

            Assert.AreEqual(BallEnd.Water, end);
        }

        [Test]
        public void Sand_StopsBallMuchSooner()
        {
            Field field = GolfBed.Room("sand rect -5 0 5 20");

            BallState last = Roll(field, field.Tap(0, 2, GolfBed.Shot(90, 9)), out _);

            Assert.AreEqual(2 + 9 * 2.5 / 9.0, last.Y, 0.1);
        }

        [Test]
        public void Foil_DoesNothingToBall()
        {
            Field bare = GolfBed.Room();
            Field foil = GolfBed.Room("foil rect -5 0 5 20");

            BallState expected = Roll(bare, bare.Tap(0, 2, GolfBed.Shot(80, 6)), out _);
            BallState last = Roll(foil, foil.Tap(0, 2, GolfBed.Shot(80, 6)), out _);

            Assert.AreEqual(expected.X, last.X);
            Assert.AreEqual(expected.Y, last.Y);
        }

        [Test]
        public void Slope_PullsRollingBallSideways()
        {
            Field field = GolfBed.Room("slope rect -9 0 9 20 2 0");

            Assert.Greater(Roll(field, field.Tap(0, 2, GolfBed.Shot(90, 6)), out _).X, 1);
        }

        [Test]
        public void Slope_SteeperThanRolling_CarriesRestingBallAway()
        {
            Field gentle = GolfBed.Room("slope rect -9 0 9 20 0 -2");
            Field steep = GolfBed.Room("slope rect -9 4 9 20 0 -3.6");

            Assert.AreEqual(8, Roll(gentle, BallState.At(0, 8, 0, 0), out _).Y, 0.01);
            Assert.Less(Roll(steep, BallState.At(0, 8, 0, 0), out _).Y, 4);
        }

        [Test]
        public void Mochi_HoldsBallThenLetsItGoStill()
        {
            Field field = GolfBed.Room("mochi 0 6 0.8");
            BallState ball = field.Tap(0, 2, GolfBed.Shot(90, 9));
            while (ball.HoldTicks == 0) field.Step(ref ball);
            Assert.AreEqual(BallTouch.Mochi, ball.Touch);
            double x = ball.X;
            double y = ball.Y;
            int held = ball.HoldTicks;

            BallState last = Roll(field, ball, out BallEnd end);

            Assert.AreEqual(SimClock.ToTicks(0.8), held);
            Assert.AreEqual(BallEnd.Stopped, end);
            Assert.AreEqual(x, last.X, 1e-9);
            Assert.AreEqual(y, last.Y, 1e-9);
        }

        [Test]
        public void Mochi_WhileHolding_KeepsSpeedForThePounce()
        {
            Field field = GolfBed.Room("mochi 0 6 0.8");
            BallState ball = field.Tap(0, 2, GolfBed.Shot(90, 9));
            while (ball.HoldTicks == 0) field.Step(ref ball);
            double speed = GolfBed.Speed(ball);

            Assert.Greater(speed, field.Tuning.BatMinSpeed);
            Assert.AreEqual(speed, GolfBed.Speed(field.Bat(ball, 1, 0)), 1e-9);
        }

        [Test]
        public void Nabi_BatsPassingBallWhereSheLooks_ThenRests()
        {
            Field field = GolfBed.Room("nabi 0 5 0.8 0 6");
            BallState ball = field.Tap(0, 2, GolfBed.Shot(90, 9));
            while ((ball.Touch & BallTouch.Nabi) == 0) field.Step(ref ball);

            Assert.AreEqual(6, ball.VelocityX, 1e-9);
            Assert.AreEqual(0, ball.VelocityY, 1e-9);
            Assert.AreEqual(SimClock.ToTicks(1), ball.NabiRestTicks);
            field.Step(ref ball);
            Assert.AreEqual(BallTouch.None, ball.Touch, "쉬는 동안에는 또 치지 않는다");
        }

        [Test]
        public void Kkami_PushesOnlyStoppedBall_OncePerStroke()
        {
            Field field = GolfBed.Room("wall high 4 0 4 20 / kkami 0 5 0.8 0 6");
            var track = new BallTrack();

            track.Roll(field, field.Tap(0, 2, GolfBed.Shot(90, 3)));

            int pushes = 0;
            for (int tick = 1; tick <= track.LastTick; tick++)
            {
                if ((track[tick].Touch & BallTouch.Kkami) == 0) continue;
                pushes++;
                Assert.Less(GolfBed.Speed(track[tick - 1]), 0.1, "멈춘 공만 민다");
            }

            Assert.AreEqual(1, pushes);
            Assert.Greater(track[track.LastTick].X, 0.9);

            track.Roll(field, field.Tap(0, 2, GolfBed.Shot(90, 9)));
            Assert.AreEqual(0, track[track.LastTick].X, 1e-9, "지나가는 공은 건드리지 않는다");
        }

        [Test]
        public void Box_SendsBallOutOfTheOtherOneAtTheSameSpeed()
        {
            Field field = GolfBed.Room("tele 0 5 6 15 180");
            BallState ball = field.Tap(0, 2, GolfBed.Shot(90, 9));
            double before = 0;
            while ((ball.Touch & BallTouch.Box) == 0)
            {
                before = GolfBed.Speed(ball);
                field.Step(ref ball);
            }

            Assert.AreEqual(5.5, ball.X, 1e-9);
            Assert.AreEqual(15, ball.Y, 1e-9);
            Assert.AreEqual(-before, ball.VelocityX, 0.05);
            Assert.AreEqual(0, ball.VelocityY, 1e-9);
        }

        private static BallState Roll(Field field, BallState ball, out BallEnd end)
        {
            var track = new BallTrack();
            track.Roll(field, ball);
            end = track.End;
            return track[track.LastTick];
        }
    }
}
