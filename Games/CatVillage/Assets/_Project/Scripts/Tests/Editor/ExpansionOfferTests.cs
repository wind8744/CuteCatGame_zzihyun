using System;
using UnityEditor;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 넓히기 확인 창의 글자 (M11 S3, R1): 값은 숫자만이고 (동전 그림이 옆에 있다), 재화가 모자라면 모자란 수 한 줄. 두 언어의 글자와 경계의 수를 본다.
    /// 축사의 본문은 오는 동물을 종류와 수로 말한다.
    /// </summary>
    public sealed class ExpansionOfferTests
    {
        private const string RanchSettingsPath = "Assets/_Project/Data/SO_RanchSettings_Main.asset";
        private const int Price = 2000;

        // 축사: 처음 셋, 1 단계에 다섯 (닭 +1, 소 +1), 2 단계에 여덟 (닭 +1, 소 +2).
        private const int BaseAnimals = 3;
        private const int FirstStageAnimals = 5;
        private const int AllAnimals = 8;

        [TestCase(2000, true)]
        [TestCase(2001, true)]
        [TestCase(1999, false)]
        [TestCase(0, false)]
        public void CanAfford_CoinsAgainstPrice_NeedsAtLeastThePrice(int coins, bool expected)
        {
            Assert.AreEqual(expected, ExpansionOffer.CanAfford(Price, coins));
        }

        [Test]
        public void FormatPrice_AnyPrice_IsDigitsOnly()
        {
            // 수는 문화권과 무관하게 숫자만이다 (쉼표나 점이 끼지 않는다). "값" 이라는 글자는 동전 그림이 대신한다.
            Assert.AreEqual("2000", ExpansionOffer.FormatPrice(Price));
            Assert.AreEqual("1234567", ExpansionOffer.FormatPrice(1234567));
            Assert.Throws<ArgumentOutOfRangeException>(() => ExpansionOffer.FormatPrice(0));
        }

        [Test]
        public void FormatShortfall_EnoughCoins_IsEmpty()
        {
            Assert.AreEqual(string.Empty, ExpansionOffer.FormatShortfall(TestStrings.English(), Price, Price));
            Assert.AreEqual(string.Empty, ExpansionOffer.FormatShortfall(TestStrings.Korean(), Price, Price + 1));
        }

        [Test]
        public void FormatShortfall_NotEnoughCoins_SaysHowManyAreMissing()
        {
            Assert.AreEqual("1 short", ExpansionOffer.FormatShortfall(TestStrings.English(), Price, Price - 1));
            Assert.AreEqual("2000 모자라요", ExpansionOffer.FormatShortfall(TestStrings.Korean(), Price, 0));
            Assert.AreEqual("1234566 short", ExpansionOffer.FormatShortfall(TestStrings.English(), 1234567, 1));
        }

        [Test]
        public void FormatShortfall_BadArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => ExpansionOffer.FormatShortfall(null, Price, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ExpansionOffer.FormatShortfall(TestStrings.English(), 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ExpansionOffer.FormatShortfall(TestStrings.English(), Price, -1));
        }

        [Test]
        public void FormatArrivals_EachStage_NamesTheKindsAndCounts()
        {
            // 확인 창이 "동물 2마리" 가 아니라 누가 오는지를 말한다 (R1). 종류는 자리의 표에 처음 나오는 순서다.
            var ranch = AssetDatabase.LoadAssetAtPath<RanchSettings>(RanchSettingsPath);
            Assert.IsTrue(ranch != null, "에셋이 없다: " + RanchSettingsPath);

            Assert.AreEqual(
                "New friends: Chicken x1, Cow x1",
                RanchController.FormatArrivals(TestStrings.English(), ranch, BaseAnimals, FirstStageAnimals));
            Assert.AreEqual(
                "새 식구: 닭 1마리, 소 1마리", RanchController.FormatArrivals(TestStrings.Korean(), ranch, BaseAnimals, FirstStageAnimals));
            Assert.AreEqual(
                "New friends: Chicken x1, Cow x2",
                RanchController.FormatArrivals(TestStrings.English(), ranch, FirstStageAnimals, AllAnimals));
            Assert.AreEqual(
                "새 식구: 닭 1마리, 소 2마리", RanchController.FormatArrivals(TestStrings.Korean(), ranch, FirstStageAnimals, AllAnimals));

            // 한 종류만 오면 이음이 없다.
            Assert.AreEqual(
                "새 식구: 닭 1마리", RanchController.FormatArrivals(TestStrings.Korean(), ranch, BaseAnimals, BaseAnimals + 1));
            Assert.Throws<ArgumentNullException>(() => RanchController.FormatArrivals(null, ranch, BaseAnimals, FirstStageAnimals));
            Assert.Throws<ArgumentNullException>(
                () => RanchController.FormatArrivals(TestStrings.English(), null, BaseAnimals, FirstStageAnimals));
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
            AssertText(TextKeys.ExpandFarmBonus, "Bonus: {0} x{1}", "덤: {0} {1}개");
            AssertText(TextKeys.ExpandBagFull, "No bag room for the seeds", "가방에 씨앗 넣을 자리가 없어요");
            AssertText(TextKeys.ExpandShort, "{0} short", "{0} 모자라요");
            AssertText(TextKeys.ExpandRanchTitle, "Bigger Barn", "축사 넓히기");
            AssertText(TextKeys.ExpandRanchOpens, "New friends: {0}", "새 식구: {0}");
            AssertText(TextKeys.ExpandRanchKind, "{0} x{1}", "{0} {1}마리");
            AssertText(TextKeys.ExpandRanchPair, "{0}, {1}", "{0}, {1}");
            AssertText(TextKeys.AnimalName("Chicken"), "Chicken", "닭");
            AssertText(TextKeys.AnimalName("Cow"), "Cow", "소");
            AssertText(TextKeys.NoticeRanchExpanded, "New friends moved in!", "새 식구가 왔어요!");
        }

        private static void AssertText(string key, string english, string korean)
        {
            Assert.AreEqual(english, GameText.Get(TestStrings.English(), key), key + " (en)");
            Assert.AreEqual(korean, GameText.Get(TestStrings.Korean(), key), key + " (ko)");
        }
    }
}
