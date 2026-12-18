using System;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 공방의 장부를 Unity 오브젝트 없이 확인한다 (M11b S10): 칸이 다 됐는가는 날짜에서만 나오고, 날이 어떻게 지났는가는 결과를 바꾸지 않는다.
    /// 단계마다의 칸의 수, 넘친 기록, 너무 먼 "다 되는 날"을 당기는 것도 본다. 설비의 표는 에셋과 같은 모양이다.
    /// </summary>
    public sealed class AtelierLedgerTests
    {
        private const string CheeseVatId = "CheeseVat";
        private const string PickleJarId = "PickleJar";
        private const string AgingShelfId = "AgingShelf";
        private const string CheeseId = "Cheese";
        private const string PickledEggId = "PickledEgg";
        private const string AgedCheeseId = "AgedCheese";

        // 설비의 번호 (표의 순서).
        private const int CheeseVat = 0;
        private const int PickleJar = 1;
        private const int AgingShelf = 2;
        private const int StationCount = 3;

        private const int OneNight = 1;
        private const int TwoNights = 2;

        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int MaxLevel = 2;

        private const int FirstLevelSlots = 2;
        private const int SecondLevelSlots = 4;

        private const int LoadDay = 10;

        // 한 계절을 넘긴 날 수, 그리고 정상 저장에는 없는 먼 날.
        private const int ManyDays = 60;
        private const int FarDay = 80;

        [Test]
        public void NewLedger_BaseLevel_HasNoSlotsAndRefusesLoads()
        {
            AtelierLedger ledger = CreateLedger();

            Assert.AreEqual(BaseLevel, ledger.Level, "공방은 0 단계 (없음) 에서 시작한다");
            Assert.AreEqual(MaxLevel, ledger.MaxLevel);
            Assert.AreEqual(StationCount, ledger.StationCount);
            Assert.AreEqual(0, ledger.SlotCount);
            for (int station = 0; station < StationCount; station++)
            {
                Assert.AreEqual(0, ledger.GetCapacity(station), "공방이 없는데 칸이 있다: " + station);
                Assert.AreEqual(0, ledger.CountFree(station));
                Assert.IsFalse(ledger.Load(station, LoadDay), "공방이 없는데 넣었다: " + station);
            }

            Assert.AreEqual(0, ledger.SlotCount, "거절한 넣기가 기록을 남겼다");
        }

        [Test]
        public void Expand_EachLevel_OpensTheSlotsOfThatLevel()
        {
            AtelierLedger ledger = CreateLedger();

            Assert.IsTrue(ledger.Expand());
            Assert.AreEqual(FirstLevel, ledger.Level);
            Assert.AreEqual(FirstLevelSlots, ledger.GetCapacity(CheeseVat));
            Assert.AreEqual(FirstLevelSlots, ledger.GetCapacity(PickleJar));
            Assert.AreEqual(0, ledger.GetCapacity(AgingShelf), "숙성 선반은 2 단계에 온다");
            Assert.IsFalse(ledger.Load(AgingShelf, LoadDay), "아직 없는 설비에 넣었다");

            Assert.IsTrue(ledger.Expand());
            Assert.AreEqual(MaxLevel, ledger.Level);
            Assert.AreEqual(SecondLevelSlots, ledger.GetCapacity(CheeseVat));
            Assert.AreEqual(SecondLevelSlots, ledger.GetCapacity(PickleJar));
            Assert.AreEqual(SecondLevelSlots, ledger.GetCapacity(AgingShelf));

            Assert.IsFalse(ledger.Expand(), "끝 단계에서 더 넓혔다");
            Assert.AreEqual(MaxLevel, ledger.Level);
        }

        [Test]
        public void Expand_WithFilledSlots_KeepsTheRecords()
        {
            AtelierLedger ledger = CreateLedger(FirstLevel);
            Assert.IsTrue(ledger.Load(CheeseVat, LoadDay));
            Assert.IsTrue(ledger.Load(CheeseVat, LoadDay));
            Assert.AreEqual(0, ledger.CountFree(CheeseVat));

            Assert.IsTrue(ledger.Expand());

            // 넓혀도 든 것은 그대로고, 늘어난 칸만큼 더 넣을 수 있다.
            Assert.AreEqual(FirstLevelSlots, ledger.CountFilled(CheeseVat));
            Assert.AreEqual(SecondLevelSlots - FirstLevelSlots, ledger.CountFree(CheeseVat));
            Assert.AreEqual(LoadDay + OneNight, ledger.GetSlotReadyDay(0));
        }

        [Test]
        public void Load_FreeSlot_RecordsProductAndReadyDayByNights()
        {
            AtelierLedger ledger = CreateLedger(MaxLevel);

            Assert.IsTrue(ledger.Load(CheeseVat, LoadDay));
            Assert.IsTrue(ledger.Load(AgingShelf, LoadDay));
            Assert.IsTrue(ledger.Load(PickleJar, LoadDay + 1));

            // 넣은 순서로 든다. 다 되는 날은 넣은 날 + 그 설비의 밤의 수다.
            Assert.AreEqual(3, ledger.SlotCount);
            AssertSlot(ledger, 0, CheeseVat, CheeseId, LoadDay + OneNight);
            AssertSlot(ledger, 1, AgingShelf, AgedCheeseId, LoadDay + TwoNights);
            AssertSlot(ledger, 2, PickleJar, PickledEggId, LoadDay + 1 + OneNight);
        }

        [Test]
        public void Load_FullStation_IsRefusedAndOtherStationsStillTake()
        {
            AtelierLedger ledger = CreateLedger(FirstLevel);
            for (int i = 0; i < FirstLevelSlots; i++)
            {
                Assert.IsTrue(ledger.Load(CheeseVat, LoadDay), "빈 칸이 있는데 넣지 못했다: " + i);
            }

            Assert.IsFalse(ledger.Load(CheeseVat, LoadDay), "칸이 찼는데 넣었다");
            Assert.AreEqual(FirstLevelSlots, ledger.CountFilled(CheeseVat));
            Assert.IsTrue(ledger.Load(PickleJar, LoadDay), "다른 설비의 칸은 비어 있다");
        }

        // 다 됨은 "다 되는 날 <= 그날" 하나다. 밤이 하나면 다음 날, 둘이면 모레이고, 그 뒤로는 꺼낼 때까지 다 된 채다.
        [TestCase(CheeseVat, 0, 0)]
        [TestCase(CheeseVat, 1, 1)]
        [TestCase(CheeseVat, 2, 1)]
        [TestCase(CheeseVat, 30, 1)]
        [TestCase(PickleJar, 0, 0)]
        [TestCase(PickleJar, 1, 1)]
        [TestCase(AgingShelf, 0, 0)]
        [TestCase(AgingShelf, 1, 0)]
        [TestCase(AgingShelf, 2, 1)]
        [TestCase(AgingShelf, 3, 1)]
        public void CountReady_DaysAfterLoading_FollowsTheNightsOfTheStation(int station, int daysLater, int expectedReady)
        {
            AtelierLedger ledger = CreateLedger(MaxLevel);
            Assert.IsTrue(ledger.Load(station, LoadDay));

            Assert.AreEqual(expectedReady, ledger.CountReady(station, LoadDay + daysLater));

            // 묻는 것은 아무것도 바꾸지 않는다.
            Assert.AreEqual(1, ledger.CountFilled(station));
            Assert.AreEqual(expectedReady == 1, ledger.TryPeekReady(station, LoadDay + daysLater, out string itemId));
            Assert.AreEqual(expectedReady == 1 ? ledger.GetStation(station).ProductId : null, itemId);
        }

        // 아침의 "다 됨 N": 다 되는 날이 바로 그날인 칸만 센다. 2 단계의 공방에 같은 날 넣은 것은 치즈 통 둘과 절임 항아리 하나 (밤 하나), 숙성 선반 하나 (밤 둘).
        [TestCase(0, 0)]
        [TestCase(1, 3)]
        [TestCase(2, 1)]
        [TestCase(3, 0)]
        public void CountBecameReadyOn_EachMorning_CountsOnlyWhatFinishedThatNight(int daysLater, int expected)
        {
            AtelierLedger ledger = CreateLoadedLedger();

            Assert.AreEqual(expected, ledger.CountBecameReadyOn(LoadDay + daysLater));

            // 묻는 것은 아무것도 바꾸지 않고, 몇 번을 물어도 같다.
            Assert.AreEqual(expected, ledger.CountBecameReadyOn(LoadDay + daysLater));
            Assert.AreEqual(2, ledger.CountFilled(CheeseVat));
        }

        [Test]
        public void CountBecameReadyOn_AwayDaysOneByOne_CountsEachSlotOnce()
        {
            // 꺼 둔 사흘을 하루씩 넘기며 세면 칸 넷이 한 번씩만 세어진다 (묵은 것을 날마다 다시 세지 않는다).
            AtelierLedger ledger = CreateLoadedLedger();
            int total = 0;
            for (int day = LoadDay + 1; day <= LoadDay + 3; day++)
            {
                total += ledger.CountBecameReadyOn(day);
            }

            Assert.AreEqual(ledger.SlotCount, total);
        }

        [Test]
        public void CountBecameReadyOn_RecordsOfStationsNotThereYet_AreNotCounted()
        {
            // 넘친 기록: 숙성 선반은 1 단계에 없다. 꺼낼 수 없는 것을 "다 됨" 으로 알리지 않는다. 넓힌 뒤의 아침이면 센다.
            AtelierLedger ledger = CreateLedger(FirstLevel);
            ledger.AddRestored(AgingShelf, AgedCheeseId, LoadDay + TwoNights);
            Assert.IsTrue(ledger.Load(CheeseVat, LoadDay + OneNight));
            Assert.AreEqual(1, ledger.CountBecameReadyOn(LoadDay + TwoNights));

            ledger.SetLevel(MaxLevel);
            Assert.AreEqual(2, ledger.CountBecameReadyOn(LoadDay + TwoNights));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.CountBecameReadyOn(0));
        }

        // 잠 한 번에 하루씩, 꺼 둔 사이의 1–3일, 날 건너뛰기: 어느 길이든 장부가 듣는 것은 "오늘이 며칠인가" 하나라 결과가 같다.
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void CountReady_DayByDayOrAllAtOnce_GivesTheSameResult(int days)
        {
            AtelierLedger stepped = CreateLoadedLedger();
            AtelierLedger jumped = CreateLoadedLedger();

            // 하루씩 지나며 날마다 묻는 쪽 (잠, 깨어서 맞은 날).
            for (int day = LoadDay + 1; day <= LoadDay + days; day++)
            {
                for (int station = 0; station < StationCount; station++)
                {
                    stepped.CountReady(station, day);
                }
            }

            // 한 번에 건너뛴 쪽 (꺼 둔 날, 날 건너뛰기) 과 칸마다 같다.
            int today = LoadDay + days;
            Assert.AreEqual(jumped.SlotCount, stepped.SlotCount);
            for (int station = 0; station < StationCount; station++)
            {
                Assert.AreEqual(jumped.CountReady(station, today), stepped.CountReady(station, today), "다 된 수가 다르다: " + station);
                Assert.AreEqual(jumped.CountFilled(station), stepped.CountFilled(station), "찬 칸의 수가 다르다: " + station);
            }

            for (int slot = 0; slot < jumped.SlotCount; slot++)
            {
                AssertSlot(stepped, slot, jumped.GetSlotStation(slot), jumped.GetSlotItemId(slot), jumped.GetSlotReadyDay(slot));
            }

            // 밤이 하나인 둘은 하루 뒤부터, 둘인 선반은 이틀 뒤부터 다 됐다.
            Assert.AreEqual(FirstLevelSlots, jumped.CountReady(CheeseVat, today));
            Assert.AreEqual(1, jumped.CountReady(PickleJar, today));
            Assert.AreEqual(days >= TwoNights ? 1 : 0, jumped.CountReady(AgingShelf, today));
        }

        [Test]
        public void TakeReady_ReadySlots_TakesTheOldestFirstAndFreesTheSlot()
        {
            AtelierLedger ledger = CreateLedger(FirstLevel);
            Assert.IsTrue(ledger.Load(CheeseVat, LoadDay));
            Assert.IsTrue(ledger.Load(PickleJar, LoadDay));
            Assert.IsTrue(ledger.Load(CheeseVat, LoadDay + 1));

            // 넣은 날에는 꺼낼 것이 없다.
            Assert.IsFalse(ledger.TakeReady(CheeseVat, LoadDay, out string early));
            Assert.IsNull(early);
            Assert.AreEqual(3, ledger.SlotCount, "꺼내지 못했는데 칸이 비었다");

            // 다음 날: 먼저 넣은 치즈 하나만 다 됐다. 꺼내면 그 칸이 비고 나머지는 그대로다.
            int nextDay = LoadDay + 1;
            Assert.IsTrue(ledger.TakeReady(CheeseVat, nextDay, out string cheese));
            Assert.AreEqual(CheeseId, cheese);
            Assert.AreEqual(2, ledger.SlotCount);
            AssertSlot(ledger, 0, PickleJar, PickledEggId, LoadDay + OneNight);
            AssertSlot(ledger, 1, CheeseVat, CheeseId, nextDay + OneNight);
            Assert.IsFalse(ledger.TakeReady(CheeseVat, nextDay, out _), "아직 만드는 중인 것을 꺼냈다");
            Assert.AreEqual(1, ledger.CountFree(CheeseVat), "꺼낸 칸이 비지 않았다");

            // 다른 설비의 다 된 것은 그 설비에서만 꺼낸다.
            Assert.IsTrue(ledger.TakeReady(PickleJar, nextDay, out string egg));
            Assert.AreEqual(PickledEggId, egg);
            Assert.AreEqual(1, ledger.SlotCount);
        }

        [Test]
        public void TakeReady_ManyDaysLater_StillWaits()
        {
            // 기한이 없다: 한 계절을 지나도 다 된 채로 기다린다 (쫓기지 않는다).
            AtelierLedger ledger = CreateLedger(FirstLevel);
            Assert.IsTrue(ledger.Load(CheeseVat, LoadDay));

            Assert.AreEqual(1, ledger.CountReady(CheeseVat, LoadDay + ManyDays));
            Assert.IsTrue(ledger.TakeReady(CheeseVat, LoadDay + ManyDays, out string itemId));
            Assert.AreEqual(CheeseId, itemId);
        }

        [Test]
        public void AddRestored_MoreThanCapacity_KeepsThemTakeableAndBlocksLoading()
        {
            // 수치가 줄어든 빌드의 저장: 칸은 둘인데 기록이 셋이다. 버리지 않고, 꺼낼 수 있고, 칸 수 아래로 줄 때까지 새로 넣지 못한다.
            AtelierLedger ledger = CreateLedger(FirstLevel);
            for (int i = 0; i < FirstLevelSlots + 1; i++)
            {
                ledger.AddRestored(CheeseVat, CheeseId, LoadDay);
            }

            Assert.AreEqual(FirstLevelSlots + 1, ledger.CountFilled(CheeseVat));
            Assert.AreEqual(0, ledger.CountFree(CheeseVat), "빈 칸의 수가 음수가 됐다");
            Assert.IsFalse(ledger.Load(CheeseVat, LoadDay));

            Assert.IsTrue(ledger.TakeReady(CheeseVat, LoadDay, out _));
            Assert.IsFalse(ledger.Load(CheeseVat, LoadDay), "칸 수만큼 차 있는데 넣었다");
            Assert.IsTrue(ledger.TakeReady(CheeseVat, LoadDay, out _));
            Assert.IsTrue(ledger.Load(CheeseVat, LoadDay), "칸 수 아래로 줄었는데 넣지 못했다");
        }

        [Test]
        public void AddRestored_AtBaseLevel_KeepsTheRecordTakeable()
        {
            // 공방이 없는 단계에 기록이 있는 저장: 단계를 올리지 않고, 든 것은 꺼낼 수 있게 남긴다.
            AtelierLedger ledger = CreateLedger();
            ledger.AddRestored(PickleJar, PickledEggId, LoadDay);

            Assert.AreEqual(BaseLevel, ledger.Level);
            Assert.AreEqual(1, ledger.CountReady(PickleJar, LoadDay));
            Assert.IsFalse(ledger.Load(PickleJar, LoadDay));
            Assert.IsTrue(ledger.TakeReady(PickleJar, LoadDay, out string itemId));
            Assert.AreEqual(PickledEggId, itemId);
        }

        [Test]
        public void AddRestored_ValuesTheOwnerNeverWrites_Throw()
        {
            AtelierLedger ledger = CreateLedger(MaxLevel);

            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.AddRestored(StationCount, CheeseId, LoadDay));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.AddRestored(AtelierLedger.NoStation, CheeseId, LoadDay));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.AddRestored(CheeseVat, CheeseId, AtelierLedger.NoDay));
            Assert.Throws<ArgumentException>(() => ledger.AddRestored(CheeseVat, PickledEggId, LoadDay), "그 설비가 만들지 않는 아이템");
            Assert.Throws<ArgumentException>(() => ledger.AddRestored(CheeseVat, null, LoadDay));
            Assert.AreEqual(0, ledger.SlotCount, "던진 호출이 기록을 남겼다");
        }

        // 오늘 넣은 것보다 늦게 되는 칸은 그날 (오늘 + 밤의 수) 로 당긴다. 그 날이거나 그보다 이른 칸은 그대로다.
        [TestCase(CheeseVat, 11, 11, false)]
        [TestCase(CheeseVat, 12, 11, true)]
        [TestCase(CheeseVat, 99, 11, true)]
        [TestCase(CheeseVat, 5, 5, false)]
        [TestCase(AgingShelf, 12, 12, false)]
        [TestCase(AgingShelf, 13, 12, true)]
        [TestCase(AgingShelf, 1000, 12, true)]
        public void PullReadyDays_FarReadyDay_IsPulledToTodayPlusNights(int station, int savedReadyDay, int expectedReadyDay, bool isPulled)
        {
            AtelierLedger ledger = CreateLedger(MaxLevel);
            ledger.AddRestored(station, ledger.GetStation(station).ProductId, savedReadyDay);

            int pulled = ledger.PullReadyDays(LoadDay);

            Assert.AreEqual(isPulled ? 1 : 0, pulled);
            Assert.AreEqual(expectedReadyDay, ledger.GetSlotReadyDay(0));
            Assert.AreEqual(0, ledger.PullReadyDays(LoadDay), "두 번째에도 당겼다");
        }

        [Test]
        public void PullReadyDays_MixedRecords_PullsOnlyTheFarOnesAndKeepsOrder()
        {
            AtelierLedger ledger = CreateLedger(MaxLevel);
            ledger.AddRestored(CheeseVat, CheeseId, LoadDay);
            ledger.AddRestored(AgingShelf, AgedCheeseId, FarDay);
            ledger.AddRestored(PickleJar, PickledEggId, LoadDay + OneNight);
            ledger.AddRestored(CheeseVat, CheeseId, FarDay);

            Assert.AreEqual(2, ledger.PullReadyDays(LoadDay));

            AssertSlot(ledger, 0, CheeseVat, CheeseId, LoadDay);
            AssertSlot(ledger, 1, AgingShelf, AgedCheeseId, LoadDay + TwoNights);
            AssertSlot(ledger, 2, PickleJar, PickledEggId, LoadDay + OneNight);
            AssertSlot(ledger, 3, CheeseVat, CheeseId, LoadDay + OneNight);
        }

        [Test]
        public void SetLevel_LowerOrBeyondMax_Throws()
        {
            AtelierLedger ledger = CreateLedger(FirstLevel);

            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.SetLevel(BaseLevel), "단계는 내려가지 않는다");
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.SetLevel(MaxLevel + 1));
            ledger.SetLevel(MaxLevel);
            Assert.AreEqual(MaxLevel, ledger.Level);
        }

        [Test]
        public void IndexOfStation_UnknownOrEmptyId_IsNoStation()
        {
            AtelierLedger ledger = CreateLedger();

            Assert.AreEqual(CheeseVat, ledger.IndexOfStation(CheeseVatId));
            Assert.AreEqual(AgingShelf, ledger.IndexOfStation(AgingShelfId));
            Assert.AreEqual(AtelierLedger.NoStation, ledger.IndexOfStation("Loom"));
            Assert.AreEqual(AtelierLedger.NoStation, ledger.IndexOfStation("cheesevat"), "id 는 대소문자를 가린다");
            Assert.AreEqual(AtelierLedger.NoStation, ledger.IndexOfStation(string.Empty));
            Assert.AreEqual(AtelierLedger.NoStation, ledger.IndexOfStation(null));
        }

        [Test]
        public void Members_OutOfRangeArguments_Throw()
        {
            AtelierLedger ledger = CreateLedger(MaxLevel);

            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetStation(StationCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetCapacity(AtelierLedger.NoStation));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.CountFilled(StationCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.CountReady(StationCount, LoadDay));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Load(StationCount, LoadDay));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Load(CheeseVat, AtelierLedger.NoDay), "날짜는 1 부터다");
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.TakeReady(StationCount, LoadDay, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.GetSlotReadyDay(0), "빈 장부에는 칸이 없다");
            Assert.Throws<ArgumentOutOfRangeException>(() => ledger.PullReadyDays(AtelierLedger.NoDay));
        }

        [Test]
        public void Constructor_BadTable_Throws()
        {
            var vat = new AtelierStation(CheeseVatId, CheeseId, OneNight, new[] { FirstLevelSlots, SecondLevelSlots });

            Assert.Throws<ArgumentNullException>(() => new AtelierLedger(null, MaxLevel));
            Assert.Throws<ArgumentNullException>(() => new AtelierLedger(new AtelierStation[] { vat, null }, MaxLevel));
            Assert.Throws<ArgumentException>(() => new AtelierLedger(new[] { vat, vat }, MaxLevel), "같은 id 의 설비가 둘");
            Assert.Throws<ArgumentOutOfRangeException>(() => new AtelierLedger(new[] { vat }, BaseLevel - 1));

            Assert.Throws<ArgumentException>(() => new AtelierStation(string.Empty, CheeseId, OneNight, new[] { 1 }));
            Assert.Throws<ArgumentException>(() => new AtelierStation(CheeseVatId, null, OneNight, new[] { 1 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AtelierStation(CheeseVatId, CheeseId, 0, new[] { 1 }));
            Assert.Throws<ArgumentNullException>(() => new AtelierStation(CheeseVatId, CheeseId, OneNight, null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new AtelierStation(CheeseVatId, CheeseId, OneNight, new[] { -1 }));
        }

        [Test]
        public void Station_SlotCount_ClampsOutsideTheWrittenLevels()
        {
            int[] counts = { FirstLevelSlots, SecondLevelSlots };
            var vat = new AtelierStation(CheeseVatId, CheeseId, OneNight, counts);

            Assert.AreEqual(0, vat.GetSlotCount(BaseLevel));
            Assert.AreEqual(0, vat.GetSlotCount(BaseLevel - 1));
            Assert.AreEqual(FirstLevelSlots, vat.GetSlotCount(FirstLevel));
            Assert.AreEqual(SecondLevelSlots, vat.GetSlotCount(MaxLevel));
            Assert.AreEqual(SecondLevelSlots, vat.GetSlotCount(MaxLevel + 1), "적힌 단계를 넘으면 마지막으로 적힌 수다");

            // 받은 배열을 베껴 둔다: 밖에서 고쳐도 규칙이 바뀌지 않는다.
            counts[0] = 0;
            Assert.AreEqual(FirstLevelSlots, vat.GetSlotCount(FirstLevel));
        }

        // 에셋의 표와 같은 모양: 치즈 통·절임 항아리는 2 → 4 칸에 밤 하나, 숙성 선반은 2 단계에 4 칸이고 밤 둘.
        private static AtelierStation[] CreateStations()
        {
            return new[]
            {
                new AtelierStation(CheeseVatId, CheeseId, OneNight, new[] { FirstLevelSlots, SecondLevelSlots }),
                new AtelierStation(PickleJarId, PickledEggId, OneNight, new[] { FirstLevelSlots, SecondLevelSlots }),
                new AtelierStation(AgingShelfId, AgedCheeseId, TwoNights, new[] { 0, SecondLevelSlots }),
            };
        }

        private static AtelierLedger CreateLedger(int level = BaseLevel)
        {
            var ledger = new AtelierLedger(CreateStations(), MaxLevel);
            ledger.SetLevel(level);
            return ledger;
        }

        // 2 단계의 공방에 같은 날 넣은 것: 치즈 통 둘, 절임 항아리 하나, 숙성 선반 하나.
        private static AtelierLedger CreateLoadedLedger()
        {
            AtelierLedger ledger = CreateLedger(MaxLevel);
            Assert.IsTrue(ledger.Load(CheeseVat, LoadDay));
            Assert.IsTrue(ledger.Load(PickleJar, LoadDay));
            Assert.IsTrue(ledger.Load(AgingShelf, LoadDay));
            Assert.IsTrue(ledger.Load(CheeseVat, LoadDay));
            return ledger;
        }

        private static void AssertSlot(AtelierLedger ledger, int slot, int station, string itemId, int readyDay)
        {
            Assert.AreEqual(station, ledger.GetSlotStation(slot), "설비: " + slot);
            Assert.AreEqual(itemId, ledger.GetSlotItemId(slot), "아이템: " + slot);
            Assert.AreEqual(readyDay, ledger.GetSlotReadyDay(slot), "다 되는 날: " + slot);
        }
    }
}
