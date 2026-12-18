using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 공방의 장부와 "atelier" 섹션 DTO 사이의 변환과 복원 검증을 Unity 오브젝트 없이 확인한다 (M11b S10).
    /// 던지는 것은 섹션 전체가 뜻이 없을 때뿐이고, 기록 하나가 틀리면 그 기록만 버린다 (지은 단계와 나머지 칸은 남는다).
    /// </summary>
    public sealed class AtelierSaveCodecTests
    {
        // 한 번 통과한 뒤에는 고치지 않는다. 바꾸려면 섹션 버전을 올린다.
        // 버전 1: 새 게임의 atelier 섹션 (공방이 없고 빈 칸).
        private const string NewGameGolden = "{\"_level\":0,\"_slots\":[]}";

        // 버전 1: 2 단계의 공방에 날 10 에 치즈 통, 절임 항아리, 숙성 선반 순서로 넣은 뒤.
        private const string LoadedGolden =
            "{\"_level\":2,\"_slots\":["
            + "{\"_stationId\":\"CheeseVat\",\"_itemId\":\"Cheese\",\"_readyDay\":11},"
            + "{\"_stationId\":\"PickleJar\",\"_itemId\":\"PickledEgg\",\"_readyDay\":11},"
            + "{\"_stationId\":\"AgingShelf\",\"_itemId\":\"AgedCheese\",\"_readyDay\":12}"
            + "]}";

        private const int CurrentVersion = 1;

        private const string CheeseVatId = "CheeseVat";
        private const string PickleJarId = "PickleJar";
        private const string AgingShelfId = "AgingShelf";
        private const string CheeseId = "Cheese";
        private const string PickledEggId = "PickledEgg";
        private const string AgedCheeseId = "AgedCheese";

        private const int CheeseVat = 0;
        private const int PickleJar = 1;
        private const int AgingShelf = 2;

        private const int OneNight = 1;
        private const int TwoNights = 2;
        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int MaxLevel = 2;
        private const int FirstLevelSlots = 2;
        private const int SecondLevelSlots = 4;
        private const int LoadDay = 10;

        // 정상 저장에는 없는 먼 날.
        private const int FarDay = 5000;

        [Test]
        public void CurrentVersion_IsOne()
        {
            Assert.AreEqual(CurrentVersion, AtelierSaveCodec.CurrentVersion);
        }

        [Test]
        public void Capture_NewLedger_MatchesGolden()
        {
            string json = JsonUtility.ToJson(AtelierSaveCodec.Capture(CreateLedger()));

            Assert.AreEqual(NewGameGolden, json);
        }

        [Test]
        public void Capture_LoadedLedger_MatchesGolden()
        {
            string json = JsonUtility.ToJson(AtelierSaveCodec.Capture(CreateLoadedLedger()));

            Assert.AreEqual(LoadedGolden, json);
        }

        [Test]
        public void Restore_LoadedGolden_RoundTripsToTheSameText()
        {
            AtelierLedger restored = CreateLedger();

            int dropped = AtelierSaveCodec.Restore(JsonUtility.FromJson<AtelierSaveData>(LoadedGolden), restored);

            Assert.AreEqual(0, dropped);
            Assert.AreEqual(MaxLevel, restored.Level);
            Assert.AreEqual(3, restored.SlotCount);
            Assert.AreEqual(1, restored.CountReady(CheeseVat, LoadDay + OneNight));
            Assert.AreEqual(0, restored.CountReady(AgingShelf, LoadDay + OneNight));
            Assert.AreEqual(1, restored.CountReady(AgingShelf, LoadDay + TwoNights));
            Assert.AreEqual(LoadedGolden, JsonUtility.ToJson(AtelierSaveCodec.Capture(restored)));
        }

        [Test]
        public void Restore_NewGameGolden_IsBaseLevelAndEmpty()
        {
            AtelierLedger restored = CreateLedger();

            int dropped = AtelierSaveCodec.Restore(JsonUtility.FromJson<AtelierSaveData>(NewGameGolden), restored);

            Assert.AreEqual(0, dropped);
            Assert.AreEqual(BaseLevel, restored.Level);
            Assert.AreEqual(0, restored.SlotCount);
        }

        [Test]
        public void Restore_MissingSlotList_IsEmptyList()
        {
            AtelierLedger restored = CreateLedger();

            int dropped = AtelierSaveCodec.Restore(new AtelierSaveData(FirstLevel, null), restored);

            Assert.AreEqual(0, dropped);
            Assert.AreEqual(FirstLevel, restored.Level);
            Assert.AreEqual(0, restored.SlotCount);
        }

        [Test]
        public void Restore_NullData_ThrowsAndLeavesTargetUntouched()
        {
            AtelierLedger restored = CreateLedger();

            Assert.Throws<InvalidDataException>(() => AtelierSaveCodec.Restore(null, restored));

            Assert.AreEqual(BaseLevel, restored.Level);
            Assert.AreEqual(0, restored.SlotCount);
        }

        [Test]
        public void Restore_NegativeLevel_ThrowsAndLeavesTargetUntouched()
        {
            AtelierLedger restored = CreateLedger();
            var data = new AtelierSaveData(-1, Slots(new AtelierSlotSaveData(CheeseVatId, CheeseId, LoadDay)));

            Assert.Throws<InvalidDataException>(() => AtelierSaveCodec.Restore(data, restored));

            Assert.AreEqual(BaseLevel, restored.Level);
            Assert.AreEqual(0, restored.SlotCount);
        }

        [Test]
        public void Restore_LevelBeyondMax_IsCutToMaxAndKeepsSlots()
        {
            AtelierLedger restored = CreateLedger();
            var data = new AtelierSaveData(MaxLevel + 3, Slots(new AtelierSlotSaveData(AgingShelfId, AgedCheeseId, LoadDay)));

            int dropped = AtelierSaveCodec.Restore(data, restored);

            // 단계를 고친 것은 버린 기록으로 세지 않는다 (주인이 두 단계를 견주어 안다).
            Assert.AreEqual(0, dropped);
            Assert.AreEqual(MaxLevel, restored.Level);
            Assert.AreEqual(1, restored.SlotCount);
        }

        // 기록 하나가 틀린 저장: 그 기록만 버리고, 지은 단계와 앞뒤의 기록은 그대로 읽는다.
        [TestCase("Loom", CheeseId, 11, TestName = "Restore_UnknownStation_DropsOnlyThatRecord")]
        [TestCase("", CheeseId, 11, TestName = "Restore_EmptyStation_DropsOnlyThatRecord")]
        [TestCase(CheeseVatId, "Yarn", 11, TestName = "Restore_UnknownItem_DropsOnlyThatRecord")]
        [TestCase(CheeseVatId, "", 11, TestName = "Restore_EmptyItem_DropsOnlyThatRecord")]
        [TestCase(CheeseVatId, PickledEggId, 11, TestName = "Restore_ItemOfAnotherStation_DropsOnlyThatRecord")]
        [TestCase(CheeseVatId, CheeseId, 0, TestName = "Restore_ZeroReadyDay_DropsOnlyThatRecord")]
        [TestCase(CheeseVatId, CheeseId, -4, TestName = "Restore_NegativeReadyDay_DropsOnlyThatRecord")]
        public void Restore_OneBadRecord_DropsOnlyThatRecord(string stationId, string itemId, int readyDay)
        {
            AtelierLedger restored = CreateLedger();
            var data = new AtelierSaveData(
                MaxLevel,
                Slots(
                    new AtelierSlotSaveData(PickleJarId, PickledEggId, LoadDay + OneNight),
                    new AtelierSlotSaveData(stationId, itemId, readyDay),
                    new AtelierSlotSaveData(AgingShelfId, AgedCheeseId, LoadDay + TwoNights)));

            int dropped = AtelierSaveCodec.Restore(data, restored);

            Assert.AreEqual(1, dropped);
            Assert.AreEqual(MaxLevel, restored.Level, "기록 하나 때문에 지은 단계를 잃었다");
            Assert.AreEqual(2, restored.SlotCount, "기록 하나 때문에 나머지 칸을 잃었다");
            Assert.AreEqual(PickleJar, restored.GetSlotStation(0));
            Assert.AreEqual(LoadDay + OneNight, restored.GetSlotReadyDay(0));
            Assert.AreEqual(AgingShelf, restored.GetSlotStation(1));
            Assert.AreEqual(AgedCheeseId, restored.GetSlotItemId(1));
            Assert.AreEqual(LoadDay + TwoNights, restored.GetSlotReadyDay(1));
        }

        [Test]
        public void Restore_NullRecord_DropsOnlyThatRecord()
        {
            AtelierLedger restored = CreateLedger();
            var data = new AtelierSaveData(
                FirstLevel, Slots(null, new AtelierSlotSaveData(CheeseVatId, CheeseId, LoadDay)));

            int dropped = AtelierSaveCodec.Restore(data, restored);

            Assert.AreEqual(1, dropped);
            Assert.AreEqual(FirstLevel, restored.Level);
            Assert.AreEqual(1, restored.SlotCount);
        }

        [Test]
        public void Restore_EveryRecordBad_KeepsTheLevel()
        {
            AtelierLedger restored = CreateLedger();
            var data = new AtelierSaveData(
                MaxLevel,
                Slots(
                    new AtelierSlotSaveData("Loom", "Yarn", LoadDay),
                    new AtelierSlotSaveData(CheeseVatId, CheeseId, 0)));

            int dropped = AtelierSaveCodec.Restore(data, restored);

            Assert.AreEqual(2, dropped);
            Assert.AreEqual(MaxLevel, restored.Level, "기록이 전부 틀려도 값을 치른 단계는 남는다");
            Assert.AreEqual(0, restored.SlotCount);
        }

        [Test]
        public void Restore_MoreRecordsThanSlots_KeepsThemAll()
        {
            // 칸은 둘 (1 단계의 치즈 통) 인데 기록이 셋: 버리지 않는다 (꺼낼 수 있어야 한다). 순서도 그대로다.
            AtelierLedger restored = CreateLedger();
            var data = new AtelierSaveData(
                FirstLevel,
                Slots(
                    new AtelierSlotSaveData(CheeseVatId, CheeseId, 11),
                    new AtelierSlotSaveData(CheeseVatId, CheeseId, 12),
                    new AtelierSlotSaveData(CheeseVatId, CheeseId, 13)));

            int dropped = AtelierSaveCodec.Restore(data, restored);

            Assert.AreEqual(0, dropped);
            Assert.AreEqual(FirstLevelSlots + 1, restored.CountFilled(CheeseVat));
            Assert.AreEqual(0, restored.CountFree(CheeseVat));
            Assert.AreEqual(JsonUtility.ToJson(data), JsonUtility.ToJson(AtelierSaveCodec.Capture(restored)));
        }

        [Test]
        public void Restore_RecordsAtBaseLevel_KeepsThemWithoutRaisingTheLevel()
        {
            // 공방이 없는 단계인데 든 것이 있는 저장 (정상 저장에는 없다): 기록 때문에 단계를 올리지 않고, 든 것은 꺼낼 수 있게 남긴다.
            AtelierLedger restored = CreateLedger();
            var data = new AtelierSaveData(BaseLevel, Slots(new AtelierSlotSaveData(AgingShelfId, AgedCheeseId, LoadDay)));

            int dropped = AtelierSaveCodec.Restore(data, restored);

            Assert.AreEqual(0, dropped);
            Assert.AreEqual(BaseLevel, restored.Level);
            Assert.AreEqual(1, restored.CountReady(AgingShelf, LoadDay));
        }

        [Test]
        public void Restore_FarReadyDay_IsKeptAsWritten()
        {
            // 코덱은 오늘이 며칠인지 모른다. 너무 먼 날은 주인이 날짜를 안 뒤에 당긴다 (AtelierLedger.PullReadyDays).
            AtelierLedger restored = CreateLedger();
            var data = new AtelierSaveData(FirstLevel, Slots(new AtelierSlotSaveData(CheeseVatId, CheeseId, FarDay)));

            int dropped = AtelierSaveCodec.Restore(data, restored);

            Assert.AreEqual(0, dropped);
            Assert.AreEqual(FarDay, restored.GetSlotReadyDay(0));
        }

        [Test]
        public void CaptureAndRestore_NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => AtelierSaveCodec.Capture(null));
            Assert.Throws<ArgumentNullException>(
                () => AtelierSaveCodec.Restore(new AtelierSaveData(BaseLevel, new List<AtelierSlotSaveData>()), null));
        }

        private static List<AtelierSlotSaveData> Slots(params AtelierSlotSaveData[] slots)
        {
            return new List<AtelierSlotSaveData>(slots);
        }

        // 에셋의 표와 같은 모양의 빈 장부 (0 단계).
        private static AtelierLedger CreateLedger()
        {
            var stations = new[]
            {
                new AtelierStation(CheeseVatId, CheeseId, OneNight, new[] { FirstLevelSlots, SecondLevelSlots }),
                new AtelierStation(PickleJarId, PickledEggId, OneNight, new[] { FirstLevelSlots, SecondLevelSlots }),
                new AtelierStation(AgingShelfId, AgedCheeseId, TwoNights, new[] { 0, SecondLevelSlots }),
            };
            return new AtelierLedger(stations, MaxLevel);
        }

        private static AtelierLedger CreateLoadedLedger()
        {
            AtelierLedger ledger = CreateLedger();
            ledger.SetLevel(MaxLevel);
            Assert.IsTrue(ledger.Load(CheeseVat, LoadDay));
            Assert.IsTrue(ledger.Load(PickleJar, LoadDay));
            Assert.IsTrue(ledger.Load(AgingShelf, LoadDay));
            return ledger;
        }
    }
}
