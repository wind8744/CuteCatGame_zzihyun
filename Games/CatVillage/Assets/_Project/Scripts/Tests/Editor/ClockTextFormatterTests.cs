using System;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    public sealed class ClockTextFormatterTests
    {
        private const int DisplayStepMinutes = 10;

        [TestCase(360, "06:00")]
        [TestCase(615, "10:15")]
        [TestCase(1439, "23:59")]
        [TestCase(1440, "24:00")]
        [TestCase(0, "00:00")]
        [TestCase(-5, "00:00")]
        public void FormatTime_PadsWithZeros(int minuteOfDay, string expected)
        {
            Assert.AreEqual(expected, ClockTextFormatter.FormatTime(minuteOfDay));
        }

        [TestCase(615, 10, 610)]
        [TestCase(360, 10, 360)]
        [TestCase(1440, 10, 1440)]
        [TestCase(617, 1, 617)]
        public void FloorToStep_RoundsDown(int minuteOfDay, int stepMinutes, int expected)
        {
            Assert.AreEqual(expected, ClockTextFormatter.FloorToStep(minuteOfDay, stepMinutes));
        }

        [Test]
        public void FloorToStep_InvalidStep_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ClockTextFormatter.FloorToStep(615, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => ClockTextFormatter.FloorToStep(615, -1));
        }

        [TestCase(Season.Spring, 1, 360, "Spring 1  06:00")]
        [TestCase(Season.Spring, 3, 615, "Spring 3  10:10")]
        [TestCase(Season.Autumn, 12, 1440, "Autumn 12  24:00")]
        [TestCase(Season.Winter, 28, 1440, "Winter 28  24:00")]
        public void FormatClock_SeasonDayAndMinute_UsesFlooredTime(
            Season season, int dayOfSeason, int minuteOfDay, string expected)
        {
            Assert.AreEqual(
                expected, ClockTextFormatter.FormatClock(TestStrings.English(), season, dayOfSeason, minuteOfDay, DisplayStepMinutes));
        }
    }
}
