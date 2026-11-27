using System;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>
    /// 출하 상자에 든 것의 넣기와 전부 팔기를 Unity 없이 확인한다.
    /// 파는 값은 에셋이 아니라 테스트가 넘긴다 (개박하 25, 당근 60, 호박 130, 당근 씨앗 10, 그 밖은 0).
    /// </summary>
    public sealed class ShipmentTests
    {
        private const string Catnip = "Catnip";
        private const string Carrot = "Carrot";
        private const string Pumpkin = "Pumpkin";

        // 씨앗. 상자는 수확물과 같은 길로 받고, 값만 다르다 (사는 값 20 의 절반).
        private const string CarrotSeeds = "CarrotSeeds";

        // 값이 없는 아이템. 팔리는 수에는 들어가고 값은 0 이다.
        private const string Ghost = "Ghost";

        private const int CatnipPrice = 25;
        private const int CarrotPrice = 60;
        private const int PumpkinPrice = 130;
        private const int CarrotSeedsPrice = 10;

        [Test]
        public void Add_NewItem_AppendsEntry()
        {
            var shipment = new Shipment();
            Assert.AreEqual(0, shipment.EntryCount, "준비: 새 상자는 비어 있다");

            shipment.Add(Catnip, 3);

            Assert.AreEqual(1, shipment.EntryCount);
            AssertEntry(shipment, 0, Catnip, 3);
        }

        [Test]
        public void Add_SameItemAgain_MergesIntoOneEntry()
        {
            var shipment = new Shipment();

            shipment.Add(Catnip, 3);
            shipment.Add(Catnip, 2);

            Assert.AreEqual(1, shipment.EntryCount, "같은 아이템은 항목 하나에 모인다");
            AssertEntry(shipment, 0, Catnip, 5);
        }

        [Test]
        public void Add_SeveralItems_KeepsFirstAddedOrder()
        {
            var shipment = new Shipment();

            shipment.Add(Pumpkin, 1);
            shipment.Add(Catnip, 1);
            shipment.Add(Carrot, 1);
            shipment.Add(Catnip, 1);

            // 처음 넣은 순서가 저장 순서다. 다시 넣은 개박하는 자기 자리에 남는다.
            Assert.AreEqual(3, shipment.EntryCount);
            AssertEntry(shipment, 0, Pumpkin, 1);
            AssertEntry(shipment, 1, Catnip, 2);
            AssertEntry(shipment, 2, Carrot, 1);
        }

        [TestCase("", 1)]
        [TestCase(null, 1)]
        [TestCase("Catnip", 0)]
        public void Add_InvalidArgument_Throws(string itemId, int count)
        {
            var shipment = new Shipment();

            // 수가 범위 밖이면 ArgumentOutOfRangeException 이다. 그것도 ArgumentException 으로 잡힌다.
            Assert.Catch<ArgumentException>(() => shipment.Add(itemId, count));

            Assert.AreEqual(0, shipment.EntryCount, "던진 호출은 항목을 만들지 않는다");
        }

        [Test]
        public void TotalCount_TwoEntries_SumsCounts()
        {
            var shipment = new Shipment();
            shipment.Add(Catnip, 3);
            shipment.Add(Pumpkin, 1);

            Assert.AreEqual(4, shipment.TotalCount);
            Assert.AreEqual(3, shipment.CountOf(Catnip));
            Assert.AreEqual(0, shipment.CountOf(Ghost), "상자에 없는 아이템");
            Assert.AreEqual(0, shipment.CountOf(string.Empty), "빈 id");
        }

        [Test]
        public void SellAll_PricedItems_ReturnsSumAndEmptiesBin()
        {
            var shipment = new Shipment();
            shipment.Add(Catnip, 3);
            shipment.Add(Pumpkin, 1);

            int earned = shipment.SellAll(SellPriceOf, out int itemCount);

            Assert.AreEqual(205, earned, "25 x 3 + 130 x 1");
            Assert.AreEqual(4, itemCount);
            Assert.AreEqual(0, shipment.EntryCount, "팔면 전부 비워진다");
            Assert.AreEqual(0, shipment.TotalCount);
        }

        [Test]
        public void Add_SeedsAndTheirProduce_KeepsSeparateEntries()
        {
            var shipment = new Shipment();

            shipment.Add(Carrot, 2);
            shipment.Add(CarrotSeeds, 6);
            shipment.Add(Carrot, 1);

            // 씨앗과 그 수확물은 id 가 다른 아이템이다. 항목이 섞이지 않는다.
            Assert.AreEqual(2, shipment.EntryCount);
            AssertEntry(shipment, 0, Carrot, 3);
            AssertEntry(shipment, 1, CarrotSeeds, 6);
            Assert.AreEqual(9, shipment.TotalCount);
        }

        [Test]
        public void SellAll_SeedsAndProduce_SumsEachAtItsOwnPrice()
        {
            var shipment = new Shipment();
            shipment.Add(CarrotSeeds, 6);
            shipment.Add(Catnip, 3);

            int earned = shipment.SellAll(SellPriceOf, out int itemCount);

            Assert.AreEqual(135, earned, "10 x 6 + 25 x 3");
            Assert.AreEqual(9, itemCount, "팔린 수는 씨앗을 포함해 센다");
            Assert.AreEqual(0, shipment.EntryCount, "팔면 전부 비워진다");
        }

        [Test]
        public void SellAll_ItemWithoutPrice_CountsItemButEarnsNothing()
        {
            var shipment = new Shipment();
            shipment.Add(Ghost, 2);
            shipment.Add(Catnip, 1);

            int earned = shipment.SellAll(SellPriceOf, out int itemCount);

            Assert.AreEqual(CatnipPrice, earned, "값이 없는 아이템은 0 으로 센다");
            Assert.AreEqual(3, itemCount, "값이 없어도 팔린 수에는 들어간다");
            Assert.AreEqual(0, shipment.EntryCount);
        }

        [Test]
        public void SellAll_EmptyBin_ReturnsZero()
        {
            var shipment = new Shipment();

            int earned = shipment.SellAll(SellPriceOf, out int itemCount);

            Assert.AreEqual(0, earned);
            Assert.AreEqual(0, itemCount);
            Assert.AreEqual(0, shipment.EntryCount);
        }

        [Test]
        public void SellAll_NullPriceFunction_ThrowsAndKeepsBin()
        {
            var shipment = new Shipment();
            shipment.Add(Catnip, 3);

            Assert.Throws<ArgumentNullException>(() => shipment.SellAll(null, out int _));

            Assert.AreEqual(1, shipment.EntryCount, "던진 호출은 상자를 비우지 않는다");
            AssertEntry(shipment, 0, Catnip, 3);
            Assert.AreEqual(3, shipment.TotalCount);
        }

        [Test]
        public void SellAll_CalledAgain_EarnsNothing()
        {
            var shipment = new Shipment();
            shipment.Add(Catnip, 2);

            int firstEarned = shipment.SellAll(SellPriceOf, out int firstCount);
            int secondEarned = shipment.SellAll(SellPriceOf, out int secondCount);

            Assert.AreEqual(50, firstEarned);
            Assert.AreEqual(2, firstCount);

            // 여러 날을 한꺼번에 넘길 때 첫날에만 팔린다.
            Assert.AreEqual(0, secondEarned);
            Assert.AreEqual(0, secondCount);
        }

        [Test]
        public void SellAll_HugeTotal_SaturatesAtIntMax()
        {
            var shipment = new Shipment();
            shipment.Add(Pumpkin, int.MaxValue);

            int earned = shipment.SellAll(SellPriceOf, out int itemCount);

            Assert.AreEqual(int.MaxValue, earned, "값의 합은 int 의 끝에서 멈춘다. 넘쳐서 음수가 되지 않는다");
            Assert.AreEqual(int.MaxValue, itemCount);
            Assert.AreEqual(0, shipment.EntryCount);
        }

        // 테스트의 가짜 값표. 수확물 셋과 당근 씨앗만 값이 있다.
        private static int SellPriceOf(string itemId)
        {
            if (itemId == CarrotSeeds)
            {
                return CarrotSeedsPrice;
            }

            return itemId == Catnip ? CatnipPrice : itemId == Carrot ? CarrotPrice : itemId == Pumpkin ? PumpkinPrice : 0;
        }

        private static void AssertEntry(Shipment shipment, int index, string itemId, int count)
        {
            Assert.AreEqual(itemId, shipment.GetItemId(index), "항목의 아이템");
            Assert.AreEqual(count, shipment.GetCount(index), "항목의 수");
            Assert.AreEqual(count, shipment.CountOf(itemId), "아이템으로 물은 수");
        }
    }
}
