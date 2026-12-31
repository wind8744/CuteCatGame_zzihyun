using System;
using NUnit.Framework;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>공과 당구대 (허브 §6.1), 푹신한 몸의 튕김 (§6.2).</summary>
    public sealed class RollingTests
    {
        private const double Close = 1e-9;

        [Test]
        public void Shoot_OnOpenCloth_RollsAsFarAsTheSpeedAllows()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.3);

            match.Shoot(Shot.Toward(0.0, 1.0, 0.6));

            // v² / 2a. 틱마다 감속을 먼저 주므로 반 틱만큼 짧다
            Assert.AreEqual(0.3 + 0.36 / 1.5, match.Balls.Y(BallSet.Cue), 0.006);
            Assert.AreEqual(0.5, match.Balls.X(BallSet.Cue), Close);
            Assert.AreEqual(0.6 / 0.75 * 60.0, match.LastShot.Ticks, 1.0);
        }

        [Test]
        public void Shoot_FasterThanTheStrongestShot_IsHeldToIt()
        {
            PoolMatch strongest = PoolBed.Empty(0.5, 0.3);
            PoolMatch wild = PoolBed.Empty(0.5, 0.3);

            strongest.Shoot(Shot.Toward(0.2, 1.0, 3.0));
            wild.Shoot(Shot.Toward(0.2, 1.0, 50.0));

            Assert.AreEqual(strongest.Fingerprint(), wild.Fingerprint());
        }

        [Test]
        public void Balls_HitHeadOn_PassNearlyAllTheSpeed()
        {
            Roller roller = Struck(Shot.Toward(0.0, 1.0, 1.0), out _, (1, 0.5, 0.6));

            Assert.AreEqual(ShotEventKind.Ball, roller.FoundKind);
            Assert.AreEqual(0.6 - 0.09, roller.Balls.Y(BallSet.Cue), Close);
            Assert.AreEqual(0.975, roller.SpeedOf(1), Close);
            Assert.AreEqual(0.025, roller.SpeedOf(BallSet.Cue), Close);
        }

        [Test]
        public void Balls_HitOffCentre_PartAlongTheLineOfCentres()
        {
            Roller roller = Struck(Shot.Toward(0.0, 1.0, 1.0), out _, (1, 0.5 + 0.045, 0.6));

            // 반 겹쳐 맞으면 맞은 공은 30도로 간다
            roller.VelocityOf(1, out double objectX, out double objectY);
            Assert.AreEqual(0.5, objectX / roller.SpeedOf(1), 1e-6);
            Assert.AreEqual(Math.Sqrt(3.0) / 2.0, objectY / roller.SpeedOf(1), 1e-6);
            Assert.AreEqual(0.975 * Math.Sqrt(3.0) / 2.0, roller.SpeedOf(1), 1e-6);
            roller.VelocityOf(BallSet.Cue, out double cueX, out double cueY);
            Assert.AreEqual(0.0, objectX + cueX, Close);
            Assert.AreEqual(1.0, objectY + cueY, Close);
        }

        [Test]
        public void Balls_TouchingSoftly_DoNotBounce()
        {
            Roller roller = Struck(Shot.Toward(0.0, 1.0, 0.009), out _, (1, 0.5, 0.391));

            Assert.AreEqual(0.0045, roller.SpeedOf(1), Close);
            Assert.AreEqual(0.0045, roller.SpeedOf(BallSet.Cue), Close);
        }

        [Test]
        public void Cushion_SlowsOnlyTheSpeedIntoIt([Values] bool isSide)
        {
            Roller roller = isSide ? Struck(Shot.Toward(1.0, 0.5, 1.0), out Shot shot, 0.9, 0.4) : Struck(Shot.Toward(0.2, -1.0, 1.0), out shot, 0.3, 0.2);

            Assert.AreEqual(ShotEventKind.Cushion, roller.FoundKind);
            roller.VelocityOf(BallSet.Cue, out double x, out double y);
            Assert.AreEqual(shot.DirectionX * (isSide ? -0.8 : 1.0), x, Close);
            Assert.AreEqual(shot.DirectionY * (isSide ? 1.0 : -0.8), y, Close);
            Assert.AreEqual(isSide ? 0.955 : 0.045, isSide ? roller.Balls.X(BallSet.Cue) : roller.Balls.Y(BallSet.Cue), Close);
        }

        [Test]
        public void OpenPocket_TakesTheBallWhenItsCentreComesInside()
        {
            Roller roller = Struck(Shot.Toward(-1.0, -1.0, 1.0), out _, 0.3, 0.3);

            Assert.AreEqual(ShotEventKind.Pocketed, roller.FoundKind);
            Assert.AreEqual(PoolBed.NearLeft, roller.FoundOther);
            Assert.IsFalse(roller.Balls.IsOn(BallSet.Cue));
            Assert.AreEqual(0.015 + PoolBed.Table("Plain").PocketAt(PoolBed.NearLeft).Radius / Math.Sqrt(2.0), roller.Balls.X(BallSet.Cue), Close);
        }

        [Test]
        public void CornerMouth_TakesTheBallThatTouchesTheRailBesideTheHole([Values] bool isTaken)
        {
            // 구멍의 원에는 못 들고 옆 난간에 먼저 닿는 공이다. 고양이가 앉으면 난간이 돌아온다
            PoolTable table = PoolBed.Table("Plain");
            Pocket corner = table.PocketAt(PoolBed.NearLeft);
            double railX = PoolBed.Tuning.BallRadius;
            double beside = corner.Y + 0.5 * (corner.Radius + corner.Mouth);
            PoolMatch match = PoolBed.Empty(railX + 0.3, beside + 0.3);
            match.Balls.Put(1, 0.5, 1.2);
            if (isTaken) match.Arrange(0, PoolBed.NearLeft, PoolBed.MidRight);

            match.Shoot(Shot.Toward(-1.0, -1.0, 1.5));

            Assert.AreEqual(isTaken, match.LastShot.CueLoss != CueLoss.Pocket);
        }

        /// <summary>앉은 몸이 막아 바깥의 공은 어귀까지 못 온다. 고양이 밑에 있던 공은 거기서 난간에 닿는데, 누가 앉았든 빠지지 않고 튕긴다.</summary>
        [Test]
        public void CornerMouth_BallUnderACat_BouncesOffTheRail([Values(PoolMatch.NoSide, 0, 1)] int side)
        {
            Pocket corner = PoolBed.Table("Plain").PocketAt(PoolBed.NearLeft);
            PoolMatch match = PoolBed.Empty(PoolBed.Tuning.BallRadius + 0.01, corner.Y + 0.5 * (corner.Radius + corner.Mouth));
            match.Balls.Put(1, 0.5, 1.2);
            match.Arrange(0, side == 0 ? PoolBed.NearLeft : PoolBed.MidLeft, side == 1 ? PoolBed.NearLeft : PoolBed.MidRight);

            match.Shoot(Shot.Toward(-1.0, 0.0, 1.0));

            Assert.AreEqual(side == PoolMatch.NoSide, match.LastShot.CueLoss == CueLoss.Pocket);
        }

        [Test]
        public void CornerMouth_JustOutside_StillHasItsRail()
        {
            Pocket corner = PoolBed.Table("Plain").PocketAt(PoolBed.NearLeft);
            double railX = PoolBed.Tuning.BallRadius;
            double height = Math.Sqrt(corner.Mouth * corner.Mouth - (railX - corner.X) * (railX - corner.X));
            foreach (double off in new[] { -0.002, 0.002 })
            {
                PoolMatch match = PoolBed.Empty(railX + 0.3, corner.Y + height + off);
                match.Balls.Put(1, 0.5, 1.2);

                match.Shoot(Shot.Toward(-1.0, 0.0, 1.0));

                Assert.AreEqual(off < 0.0, match.LastShot.CueLoss == CueLoss.Pocket);
            }
        }

        [Test]
        public void Rails_NeverBounceABallThatClearlyHangsOverAnOpenHole()
        {
            // 난간이 되튕기는 가장 가까운 공이 검은 원을 덮는 폭 (공 지름의 몫). 더 줄이면 너무 쉬워져 자리가 가벼워진다 (M1 §7.9)
            const double UnseenAtCorner = 0.12;
            const double UnseenAtSide = 0.15;
            double ball = PoolBed.Tuning.BallRadius;
            foreach (string name in new[] { "Plain", "Nap", "TwoNaps", "MouseHole" })
            {
                PoolTable table = PoolBed.Table(name);
                for (int i = 0; i < table.PocketCount; i++)
                {
                    Pocket pocket = table.PocketAt(i);
                    double unseen = pocket.FacesX || pocket.FacesY ? UnseenAtSide : UnseenAtCorner;
                    Assert.Less(pocket.Radius + ball - pocket.Mouth, unseen * 2.0 * ball, name + " " + i);
                }
            }
        }

        [Test]
        public void SittingCat_GivesBackFortyPercentAndLetsSixtySlide()
        {
            // 구멍 가운데보다 조금 위로 보내 비스듬히 닿게 한다
            Roller roller = Struck(Shot.Toward(-1.0, 0.0, 1.0), out _, 0.5, 0.825 + 0.042);

            Assert.AreEqual(ShotEventKind.Cat, roller.FoundKind);
            Assert.AreEqual(PoolBed.MidLeft, roller.FoundOther);
            CheckSoftBounce(roller, 0.0, 0.825, 0.105);
        }

        [Test]
        public void SleepingCat_IsAsSoftAsASittingOne()
        {
            Roller roller = Struck(PoolBed.Setup("Nap"), Shot.Toward(0.0, 1.0, 1.0), 0.56, 1.0);

            Assert.AreEqual(ShotEventKind.Sleeper, roller.FoundKind);
            CheckSoftBounce(roller, 0.5, 1.55, 0.145, 0.0, 1.0);
        }

        [Test]
        public void SameMoment_LowerBallNumberIsFirst()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.25);
            match.Balls.Put(2, 0.5 - 0.0625, 0.75);
            match.Balls.Put(5, 0.5 + 0.0625, 0.75);

            match.Shoot(Shot.Toward(0.0, 1.0, 1.0));

            Assert.AreEqual(2, match.LastShot.FirstHit);
        }

        [Test]
        public void Rack_StandsWhereThePictureSaysWithinTheJitter([ValueSource(typeof(PoolBed), nameof(PoolBed.RivalNames))] string name)
        {
            MatchSetup setup = PoolBed.Setup(PoolBed.Rival(name));
            var match = new PoolMatch(setup);
            for (ulong seed = 0; seed < 50; seed++)
            {
                match.Open(seed, 0);
                Assert.AreEqual(setup.Table.CueX, match.Balls.X(BallSet.Cue));
                Assert.AreEqual(setup.Table.CueY, match.Balls.Y(BallSet.Cue));
                for (int ball = 1; ball < match.Balls.Count; ball++)
                {
                    Assert.AreEqual(setup.Table.Width * 0.5 + setup.Rack.OffsetX(ball), match.Balls.X(ball), setup.Tuning.RackJitter);
                    Assert.AreEqual(setup.Table.Length * setup.Rack.Height + setup.Rack.OffsetY(ball), match.Balls.Y(ball), setup.Tuning.RackJitter);
                }
            }
        }

        [Test]
        public void Rack_AtTheStart_LeavesEveryPawEmptyAndNoBallTouching([ValueSource(typeof(PoolBed), nameof(PoolBed.RivalNames))] string name)
        {
            const double Spare = 0.05;
            MatchSetup setup = PoolBed.Setup(PoolBed.Rival(name));
            var match = new PoolMatch(setup);
            for (ulong seed = 0; seed < 50; seed++)
            {
                match.Open(seed, 0);
                for (int pocket = 0; pocket < setup.Table.PocketCount; pocket++)
                {
                    Assert.AreEqual(BallSet.None, match.Balls.NearestTo(setup.Table.PocketAt(pocket), setup.Tuning.PawReach + Spare), $"구멍 {pocket}");
                }

                for (int a = 0; a < match.Balls.Count; a++)
                {
                    for (int b = a + 1; b < match.Balls.Count; b++) Assert.Greater(DistanceBetween(match.Balls, a, b), 2.0 * setup.Tuning.BallRadius);
                }
            }
        }

        private static double DistanceBetween(BallSet balls, int a, int b)
        {
            double x = balls.X(a) - balls.X(b);
            double y = balls.Y(a) - balls.Y(b);
            return Math.Sqrt(x * x + y * y);
        }

        private static void CheckSoftBounce(Roller roller, double catX, double catY, double touching, double fromX = -1.0, double fromY = 0.0)
        {
            double nx = (roller.Balls.X(BallSet.Cue) - catX) / touching;
            double ny = (roller.Balls.Y(BallSet.Cue) - catY) / touching;
            Assert.AreEqual(1.0, nx * nx + ny * ny, 1e-6, "닿은 자리");
            double into = fromX * nx + fromY * ny;
            roller.VelocityOf(BallSet.Cue, out double x, out double y);
            Assert.AreEqual(-0.4 * into, x * nx + y * ny, 1e-6);
            Assert.AreEqual(0.6 * (fromY * nx - fromX * ny), y * nx - x * ny, 1e-6);
        }

        private static Roller Struck(Shot shot, out Shot struck, double cueX, double cueY)
        {
            struck = shot;
            return Struck(PoolBed.Setup(), shot, cueX, cueY);
        }

        private static Roller Struck(Shot shot, out Shot struck, (int Ball, double X, double Y) other)
        {
            struck = shot;
            return Struck(PoolBed.Setup(), shot, 0.5, 0.3, other);
        }

        // 감속 없이 첫 사건까지 옮기고 푼 모습
        private static Roller Struck(MatchSetup setup, Shot shot, double cueX, double cueY, params (int Ball, double X, double Y)[] others)
        {
            const double LongEnough = 10.0;
            var roller = new Roller(setup);
            roller.Balls.Put(BallSet.Cue, cueX, cueY);
            foreach ((int ball, double x, double y) in others) roller.Balls.Put(ball, x, y);
            roller.Strike(shot, PoolBed.MidLeft, PoolBed.MidRight);
            roller.Move(roller.FindFirst(LongEnough));
            roller.Resolve();
            return roller;
        }
    }
}
