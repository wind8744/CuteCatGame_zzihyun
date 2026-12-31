using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using NUnit.Framework;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>아무 판에서 아무 샷이나 쳐도 물리가 무너지지 않는다 (허브 §18.1).</summary>
    public sealed class RandomShotTests
    {
        private const int Shots = 100000;
        private const int ShotsPerBatch = 1000;
        private const double LongestSeconds = 5.0;
        private const double Close = 1e-7;

        [Test]
        public void HundredThousandShots_NeverPassThroughOverlapGainEnergyOrRollOn()
        {
            MatchSetup[] setups = { PoolBed.Setup("Plain"), PoolBed.Setup("TwoNaps"), PoolBed.Setup("MouseHole") };
            var faults = new ConcurrentBag<string>();
            Parallel.For(0, Shots / ShotsPerBatch, batch =>
            {
                MatchSetup setup = setups[batch % setups.Length];
                var match = new PoolMatch(setup);
                var roller = new Roller(setup);
                var watch = new ShotWatch(setup);
                PoolRandom random = PoolRandom.Of(77, (ulong)batch);
                for (int i = 0; i < ShotsPerBatch; i++)
                {
                    ScatteredBoard.Lay(match, ref random);
                    Shot shot = ScatteredBoard.AnyShot(ref random, setup.Tuning.MaxSpeed * (1.0 - random.Next()) + setup.Tuning.MinSpeed);
                    string fault = watch.Roll(roller, match, shot);
                    if (fault != null) faults.Add($"묶음 {batch} 샷 {i}: {fault}");
                }
            });

            CollectionAssert.IsEmpty(faults);
        }

        [Test]
        public void Mirrored_ShotHappensInTheMirror()
        {
            // 셋 넘게 부딪히면 마지막 자리의 차이가 커져서 거기까지만 견준다
            const int Hits = 3;
            const int Boards = 3000;
            MatchSetup setup = PoolBed.Setup();
            var match = new PoolMatch(setup);
            var mirrored = new PoolMatch(setup);
            var record = new ShotRecord(setup);
            var mirror = new ShotRecord(setup);
            var random = new PoolRandom(5);
            int compared = 0;
            for (int i = 0; i < Boards; i++)
            {
                ScatteredBoard.Lay(match, ref random);
                mirrored.CopyFrom(match);
                mirrored.Arrange(0, Opposite(match.SeatOf(0)), Opposite(match.SeatOf(1)));
                for (int ball = 0; ball < match.Balls.Count; ball++)
                {
                    if (match.Balls.IsOn(ball)) mirrored.Balls.Put(ball, setup.Table.Width - match.Balls.X(ball), match.Balls.Y(ball));
                }

                Shot shot = ScatteredBoard.AnyShot(ref random, setup.Tuning.MaxSpeed);
                match.Shoot(shot, record);
                mirrored.Shoot(Shot.Toward(-shot.DirectionX, shot.DirectionY, shot.Speed), mirror);

                for (int e = 0; e < Math.Min(Hits, record.EventCount); e++)
                {
                    ShotEvent real = record.EventAt(e);
                    ShotEvent other = mirror.EventAt(e);
                    Assert.AreEqual(real.Kind, other.Kind, $"판 {i} 사건 {e}");
                    Assert.AreEqual(real.Ball, other.Ball, $"판 {i} 사건 {e}");
                    bool isPocket = real.Kind == ShotEventKind.Cat || real.Kind == ShotEventKind.Pocketed || real.Kind == ShotEventKind.Tapped;
                    Assert.AreEqual(isPocket ? Opposite(real.Other) : real.Other, other.Other, $"판 {i} 사건 {e}");
                    Assert.AreEqual(setup.Table.Width - real.X, other.X, 1e-6, $"판 {i} 사건 {e}");
                    Assert.AreEqual(real.Y, other.Y, 1e-6, $"판 {i} 사건 {e}");
                    compared++;
                }
            }

            Assert.Greater(compared, Boards * 2);
        }

        // 보통 대의 구멍 여섯은 왼아래부터 시계 방향이라 좌우 짝의 번호를 더하면 5다
        private static int Opposite(int pocket) => PoolBed.NearRight - pocket;

        /// <summary>한 샷을 틱마다 지켜본다.</summary>
        private sealed class ShotWatch
        {
            private readonly MatchSetup _setup;
            private readonly double[] _x;
            private readonly double[] _y;
            private readonly bool[] _on;

            public ShotWatch(MatchSetup setup)
            {
                _setup = setup;
                _x = new double[setup.BallCount];
                _y = new double[setup.BallCount];
                _on = new bool[setup.BallCount];
            }

            /// <summary>끝까지 굴리고 처음 본 잘못을 준다. 없으면 null 이다.</summary>
            public string Roll(Roller roller, PoolMatch match, in Shot shot)
            {
                roller.Balls.CopyFrom(match.Balls);
                roller.Strike(shot, match.SeatOf(0), match.SeatOf(1));
                double energy = EnergyOf(roller);
                int ticks = 0;
                Keep(roller.Balls);
                while (roller.Step(ticks + 1, null))
                {
                    ticks++;
                    if (ticks * _setup.TickTime > LongestSeconds) return "안 멎는다";
                    double now = EnergyOf(roller);
                    if (now > energy) return $"틱 {ticks}: 에너지가 {energy} 에서 {now} 로 늘었다";
                    energy = now;
                    string fault = FindFault(roller.Balls, match);
                    if (fault != null) return $"틱 {ticks}: {fault}";
                    Keep(roller.Balls);
                }

                return ticks <= _setup.MaxTicks ? null : "가장 긴 틱보다 오래 굴렀다";
            }

            private string FindFault(BallSet balls, PoolMatch match)
            {
                PoolTable table = _setup.Table;
                double radius = _setup.Tuning.BallRadius;
                for (int i = 0; i < balls.Count; i++)
                {
                    if (!balls.IsOn(i)) continue;
                    double x = balls.X(i);
                    double y = balls.Y(i);
                    if (x < radius - Close || x > table.Width - radius + Close || y < radius - Close || y > table.Length - radius + Close) return $"공 {i} 이 쿠션을 뚫었다";
                    for (int j = i + 1; j < balls.Count; j++)
                    {
                        if (balls.IsOn(j) && Distance(x - balls.X(j), y - balls.Y(j)) < 2.0 * radius - Close) return $"공 {i} 과 {j} 이 겹쳤다";
                    }

                    for (int p = 0; p < table.PocketCount; p++)
                    {
                        Pocket pocket = table.PocketAt(p);
                        bool isSeated = p == match.SeatOf(0) || p == match.SeatOf(1);
                        double after = Distance(x - pocket.X, y - pocket.Y);
                        if (!isSeated && after < pocket.Radius - Close) return $"공 {i} 이 열린 구멍 {p} 위에 떠 있다";
                        if (isSeated && IsDeeper(i, after, pocket.X, pocket.Y, _setup.Tuning.CatRadius + radius)) return $"공 {i} 이 구멍 {p} 의 고양이를 뚫었다";
                    }

                    for (int s = 0; s < table.SleeperCount; s++)
                    {
                        SoftBody sleeper = table.SleeperAt(s);
                        if (Distance(x - sleeper.X, y - sleeper.Y) < sleeper.Radius + radius - Close) return $"공 {i} 이 자는 고양이를 뚫었다";
                    }
                }

                return null;
            }

            // 겹친 채 앉은 고양이에게서는 멀어지기만 한다
            private bool IsDeeper(int ball, double after, double x, double y, double touching)
            {
                return _on[ball] && after < Math.Min(touching, Distance(_x[ball] - x, _y[ball] - y)) - Close;
            }

            private void Keep(BallSet balls)
            {
                for (int i = 0; i < balls.Count; i++)
                {
                    _on[i] = balls.IsOn(i);
                    _x[i] = balls.X(i);
                    _y[i] = balls.Y(i);
                }
            }

            private static double EnergyOf(Roller roller)
            {
                double sum = 0.0;
                for (int i = 0; i < roller.Balls.Count; i++) sum += roller.SpeedOf(i) * roller.SpeedOf(i);
                return sum;
            }

            private static double Distance(double x, double y) => Math.Sqrt(x * x + y * y);
        }
    }
}
