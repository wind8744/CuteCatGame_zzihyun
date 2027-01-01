using System;
using System.Threading.Tasks;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Editor
{
    /// <summary>
    /// 첫 샷 찾기 (M1 §7.1): 정면 ±50도를 0.25도씩, 세기 아홉 칸을 떨린 손으로 60번씩 쳐 보고, 위의 열둘을 1500번씩 다시 친다.
    /// 공이 촘촘하면 거의 늘 들어가는 첫 샷이 숨기 쉬워서 (허브 §7) 그림과 수치가 바뀔 때마다 돌린다.
    /// </summary>
    internal static class OpeningSearch
    {
        private const double HalfAngle = 50.0;
        private const double AngleStep = 0.25;
        private const int Powers = 9;
        private const double WeakestShare = 0.2;
        private const int FirstTimes = 60;
        private const int Finalists = 12;
        private const int FinalTimes = 1500;
        private const ulong FinalSeries = 1UL << 40;
        private const int TapTimes = 4000;
        private const ulong TapSeries = 7;

        /// <summary>그 그림에서 가장 좋은 첫 샷과 그것이 바로 들어가고 흰 공이 살 확률 (%).</summary>
        public static OpeningShot Find(MatchSetup setup, Hand hand)
        {
            int angles = (int)Math.Round(2.0 * HalfAngle / AngleStep) + 1;
            var found = new OpeningShot[angles * Powers];
            Parallel.For(0, found.Length, () => new PoolMatch(setup), (i, state, match) =>
            {
                double degrees = i / Powers * AngleStep - HalfAngle;
                double power = WeakestShare + (1.0 - WeakestShare) * (i % Powers) / (Powers - 1);
                found[i] = Try(setup, match, hand, degrees, power, FirstTimes, (ulong)i);
                return match;
            }, match => { });

            // 처음의 60번은 운이 섞였으니 위의 것만 다시 잰다
            Array.Sort(found, (a, b) => a.Percent != b.Percent ? b.Percent.CompareTo(a.Percent) : a.Degrees != b.Degrees ? a.Degrees.CompareTo(b.Degrees) : a.Power.CompareTo(b.Power));
            OpeningShot best = default;
            var trial = new PoolMatch(setup);
            for (int i = 0; i < Finalists; i++)
            {
                OpeningShot again = Try(setup, trial, hand, found[i].Degrees, found[i].Power, FinalTimes, FinalSeries);
                if (again.Percent > best.Percent) best = again;
            }

            return best;
        }

        /// <summary>흰 공에서 가장 가까운 공을 톡 해서 그 한가운데로 쳤을 때 바로 들어갈 확률 (%). 9시의 첫 샷이다 (허브 §7).</summary>
        /// <param name="power">가장 센 샷의 몇 배로 치나.</param>
        public static double TapNearest(MatchSetup setup, Hand hand, double power)
        {
            const double ToDegrees = 180.0 / Math.PI;
            var match = new PoolMatch(setup);
            match.Open(0, 0);
            double away = double.MaxValue;
            double degrees = 0.0;
            for (int ball = 1; ball < match.Balls.Count; ball++)
            {
                double x = match.Balls.X(ball) - match.Balls.X(BallSet.Cue);
                double y = match.Balls.Y(ball) - match.Balls.Y(BallSet.Cue);
                if (x * x + y * y >= away) continue;
                away = x * x + y * y;
                degrees = Math.Atan2(x, y) * ToDegrees;
            }

            return Try(setup, match, hand, degrees, power, TapTimes, TapSeries).Percent;
        }

        /// <summary>한 샷을 판의 흩어짐과 손떨림을 바꿔 가며 times 번 친다. 각도는 정면에서 오른쪽이 양수다.</summary>
        public static OpeningShot Try(MatchSetup setup, PoolMatch match, Hand hand, double degrees, double power, int times, ulong series)
        {
            const ulong SeriesStride = 100003UL;
            const double ToRadians = Math.PI / 180.0;
            PoolRandom random = PoolRandom.Of(series, SeriesStride);
            Shot aimed = Shot.Toward(Math.Sin(degrees * ToRadians), Math.Cos(degrees * ToRadians), power * setup.Tuning.MaxSpeed);
            var preview = new ShotPreview(setup);
            match.Open(0, 0);
            preview.Compute(match, aimed.DirectionX, aimed.DirectionY);
            double x = preview.GhostX - setup.Table.CueX;
            double y = preview.GhostY - setup.Table.CueY;
            double error = hand.AimError(Math.Sqrt(x * x + y * y), setup.Tuning.BallRadius);
            int potted = 0;
            for (int i = 0; i < times; i++)
            {
                match.Open(series * SeriesStride + (ulong)i, 0);
                double sideways = error * random.NextGauss();
                match.Shoot(aimed.Trembled(sideways, hand.Power * random.NextGauss(), setup.Tuning));
                if (match.LastShot.Direct > 0 && match.LastShot.CueLoss == CueLoss.None) potted++;
            }

            return new OpeningShot(degrees, power, 100.0 * potted / times);
        }
    }
}
