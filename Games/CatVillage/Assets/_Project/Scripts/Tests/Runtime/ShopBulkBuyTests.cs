using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가게 줄의 여러 개 버튼 (M11 S5): 값 × 수를 낼 수 있을 때만 켜지고, 누르면 그 수를 전부 사거나 하나도 사지 않는다.
    /// 넓힌 밭 40 칸의 씨앗을 다섯 누름 안에 산다 (끝났다는 기준 §1-7). 가방이 모자라면 재화도 가방도 그대로고 "가방이 가득" 안내가 뜬다.
    /// 전부 [정지] 다. 봄의 Village 에서 시작한다 (가게의 줄: Catnip 씨앗 10, Carrot 씨앗 20).
    /// </summary>
    public sealed class ShopBulkBuyTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string HoeItemId = "Hoe";
        private const string WateringCanItemId = "WateringCan";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const string PumpkinItemId = "Pumpkin";
        private const string BagFullText = "Bag is full";
        private const string KoreanCode = "ko";
        private const string EnglishCode = "en";

        private const int CatnipSeedsRow = 0;
        private const int CarrotSeedsRow = 1;
        private const int CatnipSeedsPrice = 10;
        private const int CarrotSeedsPrice = 20;

        // 여러 개 버튼이 사는 수 (SO_GameSettings_Main) 와 넓힌 밭 끝 단계의 칸 수에 가까운 씨앗 40 개.
        private const int BulkCount = 10;
        private const int SeedsWanted = 40;

        // 기준 §1-7: 가게를 여는 한 누름을 넣어 다섯 누름 이내.
        private const int MaxPressesForForty = 5;
        private const int OpenShopPresses = 1;

        private const int StarterSeedCount = 6;
        private const int StarterToolCount = 1;
        private const int FullStack = 99;
        private const int NoSelectedIndex = -1;

        // Catnip 씨앗 묶음에 남은 자리가 열보다 적은 수 (95 면 넷).
        private const int StackWithRoomForFour = 95;

        private const int PlentyCoins = 1000;
        private const int NotQuiteTenCarrotSeeds = CarrotSeedsPrice * BulkCount - 1;

        private const string EnglishLabel = "x10";
        private const string KoreanLabel = "10개";

        private readonly Vector2Int _start = new Vector2Int(7, 12);

        // 테스트가 구독한 동안 받은 InventoryFull 의 수.
        private int _inventoryFullCount;

        [TearDown]
        public void TearDown()
        {
            if (Services.TryGet(out EventBus bus))
            {
                bus.Unsubscribe<InventoryFull>(OnInventoryFull);
            }
        }

        [UnityTest]
        public IEnumerator BuyMany_FortyCarrotSeeds_TakesAtMostFivePresses()
        {
            // 40 개의 값과 꼭 같은 재화다. 마지막 누름 뒤에는 두 버튼이 다 꺼진다.
            int coins = CarrotSeedsPrice * SeedsWanted;
            yield return LoadVillage(null, coins);
            Assert.AreEqual(BulkCount, Shop.BulkCount, "전제: 여러 개 버튼은 열 개를 산다");

            yield return OpenShop();
            int presses = OpenShopPresses;
            while (Bag.CountOf(CarrotSeedsItemId) < StarterSeedCount + SeedsWanted)
            {
                // 사람은 꺼진 버튼을 누를 수 없다.
                Assert.IsTrue(Shop.IsRowBuyManyable(CarrotSeedsRow), presses + " 번째 누름 앞에서 여러 개 버튼이 꺼져 있다");
                Assert.Less(presses, MaxPressesForForty, "씨앗 40 개를 다섯 누름 안에 사지 못한다");
                ClickBuyMany(CarrotSeedsRow);
                presses++;
            }

            Assert.AreEqual(StarterSeedCount + SeedsWanted, Bag.CountOf(CarrotSeedsItemId), "산 수");
            Assert.AreEqual(0, Economy.Coins, "값 × 40 만큼 재화가 줄지 않았다");
            Assert.AreEqual("0", Shop.CoinsText, "창에 보이는 재화");
            Assert.IsFalse(Shop.IsRowBuyManyable(CarrotSeedsRow), "재화 0 인데 여러 개 버튼이 켜져 있다");
            Assert.IsFalse(Shop.IsRowBuyable(CarrotSeedsRow), "재화 0 인데 Buy 가 켜져 있다");

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator Shop_CoinsForOneButNotTen_KeepsBuyAndTurnsOffBuyMany()
        {
            // Catnip 씨앗 열 개 (100) 와 꼭 같은 재화. Carrot 씨앗은 하나 (20) 는 되고 열 개 (200) 는 안 된다.
            yield return LoadVillage(null, CatnipSeedsPrice * BulkCount);

            yield return OpenShop();

            Assert.IsTrue(Shop.IsRowBuyManyable(CatnipSeedsRow), "값 × 10 과 재화가 같은 줄의 여러 개 버튼이 꺼져 있다");
            Assert.IsTrue(Shop.IsRowBuyable(CarrotSeedsRow), "하나는 살 수 있는 줄의 Buy 가 꺼져 있다");
            Assert.IsFalse(Shop.IsRowBuyManyable(CarrotSeedsRow), "열 개를 다 살 수 없는 줄의 여러 개 버튼이 켜져 있다");

            // 하나를 사 재화가 줄면 Catnip 의 여러 개 버튼도 꺼진다 (같은 호출 안에서 다시 정한다).
            ClickBuy(CatnipSeedsRow);
            Assert.IsFalse(Shop.IsRowBuyManyable(CatnipSeedsRow), "재화가 줄었는데 여러 개 버튼이 그대로 켜져 있다");
            Assert.IsTrue(Shop.IsRowBuyable(CatnipSeedsRow));

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator ShopBuyRequested_TenWithCoinsForNine_ChangesNothing()
        {
            yield return LoadVillage(null, NotQuiteTenCarrotSeeds);

            // 꺼진 버튼을 코드로 누른 것과 같다. 아홉 개만 사지 않는다.
            RequestBuyCountingInventoryFull(CarrotSeedsItemId, BulkCount);

            Assert.AreEqual(NotQuiteTenCarrotSeeds, Economy.Coins, "다 살 수 없는데 재화가 바뀌었다");
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CarrotSeedsItemId), "다 살 수 없는데 씨앗이 늘었다");
            Assert.AreEqual(0, _inventoryFullCount, "값이 모자랄 뿐인데 InventoryFull 이 나왔다");
            Assert.IsFalse(Notice.IsVisible, "값이 모자랄 뿐인데 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator BuyMany_RoomForFewerThanTen_ChangesNothingAndShowsBagIsFull()
        {
            yield return LoadVillage(FullBagJson(StackWithRoomForFour), PlentyCoins);

            EventBus bus = Services.Get<EventBus>();
            _inventoryFullCount = 0;
            bus.Subscribe<InventoryFull>(OnInventoryFull);
            try
            {
                yield return OpenShop();

                // 버튼은 재화만 본다. 가방이 모자란 까닭은 누른 뒤의 안내가 말한다.
                Assert.IsTrue(Shop.IsRowBuyManyable(CatnipSeedsRow), "전제: 값은 낼 수 있어 여러 개 버튼이 켜져 있다");
                ClickBuyMany(CatnipSeedsRow);
            }
            finally
            {
                bus.Unsubscribe<InventoryFull>(OnInventoryFull);
            }

            // 넷만 사지 않는다. 재화도 가방도 그대로고 안내만 뜬다.
            Assert.AreEqual(PlentyCoins, Economy.Coins, "다 넣지 못했는데 재화가 줄었다");
            Assert.AreEqual(StackWithRoomForFour, Bag.CountOf(CatnipSeedsItemId), "다 넣지 못했는데 묶음이 바뀌었다");
            Assert.AreEqual(1, _inventoryFullCount, "InventoryFull 은 정확히 한 번 나와야 한다");
            Assert.IsTrue(Notice.IsVisible, "가방이 가득 찼다는 안내가 뜨지 않았다");
            Assert.AreEqual(BagFullText, Notice.Text);

            // 하나씩은 여전히 들어간다.
            ClickBuy(CatnipSeedsRow);
            Assert.AreEqual(StackWithRoomForFour + 1, Bag.CountOf(CatnipSeedsItemId), "자리가 있는 하나는 사져야 한다");
            Assert.AreEqual(PlentyCoins - CatnipSeedsPrice, Economy.Coins);

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator ShopBuyRequested_CountBelowOne_ChangesNothing()
        {
            yield return LoadVillage(null, PlentyCoins);

            RequestBuyCountingInventoryFull(CarrotSeedsItemId, 0);
            RequestBuyCountingInventoryFull(CarrotSeedsItemId, -BulkCount);

            Assert.AreEqual(PlentyCoins, Economy.Coins, "수가 1 보다 작은 요청에 재화가 바뀌었다");
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CarrotSeedsItemId), "수가 1 보다 작은 요청에 씨앗이 바뀌었다");
            Assert.AreEqual(0, _inventoryFullCount);
        }

        [UnityTest]
        public IEnumerator BuyMany_Label_FollowsTheLanguage()
        {
            yield return LoadVillage(null, PlentyCoins);
            try
            {
                for (int row = 0; row < Shop.RowCount; row++)
                {
                    Assert.AreEqual(EnglishLabel, Shop.GetRowBuyManyText(row), "영어 줄 " + row.ToString(CultureInfo.InvariantCulture));
                }

                SelectLocale(KoreanCode);
                for (int row = 0; row < Shop.RowCount; row++)
                {
                    Assert.AreEqual(KoreanLabel, Shop.GetRowBuyManyText(row), "한국어 줄 " + row.ToString(CultureInfo.InvariantCulture));
                }
            }
            finally
            {
                SelectLocale(EnglishCode);
            }

            Assert.AreEqual(EnglishLabel, Shop.GetRowBuyManyText(CatnipSeedsRow), "영어로 돌아온 글자");
        }

        // [정지] 로 Village 의 Start 에서 시작한다. 밭은 비어 있다. inventoryJson 이 null 이면 시작 물품이다.
        private IEnumerator LoadVillage(string inventoryJson, int coins)
        {
            // 픽스처의 인스턴스는 테스트 사이에 남는다. 앞 테스트의 수를 지운다.
            _inventoryFullCount = 0;
            return LoadGameWithEconomy(
                true, VillageRegionId, _start, PlayModeTestHelpers.FarmJson(0), inventoryJson, PlayModeTestHelpers.EconomyJson(coins));
        }

        // 빈 칸이 없는 가방 (뒤의 칸은 낚싯대). Catnip 씨앗의 수만 정한다.
        private static string FullBagJson(int catnipSeedsCount)
        {
            return PlayModeTestHelpers.FullBagJson(
                NoSelectedIndex,
                PlayModeTestHelpers.SlotJson(HoeItemId, StarterToolCount),
                PlayModeTestHelpers.SlotJson(WateringCanItemId, StarterToolCount),
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, catnipSeedsCount),
                PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(PumpkinSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, FullStack),
                PlayModeTestHelpers.SlotJson(CarrotItemId, FullStack),
                PlayModeTestHelpers.SlotJson(PumpkinItemId, FullStack));
        }

        // 구독하는 동안 프레임을 넘기지 않으므로 finally 가 반드시 해제한다.
        private void RequestBuyCountingInventoryFull(string itemId, int count)
        {
            EventBus bus = Services.Get<EventBus>();
            bus.Subscribe<InventoryFull>(OnInventoryFull);
            try
            {
                RequestBuy(itemId, count);
            }
            finally
            {
                bus.Unsubscribe<InventoryFull>(OnInventoryFull);
            }
        }

        private void OnInventoryFull(InventoryFull message)
        {
            _inventoryFullCount++;
        }
    }
}
