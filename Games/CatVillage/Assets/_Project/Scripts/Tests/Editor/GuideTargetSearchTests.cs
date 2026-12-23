using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>가리킬 칸 고르기 (M10f S3): 여기의 가까운 것, 없으면 다른 지역, 두 칸 사이에서 떨지 않기.</summary>
    public sealed class GuideTargetSearchTests
    {
        private const string Here = "Farm";
        private const string There = "Village";

        [Test]
        public void Add_NearestHereBeatsAnyOther()
        {
            GuideTargetSearch search = Search(new Vector2(4f, 0f), false, default);
            search.Add(There, new Vector2Int(4, 0));
            Assert.IsTrue(search.IsFound);
            Assert.IsFalse(search.IsHere);
            search.Add(Here, new Vector2Int(9, 0));
            search.Add(Here, new Vector2Int(6, 0));
            search.Add(Here, new Vector2Int(0, 0));
            search.Add(There, new Vector2Int(4, 0));
            Assert.IsTrue(search.IsHere);
            Assert.AreEqual(Here, search.RegionId);
            Assert.AreEqual(new Vector2Int(6, 0), search.Cell);
        }

        [Test]
        public void Add_NoCandidate_FindsNothing()
        {
            Assert.IsFalse(Search(Vector2.zero, false, default).IsFound);
        }

        [TestCase(5.4f, 4)]
        [TestCase(5.6f, 7)]
        public void Add_PreviousCell_KeptUntilAnotherIsOneCellCloser(float x, int expectedX)
        {
            // 4 와 7 의 가운데는 5.5 다. 차이가 한 칸이 되는 6 까지는 앞의 것을 지킨다.
            GuideTargetSearch without = Search(new Vector2(x, 0f), false, default);
            GuideTargetSearch with = Search(new Vector2(x, 0f), true, new Vector2Int(4, 0));
            foreach (int cellX in new[] { 7, 4 })
            {
                without.Add(Here, new Vector2Int(cellX, 0));
                with.Add(Here, new Vector2Int(cellX, 0));
            }

            Assert.AreEqual(expectedX, without.Cell.x);
            Assert.AreEqual(4, with.Cell.x);
        }

        private static GuideTargetSearch Search(Vector2 from, bool hasPrevious, Vector2Int previous)
        {
            return new GuideTargetSearch(Here, from, hasPrevious, previous, 1f);
        }
    }
}
