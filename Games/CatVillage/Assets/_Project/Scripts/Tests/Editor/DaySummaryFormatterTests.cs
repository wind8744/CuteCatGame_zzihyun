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
        public void FormatBody_Slept_ShowsBedtime()
        {
            var summary = new DaySummary(3, 1360, false);

            Assert.AreEqual("Fell asleep at 22:40.", DaySummaryFormatter.FormatBody(TestStrings.English(), summary, DisplayStepMinutes));
        }

        [Test]
        public void FormatBody_Slept_FloorsToDisplayStep()
        {
            var summary = new DaySummary(3, 1363, false);

            // HUD 의 시계와 같은 내림이다. 22:43 에 잠들어도 표시 단위가 10분이면 22:40 으로 보인다.
            Assert.AreEqual("Fell asleep at 22:40.", DaySummaryFormatter.FormatBody(TestStrings.English(), summary, DisplayStepMinutes));
            Assert.AreEqual("Fell asleep at 22:43.", DaySummaryFormatter.FormatBody(TestStrings.English(), summary, ExactStepMinutes));
        }

        [Test]
        public void FormatBody_Forced_ShowsNeighborLine()
        {
            var summary = new DaySummary(3, 1440, true);

            string body = DaySummaryFormatter.FormatBody(TestStrings.English(), summary, DisplayStepMinutes);

            // 강제 취침 문구에는 시각이 들어가지 않는다.
            Assert.AreEqual(ForcedLine, body);
            StringAssert.DoesNotContain("24:00", body);
        }

        [Test]
        public void FormatBody_ExtraLines_AreAppendedInOrder()
        {
            var summary = new DaySummary(3, 1440, true);
            summary.AddLine("Shipped", "+320");
            summary.AddLine("Note", null);

            Assert.AreEqual(
                ForcedLine + "\nShipped: +320\nNote", DaySummaryFormatter.FormatBody(TestStrings.English(), summary, DisplayStepMinutes));
        }

        [Test]
        public void Format_NullSummary_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => DaySummaryFormatter.FormatTitle(TestStrings.English(), null, DaysPerSeason));
            Assert.Throws<ArgumentNullException>(() => DaySummaryFormatter.FormatBody(TestStrings.English(), null, DisplayStepMinutes));
        }

        [Test]
        public void FormatBody_InvalidStep_Throws()
        {
            var slept = new DaySummary(3, 1360, false);
            var forced = new DaySummary(3, 1440, true);

            Assert.Throws<ArgumentOutOfRangeException>(() => DaySummaryFormatter.FormatBody(TestStrings.English(), slept, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => DaySummaryFormatter.FormatBody(TestStrings.English(), slept, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => DaySummaryFormatter.FormatBody(TestStrings.English(), forced, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => DaySummaryFormatter.FormatBody(TestStrings.English(), forced, -1));
        }
    }
}
