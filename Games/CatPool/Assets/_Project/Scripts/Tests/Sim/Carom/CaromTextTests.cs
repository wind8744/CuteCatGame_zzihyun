using System;
using NUnit.Framework;
using CatGames.CatPool.Bots;
using CatGames.CatPool.Sim;

namespace CatGames.CatPool.Tests.Sim
{
    /// <summary>옆 당구대의 글: 틀린 글은 조용히 넘어가지 않는다.</summary>
    public sealed class CaromTextTests
    {
        private const string Table = "size 1 1.8\nseats 0 1\nseat 0 0.5\nseat 1 0.5";
        private const string Rival = "cat Mochi\nhand 2\ntip no\ncushions 2\nfourSeat Stay\nthreeSeat Stay\nfour 3 2 3 4\nthree 3 2 3 4";
        private const string Lesson = "game Three\ncushions 2\nball 0.5 0.5\nball 0.5 0.9\nball 0.5 1.3\nseats -1 -1\ncontrol Aim\nstart 1 0\nanswer 0 1\npower 0.45 0.8";

        [Test]
        public void GoodTexts_AreRead()
        {
            Assert.AreEqual(2, CaromTableText.Parse(Table).SeatCount);
            CaromRival rival = CaromRivalText.Parse(Rival);
            Assert.AreEqual(4, rival.MyTargetIn(CaromGame.Four, 2));
            Assert.IsFalse(rival.StyleIn(CaromGame.Three).UsesTip);
            CaromLesson lesson = CaromLessonText.Parse(Lesson);
            Assert.AreEqual(CaromControl.Aim, lesson.Controls);
            Assert.AreEqual(0.8, lesson.MostPower);
            Assert.IsTrue(lesson.Answer.IsCentre);
        }

        [TestCase("seats 0 1", "seats 0 0")]
        [TestCase("seats 0 1", "seats 0 2")]
        [TestCase("seat 1 0.5", "seat 0.9 0.5")]
        [TestCase("seat 1 0.5", "seat 1 1.8")]
        [TestCase("seat 1 0.5", "chair 1 0.5")]
        public void Table_Wrong_Throws(string line, string wrong) => Assert.Throws<FormatException>(() => CaromTableText.Parse(Table.Replace(line, wrong)));

        [TestCase("tip no", "tip maybe")]
        [TestCase("fourSeat Stay", "fourSeat Best")]
        [TestCase("threeSeat Stay", "threeSeat Claim")]
        [TestCase("threeSeat Stay", "threeSeat Random")]
        [TestCase("threeSeat Stay", "threeSeat 0")]
        [TestCase("four 3 2 3 4", "four 3 2 3")]
        [TestCase("four 3 2 3 4", "four 3 0 3 4")]
        [TestCase("cushions 2", "")]
        public void Rival_Wrong_Throws(string line, string wrong) => Assert.Throws<FormatException>(() => CaromRivalText.Parse(Rival.Replace(line, wrong)));

        [TestCase("game Three", "game Four")]
        [TestCase("game Three", "game 1")]
        [TestCase("control Aim", "control Everything")]
        [TestCase("power 0.45 0.8", "")]
        [TestCase("start 1 0", "begin 1 0")]
        public void Lesson_Wrong_Throws(string line, string wrong) => Assert.Throws<FormatException>(() => CaromLessonText.Parse(Lesson.Replace(line, wrong)));

        [Test]
        public void Tuning_MissingOrUnknown_Throws()
        {
            Assert.Throws<FormatException>(() => CaromTuningText.Parse("BallRadius = 0.04"));
            Assert.Throws<FormatException>(() => CaromTuningText.Parse("Nothing = 1"));
            Assert.Throws<FormatException>(() => CaromHandText.Parse("tip 0", default));
        }
    }
}
