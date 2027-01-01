using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using NUnit.Framework;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>회전이 있는 공의 물리 (M2 §3.1, §8 S1).</summary>
    public sealed class CaromRollTests
    {
        private const int Shots = 100000;
        private const int ShotsPerBatch = 1000;
        private const double LongestSeconds = 6.0;
        private const double Close = 1e-7;
        private const double EnergyClose = 1e-12;

        [Test]
        public void HundredThousandShots_NeverPassThroughOverlapGainEnergyOrRollOn()
        {
            CaromSetup[] setups = { CaromBed.Setup(CaromGame.Four), CaromBed.Setup(CaromGame.Three) };
            var faults = new ConcurrentBag<string>();
            Parallel.For(0, Shots / ShotsPerBatch, batch =>
            {
                CaromSetup setup = setups[batch % setups.Length];
                var match = new CaromMatch(setup);
                var roller = new SpinRoller(setup);
                PoolRandom random = PoolRandom.Of(78, (ulong)batch);
                for (int i = 0; i < ShotsPerBatch; i++)
                {
                    CaromBed.Scatter(match, ref random);
                    string fault = Roll(roller, match, CaromBed.AnyShot(ref random, i % 4 != 0));
                    if (fault != null) faults.Add($"묶음 {batch} 샷 {i}: {fault}");
                }
            });

            CollectionAssert.IsEmpty(faults);
        }

        [Test]
        public void CentreShot_HasExactlyNoSideSpin_UntilItTouchesSomething()
        {
            const int Boards = 2000;
            CaromSetup setup = CaromBed.Setup(CaromGame.Four);
            var match = new CaromMatch(setup);
            var record = new CaromRecord(setup);
            var random = new PoolRandom(12);
            for (int i = 0; i < Boards; i++)
            {
                CaromBed.Scatter(match, ref random);
                int cue = CaromBalls.OwnOf(match.Shooter);
                match.Shoot(CaromBed.AnyShot(ref random, false), record);
                double until = record.EventCount > 0 ? record.EventAt(0).Time - setup.TickTime : record.Duration;
                for (int tick = 0; tick * setup.TickTime < until; tick++)
                {
                    record.SpinAt(cue, tick * setup.TickTime, out _, out _, out double side);
                    Assert.AreEqual(0.0, side, $"판 {i} 틱 {tick}");
                }
            }
        }

        [Test]
        public void TipUpAndDown_RunsOnAndComesBack()
        {
            double Goes(double tip)
            {
                CaromMatch match = CaromBed.Lay(CaromGame.Three, CaromMatch.NoSeat, CaromMatch.NoSeat, 0.5, 0.4, 0.1, 1.7, 0.5, 0.7);
                match.Shoot(CaromShot.Toward(0.0, 1.0, 0.6, 0.0, tip));
                return match.Balls.Y(CaromBed.Mine) - 0.62;
            }

            Assert.Less(Goes(-0.7), -0.05, "끌기");
            Assert.Greater(Goes(0.7), Goes(0.0) + 0.05, "밀기");
        }

        [Test]
        public void TipRight_TurnsAgainstTheClock_AndKicksOffTheCushionToTheRight()
        {
            double Comes(double tip, out double side)
            {
                CaromMatch match = CaromBed.Lay(CaromGame.Three, CaromMatch.NoSeat, CaromMatch.NoSeat, 0.5, 1.2, 0.1, 0.1, 0.9, 0.1);
                var record = new CaromRecord(match.Setup);
                match.Shoot(CaromShot.Toward(0.0, 1.0, 0.5, tip), record);
                record.SpinAt(CaromBed.Mine, 0.0, out _, out _, out side);
                return match.Balls.X(CaromBed.Mine);
            }

            Assert.AreEqual(0.5, Comes(0.0, out double none), Close);
            Assert.AreEqual(0.0, none);
            Assert.Greater(Comes(0.8, out double right), 0.55);
            Assert.Greater(right, 0.0);
            Assert.Less(Comes(-0.8, out double left), 0.45);
            Assert.Less(left, 0.0);
        }

        [Test]
        public void Tip_BeyondTheRim_IsTheRim()
        {
            CaromShot shot = CaromShot.Toward(0.0, 3.0, 2.0, 3.0, 4.0);

            Assert.AreEqual(1.0, shot.DirectionY);
            Assert.AreEqual(1.0, shot.Power);
            Assert.AreEqual(0.6, shot.TipX, Close);
            Assert.AreEqual(0.8, shot.TipY, Close);
            Assert.Throws<ArgumentException>(() => CaromShot.Toward(0.0, 0.0, 0.5));
            Assert.Throws<ArgumentException>(() => CaromShot.Toward(1.0, 0.0, 0.5, double.NaN));
        }

        [Test]
        public void Record_EndsWhereTheBallsStopped_AndTheSameWithoutIt()
        {
            const int Boards = 300;
            CaromSetup setup = CaromBed.Setup(CaromGame.Four);
            var match = new CaromMatch(setup);
            var bare = new CaromMatch(setup);
            var record = new CaromRecord(setup);
            var roller = new SpinRoller(setup);
            var random = new PoolRandom(6);
            for (int i = 0; i < Boards; i++)
            {
                CaromBed.Scatter(match, ref random);
                bare.CopyFrom(match);
                CaromShot shot = CaromBed.AnyShot(ref random, true);
                roller.Balls.CopyFrom(match.Balls);
                roller.Strike(match.Shooter, shot, match.HeldBy(1 - match.Shooter), match.SeatOf(match.Shooter));
                roller.Run(null);
                match.Shoot(shot, record);
                bare.Shoot(shot);

                Assert.AreEqual(bare.Fingerprint(), match.Fingerprint());
                Assert.LessOrEqual(match.LastShot.DecidedAt, record.Duration + Close);
                for (int ball = 0; ball < setup.BallCount; ball++)
                {
                    record.PositionAt(ball, record.Duration, out double x, out double y);
                    record.SpinAt(ball, record.Duration, out double spinX, out double spinY, out double spinZ);
                    Assert.AreEqual(roller.Balls.X(ball), x);
                    Assert.AreEqual(roller.Balls.Y(ball), y);
                    Assert.AreEqual(0.0, Math.Abs(spinX) + Math.Abs(spinY) + Math.Abs(spinZ));
                }
            }
        }

        // 끝까지 굴리고 처음 본 잘못을 준다. 없으면 null 이다
        private static string Roll(SpinRoller roller, CaromMatch match, in CaromShot shot)
        {
            CaromSetup setup = match.Setup;
            roller.Balls.CopyFrom(match.Balls);
            roller.Strike(match.Shooter, shot, match.HeldBy(1 - match.Shooter), match.SeatOf(match.Shooter));
            double energy = EnergyOf(roller);
            int ticks = 0;
            while (roller.Step(ticks + 1, null))
            {
                ticks++;
                if (ticks * setup.TickTime > LongestSeconds) return "안 멎는다";
                double now = EnergyOf(roller);
                if (now > energy + EnergyClose) return $"틱 {ticks}: 에너지가 {energy} 에서 {now} 로 늘었다";
                energy = now;
                string fault = FindFault(roller.Balls, setup);
                if (fault != null) return $"틱 {ticks}: {fault}";
            }

            return ticks < setup.MaxTicks ? null : "가장 긴 틱보다 오래 굴렀다";
        }

        private static string FindFault(CaromBalls balls, CaromSetup setup)
        {
            double radius = setup.Tuning.BallRadius;
            double low = radius - Close;
            for (int i = 0; i < balls.Count; i++)
            {
                double x = balls.X(i);
                double y = balls.Y(i);
                if (!(x >= low && x <= setup.Table.Width - low && y >= low && y <= setup.Table.Length - low)) return $"공 {i} 이 쿠션을 뚫었다";
                for (int j = i + 1; j < balls.Count; j++)
                {
                    double dx = x - balls.X(j);
                    double dy = y - balls.Y(j);
                    if (Math.Sqrt(dx * dx + dy * dy) < 2.0 * radius - Close) return $"공 {i} 과 {j} 이 겹쳤다";
                }
            }

            return null;
        }

        private static double EnergyOf(SpinRoller roller)
        {
            double sum = 0.0;
            for (int i = 0; i < roller.Balls.Count; i++) sum += roller.EnergyOf(i);
            return sum;
        }
    }
}
