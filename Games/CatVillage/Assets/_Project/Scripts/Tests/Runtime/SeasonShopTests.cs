using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Data;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가게가 그날의 계절에 심을 수 있는 씨앗만 줄에 놓고 파는지 Game 씬에서 확인한다: 계절마다의 줄, 쓰지 않는 줄, 철 지난 씨앗의 구매 요청.
    /// 전부 [정지] 다.
    /// </summary>
    public sealed class SeasonShopTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";

        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";
        private const string TomatoSeedsItemId = "TomatoSeeds";
        private const string RadishSeedsItemId = "RadishSeeds";
        private const string CabbageSeedsItemId = "CabbageSeeds";

        // 씨앗의 값이 가게의 줄에 보이는 글자.
        private const string CatnipSeedsPriceText = "10";
        private const string CarrotSeedsPriceText = "20";
        private const string PumpkinSeedsPriceText = "40";
        private const string TomatoSeedsPriceText = "30";
        private const string RadishSeedsPriceText = "15";
        private const string CabbageSeedsPriceText = "50";

        // 줄 아래의 아이콘.
        private const string IconName = "Icon";

        // 가게 창의 줄 수와, 계절마다 쓰는 줄의 수.
        private const int ShopRowCount = 3;
        private const int TwoRows = 2;
        private const int FirstRow = 0;
        private const int SecondRow = 1;
        private const int ThirdRow = 2;

        private const int FirstDay = 1;
        private const int LastSpringDay = 28;
        private const int LastWinterDay = 112;
        private const int WakeMinute = 360;
        private const int MidMorningMinute = 600;

        // 새 게임의 가방: 씨앗(Catnip, Carrot)은 여섯 개씩이고 칸 2 가 첫 빈 칸이다 (M11 S7: 괭이와 물뿌리개가 없다).
        private const int StarterSeedCount = 6;
        private const int SeedsAfterOneBought = 7;
        private const int FirstExtraSlot = 2;

        // 2·3번: 무엇이든 살 수 있는 재화. Carrot 씨앗(20)을 사면 480 이 남는다.
        private const int PlentyCoins = 500;
        private const int CoinsAfterCarrotSeeds = 480;

        // 4·5번: 여름의 Tomato 씨앗(30)을 사면 70 이 남는다.
        private const int HundredCoins = 100;
        private const int CoinsAfterTomatoSeeds = 70;

        // 7번: 가을의 줄 0 (20) 과 줄 1 (40) 은 살 수 있고 줄 2 (50) 는 살 수 없는 재화. Pumpkin 씨앗(40)을 사면 5 가 남는다.
        private const int CoinsBetweenAutumnPrices = 45;
        private const int CoinsAfterPumpkinSeeds = 5;

        // 8번: 겨울의 줄 0 (15) 은 살 수 있고 줄 1 (50) 은 살 수 없지만, 봄의 줄 0 (10) 과 줄 1 (20) 은 둘 다 살 수 있는 재화.
        private const int CoinsBetweenWinterPrices = 30;

        // Village 의 스폰 Start.
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);

        [UnityTest]
        public IEnumerator Shop_Rows_FollowSeasonOfTheDay()
        {
            yield return LoadGameFrozen();
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();

            AssertSpringRows();

            // 프레임을 넘기지 않는다. 줄은 SetTime 이 낸 ClockChanged 안에서 바뀐다.
            Cycle.SetTime(PlayModeTestHelpers.FirstSummerDay, WakeMinute);
            AssertRows(
                new[] { CatnipSeedsItemId, TomatoSeedsItemId },
                new[] { CatnipSeedsPriceText, TomatoSeedsPriceText });

            Cycle.SetTime(PlayModeTestHelpers.FirstAutumnDay, WakeMinute);
            AssertRows(
                new[] { CarrotSeedsItemId, PumpkinSeedsItemId, CabbageSeedsItemId },
                new[] { CarrotSeedsPriceText, PumpkinSeedsPriceText, CabbageSeedsPriceText });
            Assert.AreEqual(ShopRowCount, Shop.RowCount, "가을의 줄 수");
            Assert.IsTrue(ShopRow(ThirdRow).gameObject.activeSelf, "가을에 셋째 줄이 꺼져 있다");
            Assert.IsTrue(catalog.TryGetItem(CabbageSeedsItemId, out ItemDefinition cabbageSeeds), "카탈로그에 아이템이 없다");
            Assert.IsTrue(cabbageSeeds.Icon != null, "카탈로그의 아이템에 그림이 없다");
            Assert.AreEqual(cabbageSeeds.Icon, FindRowIcon(ThirdRow).sprite, "셋째 줄의 그림이 카탈로그의 아이콘과 다르다");

            Cycle.SetTime(PlayModeTestHelpers.FirstWinterDay, WakeMinute);
            AssertRows(
                new[] { RadishSeedsItemId, CabbageSeedsItemId },
                new[] { RadishSeedsPriceText, CabbageSeedsPriceText });
            Assert.IsFalse(ShopRow(ThirdRow).gameObject.activeSelf, "겨울에 셋째 줄이 다시 꺼지지 않았다");

            Cycle.SetTime(PlayModeTestHelpers.FirstDayOfSecondYear, WakeMinute);
            AssertSpringRows();
        }

        [UnityTest]
        public IEnumerator Shop_UnusedRow_IsDisabledAndDoesNotBuy()
        {
            yield return LoadVillage(FirstDay, PlentyCoins);
            string bagBefore = Bag.CaptureState();

            yield return OpenShop();

            Assert.IsTrue(Shop.IsRowBuyable(FirstRow), "값을 낼 수 있는 줄 0 이 꺼져 있다");
            Assert.IsTrue(Shop.IsRowBuyable(SecondRow), "값을 낼 수 있는 줄 1 이 꺼져 있다");
            Assert.IsFalse(Shop.IsRowBuyable(ThirdRow), "봄에 쓰지 않는 줄을 살 수 있다고 답했다");
            Assert.IsFalse(FindRowBuyButton(ThirdRow).interactable, "봄에 쓰지 않는 줄의 Buy 가 켜져 있다");

            // 꺼진 버튼도 코드로는 눌린다. 쓰지 않는 줄은 요청을 내지 않는다.
            ClickBuy(ThirdRow);

            Assert.AreEqual(PlentyCoins, Economy.Coins, "쓰지 않는 줄을 눌렀는데 재화가 바뀌었다");
            Assert.AreEqual(bagBefore, Bag.CaptureState(), "쓰지 않는 줄을 눌렀는데 가방이 바뀌었다");
            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator ShopBuyRequested_OutOfSeasonSeed_IsIgnored()
        {
            // 호박 씨앗은 시작 물품이 아니다. 시작 물품 뒤의 칸에 넣어 둔다.
            yield return LoadGameOnDay(
                true,
                FirstDay,
                MidMorningMinute,
                VillageRegionId,
                _villageStart,
                null,
                PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(PumpkinSeedsItemId, StarterSeedCount)),
                PlayModeTestHelpers.EconomyJson(PlentyCoins));

            // 갖고 있는 철 지난 씨앗.
            RequestBuy(PumpkinSeedsItemId);
            Assert.AreEqual(PlentyCoins, Economy.Coins, "봄에 호박 씨앗의 값이 나갔다");
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(PumpkinSeedsItemId), "봄에 호박 씨앗이 사졌다");

            // 갖고 있지 않은 철 지난 씨앗. 조용히 무시한다.
            RequestBuy(TomatoSeedsItemId);
            Assert.AreEqual(PlentyCoins, Economy.Coins, "봄에 토마토 씨앗의 값이 나갔다");
            Assert.AreEqual(0, Bag.CountOf(TomatoSeedsItemId), "봄에 토마토 씨앗이 사졌다");
            Assert.IsFalse(Notice.IsVisible, "팔지 않는 것을 요청했는데 안내가 떴다");

            // 제철의 것은 같은 길로 사진다.
            RequestBuy(CarrotSeedsItemId);
            Assert.AreEqual(CoinsAfterCarrotSeeds, Economy.Coins, "제철 씨앗의 값이 나가지 않았다");
            Assert.AreEqual(SeedsAfterOneBought, Bag.CountOf(CarrotSeedsItemId), "제철 씨앗이 사지지 않았다");
        }

        [UnityTest]
        public IEnumerator ShopBuy_NewSeedInSeason_AddsToBagAndSpends()
        {
            yield return LoadVillage(PlayModeTestHelpers.FirstSummerDay, HundredCoins);

            yield return OpenShop();
            Assert.AreEqual(TomatoSeedsItemId, Shop.GetRowItemId(SecondRow), "여름의 줄 1");

            ClickBuy(SecondRow);

            Assert.AreEqual(1, Bag.CountOf(TomatoSeedsItemId), "산 씨앗이 가방에 들어오지 않았다");
            Assert.AreEqual(TomatoSeedsItemId, Bag.GetItemId(FirstExtraSlot), "새 씨앗이 첫 빈 칸에 놓이지 않았다");
            Assert.AreEqual(CoinsAfterTomatoSeeds, Economy.Coins, "값만큼 재화가 줄지 않았다");
            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator Sleep_IntoNewSeason_ShopSellsNewSeasonSeeds()
        {
            yield return LoadVillage(LastSpringDay, HundredCoins);

            yield return SleepToSummary();
            yield return DismissSummary();

            Assert.AreEqual(TwoRows, Shop.RowCount, "여름의 줄 수");
            Assert.AreEqual(TomatoSeedsItemId, Shop.GetRowItemId(SecondRow), "날이 넘어갔는데 줄이 여름의 것으로 바뀌지 않았다");

            // 어제 팔던 것이 오늘은 팔리지 않는다.
            RequestBuy(CarrotSeedsItemId);
            Assert.AreEqual(HundredCoins, Economy.Coins, "여름에 당근 씨앗의 값이 나갔다");
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CarrotSeedsItemId), "여름에 당근 씨앗이 사졌다");
        }

        [UnityTest]
        public IEnumerator Relaunch_SavedInAutumn_ShowsThreeRows()
        {
            yield return LoadGameOnDay(
                true, PlayModeTestHelpers.FirstAutumnDay, MidMorningMinute, VillageRegionId, _villageStart, null, null, null);

            // 불러온 직후다. 첫 ClockChanged 가 줄을 가을의 것으로 바꿨다.
            Assert.AreEqual(ShopRowCount, Shop.RowCount, "가을의 저장을 불러왔는데 줄이 셋이 아니다");
            Assert.AreEqual(CarrotSeedsItemId, Shop.GetRowItemId(FirstRow));
            Assert.AreEqual(PumpkinSeedsItemId, Shop.GetRowItemId(SecondRow));
            Assert.AreEqual(CabbageSeedsItemId, Shop.GetRowItemId(ThirdRow));
        }

        [UnityTest]
        public IEnumerator Shop_AutumnCoinsBetweenPrices_DisablesOnlyUnaffordableRow()
        {
            yield return LoadVillage(PlayModeTestHelpers.FirstAutumnDay, CoinsBetweenAutumnPrices);

            yield return OpenShop();

            Assert.IsTrue(Shop.IsRowBuyable(FirstRow), "값(20)을 낼 수 있는 줄이 꺼져 있다");
            Assert.IsTrue(Shop.IsRowBuyable(SecondRow), "값(40)을 낼 수 있는 줄이 꺼져 있다");
            Assert.IsFalse(Shop.IsRowBuyable(ThirdRow), "값(50)에 재화가 모자란 줄이 켜져 있다");

            // 꺼진 줄을 눌러도 그대로다.
            ClickBuy(ThirdRow);
            Assert.AreEqual(CoinsBetweenAutumnPrices, Economy.Coins, "살 수 없는 줄을 눌렀는데 재화가 바뀌었다");
            Assert.AreEqual(0, Bag.CountOf(CabbageSeedsItemId), "살 수 없는 줄을 눌렀는데 씨앗이 들어왔다");

            ClickBuy(SecondRow);
            Assert.AreEqual(CoinsAfterPumpkinSeeds, Economy.Coins, "값만큼 재화가 줄지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PumpkinSeedsItemId), "산 씨앗이 가방에 들어오지 않았다");
            for (int i = 0; i < ShopRowCount; i++)
            {
                Assert.IsFalse(Shop.IsRowBuyable(i), "재화 5 로 살 수 있는 줄이 있다: " + i.ToString(CultureInfo.InvariantCulture));
            }

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator SetTime_IntoNewSeasonWithSameCoins_RecomputesBuyableRows()
        {
            yield return LoadVillage(LastWinterDay, CoinsBetweenWinterPrices);

            Assert.AreEqual(RadishSeedsItemId, Shop.GetRowItemId(FirstRow), "전제: 겨울의 줄 0");
            Assert.AreEqual(CabbageSeedsItemId, Shop.GetRowItemId(SecondRow), "전제: 겨울의 줄 1");
            Assert.IsTrue(Shop.IsRowBuyable(FirstRow), "전제: 값(15)을 낼 수 있는 줄이 꺼져 있다");
            Assert.IsFalse(Shop.IsRowBuyable(SecondRow), "전제: 값(50)에 재화가 모자란 줄이 켜져 있다");

            // SetTime 은 ClockChanged 만 낸다. 재화의 이벤트 없이 계절만 바뀐다.
            Cycle.SetTime(PlayModeTestHelpers.FirstDayOfSecondYear, WakeMinute);

            Assert.AreEqual(CoinsBetweenWinterPrices, Economy.Coins, "전제: 재화는 그대로다");
            Assert.AreEqual(CatnipSeedsItemId, Shop.GetRowItemId(FirstRow), "봄의 줄 0");
            Assert.AreEqual(CarrotSeedsItemId, Shop.GetRowItemId(SecondRow), "봄의 줄 1");
            Assert.IsTrue(Shop.IsRowBuyable(FirstRow), "값(10)을 낼 수 있는 줄이 꺼져 있다");
            Assert.IsTrue(Shop.IsRowBuyable(SecondRow), "값(20)을 낼 수 있는 줄에 앞 계절의 꺼짐이 남았다");
            Assert.IsFalse(Shop.IsRowBuyable(ThirdRow), "봄에 쓰지 않는 줄이 켜져 있다");

            // 거꾸로도 다시 계산한다: 봄의 줄 1 (20, 켜짐) 자리에 겨울의 줄 1 (50) 이 오면 꺼진다.
            Cycle.SetTime(LastWinterDay, WakeMinute);

            Assert.IsTrue(Shop.IsRowBuyable(FirstRow), "값(15)을 낼 수 있는 줄이 꺼져 있다");
            Assert.IsFalse(Shop.IsRowBuyable(SecondRow), "값(50)에 재화가 모자란 줄에 앞 계절의 켜짐이 남았다");
        }

        // [정지] 로, 그날 10:00 의 Village 에서 그 재화로 시작한다. 가방은 시작 물품이다.
        private IEnumerator LoadVillage(int day, int coins)
        {
            yield return LoadGameOnDay(
                true,
                day,
                MidMorningMinute,
                VillageRegionId,
                _villageStart,
                null,
                null,
                PlayModeTestHelpers.EconomyJson(coins));
        }

        private void AssertSpringRows()
        {
            AssertRows(
                new[] { CatnipSeedsItemId, CarrotSeedsItemId },
                new[] { CatnipSeedsPriceText, CarrotSeedsPriceText });
            Assert.AreEqual(TwoRows, Shop.RowCount, "봄의 줄 수");
            Assert.IsFalse(ShopRow(ThirdRow).gameObject.activeSelf, "봄에 쓰지 않는 셋째 줄이 켜져 있다");
            Assert.AreEqual(string.Empty, Shop.GetRowItemId(ThirdRow), "봄에 쓰지 않는 셋째 줄에 아이템이 있다");
        }

        // 쓰는 줄이 그 아이템과 값이고 켜져 있다. 줄의 수도 본다.
        private void AssertRows(string[] itemIds, string[] priceTexts)
        {
            Assert.AreEqual(itemIds.Length, Shop.RowCount, "가게의 줄 수");
            for (int i = 0; i < itemIds.Length; i++)
            {
                string row = ShopRowNamePrefix + i.ToString(CultureInfo.InvariantCulture);
                Assert.AreEqual(itemIds[i], Shop.GetRowItemId(i), row + " 의 아이템");
                Assert.AreEqual(priceTexts[i], Shop.GetRowPriceText(i), row + " 의 값");
                Assert.IsTrue(ShopRow(i).gameObject.activeSelf, row + " 가 꺼져 있다");
            }
        }

        private Image FindRowIcon(int row)
        {
            Transform icon = ShopRow(row).Find(IconName);
            Assert.IsNotNull(icon, "가게 창의 줄 아래에 " + IconName + " 이 없다");
            Assert.IsTrue(icon.TryGetComponent(out Image image), IconName + " 에 Image 가 없다");
            return image;
        }

        private Button FindRowBuyButton(int row)
        {
            Transform button = ShopRow(row).Find(BuyButtonName);
            Assert.IsNotNull(button, "가게 창의 줄 아래에 " + BuyButtonName + " 이 없다");
            Assert.IsTrue(button.TryGetComponent(out Button found), BuyButtonName + " 에 Button 이 없다");
            return found;
        }
    }
}
