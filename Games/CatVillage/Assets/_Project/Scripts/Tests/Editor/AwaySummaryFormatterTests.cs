using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>앱을 꺼 둔 사이의 정산("그동안" 화면)의 문장과, 수 줄이 넷인 평소 정산의 문장을 확인한다.</summary>
    public sealed class AwaySummaryFormatterTests
    {
        private const int DisplayStepMinutes = 10;
        private const int DaysPerSeason = 28;

        // 그동안 정산의 첫날과 자리를 비운 때의 분. 문장에는 들어가지 않는다.
        private const int FirstAwayDay = 4;
        private const int LeftAtMinute = 600;

        // 농사의 수 줄이 쓰는 순서, 출하와 일당의 줄이 쓰는 순서.
        private const int FarmOrder = 0;
        private const int EconomyOrder = 10;

        [Test]
        public void FormatTitle_AwaySummary_ShowsWhileYouWereAway()
        {
            DaySummary summary = CreateAway(2);

            string title = DaySummaryFormatter.FormatTitle(TestStrings.English(), summary, DaysPerSeason);

            // 평소의 제목("Spring 3, Year 1")과 달리 날짜가 들어가지 않는다.
            Assert.AreEqual("While you were away", title);
        }

        [Test]
        public void FormatLead_AwayOneDay_UsesSingular()
        {
            DaySummary summary = CreateAway(1);

            Assert.AreEqual("1 day passed.", DaySummaryFormatter.FormatLead(TestStrings.English(), summary, DisplayStepMinutes));
        }

        [Test]
        public void FormatLead_AwayThreeDays_UsesPlural()
        {
            DaySummary summary = CreateAway(3);

            Assert.AreEqual("3 days passed.", DaySummaryFormatter.FormatLead(TestStrings.English(), summary, DisplayStepMinutes));
        }

        [Test]
        public void FormatLines_AwayWithCounts_ListsThemInOrder()
        {
            DaySummary summary = CreateAway(2);
            summary.AddCount("Crops grew", 3, FarmOrder);
            summary.AddCount("Shipped", 5, EconomyOrder);
            summary.AddCount("Wages", 205, EconomyOrder);

            Assert.AreEqual(
                "Crops grew: 3\nShipped: 5\nWages: 205",
                DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason));
        }

        [Test]
        public void FormatLead_AwayForcedFlag_DoesNotShowNeighborLine()
        {
            DaySummary summary = CreateAway(2);
            Assert.IsTrue(summary.WasForced, "준비: 그동안 정산은 강제 취침으로 표시된다");

            string body = DaySummaryFormatter.FormatLead(TestStrings.English(), summary, DisplayStepMinutes);

            // 강제 취침의 문구도 잠든 시각도 그동안 화면에는 나오지 않는다.
            StringAssert.DoesNotContain("neighbor", body);
            StringAssert.DoesNotContain("Fell asleep", body);
        }

        [Test]
        public void FormatLines_OrdinaryDayWithFourCounts_ListsThemInOrder()
        {
            var summary = new DaySummary(1, 1320, false);
            summary.AddCount("Harvested", 1, FarmOrder);
            summary.AddCount("Crops grew", 2, FarmOrder);
            summary.AddCount("Shipped", 3, EconomyOrder);
            summary.AddCount("Wages", 75, EconomyOrder);

            Assert.AreEqual(
                "Harvested: 1\nCrops grew: 2\nShipped: 3\nWages: 75",
                DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason));
        }

        private static DaySummary CreateAway(int awayDays)
        {
            return DaySummary.CreateAway(FirstAwayDay, LeftAtMinute, awayDays);
        }
    }
}
