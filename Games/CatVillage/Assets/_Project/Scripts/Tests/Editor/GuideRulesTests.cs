using System;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 안내의 판정 (M10f §3.3 의 표, §3.5 의 막히는 자리). 진짜 목표 표(PlaceholderGuide)에 사실만 바꿔 넣는다. 씬도 에셋도 없다.
    /// 지키는 것은 하나다: 지금 할 수 없는 일을 시키지 않고, 두 목표 사이를 오가지 않는다.
    /// </summary>
    public sealed class GuideRulesTests
    {
        private const int Catnip = 0;
        private const int Carrot = 1;
        private const int Minnow = 2;
        private const int Clover = 3;
        private const int DaysPerSeason = 28;
        private const int Spring = 0b0001;
        private const int Summer = 0b0010;
        private const int Autumn = 0b0100;
        private const int SeedPrice = 10;

        // 처음 며칠과 첫 만남이 끝난 봄의 하루.
        private const int LaterDay = 8;

        // 철이 얼마 남았든 아이템부터 모으는 규칙. 재화부터 모으는 때는 Saving 시험들이 SavingDays 로 본다.
        private const int ItemsFirst = int.MaxValue;
        private const int SavingDays = 10;

        private GuideRules _rules;
        private GuideLedger _ledger;
        private GuideFacts _facts;

        [SetUp]
        public void SetUp()
        {
            _rules = new GuideRules(PlaceholderGuide.CreateGoals(), ItemsFirst);
            _ledger = new GuideLedger();
            _ledger.SetOn(true);
            _facts = NewGame();
        }

        // ------------------------------------------------------------------ 첫날과 둘째 날

        [Test]
        public void FirstDays_DoneInOrder_WalkThroughTheOpeningRows()
        {
            AssertShown(GuideGoalKind.Harvest, 0, 4, GuideTarget.LeftoverCrop);

            Harvest(1);
            AssertShown(GuideGoalKind.Harvest, 1, 4, GuideTarget.LeftoverCrop);
            Harvest(3);
            AssertShown(GuideGoalKind.Plant, 0, 4, GuideTarget.FreeSoil);

            Plant(3);
            AssertShown(GuideGoalKind.Plant, 3, 4, GuideTarget.FreeSoil);
            Plant(1);
            AssertShown(GuideGoalKind.Water, 0, 4, GuideTarget.DryCrop);
            _facts.DryCrops = 1;
            AssertShown(GuideGoalKind.Water, 3, 4, GuideTarget.DryCrop);
            _facts.DryCrops = 0;
            AssertShown(GuideGoalKind.Ship, 0, 0, GuideTarget.ShippingBox);

            Ship();
            AssertShown(GuideGoalKind.Sleep, 0, 0, GuideTarget.Bed);

            WakeNextDay();
            _facts.Coins = 60;
            AssertShown(GuideGoalKind.WaterAgain, 0, 4, GuideTarget.DryCrop);
            _facts.DryCrops = 0;
            AssertShown(GuideGoalKind.BuySeeds, 0, 0, GuideTarget.SeedShop);
            _facts.HasOpenedShop = true;
            AssertShown(GuideGoalKind.Greet, 0, 0, GuideTarget.Neighbor);
            _facts.HasGreeted = true;
            AssertShown(GuideGoalKind.SeeBoard, 0, 0, GuideTarget.Board);
            _facts.HasOpenedBoard = true;
            Assert.AreEqual(GuideGoalKind.GatherItem, Judge().Goal);
        }

        [Test]
        public void Ship_BoxTakesSeedsToo_BothBoxRulesReachSleep()
        {
            // 지금 규칙: 상자가 씨앗까지 가져간다. 심기가 끝났으면 씨앗이 없어도 잠으로 간다.
            Harvest(4);
            Plant(4);
            _facts.DryCrops = 0;
            Judge();
            Ship();
            _facts.PlantableSeeds = 0;
            AssertShown(GuideGoalKind.Sleep, 0, 0, GuideTarget.Bed);

            // 바뀐 규칙: 씨앗이 남는다. 같은 목표다.
            _facts.PlantableSeeds = 6;
            AssertShown(GuideGoalKind.Sleep, 0, 0, GuideTarget.Bed);
        }

        [Test]
        public void ShippedBeforePlanting_SeedsGone_PlantIsSkippedNotFinished()
        {
            Harvest(4);
            Judge();
            Ship();
            _facts.PlantableSeeds = 0;
            AssertShown(GuideGoalKind.Sleep, 0, 0, GuideTarget.Bed);
            Assert.IsFalse(_ledger.HasGoal("plant"), "하지 않은 심기를 끝난 것으로 적었다");

            // 돈이 생겨 씨앗을 사 오면 그때 심기가 나온다.
            WakeNextDay();
            _facts.PlantableSeeds = 2;
            AssertShown(GuideGoalKind.Plant, 0, 2, GuideTarget.FreeSoil);
        }

        [Test]
        public void Plant_FewerSeedsOrSoil_AsksOnlyForWhatFits([Values(1, 3)] int fits, [Values] bool isSoilShort)
        {
            Harvest(4);
            _facts.PlantableSeeds = isSoilShort ? 10 : fits;
            _facts.FreeSoil = isSoilShort ? fits : 10;
            AssertShown(GuideGoalKind.Plant, 0, fits, GuideTarget.FreeSoil);
            Plant(fits);
            AssertShown(GuideGoalKind.Water, 0, fits, GuideTarget.DryCrop);
        }

        [Test]
        public void Plant_LeftoverCropsStanding_AreNotCountedAsPlanted()
        {
            // 다 자란 넷이 서 있는 것만으로 "넷 심었다" 가 되면 안 된다.
            Judge();
            Assert.IsFalse(_ledger.HasGoal("plant"));
        }

        [Test]
        public void Water_OnePlantedOneWatered_DoesNotFinishWhilePlanting()
        {
            Harvest(4);
            Plant(1);
            _facts.DryCrops = 0;
            AssertShown(GuideGoalKind.Plant, 1, 4, GuideTarget.FreeSoil);
            Assert.IsFalse(_ledger.HasGoal("water"));
        }

        [Test]
        public void Water_RainOrWorkerDidIt_PassesQuietly()
        {
            Harvest(4);
            Plant(4);
            _facts.DryCrops = 0;
            _facts.IsRaining = true;
            AssertShown(GuideGoalKind.Ship, 0, 0, GuideTarget.ShippingBox);
            Assert.IsTrue(_ledger.HasGoal("water"));
        }

        [Test]
        public void WaterAgain_RainyDay_WaitsForTheNextDryDay()
        {
            FinishFirstDay();
            WakeNextDay();
            _facts.IsRaining = true;
            _facts.DryCrops = 0;
            Assert.AreNotEqual(GuideGoalKind.WaterAgain, Judge().Goal);
            Assert.IsFalse(_ledger.HasGoal("waterAgain"), "비가 준 물로 둘째 물 주기가 끝났다");

            WakeNextDay();
            _facts.IsRaining = false;
            AssertShown(GuideGoalKind.WaterAgain, 0, 4, GuideTarget.DryCrop);
        }

        [Test]
        public void Sleep_FaintedOrSleptEarly_KeepsUnfinishedRowsWithoutBlocking()
        {
            // 첫날 아무것도 하지 않고 24:00 이 지났다. 잠은 끝났고 밭일이 이어진다.
            WakeNextDay();
            AssertShown(GuideGoalKind.Harvest, 0, 4, GuideTarget.LeftoverCrop);
            Assert.IsTrue(_ledger.HasGoal("sleep"));
        }

        [Test]
        public void Harvest_GaveCropsAway_NothingToShip_StillReachesSleep()
        {
            Harvest(4);
            Plant(4);
            _facts.DryCrops = 0;
            _facts.ProduceInBag = 0;
            AssertShown(GuideGoalKind.Sleep, 0, 0, GuideTarget.Bed);
        }

        [Test]
        public void Harvest_BagFull_AsksToMakeRoomOnlyWhenTheBoxCanHelp()
        {
            _facts.HasLeftoverRoom = false;
            _facts.HasEmptySlot = false;
            _facts.CanEmptyBag = true;
            AssertShown(GuideGoalKind.MakeRoom, 0, 0, GuideTarget.ShippingBox);

            _facts.CanEmptyBag = false;
            Assert.AreNotEqual(GuideGoalKind.MakeRoom, Judge().Goal);
        }

        // ------------------------------------------------------------------ 씨앗과 재화, 첫 만남

        [Test]
        public void Broke_NoSeedsNoCoinsNoCrops_GathersGoodsThenSells()
        {
            FinishOpeningExcept("buySeeds");
            MakeBroke();
            _facts.HasRod = true;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);

            // 하나 주워도 목표는 그대로고 상자를 가리킨다 (깜박이지 않는다).
            _facts.ProduceInBag = 1;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.ShippingBox);

            // 넣으면 내일 재화가 된다. 기다리는 동안 다음 목표다.
            Ship();
            Assert.AreEqual(GuideGoalKind.Greet, Judge().Goal);
        }

        [Test]
        public void Broke_NothingToGather_IsSkipped()
        {
            FinishOpeningExcept("buySeeds");
            MakeBroke();
            _facts.HasRod = false;
            _facts.ForageSpots = 0;
            Assert.AreEqual(GuideGoalKind.Greet, Judge().Goal);
        }

        [Test]
        public void NotBroke_WhileCropsGrowOrBoxIsFull([Values] bool isBoxFilled)
        {
            FinishOpeningExcept("buySeeds");
            MakeBroke();
            _facts.HasRod = true;
            _facts.IsBoxFilled = isBoxFilled;
            _facts.PromisingCrops = isBoxFilled ? 0 : 1;
            Assert.AreEqual(GuideGoalKind.Greet, Judge().Goal);
        }

        [Test]
        public void BuySeeds_WinterShopSellsNone_Waits()
        {
            FinishOpeningExcept("buySeeds");
            _facts.Coins = 1000;
            _facts.CheapestSeedPrice = 0;
            Assert.AreEqual(GuideGoalKind.Greet, Judge().Goal);
        }

        [Test]
        public void Greet_EveryoneIndoors_ShowsTheNextRowAndComesBack()
        {
            FinishOpeningExcept(null);
            _facts.NeighborsOutdoors = 0;
            AssertShown(GuideGoalKind.SeeBoard, 0, 0, GuideTarget.Board);
            _facts.NeighborsOutdoors = 1;
            AssertShown(GuideGoalKind.Greet, 0, 0, GuideTarget.Neighbor);
        }

        // ------------------------------------------------------------------ 의뢰

        [TestCase(0, Carrot, GuideTarget.SeedShop, TestName = "Gather_Spring_CarrotFirst")]
        [TestCase(1, Catnip, GuideTarget.SeedShop, TestName = "Gather_Summer_CatnipFirst")]
        [TestCase(2, Carrot, GuideTarget.SeedShop, TestName = "Gather_Autumn_CarrotAgain")]
        public void Gather_Season_AsksForWhatEndsFirst(int season, int entry, GuideTarget target)
        {
            FinishFirstMeetings(LaterDay + season * DaysPerSeason);
            GuidePick pick = Judge();
            Assert.AreEqual(GuideGoalKind.GatherItem, pick.Goal);
            Assert.AreEqual(entry, pick.Entry);
            Assert.AreEqual(target, pick.Target);
        }

        [Test]
        public void Gather_Winter_AsksForCoinsAndThenWaits()
        {
            FinishFirstMeetings(LaterDay + 3 * DaysPerSeason);
            EmptyField();
            AssertShown(GuideGoalKind.GatherCoins, 100, 500, GuideTarget.Goods);
            _facts.HasRod = false;
            _facts.ForageSpots = 0;
            AssertShown(GuideGoalKind.GatherCoins, 100, 500, GuideTarget.None);

            // 재화까지 다 냈다. 겨울에는 구할 것이 없으니 아무것도 시키지 않고, 봄에 돌아온다.
            _facts.RemainingQuestCoins = 0;
            AssertShown(GuideGoalKind.None, 0, 0, GuideTarget.None);
            SetDay(LaterDay + 4 * DaysPerSeason);
            Assert.AreEqual(Carrot, Judge().Entry);
        }

        [Test]
        public void Gather_LastDaysOfSpring_SkipsCarrotThatCannotRipen()
        {
            FinishFirstMeetings(DaysPerSeason - 1);
            Assert.AreEqual(Catnip, Judge().Entry, "봄이 이틀 남았는데 사흘 걸리는 당근을 심으라고 한다");
        }

        [Test]
        public void Gather_CropSteps_RipeThenSeedThenShopThenNext()
        {
            FinishFirstMeetings(LaterDay);
            GuideQuestEntry carrot = _facts.GetEntry(Carrot);
            carrot.Seeds = 3;
            AssertGather(Carrot, 0, GuideTarget.FreeSoil);
            carrot.Ripe = 1;
            AssertGather(Carrot, 0, GuideTarget.RipeCrop);
            carrot.Ripe = 0;

            // 심어 둔 것으로 충분하면 다음 줄이다.
            carrot.Growing = 10;
            AssertGather(Catnip, 0, GuideTarget.SeedShop);
            carrot.Growing = 9;
            AssertGather(Carrot, 0, GuideTarget.FreeSoil);

            // 흙이 없거나 씨앗 값이 없으면 작물은 건너뛰고 오늘 난 클로버다.
            _facts.FreeSoil = 0;
            AssertGather(Clover, 0, GuideTarget.ForageSpot);
            _facts.GetEntry(Clover).IsFoundNow = false;
            AssertGather(Minnow, 0, GuideTarget.FishingWater);
            _facts.GetEntry(Minnow).IsFoundNow = false;
            Assert.AreEqual(GuideGoalKind.GatherCoins, Judge().Goal);
        }

        [Test]
        public void Gather_EnoughPlantedButDry_PointsToTheDryCrop()
        {
            FinishFirstMeetings(LaterDay);
            GuideQuestEntry carrot = _facts.GetEntry(Carrot);
            carrot.Growing = 10;
            carrot.Dry = 2;
            AssertGather(Carrot, 0, GuideTarget.DryCrop);
            carrot.Dry = 1;
            AssertGather(Carrot, 0, GuideTarget.DryCrop);

            // 물을 다 줬다. 비가 오거나 일꾼이 줘도 마른 칸이 없는 것은 같다.
            carrot.Dry = 0;
            AssertGather(Catnip, 0, GuideTarget.SeedShop);
        }

        [Test]
        public void Gather_DryCrop_ComesAfterPlantingAndBeforeTheShop()
        {
            FinishFirstMeetings(LaterDay);
            GuideQuestEntry carrot = _facts.GetEntry(Carrot);
            carrot.Seeds = 2;
            carrot.Growing = 3;
            carrot.Dry = 3;
            AssertGather(Carrot, 0, GuideTarget.FreeSoil);

            // 심는 동안 마른 칸이 늘어도 씨앗이 다할 때까지 심기다.
            carrot.Seeds = 1;
            carrot.Growing = 4;
            carrot.Dry = 4;
            AssertGather(Carrot, 0, GuideTarget.FreeSoil);
            carrot.Seeds = 0;
            carrot.Growing = 5;
            for (int dry = 5; dry > 0; dry--)
            {
                carrot.Dry = dry;
                AssertGather(Carrot, 0, GuideTarget.DryCrop);
            }

            carrot.Dry = 0;
            AssertGather(Carrot, 0, GuideTarget.SeedShop);
        }

        [Test]
        public void Gather_CountsDeliveredAndBag()
        {
            FinishFirstMeetings(LaterDay);
            _facts.GetEntry(Carrot).Delivered = 3;
            _facts.GetEntry(Carrot).InBag = 4;
            AssertGather(Carrot, 7, GuideTarget.SeedShop);
        }

        [Test]
        public void Gather_BagFull_SendsQuestItemsToTheBoardNotTheBox()
        {
            FinishFirstMeetings(LaterDay);
            GuideQuestEntry carrot = _facts.GetEntry(Carrot);
            carrot.Ripe = 1;
            carrot.HasRoom = false;
            _facts.CanEmptyBag = true;
            AssertShown(GuideGoalKind.MakeRoom, 0, 0, GuideTarget.ShippingBox);
            _facts.GetEntry(Catnip).InBag = 5;
            AssertShown(GuideGoalKind.MakeRoom, 0, 0, GuideTarget.Board);
        }

        [Test]
        public void Deliver_OnlyWhenOneLineIsFull_DoesNotFlickerWithGathering()
        {
            FinishFirstMeetings(LaterDay);
            GuideQuestEntry carrot = _facts.GetEntry(Carrot);
            carrot.InBag = 9;
            Assert.AreEqual(GuideGoalKind.GatherItem, Judge().Goal);
            carrot.InBag = 10;
            AssertShown(GuideGoalKind.Deliver, 0, 0, GuideTarget.Board);

            carrot.InBag = 0;
            carrot.Delivered = 10;
            Assert.AreEqual(Catnip, Judge().Entry);
        }

        [Test]
        public void Deliver_CoinsReached()
        {
            FinishFirstMeetings(LaterDay);
            _facts.Coins = 499;
            Assert.AreEqual(GuideGoalKind.GatherItem, Judge().Goal);
            _facts.Coins = 500;
            AssertShown(GuideGoalKind.Deliver, 0, 0, GuideTarget.Board);
        }

        [Test]
        public void GatherCoins_QuestItemsInBag_PointsToTheBoardFirst()
        {
            FinishFirstMeetings(LaterDay + 3 * DaysPerSeason);
            EmptyField();
            _facts.GetEntry(Clover).InBag = 3;
            _facts.ProduceInBag = 3;
            _facts.HasRod = false;
            _facts.ForageSpots = 0;
            AssertShown(GuideGoalKind.Deliver, 0, 0, GuideTarget.Board);
            _facts.ProduceInBag = 4;
            AssertShown(GuideGoalKind.Deliver, 0, 0, GuideTarget.Board);
            _facts.GetEntry(Clover).InBag = 0;
            AssertShown(GuideGoalKind.GatherCoins, 100, 500, GuideTarget.ShippingBox);
        }

        [Test]
        public void GatherCoins_AlwaysHasANextThingToDo()
        {
            FinishFirstMeetings(LaterDay);
            WaitForItems();
            EmptyField();
            _facts.IsCheapestSeedUseful = true;
            _facts.FreeSoil = 18;
            _facts.RipeCrops = 2;
            _facts.PlantableSeeds = 3;
            _facts.DryCrops = 4;
            _facts.PromisingCrops = 6;
            _facts.ProduceInBag = 1;
            AssertCoins(GuideTarget.RipeCrop);
            _facts.RipeCrops = 0;
            AssertCoins(GuideTarget.ShippingBox);
            _facts.ProduceInBag = 0;
            _facts.RipeCrops = 0;
            AssertCoins(GuideTarget.FreeSoil);
            _facts.PlantableSeeds = 0;
            AssertCoins(GuideTarget.DryCrop);
            _facts.DryCrops = 0;

            // 심어 둔 것까지 팔아도 모자라면 더 심고, 충분하면 오늘 할 일은 끝났다.
            _facts.ExpectedCoins = 399;
            AssertCoins(GuideTarget.SeedShop);
            _facts.ExpectedCoins = 400;
            AssertCoins(GuideTarget.Bed);
            _facts.ExpectedCoins = 0;
            _facts.IsCheapestSeedUseful = false;
            AssertCoins(GuideTarget.Bed);

            // 기다릴 것도 없으면 들에서 얻는다.
            _facts.PromisingCrops = 0;
            AssertCoins(GuideTarget.Goods);
        }

        [Test]
        public void CoinsDone_ItemsStillGrowing_ShowsWhatIsAwaited()
        {
            FinishFirstMeetings(LaterDay);
            WaitForItems();
            _facts.RemainingQuestCoins = 0;
            _facts.GetEntry(Carrot).Growing = 10;
            AssertGather(Carrot, 0, GuideTarget.Bed);
            _facts.GetEntry(Carrot).Delivered = 10;
            AssertGather(Minnow, 0, GuideTarget.Bed);
        }

        [Test]
        public void Saving_SpringIsLong_SellsCropsBeforeDelivering()
        {
            _rules = new GuideRules(PlaceholderGuide.CreateGoals(), SavingDays);
            FinishFirstMeetings(LaterDay);
            EmptyField();
            _facts.FreeSoil = 18;
            _facts.IsCheapestSeedUseful = true;
            _facts.GetEntry(Carrot).InBag = 10;
            _facts.ProduceInBag = 10;
            AssertCoins(GuideTarget.ShippingBox);
            _facts.GetEntry(Carrot).InBag = 0;
            _facts.ProduceInBag = 0;
            _facts.IsBoxFilled = true;

            // 남은 재화와 의뢰의 씨앗 값까지 채울 만큼 심은 뒤에 들의 것이다.
            _facts.ExpectedCoins = 400;
            AssertCoins(GuideTarget.SeedShop);
            _facts.ExpectedCoins = 400 + 20 * SeedPrice;
            AssertGather(Clover, 0, GuideTarget.ForageSpot);
            _facts.GetEntry(Clover).Delivered = 5;
            AssertGather(Minnow, 0, GuideTarget.FishingWater);
            _facts.GetEntry(Minnow).InBag = 5;
            _facts.ProduceInBag = 5;
            AssertShown(GuideGoalKind.Deliver, 0, 0, GuideTarget.Board);
        }

        [Test]
        public void Saving_NothingElseToday_DropsOffWhatWasPicked()
        {
            _rules = new GuideRules(PlaceholderGuide.CreateGoals(), SavingDays);
            FinishFirstMeetings(LaterDay);
            EmptyField();
            _facts.IsBoxFilled = true;
            _facts.GetEntry(Minnow).Delivered = 5;
            _facts.GetEntry(Clover).InBag = 2;
            _facts.ProduceInBag = 2;
            AssertGather(Clover, 2, GuideTarget.ForageSpot);
            _facts.GetEntry(Clover).IsFoundNow = false;
            AssertShown(GuideGoalKind.Deliver, 0, 0, GuideTarget.Board);
            _facts.GetEntry(Clover).InBag = 0;
            _facts.ProduceInBag = 0;
            AssertCoins(GuideTarget.Bed);
        }

        [Test]
        public void Saving_SeasonIsEndingOrCoinsAreIn_GathersItems()
        {
            _rules = new GuideRules(PlaceholderGuide.CreateGoals(), SavingDays);
            FinishFirstMeetings(DaysPerSeason - 9);
            Assert.AreEqual(GuideGoalKind.GatherItem, Judge().Goal);
            Assert.AreEqual(Carrot, Judge().Entry);

            SetDay(LaterDay);
            _facts.RemainingQuestCoins = 0;
            AssertGather(Carrot, 0, GuideTarget.SeedShop);
        }

        [Test]
        public void CoinsDone_NoMoneyForTheLastSeeds_FindsGoodsWithoutSellingQuestItems()
        {
            FinishFirstMeetings(LaterDay);
            EmptyField();
            for (int i = 0; i < _facts.EntryCount; i++)
            {
                _facts.GetEntry(i).Delivered = i == Carrot ? 0 : _facts.GetEntry(i).Required;
            }

            _facts.RemainingQuestCoins = 0;
            _facts.Coins = SeedPrice - 1;
            _facts.GetEntry(Carrot).InBag = 9;
            _facts.ProduceInBag = 9;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);
            _facts.ProduceInBag = 10;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Board);
            _facts.GetEntry(Carrot).Delivered = 9;
            _facts.GetEntry(Carrot).InBag = 0;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.ShippingBox);
        }

        [Test]
        public void QuestComplete_RanchThenAnimalThenFarewellOnce()
        {
            FinishFirstMeetings(LaterDay);
            CompleteQuest();
            AssertShown(GuideGoalKind.VisitRanch, 0, 0, GuideTarget.Ranch);
            _facts.HasVisitedRanch = true;
            AssertShown(GuideGoalKind.TendAnimal, 0, 0, GuideTarget.Animal);
            _facts.HasTendedAnimal = true;
            AssertShown(GuideGoalKind.Farewell, 0, 0, GuideTarget.None);
            _ledger.MarkGoal(GuideGoal.FarewellId);
            AssertShown(GuideGoalKind.None, 0, 0, GuideTarget.None);
        }

        // ------------------------------------------------------------------ 옛 저장, 껐다 켜기, 줄 빼기

        [Test]
        public void OldSave_ManyYearsLater_StartsWithWhatIsLeft()
        {
            // 이웃도 의뢰도 목장도 지낸 저장: 밭일을 다시 시키지 않고 곧 인사하고 끝난다.
            _facts = NewGame();
            SetDay(DaysPerSeason * 4 * 3 + LaterDay);
            _facts.LeftoverRipe = 0;
            _facts.HasGreeted = true;
            CompleteQuest();
            _facts.HasVisitedRanch = true;
            _facts.HasTendedAnimal = true;
            _rules.SettleOpening(_ledger);
            AssertShown(GuideGoalKind.Farewell, 0, 0, GuideTarget.None);
        }

        [Test]
        public void DoneWhileOff_IsRecordedAndNotAskedAgain()
        {
            Judge();
            _ledger.SetOn(false);
            Harvest(4);
            Ship();
            _rules.Settle(_facts, _ledger);
            _facts.HasShipped = false;
            _facts.IsBoxFilled = false;
            _ledger.SetOn(true);
            Assert.AreEqual(GuideGoalKind.Plant, Judge().Goal);
            Assert.IsTrue(_ledger.HasGoal("ship"));
        }

        [Test]
        public void ShorterTable_RowsRemoved_EndsWhereTheTableEnds()
        {
            GuideGoal[] goals = PlaceholderGuide.CreateGoals();
            Array.Resize(ref goals, 9);
            _rules = new GuideRules(goals, ItemsFirst);
            FinishFirstMeetings(LaterDay);
            Assert.AreEqual(GuideGoalKind.Farewell, Judge().Goal);
        }

        [Test]
        public void EmptyTable_ShowsNothing()
        {
            _rules = new GuideRules(Array.Empty<GuideGoal>(), ItemsFirst);
            Assert.AreEqual(GuideGoalKind.None, Judge().Goal);
        }

        // ------------------------------------------------------------------ 도장

        [Test]
        public void IsReached_OnlyWhenTheShownGoalItselfIsDone()
        {
            GuidePick harvest = Judge();
            Harvest(4);
            Judge();
            Assert.IsTrue(_rules.IsReached(harvest, 0, _facts, _ledger));

            // 심기를 보다가 씨앗이 사라져 건너뛰었다. 도장이 아니다.
            GuidePick plant = Judge();
            Assert.AreEqual(GuideGoalKind.Plant, plant.Goal);
            _facts.PlantableSeeds = 0;
            Judge();
            Assert.IsFalse(_rules.IsReached(plant, 0, _facts, _ledger));

            _facts.HasLeftoverRoom = false;
            Assert.IsFalse(_rules.IsReached(
                new GuidePick(GuideGoalKind.MakeRoom, GuidePick.NoIndex, GuidePick.NoIndex, 0, 0, GuideTarget.ShippingBox), 0, _facts, _ledger));
        }

        [Test]
        public void IsReached_QuestRows_FollowTheQuestNumbers()
        {
            FinishFirstMeetings(LaterDay);
            GuidePick gather = Judge();
            Assert.IsFalse(_rules.IsReached(gather, 0, _facts, _ledger));
            _facts.GetEntry(Carrot).InBag = 10;
            Assert.IsTrue(_rules.IsReached(gather, 0, _facts, _ledger));

            GuidePick deliver = Judge();
            Assert.AreEqual(GuideGoalKind.Deliver, deliver.Goal);
            Assert.IsFalse(_rules.IsReached(deliver, 0, _facts, _ledger));
            _facts.DeliveredTotal = 10;
            Assert.IsTrue(_rules.IsReached(deliver, 0, _facts, _ledger));
        }

        [Test]
        public void JudgeAll_DoesNotAllocate()
        {
            FinishFirstMeetings(LaterDay);
            TestDelegate judge = () =>
            {
                _rules.Settle(_facts, _ledger);
                _rules.Pick(_facts, _ledger);
            };
            judge();
            Assert.That(judge, Is.Not.AllocatingGCMemory());
        }

        // ------------------------------------------------------------------ 도우미

        private GuidePick Judge()
        {
            _rules.Settle(_facts, _ledger);
            return _rules.Pick(_facts, _ledger);
        }

        private void AssertShown(GuideGoalKind goal, int count, int total, GuideTarget target)
        {
            GuidePick pick = Judge();
            Assert.AreEqual(goal, pick.Goal);
            Assert.AreEqual(count, pick.Count, "수: " + goal);
            Assert.AreEqual(total, pick.Total, "채울 수: " + goal);
            Assert.AreEqual(target, pick.Target, "가리킬 곳: " + goal);
        }

        private void AssertCoins(GuideTarget target)
        {
            AssertShown(GuideGoalKind.GatherCoins, 100, 500, target);
        }

        // 아이템 줄에는 오늘 할 일이 없다: 작물은 심을 수 없고 들의 것은 나지 않았다.
        private void WaitForItems()
        {
            for (int i = 0; i < _facts.EntryCount; i++)
            {
                _facts.GetEntry(i).IsFoundNow = false;
                _facts.GetEntry(i).CanRipen = false;
            }
        }

        private void EmptyField()
        {
            _facts.PlantableSeeds = 0;
            _facts.PromisingCrops = 0;
            _facts.GrowingCrops = 0;
            _facts.DryCrops = 0;
            _facts.IsBoxFilled = false;
        }

        private void AssertGather(int entry, int count, GuideTarget target)
        {
            AssertShown(GuideGoalKind.GatherItem, count, _facts.GetEntry(entry).Required, target);
            Assert.AreEqual(entry, Judge().Entry);
        }

        // 새 게임의 첫 순간: 다 자란 캣닙 넷, 씨앗 열, 흙 열여덟 칸 가운데 열넷이 비었다.
        private GuideFacts NewGame()
        {
            var facts = new GuideFacts(4)
            {
                Day = 1, LeftoverTotal = 4, LeftoverRipe = 4, HasLeftoverRoom = true, PromisingCrops = 4, FreeSoil = 14, PlantableSeeds = 10,
                HasEmptySlot = true, CanEmptyBag = true, HasRod = true, CheapestSeedPrice = SeedPrice, NeighborsOutdoors = 2,
                RequiredQuestCoins = 500, RemainingQuestCoins = 500, AnimalCount = 2, ForageSpots = 3,
            };
            int[] required = { 10, 10, 5, 5 };
            for (int i = 0; i < required.Length; i++)
            {
                facts.GetEntry(i).Required = required[i];
                facts.GetEntry(i).HasRoom = true;
                facts.GetEntry(i).HasSeedRoom = true;
            }

            facts.GetEntry(Minnow).WildTarget = GuideTarget.FishingWater;
            facts.GetEntry(Clover).WildTarget = GuideTarget.ForageSpot;
            return facts;
        }

        // 계절 표를 따라 의뢰의 줄을 채운다 (GuideController 가 에셋에서 하는 것과 같은 계산).
        private void SetDay(int day)
        {
            _facts.Day = day;
            SetCrop(Catnip, Spring | Summer, 2);
            SetCrop(Carrot, Spring | Autumn, 3);
            SetWild(Minnow, Spring | Summer | Autumn);
            SetWild(Clover, Spring | Summer);
        }

        private void SetCrop(int index, int seasons, int daysToGrow)
        {
            GuideQuestEntry entry = _facts.GetEntry(index);
            entry.DaysLeft = GuideSeasons.CountDaysLeft(seasons, _facts.Day, DaysPerSeason) - daysToGrow;
            entry.CanRipen = GuideSeasons.CanRipen(seasons, _facts.Day, DaysPerSeason, daysToGrow);
            entry.SeedPrice = GuideSeasons.CountDaysLeft(seasons, _facts.Day, DaysPerSeason) > 0 ? SeedPrice : 0;
        }

        private void SetWild(int index, int seasons)
        {
            GuideQuestEntry entry = _facts.GetEntry(index);
            entry.DaysLeft = GuideSeasons.CountDaysLeft(seasons, _facts.Day, DaysPerSeason);
            entry.IsFoundNow = entry.DaysLeft > 0;
        }

        private void Harvest(int count)
        {
            _facts.LeftoverRipe -= count;
            _facts.PromisingCrops -= count;
            _facts.FreeSoil += count;
            _facts.ProduceInBag += count;
        }

        private void Plant(int count)
        {
            _facts.PlantableSeeds -= count;
            _facts.FreeSoil -= count;
            _facts.GrowingCrops += count;
            _facts.DryCrops += count;
            _facts.PromisingCrops += count;
        }

        private void Ship()
        {
            _facts.ProduceInBag = 0;
            _facts.IsBoxFilled = true;
            _facts.HasShipped = true;
        }

        private void WakeNextDay()
        {
            _facts.IsBoxFilled = false;
            _facts.DryCrops = _facts.GrowingCrops;
            SetDay(_facts.Day + 1);
        }

        private void FinishFirstDay()
        {
            Harvest(4);
            Plant(4);
            _facts.DryCrops = 0;
            Judge();
            Ship();
            Judge();
        }

        private void MakeBroke()
        {
            _facts.Coins = SeedPrice - 1;
            _facts.PlantableSeeds = 0;
            _facts.PromisingCrops = 0;
            _facts.GrowingCrops = 0;
            _facts.DryCrops = 0;
            _facts.ProduceInBag = 0;
        }

        private void FinishOpeningExcept(string openId)
        {
            _facts.LeftoverRipe = 0;
            SetDay(LaterDay);
            foreach (GuideGoal goal in PlaceholderGuide.CreateGoals())
            {
                if (goal.IsOpening && goal.Id != openId)
                {
                    _ledger.MarkGoal(goal.Id);
                }
            }
        }

        // 처음 며칠, 인사, 게시판까지 끝난 날. 재화 100, 밭은 비었다.
        private void FinishFirstMeetings(int day)
        {
            FinishOpeningExcept(null);
            _ledger.MarkGoal("greet");
            _ledger.MarkGoal("seeBoard");
            MakeBroke();
            _facts.Coins = 100;
            SetDay(day);
        }

        private void CompleteQuest()
        {
            _facts.IsQuestComplete = true;
            _facts.RemainingQuestCoins = 0;
            for (int i = 0; i < _facts.EntryCount; i++)
            {
                _facts.GetEntry(i).Delivered = _facts.GetEntry(i).Required;
            }
        }
    }
}
