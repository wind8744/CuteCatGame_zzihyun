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

        // 농사의 수 줄이 쓰는 순서, 출하와 수입의 줄이 쓰는 순서.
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
        public void FormatBody_AwayOneDay_UsesSingular()
        {
            DaySummary summary = CreateAway(1);

            Assert.AreEqual("1 day passed.", DaySummaryFormatter.FormatBody(TestStrings.English(), summary, DisplayStepMinutes));
        }

        [Test]
        public void FormatBody_AwayThreeDays_UsesPlural()
        {
            DaySummary summary = CreateAway(3);

            Assert.AreEqual("3 days passed.", DaySummaryFormatter.FormatBody(TestStrings.English(), summary, DisplayStepMinutes));
        }

        [Test]
        public void FormatBody_AwayWithCounts_AppendsLinesInOrder()
        {
            DaySummary summary = CreateAway(2);
            summary.AddCount("Crops grew", 3, FarmOrder);
            summary.AddCount("Shipped", 5, EconomyOrder);
            summary.AddCount("Earned", 205, EconomyOrder);

            Assert.AreEqual(
                "2 days passed.\nCrops grew: 3\nShipped: 5\nEarned: 205",
                DaySummaryFormatter.FormatBody(TestStrings.English(), summary, DisplayStepMinutes));
        }

        [Test]
        public void FormatBody_AwayForcedFlag_DoesNotShowNeighborLine()
        {
            DaySummary summary = CreateAway(2);
            Assert.IsTrue(summary.WasForced, "준비: 그동안 정산은 강제 취침으로 표시된다");

            string body = DaySummaryFormatter.FormatBody(TestStrings.English(), summary, DisplayStepMinutes);

            // 강제 취침의 문구도 잠든 시각도 그동안 화면에는 나오지 않는다.
            StringAssert.DoesNotContain("neighbor", body);
            StringAssert.DoesNotContain("Fell asleep", body);
        }

        [Test]
        public void FormatBody_OrdinaryDayWithFourCounts_ListsThemBelowBedtime()
        {
            var summary = new DaySummary(1, 1320, false);
            summary.AddCount("Harvested", 1, FarmOrder);
            summary.AddCount("Crops grew", 2, FarmOrder);
            summary.AddCount("Shipped", 3, EconomyOrder);
            summary.AddCount("Earned", 75, EconomyOrder);

            Assert.AreEqual(
                "Fell asleep at 22:00.\nHarvested: 1\nCrops grew: 2\nShipped: 3\nEarned: 75",
                DaySummaryFormatter.FormatBody(TestStrings.English(), summary, DisplayStepMinutes));
        }

        private static DaySummary CreateAway(int awayDays)
        {
            return DaySummary.CreateAway(FirstAwayDay, LeftAtMinute, awayDays);
        }
    }
}
