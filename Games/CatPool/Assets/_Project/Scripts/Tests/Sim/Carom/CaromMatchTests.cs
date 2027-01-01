using System;
using NUnit.Framework;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>차례, 앞발, 자리, 여는 배치 (M2 §3.2–§3.5).</summary>
    public sealed class CaromMatchTests
    {
        private const double Close = 1e-9;

        [Test]
        public void Open_LaysApartBalls_TheSameForWhoeverIsFirst([Values] CaromGame game)
        {
            const int Boards = 2000;
            CaromSetup setup = CaromBed.Setup(game);
            CaromTuning tuning = setup.Tuning;
            var balls = new CaromBalls(setup.BallCount);
            var turned = new CaromBalls(setup.BallCount);
            for (int i = 0; i < Boards; i++)
            {
                PoolRandom random = PoolRandom.Of((ulong)i, 1);
                CaromOpening.Lay(setup, balls, 0, ref random);
                random = PoolRandom.Of((ulong)i, 1);
                CaromOpening.Lay(setup, turned, 1, ref random);
                for (int a = 0; a < balls.Count; a++)
                {
                    int twin = CaromBalls.IsRed(a) ? a : 1 - a;
                    Assert.AreEqual(1.0 - balls.X(a), turned.X(twin), Close);
                    Assert.AreEqual(1.8 - balls.Y(a), turned.Y(twin), Close);
                    for (int b = a + 1; b < balls.Count; b++) Assert.GreaterOrEqual(Length(balls.X(a) - balls.X(b), balls.Y(a) - balls.Y(b)), tuning.OpenApart - Close);
                }
            }
        }

        [Test]
        public void Open_SeatsBothCats_AndBothPawsComeOut_TheFirstShootersFirst([Values] CaromGame game, [Values(0, 1)] int first)
        {
            var match = new CaromMatch(CaromBed.Setup(game));
            match.Open(5, first);

            Assert.AreEqual(CaromBed.LeftLow, match.SeatOf(0));
            Assert.AreEqual(CaromBed.RightHigh, match.SeatOf(1));
            Assert.AreEqual(first, match.Shooter);
            Assert.AreEqual(first, match.FirstPaw);
            Assert.AreEqual(CaromPhase.Shot, match.Phase);
        }

        [Test]
        public void Paw_PullsTheNearestRed_ToItsHold_AndNotTheRivalBall()
        {
            // 상대 공이 더 가깝지만 빨간 공만 끈다
            CaromMatch match = AfterMiss(0.12, 1.5, 0.15, 0.6, 0.35, 0.486, 0.9, 1.7);

            CaromPull pull = match.PullOf(0);
            Assert.AreEqual(CaromBed.Red, pull.Ball);
            Assert.IsTrue(pull.IsMoved);
            Assert.AreEqual(match.Setup.Tuning.PawHold, pull.ToX, Close);
            Assert.AreEqual(0.486, pull.ToY, Close);
            Assert.AreEqual(pull.ToX, match.Balls.X(CaromBed.Red));
        }

        [Test]
        public void Paw_StopsShortOfABallInTheWay()
        {
            CaromMatch match = AfterMiss(0.9, 1.0, 0.25, 0.486, 0.42, 0.486, 0.9, 1.7);

            Assert.AreEqual(0.25 + 0.08 + match.Setup.Tuning.PawGap, match.PullOf(0).ToX, Close);
        }

        [Test]
        public void Paw_BlockedFromTheStart_StillHoldsTheBall()
        {
            CaromMatch match = AfterMiss(0.9, 1.0, 0.333, 0.486, 0.42, 0.486, 0.9, 1.7);

            Assert.IsFalse(match.PullOf(0).IsMoved);
            Assert.AreEqual(CaromBed.Red, match.HeldBy(0));
        }

        [Test]
        public void Paw_BallAlreadyInFront_StaysPut()
        {
            CaromMatch match = AfterMiss(0.9, 1.0, 0.9, 0.2, 0.175, 0.486, 0.9, 1.7);

            Assert.IsFalse(match.PullOf(0).IsMoved);
            Assert.AreEqual(CaromBed.Red, match.HeldBy(0));
        }

        [Test]
        public void Paws_TwoCatsNeverPickTheSameRed_AndOneOutOfReachIsNobodys()
        {
            // 두 자리에서 모두 닿는 빨간 공 하나: 방금 친 쪽이 먼저 고른다
            CaromMatch match = CaromBed.Lay(CaromGame.Four, CaromBed.LeftLow, CaromBed.LeftHigh, 0.9, 0.9, 0.9, 0.1, 0.1, 0.9, 0.9, 1.6);
            Miss(match);

            Assert.AreEqual(CaromBed.Red, match.HeldBy(0));
            Assert.AreEqual(CaromBalls.None, match.HeldBy(1));
        }

        [Test]
        public void Four_Point_ShootsOn_WithoutASeat_Miss_AsksForOne()
        {
            CaromMatch match = CaromBed.Lay(CaromGame.Four, CaromBed.LeftLow, CaromBed.LeftHigh, CaromBed.ScoringBalls);
            Assert.IsTrue(match.Shoot(CaromBed.Scoring));
            Assert.AreEqual(1, match.ScoreOf(0));
            Assert.AreEqual(1, match.RunLength);
            Assert.AreEqual(CaromPhase.Shot, match.Phase);
            Assert.AreEqual(0, match.Shooter);
            Assert.IsFalse(match.Sit(CaromBed.Top), "득점한 뒤에는 자리가 없다");

            match = CaromBed.Lay(CaromGame.Four, CaromBed.LeftLow, CaromBed.LeftHigh, 0.5, 0.9, 0.9, 0.1, 0.9, 1.6, 0.9, 1.3);
            match.Shoot(CaromShot.Toward(-1.0, 0.0, 0.05));
            Assert.AreEqual(CaromPhase.Seat, match.Phase);
            Assert.AreEqual(0, match.Shooter);
            Assert.IsFalse(match.Shoot(CaromShot.Toward(1.0, 0.0, 0.5)));
            Assert.IsFalse(match.Sit(CaromBed.LeftHigh), "상대의 자리");
            Assert.IsFalse(match.Sit(6));
            Assert.IsFalse(match.Sit(CaromMatch.NoSeat));
            Assert.IsTrue(match.Sit(CaromBed.LeftLow), "제자리에 앉아도 된다");
            Assert.AreEqual(1, match.Shooter);
            Assert.AreEqual(CaromPhase.Shot, match.Phase);
            Assert.AreEqual(0, match.RunLength);
        }

        [Test]
        public void Three_SitsAsOftenAsItLikes_AndMovesNoBall_ThenPassesOnAMiss()
        {
            CaromMatch match = CaromBed.Lay(CaromGame.Three, CaromBed.LeftLow, CaromBed.RightHigh, 0.5, 0.9, 0.9, 0.1, 0.3, 1.5);
            double x = match.Balls.X(CaromBed.Red);
            foreach (int seat in new[] { CaromBed.LeftHigh, CaromBed.Top, CaromBed.Bottom, CaromBed.LeftHigh }) Assert.IsTrue(match.Sit(seat));
            Assert.IsFalse(match.Sit(CaromBed.RightHigh));
            Assert.AreEqual(x, match.Balls.X(CaromBed.Red));
            Assert.AreEqual(0, match.Shooter);

            match.Shoot(CaromShot.Toward(-1.0, 0.0, 0.05));

            Assert.AreEqual(CaromMiss.NoBall, match.LastShot.Miss);
            Assert.AreEqual(CaromPhase.Shot, match.Phase);
            Assert.AreEqual(1, match.Shooter);
            for (int side = 0; side < CaromMatch.Sides; side++)
            {
                Assert.AreEqual(CaromBalls.None, match.PullOf(side).Ball, "삼구에는 앞발이 없다");
                Assert.AreEqual(CaromBalls.None, match.HeldBy(side), "삼구에는 찜이 없다");
            }

            Assert.AreEqual(x, match.Balls.X(CaromBed.Red), "놓친 뒤에도 공은 그대로다");
        }

        [Test]
        public void ReachingTheTarget_EndsTheMatch_AndNoPawComesOut()
        {
            CaromMatch match = CaromBed.Lay(CaromGame.Four, CaromBed.LeftLow, CaromBed.LeftHigh, CaromBed.ScoringBalls);
            match.Arrange(0, CaromBed.LeftLow, CaromBed.LeftHigh, 4);
            match.Shoot(CaromBed.Scoring);

            Assert.AreEqual(CaromPhase.Over, match.Phase);
            Assert.AreEqual(0, match.Winner);
            Assert.AreEqual(5, match.ScoreOf(0));
            Assert.AreEqual(CaromBalls.None, match.PullOf(0).Ball);
            Assert.IsFalse(match.Shoot(CaromShot.Toward(1.0, 0.0, 0.5)));
            Assert.IsFalse(match.Sit(CaromBed.Top));
        }

        [Test]
        public void Restore_KeepsTheHeldBalls_ThroughAWholeMatch([Values] CaromGame game)
        {
            const int Matches = 200;
            const int ShotsPerMatch = 30;
            CaromSetup setup = CaromBed.Setup(game);
            var match = new CaromMatch(setup);
            var restored = new CaromMatch(setup);
            var state = new CaromState(setup.BallCount);
            var random = new PoolRandom(31);
            int held = 0;
            for (int i = 0; i < Matches; i++)
            {
                match.Open((ulong)i, i % CaromMatch.Sides);
                while (match.Phase != CaromPhase.Over && match.ShotCount < ShotsPerMatch)
                {
                    match.WriteTo(state);
                    Assert.IsTrue(restored.TryRestore(state), $"판 {i} 샷 {match.ShotCount} {match.Phase}");
                    Assert.AreEqual(match.Fingerprint(), restored.Fingerprint());
                    for (int side = 0; side < CaromMatch.Sides; side++)
                    {
                        Assert.AreEqual(match.HeldBy(side), restored.HeldBy(side), $"판 {i} 샷 {match.ShotCount} 편 {side}");
                        if (match.HeldBy(side) != CaromBalls.None) held++;
                    }

                    if (match.Phase == CaromPhase.Shot) match.Shoot(CaromBed.AnyShot(ref random, true));
                    else match.Sit(random.Next(setup.Table.SeatCount));
                }
            }

            if (game == CaromGame.Four) Assert.Greater(held, Matches);
        }

        // 0번 편이 아무것도 안 맞히고 놓친 뒤 제자리에 앉은 판
        private static CaromMatch AfterMiss(params double[] at)
        {
            CaromMatch match = CaromBed.Lay(CaromGame.Four, CaromBed.LeftLow, CaromBed.Top, at);
            Miss(match);
            return match;
        }

        private static void Miss(CaromMatch match)
        {
            match.Shoot(CaromShot.Toward(match.Balls.X(CaromBed.Mine) > 0.5 ? 1.0 : -1.0, 0.0, 0.01));
            Assert.AreEqual(CaromMiss.NoBall, match.LastShot.Miss, "전제");
            Assert.IsTrue(match.Sit(match.SeatOf(0)));
        }

        private static double Length(double x, double y) => Math.Sqrt(x * x + y * y);
    }
}
