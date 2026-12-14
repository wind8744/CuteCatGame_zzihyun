using System;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 넓히기 확인 창의 본문 (M11 S3): 무엇이 열리는지 한 줄, 값 한 줄, 재화가 모자라면 모자란 수 한 줄. 두 언어의 글자와 경계의 수를 본다.
    /// </summary>
    public sealed class ExpansionOfferTests
    {
        private const string OpensEnglish = "Opens 12 more plots";
        private const string OpensKorean = "밭 12칸이 열려요";
        private const int Price = 2000;

        [TestCase(2000, true)]
        [TestCase(2001, true)]
        [TestCase(1999, false)]
        [TestCase(0, false)]
        public void CanAfford_CoinsAgainstPrice_NeedsAtLeastThePrice(int coins, bool expected)
        {
            Assert.AreEqual(expected, ExpansionOffer.CanAfford(Price, coins));
        }

        [Test]
        public void FormatBody_EnoughCoins_ShowsWhatOpensAndThePrice()
        {
            Assert.AreEqual(
                "Opens 12 more plots\nPrice: 2000", ExpansionOffer.FormatBody(TestStrings.English(), OpensEnglish, Price, Price));
            Assert.AreEqual(
                "밭 12칸이 열려요\n값: 2000", ExpansionOffer.FormatBody(TestStrings.Korean(), OpensKorean, Price, Price + 1));
        }

        [Test]
        public void FormatBody_NotEnoughCoins_AddsHowManyAreMissing()
        {
            Assert.AreEqual(
                "Opens 12 more plots\nPrice: 2000\n1 short", ExpansionOffer.FormatBody(TestStrings.English(), OpensEnglish, Price, Price - 1));
            Assert.AreEqual(
                "밭 12칸이 열려요\n값: 2000\n2000 모자라요", ExpansionOffer.FormatBody(TestStrings.Korean(), OpensKorean, Price, 0));
        }

        [Test]
        public void FormatBody_LargeNumbers_HaveNoGroupingMarks()
        {
            // 수는 문화권과 무관하게 숫자만이다 (쉼표나 점이 끼지 않는다).
            Assert.AreEqual(
                "Opens 12 more plots\nPrice: 1234567\n1234566 short",
                ExpansionOffer.FormatBody(TestStrings.English(), OpensEnglish, 1234567, 1));
        }

        [Test]
        public void FormatBody_BadArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => ExpansionOffer.FormatBody(null, OpensEnglish, Price, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ExpansionOffer.FormatBody(TestStrings.English(), OpensEnglish, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ExpansionOffer.FormatBody(TestStrings.English(), OpensEnglish, Price, -1));
        }

        [Test]
        public void ExpansionTexts_BothLocales_MatchTheDraft()
        {
            // 화면 문구의 초안 (말투는 사용자가 본다). 바꾸면 여기와 빌더 두 곳을 함께 고친다.
            AssertText(TextKeys.ExpandFarmTitle, "Bigger Field", "밭 넓히기");
            AssertText(TextKeys.ExpandConfirm, "Expand", "넓히기");
            AssertText(TextKeys.ExpandLater, "Later", "나중에");
            AssertText(TextKeys.NoticeFarmExpanded, "Field expanded!", "밭이 넓어졌어요!");
            AssertText(TextKeys.ExpandFarmOpens, "Opens {0} more plots", "밭 {0}칸이 열려요");
            AssertText(TextKeys.ExpandPrice, "Price: {0}", "값: {0}");
            AssertText(TextKeys.ExpandShort, "{0} short", "{0} 모자라요");
            AssertText(TextKeys.ExpandRanchTitle, "Bigger Barn", "축사 넓히기");
            AssertText(TextKeys.ExpandRanchOpens, "{0} more animals move in", "동물 {0}마리가 와요");
            AssertText(TextKeys.NoticeRanchExpanded, "Barn expanded!", "축사가 넓어졌어요!");
        }

        private static void AssertText(string key, string english, string korean)
        {
            Assert.AreEqual(english, GameText.Get(TestStrings.English(), key), key + " (en)");
            Assert.AreEqual(korean, GameText.Get(TestStrings.Korean(), key), key + " (ko)");
        }
    }
}
