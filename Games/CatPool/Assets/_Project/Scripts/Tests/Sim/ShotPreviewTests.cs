using System;
using NUnit.Framework;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>겨눔선 (허브 §6.4).</summary>
    public sealed class ShotPreviewTests
    {
        private const double Close = 1e-9;

        [Test]
        public void Compute_OnRandomShots_FirstHitIsWhatTheShotHits([Values("Plain", "TwoNaps", "MouseHole")] string table)
        {
            const int Shots = 3000;
            MatchSetup setup = PoolBed.Setup(table, "Face");
            var match = new PoolMatch(setup);
            var record = new ShotRecord(setup);
            var preview = new ShotPreview(setup);
            var random = new PoolRandom(11);
            for (int i = 0; i < Shots; i++)
            {
                ScatteredBoard.Lay(match, ref random);
                Shot shot = ScatteredBoard.AnyShot(ref random, setup.Tuning.MaxSpeed);
                preview.Compute(match, shot.DirectionX, shot.DirectionY);
                match.Shoot(shot, record);

                if (preview.Hit == ShotEventKind.Ball)
                {
                    // 살짝 스친 공은 소리 없는 사건이라 기록에는 없을 수 있다
                    Assert.AreEqual(preview.HitIndex, match.LastShot.FirstHit, $"샷 {i}");
                    ShotEvent hit = FirstOf(record, preview.HitIndex);
                    if (hit.Kind != ShotEventKind.Ball || hit.Ball != BallSet.Cue) continue;
                    Assert.AreEqual(preview.GhostX, hit.X, Close, $"샷 {i}");
                    Assert.AreEqual(preview.GhostY, hit.Y, Close, $"샷 {i}");
                    continue;
                }

                ShotEvent first = record.EventAt(0);
                Assert.AreEqual(preview.Hit, first.Kind, $"샷 {i}");
                if (first.Kind != ShotEventKind.Cushion) Assert.AreEqual(preview.HitIndex, first.Other, $"샷 {i}");
                Assert.AreEqual(preview.GhostX, first.X, Close, $"샷 {i}");
                Assert.AreEqual(preview.GhostY, first.Y, Close, $"샷 {i}");
            }
        }

        [Test]
        public void Compute_SplitDirections_AreThoseOfTheRealShot()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.3);
            match.Balls.Put(1, 0.53, 0.6);
            var preview = new ShotPreview(match.Setup);
            var record = new ShotRecord(match.Setup);
            preview.Compute(match, 0.0, 1.0);

            match.Shoot(Shot.Toward(0.0, 1.0, 1.0), record);

            double soon = record.EventAt(0).Time + 0.1;
            record.PositionAt(1, soon, out double objectX, out double objectY);
            record.PositionAt(BallSet.Cue, soon, out double cueX, out double cueY);
            AssertSameWay(objectX - 0.53, objectY - 0.6, preview.ObjectEndX - 0.53, preview.ObjectEndY - 0.6);
            AssertSameWay(cueX - preview.GhostX, cueY - preview.GhostY, preview.CueEndX - preview.GhostX, preview.CueEndY - preview.GhostY);
        }

        [Test]
        public void Compute_OnABall_SharesTheShortLengthByTheirSpeeds()
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.3);
            match.Balls.Put(1, 0.53, 0.6);
            var preview = new ShotPreview(match.Setup);

            preview.Compute(match, 0.0, 1.0);

            double objectRun = Length(preview.ObjectEndX - 0.53, preview.ObjectEndY - 0.6);
            double cueRun = Length(preview.CueEndX - preview.GhostX, preview.CueEndY - preview.GhostY);
            Assert.AreEqual(0.35, objectRun + cueRun, Close);

            // 비낀 각의 사인은 0.03 / 0.09
            double cos = Math.Sqrt(8.0) / 3.0;
            Assert.AreEqual(0.975 * cos / Length(1.0 / 3.0, 0.025 * cos), objectRun / cueRun, 1e-6);
        }

        [Test]
        public void Compute_OnACushionOrACat_ShowsAShortBounce([Values] bool isCat)
        {
            PoolMatch match = PoolBed.Empty(0.5, 0.825);
            var preview = new ShotPreview(match.Setup);

            preview.Compute(match, -1.0, isCat ? 0.05 : 0.6);

            Assert.AreEqual(isCat ? ShotEventKind.Cat : ShotEventKind.Cushion, preview.Hit);
            Assert.AreEqual(0.25, Length(preview.CueEndX - preview.GhostX, preview.CueEndY - preview.GhostY), Close);
        }

        [Test]
        public void Compute_IntoAnOpenPocket_EndsThere()
        {
            PoolMatch match = PoolBed.Empty(0.4, 0.4);
            var preview = new ShotPreview(match.Setup);

            preview.Compute(match, -1.0, -1.0);

            Assert.AreEqual(ShotEventKind.Pocketed, preview.Hit);
            Assert.AreEqual(PoolBed.NearLeft, preview.HitIndex);
            Assert.AreEqual(preview.GhostX, preview.CueEndX);
        }

        [Test]
        public void Compute_LeavesTheMatchAlone()
        {
            var match = new PoolMatch(PoolBed.Setup());
            ulong before = match.Fingerprint();

            new ShotPreview(match.Setup).Compute(match, 0.1, 1.0);

            Assert.AreEqual(before, match.Fingerprint());
        }

        private static ShotEvent FirstOf(ShotRecord record, int ball)
        {
            for (int i = 0; i < record.EventCount; i++)
            {
                if (record.EventAt(i).Kind == ShotEventKind.Ball && record.EventAt(i).Other == ball) return i == 0 ? record.EventAt(i) : default;
            }

            return default;
        }

        private static void AssertSameWay(double ax, double ay, double bx, double by)
        {
            double both = Length(ax, ay) * Length(bx, by);
            Assert.Greater(both, 0.0);
            Assert.AreEqual(0.0, (ax * by - ay * bx) / both, 1e-6);
            Assert.Greater(ax * bx + ay * by, 0.0);
        }

        private static double Length(double x, double y) => Math.Sqrt(x * x + y * y);
    }
}
