using System;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    public sealed class DaySummaryFormatterTests
    {
        private const int DisplayStepMinutes = 10;
        private const int ExactStepMinutes = 1;
        private const int DaysPerSeason = 28;
        private const string ForcedLine = "Dozed off. A neighbor carried you home.";

        [Test]
        public void FormatTitle_ShowsEndedDay()
        {
            var summary = new DaySummary(3, 1360, false);

            Assert.AreEqual("Spring 3, Year 1", DaySummaryFormatter.FormatTitle(TestStrings.English(), summary, DaysPerSeason));
        }

        [Test]
        public void FormatLead_Slept_ShowsBedtime()
        {
            var summary = new DaySummary(3, 1360, false);

            Assert.AreEqual("Fell asleep at 22:40.", DaySummaryFormatter.FormatLead(TestStrings.English(), summary, DisplayStepMinutes));
        }

        [Test]
        public void FormatLead_Slept_FloorsToDisplayStep()
        {
            var summary = new DaySummary(3, 1363, false);

            // HUD 의 시계와 같은 내림이다. 22:43 에 잠들어도 표시 단위가 10분이면 22:40 으로 보인다.
            Assert.AreEqual("Fell asleep at 22:40.", DaySummaryFormatter.FormatLead(TestStrings.English(), summary, DisplayStepMinutes));
            Assert.AreEqual("Fell asleep at 22:43.", DaySummaryFormatter.FormatLead(TestStrings.English(), summary, ExactStepMinutes));
        }

        [Test]
        public void FormatLead_Forced_ShowsNeighborLine()
        {
            var summary = new DaySummary(3, 1440, true);

            string body = DaySummaryFormatter.FormatLead(TestStrings.English(), summary, DisplayStepMinutes);

            // 강제 취침 문구에는 시각이 들어가지 않는다.
            Assert.AreEqual(ForcedLine, body);
            StringAssert.DoesNotContain("24:00", body);
        }

        [Test]
        public void FormatLines_ExtraLines_AreListedInOrder()
        {
            var summary = new DaySummary(3, 1440, true);
            summary.AddLine("Shipped", "+320");
            summary.AddLine("Note", null);

            Assert.AreEqual("Shipped: +320\nNote", DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason));
            Assert.IsFalse(DaySummaryFormatter.IsRestful(summary));
        }

        [Test]
        public void FormatLines_NothingHappenedAndSlept_IsOneRestfulLine()
        {
            // 쉰 날도 하루다: 빈 판이 아니다.
            var summary = new DaySummary(3, 1360, false);

            Assert.IsTrue(DaySummaryFormatter.IsRestful(summary));
            Assert.AreEqual("A restful day.", DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason));
            Assert.AreEqual("푹 쉬었어요.", DaySummaryFormatter.FormatLines(TestStrings.Korean(), summary, DaysPerSeason));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FormatLines_NothingHappenedButNotSlept_HasNoLine(bool isAway)
        {
            // 쓰러져 잠든 밤과 비운 며칠은 쉰 것이 아니다. 첫 줄이 그날을 다 말한다.
            DaySummary summary = isAway ? DaySummary.CreateAway(3, 1360, 2) : new DaySummary(3, 1440, true);

            Assert.IsFalse(DaySummaryFormatter.IsRestful(summary));
            Assert.AreEqual(string.Empty, DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason));
        }

        [Test]
        public void HasCounts_OnlySentences_IsFalse()
        {
            var summary = new DaySummary(1, 1360, false);
            Assert.IsFalse(DaySummaryFormatter.HasCounts(summary));

            summary.AddLine("Summer has come.", string.Empty, 20);
            Assert.IsFalse(DaySummaryFormatter.HasCounts(summary), "문장뿐이다");

            summary.AddCount("Shipped", 2, DaySummary.EconomyLineOrder);
            Assert.IsTrue(DaySummaryFormatter.HasCounts(summary));
            Assert.AreEqual("Shipped: 2\nSummer has come.", DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason));
        }

        [Test]
        public void Gift_IsItsOwnRow_NotALine_AndTheDayIsNotRestful()
        {
            // M10h S8: 선물은 수 줄들에 섞이지 않는다. 정산 판이 그림 옆의 제 줄로 보인다.
            var summary = new DaySummary(1, 1360, false);
            Assert.IsFalse(summary.HasGift);
            Assert.AreEqual(string.Empty, summary.GiftLabel);

            summary.SetGift("A neighbor left you a welcome rug.", null);
            Assert.IsTrue(summary.HasGift);
            Assert.AreEqual("A neighbor left you a welcome rug.", summary.GiftLabel);
            Assert.AreEqual(0, summary.Lines.Count, "선물이 줄들에 섞였다");
            Assert.IsFalse(DaySummaryFormatter.HasCounts(summary));
            Assert.IsFalse(DaySummaryFormatter.IsRestful(summary), "선물을 받은 날에 쉰 날의 줄이 함께 뜬다");
            Assert.AreEqual(string.Empty, DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason), "선물이 줄들의 글에 들었다");

            summary.AddCount("Shipped", 2, DaySummary.EconomyLineOrder);
            Assert.AreEqual("Shipped: 2", DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason));
            Assert.Throws<ArgumentException>(() => summary.SetGift(string.Empty, null));
        }

        [Test]
        public void FormatLines_OnlyCoinsEarned_IsNotRestfulAndHasNoLine()
        {
            // 번 재화는 줄이 아니라 판의 재화 자리가 보인다. 그날은 쉰 날이 아니다.
            var summary = new DaySummary(3, 1360, false);
            summary.AddCoinsEarned(50);

            Assert.IsFalse(DaySummaryFormatter.IsRestful(summary));
            Assert.AreEqual(string.Empty, DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason));
        }

        [Test]
        public void Format_NullSummary_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => DaySummaryFormatter.FormatTitle(TestStrings.English(), null, DaysPerSeason));
            Assert.Throws<ArgumentNullException>(() => DaySummaryFormatter.FormatLead(TestStrings.English(), null, DisplayStepMinutes));
            Assert.Throws<ArgumentNullException>(() => DaySummaryFormatter.FormatLines(TestStrings.English(), null, DaysPerSeason));
        }

        [Test]
        public void FormatLead_InvalidStep_Throws()
        {
            var slept = new DaySummary(3, 1360, false);
            var forced = new DaySummary(3, 1440, true);

            Assert.Throws<ArgumentOutOfRangeException>(() => DaySummaryFormatter.FormatLead(TestStrings.English(), slept, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => DaySummaryFormatter.FormatLead(TestStrings.English(), slept, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => DaySummaryFormatter.FormatLead(TestStrings.English(), forced, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => DaySummaryFormatter.FormatLead(TestStrings.English(), forced, -1));
        }
    }
}
