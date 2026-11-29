using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>요리 창이 재료 칸에 찍는 "가진 수/필요 수" 의 글자를 확인한다. 가진 수는 두 자리까지만 보인다.</summary>
    public sealed class KitchenPanelTests
    {
        [Test]
        public void FormatCount_TwoOfThree_IsGolden()
        {
            Assert.AreEqual("2/3", KitchenPanel.FormatCount(2, 3));
            Assert.AreEqual("0/1", KitchenPanel.FormatCount(0, 1));
        }

        [Test]
        public void FormatCount_OutOfRangeHave_IsClamped()
        {
            // 칸의 폭은 "99/3" 까지다. 그보다 많이 가졌으면 99 로, 음수는 0 으로 적는다.
            Assert.AreEqual("99/3", KitchenPanel.FormatCount(250, 3));
            Assert.AreEqual("0/2", KitchenPanel.FormatCount(-4, 2));
        }
    }
}
