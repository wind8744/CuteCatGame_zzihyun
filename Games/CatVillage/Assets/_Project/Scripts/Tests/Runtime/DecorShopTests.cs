using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가구 가게를 Game 씬에서 확인한다: 가구 창이 가게의 모양으로 뜨고 닫히는 흐름(시계와 입력의 잠금), 줄의 값과 버튼, 구매가 재화와 가방을 바꾸는 것.
    /// 구매는 한 구간이다: 재화가 값 이상이고 가방에 자리가 있을 때만 재화가 정확히 값만큼 줄고 그 가구가 하나 는다.
    /// 재화와 가방은 저장을 심어 만들고 마을의 진열대 앞 (5, 9) 에서 시작한다. 산 가구를 집에 놓는 테스트 하나만 시간을 흘리고 나머지는 [정지] 다:
    /// [정지] 에서는 고양이가 진열대에 도착하지 못하므로 창을 버스의 요청으로 연다.
    /// </summary>
    public sealed class DecorShopTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FromFarmSpawnId = "FromFarm";

        private const string CatnipItemId = "Catnip";

        // 가게의 줄. 가구의 번호 순서다.
        private const int ChairRow = 0;
        private const int TableRow = 1;
        private const int RugRow = 2;
        private const int PlantPotRow = 3;
        private const int ShopRowCount = 4;

        // 집을 아직 넓히지 않았으면 가구의 줄 뒤에 넓히기의 줄이 하나 더 켜진다.
        private const int ExpansionRow = ShopRowCount;
        private const int RowCountWithExpansion = ShopRowCount + 1;
        private const string ExpansionPriceText = "5000";
        private const string ExpansionIconName = "SPR_Icon_HomeExpansion";

        // 가게의 줄은 값 칸을 하나만 쓴다.
        private const int PriceSlot = 0;
        private const int PriceSlotCount = 1;

        // UI_Furniture/Content/Window/Row<번호> 아래의 이름.
        private const string RowIconName = "Icon";
        private const string IconNamePrefix = "SPR_Icon_";

        private const string ShopTitle = "Furniture";
        private const string BuyText = "Buy";

        // 새 게임의 가방: 칸 0 호미, 1 물뿌리개, 2~3 씨앗, 4 부터 받은 칸, 끝 칸에 낚싯대.
        private const int FirstExtraSlot = 4;

        // 가득 찬 가방의 첫 칸에 든 깔개의 수.
        private const int RugSlot = 0;
        private const int RugsInFullBag = 3;

        // 의자 둘을 사고 100 이 남는 재화, 의자 하나에 하나 모자란 재화, 가구 하나를 사고도 남는 재화.
        private const int ChangeAfterTwoChairs = 100;
        private const int CoinsForTwoChairs = PlayModeTestHelpers.ChairPrice * 2 + ChangeAfterTwoChairs;
        private const int OneShortOfChair = PlayModeTestHelpers.ChairPrice - 1;
        private const int SomeCoins = 500;

        private const int PlentyOfCoins = 9999;
        private const string PlentyOfCoinsText = "9999";

        private const int BaseLevel = 0;
        private const int FirstDay = 1;

        // 시계가 멈춰 있는지 볼 때 한 번에 흘려 보는 실제 시간 (초). 흐른다면 게임 2시간이다.
        private const float LongAdvanceSeconds = 60f;

        // 마을의 진열대 앞 (진열대는 그 위의 벽 (7, 17) 이다), 집의 열린 바닥.
        private readonly Vector2Int _besideStall = new Vector2Int(7, 16);
        private readonly Vector2Int _homeFloor = new Vector2Int(4, 3);

        [UnityTest]
        public IEnumerator Request_OpensShopLocksInputAndStopsClock()
        {
            yield return LoadShop(true, null, PlentyOfCoins);
            Assert.IsFalse(FurnitureWindow.IsOpen, "전제: 가구 창이 닫혀 있다");

            RequestFurnitureShop();

            // 그 호출 안에서 창이 뜨고 시계와 입력이 잠긴다.
            Assert.IsTrue(FurnitureWindow.IsOpen, "요청했는데 가구 창이 뜨지 않았다");
            Assert.AreEqual(ShopTitle, FurnitureWindow.TitleText, "가게로 연 창의 제목");
            Assert.IsTrue(Cycle.IsBusy, "가구 창이 떴는데 흐름이 잠기지 않았다");
            Assert.IsFalse(Player.enabled, "가구 창이 떴는데 입력이 잠기지 않았다");

            // 흐른다면 게임 2시간이 지난다.
            Cycle.Advance(LongAdvanceSeconds);
            AssertClock(FirstDay, SeededMinute);
            Assert.IsFalse(UseCell(_besideStall), "입력이 잠겨 있는데 동작이 받아들여졌다");

            yield return CloseFurniture();

            Assert.IsFalse(Cycle.IsBusy, "창이 닫혔는데 흐름이 잠긴 채다");
            Assert.IsTrue(Player.enabled, "창이 닫혔는데 입력이 풀리지 않았다");
        }

        [UnityTest]
        public IEnumerator Open_ShowsFourRowsWithIconsPricesAndBuy()
        {
            string[] itemIds =
            {
                PlayModeTestHelpers.ChairItemId,
                PlayModeTestHelpers.TableItemId,
                PlayModeTestHelpers.RugItemId,
                PlayModeTestHelpers.PlantPotItemId,
            };
            string[] priceTexts = { "150", "300", "200", "250" };

            yield return LoadShop(true, null, PlentyOfCoins);
            yield return OpenFurnitureShop();

            Assert.AreEqual(ShopTitle, FurnitureWindow.TitleText, "제목");
            Assert.AreEqual(PlentyOfCoinsText, FurnitureWindow.CoinsText, "가진 재화");
            Assert.AreEqual(RowCountWithExpansion, FurnitureWindow.RowCount, "켜진 줄의 수 (가구 넷과 넓히기)");
            for (int row = 0; row < ShopRowCount; row++)
            {
                string label = "줄 " + row.ToString(CultureInfo.InvariantCulture);
                Assert.IsTrue(FurnitureRow(row).gameObject.activeSelf, label + " 이 꺼져 있다");
                Assert.AreEqual(PriceSlotCount, FurnitureWindow.GetCostCount(row), label + " 의 값 칸 수");
                Assert.AreEqual(priceTexts[row], FurnitureWindow.GetCostText(row, PriceSlot), label + " 의 값");
                Assert.IsFalse(FurnitureWindow.IsCostLacking(row, PriceSlot), label + " 의 값이 모자람의 색이다");
                Assert.AreEqual(BuyText, FurnitureWindow.GetButtonText(row), label + " 의 버튼");
                Assert.IsTrue(FurnitureWindow.IsRowEnabled(row), label + " 의 버튼이 꺼져 있다");
                Assert.AreEqual(IconNamePrefix + itemIds[row], RowSpriteName(row), label + " 의 아이콘");
            }

            // 다섯째 줄은 집을 넓히는 줄이다. 가구의 줄과 같은 모양이고 값만 다르다.
            Assert.IsTrue(FurnitureRow(ExpansionRow).gameObject.activeSelf, "넓히기의 줄이 꺼져 있다");
            Assert.AreEqual(PriceSlotCount, FurnitureWindow.GetCostCount(ExpansionRow), "넓히기의 줄의 값 칸 수");
            Assert.AreEqual(ExpansionPriceText, FurnitureWindow.GetCostText(ExpansionRow, PriceSlot), "넓히기의 값");
            Assert.IsFalse(FurnitureWindow.IsCostLacking(ExpansionRow, PriceSlot), "넓히기의 값이 모자람의 색이다");
            Assert.AreEqual(BuyText, FurnitureWindow.GetButtonText(ExpansionRow), "넓히기의 줄의 버튼");
            Assert.IsTrue(FurnitureWindow.IsRowEnabled(ExpansionRow), "넓히기의 줄의 버튼이 꺼져 있다");
            Assert.AreEqual(ExpansionIconName, RowSpriteName(ExpansionRow), "넓히기의 줄의 아이콘");

            // 나머지 줄은 꺼져 있다.
            for (int row = RowCountWithExpansion; row < FurnitureWindow.RowCapacity; row++)
            {
                Assert.IsFalse(
                    FurnitureRow(row).gameObject.activeSelf, "쓰지 않는 줄이 켜져 있다: " + row.ToString(CultureInfo.InvariantCulture));
            }

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Open_WithCoinsBetweenPrices_EnablesOnlyAffordableRows()
        {
            // 재화가 깔개의 값과 같다. 값 이하의 둘은 켜지고 값이 더 큰 둘은 꺼진다.
            yield return LoadShop(true, null, PlayModeTestHelpers.RugPrice);
            yield return OpenFurnitureShop();

            AssertRowAffordable(ChairRow, true);
            AssertRowAffordable(RugRow, true);
            AssertRowAffordable(PlantPotRow, false);
            AssertRowAffordable(TableRow, false);
            yield return CloseFurniture();

            // 하나 모자라면 깔개도 꺼진다.
            yield return LoadShop(true, null, PlayModeTestHelpers.RugPrice - 1);
            yield return OpenFurnitureShop();

            AssertRowAffordable(ChairRow, true);
            AssertRowAffordable(RugRow, false);
            AssertRowAffordable(PlantPotRow, false);
            AssertRowAffordable(TableRow, false);
            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Buy_Affordable_SpendsExactlyThePriceAddsOneAndRefreshes()
        {
            yield return LoadShop(true, PlayModeTestHelpers.StarterBagJson(), PlayModeTestHelpers.TablePrice);
            yield return OpenFurnitureShop();

            ClickOrder(TableRow);

            Assert.AreEqual(0, Economy.Coins, "값만큼 줄지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TableItemId), "산 가구가 가방에 들지 않았다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "다른 줄의 가구가 들었다");
            Assert.IsTrue(Notice.IsVisible, "샀는데 안내가 뜨지 않았다");
            Assert.AreEqual(BoughtText, Notice.Text);

            // 떠 있는 창이 다시 채워진다: 재화가 0 이라 네 줄이 전부 꺼진다.
            Assert.AreEqual("0", FurnitureWindow.CoinsText, "창의 가진 재화가 그대로다");
            for (int row = 0; row < ShopRowCount; row++)
            {
                AssertRowAffordable(row, false);
            }

            Assert.IsTrue(FurnitureWindow.IsOpen, "샀는데 창이 닫혔다");
            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Buy_SameRowTwice_StacksAndSpendsTwice()
        {
            // M11 S6: 앞 네 칸이 찬 가방이다 (도구 두 칸 대신 낚싯대). 산 가구가 받은 칸 자리(첫 빈 칸)에 드는 것을 본다.
            yield return LoadShop(true, PlayModeTestHelpers.PackedBagJson(), CoinsForTwoChairs);
            yield return OpenFurnitureShop();

            ClickOrder(ChairRow);
            ClickOrder(ChairRow);

            Assert.AreEqual(ChangeAfterTwoChairs, Economy.Coins, "두 번의 값만큼 줄지 않았다");
            Assert.AreEqual(PlayModeTestHelpers.ChairItemId, Bag.GetItemId(FirstExtraSlot), "산 가구가 첫 빈 칸에 들지 않았다");
            Assert.AreEqual(2, Bag.GetCount(FirstExtraSlot), "같은 가구가 한 칸에 쌓이지 않았다");
            Assert.AreEqual(2, Bag.CountOf(PlayModeTestHelpers.ChairItemId));
            AssertRowAffordable(ChairRow, false);

            // 남은 재화가 값보다 적다. 세 번째는 아무것도 바꾸지 않는다.
            string[] snapshot = SnapshotBag();
            ClickOrder(ChairRow);

            Assert.AreEqual(ChangeAfterTwoChairs, Economy.Coins, "재화가 모자란데 줄었다");
            AssertBagUnchanged(snapshot, "재화가 모자란데 가방이 바뀌었다");

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Buy_NotEnoughCoins_ChangesNothingAndShowsNoNotice()
        {
            yield return LoadShop(true, PlayModeTestHelpers.StarterBagJson(), OneShortOfChair);
            yield return OpenFurnitureShop();
            string[] snapshot = SnapshotBag();
            AssertRowAffordable(ChairRow, false);

            // 꺼진 버튼도 코드로는 눌린다. 값은 주인이 다시 본다.
            ClickOrder(ChairRow);

            Assert.AreEqual(OneShortOfChair, Economy.Coins, "재화가 모자란데 줄었다");
            AssertBagUnchanged(snapshot, "재화가 모자란데 가방이 바뀌었다");
            Assert.IsFalse(Notice.IsVisible, "재화가 모자랄 뿐인데 안내가 떴다");

            Assert.IsFalse(Decor.Buy(ChairRow), "재화가 모자란데 샀다고 한다");

            Assert.AreEqual(OneShortOfChair, Economy.Coins, "재화가 모자란데 줄었다 (직접 호출)");
            AssertBagUnchanged(snapshot, "재화가 모자란데 가방이 바뀌었다 (직접 호출)");
            Assert.IsFalse(Notice.IsVisible, "재화가 모자랄 뿐인데 안내가 떴다 (직접 호출)");

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Buy_FullBag_ShowsBagFullAndKeepsCoins_ButNotWhenCoinsAreShort()
        {
            yield return LoadShop(true, PlayModeTestHelpers.FullBagJson(Inventory.NoSelection), SomeCoins);
            yield return OpenFurnitureShop();
            string[] snapshot = SnapshotBag();

            // 재화는 넉넉한데 자리가 없다.
            ClickOrder(ChairRow);

            Assert.IsTrue(Notice.IsVisible, "가방이 가득 찼는데 안내가 뜨지 않았다");
            Assert.AreEqual(BagFullNoticeText, Notice.Text);
            Assert.AreEqual(SomeCoins, Economy.Coins, "사지 못했는데 재화가 줄었다");
            AssertBagUnchanged(snapshot, "사지 못했는데 가방이 바뀌었다");
            yield return CloseFurniture();

            // 같은 가득 찬 가방에 재화까지 모자라다. 판정은 값이 먼저라 가방의 안내가 없다.
            yield return LoadShop(true, PlayModeTestHelpers.FullBagJson(Inventory.NoSelection), OneShortOfChair);
            yield return OpenFurnitureShop();
            snapshot = SnapshotBag();
            Assert.IsFalse(Notice.IsVisible, "전제: 다시 불러온 뒤에는 안내가 없다");

            ClickOrder(ChairRow);

            Assert.IsFalse(Notice.IsVisible, "재화가 모자란데 가방이 가득 찼다는 안내가 떴다");
            Assert.AreEqual(OneShortOfChair, Economy.Coins, "재화가 모자란데 줄었다");
            AssertBagUnchanged(snapshot, "재화가 모자란데 가방이 바뀌었다");
            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Buy_FullBagWithSameStack_Stacks()
        {
            yield return LoadShop(
                true,
                PlayModeTestHelpers.FullBagJson(
                    Inventory.NoSelection, PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RugItemId, RugsInFullBag)),
                SomeCoins);
            yield return OpenFurnitureShop();

            // 빈 칸은 없지만 같은 묶음에 쌓인다.
            ClickOrder(RugRow);

            Assert.AreEqual(PlayModeTestHelpers.RugItemId, Bag.GetItemId(RugSlot));
            Assert.AreEqual(RugsInFullBag + 1, Bag.GetCount(RugSlot), "같은 묶음에 쌓이지 않았다");
            Assert.AreEqual(SomeCoins - PlayModeTestHelpers.RugPrice, Economy.Coins, "값만큼 줄지 않았다");
            Assert.AreEqual(BoughtText, Notice.Text);

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Buy_RowOutOfRange_ReturnsFalse()
        {
            yield return LoadShop(true, PlayModeTestHelpers.StarterBagJson(), PlentyOfCoins);
            string[] snapshot = SnapshotBag();

            // 가구의 줄은 0 부터 3 까지다. 그다음 줄(4)은 창에서는 집을 넓히는 줄이지만 Buy 의 줄이 아니다.
            Assert.IsFalse(Decor.Buy(-1), "음수의 줄을 샀다고 한다");
            Assert.IsFalse(Decor.Buy(ShopRowCount), "가구의 줄 다음을 샀다고 한다");
            Assert.IsFalse(Decor.Buy(99), "없는 줄을 샀다고 한다");

            Assert.AreEqual(PlentyOfCoins, Economy.Coins, "없는 줄인데 재화가 줄었다");
            AssertBagUnchanged(snapshot, "없는 줄인데 가방이 바뀌었다");
            Assert.IsFalse(Notice.IsVisible, "없는 줄인데 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator Order_WhileWindowIsClosed_IsIgnored()
        {
            yield return LoadShop(true, PlayModeTestHelpers.StarterBagJson(), PlentyOfCoins);
            string[] snapshot = SnapshotBag();
            Assert.IsFalse(FurnitureWindow.IsOpen, "전제: 가구 창이 닫혀 있다");

            // 한 번도 열지 않은 창의 주문.
            RequestOrder(ChairRow);

            Assert.AreEqual(PlentyOfCoins, Economy.Coins, "창이 닫혀 있는데 주문이 재화를 줄였다");
            AssertBagUnchanged(snapshot, "창이 닫혀 있는데 주문이 가방을 바꿨다");

            // 열었다 닫은 뒤의 주문도 같다 (가게의 모양이 남아 있지 않다).
            yield return OpenFurnitureShop();
            yield return CloseFurniture();
            RequestOrder(ChairRow);

            Assert.AreEqual(PlentyOfCoins, Economy.Coins, "닫은 뒤의 주문이 재화를 줄였다");
            AssertBagUnchanged(snapshot, "닫은 뒤의 주문이 가방을 바꿨다");
            Assert.IsFalse(Notice.IsVisible, "버려진 주문인데 안내가 떴다");
        }

        [UnityTest]
        public IEnumerator Request_WhileKitchenIsOpen_IsDropped()
        {
            yield return LoadKitchen(true, null);
            yield return OpenKitchen();

            // 다른 흐름이 떠 있는 동안의 요청은 버린다 (줄 세우지 않는다).
            RequestFurnitureShop();
            RequestCraftTable();

            Assert.IsFalse(FurnitureWindow.IsOpen, "요리 창이 떠 있는데 가구 창이 떴다");
            Assert.IsTrue(Kitchen.IsOpen, "가구 창의 요청이 요리 창을 닫았다");

            yield return CloseKitchen();
            Assert.IsFalse(FurnitureWindow.IsOpen, "버린 요청이 요리 창을 닫은 뒤에 실행됐다");

            // 요리 창을 닫은 뒤의 요청은 받아들여진다.
            yield return OpenFurnitureShop();
            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator CloseAndReopen_ShowsCurrentCoinsAndRows()
        {
            yield return LoadShop(true, PlayModeTestHelpers.StarterBagJson(), PlayModeTestHelpers.TablePrice);
            yield return OpenFurnitureShop();
            ClickOrder(ChairRow);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "전제: 의자를 샀다");
            yield return CloseFurniture();

            yield return OpenFurnitureShop();

            // 남은 재화 150 으로는 의자만 살 수 있다.
            Assert.AreEqual("150", FurnitureWindow.CoinsText, "다시 연 창의 가진 재화");
            Assert.AreEqual(RowCountWithExpansion, FurnitureWindow.RowCount, "다시 연 창의 줄 수");
            AssertRowAffordable(ChairRow, true);
            AssertRowAffordable(TableRow, false);
            AssertRowAffordable(RugRow, false);
            AssertRowAffordable(PlantPotRow, false);

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Open_DoesNotChangeBagSelectionOrCoins()
        {
            yield return LoadShop(true, PlayModeTestHelpers.StarterBagJson(), PlentyOfCoins);
            // M11 S6: 호미 대신 낚싯대를 고른다. 무엇이 든 칸을 고른 채라는 것은 같다.
            SelectRod();
            Assert.AreEqual(PlayModeTestHelpers.RodSlot, Bag.SelectedIndex, "전제: 낚싯대를 골랐다");
            string[] snapshot = SnapshotBag();

            yield return OpenFurnitureShop();
            yield return CloseFurniture();

            AssertBagUnchanged(snapshot, "열고 닫았을 뿐인데 가방이나 선택이 바뀌었다");
            Assert.AreEqual(PlentyOfCoins, Economy.Coins, "열고 닫았을 뿐인데 재화가 바뀌었다");
            Assert.AreEqual(0, Decor.PieceCount, "열고 닫았을 뿐인데 조각이 생겼다");
            Assert.AreEqual(BaseLevel, Decor.HomeLevel, "열고 닫았을 뿐인데 집의 단계가 바뀌었다");
        }

        [UnityTest]
        public IEnumerator BuyInVillage_ThenPlaceAtHome_EndToEnd()
        {
            yield return LoadShop(false, PlayModeTestHelpers.StarterBagJson(), PlayModeTestHelpers.RugPrice);
            Time.timeScale = FastTimeScale;
            yield return OpenFurnitureShop();

            ClickOrder(RugRow);

            Assert.AreEqual(0, Economy.Coins, "깔개의 값만큼 줄지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.RugItemId), "전제: 깔개를 샀다");
            yield return CloseFurniture();

            // 집으로 가서 산 깔개를 골라 놓는다. 문 앞에서 두 칸 떨어진 바닥이라 걸어가서 놓는다.
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.HomeRegionId, FromFarmSpawnId), "집으로 옮기지 못했다");
            SelectItem(PlayModeTestHelpers.RugItemId);
            Assert.IsTrue(UseCell(_homeFloor), "열린 바닥의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 1, "산 깔개가 집의 바닥에 놓임");

            AssertPiece(_homeFloor, PlayModeTestHelpers.RugItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.RugItemId), "놓은 깔개가 가방에 남았다");
        }

        [UnityTest]
        public IEnumerator Buy_WhileWindowIsClosed_BuysAndLeavesWindowTextAlone()
        {
            yield return LoadShop(true, PlayModeTestHelpers.StarterBagJson(), PlayModeTestHelpers.TablePrice);
            yield return OpenFurnitureShop();
            yield return CloseFurniture();
            Assert.AreEqual("300", FurnitureWindow.CoinsText, "전제: 닫은 창에 열었을 때의 재화가 남아 있다");
            int rowCount = FurnitureWindow.RowCount;
            string title = FurnitureWindow.TitleText;

            // 구매 자체는 창이 닫혀 있어도 된다. 닫힌 창은 채우지 않는다.
            Assert.IsTrue(Decor.Buy(ChairRow), "창이 닫혀 있다고 사지 못했다");

            Assert.AreEqual(PlayModeTestHelpers.TablePrice - PlayModeTestHelpers.ChairPrice, Economy.Coins, "값만큼 줄지 않았다");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "산 가구가 가방에 들지 않았다");
            Assert.IsTrue(Notice.IsVisible, "샀는데 안내가 뜨지 않았다");
            Assert.AreEqual(BoughtText, Notice.Text);
            Assert.IsFalse(FurnitureWindow.IsOpen, "직접 산 것이 창을 열었다");
            Assert.AreEqual("300", FurnitureWindow.CoinsText, "닫힌 창의 재화가 바뀌었다");
            Assert.AreEqual(rowCount, FurnitureWindow.RowCount, "닫힌 창의 줄 수가 바뀌었다");
            Assert.AreEqual(title, FurnitureWindow.TitleText, "닫힌 창의 제목이 바뀌었다");

            // 여는 쪽이 열 때 채운다.
            yield return OpenFurnitureShop();
            Assert.AreEqual("150", FurnitureWindow.CoinsText, "다시 연 창의 가진 재화");
            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Buy_WithEmptySlotSelected_ClearsSelection_ButKeepsFilledSelection()
        {
            yield return LoadShop(
                true,
                PlayModeTestHelpers.PackedBagJson(PlayModeTestHelpers.SlotJson(CatnipItemId, 1)),
                SomeCoins);

            // M11 S6: 앞 네 칸이 찬 가방이다 (도구 두 칸 대신 낚싯대). 고른 칸 앞의 칸이 전부 찬 전제를 도구 없이 세운다.
            // 묶음의 마지막 하나를 쓴 뒤의 모습을 만든다: 고른 칸이 비었고 선택은 그 칸에 남아 있다.
            SelectItem(CatnipItemId);
            Assert.IsTrue(Bag.TryConsumeSelected(), "전제: 고른 칸에서 하나를 뺐다");
            Assert.AreEqual(FirstExtraSlot, Bag.SelectedIndex, "전제: 빈 칸이 골라진 채다");
            Assert.AreEqual(0, Bag.GetCount(FirstExtraSlot), "전제: 고른 칸이 비었다");
            for (int i = 0; i < FirstExtraSlot; i++)
            {
                Assert.Greater(Bag.GetCount(i), 0, "전제: 고른 칸 앞의 칸은 전부 차 있다: " + i.ToString(CultureInfo.InvariantCulture));
            }

            Assert.IsTrue(Decor.Buy(ChairRow), "의자를 사지 못했다");

            // 산 가구는 번호가 가장 낮은 빈 칸(골라져 있던 그 칸)에 든다. 그래서 선택을 푼다 (걸으려던 다음 탭이 그것을 놓지 않게).
            Assert.AreEqual(PlayModeTestHelpers.ChairItemId, Bag.GetItemId(FirstExtraSlot), "산 가구가 골라져 있던 빈 칸에 들지 않았다");
            Assert.AreEqual(1, Bag.GetCount(FirstExtraSlot));
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "빈 칸의 선택이 풀리지 않았다");

            // 무엇이 든 칸을 골랐으면 그 선택은 그대로다. M11 S6: 호미 대신 낚싯대다.
            SelectRod();
            int filledSlot = Bag.SelectedIndex;
            Assert.IsTrue(Decor.Buy(ChairRow), "의자를 한 번 더 사지 못했다");

            Assert.AreEqual(2, Bag.GetCount(FirstExtraSlot), "같은 가구가 쌓이지 않았다");
            Assert.AreEqual(filledSlot, Bag.SelectedIndex, "찬 칸의 선택이 풀렸다");
            Assert.AreEqual(SomeCoins - PlayModeTestHelpers.ChairPrice * 2, Economy.Coins, "두 번의 값만큼 줄지 않았다");
        }

        // 저장을 심고 마을의 진열대 앞에서 시작한다. inventoryJson 이 null 이면 진짜 시작 가방이다.
        private IEnumerator LoadShop(bool isFrozen, string inventoryJson, int coins)
        {
            yield return LoadWild(
                isFrozen,
                VillageRegionId,
                _besideStall,
                SeededDay,
                SeededMinute,
                inventoryJson,
                "economy",
                PlayModeTestHelpers.EconomyJson(coins));
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "전제: 마을에서 시작한다");
            Assert.AreEqual(_besideStall, PlayerCell, "전제: 고양이가 진열대 앞에 있다");
            Assert.AreEqual(coins, Economy.Coins, "전제: 심은 재화");
        }

        // 그 줄을 살 수 있으면 버튼이 켜지고 값이 넉넉한 색이다. 살 수 없으면 버튼이 꺼지고 값이 모자람의 색이다.
        private void AssertRowAffordable(int row, bool expected)
        {
            string label = "줄 " + row.ToString(CultureInfo.InvariantCulture);
            Assert.AreEqual(expected, FurnitureWindow.IsRowEnabled(row), label + " 의 버튼이 켜져 있는가");
            Assert.AreEqual(!expected, FurnitureWindow.IsCostLacking(row, PriceSlot), label + " 의 값이 모자람의 색인가");
        }

        // 그 줄의 아이콘에 든 스프라이트의 이름. 없으면 실패한다.
        private string RowSpriteName(int row)
        {
            Transform icon = FurnitureRow(row).Find(RowIconName);
            Assert.IsTrue(icon != null, "줄 아래에 아이콘이 없다: " + RowIconName);
            Sprite sprite = icon.GetComponent<Image>().sprite;
            Assert.IsTrue(sprite != null, "줄의 아이콘에 그림이 없다: " + row.ToString(CultureInfo.InvariantCulture));
            return sprite.name;
        }
    }
}
