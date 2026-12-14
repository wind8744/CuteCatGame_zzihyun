using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 마우스로 핫바와 밭의 실제 입력 경로(포인터 누름 -> UI 판정 -> 칸 버튼 또는 월드 탭 -> 밭일)를 검증한다.
    /// 화면 좌표는 누르기 직전에 구한다. 포인터 기기는 테스트마다 하나만 둔다 (기기가 둘인 구성을 보는 테스트 하나만 예외다).
    /// </summary>
    public sealed class FarmInputTests : SceneTestBase
    {
        private const string VillageRegionId = "Village";
        private const string FarmRegionId = "Farm";
        private const string HoeItemId = "Hoe";
        private const string MouseDeviceName = "TestMouse";
        private const string TouchscreenDeviceName = "TestTouchscreen";

        // 새 게임의 가방에서 호미가 든 칸.
        private const int HoeSlotIndex = 0;

        // 눌러 보는 칸 (물뿌리개).
        private const int ClickedSlotIndex = 1;

        // 이 두 칸의 가운데가 칸 사이의 틈이다. 틈에는 판만 있다.
        private const int GapLeftSlotIndex = 3;
        private const int GapRightSlotIndex = 4;

        // 심는 밭의 수확 수 (빈 밭).
        private const int NothingHarvested = 0;

        // Farm 의 흙 (5, 10) 과, 그 흙에 닿는 풀밭 (4, 9).
        private const int SoilCellX = 5;
        private const int SoilCellY = 10;
        private const int BesideSoilCellX = 4;
        private const int BesideSoilCellY = 9;

        // Village 의 흙 (16, 4) 과, 그 흙까지 가는 길(길찾기의 정해진 순서)에서 처음으로 흙에 닿는 칸 (15, 3).
        private const int VillageSoilCellX = 16;
        private const int VillageSoilCellY = 4;
        private const int VillageStandCellX = 15;
        private const int VillageStandCellY = 3;

        // 두 칸의 중심 사이에서 틈이 놓인 자리 (한가운데).
        private const float GapMidpoint = 0.5f;

        private const float PositionTolerance = 0.01f;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초). 배속 1 에서도 고양이가 한 칸 넘게 걷는 시간이다.
        private const float NothingHappensSeconds = 0.3f;

        private Mouse _mouse;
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

        [UnityTest]
        public IEnumerator Click_OnHotbarSlot_SelectsSlotAndDoesNotMovePlayer()
        {
            yield return LoadGame();
            Vector3 startPosition = Player.transform.position;
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 새 게임은 고른 칸이 없다");

            yield return PlayModeTestHelpers.ClickAt(
                _mouse, PlayModeTestHelpers.ScreenPointOfUi(ExpandedSlot(ClickedSlotIndex)));
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.SelectedIndex == ClickedSlotIndex, "클릭한 칸이 골라짐");

            // 같은 클릭이 월드로도 새면 고양이가 화면 아래쪽으로 걷기 시작한다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(Player.enabled, "입력이 잠겨 있으면 핫바가 탭을 막았는지 알 수 없다");
            Assert.AreEqual(ClickedSlotIndex, Bag.SelectedIndex, "클릭 한 번에 칸이 한 번만 눌려야 한다");
            Assert.IsTrue(Hotbar.IsSelected(ClickedSlotIndex), "핫바에 선택 표시가 없다");
            Assert.IsFalse(Mover.IsMoving, "핫바 칸을 클릭했는데 고양이가 걷는다");
            AssertAt(startPosition, Player.transform.position);
        }

        [UnityTest]
        public IEnumerator Click_OnHotbarGap_SelectsNeighborAndDoesNotMovePlayer()
        {
            yield return LoadGame();
            Vector3 startPosition = Player.transform.position;

            // 이웃한 두 칸의 가운데. M10c R1 부터 칸의 누르는 영역(44 pt)이 칸 사이 틈을 덮어 이웃 칸 하나가 골라진다. 월드로는 새지 않는다.
            Vector2 left = PlayModeTestHelpers.ScreenPointOfUi(ExpandedSlot(GapLeftSlotIndex));
            Vector2 right = PlayModeTestHelpers.ScreenPointOfUi(ExpandedSlot(GapRightSlotIndex));
            Vector2 gap = Vector2.Lerp(left, right, GapMidpoint);

            yield return PlayModeTestHelpers.ClickAt(_mouse, gap);
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(Player.enabled, "입력이 잠겨 있으면 핫바가 탭을 막았는지 알 수 없다");
            Assert.That(Bag.SelectedIndex, Is.EqualTo(GapLeftSlotIndex).Or.EqualTo(GapRightSlotIndex), "칸 사이의 틈이 이웃 칸을 고르지 않았다");
            Assert.IsFalse(Mover.IsMoving, "칸 사이의 틈을 클릭했는데 고양이가 걷는다");
            AssertAt(startPosition, Player.transform.position);
        }

        // S5 에서 지움: 월드 칸을 마우스로 누르는 길이다. 새 조작은 동작 버튼이다. 대신하는 시험: FarmingTests, RepeatHoldTests. (M10d 분류표 C).
        [UnityTest]
        public IEnumerator Click_OnSoilWithHoeSelected_WalksIntoReachAndTills()
        {
            var soil = new Vector2Int(VillageSoilCellX, VillageSoilCellY);
            yield return LoadGame();
            Time.timeScale = FastTimeScale;
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "전제: 새 게임은 Village 에서 시작한다");

            TapSlot(HoeSlotIndex);
            Assert.AreEqual(HoeSlotIndex, Bag.SelectedIndex, "전제: 호미가 골라졌다");
            Assert.AreEqual(HoeItemId, Bag.GetItemId(HoeSlotIndex), "전제: 칸 0 에 호미가 있다");

            yield return PlayModeTestHelpers.ClickAt(
                _mouse, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, soil));

            // 걷기의 시작이 아니라 결과(흙이 갈림)로 기다린다. 밭일은 닿는 칸에 도착한 순간에 일어난다.
            yield return PlayModeTestHelpers.WaitUntil(
                () => Farm.TryGetPlot(VillageRegionId, soil, out _), "걸어가서 Village 의 흙을 갊");

            Assert.IsFalse(Mover.IsMoving, "밭일을 한 뒤에도 걷고 있다");
            Assert.AreEqual(
                new Vector2Int(VillageStandCellX, VillageStandCellY), PlayerCell, "흙에 처음 닿는 칸에 서야 한다 (흙 위가 아니다)");
        }

        // S5 에서 지움: 월드 칸을 마우스로 누르는 길이다. 새 조작은 동작 버튼이다. 대신하는 시험: FarmingTests, RepeatHoldTests. (M10d 분류표 C).
        [UnityTest]
        public IEnumerator Click_OnSoilInReach_TillsWithoutMoving()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            var besideSoil = new Vector2Int(BesideSoilCellX, BesideSoilCellY);
            yield return LoadGameWithFarm(
                false, FarmRegionId, besideSoil, PlayModeTestHelpers.FarmJson(NothingHarvested), null);
            Assert.AreEqual(besideSoil, PlayerCell, "전제: 고양이가 흙에 닿는 칸에 있다");
            Vector3 startPosition = Player.transform.position;
            SelectItem(HoeItemId);

            yield return PlayModeTestHelpers.ClickAt(
                _mouse, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, soil));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Farm.TryGetPlot(FarmRegionId, soil, out _), "닿는 흙을 클릭해 갊");

            // 버튼을 떼는 것은 탭이 아니다. 떼기가 탭으로 받아들여지면 갈린 흙 위로 걸어 올라간다. 떼기가 처리될 시간을 준다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsFalse(Mover.IsMoving, "닿는 흙을 클릭했는데 고양이가 걷는다");
            Assert.AreEqual(besideSoil, PlayerCell, "닿는 흙은 걷지 않고 그 자리에서 간다");
            AssertAt(startPosition, Player.transform.position);
        }

        // S5 에서 지움: 월드 칸을 마우스로 누르는 길이다. 새 조작은 동작 버튼이다. 대신하는 시험: FarmingTests, RepeatHoldTests. (M10d 분류표 C).
        [UnityTest]
        public IEnumerator Click_OnSoilAfterTouchOnHotbar_TillsAtClickedCell()
        {
            var soil = new Vector2Int(SoilCellX, SoilCellY);
            var besideSoil = new Vector2Int(BesideSoilCellX, BesideSoilCellY);
            yield return LoadGameWithFarm(
                false, FarmRegionId, besideSoil, PlayModeTestHelpers.FarmJson(NothingHarvested), null);

            // 포인터 기기가 둘인 구성 (터치스크린과 마우스, 또는 태블릿의 손가락과 펜)을 일부러 만든다.
            // 탭의 좌표는 탭한 기기에서 읽는다. 다른 기기가 마지막으로 닿았던 자리가 섞이면 안 된다.
            Touchscreen touchscreen = InputSystem.AddDevice<Touchscreen>(TouchscreenDeviceName);
            try
            {
                // 손가락으로 화면 오른쪽 끝의 빈 칸을 눌렀다 뗀다. 터치스크린에 그 좌표가 남는다.
                Transform lastSlot = ExpandedSlot(PlayModeTestHelpers.BagSlotCount - 1);
                yield return PlayModeTestHelpers.TouchAt(touchscreen, PlayModeTestHelpers.ScreenPointOfUi(lastSlot));
                yield return PlayModeTestHelpers.WaitUntil(
                    () => Bag.SelectedIndex == PlayModeTestHelpers.BagSlotCount - 1, "손가락으로 누른 마지막 칸이 골라짐");
                SelectItem(HoeItemId);

                // 마우스로 닿는 흙을 클릭한다. 마우스가 가리킨 그 칸이 갈린다.
                yield return PlayModeTestHelpers.ClickAt(
                    _mouse, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, soil));
                yield return PlayModeTestHelpers.WaitUntil(
                    () => Farm.TryGetPlot(FarmRegionId, soil, out _), "손가락이 닿았던 자리가 아니라 마우스로 클릭한 흙이 갈림");

                Assert.AreEqual(1, Farm.PlotCount, "갈린 칸은 클릭한 흙 하나다");
                Assert.AreEqual(besideSoil, PlayerCell, "닿는 흙은 걷지 않고 그 자리에서 간다");
            }
            finally
            {
                InputSystem.RemoveDevice(touchscreen);
            }
        }

        [UnityTest]
        public IEnumerator Click_OnHotbarWhileSleepConfirmOpen_DoesNotSelect()
        {
            yield return LoadGame();

            RequestSleep(false);
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "잠자기 확인 패널이 뜸");

            // 패널이 켜진 프레임에는 아직 그려지지 않아 레이캐스트에 잡히지 않을 수 있다. 한 프레임 넘긴 뒤 누른다.
            yield return null;

            yield return PlayModeTestHelpers.ClickAt(
                _mouse, PlayModeTestHelpers.ScreenPointOfUi(ExpandedSlot(ClickedSlotIndex)));
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            // 패널이 핫바 위에 그려져 탭을 가로챈다. 잠금 코드는 없다.
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "확인 패널이 떠 있는데 핫바 칸이 골라졌다");
            Assert.IsTrue(SleepConfirm.IsOpen, "핫바 자리를 클릭했는데 확인 패널이 닫혔다");

            // 테스트가 연 패널은 버튼으로 닫고 끝낸다.
            PlayModeTestHelpers.Click(SleepConfirm, SecondaryButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !SleepConfirm.IsOpen, "No 를 눌러 패널이 닫힘");
        }

        // 펼친 핫바의 칸. 칸은 펼친 판에만 보이므로 먼저 펼친다 (M10c S5). 칸의 피벗은 가운데라 그 화면 좌표가 칸의 중심이다.
        private Transform ExpandedSlot(int index)
        {
            ExpandHotbar();
            return HotbarSlot(index);
        }

        private static void AssertAt(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, PositionTolerance, "x 좌표");
            Assert.AreEqual(expected.y, actual.y, PositionTolerance, "y 좌표");
        }
    }
}
