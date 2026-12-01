using System.Globalization;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>가구 창이 값 칸에 찍는 글자("가진 수/필요 수" 와 값의 숫자)를 확인한다. 가진 수는 두 자리까지만 보이고, 기기의 문화권이 달라도 아라비아 숫자다.</summary>
    public sealed class FurniturePanelTests
    {
        // 아라비아 숫자가 아닌 자릿수를 쓸 수 있는 문화권.
        private const string OtherDigitsCultureName = "ar-SA";

        private const int ExpansionPrice = 5000;
        private const string ExpansionPriceText = "5000";

        // 칸의 폭은 "99/10" 까지다. 그보다 많이 가졌으면 99 로, 음수는 0 으로 적는다. 필요 수는 그대로 적는다.
        [TestCase(2, 3, "2/3")]
        [TestCase(150, 6, "99/6")]
        [TestCase(-1, 2, "0/2")]
        [TestCase(0, 10, "0/10")]
        public void FormatCount_ClampsHaveBetweenZeroAndNinetyNine(int have, int need, string expected)
        {
            Assert.AreEqual(expected, FurniturePanel.FormatCount(have, need));
        }

        [Test]
        public void FormatPrice_UsesInvariantDigits()
        {
            CultureInfo previous = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo(OtherDigitsCultureName);
            try
            {
                Assert.AreEqual(ExpansionPriceText, FurniturePanel.FormatPrice(ExpansionPrice));
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }
    }
}
