using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>같은 입력은 같은 판이고, 구르는 동안과 겨누는 동안 할당하지 않는다 (허브 §17). 저장해 둔 지문은 PoolStampTests 가 본다.</summary>
    public sealed class DeterminismTests
    {
        [Test]
        public void Open_SameSeed_SameMatch_OtherSeed_OtherMatch()
        {
            MatchSetup setup = PoolBed.Setup();
            var match = new PoolMatch(setup);
            var again = new PoolMatch(setup);
            match.Open(9, 0);
            again.Open(9, 0);
            Assert.AreEqual(match.Fingerprint(), again.Fingerprint());

            again.Open(10, 0);

            Assert.AreNotEqual(match.Balls.X(1), again.Balls.X(1));
        }

        [Test]
        public void Shoot_WithOrWithoutARecord_EndsTheSame()
        {
            MatchSetup setup = PoolBed.Setup();
            var match = new PoolMatch(setup);
            var recorded = new PoolMatch(setup);
            var record = new ShotRecord(setup);
            var random = new PoolRandom(3);
            for (int i = 0; i < 200; i++)
            {
                ScatteredBoard.Lay(match, ref random);
                recorded.CopyFrom(match);
                Shot shot = ScatteredBoard.AnyShot(ref random, 2.5);

                match.Shoot(shot);
                recorded.Shoot(shot, record);

                Assert.AreEqual(match.Fingerprint(), recorded.Fingerprint());
            }
        }

        [Test]
        public void Record_EndsWhereTheBallsStopped()
        {
            var match = new PoolMatch(PoolBed.Setup());
            var record = new ShotRecord(match.Setup);

            match.Shoot(Shot.Toward(0.1, 1.0, 3.0), record);

            for (int ball = 0; ball < match.Balls.Count; ball++)
            {
                if (!match.Balls.IsOn(ball) || (ball == BallSet.Cue && match.LastShot.CueLoss != CueLoss.None)) continue;
                record.PositionAt(ball, record.Duration, out double x, out double y);
                Assert.AreEqual(match.Balls.X(ball), x);
                Assert.AreEqual(match.Balls.Y(ball), y);
                Assert.IsTrue(record.IsRolling(ball, record.Duration));
            }
        }

        [Test]
        public void Shoot_RecordAndPreview_DoNotAllocate()
        {
            MatchSetup setup = PoolBed.Setup("TwoNaps", "Yarn");
            var match = new PoolMatch(setup);
            var record = new ShotRecord(setup);
            var preview = new ShotPreview(setup);
            TestDelegate play = () =>
            {
                match.Open(4, 0);
                for (int i = 0; i < 20; i++)
                {
                    preview.Compute(match, i - 10.0, 7.0);
                    match.Shoot(Shot.Toward(i - 10.0, 7.0, 3.0), record);
                    match.Sit(match.SeatOf(match.Shooter));
                    match.Fingerprint();
                }
            };
            play();

            Assert.That(play, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Bots_Thinking_DoNotAllocate([Values] bool isPlanner)
        {
            MatchSetup setup = PoolBed.Setup();
            var match = new PoolMatch(setup);
            var bot = new PoolBot(setup, isPlanner ? BotStyle.Planner() : BotStyle.Sight(), PoolBed.NormalHand);
            TestDelegate play = () =>
            {
                match.Open(4, 0);
                for (int i = 0; i < 4 && match.Phase != MatchPhase.Over; i++)
                {
                    if (match.Phase == MatchPhase.Seat) match.Sit(bot.ChooseSeat(match));
                    else match.Shoot(bot.Tremble(match, bot.ChooseShot(match)));
                }
            };
            play();

            Assert.That(play, Is.Not.AllocatingGCMemory());
        }
    }
}
