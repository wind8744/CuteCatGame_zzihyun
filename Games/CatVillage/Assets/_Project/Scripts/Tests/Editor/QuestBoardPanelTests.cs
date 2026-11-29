using System.Globalization;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>게시판 창이 줄에 찍는 "낸 수 / 필요 수" 의 글자를 확인한다. 기기의 문화권이 달라도 아라비아 숫자다.</summary>
    public sealed class QuestBoardPanelTests
    {
        // 아라비아 숫자가 아닌 자릿수를 쓸 수 있는 문화권.
        private const string OtherDigitsCultureName = "ar-SA";

        private const int NothingDelivered = 0;
        private const int TenRequired = 10;
        private const string ZeroOfTenText = "0 / 10";

        private const int AllCoins = 500;
        private const string AllCoinsText = "500 / 500";

        [Test]
        public void FormatProgress_ZeroOfTen_IsGolden()
        {
            Assert.AreEqual(ZeroOfTenText, QuestBoardPanel.FormatProgress(NothingDelivered, TenRequired));
        }

        [Test]
        public void FormatProgress_LargeNumbers_UseInvariantDigits()
        {
            CultureInfo previous = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo(OtherDigitsCultureName);
            try
            {
                Assert.AreEqual(AllCoinsText, QuestBoardPanel.FormatProgress(AllCoins, AllCoins));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }
    }
}
