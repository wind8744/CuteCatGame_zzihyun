using NUnit.Framework;
using CatGames.CatGolf.Data;

namespace CatGames.CatGolf.Tests.Editor
{
    /// <summary>타수의 이름과 도장 셋 (허브 §6.5).</summary>
    public sealed class HoleResultTests
    {
        [TestCase(2, 1, ScoreName.Ace)]
        [TestCase(5, 1, ScoreName.Ace)]
        [TestCase(5, 3, ScoreName.Eagle)]
        [TestCase(3, 2, ScoreName.Birdie)]
        [TestCase(3, 3, ScoreName.Par)]
        [TestCase(3, 4, ScoreName.Bogey)]
        [TestCase(3, 5, ScoreName.Done)]
        [TestCase(2, 12, ScoreName.Done)]
        public void Name_ByParAndStrokes_IsTheGolfName(int par, int strokes, ScoreName expected)
        {
            Assert.AreEqual(expected, new HoleResult(3, par, strokes).Name);
        }

        [TestCase(1, 1, true)]
        [TestCase(1, 2, false)]
        [TestCase(9, 2, true)]
        [TestCase(9, 3, false)]
        [TestCase(35, 1, true)]
        [TestCase(35, 2, false)]
        [TestCase(36, 2, false)]
        public void Best_OnShortAndLongHoles_IsOneOrTwo(int hole, int strokes, bool expected)
        {
            Assert.AreEqual(expected, new HoleResult(hole, 5, strokes).IsBest);
        }

        [Test]
        public void Par_OverPar_HasNoStamp()
        {
            Assert.IsTrue(new HoleResult(3, 3, 3).IsPar);
            Assert.IsFalse(new HoleResult(3, 3, 4).IsPar);
        }
    }
}
