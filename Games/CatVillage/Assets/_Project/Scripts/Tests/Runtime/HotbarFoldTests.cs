using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 접는 핫바(M10c S5)를 가상 마우스의 실제 입력 경로로 본다: 지금 든 칸을 눌러 펼치고 칸을 골라 접는 탭 두 번,
    /// 바깥 누름이 접히면서 월드의 탭으로도 처리되는 것, 언제나 접힌 채 시작하는 것.
    /// </summary>
    public sealed class HotbarFoldTests : SceneTestBase
    {
        private const string MouseDeviceName = "TestMouse";
        private const string FarmRegionId = "Farm";
        private const string HoeItemId = "Hoe";
        private const string SeedItemId = "CatnipSeeds";

        // 새 게임의 가방: 0 호미, 1 물뿌리개, 2 캣닢 씨앗(쌓임).
        private const int HoeSlotIndex = 0;
        private const int WateringCanSlotIndex = 1;
        private const int SeedSlotIndex = 2;

        // 심는 밭의 수확 수 (빈 밭).
        private const int NothingHarvested = 0;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초).
        private const float NothingHappensSeconds = 0.3f;

        // 두 칸의 중심 사이에서 틈이 놓인 자리 (한가운데).
        private const float GapMidpoint = 0.5f;

        private const float PositionTolerance = 0.01f;

        // Farm 의 흙 (5, 10) 과, 그 흙에 닿는 풀밭 (4, 9) (FarmInputTests 와 같다).
        private readonly Vector2Int _soil = new Vector2Int(5, 10);
        private readonly Vector2Int _besideSoil = new Vector2Int(4, 9);

        // Village 의 시작에서 위로 세 칸. 바깥 누름이 걷기가 되는지 본다.
        private readonly Vector2Int _walkOffset = new Vector2Int(0, 3);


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
        public IEnumerator Click_ToggleThenSlot_SelectsInTwoTapsAndCollapses()
        {
            yield return LoadGame();
            Vector3 startPosition = Player.transform.position;
            Assert.IsFalse(Hotbar.IsExpanded, "전제: 접힌 채 시작한다");

            // 탭 1: 지금 든 칸을 누르면 펼친다. 월드로 새지 않는다.
            yield return PlayModeTestHelpers.ClickAt(_mouse, PlayModeTestHelpers.ScreenPointOfUi(HotbarToggle()));
            yield return PlayModeTestHelpers.WaitUntil(() => Hotbar.IsExpanded, "지금 든 칸을 눌러 펼침");

            // 탭 2: 칸을 누르면 고르고 접힌다.
            yield return PlayModeTestHelpers.ClickAt(_mouse, PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(WateringCanSlotIndex)));
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.SelectedIndex == WateringCanSlotIndex, "펼친 판의 칸을 눌러 고름");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsFalse(Hotbar.IsExpanded, "칸을 고른 뒤에 접히지 않았다");
            Assert.AreEqual(WateringCanSlotIndex, Bag.SelectedIndex, "클릭 한 번에 칸이 한 번만 눌려야 한다");
            Assert.IsNotNull(Hotbar.HeldIcon, "접힌 칸에 고른 것의 그림이 없다");
            Assert.IsFalse(Mover.IsMoving, "핫바를 눌렀는데 고양이가 걷는다");
            AssertAt(startPosition, Player.transform.position);
        }

        [UnityTest]
        public IEnumerator Click_ToggleTwice_CollapsesWithoutSelecting()
        {
            yield return LoadGame();

            yield return PlayModeTestHelpers.ClickAt(_mouse, PlayModeTestHelpers.ScreenPointOfUi(HotbarToggle()));
            yield return PlayModeTestHelpers.WaitUntil(() => Hotbar.IsExpanded, "지금 든 칸을 눌러 펼침");
            yield return PlayModeTestHelpers.ClickAt(_mouse, PlayModeTestHelpers.ScreenPointOfUi(HotbarToggle()));
            yield return PlayModeTestHelpers.WaitUntil(() => !Hotbar.IsExpanded, "지금 든 칸을 다시 눌러 접음");

            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "펼치고 접기만 했는데 칸이 골라졌다");
            Assert.IsFalse(Mover.IsMoving, "핫바를 눌렀는데 고양이가 걷는다");
        }

        [UnityTest]
        public IEnumerator Click_OutsideWhileExpanded_CollapsesAndWalks()
        {
            yield return LoadGame();
            Vector2Int start = PlayerCell;
            Vector2Int target = start + _walkOffset;
            ExpandHotbar();

            // 바깥 누름은 막지 않는다: 접히면서 그 자리의 월드 탭(걷기)도 된다.
            yield return PlayModeTestHelpers.ClickAt(_mouse, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, target));
            yield return PlayModeTestHelpers.WaitUntil(() => !Hotbar.IsExpanded, "바깥을 눌러 접힘");
            yield return PlayModeTestHelpers.WaitUntil(() => Mover.IsMoving || PlayerCell == target, "바깥 누름이 걷기가 됨");
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "바깥을 눌렀는데 칸이 골라졌다");
        }

        [UnityTest]
        public IEnumerator Click_OnSoilWhileExpanded_CollapsesAndTills()
        {
            yield return LoadGameWithFarm(
                false, FarmRegionId, _besideSoil, PlayModeTestHelpers.FarmJson(NothingHarvested), null);
            SelectItem(HoeItemId);
            ExpandHotbar();

            yield return PlayModeTestHelpers.ClickAt(_mouse, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _soil));
            yield return PlayModeTestHelpers.WaitUntil(() => Farm.TryGetPlot(FarmRegionId, _soil, out _), "펼친 채 흙을 눌러 갊");
            Assert.IsFalse(Hotbar.IsExpanded, "바깥(흙)을 눌렀는데 접히지 않았다");
            Assert.AreEqual(HoeSlotIndex, Bag.SelectedIndex, "흙을 눌렀는데 선택이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator Click_OnPanelGap_KeepsExpandedAndDoesNotWalk()
        {
            yield return LoadGame();
            Vector3 startPosition = Player.transform.position;
            ExpandHotbar();

            // 이웃한 두 칸의 가운데는 판이다. 핫바 안이라 접히지 않고, 판이 탭을 막아 월드로 새지 않는다.
            Vector2 left = PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(HoeSlotIndex));
            Vector2 right = PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(WateringCanSlotIndex));
            yield return PlayModeTestHelpers.ClickAt(_mouse, Vector2.Lerp(left, right, GapMidpoint));
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(Hotbar.IsExpanded, "칸 사이의 틈을 눌렀는데 접혔다");
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "칸 사이의 틈을 눌렀는데 칸이 골라졌다");
            Assert.IsFalse(Mover.IsMoving, "칸 사이의 틈을 눌렀는데 고양이가 걷는다");
            AssertAt(startPosition, Player.transform.position);
        }

        [UnityTest]
        public IEnumerator Held_FollowsSelectionIconAndCount()
        {
            yield return LoadGameFrozen();
            Assert.IsNull(Hotbar.HeldIcon, "전제: 새 게임은 든 것이 없어 접힌 칸이 비었다");

            TapSlot(SeedSlotIndex);
            Assert.AreEqual(SeedItemId, Bag.GetItemId(SeedSlotIndex), "전제: 칸 2 에 캣닢 씨앗이 있다");
            Assert.IsNotNull(Hotbar.HeldIcon, "고른 씨앗의 그림이 접힌 칸에 없다");
            Assert.AreEqual(Hotbar.GetCountText(SeedSlotIndex), Hotbar.HeldCountText, "접힌 칸의 수량이 고른 칸과 다르다");
            Assert.IsNotEmpty(Hotbar.HeldCountText, "쌓이는 씨앗인데 접힌 칸에 수량이 없다");

            // 같은 칸을 다시 누르면 내려놓는다 (HotbarSlotTapped 의 뜻 그대로). 접힌 칸도 빈다.
            TapSlot(SeedSlotIndex);
            Assert.IsNull(Hotbar.HeldIcon, "내려놓았는데 접힌 칸에 그림이 남았다");
            Assert.IsEmpty(Hotbar.HeldCountText, "내려놓았는데 접힌 칸에 수량이 남았다");
        }

        [UnityTest]
        public IEnumerator Load_AfterExpanding_StartsCollapsed()
        {
            // 접힘은 저장하지 않는다. 펼친 채 저장하고 다시 불러도 접힌 채 시작한다.
            yield return LoadGameFrozen();
            ExpandHotbar();
            Assert.IsTrue(Saver.SaveNow(), "전제: 저장했다");
            yield return LoadGameFrozen();
            Assert.IsFalse(Hotbar.IsExpanded, "다시 불러온 핫바가 펼쳐져 있다");
        }

        private static void AssertAt(Vector3 expected, Vector3 actual)
        {
            Assert.Less(Vector3.Distance(expected, actual), PositionTolerance, "고양이가 자리를 옮겼다");
        }
    }
}
