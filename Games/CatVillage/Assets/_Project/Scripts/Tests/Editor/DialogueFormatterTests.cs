using System;
using CatGames.CatVillage.UI;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>대사 창 본문의 문장을 확인한다.</summary>
    public sealed class DialogueFormatterTests
    {
        private const int MaxLevel = 5;

        [Test]
        public void FormatBody_LineAndLevel_AppendsFriendshipLine()
        {
            Assert.AreEqual("Hello.\nFriendship 2 / 5", DialogueFormatter.FormatBody(TestStrings.English(), "Hello.", 2, MaxLevel));
        }

        [Test]
        public void FormatBody_ZeroAndMaxLevel_ShowsBothNumbers()
        {
            Assert.AreEqual("A\nFriendship 0 / 5", DialogueFormatter.FormatBody(TestStrings.English(), "A", 0, MaxLevel));
            Assert.AreEqual("A\nFriendship 5 / 5", DialogueFormatter.FormatBody(TestStrings.English(), "A", MaxLevel, MaxLevel));
        }

        [Test]
        public void FormatBody_NullLine_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => DialogueFormatter.FormatBody(TestStrings.English(), null, 0, MaxLevel));
        }
    }
}
