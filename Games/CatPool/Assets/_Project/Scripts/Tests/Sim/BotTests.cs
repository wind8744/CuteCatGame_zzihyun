using System;
using System.Diagnostics;
using System.Threading.Tasks;
using NUnit.Framework;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>봇의 약속 (허브 §6.4 눈길, §8.1 버릇, M1 §7.1).</summary>
    public sealed class BotTests
    {
        private const ulong Seed = 21;

        [Test]
        public void Look_OnEverySeat_IsTheShotTheRivalReallyChooses([ValueSource(typeof(PoolBed), nameof(PoolBed.RivalNames))] string name)
        {
            Rival rival = PoolBed.Rival(name);
            MatchSetup setup = PoolBed.Setup(rival);
            var me = new PoolBot(setup, BotStyle.Sight(), PoolBed.NormalHand);
            var bot = new PoolBot(setup, rival.Style, PoolBed.NormalHand.Times(rival.HandScale));
            var other = new PoolBot(setup, rival.Style, PoolBed.NormalHand.Times(rival.HandScale));
            var match = new PoolMatch(setup);
            var seated = new PoolMatch(setup);
            int looks = 0;
            for (ulong seed = 0; seed < 3; seed++)
            {
                match.Open(seed, 0);
                while (match.Phase != MatchPhase.Over)
                {
                    PoolBot shooter = match.Shooter == 0 ? me : bot;
                    if (match.Phase == MatchPhase.Shot)
                    {
                        match.Shoot(shooter.Tremble(match, shooter.ChooseShot(match)));
                        continue;
                    }

                    for (int pocket = 0; match.Shooter == 0 && pocket < setup.Table.PocketCount; pocket++)
                    {
                        if (!match.CanSit(pocket)) continue;
                        BotShot look = bot.LookIfSeated(match, pocket);
                        seated.CopyFrom(match);
                        seated.Sit(pocket);
                        AssertSame(look, other.ChooseShot(seated));
                        looks++;
                    }

                    match.Sit(shooter.ChooseSeat(match));
                }
            }

            Assert.Greater(looks, 5);
        }

        [Test]
        public void ChosenShot_OfEveryRival_ReallyHitsTheBallItForetells([ValueSource(typeof(PoolBed), nameof(PoolBed.RivalNames))] string name)
        {
            // 떨지 않은 손으로 치면 처음 맞는 공이 예고한 공이다 (허브 §6.4)
            Rival rival = PoolBed.Rival(name);
            MatchSetup setup = PoolBed.Setup(rival);
            var me = new PoolBot(setup, BotStyle.Sight(), PoolBed.NormalHand);
            var bot = new PoolBot(setup, rival.Style, PoolBed.NormalHand.Times(rival.HandScale));
            var match = new PoolMatch(setup);
            var straight = new PoolMatch(setup);
            int shots = 0;
            int matches = rival.Style.IsPlanner ? 12 : 60;
            for (int i = 0; i < matches; i++)
            {
                match.Open((ulong)i, i % PoolMatch.Sides);
                while (match.Phase != MatchPhase.Over)
                {
                    PoolBot shooter = match.Shooter == 0 ? me : bot;
                    if (match.Phase == MatchPhase.Seat)
                    {
                        match.Sit(shooter.ChooseSeat(match));
                        continue;
                    }

                    BotShot chosen = shooter.ChooseShot(match);
                    straight.CopyFrom(match);
                    straight.Shoot(chosen.Shot);
                    Assert.AreEqual(chosen.Ball, straight.LastShot.FirstHit, $"씨앗 {i}, 샷 {match.ShotCount}, {chosen.Kind}");
                    if (match.Shooter == 1) shots++;
                    match.Shoot(shooter.Tremble(match, chosen));
                }
            }

            Assert.Greater(shots, matches);
        }

        [Test]
        public void Thinking_OnAnotherThread_GivesTheSameAnswer()
        {
            MatchSetup setup = PoolBed.Setup();
            var match = new PoolMatch(setup);
            match.Open(Seed, 0);
            var here = new PoolBot(setup, BotStyle.Planner(), PoolBed.NormalHand);
            var there = new PoolBot(setup, BotStyle.Planner(), PoolBed.NormalHand);
            var copy = new PoolMatch(setup);
            copy.CopyFrom(match);

            BotShot answer = Task.Run(() => there.ChooseShot(copy)).Result;

            AssertSame(here.ChooseShot(match), answer);
        }

        [Test]
        public void Thinking_LeavesTheMatchAlone([Values] bool isPlanner)
        {
            PoolMatch match = SeatPending(out MatchSetup setup);
            var bot = new PoolBot(setup, isPlanner ? BotStyle.Planner() : BotStyle.Sight(), PoolBed.NormalHand);
            ulong before = match.Fingerprint();

            bot.LookIfSeated(match, match.SeatOf(match.Shooter));
            int seat = bot.ChooseSeat(match);

            Assert.AreEqual(before, match.Fingerprint());
            Assert.IsTrue(match.CanSit(seat));
        }

        [Test]
        public void Bot_CannotChooseASeatBeforeShooting()
        {
            var match = new PoolMatch(PoolBed.Setup());
            var bot = new PoolBot(match.Setup, BotStyle.Planner(), PoolBed.NormalHand);

            Assert.Throws<InvalidOperationException>(() => bot.ChooseSeat(match));
        }

        [Test]
        public void EveryHabit_ChoosesASeatItMayTake([Values] SeatHabit habit)
        {
            MatchSetup setup = PoolBed.Setup("MouseHole", "Face");
            var match = new PoolMatch(setup);
            var bot = new PoolBot(setup, BotStyle.Sight(habit), PoolBed.NormalHand);
            for (ulong seed = 0; seed < 4; seed++)
            {
                match.Open(seed, 0);
                while (match.Phase != MatchPhase.Over)
                {
                    if (match.Phase == MatchPhase.Seat) Assert.IsTrue(match.Sit(bot.ChooseSeat(match)));
                    else match.Shoot(bot.Tremble(match, bot.ChooseShot(match)));
                }
            }
        }

        [Test]
        public void Stay_NeverMoves()
        {
            Assert.AreEqual(PoolBed.MidLeft, SeatOf(SeatHabit.Stay, match => match.Balls.Put(1, 0.1, 0.1)));
        }

        [Test]
        public void Clockwise_TakesTheNextPocketAndStepsOverTheRival([Values(PoolBed.MidLeft, PoolBed.FarRight, PoolBed.NearRight)] int seat)
        {
            int next = SeatOf(SeatHabit.Clockwise, match => match.Arrange(0, seat, PoolBed.MidRight));

            Assert.AreEqual(seat == PoolBed.MidLeft ? PoolBed.FarLeft : seat == PoolBed.FarRight ? PoolBed.NearRight : PoolBed.NearLeft, next);
        }

        [Test]
        public void ReachOnly_MovesToTheBallNearestAPocket_OtherwiseStays([Values] bool hasBall)
        {
            int seat = SeatOf(SeatHabit.ReachOnly, match =>
            {
                match.Balls.Put(1, 0.5, 1.2);
                if (!hasBall) return;
                match.Balls.Put(2, 0.2, 1.6);
                match.Balls.Put(3, 0.9, 1.6);
            });

            Assert.AreEqual(hasBall ? PoolBed.FarRight : PoolBed.MidLeft, seat);
        }

        [Test]
        public void ReachOnly_LeavesAPocketWhoseNearestBallIsTheCue()
        {
            int seat = SeatOf(SeatHabit.ReachOnly, match =>
            {
                match.Balls.Put(BallSet.Cue, 0.1, 0.1);
                match.Balls.Put(1, 0.2, 0.15);
            });

            Assert.AreEqual(PoolBed.MidLeft, seat);
        }

        [Test]
        public void Block_TakesThePocketTheRivalWouldPotInto()
        {
            Assert.AreEqual(PoolBed.NearRight, SeatOf(SeatHabit.Block, match =>
            {
                match.Balls.Put(BallSet.Cue, 0.5, 0.5);
                match.Balls.Put(1, 0.75, 0.25);
            }));
        }

        [Test]
        public void ReachOrBlock_PrefersABallInReach()
        {
            Assert.AreEqual(PoolBed.FarLeft, SeatOf(SeatHabit.ReachOrBlock, match =>
            {
                match.Balls.Put(BallSet.Cue, 0.5, 0.5);
                match.Balls.Put(1, 0.75, 0.25);
                match.Balls.Put(2, 0.15, 1.55);
            }));
        }

        [Test]
        public void SightBot_WithAStraightPot_TakesIt()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.5);
            match.Balls.Put(1, 0.75, 0.25);

            BotShot shot = new PoolBot(match.Setup, BotStyle.Sight(), PoolBed.NormalHand).ChooseShot(match);

            Assert.AreEqual(ShotKind.Direct, shot.Kind);
            Assert.AreEqual(1, shot.Ball);
            Assert.AreEqual(PoolBed.NearRight, shot.Pocket);
        }

        [Test]
        public void SightBot_WithTheRivalOnThatPocket_LooksElsewhere()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.5);
            match.Arrange(0, PoolBed.MidLeft, PoolBed.NearRight);
            match.Balls.Put(1, 0.75, 0.25);

            BotShot shot = new PoolBot(match.Setup, BotStyle.Sight(), PoolBed.NormalHand).ChooseShot(match);

            Assert.AreNotEqual(PoolBed.NearRight, shot.Pocket);
        }

        [Test]
        public void SightBot_WithNoLine_HitsTheNearestBall()
        {
            // 먼 난간에 붙은 공은 아래에서 쳐서는 거의 직각으로 잘라야 어느 구멍으로든 간다
            PoolMatch match = PoolBed.Empty(0.5, 0.5);
            match.Balls.Put(1, 0.58, 1.6);
            match.Balls.Put(2, 0.5, 1.55);

            BotShot shot = new PoolBot(match.Setup, BotStyle.Sight(), PoolBed.NormalHand).ChooseShot(match);

            Assert.AreEqual(ShotKind.Blind, shot.Kind);
            Assert.AreEqual(2, shot.Ball);
            Assert.AreEqual(1.0, shot.Shot.DirectionY, 1e-9);
            Assert.GreaterOrEqual(shot.Shot.Speed, 3.0 * 0.35);
            Assert.LessOrEqual(shot.Shot.Speed, 3.0 * 0.75);
        }

        [Test]
        public void ShotHabits_KeepToTheirShots([Values] bool isPlanner, [Values(ShotHabit.DirectOnly, ShotHabit.CatchOnly)] ShotHabit habit)
        {
            ShotKind forbidden = habit == ShotHabit.DirectOnly ? ShotKind.Catch : ShotKind.Direct;
            var style = new BotStyle { IsPlanner = isPlanner, Shots = habit };
            var match = new PoolMatch(PoolBed.Setup());
            var bot = new PoolBot(match.Setup, style, PoolBed.NormalHand);
            match.Open(Seed, 0);
            while (match.Phase != MatchPhase.Over)
            {
                if (match.Phase == MatchPhase.Seat)
                {
                    match.Sit(bot.ChooseSeat(match));
                    continue;
                }

                BotShot shot = bot.ChooseShot(match);
                Assert.AreNotEqual(forbidden, shot.Kind);
                match.Shoot(bot.Tremble(match, shot));
            }
        }

        [Test]
        public void SightBot_OnTheLastShotOfTheTurn_TurnsSomePotsIntoCatchesAndNeverTheOtherWay()
        {
            // 한 번 더가 없으면 바로 넣기의 덤도 없다. 다른 것은 같은 판에서 한도뿐이다.
            MatchSetup usual = PoolBed.Setup();
            PoolTuning tuning = PoolBed.Tuning;
            tuning.TurnShotLimit = 1;
            var last = new MatchSetup(tuning, usual.Table, usual.Rack, tuning.PawReach, tuning.PawReach);
            var match = new PoolMatch(usual);
            var bot = new PoolBot(usual, BotStyle.Sight(), PoolBed.NormalHand);
            var lastMatch = new PoolMatch(last);
            var lastBot = new PoolBot(last, BotStyle.Sight(), PoolBed.NormalHand);
            int turned = 0;
            for (ulong seed = 0; seed < 300; seed++)
            {
                var random = new PoolRandom(seed + 1);
                var sameRandom = new PoolRandom(seed + 1);
                ScatteredBoard.Lay(match, ref random);
                ScatteredBoard.Lay(lastMatch, ref sameRandom);
                Assert.IsFalse(match.IsLastOfTurn);
                Assert.IsTrue(lastMatch.IsLastOfTurn);
                BotShot chosen = bot.ChooseShot(match);
                BotShot lastChosen = lastBot.ChooseShot(lastMatch);
                if (chosen.Kind == lastChosen.Kind) continue;
                Assert.AreEqual(ShotKind.Direct, chosen.Kind);
                Assert.AreEqual(ShotKind.Catch, lastChosen.Kind);
                turned++;
            }

            Assert.Greater(turned, 5);
        }

        [Test]
        public void SlowestShare_KeepsEveryShotHard()
        {
            var match = new PoolMatch(PoolBed.Setup());
            var bot = new PoolBot(match.Setup, new BotStyle { SlowestShare = 0.5 }, PoolBed.NormalHand);
            for (ulong seed = 0; seed < 50; seed++)
            {
                match.Open(seed, 0);
                Assert.GreaterOrEqual(bot.ChooseShot(match).Shot.Speed, 1.5);
            }
        }

        [Test]
        public void Tremble_SpreadsAsFarAsTheHand()
        {
            const int Times = 4000;
            PoolMatch match = PoolBed.Empty(0.5, 0.5);
            match.Balls.Put(1, 0.75, 0.25);
            Hand hand = PoolBed.NormalHand;
            var bot = new PoolBot(match.Setup, BotStyle.Sight(), hand);
            BotShot chosen = bot.ChooseShot(match);
            Assert.Less(chosen.Shot.Speed, 2.0, "가장 센 샷에 걸리면 오차가 잘린다");
            double aim = 0.0;
            double power = 0.0;
            for (int i = 0; i < Times; i++)
            {
                match.Open((ulong)i, 0);
                Shot shot = bot.Tremble(match, chosen);
                double sin = chosen.Shot.DirectionX * shot.DirectionY - chosen.Shot.DirectionY * shot.DirectionX;
                aim += sin * sin;
                double error = shot.Speed / chosen.Shot.Speed - 1.0;
                power += error * error;
            }

            double expected = hand.AimError(chosen.CueDistance, match.Setup.Tuning.BallRadius);
            Assert.AreEqual(expected, Math.Sqrt(aim / Times), expected * 0.05);
            Assert.AreEqual(hand.Power, Math.Sqrt(power / Times), hand.Power * 0.05);
        }

        [Test]
        public void AimError_GrowsAsTheFirstBallComesCloser()
        {
            var hand = new Hand(0.3, 3.0, 0.08);

            // sqrt(0.3² + (3 × 0.09 / 0.45)²) 도
            Assert.AreEqual(Math.Sqrt(0.09 + 0.36) * Math.PI / 180.0, hand.AimError(0.45, 0.045), 1e-12);
            Assert.AreEqual(hand.AimError(0.09, 0.045), hand.AimError(0.01, 0.045));
            Assert.AreEqual(2.0 * hand.AimError(0.45, 0.045), hand.Times(2.0).AimError(0.45, 0.045), 1e-12);
        }

        [Test]
        public void Erf_MatchesTheTable()
        {
            Assert.AreEqual(0.0, Sight.Erf(0.0), 1e-9);
            Assert.AreEqual(0.5204998778, Sight.Erf(0.5), 5e-7);
            Assert.AreEqual(0.8427007929, Sight.Erf(1.0), 5e-7);
            Assert.AreEqual(0.9953222650, Sight.Erf(2.0), 5e-7);
            Assert.AreEqual(1.0, Sight.Erf(50.0), 1e-9);
        }

        [Test]
        public void Planner_ThinksWithinThirtyMilliseconds()
        {
            const int Times = 9;
            const double Budget = 30.0;
            PoolMatch match = SeatPending(out MatchSetup setup);
            var opening = new PoolMatch(setup);
            var bot = new PoolBot(setup, BotStyle.Planner(), PoolBed.NormalHand);

            Assert.Less(LeastMillis(Times, () => bot.ChooseShot(opening)), Budget, "샷");
            Assert.Less(LeastMillis(Times, () => bot.ChooseSeat(match)), Budget, "자리");
        }

        // 다른 일이 끼어든 때를 빼려고 가장 빠른 것을 본다. 기계가 바쁘다고 깨지는 시험은 아무도 안 믿는다.
        private static double LeastMillis(int times, Action work)
        {
            work();
            double least = double.PositiveInfinity;
            for (int i = 0; i < times; i++)
            {
                Stopwatch watch = Stopwatch.StartNew();
                work();
                least = Math.Min(least, watch.Elapsed.TotalMilliseconds);
            }

            TestContext.WriteLine($"가장 빠른 {least:F1} ms");
            return least;
        }

        private static PoolMatch SeatPending(out MatchSetup setup)
        {
            setup = PoolBed.Setup();
            var match = new PoolMatch(setup);
            match.Open(Seed, 0);
            match.Shoot(PoolBed.Nudge);
            return match;
        }

        // 0번 편이 자리를 고를 때, 공을 lay 대로 놓은 판에서 그 버릇이 고르는 구멍
        private static int SeatOf(SeatHabit habit, Action<PoolMatch> lay)
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.5);
            match.Shoot(PoolBed.Nudge);
            lay(match);
            return new PoolBot(match.Setup, BotStyle.Sight(habit), PoolBed.NormalHand).ChooseSeat(match);
        }

        private static void AssertSame(in BotShot expected, in BotShot actual)
        {
            Assert.AreEqual(expected.Kind, actual.Kind);
            Assert.AreEqual(expected.Ball, actual.Ball);
            Assert.AreEqual(expected.Pocket, actual.Pocket);
            Assert.AreEqual(expected.Shot.DirectionX, actual.Shot.DirectionX);
            Assert.AreEqual(expected.Shot.DirectionY, actual.Shot.DirectionY);
            Assert.AreEqual(expected.Shot.Speed, actual.Shot.Speed);
        }
    }
}
