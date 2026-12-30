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

        [TestCase(true)]
        [TestCase(false)]
        public void FormatLines_NothingHappened_IsOneRestfulLine(bool isAway)
        {
            // 쉰 날도 하루다: 잠도 그동안도 빈 판이 아니다.
            DaySummary summary = isAway ? DaySummary.CreateAway(3, 1360, 2) : new DaySummary(3, 1360, false);

            Assert.IsTrue(DaySummaryFormatter.IsRestful(summary));
            Assert.AreEqual("A restful day.", DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason));
            Assert.AreEqual("푹 쉬었어요.", DaySummaryFormatter.FormatLines(TestStrings.Korean(), summary, DaysPerSeason));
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
