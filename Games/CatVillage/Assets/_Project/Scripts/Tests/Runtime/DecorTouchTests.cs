using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 터치스크린으로 집 꾸미기의 실제 입력 경로를 확인한다: 손가락으로 빈 바닥을 누르면 놓이고, 놓인 가구를 누르면 거둬지고,
    /// 한 프레임에 두 손가락이 두 칸을 누르면 둘 다 놓인다. 진열대와 작업대의 칸을 누르면 걸어가 가구 창이 뜨고, 창의 버튼은 손가락 한 번에 한 번 눌리고,
    /// 창이 떠 있는 동안에는 그 밑의 핫바가 눌리지 않는다. 포인터 기기는 테스트마다 터치스크린 하나만 둔다.
    /// </summary>
    public sealed class DecorTouchTests : SceneTestBase
    {
        private const string TouchscreenDeviceName = "TestTouchscreen";

        // 함께 닿는 두 손가락의 터치 id. 서로 달라야 한다.
        private const int FirstFingerId = 1;
        private const int SecondFingerId = 2;

        private const int BaseLevel = 0;

        private const string VillageRegionId = "Village";
        private const string ShopTitle = "Furniture";
        private const string CraftTitle = "Craft";

        // 가게의 둘째 줄 (Table).
        private const int TableRow = 1;
        private const int TouchShopCoins = 500;

        // 손가락을 뗀 뒤 결과가 없음을 볼 때 넘기는 프레임 수. 떼는 이벤트는 다음 프레임에 처리된다.
        private const int SettleFrames = 3;

        // 테스트가 누르는 핫바의 첫 칸.
        private const int FirstHotbarSlot = 0;

        // 고양이가 선 칸과, 그 칸에 닿는 양옆의 빈 바닥.
        private readonly Vector2Int _center = new Vector2Int(3, 3);
        private readonly Vector2Int _rightOfCenter = new Vector2Int(4, 3);
        private readonly Vector2Int _leftOfCenter = new Vector2Int(2, 3);

        // 마을의 진열대(막힌 칸), 그 앞에 서는 칸, 거기서 두 칸 아래의 길.
        private readonly Vector2Int _stall = new Vector2Int(7, 17);
        private readonly Vector2Int _besideStall = new Vector2Int(7, 16);
        private readonly Vector2Int _road = new Vector2Int(7, 14);

        // 집의 문 앞(FromFarm), 작업대(막힌 칸), 작업대 앞에 서는 칸.
        private readonly Vector2Int _entry = new Vector2Int(4, 1);
        private readonly Vector2Int _craftTable = new Vector2Int(2, 6);
        private readonly Vector2Int _tableFront = new Vector2Int(2, 5);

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
        public IEnumerator Finger_OnOpenCell_WithFurnitureSelected_Places()
        {
            yield return LoadHomeWith(ChairBag(1));
            SelectItem(PlayModeTestHelpers.ChairItemId);

            // M10d S4b (C): 오른쪽 칸을 보고, 화면의 동작 버튼을 손가락으로 누른다 (시스템마다 하나, 끝에서 끝까지).
            Assert.IsTrue(FaceCell(_rightOfCenter), "빈 바닥이 동작 버튼의 대상이 되는 자리가 없다");
            yield return TouchActionButton();
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 1, "화면의 동작 버튼을 손가락으로 눌러 빈 바닥에 가구가 놓임");

            AssertPiece(_rightOfCenter, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓은 가구가 가방에 남았다");
            Assert.AreEqual(_center, PlayerCell, "닿는 칸인데 걸었다");
        }

        // S5 에서 지움: 월드 칸을 손가락으로 누르는 길이다. 새 조작은 동작 버튼 하나다 (시스템마다 하나가 남는다). 대신하는 시험: 같은 파일의 Finger_OnOpenCell_WithFurnitureSelected_Places. (M10d 분류표 C).
        [UnityTest]
        public IEnumerator Finger_OnPiece_PicksUp()
        {
            yield return LoadHomeWith(
                PlayModeTestHelpers.StarterBagJson(),
                PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, _rightOfCenter.x, _rightOfCenter.y));
            AssertPiece(_rightOfCenter, PlayModeTestHelpers.ChairItemId);

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _rightOfCenter));
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 0, "손가락으로 누른 가구가 거둬짐");

            AssertNoPiece(_rightOfCenter);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "거둔 가구가 가방에 들지 않았다");
        }

        // S5 에서 지움: 월드 칸을 손가락으로 누르는 길이다. 새 조작은 동작 버튼 하나다 (시스템마다 하나가 남는다). 대신하는 시험: 같은 파일의 Finger_OnOpenCell_WithFurnitureSelected_Places. (M10d 분류표 C).
        [UnityTest]
        public IEnumerator Finger_OnStallCell_WalksAndOpensFurnitureShop()
        {
            yield return LoadWild(false, VillageRegionId, _road, SeededDay, SeededMinute, null);
            Time.timeScale = FastTimeScale;
            StandAt(_road);
            Region region = World.CurrentRegion;
            Assert.AreEqual(VillageRegionId, region.Id, "전제: 마을에서 시작한다");
            Assert.IsFalse(FurnitureWindow.IsOpen, "전제: 가구 창이 닫혀 있다");

            // 그 칸의 화면 좌표에 탭을 받는 UI 가 있으면 손가락이 월드에 닿지 않아 창이 뜨지 않는다.
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, PlayModeTestHelpers.ScreenPointOfCell(region, _stall));
            yield return PlayModeTestHelpers.WaitUntil(() => FurnitureWindow.IsOpen, "진열대의 칸을 터치해 걸어가 가구 창이 뜸");

            Assert.AreEqual(ShopTitle, FurnitureWindow.TitleText, "진열대에서 연 창의 제목");
            Assert.IsTrue(Cycle.IsBusy, "가구 창이 떴는데 흐름이 잠기지 않았다");
            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(_besideStall, PlayerCell, "진열대 바로 아래의 칸에 서야 한다");

            // 테스트가 연 창은 버튼으로 닫고 끝낸다.
            yield return CloseFurniture();
        }

        // S5 에서 지움: 월드 칸을 손가락으로 누르는 길이다. 새 조작은 동작 버튼 하나다 (시스템마다 하나가 남는다). 대신하는 시험: 같은 파일의 Finger_OnOpenCell_WithFurnitureSelected_Places. (M10d 분류표 C).
        [UnityTest]
        public IEnumerator Finger_OnCraftTableCell_WalksAndOpensCraft()
        {
            yield return LoadHome(false, _entry, null);
            Time.timeScale = FastTimeScale;
            StandAt(_entry);
            Region region = World.CurrentRegion;
            Assert.IsFalse(FurnitureWindow.IsOpen, "전제: 가구 창이 닫혀 있다");

            yield return PlayModeTestHelpers.TouchAt(_touchscreen, PlayModeTestHelpers.ScreenPointOfCell(region, _craftTable));
            yield return PlayModeTestHelpers.WaitUntil(() => FurnitureWindow.IsOpen, "작업대의 칸을 터치해 걸어가 가구 창이 뜸");

            Assert.AreEqual(CraftTitle, FurnitureWindow.TitleText, "작업대에서 연 창의 제목");
            Assert.IsTrue(Cycle.IsBusy, "가구 창이 떴는데 흐름이 잠기지 않았다");
            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(_tableFront, PlayerCell, "작업대 바로 아래의 칸에 서야 한다");

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Finger_OnOrderButton_Buys()
        {
            yield return LoadStall(PlayModeTestHelpers.StarterBagJson(), TouchShopCoins);
            yield return OpenFurnitureShop();

            // 창이 켜진 프레임에는 아직 그려지지 않아 레이캐스트에 잡히지 않을 수 있다. 한 프레임 넘긴 뒤 누른다.
            yield return null;

            yield return PlayModeTestHelpers.TouchAt(_touchscreen, PlayModeTestHelpers.ScreenPointOfUi(OrderButton(TableRow)));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.CountOf(PlayModeTestHelpers.TableItemId) == 1, "둘째 줄의 버튼을 터치해 탁자 하나를 삼");

            // 손가락 한 번에 한 번만 산다. 뗀 뒤에 프레임이 지나도 더 사지 않는다.
            yield return WaitFrames(SettleFrames);
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.TableItemId), "손가락 한 번에 두 번 샀다");
            Assert.AreEqual(TouchShopCoins - PlayModeTestHelpers.TablePrice, Economy.Coins, "탁자의 값만큼 줄지 않았다");
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "옆 줄의 버튼이 눌렸다");
            Assert.IsTrue(FurnitureWindow.IsOpen, "버튼을 눌렀는데 가구 창이 닫혔다");
            Assert.IsTrue(Notice.IsVisible, "구매의 안내가 뜨지 않았다");
            Assert.AreEqual(BoughtText, Notice.Text);

            yield return CloseFurniture();
        }

        [UnityTest]
        public IEnumerator Finger_OnHotbarWhileOpen_DoesNotSelectAndSelectsAfterClose()
        {
            yield return LoadStall(null, TouchShopCoins);
            yield return OpenFurnitureShop();
            yield return null;
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 고른 칸이 없다");
            string[] snapshot = SnapshotBag();

            // 핫바의 칸은 창의 밖이고 가림막의 밑이다. 핫바에는 잠금이 없어 가림막이 막아야 한다. 칸은 펼친 판에만 있다.
            ExpandHotbar();
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(FirstHotbarSlot));
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, slotPoint);
            yield return WaitFrames(SettleFrames);

            AssertBagUnchanged(snapshot, "가구 창이 떠 있는데 핫바의 칸이 골라졌다");
            Assert.IsTrue(FurnitureWindow.IsOpen, "핫바를 눌렀는데 가구 창이 닫혔다");

            yield return CloseFurniture();

            // 같은 좌표가 정말 핫바의 칸이다. 창을 닫으면 그 터치가 칸을 고른다 (앞의 단언이 빈 단언이 아니다).
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, slotPoint);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.SelectedIndex == FirstHotbarSlot, "창을 닫은 뒤 같은 좌표의 터치가 핫바의 첫 칸을 고름");
        }

        // S5 에서 지움: 월드 칸을 손가락으로 누르는 길이다. 새 조작은 동작 버튼 하나다 (시스템마다 하나가 남는다). 대신하는 시험: 같은 파일의 Finger_OnOpenCell_WithFurnitureSelected_Places. (M10d 분류표 C).
        [UnityTest]
        public IEnumerator TwoFingers_InOneFrameOnTwoOpenCells_PlaceBoth()
        {
            yield return LoadHomeWith(ChairBag(2));
            SelectItem(PlayModeTestHelpers.ChairItemId);
            Vector2 rightPoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _rightOfCenter);
            Vector2 leftPoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _leftOfCenter);

            // 두 손가락이 같은 프레임에 닿고, 그 뒤에 둘 다 뗀다. 한 프레임의 탭은 닿은 순서대로 전부 처리한다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Began, rightPoint);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Began, leftPoint);
            yield return null;
            yield return null;
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Ended, rightPoint);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Ended, leftPoint);
            yield return PlayModeTestHelpers.WaitUntil(() => Decor.PieceCount == 2, "한 프레임의 두 손가락이 둘 다 놓음");

            AssertPiece(_rightOfCenter, PlayModeTestHelpers.ChairItemId);
            AssertPiece(_leftOfCenter, PlayModeTestHelpers.ChairItemId);
            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.ChairItemId), "놓은 가구가 가방에 남았다");
            Assert.AreEqual(_center, PlayerCell, "닿는 칸인데 걸었다");
        }

        // 집의 가운데에서 시작한다. 시간은 흐른다 (입력은 프레임마다 처리된다). 조각은 처음 단계의 "decor" 섹션으로 심는다.
        private IEnumerator LoadHomeWith(string inventoryJson, params string[] pieceJsons)
        {
            yield return LoadHome(
                false,
                _center,
                inventoryJson,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(BaseLevel, pieceJsons));
            Assert.AreEqual(_center, PlayerCell, "전제: 고양이가 집의 가운데에 있다");
        }

        // 마을의 진열대 앞에서 [정지] 로 시작한다 (창은 버스의 요청으로 연다). inventoryJson 이 null 이면 진짜 시작 가방이다.
        private IEnumerator LoadStall(string inventoryJson, int coins)
        {
            yield return LoadWild(
                true,
                VillageRegionId,
                _besideStall,
                SeededDay,
                SeededMinute,
                inventoryJson,
                "economy",
                PlayModeTestHelpers.EconomyJson(coins));
            Assert.AreEqual(_besideStall, PlayerCell, "전제: 고양이가 진열대 앞에 있다");
        }

        // 가구 창의 그 줄의 버튼. 피벗은 가운데라 그 화면 좌표가 버튼의 중심이다.
        private Transform OrderButton(int row)
        {
            Transform button = FurnitureRow(row).Find(OrderButtonName);
            Assert.IsTrue(button != null, "줄 아래에 버튼이 없다: " + OrderButtonName);
            return button;
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        // 시작 물품 뒤의 칸에 의자 묶음을 든 가방. 고른 칸은 없다.
        private static string ChairBag(int count)
        {
            return PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.ChairItemId, count));
        }
    }
}
