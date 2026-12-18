using NUnit.Framework;
using CatGames.CatMakja.Core;
using CatGames.CatMakja.UI;

namespace CatGames.CatMakja.Tests.Editor
{
    /// <summary>두 기록의 차이를 무엇으로 재는가. 결과 카드와 중계가 함께 쓴다.</summary>
    public sealed class MatchMarginTests
    {
        private const float Limit = 45f;

        [Test]
        public void UnfinishedRecord_PassedEarly_IsMeasuredByTheTimeLeft()
        {
            MatchMargin margin = MatchMargin.Between(new TeamScore(false, Limit, 0.395f), new TeamScore(false, 7.5f, 0.396f), false);
            Assert.AreEqual(MarginKind.TimeLeft, margin.Kind);
            Assert.AreEqual(37.5f, margin.Seconds, 0.001f);
            Assert.IsTrue(margin.IsTimed);
        }

        [Test]
        public void BothRanOutOfTime_IsMeasuredByTheDistance()
        {
            MatchMargin margin = MatchMargin.Between(new TeamScore(false, Limit, 0.6f), new TeamScore(false, Limit, 0.42f), false);
            Assert.AreEqual(MarginKind.Distance, margin.Kind);
            Assert.AreEqual(18, margin.Percent);
            Assert.IsFalse(margin.IsTimed);
        }

        [Test]
        public void OnlyOneFinished_IsMeasuredByTheDistanceLeft()
        {
            MatchMargin margin = MatchMargin.Between(new TeamScore(true, 24f, 1f), new TeamScore(false, 24f, 0.82f), false);
            Assert.AreEqual(MarginKind.ShortOfLine, margin.Kind);
            Assert.AreEqual(18, margin.Percent);
        }

        [Test]
        public void BothFinished_IsTheDifferenceOfTheTwoNumbersOnTheCard()
        {
            MatchMargin margin = MatchMargin.Between(new TeamScore(true, 21.604f, 1f), new TeamScore(true, 21.366f, 1f), false);
            Assert.AreEqual(MarginKind.FinishTime, margin.Kind);
            Assert.AreEqual(23, margin.Hundredths);
        }

        [Test]
        public void Order_DoesNotMatter_AndATieHasNoMargin()
        {
            var a = new TeamScore(false, Limit, 0.3f);
            var b = new TeamScore(false, 20f, 0.301f);
            Assert.AreEqual(MatchMargin.Between(a, b, false).Hundredths, MatchMargin.Between(b, a, false).Hundredths);
            Assert.AreEqual(MarginKind.Tie, MatchMargin.Between(a, a, true).Kind);
        }
    }
}
