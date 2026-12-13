using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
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
        private const string SlotNamePrefix = "Slot";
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
        public IEnumerator Touch_OnHotbarSlot_SelectsSlotAndDoesNotMovePlayer()
        {
            yield return LoadGame();
            Vector3 startPosition = Player.transform.position;
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 새 게임은 고른 칸이 없다");

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfUi(FindSlot(HoeSlotIndex)));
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
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(FindSlot(DragSlotIndex));

            // 흙 위에 손가락을 대고, 핫바의 다른 칸으로 끌어가서 뗀다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, TouchPhase.Began, soilPoint);
            yield return null;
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
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(FindSlot(DragSlotIndex));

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
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(FindSlot(DragSlotIndex));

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
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(FindSlot(DragSlotIndex));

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
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(FindSlot(DragSlotIndex));

            // 고양이가 서 있는 칸에 손가락을 얹어 둔다 (그 칸으로의 이동이라 제자리다).
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Began, restingPoint);
            yield return null;
            yield return null;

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
        public IEnumerator Touch_TwoFingersInOneFrameSoilThenHotbar_TillsAndSelects()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            yield return LoadBesideSoilWithHoe();
            Vector2 soilPoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, soil);
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(FindSlot(DragSlotIndex));

            // 두 손가락이 같은 프레임에 닿는다: 먼저 흙, 이어서 핫바의 칸.
            // 한 프레임의 탭은 닿은 순서대로 전부 처리한다. 뒤에 온 칸의 터치가 앞의 월드 탭을 지우지 않는다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Began, soilPoint);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Began, slotPoint);

            yield return PlayModeTestHelpers.WaitUntil(
                () => Farm.TryGetPlot(FarmRegionId, soil, out _), "같은 프레임에 칸보다 먼저 닿은 손가락의 흙이 갈림");

            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Ended, soilPoint);
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Ended, slotPoint);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.SelectedIndex == DragSlotIndex, "칸을 누른 손가락을 그 칸에서 떼면 골라짐");

            Assert.AreEqual(1, Farm.PlotCount, "갈린 칸은 흙을 누른 손가락의 것 하나다");
            Assert.AreEqual(
                new Vector2Int(BesideSoilCellX, BesideSoilCellY), PlayerCell, "닿는 흙은 걷지 않고 그 자리에서 간다");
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

        // 핫바의 칸. 칸의 피벗은 가운데라 그 화면 좌표가 칸의 중심이다.
        private Transform FindSlot(int index)
        {
            string slotName = SlotNamePrefix + index.ToString(CultureInfo.InvariantCulture);
            Transform slot = Hotbar.transform.Find(slotName);
            Assert.IsNotNull(slot, "핫바 아래에 칸이 없다: " + slotName);
            return slot;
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
