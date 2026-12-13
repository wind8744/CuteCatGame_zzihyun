using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Data;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 터치스크린으로 핫바와 밭의 실제 입력 경로를 검증한다. 월드의 행동은 손가락을 댄 순간에, 핫바의 칸 선택은 뗀 순간에 일어난다.
    /// 포인터 기기는 테스트마다 터치스크린 하나만 둔다.
    /// </summary>
    public sealed class FarmTouchTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string HoeItemId = "Hoe";
        private const string TouchscreenDeviceName = "TestTouchscreen";

        // 새 게임의 가방에서 호미가 든 칸. 손가락으로 눌러 보는 칸이기도 하다.
        private const int HoeSlotIndex = 0;

        // 손가락을 끌어다 놓거나 끌기 시작하는 칸. 호미의 칸과 다른 칸이어야 선택이 옮겨 갔는지 알 수 있다.
        private const int DragSlotIndex = 3;

        // 심는 밭의 수확 수 (빈 밭).
        private const int NothingHarvested = 0;

        // Farm 의 흙 (5, 10) 과, 그 흙에 닿는 풀밭 (4, 9).
        private const int SoilCellX = 5;
        private const int SoilCellY = 10;
        private const int BesideSoilCellX = 4;
        private const int BesideSoilCellY = 9;

        // 함께 닿아 있는 두 손가락의 터치 id. 서로 달라야 한다.
        private const int FirstFingerId = 1;
        private const int SecondFingerId = 2;

        // 얹어 둔 손가락이 움직이는 거리 (화면 픽셀).
        private const float FingerJitterPixels = 1f;

        private const float PositionTolerance = 0.01f;

        // 밭 끌기 (M10c S3): 한 번에 끄는 흙 줄의 칸 수, 심는 씨앗과 다 자란 작물.
        private const int DragRowLength = 5;
        private const int ThreeSeeds = 3;
        private const int NoSelection = -1;
        private const string CatnipSeedsItemId = "CatnipSeeds";
        private const string CatnipCropId = "Catnip";
        private const string CarrotCropId = "Carrot";
        private const int CatnipDays = 2;
        private const int CarrotDays = 3;

        // 핫바 칸 아래의 월드가 흙이 되게 서는 칸. 흙의 윗줄 (7, 12) 바로 위다.
        private const int UnderUiCatCellX = 7;
        private const int UnderUiCatCellY = 13;

        private const string DragMarksFileName = "m10c-farm-drag-marks.png";

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초). 배속 1 에서도 고양이가 한 칸 넘게 걷는 시간이다.
        private const float NothingHappensSeconds = 0.3f;

        // 지도 밖의 한 점 (월드 단위). 이 탭은 거절된다.
        private const float RejectedTapDistance = 50f;

        // 흙은 6칸 × 3줄이다 (Farm 지도). 세 줄을 뱀 모양으로 한 번에 끌면 18칸이다.
        private const int SoilColumns = 6;
        private const int SoilRows = 3;
        private const int WholeSoilCells = SoilColumns * SoilRows;

        // 끌기를 멈춘 채로 고양이가 일하는 동안 지켜볼 갈린 칸 수 (둘째 줄까지 걸어간다).
        private const int CellsToWatchWhileHeld = SoilColumns + 2;

        // 흙에 닿지 않는 길 칸 (Farm 지도의 길). 여기서 끌면 첫 칸까지 걸어가야 한다.
        private const int FarFromFirstCellOffset = 3;

        // 카메라 위치 비교와 화면 좌표 비교의 오차.
        private const float CameraTolerance = 0.0001f;
        private const float ScreenPixelTolerance = 1f;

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
        public IEnumerator Touch_OnHotbarSlot_SelectsSlotAndDoesNotMovePlayer()
        {
            yield return LoadGame();
            Vector3 startPosition = Player.transform.position;
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 새 게임은 고른 칸이 없다");

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfUi(ExpandedSlot(HoeSlotIndex)));
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.SelectedIndex == HoeSlotIndex, "터치한 칸이 골라짐");

            // 같은 터치가 월드로도 새면 고양이가 화면 아래쪽으로 걷기 시작한다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(Player.enabled, "입력이 잠겨 있으면 핫바가 탭을 막았는지 알 수 없다");
            Assert.AreEqual(HoeSlotIndex, Bag.SelectedIndex, "터치 한 번에 칸이 한 번만 눌려야 한다");
            Assert.IsTrue(Hotbar.IsSelected(HoeSlotIndex), "핫바에 선택 표시가 없다");
            Assert.IsFalse(Mover.IsMoving, "핫바 칸을 터치했는데 고양이가 걷는다");
            AssertAt(startPosition, Player.transform.position);
        }

        [UnityTest]
        public IEnumerator Touch_OnSoilInReachWithHoe_Tills()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            yield return LoadBesideSoilWithHoe();

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, soil));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Farm.TryGetPlot(FarmRegionId, soil, out _), "닿는 흙을 터치해 갊");

            Assert.IsFalse(Mover.IsMoving, "닿는 흙을 터치했는데 고양이가 걷는다");
            Assert.AreEqual(
                new Vector2Int(BesideSoilCellX, BesideSoilCellY), PlayerCell, "닿는 흙은 걷지 않고 그 자리에서 간다");
        }

        [UnityTest]
        public IEnumerator Touch_PressedOnSoilReleasedOnHotbar_TillsAndDoesNotSelect()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            yield return LoadBesideSoilWithHoe();
            Vector2 soilPoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, soil);

            // 흙 위에 손가락을 대고, 핫바의 다른 칸으로 끌어가서 뗀다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Began, soilPoint);
            yield return null;

            // 흙을 누른 순간 판은 접힌다 (M10c S5). 칸 위에서 떼는 경우를 만들려고 그 뒤에 펼친다.
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(ExpandedSlot(DragSlotIndex));
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Moved, slotPoint);
            yield return null;
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Ended, slotPoint);

            // 월드의 행동은 누를 때 일어난다.
            yield return PlayModeTestHelpers.WaitUntil(
                () => Farm.TryGetPlot(FarmRegionId, soil, out _), "손가락을 댄 흙이 갈림");

            // 칸 선택은 그 칸을 누르고 그 칸에서 뗄 때만 일어난다. 떼는 이벤트가 처리될 시간을 준다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(HoeSlotIndex, Bag.SelectedIndex, "월드를 누른 손가락을 칸 위에서 뗐는데 선택이 바뀌었다");
            Assert.AreEqual(1, Farm.PlotCount, "갈린 칸은 손가락을 댄 흙 하나다");

            // 떼는 것은 월드의 탭이 아니다. 뗀 자리 아래의 칸으로 걷지 않는다.
            Assert.IsFalse(Mover.IsMoving, "손가락을 뗐는데 고양이가 걷는다");
            Assert.AreEqual(
                new Vector2Int(BesideSoilCellX, BesideSoilCellY), PlayerCell, "닿는 흙은 걷지 않고 그 자리에서 간다");
        }

        [UnityTest]
        public IEnumerator Touch_PressedOnHotbarReleasedOnSoil_DoesNeither()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            yield return LoadBesideSoilWithHoe();
            Vector3 startPosition = Player.transform.position;
            Vector2 soilPoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, soil);
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(ExpandedSlot(DragSlotIndex));

            // 핫바의 칸 위에 손가락을 대고, 흙으로 끌어가서 뗀다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Began, slotPoint);
            yield return null;
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Moved, soilPoint);
            yield return null;
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Ended, soilPoint);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(Player.enabled, "입력이 잠겨 있으면 핫바가 탭을 막았는지 알 수 없다");
            Assert.AreEqual(0, Farm.PlotCount, "칸을 누른 손가락을 흙 위에서 뗐는데 밭이 갈렸다");
            Assert.AreEqual(HoeSlotIndex, Bag.SelectedIndex, "칸을 누른 손가락을 다른 곳에서 뗐는데 선택이 바뀌었다");
            Assert.IsFalse(Mover.IsMoving, "칸을 누른 손가락을 흙 위에서 뗐는데 고양이가 걷는다");
            AssertAt(startPosition, Player.transform.position);
        }

        [UnityTest]
        public IEnumerator Touch_SecondFingerOnSoilWhileFirstHoldsHotbar_TillsThenSelects()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            yield return LoadBesideSoilWithHoe();
            Vector2 soilPoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, soil);
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(ExpandedSlot(DragSlotIndex));

            // 두 엄지로 번갈아 누를 때 겹치는 순간: 첫 손가락이 핫바의 칸에 닿아 있는 채로 다른 손가락이 흙을 누른다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Began, slotPoint);
            yield return null;
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Began, soilPoint);

            // 월드의 탭은 손가락마다 받는다. 먼저 닿은 손가락이 떨어지기를 기다리지 않는다.
            yield return PlayModeTestHelpers.WaitUntil(
                () => Farm.TryGetPlot(FarmRegionId, soil, out _), "첫 손가락이 닿아 있는 동안 둘째 손가락으로 누른 흙이 갈림");

            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Ended, soilPoint);
            yield return null;
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Ended, slotPoint);

            // 칸을 누른 손가락은 그 칸에서 떼면 평소처럼 고른다.
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.SelectedIndex == DragSlotIndex, "칸을 누르고 있던 손가락을 그 칸에서 떼면 골라짐");

            Assert.AreEqual(1, Farm.PlotCount, "갈린 칸은 둘째 손가락이 누른 흙 하나다");
            Assert.IsFalse(Mover.IsMoving, "닿는 흙을 눌렀는데 고양이가 걷는다");
            Assert.AreEqual(
                new Vector2Int(BesideSoilCellX, BesideSoilCellY), PlayerCell, "닿는 흙은 걷지 않고 그 자리에서 간다");
        }

        [UnityTest]
        public IEnumerator Touch_SecondFingerOnSoilWhileFirstRestsOnWorld_Tills()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            var besideSoil = new Vector2Int(BesideSoilCellX, BesideSoilCellY);
            yield return LoadBesideSoilWithHoe();
            Vector2 soilPoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, soil);
            Vector2 restingPoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, besideSoil);

            // 화면에 얹어 둔 손가락: 고양이가 서 있는 풀밭을 누른 채 떼지 않는다 (그 칸으로의 이동이라 제자리다).
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Began, restingPoint);
            yield return null;
            yield return null;
            Assert.AreEqual(0, Farm.PlotCount, "전제: 풀밭을 누른 것으로는 밭이 갈리지 않는다");

            // 얹어 둔 손가락이 있어도 다른 손가락의 탭이 먹힌다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Began, soilPoint);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Farm.TryGetPlot(FarmRegionId, soil, out _), "손가락 하나를 얹어 둔 채 다른 손가락으로 누른 흙이 갈림");

            // 떼는 것은 탭이 아니다. 갈린 흙 위에서 뗀 것이 탭으로 받아들여지면 고양이가 그 흙으로 걸어 올라간다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Ended, restingPoint);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Ended, soilPoint);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(1, Farm.PlotCount, "갈린 칸은 둘째 손가락이 누른 흙 하나다");
            Assert.AreEqual(HoeSlotIndex, Bag.SelectedIndex, "핫바를 누르지 않았는데 선택이 바뀌었다");
            Assert.IsFalse(Mover.IsMoving, "손가락을 뗀 것으로 고양이가 걷는다");
            Assert.AreEqual(besideSoil, PlayerCell, "손가락을 뗀 것으로 고양이가 자리를 옮겼다");
        }

        [UnityTest]
        public IEnumerator Touch_SecondFingerOnSoilWhileFirstMovesOnHotbar_Tills()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            yield return LoadBesideSoilWithHoe();
            Vector2 soilPoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, soil);
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(ExpandedSlot(DragSlotIndex));

            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Began, slotPoint);
            yield return null;

            // 기기에서 얹어 둔 손가락은 거의 매 프레임 조금씩 움직인다. 둘째 손가락이 흙에 닿는 프레임에
            // 첫 손가락의 움직임이 뒤따라 와도, UI 위인지는 흙을 누른 손가락의 자리로 판정해야 한다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Began, soilPoint);
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Moved, slotPoint + FingerJitter());

            yield return PlayModeTestHelpers.WaitUntil(
                () => Farm.TryGetPlot(FarmRegionId, soil, out _), "칸 위의 손가락이 움직이는 프레임에 다른 손가락으로 누른 흙이 갈림");

            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Ended, soilPoint);
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Ended, slotPoint + FingerJitter());
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(1, Farm.PlotCount, "갈린 칸은 둘째 손가락이 누른 흙 하나다");
            Assert.AreEqual(
                new Vector2Int(BesideSoilCellX, BesideSoilCellY), PlayerCell, "닿는 흙은 걷지 않고 그 자리에서 간다");
        }

        [UnityTest]
        public IEnumerator Touch_SecondFingerOnHotbarWhileFirstMovesOnWorld_DoesNotWalk()
        {
            var besideSoil = new Vector2Int(BesideSoilCellX, BesideSoilCellY);
            yield return LoadBesideSoilWithHoe();
            Vector3 startPosition = Player.transform.position;
            Vector2 restingPoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, besideSoil);

            // 고양이가 서 있는 칸에 손가락을 얹어 둔다 (그 칸으로의 이동이라 제자리다).
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Began, restingPoint);
            yield return null;
            yield return null;

            // 월드를 누른 순간에는 판이 접힌다 (M10c S5). 첫 손가락이 얹힌 뒤에 펼친다.
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(ExpandedSlot(DragSlotIndex));

            // 둘째 손가락이 핫바의 칸에 닿는 프레임에 첫 손가락(월드 위)의 움직임이 뒤따라 온다.
            // 칸을 누른 손가락은 월드의 탭이 아니다. 칸 아래의 땅으로 걸어가지 않는다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Began, slotPoint);
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Moved, restingPoint + FingerJitter());
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(Player.enabled, "입력이 잠겨 있으면 핫바가 탭을 막았는지 알 수 없다");
            Assert.IsFalse(Mover.IsMoving, "핫바의 칸을 눌렀는데 고양이가 걷는다");
            AssertAt(startPosition, Player.transform.position);
            Assert.AreEqual(0, Farm.PlotCount, "핫바의 칸을 눌렀는데 밭이 갈렸다");

            // 칸을 누른 손가락을 그 칸에서 떼면 평소처럼 고른다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Ended, slotPoint);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.SelectedIndex == DragSlotIndex, "칸을 누른 손가락을 그 칸에서 떼면 골라짐");
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Ended, restingPoint + FingerJitter());
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            AssertAt(startPosition, Player.transform.position);
        }

        [UnityTest]
        public IEnumerator Touch_TwoFingersInOneFrameSoilThenHotbar_TillsAndExpands()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            yield return LoadBesideSoilWithHoe();
            Vector2 soilPoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, soil);

            // 접힌 핫바(M10c S5)에서 늘 보이는 것은 지금 든 칸이다. 펼친 판은 같은 프레임의 흙 누름(바깥 누름)에 접힌다.
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(HotbarToggle());

            // 두 손가락이 같은 프레임에 닿는다: 먼저 흙, 이어서 핫바.
            // 한 프레임의 탭은 닿은 순서대로 전부 처리한다. 뒤에 온 핫바의 터치가 앞의 월드 탭을 지우지 않는다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Began, soilPoint);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Began, slotPoint);

            yield return PlayModeTestHelpers.WaitUntil(
                () => Farm.TryGetPlot(FarmRegionId, soil, out _), "같은 프레임에 칸보다 먼저 닿은 손가락의 흙이 갈림");

            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Ended, soilPoint);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Ended, slotPoint);
            yield return PlayModeTestHelpers.WaitUntil(() => Hotbar.IsExpanded, "핫바를 누른 손가락을 그 자리에서 떼면 펼쳐짐");

            Assert.AreEqual(1, Farm.PlotCount, "갈린 칸은 흙을 누른 손가락의 것 하나다");
            Assert.AreEqual(
                new Vector2Int(BesideSoilCellX, BesideSoilCellY), PlayerCell, "닿는 흙은 걷지 않고 그 자리에서 간다");
        }

        [UnityTest]
        public IEnumerator Drag_FromBareSoilWithHoe_TillsFiveCellsInOneDrag()
        {
            yield return LoadBesideSoilWithHoe();
            Vector2Int[] row = SoilRow(DragRowLength);

            yield return DragAcross(row, false);

            // 손가락이 아직 닿아 있는 동안 예약에 발자국이 찍힌다 (첫 칸은 이미 갈렸다).
            FarmQueueMarks marks = FindMarks();
            Assert.Greater(marks.VisibleCount, 1, "끄는 동안 예약 칸에 발자국이 둘 이상 없다");

            // 다음 차례의 발자국이 나머지보다 크고 진하다 (M10c R2).
            SpriteRenderer next = marks.GetMark(0);
            SpriteRenderer rest = marks.GetMark(1);
            Assert.Greater(next.transform.localScale.x, rest.transform.localScale.x, "다음 차례의 발자국이 더 크지 않다");
            Assert.Greater(next.color.a, rest.color.a, "다음 차례의 발자국이 더 진하지 않다");
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Ended, LastPoint(row));

            yield return PlayModeTestHelpers.WaitUntil(() => Farm.PlotCount == row.Length, "끈 다섯 칸이 모두 갈림 (손을 떼도 끝까지)");
            yield return PlayModeTestHelpers.WaitUntil(() => marks.VisibleCount == 0, "다 하면 발자국이 사라짐");
            foreach (Vector2Int cell in row)
            {
                Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, cell, out _), "갈리지 않은 칸: " + cell);
            }
        }

        [UnityTest]
        public IEnumerator Drag_ThreeSeedsOverFiveTilledCells_PlantsOnlyThree()
        {
            Vector2Int[] row = SoilRow(DragRowLength);
            var plots = new string[row.Length];
            for (int i = 0; i < row.Length; i++)
            {
                plots[i] = PlayModeTestHelpers.PlotJson(FarmRegionId, row[i].x, row[i].y, string.Empty, 0, 0);
            }

            yield return LoadGameWithFarm(
                false, FarmRegionId, new Vector2Int(BesideSoilCellX, BesideSoilCellY),
                PlayModeTestHelpers.FarmJson(NothingHarvested, plots),
                PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, ThreeSeeds)));
            Assert.AreEqual(CatnipSeedsItemId, Bag.SelectedItem.Id, "전제: 씨앗 세 개를 골랐다");

            yield return DragAcross(row, true);

            yield return PlayModeTestHelpers.WaitUntil(() => CountPlanted(row) == ThreeSeeds, "씨앗 수만큼 심음");
            yield return PlayModeTestHelpers.WaitUntil(() => !FarmQueueIsBusy(), "예약이 끝남");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(ThreeSeeds, CountPlanted(row), "든 씨앗보다 많이 심지 않는다");
            for (int i = 0; i < ThreeSeeds; i++)
            {
                Assert.IsTrue(IsPlanted(row[i]), "끈 순서의 앞 칸부터 심는다: " + row[i]);
            }

            Assert.AreEqual(0, Bag.CountOf(CatnipSeedsItemId), "씨앗을 다 썼다");
        }

        [UnityTest]
        public IEnumerator Drag_BagFillsMidway_ClearsReservations()
        {
            // 첫 칸은 캣닢, 나머지는 당근이 다 자랐다. 빈 칸이 하나뿐인 가방은 캣닢을 받고 나면 당근을 받을 곳이 없다.
            Vector2Int[] row = SoilRow(DragRowLength);
            var plots = new string[row.Length];
            for (int i = 0; i < row.Length; i++)
            {
                plots[i] = i == 0
                    ? PlayModeTestHelpers.PlotJson(FarmRegionId, row[i].x, row[i].y, CatnipCropId, CatnipDays, 0)
                    : PlayModeTestHelpers.PlotJson(FarmRegionId, row[i].x, row[i].y, CarrotCropId, CarrotDays, 0);
            }

            var bag = new string[PlayModeTestHelpers.BagSlotCount];
            bag[0] = PlayModeTestHelpers.SlotJson(string.Empty, 0);
            for (int i = 1; i < bag.Length; i++)
            {
                bag[i] = PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.RodItemId, 1);
            }

            yield return LoadGameWithFarm(
                false, FarmRegionId, new Vector2Int(BesideSoilCellX, BesideSoilCellY),
                PlayModeTestHelpers.FarmJson(NothingHarvested, plots), PlayModeTestHelpers.InventoryJson(NoSelection, bag));

            yield return DragAcross(row, true);

            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.CountOf(CatnipCropId) > 0, "첫 칸의 캣닢을 거둠");
            yield return PlayModeTestHelpers.WaitUntil(() => !FarmQueueIsBusy(), "가방이 차서 예약이 비워짐");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(0, FindMarks().VisibleCount, "예약을 비우면 발자국도 지운다");
            for (int i = 1; i < row.Length; i++)
            {
                Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, row[i], out FarmPlot plot) && Farm.IsMature(plot), "거두지 못한 당근은 그대로다: " + row[i]);
            }

            Assert.IsFalse(Mover.IsMoving, "비운 예약으로 걷지 않는다");
        }

        [UnityTest]
        public IEnumerator Drag_StartedOffSoil_WalksAndDoesNotFarm()
        {
            yield return LoadBesideSoilWithHoe();
            Vector2Int[] row = SoilRow(DragRowLength);

            // 풀밭(고양이 왼쪽)에서 누르고 흙 줄 위로 끈다. 시작 칸이 끌기가 무엇인지 정한다: 누르고 걷기다.
            var path = new Vector2Int[row.Length + 1];
            path[0] = new Vector2Int(BesideSoilCellX - 1, BesideSoilCellY);
            row.CopyTo(path, 1);
            yield return DragAcross(path, true);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(0, Farm.PlotCount, "밭 밖에서 시작한 끌기가 밭을 갈았다");
            Assert.AreNotEqual(new Vector2Int(BesideSoilCellX, BesideSoilCellY), PlayerCell, "밭 밖에서 시작한 끌기는 걷기다");
            Assert.AreEqual(0, FindMarks().VisibleCount);
        }

        [UnityTest]
        public IEnumerator Drag_OverCellsInOtherStates_KeepsFirstActionOnly()
        {
            // 줄: 맨흙(첫 칸), 갈린 빈 흙, 심고 마른 흙, 맨흙, 맨흙. 첫 칸이 갈기라 갈기가 되는 칸만 한다.
            Vector2Int[] row = SoilRow(DragRowLength);
            yield return LoadGameWithFarm(
                false, FarmRegionId, new Vector2Int(BesideSoilCellX, BesideSoilCellY),
                PlayModeTestHelpers.FarmJson(
                    NothingHarvested,
                    PlayModeTestHelpers.PlotJson(FarmRegionId, row[1].x, row[1].y, string.Empty, 0, 0),
                    PlayModeTestHelpers.PlotJson(FarmRegionId, row[2].x, row[2].y, CatnipCropId, 0, 0)),
                null);
            SelectItem(HoeItemId);

            yield return DragAcross(row, true);
            yield return PlayModeTestHelpers.WaitUntil(() => Farm.PlotCount == row.Length, "맨흙 세 칸이 갈림");
            yield return PlayModeTestHelpers.WaitUntil(() => !FarmQueueIsBusy(), "예약이 끝남");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, row[1], out FarmPlot empty) && !empty.HasCrop, "갈린 빈 흙은 그대로다");
            Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, row[2], out FarmPlot planted) && !planted.IsWatered, "심은 칸에 물을 주지 않는다 (첫 동작은 갈기)");
        }

        [UnityTest]
        public IEnumerator Drag_FingerOverHotbar_AddsNoCells()
        {
            // 핫바 칸 아래의 월드가 맨흙이 되게 고양이를 세운다. 흙의 첫 칸은 고양이 바로 아래다.
            yield return LoadGameWithFarm(
                false, FarmRegionId, new Vector2Int(UnderUiCatCellX, UnderUiCatCellY),
                PlayModeTestHelpers.FarmJson(NothingHarvested), null);
            SelectItem(HoeItemId);
            var first = new Vector2Int(UnderUiCatCellX, UnderUiCatCellY - 1);

            // 아래가 맨흙인 핫바 칸을 고른다. 손가락이 그 칸 위에 있지 않았다면 첫 칸에서 그 흙까지 지나간 칸이 예약됐을 것이다.
            Vector2 slotPoint = default;
            Vector2Int underSlot = default;
            bool found = false;
            for (int i = 0; i < Bag.SlotCount && !found; i++)
            {
                slotPoint = PlayModeTestHelpers.ScreenPointOfUi(ExpandedSlot(i));
                underSlot = World.CurrentRegion.WorldToCell(Camera.main.ScreenToWorldPoint(
                    new Vector3(slotPoint.x, slotPoint.y, -Camera.main.transform.position.z)));
                found = underSlot != first && Farm.GetAction(underSlot) == FarmAction.Till;
            }

            Assert.IsTrue(found, "전제: 아래가 맨흙인 핫바 칸이 있다 (마지막으로 본 칸 아래: " + underSlot + ")");

            // 월드를 누르면 펼친 판이 접힌다 (M10c S5). 끌기가 시작된 뒤에 판을 다시 펼쳐, 손가락이 판 위를 지나는 경우를 만든다.
            Hotbar.Collapse();
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Began, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, first));
            yield return null;
            ExpandHotbar();
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Moved, slotPoint);
            yield return null;
            yield return null;
            Assert.AreEqual(0, FindMarks().VisibleCount, "UI 위의 손가락이 칸을 더했다");
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Ended, slotPoint);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(1, Farm.PlotCount, "갈린 칸은 누른 첫 칸 하나다");
            Assert.IsTrue(Farm.TryGetPlot(FarmRegionId, first, out _));
        }

        [UnityTest]
        public IEnumerator Drag_NewTapWhileReserved_ClearsReservations()
        {
            yield return LoadBesideSoilWithHoe();
            Vector2Int[] row = SoilRow(DragRowLength);
            yield return DragAcross(row, true);
            Assert.IsTrue(FarmQueueIsBusy(), "전제: 예약이 남아 있다");

            // 풀밭을 새로 탭한다.
            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen,
                PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, new Vector2Int(BesideSoilCellX - 1, BesideSoilCellY)));
            yield return PlayModeTestHelpers.WaitUntil(() => !FarmQueueIsBusy(), "새 탭이 예약을 비움");
            int plots = Farm.PlotCount;
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds * 2f);

            Assert.AreEqual(plots, Farm.PlotCount, "비운 예약의 칸을 계속 갈았다");
            Assert.Less(plots, row.Length, "새 탭 전에 다 갈아 버리면 비우기를 볼 수 없다");
            Assert.AreEqual(0, FindMarks().VisibleCount);
        }

        [UnityTest]
        public IEnumerator Drag_WholeSoilInThreeRows_QueuesEighteenAndHoldsCamera()
        {
            yield return LoadBesideSoilWithHoe();
            Vector2Int[] snake = SoilSnake();
            Assert.AreEqual(WholeSoilCells, snake.Length, "전제: 흙 전체를 지난다");

            // 끄는 동안은 시간을 세워 둔다: 첫 칸(닿는 칸)은 누른 순간 갈리고 나머지 17칸이 예약에 든다.
            Time.timeScale = 0f;
            CameraFollow follow = Camera.main.GetComponent<CameraFollow>();
            Vector3 cameraAtPress = Camera.main.transform.position;
            yield return DragAcross(snake, false);

            FarmQueueMarks marks = FindMarks();
            Assert.AreEqual(1, Farm.PlotCount, "누른 첫 칸만 바로 갈린다");
            Assert.AreEqual(WholeSoilCells - 1, marks.VisibleCount, "한 번의 끌기로 나머지 칸이 다 예약에 들어야 한다");
            Assert.IsTrue(follow.IsHeld, "손가락을 대고 끄는 동안 카메라가 멈춰 있지 않다");
            AssertCameraAt(cameraAtPress, "끄는 동안 카메라가 움직였다");

            // 손가락을 뗀 채로 두고 고양이가 일하게 한다. 고양이가 둘째 줄까지 걸어가도 카메라는 그대로다.
            Time.timeScale = FastTimeScale;
            yield return PlayModeTestHelpers.WaitUntil(() =>
            {
                AssertCameraAt(cameraAtPress, "손가락이 닿아 있는 동안 카메라가 움직였다");
                return Farm.PlotCount >= CellsToWatchWhileHeld;
            }, "손가락을 댄 채로 고양이가 둘째 줄까지 감");

            // 떼면 다시 따라간다. 예약은 끝까지 간다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Ended, LastPoint(snake));
            yield return null;
            yield return null;
            Assert.IsFalse(follow.IsHeld, "손가락을 뗐는데 카메라가 멈춰 있다");
            yield return PlayModeTestHelpers.WaitUntil(() => Farm.PlotCount == WholeSoilCells, "18칸이 모두 갈림");
            yield return PlayModeTestHelpers.WaitUntil(() => marks.VisibleCount == 0, "다 하면 발자국이 사라짐");
        }

        [UnityTest]
        public IEnumerator Camera_BesideSoil_ShowsWholeSoilBetweenHudBands()
        {
            yield return LoadBesideSoilWithHoe();
            yield return null;

            // 흙에 가까이 서면 흙 전체가 위 HUD 띠 아래, 아래 띠 위에 들어오고 고양이도 화면 안이다 (M10c R1).
            GameSettings settings = PlayModeTestHelpers.FindLoadedAsset<GameSettings>();
            Camera camera = Camera.main;
            Region region = World.CurrentRegion;
            Vector2Int[] snake = SoilSnake();
            Vector3 half = (region.CellToWorld(snake[0] + Vector2Int.one) - region.CellToWorld(snake[0])) * 0.5f;
            half.z = 0f;
            float top = float.MinValue;
            float bottom = float.MaxValue;
            float left = float.MaxValue;
            float right = float.MinValue;
            foreach (Vector2Int cell in snake)
            {
                Vector3 center = region.CellToWorld(cell);
                Vector3 high = camera.WorldToScreenPoint(center + half);
                Vector3 low = camera.WorldToScreenPoint(center - half);
                top = Mathf.Max(top, high.y);
                right = Mathf.Max(right, high.x);
                bottom = Mathf.Min(bottom, low.y);
                left = Mathf.Min(left, low.x);
            }

            Assert.LessOrEqual(top, Screen.height * (1f - settings.CameraTopInset) + ScreenPixelTolerance, "흙의 윗변이 위 HUD 띠 밑에 숨는다");
            Assert.GreaterOrEqual(bottom, Screen.height * settings.CameraBottomInset - ScreenPixelTolerance, "흙의 아랫변이 아래 띠 밑에 숨는다");
            Assert.GreaterOrEqual(left, -ScreenPixelTolerance, "흙의 왼쪽이 화면 밖이다");
            Assert.LessOrEqual(right, Screen.width + ScreenPixelTolerance, "흙의 오른쪽이 화면 밖이다");
            Vector3 cat = camera.WorldToScreenPoint(Player.transform.position);
            Assert.IsTrue(cat.x > 0f && cat.x < Screen.width && cat.y > 0f && cat.y < Screen.height, "고양이가 화면 밖이다");
        }

        [UnityTest]
        public IEnumerator Drag_FirstCellOutOfReach_MarksFirstCellToo()
        {
            yield return LoadBesideSoilWithHoe();
            Time.timeScale = 0f;
            Vector2Int[] row = SoilRow(SoilColumns);
            var far = new Vector2Int[row.Length - FarFromFirstCellOffset];
            System.Array.Copy(row, FarFromFirstCellOffset, far, 0, far.Length);

            yield return DragAcross(far, false);

            // 첫 칸은 걸어가야 닿는다. 걸어가는 동안 그 칸에도 발자국이 있어야 끈 칸이 다 보인다 (M10c R1).
            Assert.AreEqual(0, Farm.PlotCount, "전제: 닿지 않는 첫 칸이 바로 갈렸다");
            Assert.AreEqual(far.Length, FindMarks().VisibleCount, "첫 칸을 포함해 끈 칸마다 발자국이 있어야 한다");
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Ended, LastPoint(far));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Tap_RejectedWhileReserved_KeepsReservations()
        {
            yield return LoadBesideSoilWithHoe();
            Time.timeScale = 0f;
            Vector2Int[] row = SoilRow(DragRowLength);
            yield return DragAcross(row, true);
            Assert.AreEqual(row.Length - 1, FindMarks().VisibleCount, "전제: 첫 칸 뒤의 칸이 예약에 있다");

            // 지도 밖의 탭은 거절된다. 거절된 탭은 예약을 지우지 않는다 (M10c R1).
            Assert.IsFalse(Player.RequestTapAt(new Vector3(-RejectedTapDistance, -RejectedTapDistance, 0f)), "전제: 지도 밖의 탭이 받아들여졌다");
            Assert.AreEqual(row.Length - 1, FindMarks().VisibleCount, "거절된 탭이 예약을 지웠다");

            Time.timeScale = FastTimeScale;
            yield return PlayModeTestHelpers.WaitUntil(() => Farm.PlotCount == row.Length, "남은 예약대로 다 갈림");
        }

        [UnityTest]
        public IEnumerator TapSelf_WhileReserved_ClearsReservationsOnly()
        {
            yield return LoadBesideSoilWithHoe();
            Time.timeScale = 0f;
            Vector2Int[] row = SoilRow(DragRowLength);
            yield return DragAcross(row, true);
            Assert.AreEqual(row.Length - 1, FindMarks().VisibleCount, "전제: 첫 칸 뒤의 칸이 예약에 있다");

            // 고양이 자신을 탭하면 예약만 지운다 (M10c R1). 그 밖의 일(먹기 등)은 하지 않는다.
            Assert.IsTrue(TapSelf(), "고양이를 탭한 것이 거절됐다");
            yield return null;
            Assert.AreEqual(0, FindMarks().VisibleCount, "고양이를 탭했는데 예약이 남았다");
            Time.timeScale = FastTimeScale;
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(1, Farm.PlotCount, "지운 예약의 칸을 갈았다");
            Assert.AreEqual(new Vector2Int(BesideSoilCellX, BesideSoilCellY), PlayerCell, "예약을 지웠는데 걸었다");
        }

        [UnityTest]
        public IEnumerator Drag_SeedsOverBareSoil_TillsAndPlantsUpToSeedCount()
        {
            yield return LoadGameWithFarm(
                false, FarmRegionId, new Vector2Int(BesideSoilCellX, BesideSoilCellY),
                PlayModeTestHelpers.FarmJson(NothingHarvested),
                PlayModeTestHelpers.InventoryJson(0, PlayModeTestHelpers.SlotJson(CatnipSeedsItemId, ThreeSeeds)));
            Assert.AreEqual(CatnipSeedsItemId, Bag.SelectedItem.Id, "전제: 씨앗 세 개를 골랐다");
            Vector2Int[] row = SoilRow(DragRowLength);
            Time.timeScale = FastTimeScale;

            // 씨앗을 든 채 맨흙을 끌면 칸마다 갈고 바로 심는다 (M10c R1). 예약은 씨앗 수까지다.
            yield return DragAcross(row, true);

            yield return PlayModeTestHelpers.WaitUntil(() => CountPlanted(row) == ThreeSeeds, "씨앗 수만큼 갈고 심음");
            yield return PlayModeTestHelpers.WaitUntil(() => !FarmQueueIsBusy(), "예약이 끝남");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            for (int i = 0; i < ThreeSeeds; i++)
            {
                Assert.IsTrue(IsPlanted(row[i]), "끈 순서의 앞 칸부터 갈고 심는다: " + row[i]);
            }

            Assert.AreEqual(ThreeSeeds, Farm.PlotCount, "씨앗이 없는 칸까지 갈았다");
            Assert.AreEqual(0, Bag.CountOf(CatnipSeedsItemId), "씨앗을 다 썼다");
        }

        [UnityTest]
        public IEnumerator Capture_DragReservationPaws_SavesWhenRequested()
        {
            string directory = System.Environment.GetEnvironmentVariable(PlayModeTestHelpers.CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(PlayModeTestHelpers.CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            System.IO.Directory.CreateDirectory(directory);

            // [정지] 로 불러와 고양이가 예약을 시작하기 전의 화면을 찍는다. 첫 칸은 탭이 바로 간다.
            yield return LoadGameWithFarm(
                true, FarmRegionId, new Vector2Int(BesideSoilCellX, BesideSoilCellY),
                PlayModeTestHelpers.FarmJson(NothingHarvested), null);
            SelectItem(HoeItemId);

            // 아랫줄을 오른쪽으로 끌고, 위로 꺾어 왼쪽으로 돌아온다. 발자국이 끈 방향을 보는지 본다.
            Vector2Int[] path =
            {
                new Vector2Int(SoilCellX, SoilCellY),
                new Vector2Int(SoilCellX + 1, SoilCellY),
                new Vector2Int(SoilCellX + 2, SoilCellY),
                new Vector2Int(SoilCellX + 3, SoilCellY),
                new Vector2Int(SoilCellX + 3, SoilCellY + 1),
                new Vector2Int(SoilCellX + 2, SoilCellY + 1),
            };
            yield return DragAcross(path, false);
            Assert.AreEqual(path.Length - 1, FindMarks().VisibleCount, "첫 칸 뒤의 다섯 칸에 발자국이 찍혀야 한다");

            PlayModeTestHelpers.Capture(System.IO.Path.Combine(directory, DragMarksFileName), true);
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Ended, LastPoint(path));
            yield return null;
        }

        // 빈 밭의 Farm 에서 흙에 닿는 칸에 서고 호미를 고른다.
        private IEnumerator LoadBesideSoilWithHoe()
        {
            var besideSoil = new Vector2Int(BesideSoilCellX, BesideSoilCellY);
            yield return LoadGameWithFarm(
                false, FarmRegionId, besideSoil, PlayModeTestHelpers.FarmJson(NothingHarvested), null);
            Assert.AreEqual(besideSoil, PlayerCell, "전제: 고양이가 흙에 닿는 칸에 있다");
            SelectItem(HoeItemId);
            Assert.AreEqual(HoeSlotIndex, Bag.SelectedIndex, "전제: 호미는 칸 0 에 있다");
        }

        // 흙의 아랫줄 (5, 10) 부터 오른쪽으로 count 칸.
        private static Vector2Int[] SoilRow(int count)
        {
            var row = new Vector2Int[count];
            for (int i = 0; i < count; i++)
            {
                row[i] = new Vector2Int(SoilCellX + i, SoilCellY);
            }

            return row;
        }

        // 첫 칸에 손가락을 대고 한 프레임에 한 칸씩 끈다. 칸의 화면 좌표는 움직이기 직전에 구한다 (카메라가 고양이를 따라간다).
        private IEnumerator DragAcross(Vector2Int[] cells, bool release)
        {
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Began, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, cells[0]));
            yield return null;
            for (int i = 1; i < cells.Length; i++)
            {
                PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Moved, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, cells[i]));
                yield return null;
            }

            yield return null;
            if (release)
            {
                PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Ended, LastPoint(cells));
                yield return null;
            }
        }

        // 흙 전체를 아랫줄은 오른쪽, 가운데 줄은 왼쪽, 윗줄은 오른쪽으로 잇는다 (손가락이 떨어지지 않는 한 번의 끌기).
        private static Vector2Int[] SoilSnake()
        {
            var cells = new Vector2Int[WholeSoilCells];
            for (int row = 0; row < SoilRows; row++)
            {
                for (int column = 0; column < SoilColumns; column++)
                {
                    int x = row % 2 == 0 ? column : SoilColumns - 1 - column;
                    cells[row * SoilColumns + column] = new Vector2Int(SoilCellX + x, SoilCellY + row);
                }
            }

            return cells;
        }

        private static void AssertCameraAt(Vector3 expected, string message)
        {
            Vector3 actual = Camera.main.transform.position;
            Assert.AreEqual(expected.x, actual.x, CameraTolerance, message + " (x)");
            Assert.AreEqual(expected.y, actual.y, CameraTolerance, message + " (y)");
        }

        private Vector2 LastPoint(Vector2Int[] cells)
        {
            return PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, cells[cells.Length - 1]);
        }

        private static FarmQueueMarks FindMarks()
        {
            FarmQueueMarks marks = Object.FindAnyObjectByType<FarmQueueMarks>();
            Assert.IsNotNull(marks, "Game 씬에 밭 예약 표시가 없다");
            return marks;
        }

        // 예약이 남았거나 그 칸으로 걷는 중이면 true. 발자국은 남은 예약과 같다.
        private bool FarmQueueIsBusy()
        {
            return FindMarks().VisibleCount > 0 || Mover.IsMoving;
        }

        private bool IsPlanted(Vector2Int cell)
        {
            return Farm.TryGetPlot(FarmRegionId, cell, out FarmPlot plot) && plot.HasCrop;
        }

        private int CountPlanted(Vector2Int[] cells)
        {
            int count = 0;
            foreach (Vector2Int cell in cells)
            {
                if (IsPlanted(cell))
                {
                    count++;
                }
            }

            return count;
        }

        // 펼친 핫바의 칸. 칸은 펼친 판에만 보이므로 먼저 펼친다 (M10c S5). 칸의 피벗은 가운데라 그 화면 좌표가 칸의 중심이다.
        private Transform ExpandedSlot(int index)
        {
            ExpandHotbar();
            return HotbarSlot(index);
        }

        // 얹어 둔 손가락의 작은 움직임 (화면 픽셀). 칸을 벗어나지 않고 끌기로도 판정되지 않는 크기다.
        private static Vector2 FingerJitter()
        {
            return new Vector2(FingerJitterPixels, 0f);
        }

        private static void AssertAt(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, PositionTolerance, "x 좌표");
            Assert.AreEqual(expected.y, actual.y, PositionTolerance, "y 좌표");
        }
    }
}
