using System;
using NUnit.Framework;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>데이터의 글: 틀린 줄은 조용히 넘기지 않는다.</summary>
    public sealed class DataTextTests
    {
        private const string Rival = "cat Mochi\nreach 0.2\nhand 1.5\nmind Sight\nseat Stay\ntable Plain\nrack Paw";

        [Test]
        public void Tables_KnowWhichWayTheirPocketsFace()
        {
            PoolTable table = PoolBed.Table("MouseHole");

            Assert.AreEqual(7, table.PocketCount);
            for (int i = 0; i < table.PocketCount; i++)
            {
                Pocket pocket = table.PocketAt(i);
                Assert.AreEqual(pocket.Y == 0.825, pocket.FacesX, $"구멍 {i}");
                Assert.AreEqual(pocket.X == 0.5, pocket.FacesY, $"구멍 {i}");
            }
        }

        [Test]
        public void Tuning_MissingUnknownOrRepeatedName_Throws([Values("BallRadius = 1", "Nonsense = 1", "BallRadius = 1\nBallRadius = 1", "BallRadius 1")] string text)
        {
            Assert.Throws<FormatException>(() => PoolTuningText.Parse(text));
        }

        [Test]
        public void Rack_WithTooFewBallsForTheTarget_Throws()
        {
            Assert.Throws<FormatException>(() => RackText.Parse("height 0.5\ntarget 3\npair 0.1 0"));
            Assert.DoesNotThrow(() => RackText.Parse("height 0.5\ntarget 2\npair 0.1 0\nball 0 0.2"));
        }

        [Test]
        public void Table_WithBothCatsOnOnePocket_Throws()
        {
            Assert.Throws<FormatException>(() => PoolTableText.Parse("size 1 1.65\ncue 0.5 0.4\nseats 0 0\npocket 0 0 0.07 0.1\npocket 1 0 0.07 0.1"));
        }

        [TestCase("pocket 0 0 0.07 0.06", TestName = "어귀가 구멍보다 좁다")]
        [TestCase("pocket 0 0 0.07", TestName = "어귀가 없다")]
        public void Table_WithABadPocketMouth_Throws(string pocket)
        {
            Assert.Throws<FormatException>(() => PoolTableText.Parse("size 1 1.65\ncue 0.5 0.4\nseats 0 1\n" + pocket + "\npocket 1 0 0.07 0.1"));
        }

        [Test]
        public void Hand_WithoutPower_Throws()
        {
            Assert.Throws<FormatException>(() => HandText.Parse("aim 1\nball 1"));
        }

        [Test]
        public void Rival_ReadsItsHabits()
        {
            Rival rival = RivalText.Parse(Rival + "\ndirect 0.4\nslowest 0.5");

            Assert.AreEqual("Mochi", rival.Cat);
            Assert.AreEqual(SeatHabit.Stay, rival.Style.Seat);
            Assert.AreEqual(0.4, rival.Style.DirectWeight);
            Assert.AreEqual(0.5, rival.Style.SlowestShare);
            Assert.IsFalse(rival.Style.IsPlanner);
        }

        [Test]
        public void Rival_WithAnUnknownWord_Throws()
        {
            Assert.Throws<FormatException>(() => RivalText.Parse(Rival.Replace("Stay", "Sleep")));
            Assert.Throws<FormatException>(() => RivalText.Parse(Rival.Replace("Stay", "3")));
            Assert.Throws<FormatException>(() => RivalText.Parse(Rival.Replace("Stay", "SecondBest")));
            Assert.Throws<FormatException>(() => RivalText.Parse(Rival.Replace("Sight", "Psychic")));
            Assert.Throws<FormatException>(() => RivalText.Parse(Rival.Replace("table Plain", "")));
        }
    }
}
