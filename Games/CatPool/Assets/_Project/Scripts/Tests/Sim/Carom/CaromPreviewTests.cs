using System;
using NUnit.Framework;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>옆 당구대의 겨눔선 (M2 §5.5): 보여 준 것은 정말 일어난다.</summary>
    public sealed class CaromPreviewTests
    {
        private const double Close = 1e-9;

        [Test]
        public void Compute_OnRandomShots_ShowsWhatTheShotDoes([Values] CaromGame game)
        {
            const int Shots = 3000;
            CaromSetup setup = CaromBed.Setup(game);
            var match = new CaromMatch(setup);
            var record = new CaromRecord(setup);
            var preview = new CaromPreview(setup);
            var random = new PoolRandom(21);
            int hits = 0;
            int seconds = 0;
            for (int i = 0; i < Shots; i++)
            {
                CaromBed.Scatter(match, ref random);
                int cue = CaromBalls.OwnOf(match.Shooter);
                CaromShot shot = CaromBed.AnyShot(ref random, true);
                Assert.AreEqual(match.Balls.X(cue), StartOf(preview, match, shot));
                match.Shoot(shot, record);
                int cushion = 0;
                int first = CaromBalls.None;
                for (int e = 0; e < record.EventCount; e++)
                {
                    ref readonly CaromEvent happened = ref record.EventAt(e);
                    if (happened.Kind == CaromEventKind.Cushion)
                    {
                        if (happened.Ball != cue) continue;
                        if (cushion < preview.CushionCount)
                        {
                            Assert.AreEqual(happened.X, preview.CushionAt(cushion).X, $"샷 {i}");
                            Assert.AreEqual(happened.Worth, preview.CushionAt(cushion).Worth, $"샷 {i}");
                        }

                        cushion++;
                        continue;
                    }

                    if (happened.Ball != cue && happened.Other != cue) continue;
                    int other = happened.Ball == cue ? happened.Other : happened.Ball;
                    if (first == CaromBalls.None)
                    {
                        first = other;
                        if (cushion > setup.Tuning.PreviewCushions)
                        {
                            Assert.AreEqual(CaromBalls.None, preview.Hit, $"샷 {i}");
                            break;
                        }

                        hits++;
                        Assert.AreEqual(other, preview.Hit, $"샷 {i}");
                        Assert.AreEqual(happened.Ball == cue ? happened.X : happened.OtherX, preview.PointX(preview.GhostIndex), $"샷 {i}");
                        Assert.AreEqual(2.0 * setup.Tuning.BallRadius, Length(happened.X - happened.OtherX, happened.Y - happened.OtherY), 1e-6, $"샷 {i}");
                    }
                    else if (other != first)
                    {
                        if (preview.NextHit != CaromBalls.None)
                        {
                            seconds++;
                            Assert.AreEqual(other, preview.NextHit, $"샷 {i}");
                        }

                        break;
                    }
                }

                if (first == CaromBalls.None) Assert.AreEqual(CaromBalls.None, preview.Hit, $"샷 {i}");
                CheckLength(preview, setup.Tuning);
            }

            Assert.Greater(hits, Shots / 10);
            Assert.Greater(seconds, 0);
        }

        [Test]
        public void Compute_StraightOn_ArrowGoesStraight_AndThePathIsShort()
        {
            CaromMatch match = CaromBed.Lay(CaromGame.Three, CaromMatch.NoSeat, CaromMatch.NoSeat, 0.5, 0.3, 0.1, 1.7, 0.5, 0.7);
            var preview = new CaromPreview(match.Setup);

            preview.Compute(match, CaromShot.Toward(0.0, 1.0, 0.5));

            Assert.AreEqual(CaromBed.Red, preview.Hit);
            Assert.AreEqual(0.62, preview.PointY(preview.GhostIndex), Close);
            Assert.AreEqual(0.5, preview.ArrowX, Close);
            Assert.AreEqual(0.7 + match.Setup.Tuning.PreviewArrow, preview.ArrowY, Close);
            Assert.AreEqual(0, preview.CushionCount);
        }

        [Test]
        public void Compute_PastTheThirdCushion_StopsLooking()
        {
            CaromMatch match = CaromBed.Lay(CaromGame.Three, CaromMatch.NoSeat, CaromMatch.NoSeat, 0.3, 0.9, 0.1, 1.7, 0.1, 0.1);
            var preview = new CaromPreview(match.Setup);

            preview.Compute(match, CaromShot.Toward(1.0, 0.0, 1.0));

            Assert.AreEqual(CaromBalls.None, preview.Hit);
            Assert.LessOrEqual(preview.CushionCount, (int)match.Setup.Tuning.PreviewCushions + 1);
            Assert.AreEqual(preview.PointCount - 1, preview.GhostIndex);
        }

        // 첫 공 뒤의 길은 정한 길이를 넘지 않는다
        private static void CheckLength(CaromPreview preview, CaromTuning tuning)
        {
            if (preview.Hit == CaromBalls.None) return;
            double sum = 0.0;
            for (int i = preview.GhostIndex + 1; i < preview.PointCount; i++) sum += Length(preview.PointX(i) - preview.PointX(i - 1), preview.PointY(i) - preview.PointY(i - 1));
            Assert.LessOrEqual(sum, tuning.PreviewAfter + Close);
        }

        private static double StartOf(CaromPreview preview, CaromMatch match, in CaromShot shot)
        {
            preview.Compute(match, shot);
            return preview.PointX(0);
        }

        private static double Length(double x, double y) => Math.Sqrt(x * x + y * y);
    }
}
