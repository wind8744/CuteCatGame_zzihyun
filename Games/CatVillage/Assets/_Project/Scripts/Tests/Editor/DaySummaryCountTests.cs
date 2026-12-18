using System;
using CatGames.CatVillage.Core;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>하루 정산 값의 수 줄(합치기, 순서)과 앱을 꺼 둔 사이의 정산을 확인한다.</summary>
    public sealed class DaySummaryCountTests
    {
        private const string Harvested = "Harvested";
        private const string CropsGrew = "Crops grew";
        private const string Shipped = "Shipped";
        private const string Earned = "Earned";

        // 농사의 수 줄과 AddLine 의 줄이 쓰는 순서, 출하와 수입의 줄이 쓰는 순서.
        private const int FarmOrder = 0;
        private const int EconomyOrder = 10;

        // 그 사이의 두 순서: 수 줄 하나와, 그 줄과 출하의 줄 사이에 놓이는 글자 줄.
        private const int BelowOrder = 8;
        private const int BetweenOrder = 9;

        [Test]
        public void SetCount_SameLabelAgain_ReplacesInsteadOfSumming()
        {
            // S18 (G3): 그 아침의 상태를 적는 줄은 날을 모아도 더하지 않는다. 마지막에 적은 수가 남고, 줄의 자리는 처음 그대로다.
            DaySummary summary = CreateSummary();
            summary.SetCount(Harvested, 3, BelowOrder);
            summary.AddCount(Shipped, 2, EconomyOrder);
            summary.AddCount(CropsGrew, 4, FarmOrder);

            summary.SetCount(Harvested, 1, BelowOrder);

            Assert.AreEqual(3, summary.Lines.Count);
            Assert.AreEqual(CropsGrew, summary.Lines[0].Label);
            Assert.AreEqual(Harvested, summary.Lines[1].Label);
            Assert.AreEqual("1", summary.Lines[1].Value, "더해졌거나 바뀌지 않았다");
            Assert.AreEqual(Shipped, summary.Lines[2].Label);
        }

        [Test]
        public void SetCount_BelowOne_RemovesTheLineOrAddsNothing()
        {
            DaySummary summary = CreateSummary();
            summary.SetCount(Harvested, 0, BelowOrder);
            Assert.AreEqual(0, summary.Lines.Count, "0 인 수의 줄이 생겼다");

            summary.SetCount(Harvested, 2, BelowOrder);
            summary.AddCount(Shipped, 5, EconomyOrder);
            summary.SetCount(Harvested, 0, BelowOrder);

            Assert.AreEqual(1, summary.Lines.Count, "0 이 됐는데 줄이 남았다");
            Assert.AreEqual(Shipped, summary.Lines[0].Label);

            // 지운 뒤에 다시 놓으면 제 순서의 자리에 선다. 지운 줄의 뒤의 수 줄은 그대로 더해진다.
            summary.SetCount(Harvested, 7, BelowOrder);
            summary.AddCount(Shipped, 1, EconomyOrder);
            Assert.AreEqual(Harvested, summary.Lines[0].Label);
            Assert.AreEqual("7", summary.Lines[0].Value);
            Assert.AreEqual("6", summary.Lines[1].Value, "지운 줄의 뒤의 수 줄이 어긋났다");
        }

        [Test]
        public void SetCount_EmptyLabel_ThrowsAndTextLineOfSameLabelIsNotTouched()
        {
            DaySummary summary = CreateSummary();
            Assert.Throws<ArgumentException>(() => summary.SetCount(null, 1, BelowOrder));
            Assert.Throws<ArgumentException>(() => summary.SetCount(string.Empty, 1, BelowOrder));

            // 글자 줄은 수 줄이 아니다: 같은 label 이어도 바꾸거나 지우지 않는다.
            summary.AddLine(Harvested, "many");
            summary.SetCount(Harvested, 0, BelowOrder);
            Assert.AreEqual(1, summary.Lines.Count);
            Assert.AreEqual("many", summary.Lines[0].Value);
        }

        [Test]
        public void AddCount_NewLabel_AddsLineWithInvariantValue()
        {
            DaySummary summary = CreateSummary();

            summary.AddCount(Earned, 1234, EconomyOrder);

            // 자릿수 구분이 없는 글자다.
            Assert.AreEqual(1, summary.Lines.Count);
            AssertLine(summary, 0, Earned, "1234");
        }

        [Test]
        public void AddCount_SameLabelAgain_SumsIntoOneLine()
        {
            DaySummary summary = CreateSummary();

            summary.AddCount(CropsGrew, 2, FarmOrder);
            summary.AddCount(CropsGrew, 3, FarmOrder);

            Assert.AreEqual(1, summary.Lines.Count, "여러 날을 한 정산에 모으면 같은 라벨의 수가 합쳐진다");
            AssertLine(summary, 0, CropsGrew, "5");
        }

        [Test]
        public void AddCount_LowerOrderAddedLater_IsPlacedAbove()
        {
            DaySummary summary = CreateSummary();

            // 경제가 농사보다 먼저 불린 경우다. 줄의 순서는 구독 순서와 무관해야 한다.
            summary.AddCount(Shipped, 4, EconomyOrder);
            summary.AddCount(Earned, 100, EconomyOrder);
            summary.AddCount(Harvested, 1, FarmOrder);
            summary.AddCount(CropsGrew, 2, FarmOrder);

            Assert.AreEqual(4, summary.Lines.Count);
            AssertLine(summary, 0, Harvested, "1");
            AssertLine(summary, 1, CropsGrew, "2");
            AssertLine(summary, 2, Shipped, "4");
            AssertLine(summary, 3, Earned, "100");
        }

        [Test]
        public void AddCount_SameOrder_KeepsInsertionOrder()
        {
            DaySummary summary = CreateSummary();

            summary.AddCount("B", 1, FarmOrder);
            summary.AddCount("A", 1, FarmOrder);

            // 같은 순서 안에서는 글자 순이 아니라 더한 순서다.
            Assert.AreEqual(2, summary.Lines.Count);
            AssertLine(summary, 0, "B", "1");
            AssertLine(summary, 1, "A", "1");
        }

        [Test]
        public void AddLine_AfterEconomyCounts_IsPlacedAboveThem()
        {
            DaySummary summary = CreateSummary();
            summary.AddCount(Shipped, 1, EconomyOrder);

            summary.AddLine("Note", "x");

            Assert.AreEqual(2, summary.Lines.Count);
            AssertLine(summary, 0, "Note", "x");
            AssertLine(summary, 1, Shipped, "1");
        }

        [Test]
        public void AddLine_SameLabelAsCountLine_DoesNotMerge()
        {
            DaySummary summary = CreateSummary();
            summary.AddCount("Gifts", 1, FarmOrder);

            summary.AddLine("Gifts", "x");

            Assert.AreEqual(2, summary.Lines.Count, "글자 줄은 수 줄에 합쳐지지 않는다");
            AssertLine(summary, 0, "Gifts", "1");
            AssertLine(summary, 1, "Gifts", "x");

            summary.AddCount("Gifts", 2, FarmOrder);

            Assert.AreEqual(2, summary.Lines.Count, "수는 수 줄에만 더해진다");
            AssertLine(summary, 0, "Gifts", "3");
            AssertLine(summary, 1, "Gifts", "x");
        }

        [TestCase("", 1)]
        [TestCase("X", 0)]
        [TestCase("X", -1)]
        public void AddCount_InvalidArgument_ThrowsAndAddsNothing(string label, int count)
        {
            DaySummary summary = CreateSummary();

            // 수가 범위 밖이면 ArgumentOutOfRangeException 이다. 그것도 ArgumentException 으로 잡힌다.
            Assert.Catch<ArgumentException>(() => summary.AddCount(label, count, FarmOrder));

            Assert.AreEqual(0, summary.Lines.Count, "던진 호출은 줄을 더하지 않는다");
        }

        [Test]
        public void AddCount_SumAboveIntMax_Saturates()
        {
            DaySummary summary = CreateSummary();

            summary.AddCount(Earned, int.MaxValue, EconomyOrder);
            summary.AddCount(Earned, 5, EconomyOrder);

            Assert.AreEqual(1, summary.Lines.Count);
            AssertLine(summary, 0, Earned, "2147483647");
        }

        [Test]
        public void AddCount_MergedLine_KeepsItsFirstPosition()
        {
            DaySummary summary = CreateSummary();

            summary.AddCount("A", 1, FarmOrder);
            summary.AddCount("B", 1, FarmOrder);
            summary.AddCount("A", 1, EconomyOrder);

            // 합쳐질 때의 순서 값은 무시된다. 줄은 처음 놓인 자리에 남는다.
            Assert.AreEqual(2, summary.Lines.Count);
            AssertLine(summary, 0, "A", "2");
            AssertLine(summary, 1, "B", "1");
        }

        [Test]
        public void AddLine_WithOrder_SitsBetweenCountLines()
        {
            DaySummary summary = CreateSummary();
            summary.AddCount("A", 1, BelowOrder);
            summary.AddCount("B", 1, EconomyOrder);

            summary.AddLine("X", string.Empty, BetweenOrder);

            Assert.AreEqual(3, summary.Lines.Count);
            AssertLine(summary, 0, "A", "1");
            AssertLine(summary, 1, "X", string.Empty);
            AssertLine(summary, 2, "B", "1");

            summary.AddCount("A", 2, BelowOrder);

            // 수는 수 줄에만 더해진다. 글자 줄은 한 줄 그대로고 값이 비어 있다.
            Assert.AreEqual(3, summary.Lines.Count);
            AssertLine(summary, 0, "A", "3");
            AssertLine(summary, 1, "X", string.Empty);
            AssertLine(summary, 2, "B", "1");
        }

        [Test]
        public void AddLine_WithoutOrder_UsesDefaultOrder()
        {
            DaySummary summary = CreateSummary();
            summary.AddCount("B", 1, EconomyOrder);

            summary.AddLine("X", "v");

            Assert.AreEqual(2, summary.Lines.Count);
            AssertLine(summary, 0, "X", "v");
            AssertLine(summary, 1, "B", "1");
        }

        [Test]
        public void CreateAway_ThreeDays_IsAwayAndForced()
        {
            DaySummary summary = DaySummary.CreateAway(4, 600, 3);

            Assert.AreEqual(3, summary.AwayDays);
            Assert.IsTrue(summary.IsAway);
            Assert.IsTrue(summary.WasForced, "집에서 깨어난다");
            Assert.AreEqual(4, summary.EndedDay);
            Assert.AreEqual(600, summary.SleptAtMinute);
        }

        [Test]
        public void CreateAway_DaysBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => DaySummary.CreateAway(4, 600, 0));
        }

        [Test]
        public void Constructor_OrdinaryDay_IsNotAway()
        {
            DaySummary summary = CreateSummary();

            Assert.AreEqual(0, summary.AwayDays);
            Assert.IsFalse(summary.IsAway);
        }

        // 평소의 하루 정산: 3일째, 22:40 에 스스로 잠들었다.
        private static DaySummary CreateSummary()
        {
            return new DaySummary(3, 1360, false);
        }

        private static void AssertLine(DaySummary summary, int index, string label, string value)
        {
            Assert.AreEqual(label, summary.Lines[index].Label, "줄의 라벨");
            Assert.AreEqual(value, summary.Lines[index].Value, "줄의 값");
        }
    }
}
