using System;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>계절이 들어가는 글자(시계의 날짜, 정산의 제목, 계절이 바뀐 정산의 끝줄)를 확인한다.</summary>
    public sealed class SeasonTextFormatterTests
    {
        private const int DaysPerSeason = 28;
        private const int BedtimeMinute = 1360;
        private const int LeftAtMinute = 600;
        private const string RestLine = "A restful day.";

        // 농사의 수 줄, 철 지난 작물의 줄(FarmController.OutOfSeasonLineOrder 와 같은 값), 출하의 줄이 쓰는 순서.
        private const int FarmOrder = 0;
        private const int OutOfSeasonOrder = 5;
        private const int EconomyOrder = 10;

        [TestCase(Season.Spring, "Spring")]
        [TestCase(Season.Summer, "Summer")]
        [TestCase(Season.Autumn, "Autumn")]
        [TestCase(Season.Winter, "Winter")]
        public void FormatSeason_Season_ReturnsEnglishName(Season season, string expected)
        {
            Assert.AreEqual(expected, ClockTextFormatter.FormatSeason(TestStrings.English(), season));
        }

        [Test]
        public void FormatSeason_UnknownValue_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ClockTextFormatter.FormatSeason(TestStrings.English(), (Season)9));
        }

        [TestCase(Season.Spring, 3, "Spring 3")]
        [TestCase(Season.Winter, 28, "Winter 28")]
        public void FormatDate_SeasonAndDay_JoinsWithOneSpace(Season season, int dayOfSeason, string expected)
        {
            Assert.AreEqual(expected, ClockTextFormatter.FormatDate(TestStrings.English(), season, dayOfSeason));
        }

        [TestCase(3, "Spring 3, Year 1")]
        [TestCase(29, "Summer 1, Year 1")]
        [TestCase(113, "Spring 1, Year 2")]
        [TestCase(999999, "Autumn 7, Year 8929")]
        public void FormatTitle_OrdinaryDay_ShowsSeasonDayAndYear(int endedDay, string expected)
        {
            var summary = new DaySummary(endedDay, BedtimeMinute, false);

            Assert.AreEqual(expected, DaySummaryFormatter.FormatTitle(TestStrings.English(), summary, DaysPerSeason));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FormatLines_WithinSeason_HasNoSeasonLine(bool isAway)
        {
            DaySummary summary = isAway
                ? DaySummary.CreateAway(4, LeftAtMinute, 3)
                : new DaySummary(3, BedtimeMinute, false);

            Assert.AreEqual(isAway ? string.Empty : RestLine, DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason));
        }

        [TestCase(28, "Summer has come.")]
        [TestCase(56, "Autumn has come.")]
        [TestCase(84, "Winter has come.")]
        [TestCase(112, "Spring has come.")]
        public void FormatLines_LastDayOfSeason_AppendsNextSeasonLine(int endedDay, string expectedLine)
        {
            var summary = new DaySummary(endedDay, BedtimeMinute, false);

            string lines = DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason);

            Assert.AreEqual(RestLine + "\n" + expectedLine, lines);
        }

        [TestCase(27)]
        [TestCase(55)]
        [TestCase(83)]
        [TestCase(111)]
        public void FormatLines_SecondToLastDayOfSeason_HasNoSeasonLine(int endedDay)
        {
            // 맞는 날은 그 계절의 마지막 날이다. 하루를 더 센 계산은 다음 계절이라고 한다.
            var summary = new DaySummary(endedDay, BedtimeMinute, false);

            string lines = DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason);

            Assert.AreEqual(RestLine, lines);
        }

        [Test]
        public void FormatLines_AwayAcrossSeason_AppendsLineAfterCounts()
        {
            DaySummary summary = DaySummary.CreateAway(27, LeftAtMinute, 3);

            // 줄의 자리는 더한 순서가 아니라 순서 값이 정한다. 일부러 가운데 줄을 먼저 더한다.
            summary.AddCount("Out of season", 1, OutOfSeasonOrder);
            summary.AddCount("Crops grew", 4, FarmOrder);
            summary.AddCount("Shipped", 2, EconomyOrder);

            string lines = DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason);

            Assert.AreEqual("Crops grew: 4\nOut of season: 1\nShipped: 2\nSummer has come.", lines);
        }

        [Test]
        public void FormatLines_AwayResumingOnLastDay_HasNoSeasonLine()
        {
            // 날 25 에서 사흘이 넘어가면 날 28 (봄의 마지막 날)에 깬다. 하루 어긋난 계산은 여름이라고 한다.
            DaySummary summary = DaySummary.CreateAway(25, LeftAtMinute, 3);

            string lines = DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason);

            Assert.AreEqual(string.Empty, lines);
        }

        [Test]
        public void FormatLines_AwayAcrossTwoSeasons_NamesOnlyTheLast()
        {
            // 날 26 에서 31일이 넘어가면 날 57 (가을의 첫날)이다. 지나친 여름은 말하지 않는다.
            DaySummary summary = DaySummary.CreateAway(26, LeftAtMinute, 31);

            string lines = DaySummaryFormatter.FormatLines(TestStrings.English(), summary, DaysPerSeason);

            Assert.AreEqual("Autumn has come.", lines);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Format_InvalidSeasonLength_Throws(int daysPerSeason)
        {
            var summary = new DaySummary(3, BedtimeMinute, false);
            DaySummary away = DaySummary.CreateAway(4, LeftAtMinute, 3);

            Assert.Throws<ArgumentOutOfRangeException>(() => DaySummaryFormatter.FormatTitle(TestStrings.English(), summary, daysPerSeason));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => DaySummaryFormatter.FormatLines(TestStrings.English(), summary, daysPerSeason));

            // 날짜가 들어가지 않는 그동안 정산이어도 던진다.
            Assert.Throws<ArgumentOutOfRangeException>(() => DaySummaryFormatter.FormatTitle(TestStrings.English(), away, daysPerSeason));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => DaySummaryFormatter.FormatLines(TestStrings.English(), away, daysPerSeason));
        }
    }
}
