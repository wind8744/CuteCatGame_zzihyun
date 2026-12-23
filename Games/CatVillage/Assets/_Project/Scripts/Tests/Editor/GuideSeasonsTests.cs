using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>제철의 남은 날 (M10f S3). 한 해는 28일의 네 계절이고 봄이 첫 비트다.</summary>
    public sealed class GuideSeasonsTests
    {
        private const int DaysPerSeason = 28;
        private const int SpringAndSummer = 0b0011;
        private const int SpringAndAutumn = 0b0101;
        private const int WinterAndSpring = 0b1001;
        private const int EverySeason = 0b1111;

        [TestCase(SpringAndSummer, 1, 56)]
        [TestCase(SpringAndSummer, 28, 29)]
        [TestCase(SpringAndSummer, 56, 1)]
        [TestCase(SpringAndSummer, 57, 0)]
        [TestCase(SpringAndAutumn, 1, 28)]
        [TestCase(SpringAndAutumn, 29, 0)]
        [TestCase(SpringAndAutumn, 57, 28)]
        [TestCase(WinterAndSpring, 85, 56)]
        [TestCase(WinterAndSpring, 113, 28)]
        [TestCase(SpringAndSummer, 113, 56)]
        [TestCase(0, 1, 0)]
        [TestCase(EverySeason, 200, GuideSeasons.Always)]
        public void CountDaysLeft_CountsTodayAndCrossesSeasons(int mask, int day, int expected)
        {
            Assert.AreEqual(expected, GuideSeasons.CountDaysLeft(mask, day, DaysPerSeason));
        }

        [TestCase(26, true)]
        [TestCase(27, false)]
        [TestCase(28, false)]
        [TestCase(29, false)]
        public void CanRipen_ThreeDayCropAtTheEndOfSpring(int day, bool expected)
        {
            // 26, 27, 28일의 밤에 자란다. 다 자란 것은 여름이 되어도 남는다.
            Assert.AreEqual(expected, GuideSeasons.CanRipen(SpringAndAutumn, day, DaysPerSeason, 3));
        }
    }
}
