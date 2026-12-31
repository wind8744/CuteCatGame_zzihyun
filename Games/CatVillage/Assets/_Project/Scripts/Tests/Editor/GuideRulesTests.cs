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
        private const int CatnipPrice = 25;
        private const int CarrotPrice = 60;

        // 처음 며칠과 첫 만남이 끝난 봄의 하루.
        private const int LaterDay = 8;

        private const int SpareSeeds = 6;

        private GuideRules _rules;
        private GuideLedger _ledger;
        private GuideFacts _facts;

        [SetUp]
        public void SetUp()
        {
            _rules = new GuideRules(PlaceholderGuide.CreateGoals(), SpareSeeds);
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
            AssertShown(GuideGoalKind.BuySeeds, 0, 6, GuideTarget.SeedShop);
            _facts.HasOpenedShop = true;
            AssertShown(GuideGoalKind.Greet, 0, 0, GuideTarget.Neighbor);
            _facts.HasGreeted = true;

            // 둘째 날에는 게시판을 모른다: 든 씨앗을 심고 물을 주고 잔다.
            AssertShown(GuideGoalKind.PlantSeeds, 0, 6, GuideTarget.FreeSoil);
            Plant(6);
            AssertShown(GuideGoalKind.WaterCrops, 4, 10, GuideTarget.DryCrop);
            _facts.DryCrops = 0;
            _facts.Coins = 0;
            AssertShown(GuideGoalKind.Rest, 0, 0, GuideTarget.Bed);

            // 셋째 날에 아는 것은 줍기다. 의뢰는 아직 모르므로 클로버를 모으라고 하지 않는다.
            WakeNextDay();
            _facts.DryCrops = 0;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);
            _facts.IsBoxFilled = true;
            AssertShown(GuideGoalKind.Rest, 0, 0, GuideTarget.Bed);

            WakeNextDay();
            _facts.DryCrops = 0;
            AssertShown(GuideGoalKind.SeeBoard, 0, 0, GuideTarget.Board);
            _facts.HasOpenedBoard = true;
            SetKept(true);
            _facts.IsErrandHere = true;
            AssertGather(GuideGoalKind.Forage, Clover, 0);
        }

        [Test]
        public void NewThings_ComeOneDayAfterAnother_ButEarlyOnesCount()
        {
            FinishOpeningExcept(null);
            _ledger.MarkGoal("greet");
            MakeBroke();
            _facts.Coins = 100;
            _facts.IsErrandHere = true;
            _facts.ForageHere = 2;
            SetDay(2);
            AssertShown(GuideGoalKind.BuyMore, 0, 10, GuideTarget.SeedShop);

            // 셋째 날: 사기 전에 여기 난 것을 주워 밑천에 보탠다.
            SetDay(3);
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);
            SetDay(4);
            AssertShown(GuideGoalKind.SeeBoard, 0, 0, GuideTarget.Board);

            // 스스로 먼저 본 사람은 그대로 이룬 것이고, 넷째 날에 다시 시키지 않는다.
            SetDay(2);
            _facts.HasOpenedBoard = true;
            Judge();

            // 들의 것을 상자가 남기는 것은 넷째 날부터다. 그 전에 의뢰의 것으로 모으게 하면 그날 저녁 상자에 팔게 된다: 셋째 날의 줍기는 여전히 밑천이다.
            SetDay(3);
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);
            SetDay(4);
            SetKept(true);
            AssertGather(GuideGoalKind.Forage, Clover, 0);
            _facts.GetEntry(Clover).IsFoundNow = false;
            AssertGather(GuideGoalKind.Fish, Minnow, 0);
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
            _facts.EmptySlots = 0;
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

            // 주웠으면 글도 그림도 가리키는 곳도 상자에 넣기다.
            _facts.ProduceInBag = 1;
            AssertShown(GuideGoalKind.SellGoods, 0, 0, GuideTarget.ShippingBox);

            // 의뢰의 것이 섞여 있어도 상자가 남기므로 그대로 넣는다. 의뢰의 것뿐이면 팔 것을 더 찾는다.
            SetKept(true);
            _facts.ProduceInBag = 2;
            _facts.GetEntry(Clover).InBag = 1;
            AssertShown(GuideGoalKind.SellGoods, 0, 0, GuideTarget.ShippingBox);
            _facts.ProduceInBag = 1;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);
            _facts.GetEntry(Clover).InBag = 0;

            // 여기 난 것이 더 있으면 하나 줍고 상자에 가지 않는다.
            _facts.ForageHere = 1;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);
            _facts.ForageHere = 0;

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
            SetDay(LaterDay + 3 * DaysPerSeason);
            _facts.Coins = 1000;
            _facts.CheapestSeedPrice = 0;
            Assert.AreEqual(GuideGoalKind.Greet, Judge().Goal);
        }

        [Test]
        public void Greet_EveryoneIndoors_ShowsTheNextRowAndComesBack()
        {
            FinishOpeningExcept(null);
            MakeBroke();
            _facts.NeighborsOutdoors = 0;
            AssertShown(GuideGoalKind.SeeBoard, 0, 0, GuideTarget.Board);
            _facts.NeighborsOutdoors = 1;
            AssertShown(GuideGoalKind.Greet, 0, 0, GuideTarget.Neighbor);
        }

        // ------------------------------------------------------------------ 의뢰

        [Test]
        public void Daily_Rows_ComeInTheOrderOfADay()
        {
            FinishFirstMeetings(LaterDay);
            _facts.IsBoxHere = true;
            _facts.IsSoilHere = true;
            _facts.HasHarvestRoom = true;
            _facts.RipeCrops = 2;
            _facts.PlantableSeeds = 3;
            _facts.GrowingCrops = 5;
            _facts.DryCrops = 4;
            _facts.PromisingCrops = 7;
            AssertShown(GuideGoalKind.PickCrops, 0, 2, GuideTarget.RipeCrop);
            _facts.RipeCrops = 0;
            _facts.ProduceInBag = 2;
            AssertShown(GuideGoalKind.SellGoods, 0, 0, GuideTarget.ShippingBox);
            _facts.ProduceInBag = 0;
            _facts.IsBoxFilled = true;
            AssertShown(GuideGoalKind.PlantSeeds, 0, 3, GuideTarget.FreeSoil);
            Plant(3);
            AssertShown(GuideGoalKind.WaterCrops, 1, 8, GuideTarget.DryCrop);
            _facts.DryCrops = 0;
            AssertGather(GuideGoalKind.Forage, Clover, 0);
            _facts.GetEntry(Clover).InBag = 5;
            _facts.ProduceInBag = 5;
            AssertGather(GuideGoalKind.Fish, Minnow, 0);
            _facts.GetEntry(Minnow).IsFoundNow = false;
            AssertShown(GuideGoalKind.Deliver, 0, 0, GuideTarget.Board);
            _facts.GetEntry(Clover).InBag = 0;
            _facts.GetEntry(Clover).Delivered = 5;
            _facts.ProduceInBag = 0;
            AssertShown(GuideGoalKind.BuyMore, 0, 10, GuideTarget.SeedShop);
            _facts.ForageHere = 1;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);
            _facts.ForageHere = 0;
            _facts.Coins = 0;
            AssertShown(GuideGoalKind.Rest, 0, 0, GuideTarget.Bed);
        }

        [Test]
        public void Daily_WaterHereBeforePlantingElsewhere()
        {
            // 마을에서 넘치는 넷을 심었다. 남은 씨앗의 흙은 농장이다.
            FinishFirstMeetings(LaterDay);
            _facts.PlantableSeeds = 5;
            _facts.GrowingCrops = 4;
            _facts.DryCrops = 4;
            _facts.DryHere = 4;
            _facts.IsSoilHere = false;
            AssertShown(GuideGoalKind.WaterCrops, 0, 4, GuideTarget.DryCrop);
            _facts.DryCrops = 0;
            _facts.DryHere = 0;
            AssertShown(GuideGoalKind.PlantSeeds, 0, 5, GuideTarget.FreeSoil);
        }

        [Test]
        public void Water_AtHome_WaitsForTheErrandsHere()
        {
            FinishFirstMeetings(LaterDay);
            _facts.GrowingCrops = 3;
            _facts.DryCrops = 3;
            _facts.DryHere = 1;
            _facts.PromisingCrops = 3;
            _facts.IsErrandHere = true;
            AssertShown(GuideGoalKind.WaterCrops, 0, 3, GuideTarget.DryCrop);
            _facts.DryCrops = 2;
            _facts.DryHere = 0;
            AssertGather(GuideGoalKind.Forage, Clover, 0);
            WaitForWild();
            _facts.Coins = 0;
            AssertShown(GuideGoalKind.WaterCrops, 1, 3, GuideTarget.DryCrop);
        }

        [Test]
        public void Plant_AtHome_WaitsForTheErrandsHere()
        {
            // 씨앗 셋을 사고 가게를 나왔다. 아직 살 것과 들의 것이 남았으면 여기서 마친다.
            FinishFirstMeetings(LaterDay);
            _facts.PlantableSeeds = 3;
            _facts.GrowingCrops = 2;
            _facts.DryCrops = 2;
            _facts.IsErrandHere = true;
            AssertGather(GuideGoalKind.Forage, Clover, 0);
            WaitForWild();
            Assert.AreEqual(GuideGoalKind.BuyMore, Judge().Goal);
            _facts.Coins = 0;
            AssertShown(GuideGoalKind.PlantSeeds, 0, 3, GuideTarget.FreeSoil);

            _facts.Coins = 100;
            _facts.IsErrandHere = false;
            _facts.IsSoilHere = true;
            AssertShown(GuideGoalKind.PlantSeeds, 0, 3, GuideTarget.FreeSoil);
        }

        [Test]
        public void Plant_FewSeedsLeft_StayHome()
        {
            FinishFirstMeetings(LaterDay);
            WaitForWild();
            _facts.Coins = 0;
            _facts.IsBoxFilled = true;
            _facts.FreeSoil = 0;
            _facts.SpareSoil = 8;
            _facts.PromisingCrops = SpareSeeds;
            _facts.PlantableSeeds = SpareSeeds - 1;
            AssertShown(GuideGoalKind.Rest, 0, 0, GuideTarget.Bed);
            _facts.PlantableSeeds = SpareSeeds;
            AssertShown(GuideGoalKind.PlantSeeds, 0, SpareSeeds, GuideTarget.FreeSoil);

            // 집의 밭이 못 익을 작물로 차서 날 자리가 없으면 몇 개여도 들고 간다.
            _facts.PlantableSeeds = 2;
            _facts.PromisingCrops = 1;
            AssertShown(GuideGoalKind.PlantSeeds, 0, 2, GuideTarget.FreeSoil);
            _facts.PromisingCrops = 2;
            AssertShown(GuideGoalKind.Rest, 0, 0, GuideTarget.Bed);

            // 이미 그 흙 앞에 와 있으면 몇 개여도 심고 간다.
            _facts.PlantableSeeds = 1;
            _facts.IsSoilHere = true;
            _facts.IsSpareSoilHere = true;
            AssertShown(GuideGoalKind.PlantSeeds, 0, 1, GuideTarget.FreeSoil);
        }

        [Test]
        public void Sell_WaitsForTheRoadHome_WhenTheBoxIsElsewhere()
        {
            FinishFirstMeetings(LaterDay);
            _facts.ProduceInBag = 3;
            _facts.PromisingCrops = 1;
            _facts.IsBoxHere = false;
            AssertGather(GuideGoalKind.Forage, Clover, 0);
            WaitForWild();
            _facts.Coins = 0;
            AssertShown(GuideGoalKind.SellGoods, 0, 0, GuideTarget.ShippingBox);
        }

        [Test]
        public void Sell_OnlyWhatTheBoxTakesInOnePress()
        {
            FinishFirstMeetings(LaterDay);
            WaitForWild();
            _facts.IsBoxHere = true;
            _facts.GetEntry(Clover).InBag = 2;
            _facts.ProduceInBag = 2;
            AssertShown(GuideGoalKind.Deliver, 0, 0, GuideTarget.Board);
            _facts.ProduceInBag = 3;
            AssertShown(GuideGoalKind.SellGoods, 0, 0, GuideTarget.ShippingBox);

            // 남기기 시작하기 전에는 상자가 다 가져간다.
            SetKept(false);
            _facts.ProduceInBag = 2;
            AssertShown(GuideGoalKind.SellGoods, 0, 0, GuideTarget.ShippingBox);
        }

        [Test]
        public void Sell_MoreGrowsHere_GathersFirst_OnlyWhileShortOfCoins()
        {
            FinishFirstMeetings(LaterDay);
            WaitForWild();
            _facts.IsBoxHere = true;
            _facts.Coins = 0;
            _facts.ProduceInBag = 1;
            _facts.ForageHere = 1;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);

            // 상자 앞에서는 마지막 칸까지 줍는다: 바로 비운다. 자리가 없으면 넣는다.
            _facts.EmptySlots = 1;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);
            _facts.EmptySlots = 0;
            AssertShown(GuideGoalKind.SellGoods, 0, 0, GuideTarget.ShippingBox);

            // 의뢰를 마칠 재화가 이미 넉넉하면 줍기를 시키지 않는다.
            _facts.EmptySlots = 5;
            _facts.Coins = 5000;
            AssertShown(GuideGoalKind.SellGoods, 0, 0, GuideTarget.ShippingBox);
        }

        [Test]
        public void Sell_WhileFishing_WaitsForTheLastCast()
        {
            // 농장의 물가에서 딴 물고기가 물 때마다 상자에 다녀오게 하지 않는다. 그날의 첫 번은 넣는다: 빈 상자로 밤을 넘기지 않는다.
            FinishFirstMeetings(LaterDay);
            _facts.IsBoxHere = true;
            _facts.GetEntry(Clover).IsFoundNow = false;
            _facts.ProduceInBag = 1;
            AssertShown(GuideGoalKind.SellGoods, 0, 0, GuideTarget.ShippingBox);
            _facts.IsBoxFilled = true;
            AssertGather(GuideGoalKind.Fish, Minnow, 0);
            _facts.GetEntry(Minnow).IsFoundNow = false;
            AssertShown(GuideGoalKind.SellGoods, 0, 0, GuideTarget.ShippingBox);
        }

        // ------------------------------------------------------------------ 가구를 놓아 보기 (M10h)

        [Test]
        public void Furnish_FromTheGiftMorningThroughTheSeventhDay([Values(1, 2, 3, 4, 7, 8)] int day)
        {
            // M10h S8: 이틀 (2–3일째) 에서 7일째까지로 늘렸다. 집에서 가구를 든 때만 보이는 줄이라 길어도 다른 목표를 가리지 않는다.
            FinishFirstDay();
            HoldGiftAtHome();
            SetDay(day);
            Assert.AreEqual(day >= 2 && day <= 7, Judge().Goal == GuideGoalKind.Furnish, "날: " + day);
            Assert.IsFalse(_ledger.HasGoal("furnish"), "하지 않은 것을 해낸 것으로 적었다");
        }

        [Test]
        public void Furnish_ComesBeforeTheField_AndIsSkippedOutdoorsOrWithoutFurniture()
        {
            FinishFirstDay();
            HoldGiftAtHome();
            SetDay(2);
            AssertShown(GuideGoalKind.Furnish, 0, 0, GuideTarget.None);
            _facts.IsAtHome = false;
            Assert.AreNotEqual(GuideGoalKind.Furnish, Judge().Goal, "집 밖에서 놓으라고 했다");
            _facts.IsAtHome = true;
            _facts.FurnitureInBag = 0;
            Assert.AreNotEqual(GuideGoalKind.Furnish, Judge().Goal, "없는 가구를 놓으라고 했다");
        }

        [Test]
        public void Furnish_StampOnceWhenPlaced_AndPickingItUpAgainDoesNotAskAgain()
        {
            FinishFirstDay();
            HoldGiftAtHome();
            SetDay(2);
            GuidePick furnish = Judge();
            Assert.AreEqual(GuideGoalKind.Furnish, furnish.Goal, "전제");
            _facts.FurnitureInBag = 0;
            _facts.PlacedFurniture = 1;
            Assert.AreNotEqual(GuideGoalKind.Furnish, Judge().Goal);
            Assert.IsTrue(_rules.IsReached(furnish, 0, Judge(), _facts, _ledger), "놓았는데 도장이 없다");

            // 놓자마자 한 번 더 눌러 다시 집었다.
            _facts.FurnitureInBag = 1;
            _facts.PlacedFurniture = 0;
            Assert.AreNotEqual(GuideGoalKind.Furnish, Judge().Goal, "해낸 목표가 다시 나왔다");
            Assert.IsTrue(_ledger.HasGoal("furnish"));
        }

        [Test]
        public void Furnish_NotDone_PassesWithoutAStamp_AndNeverHoldsTheFarewell()
        {
            FinishFirstMeetings(3);
            HoldGiftAtHome();
            GuidePick furnish = Judge();
            Assert.AreEqual(GuideGoalKind.Furnish, furnish.Goal, "전제");

            // 놓아 보라는 날들은 7일째까지다 (M10h S8. 그 전에는 3일째까지였다). 그 안에는 끝의 인사가 기다린다: 아직 해 보지 않은 것이 있다.
            SetDay(7);
            Assert.AreEqual(GuideGoalKind.Furnish, Judge().Goal, "7일째에도 묻는다");
            SetDay(8);
            Assert.IsFalse(_rules.IsReached(furnish, 0, Judge(), _facts, _ledger), "놓지 않은 가구에 도장을 찍었다");

            // 이웃에게 선물하기의 날도 놓아 보기의 날도 지난 여드레째에 축사까지 끝냈다.
            CompleteQuest();
            _facts.HasVisitedRanch = true;
            _facts.HasTendedAnimal = true;
            AssertShown(GuideGoalKind.Farewell, 0, 0, GuideTarget.None);
        }

        // ------------------------------------------------------------------ 이웃에게 선물하기 (결정 200)

        [Test]
        public void Gift_OnceOnDayThreeOrFour_WhenThereIsSomethingToSpare([Values(2, 3, 4, 5)] int day)
        {
            MakeGiftDay(day);
            Assert.AreEqual(day == 3 || day == 4, Judge().Goal == GuideGoalKind.Gift, "날: " + day);

            // 다섯째 날에는 못 했어도 지나간다. 해낸 것으로 적지 않는다.
            Assert.IsFalse(_ledger.HasGoal("gift"));
        }

        [Test]
        public void Gift_NeverAsksForQuestGoodsOrSeeds([Values] bool isQuestKnown)
        {
            MakeGiftDay(3);
            AssertShown(GuideGoalKind.Gift, 0, 0, GuideTarget.Neighbor);
            SetKept(isQuestKnown);
            _facts.GetEntry(Catnip).InBag = 1;
            _facts.PlantableSeeds = 4;
            Assert.AreNotEqual(GuideGoalKind.Gift, Judge().Goal, "의뢰에 낼 것을 선물하라고 했다");
            _facts.ProduceInBag = 2;
            AssertShown(GuideGoalKind.Gift, 0, 0, GuideTarget.Neighbor);
        }

        [Test]
        public void Gift_NobodyAroundOrAwayFromTheVillage_IsSkipped([Values] bool isAway)
        {
            MakeGiftDay(3);
            _facts.IsErrandHere = !isAway;
            _facts.NeighborsOutdoors = isAway ? 2 : 0;
            Assert.AreNotEqual(GuideGoalKind.Gift, Judge().Goal);
        }

        [Test]
        public void Gift_WaitsForWhatGrowsHere()
        {
            // 난 것이 남아 있으면 마저 줍고 나서 준다. 재화가 넉넉하면 줍기를 시키지 않으므로 바로다.
            MakeGiftDay(3);
            _facts.Coins = 0;
            _facts.ForageHere = 2;
            _facts.EmptySlots = 2;
            Assert.AreNotEqual(GuideGoalKind.Gift, Judge().Goal);
            _facts.ForageHere = 0;
            AssertShown(GuideGoalKind.Gift, 0, 0, GuideTarget.Neighbor);
        }

        [Test]
        public void Gift_AlreadyGivenOnce_IsNeverAsked()
        {
            MakeGiftDay(2);
            _facts.HasGifted = true;
            Judge();
            SetDay(3);
            Assert.AreNotEqual(GuideGoalKind.Gift, Judge().Goal);
            Assert.IsTrue(_ledger.HasGoal("gift"));
        }

        [Test]
        public void Gift_StampOnlyWhenGiven_AndNeverHoldsTheFarewell()
        {
            MakeGiftDay(4);

            // 선물 받은 깔개는 이미 놓아 봤다 (놓아 보기는 7일째까지 기다린다. 여기는 선물하기만 본다).
            _ledger.MarkGoal("furnish");
            GuidePick gift = Judge();
            Assert.AreEqual(GuideGoalKind.Gift, gift.Goal, "전제");
            SetDay(5);
            Assert.IsFalse(_rules.IsReached(gift, 0, Judge(), _facts, _ledger), "하지 않은 선물에 도장을 찍었다");
            CompleteQuest();
            _facts.HasVisitedRanch = true;
            _facts.HasTendedAnimal = true;
            AssertShown(GuideGoalKind.Farewell, 0, 0, GuideTarget.None);
            _facts.HasGifted = true;
            Judge();
            Assert.IsTrue(_rules.IsReached(gift, 0, GuidePick.None, _facts, _ledger));
        }

        // ------------------------------------------------------------------ 무엇을 몇 개 살지, 팔지 낼지

        [TestCase(4, 4)]
        [TestCase(19, 12)]
        public void Buy_CannotPayForTheQuestSeedsYet_GrowsTheCheapest(int coinsInSeeds, int expected)
        {
            // 의뢰의 씨앗 스물의 값이 없다. 먼저 심으면 상자가 남기는 것이라 재화로 돌아오지 않는다.
            FinishFirstMeetings(LaterDay);
            WaitForWild();
            _facts.FreeSoil = 12;
            _facts.SpareSoil = 0;
            _facts.PlantableSeeds = 0;
            _facts.Coins = coinsInSeeds * SeedPrice;
            AssertPurchase(GuidePick.NoIndex, expected);

            // 값이 모이면 철이 먼저 끝나는 의뢰의 것부터다.
            _facts.Coins = 20 * SeedPrice;
            AssertPurchase(Carrot, 10);
        }

        [TestCase(17, 12, TestName = "Buy_FiveOver_StaysHome")]
        [TestCase(18, 18, TestName = "Buy_SixOver_OpensTheSecondField")]
        [TestCase(30, 20, TestName = "Buy_MoreThanAllSoil_StopsAtTheSoil")]
        public void Buy_SecondField_OnlyWhenItIsWorthTheTrip(int coinsInSeeds, int expected)
        {
            FinishFirstMeetings(LaterDay);
            WaitForWild();
            MakeQuestSeedsDear();
            _facts.FreeSoil = 12;
            _facts.SpareSoil = 8;
            _facts.Coins = coinsInSeeds * SeedPrice;
            AssertShown(GuideGoalKind.BuyMore, 0, expected, GuideTarget.SeedShop);
        }

        [Test]
        public void Buy_MoneyIsInSight_BuysTheMissingQuestCrop()
        {
            // 할 일을 마저 하면 다 모인다: 상자 300, 밭 200. 의뢰의 씨앗은 스무 개다. 마을에서 차례로 산다.
            FinishFirstMeetings(LaterDay);
            _facts.IsErrandHere = true;
            WaitForWild();
            _facts.FreeSoil = 10;
            _facts.SpareSoil = 8;
            _facts.Coins = 200;
            _facts.GoodsCoins = 300;
            _facts.CropCoins = 200;
            AssertPurchase(Carrot, 10);
            _facts.GetEntry(Carrot).Seeds = 10;
            _facts.PlantableSeeds = 10;
            _facts.Coins = 100;
            AssertPurchase(Catnip, 8);

            // 집에 돌아왔고 밭은 다 찼다. 몇 개 때문에 다시 마을에 보내지 않는다.
            _facts.IsErrandHere = false;
            _facts.PlantableSeeds = 0;
            _facts.FreeSoil = 0;
            _facts.PromisingCrops = 10;
            _facts.SpareSoil = SpareSeeds - 1;
            Assert.AreNotEqual(GuideGoalKind.BuyMore, Judge().Goal);
            _facts.SpareSoil = SpareSeeds;
            AssertPurchase(Catnip, SpareSeeds);

            // 살 것이 없으면 더 사지 않는다. 남는 재화는 의뢰의 것이다.
            _facts.GetEntry(Catnip).Seeds = 10;
            Assert.AreNotEqual(GuideGoalKind.BuyMore, Judge().Goal);
        }

        [Test]
        public void Buy_QuestSeedTooDear_GrowsTheCheapestInstead()
        {
            // 재화까지 먼저 낸 옛 저장이다. 당근만 남았는데 그 씨앗 값이 없다. 여기서 멈추면 다시 움직일 밑천이 없다.
            FinishFirstMeetings(LaterDay);
            FinishAllBut(Carrot);
            _facts.GetEntry(Carrot).SeedPrice = 2 * SeedPrice;
            _facts.GetEntry(Carrot).SeedCost = 2 * SeedPrice;
            _facts.Coins = SeedPrice;
            AssertShown(GuideGoalKind.BuyMore, 0, 1, GuideTarget.SeedShop);
            Assert.AreEqual(GuidePick.NoIndex, Judge().Entry);
        }

        [Test]
        public void Buy_FieldFullOfWhatCannotRipen_StillTakesAFewToTheOtherField()
        {
            // 집의 밭이 철이 끝나 못 익을 작물로 찼다. 여섯이 안 돼도 다른 지역의 흙까지 간다: 기다려도 날 자리가 없다.
            FinishFirstMeetings(LaterDay);
            WaitForWild();
            _facts.FreeSoil = 0;
            _facts.SpareSoil = SpareSeeds - 1;
            _facts.Coins = 700;
            _facts.PromisingCrops = SpareSeeds - 1;
            Assert.AreNotEqual(GuideGoalKind.BuyMore, Judge().Goal);
            _facts.PromisingCrops = 0;
            AssertPurchase(Carrot, SpareSeeds - 1);
        }

        [Test]
        public void Village_LastEmptySlot_IsForTheSeeds()
        {
            // 마지막 칸에 주운 것이나 딴 물고기가 들어가면 비우러 상자에 갔다가 사러 다시 와야 한다. 먼저 사고, 칸이 남으면 모은다.
            FinishFirstMeetings(LaterDay);
            _facts.IsErrandHere = true;
            _facts.FreeSoil = 10;
            _facts.ForageHere = 1;
            _facts.GetEntry(Clover).IsFoundNow = false;
            _facts.EmptySlots = 1;
            Assert.AreEqual(GuideGoalKind.BuyMore, Judge().Goal);
            _facts.EmptySlots = 2;
            AssertGather(GuideGoalKind.Fish, Minnow, 0);
            _facts.GetEntry(Minnow).IsFoundNow = false;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);

            // 살 것이 없으면 마지막 칸도 채운다.
            _facts.EmptySlots = 1;
            _facts.Coins = 0;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);
            _facts.GetEntry(Minnow).IsFoundNow = true;
            AssertGather(GuideGoalKind.Fish, Minnow, 0);
        }

        [Test]
        public void Board_WhatTheBoxStillTakes_IsNeverCollected([Values] bool isErrandHere)
        {
            // 게시판을 일찍 본 며칠이다. 상자가 아직 다 가져가는 것은 어디에 있든 모으라고도 내라고도 하지 않는다: 집에 오는 순간 그것을 팔라고 하게 된다.
            FinishFirstMeetings(LaterDay);
            SetKept(false);
            _facts.IsErrandHere = isErrandHere;
            _facts.IsBoxFilled = true;
            _facts.Coins = 0;
            _facts.PromisingCrops = 1;
            AssertShown(GuideGoalKind.Rest, 0, 0, GuideTarget.Bed);
            _facts.ProduceInBag = 1;
            _facts.GetEntry(Clover).InBag = 1;
            AssertShown(GuideGoalKind.SellGoods, 0, 0, GuideTarget.ShippingBox);
        }

        [Test]
        public void Collecting_LeftHalfway_IsNeverSold()
        {
            // 넷째 날이다: 들의 것은 남기고 작물은 아직 다 간다. 마을에서 모으다 말고 집에 와도 모은 것은 상자의 것이 아니다.
            FinishFirstMeetings(4);
            _facts.GetEntry(Catnip).IsKept = false;
            _facts.GetEntry(Carrot).IsKept = false;
            _facts.IsErrandHere = true;
            AssertGather(GuideGoalKind.Forage, Clover, 0);
            _facts.GetEntry(Clover).InBag = 2;
            _facts.ProduceInBag = 2;
            AssertGather(GuideGoalKind.Forage, Clover, 2);

            // 다녀온 날의 농장에서는 더 모으지 않는다 (GuideController.IsOnTheWay). 낼 것이 있으니 게시판이다.
            _facts.IsErrandHere = false;
            _facts.IsBoxHere = true;
            WaitForWild();
            AssertShown(GuideGoalKind.Deliver, 0, 0, GuideTarget.Board);

            // 딴 것이 섞여 있으면 그것만 넣고 (작물은 아직 첫 수입이다) 다시 게시판이다.
            _facts.GetEntry(Catnip).InBag = 3;
            _facts.ProduceInBag = 5;
            AssertShown(GuideGoalKind.SellGoods, 0, 0, GuideTarget.ShippingBox);
            _facts.GetEntry(Catnip).InBag = 0;
            _facts.ProduceInBag = 2;
            AssertShown(GuideGoalKind.Deliver, 0, 0, GuideTarget.Board);
        }

        [Test]
        public void Deliver_QuestCropsAtOnce_ButTheMoneyLast()
        {
            // 게시판은 재료가 다 찬 뒤에만 재화를 받는다 (결정 202). 낼 것이 있으면 재화가 얼마든 가도 되고, 재화만으로는 가지 않는다.
            FinishFirstMeetings(LaterDay);
            WaitForWild();
            _facts.FreeSoil = 0;
            _facts.PromisingCrops = 1;
            _facts.GetEntry(Carrot).InBag = 1;
            _facts.ProduceInBag = 1;
            foreach (int coins in new[] { 0, 499, 500, 540 })
            {
                _facts.Coins = coins;
                AssertShown(GuideGoalKind.Deliver, 0, 0, GuideTarget.Board);
            }

            _facts.GetEntry(Carrot).InBag = 0;
            _facts.ProduceInBag = 0;
            AssertShown(GuideGoalKind.Rest, 0, 0, GuideTarget.Bed);
            FinishItems(GuidePick.NoIndex);
            _facts.Coins = 499;
            AssertShown(GuideGoalKind.Rest, 0, 0, GuideTarget.Bed);
            _facts.Coins = 500;
            AssertShown(GuideGoalKind.Deliver, 0, 0, GuideTarget.Board);
        }

        [Test]
        public void Buy_StopsWhenEnoughIsComing()
        {
            // 의뢰의 것은 다 심었거나 냈다. 재화가 모자란 만큼만 더 불린다.
            FinishFirstMeetings(LaterDay);
            FinishItems(Catnip);
            _facts.GetEntry(Catnip).Growing = 10;
            _facts.PromisingCrops = 10;
            _facts.FreeSoil = 10;
            _facts.CropCoins = 10 * CatnipPrice;
            _facts.Coins = 499;
            AssertPurchase(GuidePick.NoIndex, 10);
            _facts.Coins = 500;
            AssertShown(GuideGoalKind.Rest, 0, 0, GuideTarget.Bed);

            // 자라는 캣닙 열은 의뢰의 몫이라 재화로 세지 않는다. 하나 더 자라면 그것은 팔 것이다.
            _facts.Coins = 499;
            _facts.GetEntry(Catnip).Growing = 11;
            _facts.CropCoins = 11 * CatnipPrice;
            AssertShown(GuideGoalKind.Rest, 0, 0, GuideTarget.Bed);
        }

        [Test]
        public void Buy_KeepsGrowingForTheSeedsOfAnotherSeason()
        {
            // 당근은 이 철에 못 심는다. 의뢰의 몫만 모였다고 멈추면 제철이 왔을 때 씨앗을 살 값이 없다.
            FinishFirstMeetings(LaterDay);
            FinishItems(Carrot);
            _facts.GetEntry(Carrot).CanRipen = false;
            _facts.FreeSoil = 10;
            _facts.Coins = 500 + (10 * _facts.GetEntry(Carrot).SeedCost) - 1;
            AssertPurchase(GuidePick.NoIndex, 10);
            _facts.Coins++;
            Assert.AreNotEqual(GuideGoalKind.BuyMore, Judge().Goal);
        }

        [Test]
        public void SeasonEnding_BuysWhatEndsFirst()
        {
            FinishFirstMeetings(DaysPerSeason - 9);
            WaitForWild();
            _facts.Coins = 20 * SeedPrice;
            AssertPurchase(Carrot, 10);
            _facts.GetEntry(Carrot).HasSeedRoom = false;
            AssertPurchase(Catnip, 10);
        }

        [Test]
        public void LastDaysOfSpring_SkipsCarrotThatCannotRipen()
        {
            FinishFirstMeetings(DaysPerSeason - 1);
            WaitForWild();
            AssertPurchase(Catnip, 10);

            // 봄의 마지막 날에 심은 캣닙도 여름에 익는다. 재화가 모자라도 멈추지 않는다.
            SetDay(DaysPerSeason);
            WaitForWild();
            _facts.Coins = 40;
            AssertPurchase(GuidePick.NoIndex, 4);
        }

        [Test]
        public void Winter_SellsWhatIsThere_ThenWaitsForSpring()
        {
            FinishFirstMeetings(LaterDay + 3 * DaysPerSeason);
            _facts.IsCheapestSeedUseful = false;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);
            _facts.HasRod = false;
            _facts.ForageSpots = 0;
            AssertShown(GuideGoalKind.None, 0, 0, GuideTarget.None);
            SetDay(LaterDay + 4 * DaysPerSeason);
            Assert.AreNotEqual(GuideGoalKind.None, Judge().Goal);
        }

        [Test]
        public void Rest_NothingToWaitFor_FindsGoodsWithoutSellingQuestItems()
        {
            FinishFirstMeetings(LaterDay);
            FinishAllBut(Carrot);
            _facts.Coins = SeedPrice - 1;
            _facts.GetEntry(Carrot).InBag = 9;
            _facts.ProduceInBag = 9;
            AssertShown(GuideGoalKind.Deliver, 0, 0, GuideTarget.Board);
            _facts.GetEntry(Carrot).InBag = 0;
            _facts.GetEntry(Carrot).Delivered = 9;
            _facts.ProduceInBag = 0;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);
            _facts.ProduceInBag = 1;
            AssertShown(GuideGoalKind.SellGoods, 0, 0, GuideTarget.ShippingBox);
        }

        [Test]
        public void Rest_NoSeedMoneyAfterPaying_FindsOneThingADay()
        {
            FinishFirstMeetings(LaterDay);
            FinishAllBut(Carrot);
            _facts.Coins = SeedPrice - 1;
            _facts.PromisingCrops = 1;
            AssertShown(GuideGoalKind.FindGoods, 0, 0, GuideTarget.Goods);
            _facts.IsBoxFilled = true;
            AssertShown(GuideGoalKind.Rest, 0, 0, GuideTarget.Bed);

        }

        [Test]
        public void Ship_OnlyQuestGoodsInTheBag_IsNotAsked()
        {
            FinishOpeningExcept("ship");
            SetKept(true);
            _facts.GetEntry(Clover).InBag = 2;
            _facts.ProduceInBag = 2;
            Assert.AreNotEqual(GuideGoalKind.Ship, Judge().Goal);

            // 팔 것이 함께 있으면 상자를 가르친다.
            _facts.ProduceInBag = 3;
            AssertShown(GuideGoalKind.Ship, 0, 0, GuideTarget.ShippingBox);
        }

        [Test]
        public void Buy_BagFull_AsksToMakeRoom([Values] bool isQuestSeed)
        {
            FinishFirstMeetings(LaterDay);
            WaitForWild();
            if (isQuestSeed)
            {
                FinishAllBut(Carrot);
            }
            else
            {
                MakeQuestSeedsDear();
            }

            _facts.HasCheapestSeedRoom = false;
            _facts.GetEntry(Catnip).HasSeedRoom = false;
            _facts.GetEntry(Carrot).HasSeedRoom = false;
            AssertShown(GuideGoalKind.MakeRoom, 0, 0, GuideTarget.ShippingBox);
            _facts.CanEmptyBag = false;
            Assert.AreNotEqual(GuideGoalKind.BuyMore, Judge().Goal);
        }

        [Test]
        public void Fish_AnotherFishWouldNotFit_AsksToMakeRoom()
        {
            FinishFirstMeetings(LaterDay);
            _facts.GetEntry(Clover).IsFoundNow = false;
            _facts.HasFishRoom = false;
            AssertShown(GuideGoalKind.MakeRoom, 0, 0, GuideTarget.ShippingBox);
            _facts.HasFishRoom = true;
            AssertGather(GuideGoalKind.Fish, Minnow, 0);
        }

        [Test]
        public void BagFull_SendsQuestItemsToTheBoardNotTheBox()
        {
            FinishFirstMeetings(LaterDay);
            _facts.RipeCrops = 1;
            _facts.HasHarvestRoom = false;
            _facts.CanEmptyBag = true;
            _facts.ProduceInBag = 3;
            AssertShown(GuideGoalKind.MakeRoom, 0, 0, GuideTarget.ShippingBox);

            // 팔 것과 의뢰의 것이 섞였으면 가까운 데서 비운다. 의뢰의 것뿐이면 어디서든 게시판이다: 상자는 그것을 받지 않는다.
            _facts.GetEntry(Clover).InBag = 2;
            AssertShown(GuideGoalKind.MakeRoom, 0, 0, GuideTarget.ShippingBox);
            _facts.IsErrandHere = true;
            AssertShown(GuideGoalKind.MakeRoom, 0, 0, GuideTarget.Board);
            _facts.IsErrandHere = false;
            _facts.GetEntry(Clover).InBag = 3;
            AssertShown(GuideGoalKind.MakeRoom, 0, 0, GuideTarget.Board);
        }

        [Test]
        public void Tally_CountsWhatIsDone_AndStartsOverWithTheGoalOrTheDay()
        {
            var tally = new GuideTally();
            GuideQuestEntry carrot = _facts.GetEntry(Carrot);
            var buy = new GuidePick(GuideGoalKind.BuyMore, 1, Carrot, 0, 10, GuideTarget.SeedShop);
            _facts.Day = 5;
            AssertCount(0, 10, tally.Count(buy, _facts));
            carrot.Seeds = 7;
            AssertCount(7, 10, tally.Count(buy.WithCount(0, 3), _facts));

            // 살 수 있는 수가 늘어도 이미 산 것은 그대로다.
            AssertCount(7, 12, tally.Count(buy.WithCount(0, 5), _facts));
            _facts.Day = 6;
            AssertCount(0, 5, tally.Count(buy.WithCount(0, 5), _facts));
            AssertCount(0, 4, tally.Count(new GuidePick(GuideGoalKind.BuyMore, 1, Catnip, 0, 4, GuideTarget.SeedShop), _facts));

            var water = new GuidePick(GuideGoalKind.WaterCrops, 1, GuidePick.NoIndex, 3, 9, GuideTarget.DryCrop);
            AssertCount(3, 9, tally.Count(water, _facts));
        }

        [Test]
        public void Tally_CoinsSpentOrSeedsSoldElsewhere_AreNotDone()
        {
            var tally = new GuideTally();
            var buy = new GuidePick(GuideGoalKind.BuyMore, 1, GuidePick.NoIndex, 0, 10, GuideTarget.SeedShop);
            _facts.CheapestSeeds = 0;
            AssertCount(0, 10, tally.Count(buy, _facts));
            AssertCount(0, 6, tally.Count(buy.WithCount(0, 6), _facts));
            _facts.CheapestSeeds = 2;
            AssertCount(2, 6, tally.Count(buy.WithCount(0, 4), _facts));

            var plant = new GuidePick(GuideGoalKind.PlantSeeds, 2, GuidePick.NoIndex, 0, 8, GuideTarget.FreeSoil);
            AssertCount(0, 8, tally.Count(plant, _facts));
            AssertCount(0, 5, tally.Count(plant.WithCount(0, 5), _facts));
            _facts.GrowingCrops += 1;
            AssertCount(1, 5, tally.Count(plant.WithCount(0, 4), _facts));

            _facts.RipeCrops = 3;
            var harvest = new GuidePick(GuideGoalKind.PickCrops, 3, GuidePick.NoIndex, 0, 3, GuideTarget.RipeCrop);
            AssertCount(0, 3, tally.Count(harvest, _facts));
            _facts.RipeCrops = 2;
            AssertCount(1, 3, tally.Count(harvest.WithCount(0, 2), _facts));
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
            Array.Resize(ref goals, 8);
            _rules = new GuideRules(goals, SpareSeeds);
            FinishFirstMeetings(LaterDay);
            Assert.AreEqual(GuideGoalKind.Farewell, Judge().Goal);
        }

        [Test]
        public void EmptyTable_ShowsNothing()
        {
            _rules = new GuideRules(Array.Empty<GuideGoal>(), SpareSeeds);
            Assert.AreEqual(GuideGoalKind.None, Judge().Goal);
        }

        // ------------------------------------------------------------------ 도장

        [Test]
        public void IsReached_OnlyWhenTheShownGoalItselfIsDone()
        {
            GuidePick harvest = Judge();
            Harvest(4);
            Judge();
            Assert.IsTrue(_rules.IsReached(harvest, 0, GuidePick.None, _facts, _ledger));

            // 심기를 보다가 씨앗이 사라져 건너뛰었다. 도장이 아니다.
            GuidePick plant = Judge();
            Assert.AreEqual(GuideGoalKind.Plant, plant.Goal);
            _facts.PlantableSeeds = 0;
            Judge();
            Assert.IsFalse(_rules.IsReached(plant, 0, GuidePick.None, _facts, _ledger));

            _facts.HasLeftoverRoom = false;
            Assert.IsFalse(_rules.IsReached(
                new GuidePick(GuideGoalKind.MakeRoom, GuidePick.NoIndex, GuidePick.NoIndex, 0, 0, GuideTarget.ShippingBox), 0, GuidePick.None, _facts, _ledger));
        }

        [Test]
        public void IsReached_DailyWork_OnlyWhenAQuestRowOrTheDayIsDone()
        {
            FinishFirstMeetings(LaterDay);
            var rest = new GuidePick(GuideGoalKind.Rest, 1, GuidePick.NoIndex, 0, 0, GuideTarget.Bed);
            var plant = new GuidePick(GuideGoalKind.PlantSeeds, 1, GuidePick.NoIndex, 0, 3, GuideTarget.FreeSoil);
            foreach (GuideGoal goal in PlaceholderGuide.CreateGoals())
            {
                if (goal.IsOneTime || goal.Kind == GuideGoalKind.WaterCrops || goal.Kind == GuideGoalKind.Deliver)
                {
                    continue;
                }

                var shown = new GuidePick(goal.Kind, 1, GuidePick.NoIndex, 0, 0, GuideTarget.None);
                Assert.IsFalse(_rules.IsReached(shown, 0, rest, _facts, _ledger), "잦게 바뀌는 일마다 도장이 찍힌다: " + goal.Kind);
            }

            _facts.GrowingCrops = 4;
            var water = new GuidePick(GuideGoalKind.WaterCrops, 1, GuidePick.NoIndex, 4, 4, GuideTarget.DryCrop);
            Assert.IsTrue(_rules.IsReached(water, 0, rest, _facts, _ledger));
            Assert.IsFalse(_rules.IsReached(water, 0, plant, _facts, _ledger));
            _facts.DryCrops = 1;
            Assert.IsFalse(_rules.IsReached(water, 0, rest, _facts, _ledger));

            var deliver = new GuidePick(GuideGoalKind.Deliver, 1, GuidePick.NoIndex, 0, 0, GuideTarget.Board);
            _facts.GetEntry(Clover).Delivered = 4;
            Assert.IsFalse(_rules.IsReached(deliver, 0, plant, _facts, _ledger));
            _facts.GetEntry(Clover).Delivered = 5;
            Assert.IsTrue(_rules.IsReached(deliver, 0, plant, _facts, _ledger));
        }

        [Test]
        public void IsReached_ShopSeenButNothingBought_IsNoStamp()
        {
            FinishOpeningExcept("buySeeds");
            MakeBroke();
            _facts.Coins = 60;
            GuidePick buy = Judge();
            Assert.AreEqual(GuideGoalKind.BuySeeds, buy.Goal);
            _facts.HasOpenedShop = true;
            Judge();
            Assert.IsFalse(_rules.IsReached(buy, 0, Judge(), _facts, _ledger));
            _facts.Coins = 0;
            Assert.IsTrue(_rules.IsReached(buy, 0, Judge(), _facts, _ledger));
        }

        [Test]
        public void QuestTail_FromTheBoardUntilTheQuestIsDone()
        {
            FinishOpeningExcept(null);
            Judge();
            Assert.IsFalse(_rules.HasQuestTail(_facts, _ledger));
            _facts.HasOpenedBoard = true;
            Judge();
            Assert.IsTrue(_rules.HasQuestTail(_facts, _ledger));
            Assert.AreEqual(5, _facts.QuestRows);
            Assert.AreEqual(0, _facts.CountFinishedRows());
            CompleteQuest();
            Assert.AreEqual(5, _facts.CountFinishedRows());
            Assert.IsFalse(_rules.HasQuestTail(_facts, _ledger));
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

        [Test]
        public void JudgeBrokeWithGoodsInTheBag_DoesNotAllocate()
        {
            FinishOpeningExcept("buySeeds");
            MakeBroke();
            _facts.ProduceInBag = 1;
            Assert.AreEqual(GuideGoalKind.SellGoods, Judge().Goal, "전제");
            TestDelegate judge = () => _rules.Pick(_facts, _ledger);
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

        // 들의 것은 오늘 나지 않았다.
        private void WaitForWild()
        {
            _facts.GetEntry(Minnow).IsFoundNow = false;
            _facts.GetEntry(Clover).IsFoundNow = false;
        }

        // 재화까지 먼저 낸 옛 저장. 지금의 게시판에서는 재료가 다 차기 전에 재화를 낼 수 없다.
        private void FinishAllBut(int open)
        {
            _facts.RemainingQuestCoins = 0;
            FinishItems(open);
        }

        private void FinishItems(int open)
        {
            for (int i = 0; i < _facts.EntryCount; i++)
            {
                _facts.GetEntry(i).Delivered = i == open ? 0 : _facts.GetEntry(i).Required;
            }
        }

        private void AssertGather(GuideGoalKind goal, int entry, int count)
        {
            AssertShown(goal, count, _facts.GetEntry(entry).Required, goal == GuideGoalKind.Fish ? GuideTarget.FishingWater : GuideTarget.ForageSpot);
            Assert.AreEqual(entry, Judge().Entry);
        }

        // 의뢰의 씨앗 값을 다 치르기에는 재화가 한참 모자라다.
        private void MakeQuestSeedsDear()
        {
            _facts.GetEntry(Carrot).SeedCost = 100 * SeedPrice;
            _facts.GetEntry(Carrot).SeedPrice = 100 * SeedPrice;
        }

        // 처음 며칠의 하루: 마을에 와 있고 인사했고 들에서 주운 것 하나가 가방에 있다. 상자에 넣고 왔고 살 재화는 없다. 의뢰는 모른다.
        private void MakeGiftDay(int day)
        {
            FinishOpeningExcept(null);
            _ledger.MarkGoal("greet");
            _ledger.MarkGoal(GuideGoal.BoardSeenId);
            MakeBroke();
            _facts.IsBoxFilled = true;
            SetDay(day);
            WaitForWild();
            _facts.IsErrandHere = true;
            _facts.HasGreeted = true;
            _facts.ProduceInBag = 1;
        }

        private void HoldGiftAtHome()
        {
            _facts.IsAtHome = true;
            _facts.FurnitureInBag = 1;
        }

        private void AssertPurchase(int entry, int count)
        {
            AssertShown(GuideGoalKind.BuyMore, 0, count, GuideTarget.SeedShop);
            Assert.AreEqual(entry, Judge().Entry, "살 씨앗");
        }

        private static void AssertCount(int count, int total, GuidePick pick)
        {
            Assert.AreEqual(count + "/" + total, pick.Count + "/" + pick.Total);
        }

        // 새 게임의 첫 순간: 다 자란 캣닙 넷, 씨앗 열, 흙 열여덟 칸 가운데 열넷이 비었다.
        private GuideFacts NewGame()
        {
            var facts = new GuideFacts(4)
            {
                Day = 1, LeftoverTotal = 4, LeftoverRipe = 4, HasLeftoverRoom = true, PromisingCrops = 4, FreeSoil = 14, PlantableSeeds = 10,
                EmptySlots = 5, CanEmptyBag = true, HasRod = true, CheapestSeedPrice = SeedPrice, NeighborsOutdoors = 2,
                RequiredQuestCoins = 500, RemainingQuestCoins = 500, AnimalCount = 2, ForageSpots = 3, IsCheapestSeedUseful = true,
                HasCheapestSeedRoom = true, HasFishRoom = true,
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
            entry.SellPrice = index == Catnip ? CatnipPrice : CarrotPrice;
            entry.DaysLeft = GuideSeasons.CountDaysLeft(seasons, _facts.Day, DaysPerSeason) - daysToGrow;
            entry.CanRipen = GuideSeasons.CanRipen(seasons, _facts.Day, DaysPerSeason, daysToGrow);
            entry.SeedCost = SeedPrice;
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
            _ledger.MarkGoal(GuideGoal.BoardSeenId);
            MakeBroke();
            _facts.Coins = 100;
            SetKept(true);
            SetDay(day);
        }

        // 출하 상자가 의뢰의 것을 남기기 시작했는지. 진짜는 줄마다 다르다 (QuestController.IsKeeping).
        private void SetKept(bool isKept)
        {
            for (int i = 0; i < _facts.EntryCount; i++)
            {
                _facts.GetEntry(i).IsKept = isKept;
            }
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
