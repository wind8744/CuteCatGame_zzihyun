using System;
using NUnit.Framework;
using CatGames.CatGolf.Bots;

namespace CatGames.CatGolf.Tests.Sim
{
    /// <summary>검증 도장: 배치와 수치가 바뀌면 달라지고, 이름과 빈칸은 세지 않는다.</summary>
    public sealed class HoleStampTests
    {
        private const string Hole = "# 이름 / Name\nsize 9 14\npar 2\nwall 0 1 2 3 high\n";
        private const string Tuning = "Friction 1.5\n";

        [Test]
        public void Stamp_WhenAWallOrATuningMoves_Changes()
        {
            string stamp = HoleStamp.Of(Hole, Tuning);

            Assert.AreNotEqual(stamp, HoleStamp.Of(Hole.Replace("0 1 2 3", "0 1 2 3.1"), Tuning));
            Assert.AreNotEqual(stamp, HoleStamp.Of(Hole.Replace("0 1 2 3", "0 12 3"), Tuning));
            Assert.AreNotEqual(stamp, HoleStamp.Of(Hole, "Friction 1.6\n"));
        }

        [Test]
        public void Stamp_WhenOnlyCommentsOrSpacesChange_StaysTheSame()
        {
            string stamp = HoleStamp.Of(Hole, Tuning);

            Assert.AreEqual(stamp, HoleStamp.Of("# 새 이름 / New Name\n\nsize  9 14 # 넓이\r\npar 2\nwall 0 1 2 3 high", Tuning));
        }

        [Test]
        public void Book_WrittenAndRead_KeepsStampsInOrder()
        {
            var book = new StampBook();
            book.Set("02_B", "0x2", new HoleScore { Par = 3.0 });
            book.Set("01_A", "0x1", new HoleScore { Par = 2.0, Human = 51.5 });
            string text = book.Format();
            StampBook read = StampBook.Parse(text);

            Assert.AreEqual(text, read.Format());
            CollectionAssert.AreEqual(new[] { "01_A", "02_B" }, read.Names);
            Assert.IsTrue(read.Has("01_A", "0x1"));
            Assert.IsFalse(read.Has("01_A", "0x2"));
            Assert.IsFalse(read.Has("03_C", "0x3"));
            Assert.AreEqual(51.5, read.ScoreOf("01_A").Human);
            Assert.IsNull(read.ScoreOf("03_C"));
            Assert.Throws<FormatException>(() => StampBook.Parse("01_A\n"));
        }
    }
}
