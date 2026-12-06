using System;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 축제의 장부를 Unity 오브젝트 없이 확인한다: 표는 0 이상 상한 이하이고, 출품은 하루에 한 번이며 마지막 것만 남는다.
    /// 상한은 에셋에서 읽지 않고 여기에 적는다 (설계의 값과 같다).
    /// </summary>
    public sealed class FestivalLedgerTests
    {
        private const int MaxTickets = 99;
        private const int NoEntry = FestivalLedger.NoEntryDay;

        // 봄과 여름의 축제 날, 당근의 점수, 1등의 표.
        private const int SpringFair = 20;
        private const int SummerFair = 48;
        private const int CarrotScore = 60;
        private const int CatfishScore = 9;
        private const int FirstPrize = 12;
        private const int SecondPrize = 9;

        // 가게의 싼 값과 비싼 값.
        private const int CheapCost = 8;
        private const int DearCost = 16;

        [Test]
        public void Constructor_WithMaxBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FestivalLedger(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FestivalLedger(-1));
        }

        [Test]
        public void NewLedger_AfterConstruction_HasNoTicketsAndNoEntry()
        {
            FestivalLedger ledger = CreateLedger();

            Assert.AreEqual(0, ledger.Tickets);
            Assert.AreEqual(MaxTickets, ledger.MaxTickets);
            Assert.AreEqual(NoEntry, ledger.EntryDay);
            Assert.AreEqual(0, ledger.EntryScore);
            Assert.IsFalse(ledger.HasEntered(1));
        }

        [Test]
        public void Enter_FirstTime_AddsTicketsAndRecords()
        {
            FestivalLedger ledger = CreateLedger();

            int added = ledger.Enter(SpringFair, CarrotScore, FirstPrize);

            Assert.AreEqual(FirstPrize, added);
            AssertLedger(ledger, FirstPrize, SpringFair, CarrotScore);
            Assert.IsTrue(ledger.HasEntered(SpringFair));
        }

        [Test]
        public void Enter_NearMax_ClampsAndReturnsAdded()
        {
            const int nearMax = 95;
            FestivalLedger ledger = CreateLedger(nearMax, NoEntry, 0);

            int added = ledger.Enter(SpringFair, CarrotScore, FirstPrize);

            Assert.AreEqual(MaxTickets - nearMax, added);
            AssertLedger(ledger, MaxTickets, SpringFair, CarrotScore);
        }

        [Test]
        public void Enter_SameDayTwice_Throws()
        {
            FestivalLedger ledger = CreateLedger();
            ledger.Enter(SpringFair, CarrotScore, FirstPrize);

            Assert.Throws<InvalidOperationException>(() => ledger.Enter(SpringFair, CatfishScore, SecondPrize));

            AssertLedger(ledger, FirstPrize, SpringFair, CarrotScore);
        }

        [Test]
        public void Enter_OnLaterDay_OverwritesRecord()
        {
            FestivalLedger ledger = CreateLedger();
            ledger.Enter(SpringFair, CarrotScore, FirstPrize);

            int added = ledger.Enter(SummerFair, CatfishScore, SecondPrize);

            Assert.AreEqual(SecondPrize, added);
            AssertLedger(ledger, FirstPrize + SecondPrize, SummerFair, CatfishScore);
            Assert.IsTrue(ledger.HasEntered(SummerFair));
            Assert.IsFalse(ledger.HasEntered(SpringFair));
        }

        [Test]
        public void Enter_WithBadArguments_ThrowsAndChangesNothing()
        {
            const int tickets = 7;
            FestivalLedger ledger = CreateLedger(tickets, SpringFair, CarrotScore);

            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Enter(0, CatfishScore, SecondPrize), "날 0");
            AssertLedger(ledger, tickets, SpringFair, CarrotScore);

            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Enter(SummerFair, -1, SecondPrize), "점수 -1");
            AssertLedger(ledger, tickets, SpringFair, CarrotScore);

            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Enter(SummerFair, CatfishScore, -1), "표 -1");
            AssertLedger(ledger, tickets, SpringFair, CarrotScore);
        }

        [Test]
        public void HasEntered_OtherDayOrBelowOne_IsFalse()
        {
            FestivalLedger ledger = CreateLedger();
            ledger.Enter(SpringFair, CarrotScore, FirstPrize);

            Assert.IsFalse(ledger.HasEntered(SpringFair - 1));
            Assert.IsFalse(ledger.HasEntered(SpringFair + 1));
            Assert.IsFalse(ledger.HasEntered(0));
            Assert.IsFalse(ledger.HasEntered(-SpringFair));

            // 출품한 적이 없는 장부는 "없다는 날"에도 출품한 것이 아니다.
            Assert.IsFalse(CreateLedger().HasEntered(NoEntry));
        }

        [Test]
        public void TrySpend_WithEnough_SubtractsAndReturnsTrue()
        {
            const int tickets = 21;
            FestivalLedger ledger = CreateLedger(tickets, SpringFair, CarrotScore);

            Assert.IsTrue(ledger.TrySpend(CheapCost));
            AssertLedger(ledger, tickets - CheapCost, SpringFair, CarrotScore);

            Assert.IsTrue(ledger.TrySpend(CheapCost));
            AssertLedger(ledger, tickets - CheapCost - CheapCost, SpringFair, CarrotScore);
        }

        [Test]
        public void TrySpend_WithTooFew_ReturnsFalseAndKeeps()
        {
            const int tickets = 5;
            FestivalLedger ledger = CreateLedger(tickets, NoEntry, 0);

            Assert.IsFalse(ledger.TrySpend(CheapCost));
            Assert.AreEqual(tickets, ledger.Tickets);

            FestivalLedger empty = CreateLedger();
            Assert.IsFalse(empty.TrySpend(1));
            Assert.AreEqual(0, empty.Tickets);
        }

        [Test]
        public void TrySpend_ExactAmount_LeavesZero()
        {
            FestivalLedger ledger = CreateLedger(DearCost, NoEntry, 0);

            Assert.IsTrue(ledger.TrySpend(DearCost));
            Assert.AreEqual(0, ledger.Tickets);

            Assert.IsTrue(ledger.TrySpend(0));
            Assert.AreEqual(0, ledger.Tickets);
        }

        [Test]
        public void TrySpend_NegativeCost_Throws()
        {
            const int tickets = 21;
            FestivalLedger ledger = CreateLedger(tickets, NoEntry, 0);

            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.TrySpend(-1));

            Assert.AreEqual(tickets, ledger.Tickets);
        }

        [Test]
        public void Restore_InRange_SetsAllThree()
        {
            const int tickets = 21;
            FestivalLedger ledger = CreateLedger();

            bool clamped = ledger.Restore(tickets, SpringFair, CarrotScore);

            Assert.IsFalse(clamped);
            AssertLedger(ledger, tickets, SpringFair, CarrotScore);
        }

        [Test]
        public void Restore_OverMax_ClampsAndReturnsTrue()
        {
            const int overMax = 150;
            FestivalLedger ledger = CreateLedger();

            Assert.IsTrue(ledger.Restore(overMax, NoEntry, 0));
            Assert.AreEqual(MaxTickets, ledger.Tickets);

            // 상한과 같은 값은 자른 것이 아니다.
            Assert.IsFalse(CreateLedger().Restore(MaxTickets, NoEntry, 0));
        }

        [Test]
        public void Restore_FutureEntryDay_IsKeptButNotEnteredToday()
        {
            const int tickets = 5;
            FestivalLedger ledger = CreateLedger();

            ledger.Restore(tickets, SummerFair, CatfishScore);

            Assert.AreEqual(SummerFair, ledger.EntryDay);
            Assert.IsFalse(ledger.HasEntered(SpringFair));
            Assert.IsTrue(ledger.HasEntered(SummerFair));

            // 미래의 기록이 있어도 오늘의 출품은 막지 않는다.
            Assert.DoesNotThrow(() => ledger.Enter(SpringFair, CarrotScore, FirstPrize));
            AssertLedger(ledger, tickets + FirstPrize, SpringFair, CarrotScore);
        }

        private static FestivalLedger CreateLedger()
        {
            return new FestivalLedger(MaxTickets);
        }

        private static FestivalLedger CreateLedger(int tickets, int entryDay, int entryScore)
        {
            FestivalLedger ledger = CreateLedger();
            ledger.Restore(tickets, entryDay, entryScore);
            return ledger;
        }

        private static void AssertLedger(FestivalLedger ledger, int tickets, int entryDay, int entryScore)
        {
            Assert.AreEqual(tickets, ledger.Tickets, "표");
            Assert.AreEqual(entryDay, ledger.EntryDay, "출품한 날");
            Assert.AreEqual(entryScore, ledger.EntryScore, "출품 점수");
        }
    }
}
