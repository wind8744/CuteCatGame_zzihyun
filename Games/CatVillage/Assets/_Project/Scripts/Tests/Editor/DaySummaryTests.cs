using System;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>하루 정산 값에 줄을 더하는 규칙을 확인한다.</summary>
    public sealed class DaySummaryTests
    {
        private static DaySummary CreateSummary()
        {
            return new DaySummary(3, 1360, false);
        }

        [Test]
        public void AddLine_KeepsInsertionOrder()
        {
            DaySummary summary = CreateSummary();
            Assert.AreEqual(0, summary.Lines.Count);

            summary.AddLine("Shipped", "+320");
            summary.AddLine("Harvested", "12");
            summary.AddLine("Alpha", "1");

            Assert.AreEqual(3, summary.Lines.Count);
            Assert.AreEqual("Shipped", summary.Lines[0].Label);
            Assert.AreEqual("+320", summary.Lines[0].Value);
            Assert.AreEqual("Harvested", summary.Lines[1].Label);
            Assert.AreEqual("12", summary.Lines[1].Value);
            Assert.AreEqual("Alpha", summary.Lines[2].Label);
            Assert.AreEqual("1", summary.Lines[2].Value);
        }

        [Test]
        public void AddLine_EmptyLabel_Throws()
        {
            DaySummary summary = CreateSummary();

            Assert.Throws<ArgumentException>(() => summary.AddLine(null, "1"));
            Assert.Throws<ArgumentException>(() => summary.AddLine(string.Empty, "1"));

            Assert.AreEqual(0, summary.Lines.Count, "던진 호출은 줄을 더하지 않는다");
        }

        [Test]
        public void AddLine_NullValue_BecomesEmpty()
        {
            DaySummary summary = CreateSummary();

            summary.AddLine("Note", null);

            Assert.AreEqual(1, summary.Lines.Count);
            Assert.AreEqual("Note", summary.Lines[0].Label);
            Assert.AreEqual(string.Empty, summary.Lines[0].Value);
        }

        [Test]
        public void AddCoinsEarned_SeveralDays_SumsWithoutAddingLines()
        {
            DaySummary summary = CreateSummary();
            Assert.AreEqual(0, summary.CoinsEarned, "새 정산에는 번 것이 없다");

            summary.AddCoinsEarned(25);
            summary.AddCoinsEarned(40);

            Assert.AreEqual(65, summary.CoinsEarned);
            Assert.AreEqual(0, summary.Lines.Count, "번 것은 줄이 아니다 (줄은 경제의 주인이 따로 더한다)");
        }

        [Test]
        public void SetItemsBrought_SeveralDays_KeepsTheLast()
        {
            DaySummary summary = CreateSummary();
            Assert.AreEqual(0, summary.ItemsBrought);

            summary.SetItemsBrought(3);
            summary.SetItemsBrought(5);
            Assert.AreEqual(5, summary.ItemsBrought);

            summary.SetItemsBrought(-2);
            Assert.AreEqual(0, summary.ItemsBrought, "상자가 줄었으면 새로 가져온 것이 없다");
        }

        [Test]
        public void AddCoinsEarned_NotPositive_ThrowsAndKeepsSum()
        {
            DaySummary summary = CreateSummary();
            summary.AddCoinsEarned(10);

            Assert.Throws<ArgumentOutOfRangeException>(() => summary.AddCoinsEarned(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => summary.AddCoinsEarned(-5));
            Assert.AreEqual(10, summary.CoinsEarned);
        }

        [Test]
        public void AddCoinsEarned_PastIntMax_StopsAtIntMax()
        {
            DaySummary summary = CreateSummary();
            summary.AddCoinsEarned(int.MaxValue);
            summary.AddCoinsEarned(1);

            Assert.AreEqual(int.MaxValue, summary.CoinsEarned);
        }
    }
}
