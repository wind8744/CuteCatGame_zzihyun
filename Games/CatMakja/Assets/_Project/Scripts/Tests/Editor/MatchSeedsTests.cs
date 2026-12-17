using System.Collections.Generic;
using NUnit.Framework;
using CatGames.CatMakja.Core;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>경기의 씨앗 흐름: 경기마다 전진하고, 정한 값에서 시작하면 늘 같은 줄이고, 0("정하지 않음")은 나오지 않는다.</summary>
    public sealed class MatchSeedsTests
    {
        [Test]
        public void Next_SameStart_GivesTheSameRunOfDifferentSeeds()
        {
            var a = new MatchSeeds(1u);
            var b = new MatchSeeds(1u);
            var seen = new HashSet<uint>();
            for (int i = 0; i < 200; i++)
            {
                uint seed = a.Next();
                Assert.AreEqual(seed, b.Next());
                Assert.IsTrue(seen.Add(seed), "같은 씨앗이 다시 나왔다");
            }

            Assert.AreEqual(1u, new MatchSeeds(1u).Next(), "첫 경기는 정한 값이다");
        }

        [TestCase(0u)]
        [TestCase(uint.MaxValue)]
        [TestCase(uint.MaxValue - 7918u)]
        public void Next_AtTheEdges_NeverGivesZero(uint first)
        {
            var seeds = new MatchSeeds(first);
            for (int i = 0; i < 4; i++) Assert.AreNotEqual(0u, seeds.Next());
        }
    }
}
