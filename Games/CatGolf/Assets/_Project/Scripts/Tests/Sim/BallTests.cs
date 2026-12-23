using System;
using NUnit.Framework;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Sim
{
    /// <summary>공, 벽, 컵의 규칙 (허브 §6.1).</summary>
    public sealed class BallTests
    {
        private const double Hair = 0.12;

        [Test]
        public void Tap_OnFlatFloor_RollsItsRange([Values(0.4, 2.0, 5.0, 11.0)] double range)
        {
            Field field = GolfBed.Room();

            BallState last = Roll(field, field.Tap(0, 2, GolfBed.Shot(90, range)), out BallEnd end);

            Assert.AreEqual(BallEnd.Stopped, end);
            Assert.AreEqual(2 + range, last.Y, Hair);
            Assert.AreEqual(0, last.X, 1e-9);
        }

        [Test]
        public void Pull_HalfWay_IsWeakerThanHalfRange()
        {
            ShotTuning tuning = GolfBed.Tuning();

            Assert.AreEqual(tuning.MinRange, ShotInput.FromPull(0, 1, 0, tuning).Range, 1e-3);
            Assert.AreEqual(tuning.MaxRange, ShotInput.FromPull(0, 1, 1, tuning).Range, 1e-3);
            Assert.Less(ShotInput.FromPull(0, 1, 0.5, tuning).Range, 0.5 * (tuning.MinRange + tuning.MaxRange));
        }

        [Test]
        public void Wall_HitStraight_GivesBackThreeQuartersOfSpeed()
        {
            Field field = GolfBed.Room("wall high -5 6 5 6");
            BallState ball = field.Tap(0, 2, GolfBed.Shot(90, 11));
            double before = 0;
            while (ball.Bounces == 0)
            {
                before = ball.VelocityY;
                field.Step(ref ball);
            }

            Assert.AreEqual(BallTouch.HighWall, ball.Touch);
            Assert.AreEqual(0.75 * before, -ball.VelocityY, 0.05);
        }

        [Test]
        public void Wall_HitAtAnAngle_KeepsTheSpeedAlongIt()
        {
            Field field = GolfBed.Room("wall high -8 6 8 6");
            BallState ball = field.Tap(-2, 4, GolfBed.Shot(45, 11));
            double before = 0;
            while (ball.Bounces == 0)
            {
                before = ball.VelocityX;
                field.Step(ref ball);
            }

            Assert.AreEqual(before, ball.VelocityX, 0.05);
            Assert.Less(ball.VelocityY, 0);
        }

        [Test]
        public void LowWall_StopsRollingBall_ButNotAirborneOne()
        {
            Field field = GolfBed.Room("wall low -5 5 5 5");

            BallState rolled = Roll(field, field.Tap(0, 4, GolfBed.Shot(90, 6)), out _);
            BallState batted = Roll(field, field.Bat(BallState.At(0, 4, 0, 6), 0, 1), out _);

            Assert.Less(rolled.Y, 5);
            Assert.Greater(batted.Y, 5);
        }

        [Test]
        public void HighWall_StopsAirborneBall()
        {
            Field field = GolfBed.Room("wall high -5 5 5 5");

            Assert.Less(Roll(field, field.Bat(BallState.At(0, 4, 0, 6), 0, 1), out _).Y, 5);
        }

        [Test]
        public void Cup_CatchesSlowBallAndLetsFastOnePass()
        {
            Field field = GolfBed.Hole("size 10 20 / par 2 / tee 0 2 / cup 0 6");

            Roll(field, field.Tap(0, 2, GolfBed.Shot(90, 4.5)), out BallEnd slow);
            BallState passed = Roll(field, field.Tap(0, 2, GolfBed.Shot(90, 11)), out BallEnd fast);

            Assert.AreEqual(BallEnd.Holed, slow);
            Assert.AreEqual(BallEnd.Stopped, fast);
            Assert.Greater(passed.Y, 6);
        }

        [Test]
        public void Cup_AtItsEdge_CatchesOnlySlowerBalls()
        {
            Field field = GolfBed.Hole("size 10 20 / par 2 / tee 0 2 / cup 0 6");
            BallState center = BallState.At(0, 6, 0, 2.8);
            BallState edge = BallState.At(0.36, 6, 0, 2.8);

            Assert.AreEqual(BallEnd.Holed, field.Step(ref center));
            Assert.AreEqual(BallEnd.Rolling, field.Step(ref edge));
        }

        [Test]
        public void Ball_PinnedToWallBySteepSlope_StopsAfterHalfSecond()
        {
            Field field = GolfBed.Room("wall high -5 5 5 5 / slope rect -5 2 5 6 0 4");
            BallState ball = BallState.At(0, 4.7, 0, 0.1);
            int ticks = 0;
            BallEnd end;
            do
            {
                end = field.Step(ref ball);
                ticks++;
            }
            while (end == BallEnd.Rolling && ticks < BallTrack.MaxRollTicks);

            Assert.AreEqual(BallEnd.Stopped, end);
            Assert.LessOrEqual(ticks, SimClock.TicksPerSecond);
        }

        [Test]
        public void Roll_AnyShotOnAnyHole_StaysInsideTheWalls()
        {
            foreach ((string name, Field field, WalkMap map) in GolfBed.Fields())
            {
                var stroke = new Stroke(field, map);
                int number = 0;
                foreach (ShotInput shot in GolfBed.Spread(300))
                {
                    stroke.Begin(field.Hole.TeeX, field.Hole.TeeY, shot);
                    if (number++ % 2 == 0) PounceWhenPossible(stroke, number);
                    for (int tick = 1; tick <= stroke.LastTick; tick++)
                    {
                        ref readonly BallState before = ref stroke.BallAt(tick - 1);
                        ref readonly BallState ball = ref stroke.BallAt(tick);
                        if ((ball.Touch & BallTouch.Box) != 0) continue;
                        Assert.IsFalse(CrossesWall(field, before, ball), name + " 톡 " + number + " 틱 " + tick);
                    }
                }
            }
        }

        [Test]
        public void Roll_WithoutSlopesAndCats_NeverSpeedsUp()
        {
            foreach ((string name, Field field, WalkMap _) in GolfBed.Fields())
            {
                var track = new BallTrack();
                foreach (ShotInput shot in GolfBed.Spread(200))
                {
                    track.Roll(field, field.Tap(field.Hole.TeeX, field.Hole.TeeY, shot));
                    for (int tick = 1; tick <= track.LastTick; tick++)
                    {
                        bool isPushed = (track[tick].Touch & (BallTouch.Nabi | BallTouch.Kkami)) != 0;
                        if (isPushed || field.IsOn(ZoneKind.Slope, track[tick - 1].X, track[tick - 1].Y)) continue;
                        Assert.LessOrEqual(GolfBed.Speed(track[tick]), GolfBed.Speed(track[tick - 1]) + 1e-9, name + " 틱 " + tick);
                    }
                }
            }
        }

        private static BallState Roll(Field field, BallState ball, out BallEnd end)
        {
            var track = new BallTrack();
            track.Roll(field, ball);
            end = track.End;
            return track[track.LastTick];
        }

        private static void PounceWhenPossible(Stroke stroke, int number)
        {
            while (!stroke.CanPounce && stroke.Tick())
            {
            }

            stroke.TryPounce(PounceInput.BatAtAngle(number));
            stroke.RunTo(stroke.LastTick);
        }

        // 뜬 공은 낮은 것을 넘는다
        private static bool CrossesWall(Field field, in BallState from, in BallState to)
        {
            foreach (WallSegment wall in field.Hole.Walls)
            {
                if (!wall.IsHigh && from.AirTicks > 0) continue;
                if (Geometry.Intersects(from.X, from.Y, to.X, to.Y, wall)) return true;
            }

            return Math.Abs(to.X) > field.Hole.Width / 2.0 || to.Y < 0.0 || to.Y > field.Hole.Height;
        }
    }
}
