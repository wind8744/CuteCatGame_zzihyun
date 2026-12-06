using System;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 축제의 장부와 "festival" 섹션 DTO 사이의 변환과 복원 검증을 Unity 오브젝트 없이 확인한다.
    /// 골든의 글자가 곧 파일 형식이다.
    /// </summary>
    public sealed class FestivalSaveCodecTests
    {
        // 새 게임.
        private const string NewGameGolden = "{\"_tickets\":0,\"_entryDay\":0,\"_entryScore\":0}";

        // 표 17장으로 봄 축제에서 당근을 내 1등(+12), 꽃병을 샀다(-8).
        private const string AfterFairGolden = "{\"_tickets\":21,\"_entryDay\":20,\"_entryScore\":60}";

        private const string FieldNamesJson = "{\"_tickets\":1,\"_entryDay\":2,\"_entryScore\":3}";
        private const string EmptyObjectJson = "{}";
        private const string NegativeTicketsJson = "{\"_tickets\":-1,\"_entryDay\":20,\"_entryScore\":60}";
        private const string NegativeEntryDayJson = "{\"_tickets\":21,\"_entryDay\":-1,\"_entryScore\":60}";
        private const string NegativeEntryScoreJson = "{\"_tickets\":21,\"_entryDay\":20,\"_entryScore\":-1}";

        private const int MaxTickets = 99;
        private const int TicketsOverMax = 150;
        private const int NoEntry = FestivalLedger.NoEntryDay;

        private const int TicketsBeforeFair = 17;
        private const int SpringFair = 20;
        private const int CarrotScore = 60;
        private const int FirstPrize = 12;
        private const int VaseCost = 8;
        private const int GoldenTickets = 21;

        // 던지는 복원 앞에 장부에 있던 값.
        private const int KeptTickets = 7;
        private const int KeptScore = 35;

        [Test]
        public void Capture_NewLedger_IsFirstGolden()
        {
            Assert.AreEqual(NewGameGolden, JsonUtility.ToJson(FestivalSaveCodec.Capture(CreateLedger())));
        }

        [Test]
        public void Capture_AfterEnterAndSpend_IsSecondGolden()
        {
            FestivalLedger ledger = CreateLedger();
            ledger.Restore(TicketsBeforeFair, NoEntry, 0);
            ledger.Enter(SpringFair, CarrotScore, FirstPrize);
            Assert.IsTrue(ledger.TrySpend(VaseCost));

            Assert.AreEqual(AfterFairGolden, JsonUtility.ToJson(FestivalSaveCodec.Capture(ledger)));
        }

        [Test]
        public void Capture_NullLedger_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => FestivalSaveCodec.Capture(null));
        }

        [Test]
        public void Restore_Golden_RoundTrips()
        {
            FestivalLedger ledger = CreateLedger();

            int clamped = FestivalSaveCodec.Restore(JsonUtility.FromJson<FestivalSaveData>(AfterFairGolden), ledger);

            Assert.AreEqual(0, clamped);
            AssertLedger(ledger, GoldenTickets, SpringFair, CarrotScore);
            Assert.AreEqual(AfterFairGolden, JsonUtility.ToJson(FestivalSaveCodec.Capture(ledger)));
        }

        [Test]
        public void Restore_NullData_Throws()
        {
            FestivalLedger ledger = CreateLedger();

            Assert.Throws<InvalidDataException>(() => FestivalSaveCodec.Restore(null, ledger));

            AssertLedger(ledger, 0, NoEntry, 0);
        }

        [Test]
        public void Restore_NegativeTickets_Throws()
        {
            AssertRestoreThrows(NegativeTicketsJson);
        }

        [Test]
        public void Restore_NegativeEntryDay_Throws()
        {
            AssertRestoreThrows(NegativeEntryDayJson);
        }

        [Test]
        public void Restore_NegativeEntryScore_Throws()
        {
            AssertRestoreThrows(NegativeEntryScoreJson);
        }

        [Test]
        public void Restore_TicketsOverMax_ClampsAndCountsOne()
        {
            FestivalLedger ledger = CreateLedger();

            int clamped = FestivalSaveCodec.Restore(new FestivalSaveData(TicketsOverMax, SpringFair, CarrotScore), ledger);

            Assert.AreEqual(1, clamped);
            AssertLedger(ledger, MaxTickets, SpringFair, CarrotScore);
        }

        [Test]
        public void Restore_Throwing_LeavesLedgerUntouched()
        {
            const int validTickets = 50;
            FestivalLedger ledger = CreateLedger();
            ledger.Restore(KeptTickets, SpringFair, KeptScore);

            // 표는 읽을 수 있는 값이고 날만 어긋났다. 표를 먼저 써 버리면 여기서 잡힌다.
            var data = new FestivalSaveData(validTickets, -1, CarrotScore);
            Assert.Throws<InvalidDataException>(() => FestivalSaveCodec.Restore(data, ledger));

            AssertLedger(ledger, KeptTickets, SpringFair, KeptScore);
        }

        [Test]
        public void Restore_EmptyObjectJson_IsNewLedger()
        {
            FestivalLedger ledger = CreateLedger();

            int clamped = FestivalSaveCodec.Restore(JsonUtility.FromJson<FestivalSaveData>(EmptyObjectJson), ledger);

            Assert.AreEqual(0, clamped);
            AssertLedger(ledger, 0, NoEntry, 0);
            Assert.AreEqual(NewGameGolden, JsonUtility.ToJson(FestivalSaveCodec.Capture(ledger)));
        }

        [Test]
        public void SaveData_DefaultConstructor_IsAllZero()
        {
            var data = new FestivalSaveData();

            Assert.AreEqual(0, data.Tickets);
            Assert.AreEqual(0, data.EntryDay);
            Assert.AreEqual(0, data.EntryScore);
        }

        [Test]
        public void SaveData_JsonFieldNames_AreStable()
        {
            const int tickets = 1;
            const int entryDay = 2;
            const int entryScore = 3;

            Assert.AreEqual(FieldNamesJson, JsonUtility.ToJson(new FestivalSaveData(tickets, entryDay, entryScore)));
        }

        private static FestivalLedger CreateLedger()
        {
            return new FestivalLedger(MaxTickets);
        }

        private static void AssertRestoreThrows(string json)
        {
            FestivalLedger ledger = CreateLedger();
            ledger.Restore(KeptTickets, SpringFair, KeptScore);
            FestivalSaveData data = JsonUtility.FromJson<FestivalSaveData>(json);

            Assert.Throws<InvalidDataException>(() => FestivalSaveCodec.Restore(data, ledger));

            AssertLedger(ledger, KeptTickets, SpringFair, KeptScore);
        }

        private static void AssertLedger(FestivalLedger ledger, int tickets, int entryDay, int entryScore)
        {
            Assert.AreEqual(tickets, ledger.Tickets, "표");
            Assert.AreEqual(entryDay, ledger.EntryDay, "출품한 날");
            Assert.AreEqual(entryScore, ledger.EntryScore, "출품 점수");
        }
    }
}
