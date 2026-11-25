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

        // Farm 의 흙 (3, 7) 과, 그 흙에 닿는 풀밭 (2, 6).
        private const int SoilCellX = 3;
        private const int SoilCellY = 7;
        private const int BesideSoilCellX = 2;
        private const int BesideSoilCellY = 6;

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

        private static void AssertAt(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, PositionTolerance, "x 좌표");
            Assert.AreEqual(expected.y, actual.y, PositionTolerance, "y 좌표");
        }
    }
}
