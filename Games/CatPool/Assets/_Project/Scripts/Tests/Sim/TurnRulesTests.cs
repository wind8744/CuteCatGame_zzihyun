using NUnit.Framework;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>차례와 점수 (허브 §6.3).</summary>
    public sealed class TurnRulesTests
    {
        private const double PotSpeed = 1.2;

        [Test]
        public void Open_StartsWithTheGivenSideAndNothingScored([Values(0, 1)] int first)
        {
            var match = new PoolMatch(PoolBed.Setup());

            match.Open(3, first);

            Assert.AreEqual(first, match.Shooter);
            Assert.AreEqual(MatchPhase.Shot, match.Phase);
            Assert.AreEqual(0, match.ScoreOf(0) + match.ScoreOf(1) + match.ShotCount);
            Assert.AreEqual(PoolBed.MidLeft, match.SeatOf(0));
            Assert.AreEqual(PoolBed.MidRight, match.SeatOf(1));
            Assert.AreEqual(PoolMatch.NoSide, match.Winner);
        }

        [Test]
        public void DirectPot_WithTheCueAlive_ShootsAgain([Values] bool isCatScoringToo)
        {
            PoolMatch match = ReadyToPot();
            if (isCatScoringToo) match.Balls.Put(2, 0.1, 0.825);

            match.Shoot(PoolBed.Aim(match, 0.015, 0.015, PotSpeed));

            Assert.AreEqual(1, match.LastShot.Direct);
            Assert.IsTrue(match.LastShot.IsAgain);
            Assert.AreEqual(isCatScoringToo ? 2 : 1, match.ScoreOf(0));
            Assert.AreEqual(0, match.Shooter);
            Assert.AreEqual(MatchPhase.Shot, match.Phase);
            Assert.AreEqual(1, match.RunLength);
        }

        [Test]
        public void DirectPot_OnTheLastShotOfTheTurn_KeepsThePointAndEndsTheTurn([Values(1, 2, 3)] int most)
        {
            MatchSetup usual = PoolBed.Setup();
            PoolTuning tuning = PoolBed.Tuning;
            tuning.TurnShotLimit = most;
            PoolMatch match = PoolBed.Empty(0.4, 0.4, new MatchSetup(tuning, usual.Table, usual.Rack, tuning.PawReach, tuning.PawReach));
            for (int shot = 1; shot <= most; shot++)
            {
                LineUpAPot(match);
                Assert.AreEqual(shot == most, match.IsLastOfTurn);
                match.Shoot(PoolBed.Aim(match, 0.015, 0.015, PotSpeed));
                Assert.AreEqual(1, match.LastShot.Direct);
                Assert.AreEqual(CueLoss.None, match.LastShot.CueLoss);
                Assert.AreEqual(shot < most, match.LastShot.IsAgain);
                Assert.AreEqual(shot, match.ScoreOf(0));
                Assert.AreEqual(shot, match.RunLength);
            }

            Assert.AreEqual(MatchPhase.Seat, match.Phase, "자리는 그대로 고른다");
            Assert.AreEqual(0, match.Shooter);
            match.Sit(PoolBed.MidLeft);
            Assert.AreEqual(1, match.Shooter);
            Assert.AreEqual(0, match.RunLength, "상대의 차례는 처음부터 센다");
        }

        [Test]
        public void OnlyTheCatScoring_EndsTheTurn()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            match.Balls.Put(1, 0.1, 0.825);

            match.Shoot(PoolBed.Nudge);

            Assert.AreEqual(1, match.ScoreOf(0));
            Assert.IsFalse(match.LastShot.IsAgain);
            Assert.AreEqual(MatchPhase.Seat, match.Phase);
            Assert.AreEqual(0, match.Shooter, "자리는 친 쪽이 고른다");
        }

        [Test]
        public void HittingNothing_EndsTheTurnWithoutAPenalty()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            match.Balls.Put(1, 0.5, 1.2);

            match.Shoot(PoolBed.Nudge);

            Assert.AreEqual(BallSet.None, match.LastShot.FirstHit);
            Assert.AreEqual(0, match.ScoreOf(0) + match.ScoreOf(1));
            Assert.AreEqual(MatchPhase.Seat, match.Phase);
            Assert.Less(match.Balls.Y(BallSet.Cue), 0.41, "흰 공은 멎은 자리에 있다");
        }

        [Test]
        public void CuePotted_ReturnsToTheSpotBeforeTheSeatIsChosen()
        {
            PoolMatch match = PoolBed.Empty(0.4, 0.5);
            match.Balls.Put(1, 0.5, 1.2);

            match.Shoot(PoolBed.Aim(match, 0.015, 0.015, 2.0));

            Assert.AreEqual(CueLoss.Pocket, match.LastShot.CueLoss);
            Assert.IsFalse(match.LastShot.IsAgainLost, "넣은 것이 없으면 어차피 끝날 차례다");
            Assert.AreEqual(MatchPhase.Seat, match.Phase);
            Assert.IsTrue(match.Balls.IsOn(BallSet.Cue));
            Assert.AreEqual(0.5, match.Balls.X(BallSet.Cue));
            Assert.AreEqual(0.363, match.Balls.Y(BallSet.Cue));
        }

        [Test]
        public void CueTappedByARival_EndsTheTurnButKeepsThePot()
        {
            // 맞은 공은 들어가고 흰 공은 그 자리 가까이 선다. 거기가 상대의 앞발 안이다
            const double LongReach = 0.65;
            MatchSetup usual = PoolBed.Setup();
            PoolMatch match = PoolBed.Empty(0.4, 0.4, new MatchSetup(usual.Tuning, usual.Table, usual.Rack, usual.Tuning.PawReach, LongReach));
            match.Arrange(0, PoolBed.FarRight, PoolBed.MidLeft);
            match.Balls.Put(1, 0.2, 0.2);

            match.Shoot(PoolBed.Aim(match, 0.015, 0.015, PotSpeed));

            Assert.AreEqual(1, match.LastShot.Direct);
            Assert.IsTrue(match.LastShot.IsAgainLost);
            Assert.AreEqual(CueLoss.RivalPaw, match.LastShot.CueLoss);
            Assert.AreEqual(1, match.ScoreOf(0));
            Assert.AreEqual(0, match.ScoreOf(1));
            Assert.AreEqual(MatchPhase.Seat, match.Phase);
            Assert.AreEqual(0.363, match.Balls.Y(BallSet.Cue));
        }

        [Test]
        public void CueReturning_ToATakenSpot_ClimbsToTheFirstFreePlace()
        {
            PoolMatch match = PoolBed.Empty(0.4, 0.5);
            match.Balls.Put(1, 0.5, 0.363);

            match.Shoot(PoolBed.Aim(match, 0.015, 0.015, 2.0));

            double y = match.Balls.Y(BallSet.Cue);
            Assert.AreEqual(0.5, match.Balls.X(BallSet.Cue));
            Assert.Greater(y, 0.363 + 0.09);
            Assert.Less(y, 0.363 + 0.09 + 0.02 + 0.002);
        }

        [Test]
        public void ReachingTheTarget_WinsBeforeTheRivalReachesOut()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            match.Arrange(0, PoolBed.MidLeft, PoolBed.MidRight, 4, 4);
            match.Balls.Put(1, 0.1, 0.825);
            match.Balls.Put(2, 0.9, 0.825);

            match.Shoot(PoolBed.Nudge);

            Assert.AreEqual(MatchPhase.Over, match.Phase);
            Assert.AreEqual(0, match.Winner);
            Assert.AreEqual(4, match.ScoreOf(1));
            Assert.IsTrue(match.Balls.IsOn(2));
        }

        [Test]
        public void RivalReachingTheTarget_WinsOnMyShot()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            match.Arrange(0, PoolBed.MidLeft, PoolBed.MidRight, 3, 4);
            match.Balls.Put(1, 0.1, 0.825);
            match.Balls.Put(2, 0.9, 0.825);

            match.Shoot(PoolBed.Nudge);

            Assert.AreEqual(1, match.Winner);
            Assert.AreEqual(4, match.ScoreOf(0));
        }

        [Test]
        public void JellyRack_IsWonWithFour()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4, PoolBed.Setup("Plain", "Jelly"));
            match.Arrange(0, PoolBed.MidLeft, PoolBed.MidRight, 3);
            match.Balls.Put(1, 0.1, 0.825);

            match.Shoot(PoolBed.Nudge);

            Assert.AreEqual(0, match.Winner);
        }

        [Test]
        public void FinishedMatch_TakesNoMoreInput()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            match.Arrange(0, PoolBed.MidLeft, PoolBed.MidRight, 4);
            match.Balls.Put(1, 0.1, 0.825);
            match.Shoot(PoolBed.Nudge);
            ulong before = match.Fingerprint();

            Assert.IsFalse(match.Shoot(PoolBed.Nudge));
            Assert.IsFalse(match.Sit(PoolBed.NearLeft));
            Assert.AreEqual(before, match.Fingerprint());
        }

        [Test]
        public void SeatPending_TakesNoShot()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            match.Balls.Put(1, 0.5, 1.2);
            match.Shoot(PoolBed.Nudge);

            Assert.IsFalse(match.Shoot(PoolBed.Nudge));
            Assert.AreEqual(1, match.ShotCount);
        }

        [Test]
        public void SixtiethShot_GivesTheMatchToTheLeader([Values(0, 1)] int leader)
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            match.Arrange(0, PoolBed.MidLeft, PoolBed.MidRight, leader == 0 ? 2 : 1, leader == 1 ? 2 : 1);

            NudgeToTheEnd(match);

            Assert.AreEqual(60, match.ShotCount);
            Assert.AreEqual(leader, match.Winner);
        }

        [Test]
        public void SixtiethShot_WhenLevel_GoesToTheLastScorer([Values(0, 1)] int scorer)
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            match.Arrange(0, PoolBed.MidLeft, PoolBed.MidRight, scorer == 0 ? 1 : 2, scorer == 1 ? 1 : 2);
            match.Balls.Put(1, scorer == 0 ? 0.1 : 0.9, 0.825);

            NudgeToTheEnd(match);

            Assert.AreEqual(match.ScoreOf(0), match.ScoreOf(1));
            Assert.AreEqual(scorer, match.Winner);
        }

        [Test]
        public void SixtiethShot_WithNothingScored_GoesToTheSideThatDidNotShootIt([Values(0, 1)] int first)
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4);
            match.Arrange(first, PoolBed.MidLeft, PoolBed.MidRight);

            NudgeToTheEnd(match);

            Assert.AreEqual(60, match.ShotCount);
            Assert.AreEqual(0, match.ScoreOf(0) + match.ScoreOf(1));
            Assert.AreEqual(1 - first, match.LastShot.Shooter, "전제: 예순째는 나중에 치기 시작한 쪽의 것이다");
            Assert.AreEqual(first, match.Winner);
        }

        [Test]
        public void WithoutCats_TurnsPassWithoutASeat()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.4, PoolBed.Setup("Plain", "Paw", false));
            match.Balls.Put(1, 0.1, 0.825);

            match.Shoot(PoolBed.Nudge);

            Assert.AreEqual(PoolMatch.NoSeat, match.SeatOf(0));
            Assert.AreEqual(0, match.ScoreOf(0));
            Assert.AreEqual(1, match.Shooter);
            Assert.AreEqual(MatchPhase.Shot, match.Phase);
        }

        // 구석 구멍과 한 줄로 선 공. 자리는 양옆 가운데라 구석은 열려 있다
        private static PoolMatch ReadyToPot()
        {
            PoolMatch match = PoolBed.Empty(0.4, 0.4);
            LineUpAPot(match);
            return match;
        }

        private static void LineUpAPot(PoolMatch match)
        {
            match.Balls.Put(BallSet.Cue, 0.4, 0.4);
            match.Balls.Put(1, 0.2, 0.2);
            match.Balls.Put(9, 0.5, 1.2);
        }

        private static void NudgeToTheEnd(PoolMatch match)
        {
            while (match.Phase != MatchPhase.Over)
            {
                if (match.Phase == MatchPhase.Seat) match.Sit(match.SeatOf(match.Shooter));
                else match.Shoot(PoolBed.Nudge);
            }
        }
    }
}
