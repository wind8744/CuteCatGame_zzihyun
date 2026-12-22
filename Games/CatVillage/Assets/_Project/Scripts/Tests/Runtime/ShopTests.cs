using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using TMPro;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 씨앗 가게를 Game 씬에서 확인한다: 창이 뜨고 닫히는 흐름(시계와 입력의 잠금), 줄과 값, 구매의 전부 아니면 전무.
    /// 재화와 가방의 처음 상태는 저장을 심어 만든다. 좌판까지 걸어가는 테스트 하나만 [8배속] 이고 나머지는 [정지] 다:
    /// [정지] 에서는 고양이가 좌판에 도착하지 못하므로 가게를 버스의 요청으로 연다.
    /// ShopPanel 의 접근자는 컴포넌트가 쥔 배열을 그대로 읽으므로, 줄의 그림과 버튼은 계층에서 이름으로 찾아 따로 읽는다.
    /// </summary>
    public sealed class ShopTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string FromVillageSpawnId = "FromVillage";

        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotSeedsItemId = "CarrotSeeds";
        private const string PumpkinSeedsItemId = "PumpkinSeeds";
        private const string CatnipItemId = "Catnip";
        private const string CarrotItemId = "Carrot";
        private const string PumpkinItemId = "Pumpkin";
        private const string UnknownItemId = "Ghost";
        private const string NoItemId = "";

        private const string CatnipCropId = "Catnip";

        // 가게 창의 글자와 안내의 글자.
        private const string ShopTitleText = "Seed Shop";
        private const string BagFullText = "Bag is full";

        // 정산 본문에 찍히는 줄.
        private const string ShippedOneLine = "Shipped: 1";
        private const string EarnedTwentyFiveLine = "Earned: 25";

        // UI_Shop/Content/Window 아래의 이름. 줄마다 Icon, Price, BuyButton 이 있다.
        private const string TitleName = "Title";
        private const string IconName = "Icon";
        private const string PriceName = "Price";

        // 가게 창의 줄 수. 봄에는 앞의 둘만 쓴다.
        private const int ShopRowCount = 3;
        private const int SpringShopRowCount = 2;
        private const int CatnipSeedsRow = 0;
        private const int CarrotSeedsRow = 1;
        private const string CatnipSeedsPriceText = "10";
        private const string CarrotSeedsPriceText = "20";

        // 새 게임의 가방 (M11 S7: 괭이와 물뿌리개가 없다): 칸 0~1 씨앗 (Catnip, Carrot), 2~10 빈 칸, 11 낚싯대. 도구는 하나씩, 씨앗은 여섯 개씩이다.
        private const int CarrotSeedsSlot = 1;
        private const int StarterToolCount = 1;
        private const int StarterSeedCount = 6;
        private const string StarterSeedCountText = "6";

        // 새 게임의 재화가 가게 창에 보이는 글자.
        private const string ZeroCoinsText = "0";

        // 씨앗과 수확물의 최대 묶음과, 거기서 하나 모자란 수.
        private const int FullStack = 99;
        private const int AlmostFullStack = 98;

        // 고른 칸이 없는 저장의 값.
        private const int NoSelectedIndex = -1;

        // M10e S3: Catnip 하나를 판 값 (정산의 "Earned: 25" 와 같다).
        private const int OneCatnipCoins = 25;

        // 4번: 줄 0 의 값과 같고 줄 1 의 값보다 적은 재화.
        private const int CoinsBetweenPrices = 10;
        private const string CoinsBetweenPricesText = "10";

        // 5·7·8·16번: 어느 줄이든 살 수 있는 재화. Carrot 씨앗(20)을 사면 80, Catnip 씨앗(10)을 사면 90 이 남는다.
        private const int PlentyCoins = 100;
        private const int CoinsAfterCarrotSeeds = 80;
        private const int CoinsAfterCatnipSeeds = 90;
        private const string CoinsAfterCarrotSeedsText = "80";
        private const int SeedsAfterOneBought = 7;
        private const string SeedsAfterOneBoughtText = "7";

        // 6번: Carrot 씨앗의 값(20)에 모자란 재화.
        private const int CoinsBelowCarrotSeeds = 15;

        // 9번: 무엇이든 살 수 있을 만큼의 재화. 팔지 않는 것은 값이 얼마든 사지지 않는다.
        private const int CoinsForUnsoldItems = 500;

        // 10·17번: Catnip 씨앗(10)을 둘 사면 5 가 남아 어느 줄도 살 수 없는 재화.
        private const int CoinsForTwoCatnipSeeds = 25;
        private const int CoinsAfterTwoCatnipSeeds = 5;
        private const int SeedsAfterTwoBought = 8;

        // 18번: 가장 싼 줄(10)에도 모자란 재화.
        private const int CoinsBelowEveryPrice = 5;

        // 17번: 씨앗이 없는 가방에서 시작한다. 수확한 Catnip 하나가 25 에 팔리고, 씨앗 둘을 사서 하나를 심는다.
        private const int LoopShippedCount = 1;
        private const int LoopBoughtSeeds = 2;
        private const int LoopSeedsAfterPlanting = 1;

        // Catnip 이 다 자라는 데 걸리는 물 준 날의 수.
        private const int CatnipDays = 2;

        // 저장의 물 표시.
        private const int Dry = 0;

        // 새 게임의 시각과 그 다음 분, 하루의 끝(1440)보다 1분 앞. SO_DaySettings_Main 의 값과 같다.
        private const int FirstDay = 1;
        private const int SecondDay = 2;
        private const int WakeMinute = 360;
        private const int MinuteAfterWake = 361;
        private const int LastMinuteOfDay = 1439;

        // 게임 1분의 실제 길이 (초). SO_DaySettings_Main 의 값과 같다.
        private const float GameMinuteSeconds = 0.5f;

        // 시계가 멈춰 있는지 볼 때 한 번에 흘려 보는 실제 시간 (초). 흐른다면 게임 2시간이다.
        private const float LongAdvanceSeconds = 60f;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초).
        private const float NothingHappensSeconds = 0.3f;

        // 테스트가 쓰는 칸. Vector2Int 는 const 가 될 수 없고 테스트는 static 필드를 두지 않으므로 인스턴스의 readonly 필드로 둔다.
        // Village 의 스폰 Start.
        private readonly Vector2Int _start = new Vector2Int(7, 12);

        // Village 의 풀밭. Start 에서 걸어갈 수 있다.
        private readonly Vector2Int _walkableGrass = new Vector2Int(7, 5);

        // STALL: Village 의 가게 좌판. 막힌 칸이다. SS: 그 오른쪽 옆의 풀밭. 좌판을 옆에서 보고 쓰는 칸이다.
        private readonly Vector2Int _stall = new Vector2Int(5, 13);
        private readonly Vector2Int _besideStall = new Vector2Int(6, 13);

        // S: Farm 의 흙. N: S 에 닿는 풀밭.
        private readonly Vector2Int _soil = new Vector2Int(5, 10);
        private readonly Vector2Int _besideSoil = new Vector2Int(4, 9);

        // 테스트가 구독한 동안 받은 InventoryFull 의 수.
        private int _inventoryFullCount;

        [TearDown]
        public void TearDown()
        {
            // 중첩 기다림(OpenShop 등) 안에서 실패하면 본문의 finally 가 돌지 않는다. 여기서 한 번 더 해제한다.
            if (Services.TryGet(out EventBus bus))
            {
                bus.Unsubscribe<InventoryFull>(OnInventoryFull);
            }
        }

        [UnityTest]
        public IEnumerator ShopRequested_Idle_OpensShopAndStopsClockAndInput()
        {
            yield return LoadGameFrozen();
            GameObject content = FindShopContent();
            Assert.IsFalse(Shop.IsOpen, "전제: 가게 창이 닫혀 있다");
            Assert.IsFalse(content.activeSelf, "닫혀 있는데 " + ShopName + "/" + ShopContentName + " 가 켜져 있다");

            RequestShop();

            // 그 호출 안에서 창이 뜨고 시계와 입력이 잠긴다.
            Assert.IsTrue(Shop.IsOpen, "요청했는데 가게 창이 뜨지 않았다");
            Assert.IsTrue(content.activeSelf, "창이 떴는데 " + ShopName + "/" + ShopContentName + " 가 꺼져 있다");
            Assert.IsTrue(Cycle.IsBusy, "가게 창이 떴는데 흐름이 잠기지 않았다");
            Assert.IsFalse(Player.enabled, "가게 창이 떴는데 입력이 잠기지 않았다");

            // 흐른다면 게임 2시간이 지난다.
            Cycle.Advance(LongAdvanceSeconds);
            AssertClock(FirstDay, WakeMinute);

            AssertInputLocked("가게 창이 떴는데 입력이 잠기지 않았다");

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator Shop_CloseButton_ClosesAndResumesClockAndInput()
        {
            yield return LoadGameFrozen();
            yield return OpenShop();

            PlayModeTestHelpers.Click(Shop, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 누른 뒤 가게 흐름이 끝남");

            Assert.IsFalse(Shop.IsOpen, "Close 를 눌렀는데 가게 창이 열려 있다");
            Assert.IsFalse(FindShopContent().activeSelf, "창이 닫혔는데 " + ShopName + "/" + ShopContentName + " 가 켜져 있다");
            Assert.IsTrue(Player.enabled, "창이 닫혔는데 입력이 풀리지 않았다");

            // 시계가 다시 흐른다. 게임 1분의 실제 시간을 흘리면 정확히 1분이 넘어간다.
            Cycle.Advance(GameMinuteSeconds);
            AssertClock(FirstDay, MinuteAfterWake);
        }

        [UnityTest]
        public IEnumerator Shop_Rows_ShowSpringSeedsWithIconsAndPrices()
        {
            yield return LoadGameFrozen();
            ItemCatalog catalog = PlayModeTestHelpers.FindLoadedAsset<ItemCatalog>();
            string[] itemIds = { CatnipSeedsItemId, CarrotSeedsItemId };
            string[] priceTexts = { CatnipSeedsPriceText, CarrotSeedsPriceText };

            Assert.AreEqual(SpringShopRowCount, Shop.RowCount, "가게의 줄 수");
            for (int i = 0; i < SpringShopRowCount; i++)
            {
                string row = RowName(i);

                // 창이 스스로 말하는 값.
                Assert.AreEqual(itemIds[i], Shop.GetRowItemId(i), row + " 의 아이템");
                Assert.AreEqual(priceTexts[i], Shop.GetRowPriceText(i), row + " 의 값");

                // 계층에서 직접 읽은 값. 그림은 그 줄의 Icon 에, 카탈로그의 그 아이템 그림으로 놓여야 한다.
                Assert.IsTrue(ShopRow(i).gameObject.activeSelf, row + " 가 꺼져 있다");
                Assert.IsTrue(catalog.TryGetItem(itemIds[i], out ItemDefinition item), "카탈로그에 아이템이 없다: " + itemIds[i]);
                Assert.IsTrue(item.Icon != null, "카탈로그의 아이템에 그림이 없다: " + itemIds[i]);
                Assert.AreEqual(
                    item.Icon, FindRowPart<Image>(i, IconName).sprite, row + "/" + IconName + " 의 그림이 카탈로그의 아이콘과 다르다");
                Assert.AreEqual(priceTexts[i], FindRowPart<TMP_Text>(i, PriceName).text, row + "/" + PriceName + " 의 글자");
            }

            Assert.IsFalse(ShopRow(SpringShopRowCount).gameObject.activeSelf, "봄에 쓰지 않는 셋째 줄이 켜져 있다");
            Assert.AreEqual(string.Empty, Shop.GetRowItemId(SpringShopRowCount), "봄에 쓰지 않는 셋째 줄에 아이템이 있다");

            string titlePath = ShopContentName + "/" + ShopWindowName + "/" + TitleName;
            Transform title = Shop.transform.Find(titlePath);
            Assert.IsTrue(title != null, ShopName + " 아래에 없다: " + titlePath);
            Assert.IsTrue(title.TryGetComponent(out TMP_Text titleText), titlePath + " 에 글자가 없다");
            Assert.AreEqual(ShopTitleText, titleText.text);

            // 새 게임의 재화는 0 이다. 가게를 열지 않고 읽는다: 씬에 든 버튼은 켜져 있으므로 창이 스스로 꺼 두어야 한다.
            Assert.IsFalse(Shop.IsOpen, "전제: 가게를 열지 않았다");
            Assert.AreEqual(0, Economy.Coins, "전제: 새 게임의 재화는 0 이다");
            Assert.AreEqual(ZeroCoinsText, Shop.CoinsText, "창에 보이는 재화");
            for (int i = 0; i < ShopRowCount; i++)
            {
                Assert.IsFalse(Shop.IsRowBuyable(i), RowName(i) + " 는 재화 0 으로 살 수 없어야 한다");
                Assert.IsFalse(
                    FindRowPart<Button>(i, BuyButtonName).interactable,
                    RowName(i) + "/" + BuyButtonName + " 이 재화 0 인데 켜져 있다");
            }
        }

        [UnityTest]
        public IEnumerator Shop_CoinsBetweenPrices_DisablesOnlyUnaffordableRows()
        {
            yield return LoadVillage(null, PlayModeTestHelpers.EconomyJson(CoinsBetweenPrices));

            yield return OpenShop();

            // 값과 같은 재화로는 살 수 있다.
            Assert.AreEqual(CoinsBetweenPricesText, Shop.CoinsText, "창에 보이는 재화");
            Assert.IsTrue(Shop.IsRowBuyable(CatnipSeedsRow), "값(10)과 재화가 같은 줄이 꺼져 있다");
            Assert.IsFalse(Shop.IsRowBuyable(CarrotSeedsRow), "값(20)에 재화가 모자란 줄이 켜져 있다");

            // 계층에서 직접 읽는다.
            Assert.IsFalse(
                FindRowPart<Button>(CarrotSeedsRow, BuyButtonName).interactable,
                RowName(CarrotSeedsRow) + "/" + BuyButtonName + " 이 켜져 있다");
            Assert.IsTrue(
                FindRowPart<Button>(CatnipSeedsRow, BuyButtonName).interactable,
                RowName(CatnipSeedsRow) + "/" + BuyButtonName + " 이 꺼져 있다");

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator ShopBuyRequested_EnoughCoins_AddsOneSeedAndSpendsPrice()
        {
            yield return LoadVillage(null, PlayModeTestHelpers.EconomyJson(PlentyCoins));
            Assert.AreEqual(StarterSeedCountText, Hotbar.GetCountText(CarrotSeedsSlot), "전제: 핫바의 Carrot 씨앗은 여섯이다");

            yield return OpenShop();
            ClickBuy(CarrotSeedsRow);

            // 그 호출 안에서 가방, 재화, 창과 HUD 의 글자, 핫바가 함께 바뀐다.
            Assert.AreEqual(SeedsAfterOneBought, Bag.CountOf(CarrotSeedsItemId), "산 씨앗이 가방에 들어오지 않았다");
            Assert.AreEqual(CoinsAfterCarrotSeeds, Economy.Coins, "값만큼 재화가 줄지 않았다");
            Assert.AreEqual(CoinsAfterCarrotSeedsText, Shop.CoinsText, "창에 보이는 재화");
            Assert.AreEqual(CoinsAfterCarrotSeedsText, CoinsDisplay.Text, "HUD 에 보이는 재화");
            Assert.AreEqual(SeedsAfterOneBoughtText, Hotbar.GetCountText(CarrotSeedsSlot), "핫바의 수량 글자");

            yield return CloseShop();
        }

        // ---- M10e S3: 가게와 창의 사건 ----

        [UnityTest]
        public IEnumerator ShopBuy_PublishesShopBoughtOnce_NotWhenRefused()
        {
            yield return LoadVillage(null, PlayModeTestHelpers.EconomyJson(PlentyCoins));
            yield return OpenShop();
            using (var bought = new EventLog<ShopBought>())
            {
                ClickBuy(CarrotSeedsRow);

                Assert.AreEqual(1, bought.Count, "산 수");
                Assert.AreEqual(CarrotSeedsItemId, bought.Last.ItemId);
                Assert.AreEqual(1, bought.Last.Count);

                // 팔지 않는 것은 조용히 무시한다.
                RequestBuy(UnknownItemId);
                Assert.AreEqual(1, bought.Count, "사지 못했는데 났다");
            }

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator ShopBuy_NotEnoughCoins_PublishesNoShopBought()
        {
            yield return LoadVillage(null, PlayModeTestHelpers.EconomyJson(CoinsBelowCarrotSeeds));
            using (var bought = new EventLog<ShopBought>())
            {
                RequestBuy(CarrotSeedsItemId);

                Assert.AreEqual(0, bought.Count, "값이 모자란데 났다");
            }
        }

        [UnityTest]
        public IEnumerator Shop_OpenAndClose_PublishesOneWindowEach()
        {
            yield return LoadGameFrozen();
            using (var windows = new EventLog<WindowToggled>())
            {
                yield return OpenShop();
                Assert.AreEqual(1, windows.Count, "창이 뜬 수");
                Assert.IsTrue(windows.Last.IsOpen);

                yield return CloseShop();
                Assert.AreEqual(2, windows.Count, "창이 닫힌 수");
                Assert.IsFalse(windows.Last.IsOpen);
            }
        }

        [UnityTest]
        public IEnumerator Sleep_AfterShipping_SummaryShownCarriesCoinsEarned()
        {
            yield return LoadGameWithEconomy(
                true,
                FarmRegionId,
                _besideSoil,
                null,
                PlayModeTestHelpers.InventoryJson(NoSelectedIndex, PlayModeTestHelpers.SlotJson(CatnipItemId, 1)),
                PlayModeTestHelpers.EconomyJson(0));
            RequestShip();
            Assert.AreEqual(1, Economy.ShippedCount, "전제: 상자에 하나 넣었다");
            using (var summaries = new EventLog<DaySummaryShown>())
            {
                yield return SleepToSummary();

                Assert.AreEqual(1, summaries.Count, "정산 창이 뜬 수");
                Assert.AreEqual(OneCatnipCoins, summaries.Last.Summary.CoinsEarned, "정산에 실린 번 것");
            }

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator ShopBuyRequested_NotEnoughCoins_ChangesNothing()
        {
            yield return LoadVillage(null, PlayModeTestHelpers.EconomyJson(CoinsBelowCarrotSeeds));
            Assert.AreEqual(CoinsBelowCarrotSeeds, Economy.Coins, "전제: 값에 모자란 재화로 시작한다");

            RequestBuyCountingInventoryFull(CarrotSeedsItemId);

            // 값이 모자라면 조용히 무시한다. 가방에는 자리가 있으므로 안내도 없다.
            Assert.AreEqual(CoinsBelowCarrotSeeds, Economy.Coins, "사지 못했는데 재화가 바뀌었다");
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CarrotSeedsItemId), "값이 모자란데 씨앗이 늘었다");
            Assert.AreEqual(0, _inventoryFullCount, "값이 모자랄 뿐인데 InventoryFull 이 나왔다");
            Assert.IsFalse(Notice.IsVisible, "값이 모자랄 뿐인데 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator ShopBuyRequested_BagFull_KeepsCoinsAndShowsBagIsFull()
        {
            yield return LoadVillage(FullBagJson(FullStack), PlayModeTestHelpers.EconomyJson(PlentyCoins));
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");

            EventBus bus = Services.Get<EventBus>();
            _inventoryFullCount = 0;
            bus.Subscribe<InventoryFull>(OnInventoryFull);
            try
            {
                yield return OpenShop();
                Assert.IsTrue(Shop.IsRowBuyable(CatnipSeedsRow), "전제: 값은 낼 수 있어 줄이 켜져 있다");

                ClickBuy(CatnipSeedsRow);
            }
            finally
            {
                // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
                bus.Unsubscribe<InventoryFull>(OnInventoryFull);
            }

            // 전부 아니면 전무다. 자리가 없으면 재화도 가방도 그대로고 안내만 뜬다.
            Assert.AreEqual(PlentyCoins, Economy.Coins, "가방에 넣지 못했는데 재화가 줄었다");
            Assert.AreEqual(FullStack, Bag.CountOf(CatnipSeedsItemId), "가득 찬 묶음이 바뀌었다");
            Assert.IsTrue(Notice.IsVisible, "가방이 가득 찼다는 안내가 뜨지 않았다");
            Assert.AreEqual(BagFullText, Notice.Text);
            Assert.AreEqual(1, _inventoryFullCount, "InventoryFull 은 정확히 한 번 나와야 한다");

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator ShopBuyRequested_RoomOnlyInStack_BuysIntoStack()
        {
            yield return LoadVillage(FullBagJson(AlmostFullStack), PlayModeTestHelpers.EconomyJson(PlentyCoins));
            Assert.AreEqual(AlmostFullStack, Bag.CountOf(CatnipSeedsItemId), "전제: 묶음에 한 자리가 남아 있다");

            yield return OpenShop();
            ClickBuy(CatnipSeedsRow);

            // 빈 칸이 없어도 같은 씨앗의 묶음에 자리가 있으면 사진다.
            Assert.AreEqual(FullStack, Bag.CountOf(CatnipSeedsItemId), "묶음에 하나가 더해져야 한다");
            Assert.AreEqual(CoinsAfterCatnipSeeds, Economy.Coins, "값만큼 재화가 줄지 않았다");
            Assert.IsFalse(Notice.IsVisible, "샀는데 안내가 떴다");

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator ShopBuyRequested_ItemNotSold_IsIgnored()
        {
            yield return LoadVillage(null, PlayModeTestHelpers.EconomyJson(CoinsForUnsoldItems));
            string bagBefore = Bag.CaptureState();

            // 살 값이 없는 도구와 수확물, 카탈로그에 없는 아이템, 빈 id. 오류 로그가 나면 테스트가 실패한다.
            // M11 S6: 도구는 호미 대신 낚싯대로 묻고, 가방은 새 게임의 칸을 하나하나 보지 않고 요청 전과 견준다.
            RequestBuy(PlayModeTestHelpers.RodItemId);
            RequestBuy(CatnipItemId);
            RequestBuy(UnknownItemId);
            RequestBuy(NoItemId);

            Assert.AreEqual(CoinsForUnsoldItems, Economy.Coins, "팔지 않는 것을 요청했는데 재화가 바뀌었다");
            Assert.AreEqual(bagBefore, Bag.CaptureState(), "팔지 않는 것을 요청했는데 가방이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator Shop_BuyUntilCoinsRunOut_DisablesRowAndStopsBuying()
        {
            yield return LoadVillage(null, PlayModeTestHelpers.EconomyJson(CoinsForTwoCatnipSeeds));

            yield return OpenShop();
            Assert.IsTrue(Shop.IsRowBuyable(CatnipSeedsRow), "전제: 처음에는 Catnip 씨앗을 살 수 있다");
            ClickBuy(CatnipSeedsRow);
            ClickBuy(CatnipSeedsRow);

            Assert.AreEqual(CoinsAfterTwoCatnipSeeds, Economy.Coins, "두 번 산 값만큼 재화가 줄지 않았다");
            Assert.AreEqual(SeedsAfterTwoBought, Bag.CountOf(CatnipSeedsItemId), "씨앗 둘이 가방에 들어오지 않았다");
            for (int i = 0; i < ShopRowCount; i++)
            {
                Assert.IsFalse(Shop.IsRowBuyable(i), RowName(i) + " 가 남은 재화로 살 수 없는데 켜져 있다");
            }

            // onClick.Invoke 는 꺼진 버튼도 부른다. 값은 재화의 주인이 다시 본다.
            ClickBuy(CatnipSeedsRow);

            Assert.AreEqual(CoinsAfterTwoCatnipSeeds, Economy.Coins, "값이 모자란데 재화가 줄었다");
            Assert.AreEqual(SeedsAfterTwoBought, Bag.CountOf(CatnipSeedsItemId), "값이 모자란데 씨앗이 늘었다");

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator ShopRequested_WhileSleepConfirmOpen_IsIgnored()
        {
            yield return LoadGameFrozen();
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");

            RequestShop();

            Assert.IsFalse(Shop.IsOpen, "잠자기 흐름 중인데 가게 창이 떴다");

            PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "No 를 누른 뒤 흐름이 끝남");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 버려진 요청이 줄 서 있다가 나중에 실행되지 않는다.
            Assert.IsFalse(Shop.IsOpen, "버려진 요청이 흐름이 끝난 뒤에 가게 창을 띄웠다");
        }

        [UnityTest]
        public IEnumerator SleepRequested_WhileShopOpen_IsIgnored()
        {
            yield return LoadGameFrozen();
            yield return OpenShop();

            RequestSleep(false);
            RequestSleep(true);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 강제 취침은 패널보다 먼저 화면이 어두워진다. 가게와 겹쳐 시작됐다면 막의 투명도가 0 이 아니다.
            Assert.IsFalse(SleepConfirm.IsOpen, "가게 창이 떠 있는데 잠자기 확인 패널이 떴다");
            Assert.IsFalse(SummaryPanel.IsOpen, "가게 창이 떠 있는데 정산 패널이 떴다");
            Assert.IsTrue(Shop.IsOpen, "잠자기 요청이 가게 창을 닫았다");
            Assert.AreEqual(0f, FaderAlpha, "가게 창이 떠 있는데 화면이 어두워지고 있다");
            AssertClock(FirstDay, WakeMinute);

            yield return CloseShop();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 버려진 요청이 줄 서 있다가 창을 닫은 뒤에 시작되지 않는다.
            Assert.IsFalse(SleepConfirm.IsOpen, "버려진 요청이 창을 닫은 뒤에 잠자기 확인 패널을 띄웠다");
            Assert.IsFalse(SummaryPanel.IsOpen, "버려진 요청이 창을 닫은 뒤에 정산 패널을 띄웠다");
            Assert.IsFalse(Cycle.IsBusy, "창을 닫은 뒤에 다른 흐름이 시작됐다");
            Assert.AreEqual(0f, FaderAlpha, "창을 닫은 뒤에 화면이 어두워지고 있다");
            AssertClock(FirstDay, WakeMinute);
        }

        [UnityTest]
        public IEnumerator ShopRequested_DuringRegionTransition_IsIgnored()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            RegionPortal portal = World.CurrentRegion.GetComponentInChildren<RegionPortal>();
            Assert.IsTrue(portal != null, "시작 지역에 포털이 없다");
            yield return WalkToCell(World.CurrentRegion.WorldToCell(portal.transform.position), false);

            // 전환 중임을 확인한 그 프레임에 요청을 낸다.
            Assert.IsTrue(World.IsTransitioning, "전제: 아직 지역 전환 중이다");

            RequestShop();

            // 가게 창은 요청과 같은 호출 안에서 뜬다. 받아들여졌다면 여기서 보인다.
            Assert.IsFalse(Shop.IsOpen, "지역 전환 중인데 가게 창이 떴다");
            Assert.IsFalse(Cycle.IsBusy, "지역 전환 중인데 가게 요청이 흐름을 잠갔다");
            Assert.IsTrue(Player.enabled, "지역 전환 중인데 가게 요청이 입력을 잠갔다");

            // 잠자기의 패널은 같은 호출 안에서 뜨지 않으므로 흐름의 상태로 본다. 막은 전환이 쓰고 있어 여기서는 보지 않는다.
            RequestSleep(false);
            Assert.IsFalse(Cycle.IsBusy, "지역 전환 중인데 잠자기 요청이 흐름을 잠갔다");
            RequestSleep(true);
            Assert.IsFalse(Cycle.IsBusy, "지역 전환 중인데 강제 취침 요청이 흐름을 잠갔다");

            yield return PlayModeTestHelpers.WaitUntil(() => !World.IsTransitioning, "지역 전환이 끝남");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 버려진 요청이 줄 서 있다가 전환이 끝난 뒤에 시작되지 않는다. 배속 8 이라 분은 단언하지 않는다.
            Assert.IsFalse(Shop.IsOpen, "버려진 요청이 전환이 끝난 뒤에 가게 창을 띄웠다");
            Assert.IsFalse(SleepConfirm.IsOpen, "버려진 요청이 전환이 끝난 뒤에 잠자기 확인 패널을 띄웠다");
            Assert.IsFalse(SummaryPanel.IsOpen, "버려진 요청이 전환이 끝난 뒤에 정산 패널을 띄웠다");
            Assert.IsFalse(Cycle.IsBusy, "전환이 끝난 뒤에 흐름이 시작됐다");
            Assert.AreEqual(0f, FaderAlpha, "전환이 끝난 뒤에 화면이 어두워지고 있다");
            Assert.AreEqual(FirstDay, Cycle.Day, "버려진 잠자기 요청이 하루를 넘겼다");
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id, "전환이 끝났는데 포털 건너편의 지역이 아니다");
        }

        [UnityTest]
        public IEnumerator Shop_OpenAtLastMinute_DayEndsOnlyAfterClose()
        {
            yield return LoadGameFrozen();
            Cycle.SetTime(FirstDay, LastMinuteOfDay);

            yield return OpenShop();

            // 창이 떠 있는 동안에는 시계가 서 있어 하루의 끝에 닿지 않는다. 흐른다면 이 한 번에 닿는다.
            Cycle.Advance(LongAdvanceSeconds);
            AssertClock(FirstDay, LastMinuteOfDay);
            Assert.IsFalse(SummaryPanel.IsOpen, "가게 창이 떠 있는데 정산 패널이 떴다");

            yield return CloseShop();

            // 창을 닫은 뒤의 1분이 하루를 끝낸다.
            Cycle.Advance(GameMinuteSeconds);
            yield return PlayModeTestHelpers.WaitUntil(() => SummaryPanel.IsOpen, "하루의 끝에 닿아 정산 패널이 뜸");

            AssertClock(SecondDay, WakeMinute);

            yield return DismissSummary();
        }

        [UnityTest]
        public IEnumerator Shop_Used_Opens()
        {
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            Region region = World.CurrentRegion;
            Assert.AreEqual(VillageRegionId, region.Id, "전제: 새 게임은 Village 에서 시작한다");
            Assert.AreEqual(_start, PlayerCell, "전제: 고양이가 Start 에 있다");

            SeedShop stall = region.GetComponentInChildren<SeedShop>();
            Assert.IsTrue(stall != null, "Village 에 가게 좌판이 없다");
            Assert.AreEqual(_stall, region.WorldToCell(stall.transform.position), "가게 좌판의 칸");
            Assert.IsFalse(region.WalkGrid.IsWalkable(_stall), "가게 좌판의 칸은 걸을 수 없어야 한다");

            Assert.IsFalse(Shop.IsOpen, "좌판에 닿기 전에 가게 창이 떴다");

            StandFacing(_besideStall, _stall - _besideStall);
            Assert.IsTrue(UseCell(_stall), "좌판을 본 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => Shop.IsOpen, "좌판 옆에서 가게 창이 뜸");

            // 막힌 칸의 대상은 그 칸에서 가장 가깝고 고양이에게 더 가까운 걸을 수 있는 칸(SS)에서 실행된다.
            Assert.AreEqual(_besideStall, PlayerCell, "좌판 오른쪽 옆의 칸(SS)에 서야 한다");
            Assert.IsFalse(Mover.IsMoving, "가게 창이 떴는데 계속 걷는다");
            Assert.IsTrue(Cycle.IsBusy, "가게 창이 떴는데 흐름이 잠기지 않았다");

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator Shop_OpenedAndClosedTwice_UnlocksEachTime()
        {
            yield return LoadGameFrozen();
            yield return OpenShop();

            // 떠 있는 동안의 요청은 버려진다. 창을 다시 띄우려 했다면 예외 로그로 테스트가 실패한다.
            RequestShop();

            // Close 한 번으로 닫힌다.
            yield return CloseShop();

            yield return OpenShop();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 앞번의 Close 가 남아 있었다면 다시 연 창이 스스로 닫혔다.
            Assert.IsTrue(Shop.IsOpen, "다시 연 가게 창이 스스로 닫혔다");
            Assert.IsTrue(Cycle.IsBusy, "다시 연 가게 창이 떠 있는데 흐름이 풀렸다");

            yield return CloseShop();

            Assert.IsTrue(Player.enabled, "두 번째로 닫은 뒤에 입력이 풀리지 않았다");
            Cycle.Advance(GameMinuteSeconds);
            AssertClock(FirstDay, MinuteAfterWake);
        }

        [UnityTest]
        public IEnumerator Shop_BuyButtonWhileClosed_DoesNotBuy()
        {
            yield return LoadVillage(null, PlayModeTestHelpers.EconomyJson(PlentyCoins));
            Assert.IsFalse(Shop.IsOpen, "전제: 가게를 열지 않았다");
            Assert.IsTrue(Shop.IsRowBuyable(CatnipSeedsRow), "전제: 재화가 넉넉해 줄의 버튼은 켜져 있다");

            ClickBuy(CatnipSeedsRow);

            Assert.AreEqual(PlentyCoins, Economy.Coins, "닫힌 창의 버튼이 재화를 썼다");
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CatnipSeedsItemId), "닫힌 창의 버튼이 씨앗을 샀다");
        }

        [UnityTest]
        public IEnumerator Loop_HarvestShipSleepBuyPlant_TurnsProduceIntoSeeds()
        {
            // 씨앗이 없는 가방에서 시작한다 (M11 S6: 호미·물뿌리개 두 칸도 빼 빈 가방이다). 밭에는 다 자란 Catnip 하나뿐이고 재화는 0 이다.
            yield return LoadGameWithEconomy(
                true,
                FarmRegionId,
                _besideSoil,
                PlayModeTestHelpers.FarmJson(
                    0, PlayModeTestHelpers.PlotJson(FarmRegionId, _soil.x, _soil.y, CatnipCropId, CatnipDays, Dry)),
                PlayModeTestHelpers.InventoryJson(NoSelectedIndex),
                PlayModeTestHelpers.EconomyJson(0));
            Assert.AreEqual(0, Bag.CountOf(CatnipSeedsItemId), "전제: 가방에 씨앗이 없다");

            // 수확해서 상자에 넣는다.
            Assert.IsTrue(UseCell(_soil), "다 자란 칸의 동작이 거절됐다");
            Assert.AreEqual(LoopShippedCount, Bag.CountOf(CatnipItemId), "전제: 수확물 하나가 가방에 들어왔다");
            RequestShip();
            Assert.AreEqual(LoopShippedCount, Economy.ShippedCount, "수확물이 상자에 들지 않았다");

            // 하루가 끝나면 팔린다.
            yield return SleepToSummary();
            StringAssert.Contains(ShippedOneLine, SummaryPanel.BodyText);
            StringAssert.Contains(EarnedTwentyFiveLine, SummaryPanel.BodyText);
            yield return DismissSummary();
            Assert.AreEqual(CoinsForTwoCatnipSeeds, Economy.Coins, "판 값이 재화에 더해지지 않았다");

            // 번 재화로 씨앗을 산다.
            yield return OpenShop();
            Assert.IsTrue(Shop.IsRowBuyable(CatnipSeedsRow), "값(10)을 낼 수 있는 줄이 꺼져 있다");
            Assert.IsTrue(Shop.IsRowBuyable(CarrotSeedsRow), "값(20)을 낼 수 있는 줄이 꺼져 있다");
            Assert.AreEqual(SpringShopRowCount, Shop.RowCount, "봄의 가게에는 줄이 둘이다");
            ClickBuy(CatnipSeedsRow);
            ClickBuy(CatnipSeedsRow);
            Assert.AreEqual(CoinsAfterTwoCatnipSeeds, Economy.Coins, "두 번 산 값만큼 재화가 줄지 않았다");
            Assert.AreEqual(LoopBoughtSeeds, Bag.CountOf(CatnipSeedsItemId), "산 씨앗이 가방에 들어오지 않았다");
            yield return CloseShop();

            // 강제 취침이라 집에서 깼다. 밭으로 돌아가 산 씨앗을 수확한 자리(갈린 빈 흙)에 심는다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromVillageSpawnId), "Farm 으로 옮기지 못했다");

            // 지역을 바꾼 뒤 한 프레임을 넘겨 이전 지역이 파괴되게 한다.
            yield return null;
            StandAt(_besideSoil);
            SelectItem(CatnipSeedsItemId);
            Assert.IsTrue(UseCell(_soil), "갈린 흙에 씨앗을 쓰는 동작이 거절됐다");

            // 수확물을 팔아 산 씨앗이 밭에 심겼다.
            FarmPlot plot = PlotAt(FarmRegionId, _soil);
            Assert.AreEqual(CatnipCropId, plot.CropId, "산 씨앗이 심기지 않았다");
            Assert.AreEqual(0, plot.GrowthDays, "방금 심은 작물의 성장일");
            Assert.AreEqual(LoopSeedsAfterPlanting, Bag.CountOf(CatnipSeedsItemId), "심은 뒤에 씨앗이 하나 남아야 한다");
        }

        [UnityTest]
        public IEnumerator ShopBuyRequested_NotEnoughCoinsAndBagFull_ShowsNoNotice()
        {
            yield return LoadVillage(FullBagJson(FullStack), PlayModeTestHelpers.EconomyJson(CoinsBelowEveryPrice));
            Assert.AreEqual(CoinsBelowEveryPrice, Economy.Coins, "전제: 값에 모자란 재화로 시작한다");
            Assert.IsFalse(Notice.IsVisible, "전제: 안내가 떠 있지 않다");

            RequestBuyCountingInventoryFull(CatnipSeedsItemId);

            // 검사는 값 다음에 자리다. 값이 모자라면 그 줄의 버튼이 꺼져 있을 때라, 가방이 가득 찼다는 안내를 띄우지 않는다.
            Assert.AreEqual(CoinsBelowEveryPrice, Economy.Coins, "사지 못했는데 재화가 바뀌었다");
            Assert.AreEqual(FullStack, Bag.CountOf(CatnipSeedsItemId), "사지 못했는데 씨앗이 바뀌었다");
            Assert.AreEqual(0, _inventoryFullCount, "값이 모자란데 InventoryFull 이 나왔다");
            Assert.IsFalse(Notice.IsVisible, "값이 모자란데 가방이 가득 찼다는 안내가 떴다");
        }

        // [정지] 로 Village 의 Start 에서 시작한다. 밭은 비어 있다.
        // inventoryJson 이 null 이면 시작 물품이고 economyJson 의 재화로 시작한다.
        private IEnumerator LoadVillage(string inventoryJson, string economyJson)
        {
            return LoadGameWithEconomy(
                true, VillageRegionId, _start, PlayModeTestHelpers.FarmJson(0), inventoryJson, economyJson);
        }

        // 빈 칸이 없는 가방 (앞 두 칸과 아래 여덟 칸 뒤의 네 칸은 낚싯대다. M11 S6: 앞 두 칸은 호미·물뿌리개 대신 낚싯대). 고른 칸은 없다. Catnip 씨앗의 수만 정한다 (99 면 그 묶음에도 자리가 없다).
        private static string FullBagJson(int catnipSeedsCount)
        {
            return PlayModeTestHelpers.FullBagJson(
                NoSelectedIndex,
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, StarterToolCount),
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, StarterToolCount),
                PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, catnipSeedsCount),
                PlayModeTestHelpers.SlotJson(CarrotSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(PumpkinSeedsItemId, StarterSeedCount),
                PlayModeTestHelpers.SlotJson(CatnipItemId, FullStack),
                PlayModeTestHelpers.SlotJson(CarrotItemId, FullStack),
                PlayModeTestHelpers.SlotJson(PumpkinItemId, FullStack));
        }

        // InventoryFull 을 세면서 구매를 요청한다. 구독하는 동안 프레임을 넘기지 않으므로 finally 가 반드시 해제한다.
        private void RequestBuyCountingInventoryFull(string itemId)
        {
            EventBus bus = Services.Get<EventBus>();
            _inventoryFullCount = 0;
            bus.Subscribe<InventoryFull>(OnInventoryFull);
            try
            {
                RequestBuy(itemId);
            }
            finally
            {
                // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
                bus.Unsubscribe<InventoryFull>(OnInventoryFull);
            }
        }

        private void OnInventoryFull(InventoryFull message)
        {
            _inventoryFullCount++;
        }

        private static string RowName(int row)
        {
            return ShopRowNamePrefix + row.ToString(CultureInfo.InvariantCulture);
        }

        // UI_Shop/Content. 창이 닫혀 있으면 꺼져 있다. 꺼져 있어도 찾는다.
        private GameObject FindShopContent()
        {
            Transform content = Shop.transform.Find(ShopContentName);
            Assert.IsTrue(content != null, ShopName + " 아래에 없다: " + ShopContentName);
            return content.gameObject;
        }

        // 가게 창의 그 줄 아래의 자식을 이름으로 찾아 컴포넌트를 돌려준다. ShopPanel 이 쥔 배열을 거치지 않는다.
        private T FindRowPart<T>(int row, string childName) where T : Component
        {
            Transform part = ShopRow(row).Find(childName);
            string path = RowName(row) + "/" + childName;
            Assert.IsTrue(part != null, "가게 창의 줄 아래에 없다: " + path);
            Assert.IsTrue(part.TryGetComponent(out T component), path + " 에 " + typeof(T).Name + " 이 없다");
            return component;
        }
    }
}
