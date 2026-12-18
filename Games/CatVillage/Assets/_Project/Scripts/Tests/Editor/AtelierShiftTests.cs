using System;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 공방 일꾼의 하루치의 규칙을 Unity 오브젝트 없이 확인한다 (M11b S12): 비운 사흘의 표 (설계 §2.7), 칸마다 꺼내고 바로 넣어 상자가 한순간에 하나만 더 차는가,
    /// 할 일이 있다는 답과 실제로 옮기는 것이 늘 맞는가 (일당이 이 답에서 나온다), 손으로만 쓰는 설비와 넘친 기록을 어떻게 다루는가.
    /// 설비의 표는 에셋과 같은 모양이다.
    /// </summary>
    public sealed class AtelierShiftTests
    {
        private const string CheeseVatId = "CheeseVat";
        private const string PickleJarId = "PickleJar";
        private const string AgingShelfId = "AgingShelf";
        private const string MilkId = "Milk";
        private const string EggId = "Egg";
        private const string CheeseId = "Cheese";
        private const string PickledEggId = "PickledEgg";
        private const string AgedCheeseId = "AgedCheese";
        private const string FishId = "Minnow";

        // 설비의 번호 (표의 순서).
        private const int CheeseVat = 0;
        private const int PickleJar = 1;
        private const int AgingShelf = 2;

        private const int BaseLevel = 0;
        private const int FirstLevel = 1;
        private const int MaxLevel = 2;
        private const int FirstLevelSlots = 2;
        private const int SecondLevelSlots = 4;

        private const int JobCount = 4;
        private const int WorkerCount = 3;
        private const int RoomyCapacity = 80;
        private const int Day = 10;

        // 끝 단계의 네 아침: 채집 열, 우유 넷, 달걀 넷 (하루 18). 정산 뒤 72 이고 꺼내고 넣는 사이의 하나가 더해져 73 이다.
        private const int Mornings = 4;
        private const int GatheredPerMorning = 10;
        private const int AnimalsPerKind = 4;
        private const int FourMorningsTotal = 72;
        private const int FourMorningsPeak = 73;

        // 일꾼이 맡는 설비의 재료. 숙성 선반은 손으로만 쓴다.
        private readonly string[] _ingredientIds = { MilkId, EggId, null };

        [Test]
        public void Run_ThreeMorningsWithRanchWorker_MatchesTheDesignTable()
        {
            // 설계 §2.7: 닭 둘, 소 하나, 공방 1 단계, 칸은 비어 있다. 아침마다 목장 일꾼이 우유 1 과 달걀 2 를 먼저 넣는다.
            AtelierLedger ledger = CreateLedger(FirstLevel);
            WorkRoster crate = CreateCrate(RoomyCapacity);
            int[] broughtByMorning = { 0, 3, 3 };
            int[] cheeseAfter = { 0, 1, 2 };
            int[] pickledAfter = { 0, 2, 4 };

            for (int morning = 0; morning < broughtByMorning.Length; morning++)
            {
                int day = Day + morning;
                crate.AddToCrate(MilkId, 1);
                crate.AddToCrate(EggId, 2);

                Assert.IsTrue(AtelierShift.HasWork(ledger, _ingredientIds, crate, day), "할 일이 있다: 아침 " + morning);
                Assert.AreEqual(broughtByMorning[morning], AtelierShift.Run(ledger, _ingredientIds, crate, day), "꺼낸 수: 아침 " + morning);

                Assert.AreEqual(cheeseAfter[morning], crate.CountInCrate(CheeseId), "상자의 치즈: 아침 " + morning);
                Assert.AreEqual(pickledAfter[morning], crate.CountInCrate(PickledEggId), "상자의 절임 달걀: 아침 " + morning);
                Assert.AreEqual(cheeseAfter[morning] + pickledAfter[morning], crate.CrateCount, "재료가 상자에 남지 않는다: 아침 " + morning);
                Assert.AreEqual(1, ledger.CountFilled(CheeseVat), "치즈 통: 아침 " + morning);
                Assert.AreEqual(2, ledger.CountFilled(PickleJar), "절임 항아리: 아침 " + morning);
                Assert.AreEqual(0, ledger.CountReady(CheeseVat, day) + ledger.CountReady(PickleJar, day), "셋 다 만드는 중이다: 아침 " + morning);
                Assert.AreEqual(3, ledger.CountBecameReadyOn(day + 1), "넣은 것은 다음 날 다 된다: 아침 " + morning);
            }
        }

        [Test]
        public void Run_ReadySlotsWithoutIngredients_OnlyTakesThem()
        {
            // 목장 일꾼이 없다: 다 된 것만 꺼내고, 다음 날부터는 할 일이 없다.
            AtelierLedger ledger = CreateLedger(FirstLevel);
            WorkRoster crate = CreateCrate(RoomyCapacity);
            Fill(ledger, CheeseVat, CheeseId, Day, 2);

            Assert.AreEqual(2, AtelierShift.Run(ledger, _ingredientIds, crate, Day));

            Assert.AreEqual(2, crate.CountInCrate(CheeseId));
            Assert.AreEqual(0, ledger.SlotCount);
            Assert.IsFalse(AtelierShift.HasWork(ledger, _ingredientIds, crate, Day + 1), "재료가 없는데 할 일이 있다");
            Assert.AreEqual(0, AtelierShift.Run(ledger, _ingredientIds, crate, Day + 1));
            Assert.AreEqual(2, crate.CrateCount, "할 일이 없는 날에 상자가 바뀌었다");
        }

        [Test]
        public void LacksIngredients_OnlyWhenAFreeSlotWaitsForAMissingIngredient()
        {
            AtelierLedger ledger = CreateLedger(FirstLevel);
            WorkRoster crate = CreateCrate(RoomyCapacity);
            Assert.IsTrue(AtelierShift.LacksIngredients(ledger, _ingredientIds, crate, Day), "빈 칸이 있고 상자가 비었다");

            // 재료가 아닌 것은 세지 않는다. 한 설비의 재료라도 있으면 할 일이 있다.
            crate.AddToCrate(FishId, 1);
            Assert.IsTrue(AtelierShift.LacksIngredients(ledger, _ingredientIds, crate, Day));
            crate.AddToCrate(EggId, 1);
            Assert.IsFalse(AtelierShift.LacksIngredients(ledger, _ingredientIds, crate, Day), "달걀이 있는데 재료가 없다고 한다");
            crate.TryTakeFromCrate(EggId);

            // 다 된 것이 있으면 꺼낼 일이 있다. 다 익는 중이면 쉬지만 까닭이 재료가 아니다.
            Fill(ledger, CheeseVat, CheeseId, Day, 1);
            Assert.IsFalse(AtelierShift.LacksIngredients(ledger, _ingredientIds, crate, Day));
            AtelierLedger busy = CreateLedger(FirstLevel);
            Fill(busy, CheeseVat, CheeseId, Day + 1, FirstLevelSlots);
            Fill(busy, PickleJar, PickledEggId, Day + 1, FirstLevelSlots);
            Assert.IsFalse(AtelierShift.LacksIngredients(busy, _ingredientIds, crate, Day), "칸이 전부 만드는 중이다");

            // 짓지 않은 공방과 손으로만 쓰는 설비의 빈 칸은 보지 않는다.
            Assert.IsFalse(AtelierShift.LacksIngredients(CreateLedger(BaseLevel), _ingredientIds, crate, Day));
            Assert.IsFalse(AtelierShift.LacksIngredients(ledger, new string[] { null, null, null }, crate, Day));
        }

        [Test]
        public void HasWork_OnlyRipeningSlots_IsFalseEvenWithIngredients()
        {
            AtelierLedger ledger = CreateLedger(FirstLevel);
            WorkRoster crate = CreateCrate(RoomyCapacity);
            Fill(ledger, CheeseVat, CheeseId, Day + 1, FirstLevelSlots);
            crate.AddToCrate(MilkId, 3);

            Assert.IsFalse(AtelierShift.HasWork(ledger, _ingredientIds, crate, Day), "칸이 다 익는 중인데 할 일이 있다");
            Assert.AreEqual(0, AtelierShift.Run(ledger, _ingredientIds, crate, Day));
            Assert.AreEqual(3, crate.CountInCrate(MilkId), "넣을 칸이 없는데 재료가 줄었다");
        }

        [Test]
        public void Run_CrateFullAndSlotsReady_RestsAndLosesNothing()
        {
            AtelierLedger ledger = CreateLedger(FirstLevel);
            WorkRoster crate = CreateCrate(5);
            Fill(ledger, CheeseVat, CheeseId, Day, FirstLevelSlots);
            Fill(ledger, PickleJar, PickledEggId, Day, FirstLevelSlots);
            crate.AddToCrate(MilkId, 5);

            Assert.IsFalse(AtelierShift.HasWork(ledger, _ingredientIds, crate, Day), "꺼낼 자리도 넣을 칸도 없다");
            Assert.AreEqual(0, AtelierShift.Run(ledger, _ingredientIds, crate, Day));
            Assert.AreEqual(FirstLevelSlots, ledger.CountReady(CheeseVat, Day), "자리가 없어 못 꺼낸 것이 사라졌다");
            Assert.AreEqual(FirstLevelSlots, ledger.CountReady(PickleJar, Day));
            Assert.AreEqual(5, crate.CountInCrate(MilkId));
        }

        [Test]
        public void Run_CrateFullButASlotIsFree_LoadsFirstThenHasRoomToTake()
        {
            // 넣으면 상자에 자리가 하나 난다. 그 자리로 다 된 것을 꺼내고 또 넣는다.
            AtelierLedger ledger = CreateLedger(FirstLevel);
            WorkRoster crate = CreateCrate(3);
            Fill(ledger, CheeseVat, CheeseId, Day, 1);
            crate.AddToCrate(MilkId, 3);

            Assert.IsTrue(AtelierShift.HasWork(ledger, _ingredientIds, crate, Day));
            Assert.AreEqual(1, AtelierShift.Run(ledger, _ingredientIds, crate, Day));
            Assert.AreEqual(1, crate.CountInCrate(CheeseId));
            Assert.AreEqual(1, crate.CountInCrate(MilkId));
            Assert.AreEqual(FirstLevelSlots, ledger.CountFilled(CheeseVat));
            Assert.AreEqual(0, ledger.CountReady(CheeseVat, Day));
        }

        [Test]
        public void Run_RoomForOne_SwapsEverySlotOneByOne()
        {
            // 자리가 하나뿐이어도 칸마다 꺼내고 바로 넣으면 네 칸을 다 돈다.
            AtelierLedger ledger = CreateLedger(MaxLevel);
            WorkRoster crate = CreateCrate(SecondLevelSlots + 1);
            Fill(ledger, CheeseVat, CheeseId, Day, SecondLevelSlots);
            crate.AddToCrate(MilkId, SecondLevelSlots);

            Assert.AreEqual(SecondLevelSlots, AtelierShift.Run(ledger, _ingredientIds, crate, Day));
            Assert.AreEqual(SecondLevelSlots, crate.CountInCrate(CheeseId));
            Assert.AreEqual(0, crate.CountInCrate(MilkId));
            Assert.AreEqual(SecondLevelSlots, ledger.CountFilled(CheeseVat));
            Assert.AreEqual(0, ledger.CountReady(CheeseVat, Day));
        }

        [Test]
        public void Run_FourMorningsAtTheLastLevel_NeedsRoomForExactlySeventyThree()
        {
            // 상한이 73 이면 네 아침을 막힘없이 돌고, 72 면 넷째 아침에 꺼낼 자리가 없다: 순간 최고치가 73 이다.
            AtelierLedger ledger = CreateLedger(MaxLevel);
            WorkRoster enough = CreateCrate(FourMorningsPeak);
            Assert.AreEqual(2 * SecondLevelSlots, RunMornings(ledger, enough), "넷째 아침에 꺼낸 수");
            Assert.AreEqual(FourMorningsTotal, enough.CrateCount, "정산 뒤의 상자");
            Assert.AreEqual(Mornings * 2 * SecondLevelSlots, enough.CountInCrate(CheeseId) + enough.CountInCrate(PickledEggId));

            AtelierLedger blocked = CreateLedger(MaxLevel);
            Assert.AreEqual(0, RunMornings(blocked, CreateCrate(FourMorningsTotal)), "72 에서 꺼낼 자리가 있다");
        }

        [Test]
        public void Run_HandOnlyStation_IsNeitherEmptiedNorLoaded()
        {
            AtelierLedger ledger = CreateLedger(MaxLevel);
            WorkRoster crate = CreateCrate(RoomyCapacity);
            Fill(ledger, AgingShelf, AgedCheeseId, Day, 2);
            crate.AddToCrate(CheeseId, 3);

            Assert.IsFalse(AtelierShift.HasWork(ledger, _ingredientIds, crate, Day), "숙성 선반은 일꾼의 일이 아니다");
            Assert.AreEqual(0, AtelierShift.Run(ledger, _ingredientIds, crate, Day));
            Assert.AreEqual(2, ledger.CountReady(AgingShelf, Day), "일꾼이 숙성 치즈를 꺼냈다");
            Assert.AreEqual(3, crate.CountInCrate(CheeseId), "일꾼이 치즈를 묵혔다");
        }

        [Test]
        public void Run_WithoutTheAtelier_LeavesLeftoverRecordsAlone()
        {
            // 깨진 파일에만 있는 꼴: 0 단계인데 든 것이 있다. 손으로도 꺼낼 수 없는 것이니 일꾼도 건드리지 않는다.
            AtelierLedger ledger = CreateLedger(BaseLevel);
            WorkRoster crate = CreateCrate(RoomyCapacity);
            Fill(ledger, CheeseVat, CheeseId, Day, 1);
            crate.AddToCrate(MilkId, 1);

            Assert.IsFalse(AtelierShift.HasWork(ledger, _ingredientIds, crate, Day));
            Assert.AreEqual(0, AtelierShift.Run(ledger, _ingredientIds, crate, Day));
            Assert.AreEqual(1, ledger.SlotCount);
            Assert.AreEqual(1, crate.CountInCrate(MilkId));
        }

        [Test]
        public void Run_MoreRecordsThanSlots_TakesAllAndLoadsOnlyUpToTheSlots()
        {
            AtelierLedger ledger = CreateLedger(FirstLevel);
            WorkRoster crate = CreateCrate(RoomyCapacity);
            Fill(ledger, CheeseVat, CheeseId, Day, FirstLevelSlots + 2);
            crate.AddToCrate(MilkId, 5);

            Assert.AreEqual(FirstLevelSlots + 2, AtelierShift.Run(ledger, _ingredientIds, crate, Day));
            Assert.AreEqual(FirstLevelSlots, ledger.CountFilled(CheeseVat));
            Assert.AreEqual(5 - FirstLevelSlots, crate.CountInCrate(MilkId));
        }

        [Test]
        public void HasWork_EverySmallState_IsTrueExactlyWhenRunMovesSomething()
        {
            // 일당은 HasWork 에서 나온다. 거짓인데 옮기면 공짜로 일하고, 참인데 안 옮기면 일당만 나간다.
            int checkedStates = 0;
            for (int ready = 0; ready <= FirstLevelSlots; ready++)
            {
                for (int busy = 0; busy <= FirstLevelSlots - ready; busy++)
                {
                    for (int milk = 0; milk <= 3; milk++)
                    {
                        for (int eggs = 0; eggs <= 1; eggs++)
                        {
                            for (int room = 0; room <= 2; room++)
                            {
                                AtelierLedger ledger = CreateLedger(FirstLevel);
                                Fill(ledger, CheeseVat, CheeseId, Day, ready);
                                Fill(ledger, CheeseVat, CheeseId, Day + 1, busy);
                                int held = milk + eggs + 1;
                                WorkRoster crate = CreateCrate(held + room);
                                crate.AddToCrate(FishId, 1);
                                Put(crate, MilkId, milk);
                                Put(crate, EggId, eggs);

                                bool hasWork = AtelierShift.HasWork(ledger, _ingredientIds, crate, Day);
                                int brought = AtelierShift.Run(ledger, _ingredientIds, crate, Day);

                                string state = "다 됨 " + ready + ", 익는 중 " + busy + ", 우유 " + milk + ", 달걀 " + eggs + ", 자리 " + room;
                                int loaded = milk + eggs - crate.CountInCrate(MilkId) - crate.CountInCrate(EggId);
                                Assert.AreEqual(hasWork, brought + loaded > 0, state);

                                // 아무것도 생기거나 사라지지 않는다: 꺼낸 만큼 상자에, 넣은 만큼 칸에 있다.
                                Assert.AreEqual(held + brought - loaded, crate.CrateCount, state);
                                Assert.AreEqual(ready + busy - brought + loaded, ledger.SlotCount, state);
                                Assert.AreEqual(brought, crate.CountInCrate(CheeseId), state);
                                Assert.AreEqual(1, crate.CountInCrate(FishId), "상관없는 것이 바뀌었다: " + state);

                                // 한 번에 할 수 있는 만큼 다 한다.
                                Assert.IsFalse(AtelierShift.HasWork(ledger, _ingredientIds, crate, Day), "할 일이 남았다: " + state);
                                checkedStates++;
                            }
                        }
                    }
                }
            }

            Assert.AreEqual(144, checkedStates, "준비: 본 상태의 수");
        }

        [Test]
        public void Arguments_MissingOrMismatched_Throw()
        {
            AtelierLedger ledger = CreateLedger(FirstLevel);
            WorkRoster crate = CreateCrate(RoomyCapacity);

            Assert.Throws<ArgumentNullException>(() => AtelierShift.HasWork(null, _ingredientIds, crate, Day));
            Assert.Throws<ArgumentNullException>(() => AtelierShift.HasWork(ledger, null, crate, Day));
            Assert.Throws<ArgumentNullException>(() => AtelierShift.Run(ledger, _ingredientIds, null, Day));
            Assert.Throws<ArgumentException>(() => AtelierShift.Run(ledger, new[] { MilkId }, crate, Day));
        }

        // 떠날 때 두 설비의 여덟 칸이 다 되어 있고, 아침마다 채집 열과 우유 넷과 달걀 넷이 먼저 든다. 마지막 아침에 꺼낸 수를 돌려준다.
        private int RunMornings(AtelierLedger ledger, WorkRoster crate)
        {
            Fill(ledger, CheeseVat, CheeseId, Day, SecondLevelSlots);
            Fill(ledger, PickleJar, PickledEggId, Day, SecondLevelSlots);
            int brought = 0;
            for (int morning = 0; morning < Mornings; morning++)
            {
                Put(crate, MilkId, AnimalsPerKind);
                Put(crate, EggId, AnimalsPerKind);
                Put(crate, FishId, GatheredPerMorning);
                brought = AtelierShift.Run(ledger, _ingredientIds, crate, Day + morning);
            }

            return brought;
        }

        private static void Put(WorkRoster crate, string itemId, int count)
        {
            if (count > 0)
            {
                Assert.AreEqual(count, crate.AddToCrate(itemId, count), "준비: 상자에 다 들지 않았다: " + itemId);
            }
        }

        private static void Fill(AtelierLedger ledger, int station, string itemId, int readyDay, int count)
        {
            for (int i = 0; i < count; i++)
            {
                ledger.AddRestored(station, itemId, readyDay);
            }
        }

        private static WorkRoster CreateCrate(int capacity)
        {
            return new WorkRoster(JobCount, WorkerCount, capacity);
        }

        private static AtelierLedger CreateLedger(int level)
        {
            var ledger = new AtelierLedger(
                new[]
                {
                    new AtelierStation(CheeseVatId, CheeseId, 1, new[] { FirstLevelSlots, SecondLevelSlots }),
                    new AtelierStation(PickleJarId, PickledEggId, 1, new[] { FirstLevelSlots, SecondLevelSlots }),
                    new AtelierStation(AgingShelfId, AgedCheeseId, 2, new[] { 0, SecondLevelSlots }),
                },
                MaxLevel);
            ledger.SetLevel(level);
            return ledger;
        }
    }
}
