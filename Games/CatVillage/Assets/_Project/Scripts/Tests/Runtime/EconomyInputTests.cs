using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 마우스로 가게와 출하 상자의 실제 입력 경로(포인터 누름 -> UI 판정 -> 버튼 또는 월드 탭 -> 걸어가서 상호작용)를 검증한다.
    /// 화면 좌표는 누르기 직전에 구한다. 포인터 기기는 이 마우스 하나다. 표시가 없는 테스트는 배속 1 이다.
    /// </summary>
    public sealed class EconomyInputTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CarrotItemId = "Carrot";
        private const string MouseDeviceName = "TestMouse";

        // 출하 상자에 당근 둘을 넣었을 때의 안내.
        private const string ShippedTwoText = "Shipped 2";

        // 가게 창의 첫 줄 (CatnipSeeds, 값 10).
        private const int CatnipSeedsRow = 0;
        private const int CatnipSeedsBuyPrice = 10;

        // 새 게임의 가방에 든 씨앗의 수, 빈 밭의 수확 수.
        private const int StarterSeedCount = 6;
        private const int NothingHarvested = 0;

        // 첫 줄을 여러 번 살 수 있는 재화와, 한 번도 살 수 없는 재화.
        private const int PlentyOfCoins = 100;
        private const int TooFewCoins = 5;

        // 가게 창이 떠 있는 동안 눌러 보는 핫바의 칸 (물뿌리개).
        private const int ClickedSlotIndex = 1;

        // 상자에 넣을 당근의 수.
        private const int CarriedCarrotCount = 2;

        // 자리를 비운 하루를 넘긴 뒤의 날짜.
        private const int DayAfterOneAwayDay = 2;

        // Village 의 시작 지점 (7, 12).
        private const int StartCellX = 7;
        private const int StartCellY = 12;

        // Village 의 가게 좌판 (5, 13) 과, 시작 지점에서 좌판을 탭했을 때 서는 그 오른쪽 옆 칸 (6, 13).
        private const int StallCellX = 5;
        private const int StallCellY = 13;
        private const int BesideStallCellX = 6;
        private const int BesideStallCellY = 13;

        // Village 의 풀밭 (4, 14). 시작 지점에서 보면 가게 창의 왼쪽 밖에 찍히고 핫바, 안내, 시계에도 걸리지 않는다.
        private const int OutsideWindowCellX = 4;
        private const int OutsideWindowCellY = 14;

        // Farm 의 집 문 앞 (22, 2), 출하 상자 (24, 4), 문 앞에서 상자를 탭했을 때 서는 칸 (24, 3).
        private const int FromHomeCellX = 22;
        private const int FromHomeCellY = 2;
        private const int BinCellX = 24;
        private const int BinCellY = 4;
        private const int BesideBinCellX = 24;
        private const int BesideBinCellY = 3;

        // 화면의 가운데 (화면 크기에 대한 비율).
        private const float ScreenCenter = 0.5f;

        private const float PositionTolerance = 0.01f;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초). 배속 1 에서도 고양이가 한 칸 넘게 걷는 시간이다.
        private const float NothingHappensSeconds = 0.3f;

        private Mouse _mouse;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

        // 버스에서 받은 구매 요청의 수. 세는 테스트가 구독하기 전에 0 으로 되돌린다.
        private int _buyRequestCount;

        [SetUp]
        public void SetUp()
        {
            // 배치 모드에는 포커스를 가진 게임 창이 없다. 포커스와 무관하게 입력이 게임에 전달되게 한다.
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

            _mouse = InputSystem.AddDevice<Mouse>(MouseDeviceName);
        }

        [TearDown]
        public void TearDown()
        {
            if (_mouse != null)
            {
                InputSystem.RemoveDevice(_mouse);
                _mouse = null;
            }

            InputSettings settings = InputSystem.settings;
            settings.backgroundBehavior = _previousBackgroundBehavior;
            settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;
        }

        // S5 에서 지움: 월드 칸을 마우스로 누르는 길이다. 새 조작은 동작 버튼이다. 대신하는 시험: ShopTests 의 좌판 UseCell. (M10d 분류표 C).
        [UnityTest]
        public IEnumerator Click_OnShopStall_WalksNextToStallAndOpensShop()
        {
            var stall = new Vector2Int(StallCellX, StallCellY);
            var besideStall = new Vector2Int(BesideStallCellX, BesideStallCellY);
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "전제: 새 게임은 Village 에서 시작한다");
            Assert.AreEqual(new Vector2Int(StartCellX, StartCellY), PlayerCell, "전제: 고양이가 시작 지점에 있다");
            Assert.IsFalse(World.CurrentRegion.WalkGrid.IsWalkable(stall), "전제: 좌판은 막힌 칸이다");
            Assert.IsFalse(Shop.IsOpen, "전제: 가게 창은 닫힌 채로 시작한다");

            yield return PlayModeTestHelpers.ClickAt(
                _mouse, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, stall));

            // 창은 탭한 프레임에 뜨고 (M10c S2), 고양이는 창 뒤에서 좌판 옆까지 걸어온다.
            yield return PlayModeTestHelpers.WaitUntil(() => Shop.IsOpen, "좌판을 클릭해 가게 창이 뜸");
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 좌판 옆에 도착함");
            Assert.AreEqual(besideStall, PlayerCell, "좌판 옆의 길 위에 서야 한다 (좌판 위가 아니다)");

            // 창이 켜진 프레임에는 아직 그려지지 않아 레이캐스트에 잡히지 않을 수 있다. 한 프레임 넘긴 뒤 누른다.
            yield return null;

            yield return PlayModeTestHelpers.ClickAt(_mouse, PlayModeTestHelpers.ScreenPointOfUi(FindCloseButton()));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 클릭해 가게 흐름이 끝남");
            Assert.IsFalse(Shop.IsOpen, "Close 를 클릭했는데 가게 창이 열려 있다");

            // Close 를 누른 클릭이 월드로도 새면 입력이 풀린 고양이가 그 자리로 걷기 시작한다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(Player.enabled, "가게 창을 닫았는데 입력이 잠긴 채다");
            Assert.IsFalse(Mover.IsMoving, "Close 를 누른 클릭이 월드로 새어 고양이가 걷는다");
            Assert.AreEqual(besideStall, PlayerCell, "Close 를 누른 클릭이 월드로 새어 고양이가 자리를 떴다");
        }

        [UnityTest]
        public IEnumerator Click_OnBuyButton_BuysExactlyOneSeed()
        {
            yield return SeedInVillage(PlentyOfCoins);
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CatnipSeedsItemId), "전제: 씨앗은 시작 물품 그대로다");

            yield return OpenShop();
            Assert.IsTrue(Shop.IsRowBuyable(CatnipSeedsRow), "전제: 재화가 넉넉해 첫 줄의 Buy 가 켜져 있다");

            yield return PlayModeTestHelpers.ClickAt(
                _mouse, PlayModeTestHelpers.ScreenPointOfUi(FindBuyButton(CatnipSeedsRow)));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.CountOf(CatnipSeedsItemId) == StarterSeedCount + 1, "클릭한 줄의 씨앗을 하나 삼");

            // 누를 때와 뗄 때 한 번씩, 또는 누르고 있는 프레임마다 사면 그 사이에 더 늘어난다. 떼기가 처리될 시간을 준다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(StarterSeedCount + 1, Bag.CountOf(CatnipSeedsItemId), "클릭 한 번에 하나만 사야 한다");
            Assert.AreEqual(PlentyOfCoins - CatnipSeedsBuyPrice, Economy.Coins, "클릭 한 번에 한 번의 값만 내야 한다");

            // 테스트가 연 창은 버튼으로 닫고 끝낸다.
            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator Click_OnDisabledBuyButton_DoesNothing()
        {
            yield return SeedInVillage(TooFewCoins);

            yield return OpenShop();
            Assert.IsFalse(Shop.IsRowBuyable(CatnipSeedsRow), "전제: 값이 모자라 첫 줄의 Buy 가 꺼져 있다");
            Vector3 startPosition = Player.transform.position;

            // 값이 모자라면 주인도 구매를 거절한다. 버튼이 눌리지 않았다는 것은 요청이 버스에 나가지 않은 것으로 본다.
            EventBus bus = Services.Get<EventBus>();
            _buyRequestCount = 0;
            bus.Subscribe<ShopBuyRequested>(OnShopBuyRequested);
            try
            {
                yield return PlayModeTestHelpers.ClickAt(
                    _mouse, PlayModeTestHelpers.ScreenPointOfUi(FindBuyButton(CatnipSeedsRow)));
                yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

                Assert.AreEqual(0, _buyRequestCount, "꺼진 Buy 버튼이 눌려 구매 요청이 나갔다");
            }
            finally
            {
                // 버스는 테스트 사이에 살아남는다. 구독을 남기지 않는다.
                bus.Unsubscribe<ShopBuyRequested>(OnShopBuyRequested);
            }

            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CatnipSeedsItemId), "꺼진 Buy 를 클릭했는데 씨앗이 늘었다");
            Assert.AreEqual(TooFewCoins, Economy.Coins, "꺼진 Buy 를 클릭했는데 재화가 바뀌었다");
            Assert.IsFalse(Mover.IsMoving, "꺼진 Buy 를 클릭했는데 고양이가 걷는다");
            AssertAt(startPosition, Player.transform.position);
            Assert.IsTrue(Shop.IsOpen, "꺼진 Buy 를 클릭했는데 가게 창이 닫혔다");

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator Click_OnHotbarWhileShopOpen_DoesNotSelect()
        {
            yield return LoadGame();
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 새 게임은 고른 칸이 없다");

            yield return OpenShop();

            yield return PlayModeTestHelpers.ClickAt(
                _mouse, PlayModeTestHelpers.ScreenPointOfUi(ExpandedSlot(ClickedSlotIndex)));
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 창의 가림막이 핫바 위에 그려져 탭을 가로챈다. 핫바를 잠그는 코드는 없다.
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "가게 창이 떠 있는데 핫바 칸이 골라졌다");
            Assert.IsTrue(Shop.IsOpen, "핫바 자리를 클릭했는데 가게 창이 닫혔다");

            yield return CloseShop();
        }

        // S5 에서 지움: 월드 칸을 마우스로 누르는 길이다. 새 조작은 동작 버튼이다. 창이 떠 있는 동안은 SteerLockTests 가 본다. (M10d 분류표 C).
        [UnityTest]
        public IEnumerator Click_OnWorldWhileShopOpen_DoesNotMovePlayer()
        {
            var outsideCell = new Vector2Int(OutsideWindowCellX, OutsideWindowCellY);
            yield return LoadGame();
            Assert.AreEqual(new Vector2Int(StartCellX, StartCellY), PlayerCell, "전제: 고양이가 시작 지점에 있다");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(outsideCell), "전제: 눌러 볼 칸은 걸을 수 있다");
            Vector3 startPosition = Player.transform.position;

            // 고양이가 서 있는 동안에는 카메라가 움직이지 않는다. 같은 좌표를 창이 떠 있을 때와 닫힌 뒤에 한 번씩 누른다.
            Vector2 point = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, outsideCell);
            Assert.IsTrue(new Rect(0f, 0f, Screen.width, Screen.height).Contains(point), "전제: 눌러 볼 칸이 화면 안에 있다: " + point);

            yield return OpenShop();
            Assert.IsFalse(
                RectTransformUtility.RectangleContainsScreenPoint(FindShopWindow(), point, null),
                "전제: 눌러 볼 좌표가 가게 창의 밖이다");

            yield return PlayModeTestHelpers.ClickAt(_mouse, point);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 창 밖을 눌러도 닫히지 않는다. Close 로만 닫힌다.
            Assert.IsFalse(Mover.IsMoving, "가게 창이 떠 있는데 월드 탭으로 고양이가 걷는다");
            AssertAt(startPosition, Player.transform.position);
            Assert.IsTrue(Shop.IsOpen, "창 밖을 클릭했는데 가게 창이 닫혔다");

            yield return CloseShop();

            // 대조: 창이 닫히면 같은 좌표의 클릭이 먹힌다. 위에서 움직이지 않은 것이 좌표 탓이 아니다.
            yield return PlayModeTestHelpers.ClickAt(_mouse, point);
            yield return PlayModeTestHelpers.WaitUntil(
                () => !Mover.IsMoving && PlayerCell == outsideCell, "가게 창을 닫은 뒤 같은 좌표를 클릭해 그 칸에 도착함");
        }

        // S5 에서 지움: 월드 칸을 마우스로 누르는 길이다. 새 조작은 동작 버튼이다. 대신하는 시험: ShippingTests.Bin_Tapped_WalksNextToBinAndShips (UseCell). (M10d 분류표 C).
        [UnityTest]
        public IEnumerator Click_OnShippingBin_WalksNextToBinAndShips()
        {
            var bin = new Vector2Int(BinCellX, BinCellY);
            var fromHome = new Vector2Int(FromHomeCellX, FromHomeCellY);
            string bag = PlayModeTestHelpers.StarterBagJson(PlayModeTestHelpers.SlotJson(CarrotItemId, CarriedCarrotCount));
            yield return LoadGameWithEconomy(
                false, FarmRegionId, fromHome, PlayModeTestHelpers.FarmJson(NothingHarvested), bag, null);
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(fromHome, PlayerCell, "전제: 고양이가 집 문 앞에 있다");
            Assert.IsFalse(World.CurrentRegion.WalkGrid.IsWalkable(bin), "전제: 출하 상자는 막힌 칸이다");
            Assert.AreEqual(CarriedCarrotCount, Bag.CountOf(CarrotItemId), "전제: 가방에 당근이 있다");
            Assert.AreEqual(0, Economy.ShippedCount, "전제: 상자가 비어 있다");

            yield return PlayModeTestHelpers.ClickAt(
                _mouse, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, bin));

            // 걷기의 시작이 아니라 결과(상자에 들어감)로 기다린다. 출하는 상자 옆에 도착한 순간에 일어난다.
            yield return PlayModeTestHelpers.WaitUntil(
                () => Economy.ShippedCount == CarriedCarrotCount, "걸어가서 상자 옆에 도착해 당근을 출하함");

            Assert.AreEqual(new Vector2Int(BesideBinCellX, BesideBinCellY), PlayerCell, "상자 옆 칸에 서야 한다 (상자 위가 아니다)");
            Assert.AreEqual(ShippedTwoText, Notice.Text, "출하한 수를 알리는 안내");
        }

        [UnityTest]
        public IEnumerator Click_OnAwaySummary_ClosesSummaryAndUnlocks()
        {
            yield return LoadGame();

            // 저장 없이 시작한 씬이다. 본 적 없는 시계는 처음 볼 때 지금을 기억만 하므로, 틈을 만들기 전에 한 번 보게 한다.
            Cycle.Advance(0f);
            Assert.AreEqual(GameClock.FirstDay, Cycle.Day, "전제: 새 게임은 첫날이다");

            // 실제 시각이 하루만큼 건너뛴다. Update 가 그 틈을 보고 날을 넘긴 뒤 그동안 화면을 연다.
            Now += PlayModeTestHelpers.AwayDaySeconds;
            yield return WaitForAwaySummary();

            // 패널이 켜진 프레임에는 아직 그려지지 않아 레이캐스트에 잡히지 않을 수 있다. 한 프레임 넘긴 뒤 누른다.
            yield return null;
            Assert.IsTrue(Cycle.IsBusy, "전제: 그동안 화면이 떠 있는 동안 잠겨 있다");

            // 그동안 화면은 아무 데나 탭하면 닫힌다.
            var center = new Vector2(Screen.width * ScreenCenter, Screen.height * ScreenCenter);
            yield return PlayModeTestHelpers.ClickAt(_mouse, center);
            yield return PlayModeTestHelpers.WaitUntil(() => !SummaryPanel.IsOpen, "화면 가운데를 클릭해 그동안 화면이 닫힘");
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "그동안 화면을 닫은 뒤 흐름이 끝남");

            Assert.AreEqual(DayAfterOneAwayDay, Cycle.Day, "자리를 비운 하루가 넘어가지 않았다");
            Assert.IsTrue(Player.enabled, "그동안 화면을 닫았는데 입력이 잠긴 채다");
        }

        // Village 의 시작 지점에 고양이를 두고, 빈 밭과 시작 물품의 가방과 받은 재화로 저장을 심어 불러온다 (배속 1).
        private IEnumerator SeedInVillage(int coins)
        {
            return LoadGameWithEconomy(
                false,
                VillageRegionId,
                new Vector2Int(StartCellX, StartCellY),
                PlayModeTestHelpers.FarmJson(NothingHarvested),
                null,
                PlayModeTestHelpers.EconomyJson(coins));
        }

        // 가게 창의 판 (UI_Shop/Content/Window). 창이 닫혀 있어도 찾는다.
        private RectTransform FindShopWindow()
        {
            string path = ShopContentName + "/" + ShopWindowName;
            Transform window = Shop.transform.Find(path);
            Assert.IsNotNull(window, ShopName + " 아래에 없다: " + path);
            return (RectTransform)window;
        }

        // 가게 창의 Close 버튼. 피벗은 가운데라 그 화면 좌표가 버튼의 중심이다.
        private Transform FindCloseButton()
        {
            Transform button = FindShopWindow().Find(CloseButtonName);
            Assert.IsNotNull(button, ShopWindowName + " 아래에 버튼이 없다: " + CloseButtonName);
            return button;
        }

        // 가게 창의 그 줄의 Buy 버튼. 피벗은 가운데라 그 화면 좌표가 버튼의 중심이다.
        private Transform FindBuyButton(int row)
        {
            Transform button = ShopRow(row).Find(BuyButtonName);
            Assert.IsNotNull(
                button, "줄 " + row.ToString(CultureInfo.InvariantCulture) + " 아래에 버튼이 없다: " + BuyButtonName);
            return button;
        }

        // 펼친 핫바의 칸. 칸은 펼친 판에만 보이므로 먼저 펼친다 (M10c S5). 칸의 피벗은 가운데라 그 화면 좌표가 칸의 중심이다.
        private Transform ExpandedSlot(int index)
        {
            ExpandHotbar();
            return HotbarSlot(index);
        }

        private void OnShopBuyRequested(ShopBuyRequested message)
        {
            _buyRequestCount++;
        }

        private static void AssertAt(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, PositionTolerance, "x 좌표");
            Assert.AreEqual(expected.y, actual.y, PositionTolerance, "y 좌표");
        }
    }
}
