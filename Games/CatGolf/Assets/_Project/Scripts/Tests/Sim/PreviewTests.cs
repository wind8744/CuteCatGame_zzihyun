using System;
using NUnit.Framework;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Sim
{
    /// <summary>미리보기 (허브 §6.4): 본게임과 같고, 정한 데까지만 보인다.</summary>
    public sealed class PreviewTests
    {
        private const double MostMicroseconds = 1000.0;

        [Test]
        public void Preview_AnyShotOnAnyHole_IsWhatTheGameDoes()
        {
            foreach ((string name, Field field, WalkMap map) in GolfBed.Fields())
            {
                var preview = new ShotPreview(field, map);
                var stroke = new Stroke(field, map);
                foreach (ShotInput shot in GolfBed.Spread(120))
                {
                    preview.Compute(field.Hole.TeeX, field.Hole.TeeY, shot, true);
                    stroke.Begin(field.Hole.TeeX, field.Hole.TeeY, shot);
                    do
                    {
                        int tick = stroke.CurrentTick;
                        Assert.AreEqual(stroke.Ball.X, preview.BallAt(tick).X, name);
                        Assert.AreEqual(stroke.Ball.Y, preview.BallAt(tick).Y, name);
                        Assert.AreEqual(stroke.Cat.X, preview.CatAt(tick).X, name);
                        Assert.AreEqual(stroke.Cat.Y, preview.CatAt(tick).Y, name);
                        if (stroke.CanPounce) Assert.IsTrue(preview.CanContactAt(tick + stroke.LeapTicks), name);
                    }
                    while (stroke.Tick());
                    Assert.AreEqual(stroke.End, preview.Outcome, name);
                }
            }
        }

        [Test]
        public void Preview_WithoutBounce_ShowsEightUnits()
        {
            Field field = GolfBed.Room();
            var preview = new ShotPreview(field, new WalkMap(field));

            preview.Compute(0, 2, GolfBed.Shot(90, 11));

            Assert.AreEqual(10, preview.BallAt(preview.VisibleTicks).Y, 0.15);
            Assert.IsFalse(preview.ShowsEnd);
            Assert.AreEqual(BallEnd.Rolling, preview.Outcome, "안 보이는 끝을 말하지 않는다");
        }

        [Test]
        public void Preview_AfterFirstBounce_ShowsALittleMore()
        {
            Field field = GolfBed.Room("wall high -5 6 5 6");
            var preview = new ShotPreview(field, new WalkMap(field));

            preview.Compute(0, 2, GolfBed.Shot(90, 11));

            Assert.AreEqual(6 - 0.32 - 1.2, preview.BallAt(preview.VisibleTicks).Y, 0.15);
        }

        [Test]
        public void Preview_ShowAll_ShowsTheEnd()
        {
            Field field = GolfBed.Room("wall high -5 6 5 6");
            var preview = new ShotPreview(field, new WalkMap(field));

            preview.Compute(0, 2, GolfBed.Shot(90, 11), true);

            Assert.IsTrue(preview.ShowsEnd);
            Assert.AreEqual(BallEnd.Stopped, preview.Outcome);
        }

        [Test]
        public void Preview_OfThePounce_IsWhatThePounceDoes()
        {
            foreach ((string name, Field field, WalkMap map) in GolfBed.Fields())
            {
                var stroke = new Stroke(field, map);
                var arrow = new BallTrack();
                int number = 0;
                foreach (ShotInput shot in GolfBed.Spread(80))
                {
                    stroke.Begin(field.Hole.TeeX, field.Hole.TeeY, shot);
                    while (!stroke.CanPounce && stroke.Tick())
                    {
                    }

                    PounceInput input = number++ % 4 == 0 ? PounceInput.Catch : PounceInput.BatAtAngle(number);
                    if (!stroke.TryPreviewPounce(input, arrow)) continue;
                    int contact = stroke.CurrentTick + stroke.LeapTicks;
                    stroke.TryPounce(input);
                    stroke.RunTo(contact + arrow.LastTick);

                    Assert.AreEqual(arrow.End, stroke.End, name);
                    Assert.AreEqual(contact + arrow.LastTick, stroke.CurrentTick, name);
                    Assert.AreEqual(arrow[arrow.LastTick].X, stroke.Ball.X, name);
                    Assert.AreEqual(arrow[arrow.LastTick].Y, stroke.Ball.Y, name);
                }
            }
        }

        [Test]
        public void Tick_OnEveryHole_StaysInTheBudget()
        {
            const double MostPerTick = 50.0;
            const int Shots = 40;
            const int Repeats = 3;
            double worst = 0.0;
            string slowest = string.Empty;
            foreach ((string name, Field field, WalkMap map) in GolfBed.Fields())
            {
                var stroke = new Stroke(field, map);
                double least = double.MaxValue;
                for (int repeat = 0; repeat < Repeats; repeat++)
                {
                    long ticks = 0;
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    foreach (ShotInput shot in GolfBed.Spread(Shots))
                    {
                        stroke.Begin(field.Hole.TeeX, field.Hole.TeeY, shot);
                        while (!stroke.IsOver) stroke.Tick();
                        ticks += stroke.LastTick;
                    }

                    // 톡을 풀어 두는 시간까지 틱에 나눠 싣는다. 다른 프로그램이 끼어든 것은 가장 짧은 것으로 뺀다.
                    least = Math.Min(least, watch.Elapsed.TotalMilliseconds * 1000.0 / ticks);
                }

                if (least <= worst) continue;
                worst = least;
                slowest = name;
            }

            TestContext.WriteLine("가장 느린 틱 " + worst.ToString("0.0") + " µs (" + slowest + ")");
            Assert.Less(worst, MostPerTick, slowest);
        }

        [Test]
        public void Compute_OnEveryHole_TakesLessThanAMillisecond()
        {
            double worst = 0;
            string slowest = string.Empty;
            foreach ((string name, Field field, WalkMap map) in GolfBed.Fields())
            {
                double cost = PreviewCost.Measure(field, map).WorstMicroseconds;
                if (cost <= worst) continue;
                worst = cost;
                slowest = name;
            }

            TestContext.WriteLine("가장 느린 미리보기 " + Math.Round(worst) + " µs (" + slowest + ")");
            Assert.Less(worst, MostMicroseconds, slowest);
        }
    }
}
