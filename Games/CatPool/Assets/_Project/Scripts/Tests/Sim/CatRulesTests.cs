using System;
using NUnit.Framework;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>고양이와 앞발, 자리 (허브 §6.2).</summary>
    public sealed class CatRulesTests
    {
        [Test]
        public void SeatedPocket_IsBlocked_OpenOneIsNot([Values] bool isSeated)
        {
            PoolMatch match = PoolBed.Empty(0.4, 0.4);
            match.Arrange(0, isSeated ? PoolBed.NearLeft : PoolBed.MidLeft, PoolBed.MidRight);

            match.Shoot(PoolBed.Aim(match, 0.015, 0.015, 2.0));

            Assert.AreEqual(!isSeated, match.LastShot.CueLoss == CueLoss.Pocket);
        }

        [Test]
        public void SoftBall_StopsBeforeTheCatAndIsTapped_HardOneBouncesAway([Values(0.68, 3.0)] double speed)
        {
            PoolMatch match = PoolBed.Empty(0.4, 0.4);
            match.Arrange(0, PoolBed.NearLeft, PoolBed.MidRight);
            match.Balls.Put(1, 0.25, 0.25);

            match.Shoot(PoolBed.Aim(match, 0.25, 0.25, speed));

            bool isSoft = speed < 1.0;
            Assert.AreEqual(isSoft ? 1 : BallSet.None, match.LastShot.OwnPawBall);
            Assert.AreEqual(isSoft ? 1 : 0, match.ScoreOf(0));
        }

        [Test]
        public void Paw_ReachesFromThePocketToTheBallCentre([Values(0.2399, 0.2401)] double distance)
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            match.Balls.Put(1, distance, 0.825);

            Assert.AreEqual(distance < 0.24 ? 1 : BallSet.None, match.InReachOf(0));
        }

        [Test]
        public void Paw_TakesOnlyTheNearestBall()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            match.Balls.Put(1, 0.2, 0.825);
            match.Balls.Put(6, 0.0, 0.825 + 0.15);

            match.Shoot(PoolBed.Nudge);

            Assert.AreEqual(6, match.LastShot.OwnPawBall);
            Assert.IsTrue(match.Balls.IsOn(1));
            Assert.AreEqual(1, match.ScoreOf(0));
        }

        [Test]
        public void Paw_AtEqualDistances_TakesTheLowerNumber()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            match.Balls.Put(7, 0.125, 0.825);
            match.Balls.Put(3, 0.125, 0.825);

            Assert.AreEqual(3, match.InReachOf(0));
        }

        [Test]
        public void Paw_DoesNotSpareTheCueBall()
        {
            PoolMatch match = PoolBed.Empty(0.12, 0.825);
            match.Balls.Put(1, 0.2, 0.7);

            match.Shoot(PoolBed.Nudge);

            Assert.AreEqual(CueLoss.OwnPaw, match.LastShot.CueLoss);
            Assert.AreEqual(0, match.ScoreOf(0));
        }

        [Test]
        public void Paws_ReachOutOnceAfterEverythingStops()
        {
            // 상대 고양이의 앞을 지나가기만 하는 공은 건드리지 않는다
            PoolMatch match = PoolBed.Empty(0.85, 0.4);
            var record = new ShotRecord(match.Setup);
            match.Balls.Put(1, 0.1, 0.825);

            match.Shoot(Shot.Toward(0.0, 1.0, 1.3), record);

            Assert.Greater(match.Balls.Y(BallSet.Cue), 0.825 + 0.24);
            ShotEvent last = record.EventAt(record.EventCount - 1);
            Assert.AreEqual(ShotEventKind.Tapped, last.Kind);
            Assert.AreEqual(1, last.Ball);
            Assert.AreEqual(PoolBed.MidLeft, last.Other);
            Assert.AreEqual(record.Duration, last.Time);
        }

        [Test]
        public void BallWithinBothPaws_GoesToTheShooter([Values(0, 1)] int shooter)
        {
            const double LongReach = 0.5;
            MatchSetup usual = PoolBed.Setup();
            PoolMatch match = PoolBed.Empty(0.8, 0.4, new MatchSetup(usual.Tuning, usual.Table, usual.Rack, LongReach, LongReach));
            match.Arrange(shooter, PoolBed.MidLeft, PoolBed.FarLeft);
            match.Balls.Put(1, 0.05, 1.23);

            match.Shoot(PoolBed.Nudge);

            Assert.AreEqual(1, match.LastShot.OwnPawBall);
            Assert.AreEqual(1, match.ScoreOf(shooter));
            Assert.AreEqual(0, match.ScoreOf(1 - shooter));
        }

        [Test]
        public void RivalPaw_ScoresForTheRival_WhoeverShot()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            match.Balls.Put(1, 0.9, 0.825);

            match.Shoot(PoolBed.Nudge);

            Assert.AreEqual(1, match.LastShot.RivalPawBall);
            Assert.AreEqual(0, match.ScoreOf(0));
            Assert.AreEqual(1, match.ScoreOf(1));
        }

        [Test]
        public void Seat_BeforeAShot_CannotBeChanged()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            match.Balls.Put(1, 0.5, 1.2);

            for (int pocket = 0; pocket < match.Setup.Table.PocketCount; pocket++)
            {
                Assert.IsFalse(match.CanSit(pocket));
                Assert.IsFalse(match.Sit(pocket));
            }

            Assert.AreEqual(PoolBed.MidLeft, match.SeatOf(0));

            // 상대도 제 차례를 치기 전에는 못 옮긴다
            match.Shoot(PoolBed.Nudge);
            match.Sit(PoolBed.NearLeft);
            Assert.AreEqual(1, match.Shooter);
            Assert.IsFalse(match.Sit(PoolBed.FarLeft));
            Assert.AreEqual(PoolBed.MidRight, match.SeatOf(1));
        }

        [Test]
        public void Seat_AfterATurn_IsAnyPocketButTheRivals([Values("Plain", "MouseHole")] string table)
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.6, PoolBed.Setup(table));
            match.Balls.Put(1, 0.5, 1.2);
            match.Shoot(PoolBed.Nudge);

            int choices = 0;
            for (int pocket = -1; pocket <= match.Setup.Table.PocketCount; pocket++) choices += match.CanSit(pocket) ? 1 : 0;

            Assert.AreEqual(match.Setup.Table.PocketCount - 1, choices);
            Assert.IsFalse(match.Sit(match.SeatOf(1)));
            Assert.IsTrue(match.Sit(match.SeatOf(0)), "그대로 앉아 있어도 된다");
            Assert.AreEqual(1, match.Shooter);
            Assert.AreEqual(MatchPhase.Shot, match.Phase);
        }

        [Test]
        public void Seat_ChosenOnABall_DoesNotPushIt()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            var record = new ShotRecord(match.Setup);
            match.Shoot(PoolBed.Nudge);
            match.Balls.Put(1, 0.045, 0.1);

            match.Sit(PoolBed.NearLeft);
            match.Shoot(PoolBed.Nudge, record);

            record.PositionAt(1, record.Duration, out double x, out double y);
            Assert.AreEqual(0.045, x);
            Assert.AreEqual(0.1, y);
        }

        [Test]
        public void BallUnderACat_RollsAwayFreely()
        {
            PoolMatch match = PoolBed.Empty(0.045, 0.1);
            match.Arrange(0, PoolBed.NearLeft, PoolBed.MidRight);
            var record = new ShotRecord(match.Setup);

            match.Shoot(Shot.Toward(1.0, 1.0, 1.0), record);

            Assert.AreEqual(0, record.EventCount);
            Assert.Greater(match.Balls.X(BallSet.Cue), 0.4);
        }

        [Test]
        public void Bodies_StayInTheirPocketsForTheWholeShot()
        {
            // 치는 고양이도 제 구멍을 막고 있다: 처음에 친 공이 돌아와도 들어가지 않는다
            PoolMatch match = PoolBed.Empty(0.3, 0.825);
            var record = new ShotRecord(match.Setup);

            match.Shoot(Shot.Toward(-1.0, 0.0, 1.0), record);

            Assert.AreEqual(ShotEventKind.Cat, record.EventAt(0).Kind);
            Assert.AreNotEqual(CueLoss.Pocket, match.LastShot.CueLoss);
        }
    }
}
