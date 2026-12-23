using System;
using System.Collections.Generic;
using NUnit.Framework;
using CatGames.CatGolf.Bots;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Tests.Sim
{
    /// <summary>오늘의 홀의 변형: 뒤집은 방은 거울이고, 바탕은 그대로다.</summary>
    public sealed class HoleVariantTests
    {
        private const double Close = 1e-6;

        [Test]
        public void Apply_Flipped_EveryShotIsItsMirror()
        {
            ShotTuning tuning = GolfBed.Tuning();
            foreach (KeyValuePair<string, string> hole in GolfBed.Holes())
            {
                HoleData room = HoleText.Parse(hole.Value);
                var field = new Field(room, tuning);
                var mirror = new Field(Flipped(room).Apply(room), tuning);
                Assert.AreEqual(-room.CupX, mirror.Hole.CupX);

                // 튕김은 작은 차이를 키우므로 앞의 1.5 초만 견준다
                int ticks = SimClock.ToTicks(1.5);
                for (int degrees = 5; degrees < 360; degrees += 30)
                {
                    BallState ball = field.Tap(room.TeeX, room.TeeY, GolfBed.Shot(degrees, 8));
                    BallState mirrored = BallState.At(-ball.X, ball.Y, -ball.VelocityX, ball.VelocityY);
                    BallEnd end = BallEnd.Rolling;
                    for (int i = 0; i < ticks && end == BallEnd.Rolling; i++)
                    {
                        end = field.Step(ref ball);
                        Assert.AreEqual(end, mirror.Step(ref mirrored), hole.Key + " " + degrees);
                        Assert.AreEqual(-ball.X, mirrored.X, Close, hole.Key + " " + degrees);
                        Assert.AreEqual(ball.Y, mirrored.Y, Close, hole.Key + " " + degrees);
                    }
                }
            }
        }

        [Test]
        public void Apply_MovesTeeAndCup_AndLeavesTheRoomAlone()
        {
            HoleData room = HoleText.Parse("size 9 12 / par 2 / tee 0 2 / cup 1 9 / wall high 1 5 3 5 / mochi 2 7 0.8");

            HoleData moved = new HoleVariant(3, false, -1, 1.5, 2, 8, 4).Apply(room);
            HoleData flipped = new HoleVariant(3, true, -1, 1.5, 2, 8, 4).Apply(room);

            Assert.AreEqual((-1.0, 1.5, 2.0, 8.0, 4), (moved.TeeX, moved.TeeY, moved.CupX, moved.CupY, moved.Par));
            Assert.AreEqual((1.0, 1.5, -2.0, 8.0, 4), (flipped.TeeX, flipped.TeeY, flipped.CupX, flipped.CupY, flipped.Par));
            Assert.AreEqual(1.0, moved.Walls[0].X1);
            Assert.AreEqual(-1.0, flipped.Walls[0].X1);
            Assert.AreEqual(-2.0, flipped.Mochis[0].X);
            Assert.AreEqual((0.0, 1.0, 2), (room.TeeX, room.CupX, room.Par));
            Assert.AreEqual(2.0, room.Mochis[0].X);
        }

        [Test]
        public void DailyHole_WrittenAndRead_IsTheSame()
        {
            const string Line = "07 flip tee -1.2 1.5 cup 2 9.25 par 3";
            DailyHole hole = DailyHole.Parse("# 설명\n" + Line + "\n")[0];

            Assert.AreEqual(Line, hole.Line);
            Assert.AreEqual(Line, DailyHole.Parse(DailyHole.Format(new[] { hole }))[0].Line);
            Assert.IsTrue(hole.Variant.IsFlipped);
            Assert.AreEqual(9.25, hole.Variant.CupY);
            Assert.AreNotEqual(hole.StampOf("size 9 14", "A 1"), hole.StampOf("size 9 15", "A 1"));
            Assert.AreNotEqual(hole.StampOf("size 9 14", "A 1"), DailyHole.Parse(Line.Replace("flip", "same"))[0].StampOf("size 9 14", "A 1"));
            Assert.Throws<FormatException>(() => DailyHole.Parse("07 tee 1 2 cup 3 4 par 2"));
        }

        private static HoleVariant Flipped(HoleData room)
        {
            return new HoleVariant(1, true, room.TeeX, room.TeeY, room.CupX, room.CupY, room.Par);
        }
    }
}
