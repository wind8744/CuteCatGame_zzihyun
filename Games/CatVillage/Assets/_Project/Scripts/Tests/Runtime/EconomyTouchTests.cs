using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 터치스크린으로 가게 창의 실제 입력 경로를 검증한다. 버튼은 손가락을 뗀 순간에 눌린다.
    /// 포인터 기기는 테스트마다 터치스크린 하나만 둔다. 둘 다 배속 1 이다.
    /// </summary>
    public sealed class EconomyTouchTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string TouchscreenDeviceName = "TestTouchscreen";

        // 가게 창의 첫 줄 (CatnipSeeds, 값 10).
        private const int CatnipSeedsRow = 0;
        private const int CatnipSeedsBuyPrice = 10;

        // 새 게임의 가방에 든 씨앗의 수, 빈 밭의 수확 수.
        private const int StarterSeedCount = 6;
        private const int NothingHarvested = 0;

        // 첫 줄을 여러 번 살 수 있는 재화.
        private const int PlentyOfCoins = 100;

        // Village 의 시작 지점 (5, 3).
        private const int StartCellX = 5;
        private const int StartCellY = 3;

        private const float PositionTolerance = 0.01f;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초). 배속 1 에서도 고양이가 한 칸 넘게 걷는 시간이다.
        private const float NothingHappensSeconds = 0.3f;

        private Touchscreen _touchscreen;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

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

            _touchscreen = InputSystem.AddDevice<Touchscreen>(TouchscreenDeviceName);
        }

        [TearDown]
        public void TearDown()
        {
            if (_touchscreen != null)
            {
                InputSystem.RemoveDevice(_touchscreen);
                _touchscreen = null;
            }

            InputSettings settings = InputSystem.settings;
            settings.backgroundBehavior = _previousBackgroundBehavior;
            settings.editorInputBehaviorInPlayMode = _previousEditorBehavior;
        }

        [UnityTest]
        public IEnumerator Touch_OnBuyButton_BuysExactlyOneSeed()
        {
            yield return LoadGameWithEconomy(
                false,
                VillageRegionId,
                new Vector2Int(StartCellX, StartCellY),
                PlayModeTestHelpers.FarmJson(NothingHarvested),
                null,
                PlayModeTestHelpers.EconomyJson(PlentyOfCoins));
            Assert.AreEqual(StarterSeedCount, Bag.CountOf(CatnipSeedsItemId), "전제: 씨앗은 시작 물품 그대로다");

            yield return OpenShop();
            Assert.IsTrue(Shop.IsRowBuyable(CatnipSeedsRow), "전제: 재화가 넉넉해 첫 줄의 Buy 가 켜져 있다");

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfUi(FindBuyButton(CatnipSeedsRow)));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.CountOf(CatnipSeedsItemId) == StarterSeedCount + 1, "터치한 줄의 씨앗을 하나 삼");

            // 댈 때와 뗄 때 한 번씩, 또는 대고 있는 프레임마다 사면 그 사이에 더 늘어난다. 떼기가 처리될 시간을 준다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(StarterSeedCount + 1, Bag.CountOf(CatnipSeedsItemId), "터치 한 번에 하나만 사야 한다");
            Assert.AreEqual(PlentyOfCoins - CatnipSeedsBuyPrice, Economy.Coins, "터치 한 번에 한 번의 값만 내야 한다");

            // 테스트가 연 창은 버튼으로 닫고 끝낸다.
            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator Touch_OnCloseButton_ClosesShopAndDoesNotMovePlayer()
        {
            yield return LoadGame();
            Vector3 startPosition = Player.transform.position;

            yield return OpenShop();

            yield return PlayModeTestHelpers.TouchAt(_touchscreen, PlayModeTestHelpers.ScreenPointOfUi(FindCloseButton()));
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 를 터치해 가게 흐름이 끝남");
            Assert.IsFalse(Shop.IsOpen, "Close 를 터치했는데 가게 창이 열려 있다");

            // Close 를 누른 터치가 월드로도 새면 입력이 풀린 고양이가 그 자리로 걷기 시작한다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(Player.enabled, "가게 창을 닫았는데 입력이 잠긴 채다");
            Assert.IsFalse(Mover.IsMoving, "Close 를 누른 터치가 월드로 새어 고양이가 걷는다");
            AssertAt(startPosition, Player.transform.position);
        }

        // 가게 창의 Close 버튼. 피벗은 가운데라 그 화면 좌표가 버튼의 중심이다.
        private Transform FindCloseButton()
        {
            string path = ShopContentName + "/" + ShopWindowName + "/" + CloseButtonName;
            Transform button = Shop.transform.Find(path);
            Assert.IsNotNull(button, ShopName + " 아래에 버튼이 없다: " + path);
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

        private static void AssertAt(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, PositionTolerance, "x 좌표");
            Assert.AreEqual(expected.y, actual.y, PositionTolerance, "y 좌표");
        }
    }
}
