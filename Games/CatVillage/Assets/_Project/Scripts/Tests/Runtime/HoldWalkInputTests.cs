using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 누르고 걷기를 실제 입력 경로(가상 마우스·터치스크린 -> 입력 액션 -> PlayerController)로 본다.
    /// 문턱(0.35초)은 실제 시간이라 머무는 시간도 실제 시간으로 기다린다. 포인터 기기는 테스트마다 하나만 둔다.
    /// </summary>
    public sealed class HoldWalkInputTests : SceneTestBase
    {
        // 걷는 것이 보이되 프레임 하나에 여러 칸을 건너뛰지 않는 배속.
        private const float HoldTimeScale = 2f;

        // 누르는 칸은 고양이에서 이만큼(칸) 떨어진 곳이다. 탭 하나로 가는 거리다.
        private const int PressDistance = 2;

        // 손가락을 그대로 두어도 고양이가 이만큼(칸) 넘게 가면 탭이 아니라 누르고 걷기다.
        private const int HoldReachCells = 5;

        // 이 방향으로 이만큼 막히지 않은 칸이 이어져야 테스트할 수 있다.
        private const int RequiredOpenCells = HoldReachCells + 2;
        private const int MaxScanCells = 12;

        // 누르고 걷기의 문턱(0.35초)보다 넉넉히 긴 실제 시간.
        private const float PastHoldSeconds = 0.8f;

        // 가게 위로 끈 손가락을 카메라를 따라 옮기는 횟수와 그 사이의 실제 시간.
        private const int DragSteps = 8;
        private const float DragStepSeconds = 0.2f;

        // "움직이지 않는다"를 볼 때 기다리는 실제 시간.
        private const float NoMoveSeconds = 0.4f;

        // 뗀 뒤 멈추는 칸은 뗄 때 선 칸에서 이 거리(칸) 안이다 (지금 향하는 칸. 떼기가 처리되는 한두 프레임을 넉넉히 본다).
        private const int StopSlackCells = 2;

        private const float ArriveTolerance = 0.01f;

        // 핫바 위에서 끄는 거리 (화면 픽셀). 끌기 문턱보다 길다.
        private const float HotbarDragPixels = 40f;
        private const int FirstHotbarSlot = 0;
        private const string HomeRegionId = "Home";
        private const string BedSideSpawnId = "BedSide";

        private static readonly Vector2Int[] s_directions =
        {
            Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down,
        };

        private Mouse _mouse;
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
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;

            if (_mouse != null)
            {
                InputSystem.RemoveDevice(_mouse);
                _mouse = null;
            }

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
        public IEnumerator Hold_MouseHeldStillOnWorld_WalksPastPressedCell()
        {
            yield return LoadWithMouse();
            Vector2Int start = PlayerCell;
            Vector2Int direction = FindOpenDirection(start);

            yield return PressMouse(PressPointToward(start, direction));

            // 손가락은 그대로다. 카메라가 고양이를 따라가므로 손가락이 가리키는 칸이 앞으로 밀려 고양이가 계속 걷는다.
            yield return PlayModeTestHelpers.WaitUntil(
                () => Chebyshev(PlayerCell, start) >= HoldReachCells, "누른 채 두면 누른 칸을 지나 계속 걷는다");

            ReleaseMouse();
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "떼면 멈춘다");
        }

        [UnityTest]
        public IEnumerator Hold_Released_StopsAtNextCellAndStays()
        {
            yield return LoadWithMouse();
            Vector2Int start = PlayerCell;
            Vector2Int direction = FindOpenDirection(start);

            yield return PressMouse(PressPointToward(start, direction));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Chebyshev(PlayerCell, start) >= HoldReachCells - 1, "누른 채 걷는다");

            Vector2Int cellAtRelease = PlayerCell;
            ReleaseMouse();
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "떼면 멈춘다");

            Vector2Int stopCell = PlayerCell;
            Assert.LessOrEqual(Chebyshev(stopCell, cellAtRelease), StopSlackCells, "뗀 뒤 다음 칸이 아니라 멀리까지 걸었다");
            AssertAtCellCenter(stopCell);

            // 뗀 손가락은 탭이 아니다. 더 걷지 않는다.
            Vector3 stopped = Player.transform.position;
            yield return PlayModeTestHelpers.WaitForRealSeconds(NoMoveSeconds);
            Assert.IsFalse(Mover.IsMoving, "뗀 뒤에 다시 걷는다");
            AssertSamePosition(stopped, Player.transform.position);
        }

        [UnityTest]
        public IEnumerator Hold_OnHotbar_DoesNotMovePlayer()
        {
            yield return LoadWithMouse();
            Vector3 startPosition = Player.transform.position;
            ExpandHotbar();
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(FirstHotbarSlot));

            yield return PressMouse(slotPoint);
            yield return PlayModeTestHelpers.WaitForRealSeconds(PastHoldSeconds);

            Assert.IsTrue(Player.enabled, "입력이 잠겨 있으면 UI 가 막았는지 알 수 없다");
            Assert.IsFalse(Mover.IsMoving, "핫바를 누른 채 두었는데 고양이가 걷는다");
            AssertSamePosition(startPosition, Player.transform.position);

            // 핫바 위에서 끌어도 걷지 않는다.
            InputSystem.QueueStateEvent(
                _mouse, new MouseState { position = slotPoint + Vector2.up * HotbarDragPixels }.WithButton(MouseButton.Left));
            yield return PlayModeTestHelpers.WaitForRealSeconds(NoMoveSeconds);

            // 칸 위로 돌아와 뗀다. 칸 밖에서 떼면 버튼이 눌린 것이 아니라 아래 단언(칸이 골라짐)이 성립하지 않는다.
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = slotPoint }.WithButton(MouseButton.Left));
            yield return null;
            yield return null;
            ReleaseMouse();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NoMoveSeconds);

            Assert.IsFalse(Mover.IsMoving, "핫바에서 시작한 누름으로 고양이가 걷는다");
            AssertSamePosition(startPosition, Player.transform.position);
            Assert.AreEqual(FirstHotbarSlot, Bag.SelectedIndex, "전제: 누른 곳이 정말 핫바의 첫 칸이다");
        }

        [UnityTest]
        public IEnumerator Hold_DraggedFromWorldOntoHotbar_DoesNotWalkUnderIt()
        {
            yield return LoadWithMouse();
            Vector3 startPosition = Player.transform.position;
            // 월드를 누른 순간 펼친 판은 접히므로 늘 보이는 접힌 칸(M10c S5)으로 끌어 둔다.
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(HotbarToggle());

            // 고양이 칸(제자리 이동)을 누르고 바로 핫바 위로 끌어 둔다. 끌기 문턱과 시간 문턱을 다 넘긴다.
            yield return PressMouse(PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, PlayerCell));
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = slotPoint }.WithButton(MouseButton.Left));
            yield return PlayModeTestHelpers.WaitForRealSeconds(PastHoldSeconds);

            Assert.IsFalse(Mover.IsMoving, "핫바 위의 손가락을 따라 그 아래 월드로 걷는다");
            AssertSamePosition(startPosition, Player.transform.position);

            ReleaseMouse();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NoMoveSeconds);
            Assert.IsFalse(Mover.IsMoving, "핫바 위에서 뗐는데 고양이가 걷는다");
            AssertSamePosition(startPosition, Player.transform.position);
        }

        [UnityTest]
        public IEnumerator Tap_QuickOnSeedShop_StillOpensShop()
        {
            yield return LoadWithMouse();
            Time.timeScale = FastTimeScale;
            SeedShop shop = World.CurrentRegion.GetComponentInChildren<SeedShop>();
            Assert.IsNotNull(shop, "시작 지역에 씨앗 가게가 없다");

            yield return PlayModeTestHelpers.ClickAt(_mouse, ScreenPointOf(shop.transform.position));
            yield return PlayModeTestHelpers.WaitUntil(() => Shop.IsOpen, "가게를 짧게 탭하면 가게 창이 뜬다");

            // 창 뒤에서 가게 옆까지 걸어온다 (M10c S2: 창은 탭한 프레임에 뜬다).
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 가게 옆에 도착함");
            Vector2Int shopCell = World.CurrentRegion.WorldToCell(shop.transform.position);
            Assert.IsTrue(TapPathPlanner.InReach(PlayerCell, shopCell, TapPathPlanner.InteractRange), "가게 옆 칸에 서지 않았다");

            yield return CloseShop();
        }

        [UnityTest]
        public IEnumerator Hold_DraggedOntoSeedShopAndReleased_DoesNotOpenShop()
        {
            yield return LoadWithMouse();
            SeedShop shop = World.CurrentRegion.GetComponentInChildren<SeedShop>();
            Assert.IsNotNull(shop, "시작 지역에 씨앗 가게가 없다");
            Vector2Int start = PlayerCell;
            Vector2Int shopCell = World.CurrentRegion.WorldToCell(shop.transform.position);

            // 가게의 반대쪽 빈 칸을 누르고 걷기가 될 때까지 둔다.
            Vector2Int away = start - Clamp(shopCell - start);
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(away), "전제: 가게 반대쪽 칸이 걸을 수 있는 칸이다");
            yield return PressMouse(PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, away));
            yield return PlayModeTestHelpers.WaitForRealSeconds(PastHoldSeconds);

            // 누른 채 가게 위로 끌고, 카메라가 움직여도 손가락이 가게 위에 있게 따라 옮기다가 뗀다.
            Vector2Int cellBeforeDrag = PlayerCell;
            for (int i = 0; i < DragSteps; i++)
            {
                InputSystem.QueueStateEvent(
                    _mouse,
                    new MouseState { position = ScreenPointOf(shop.transform.position) }.WithButton(MouseButton.Left));
                yield return PlayModeTestHelpers.WaitForRealSeconds(DragStepSeconds);
            }

            ReleaseMouse();
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "떼면 멈춘다");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NoMoveSeconds);

            Assert.IsFalse(Shop.IsOpen, "누르고 걷기를 가게 위에서 뗐는데 가게 창이 떴다");
            Assert.IsTrue(Player.enabled, "누르고 걷기로 흐름이 시작됐다");
            Assert.Less(
                Chebyshev(PlayerCell, shopCell), Chebyshev(cellBeforeDrag, shopCell), "끈 손가락을 따라 가게 쪽으로 오지 않았다");
        }

        [UnityTest]
        public IEnumerator Hold_WhenConfirmOpens_StopsAndStaysStoppedAfterClose()
        {
            yield return LoadWithMouse();
            Vector2Int start = PlayerCell;
            Vector2Int direction = FindOpenDirection(start);

            yield return PressMouse(PressPointToward(start, direction));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Chebyshev(PlayerCell, start) > PressDistance, "누른 채 걷는다");

            // 창이 뜨면 입력이 잠기고 걷기가 멈춘다.
            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");
            Assert.IsFalse(Mover.IsMoving, "창이 떴는데 고양이가 걷는다");

            // 창을 닫아도 여전히 눌린 손가락으로는 다시 걷지 않는다 (새로 눌러야 한다).
            PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "No 를 눌러 흐름이 끝남");
            Vector3 afterClose = Player.transform.position;
            yield return PlayModeTestHelpers.WaitForRealSeconds(PastHoldSeconds);

            Assert.IsTrue(Player.enabled, "창을 닫았는데 입력이 잠긴 채다");
            Assert.IsFalse(Mover.IsMoving, "창을 닫은 뒤 눌려 있던 손가락으로 고양이가 걷는다");
            AssertSamePosition(afterClose, Player.transform.position);
            ReleaseMouse();
        }

        [UnityTest]
        public IEnumerator Hold_WhenRegionChanges_DoesNotWalkInNewRegion()
        {
            yield return LoadWithMouse();
            Vector2Int start = PlayerCell;
            Vector2Int direction = FindOpenDirection(start);

            yield return PressMouse(PressPointToward(start, direction));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Chebyshev(PlayerCell, start) > PressDistance, "누른 채 걷는다");

            Assert.IsTrue(World.WarpTo(HomeRegionId, BedSideSpawnId));
            yield return null;
            Vector3 arrived = Player.transform.position;
            yield return PlayModeTestHelpers.WaitForRealSeconds(PastHoldSeconds);

            Assert.IsFalse(Mover.IsMoving, "지역이 바뀐 뒤에도 같은 손가락으로 걷는다");
            AssertSamePosition(arrived, Player.transform.position);
            ReleaseMouse();
        }

        [UnityTest]
        public IEnumerator Hold_TouchHeldStillOnWorld_WalksPastPressedCellAndStopsOnRelease()
        {
            yield return LoadGame();
            Time.timeScale = HoldTimeScale;
            _touchscreen = InputSystem.AddDevice<Touchscreen>("TestTouchscreen");
            Vector2Int start = PlayerCell;
            Vector2Int direction = FindOpenDirection(start);
            Vector2 point = PressPointToward(start, direction);

            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Began, point);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Chebyshev(PlayerCell, start) >= HoldReachCells, "손가락을 대고 두면 누른 칸을 지나 계속 걷는다");

            Vector2Int cellAtRelease = PlayerCell;
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Ended, point);
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "떼면 멈춘다");

            Assert.LessOrEqual(Chebyshev(PlayerCell, cellAtRelease), StopSlackCells, "뗀 뒤 다음 칸이 아니라 멀리까지 걸었다");
            AssertAtCellCenter(PlayerCell);
        }

        private IEnumerator LoadWithMouse()
        {
            yield return LoadGame();
            Time.timeScale = HoldTimeScale;
            _mouse = InputSystem.AddDevice<Mouse>("TestMouse");
        }

        // 포인터를 옮긴 뒤 누른다. 떼지 않는다.
        private IEnumerator PressMouse(Vector2 point)
        {
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point });
            yield return null;
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
            yield return null;
        }

        private void ReleaseMouse()
        {
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = _mouse.position.ReadValue() });
        }

        // 시작 칸에서 PressDistance 칸 떨어진, 그 방향의 칸 중심의 화면 좌표.
        private Vector2 PressPointToward(Vector2Int start, Vector2Int direction)
        {
            return PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, start + direction * PressDistance);
        }

        // 막히지 않은 칸이 가장 길게 이어진 방향. 그 길이가 RequiredOpenCells 보다 짧으면 실패한다.
        private Vector2Int FindOpenDirection(Vector2Int start)
        {
            WalkGrid grid = World.CurrentRegion.WalkGrid;
            Vector2Int best = Vector2Int.zero;
            int bestCount = -1;
            for (int d = 0; d < s_directions.Length; d++)
            {
                int count = 0;
                while (count < MaxScanCells && grid.IsWalkable(start + s_directions[d] * (count + 1)))
                {
                    count++;
                }

                if (count > bestCount)
                {
                    bestCount = count;
                    best = s_directions[d];
                }
            }

            Assert.GreaterOrEqual(bestCount, RequiredOpenCells, "전제: 시작 칸에서 곧게 걸을 수 있는 방향이 없다");
            return best;
        }

        private static Vector2 ScreenPointOf(Vector3 worldPosition)
        {
            Vector3 screenPoint = Camera.main.WorldToScreenPoint(worldPosition);
            return new Vector2(screenPoint.x, screenPoint.y);
        }

        private static Vector2Int Clamp(Vector2Int delta)
        {
            return new Vector2Int(System.Math.Sign(delta.x), System.Math.Sign(delta.y));
        }

        private static int Chebyshev(Vector2Int a, Vector2Int b)
        {
            return Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
        }

        private void AssertAtCellCenter(Vector2Int cell)
        {
            AssertSamePosition(World.CurrentRegion.CellToWorld(cell), Player.transform.position);
        }

        private static void AssertSamePosition(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, ArriveTolerance, "x 좌표");
            Assert.AreEqual(expected.y, actual.y, ArriveTolerance, "y 좌표");
        }
    }
}
