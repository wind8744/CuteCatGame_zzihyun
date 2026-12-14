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
    /// 바깥 누름이 판을 접는 것 (그 누름은 막지 않는다), 키보드·게임패드의 걷기·동작도 접는 것, 언제나 접힌 채 시작하는 것.
    /// </summary>
    public sealed class HotbarFoldTests : SceneTestBase
    {
        private const string MouseDeviceName = "TestMouse";
        private const string FarmRegionId = "Farm";
        private const string SeedItemId = "CatnipSeeds";

        // 새 게임의 가방: 0 캣닢 씨앗(쌓임). M11 S7 에서 괭이와 물뿌리개가 없어져 씨앗이 첫 칸이다.
        private const int SeedSlotIndex = 0;

        // 이웃한 두 칸. 빈 칸도 골라지므로 칸에 든 것과 무관하다 (M11 S6: 호미·물뿌리개 칸의 이름을 뺐다).
        private const int GapLeftSlot = 0;
        private const int GapRightSlot = 1;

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

            // 탭 2: 칸을 누르면 고르고 접힌다. M11 S6: 물뿌리개의 칸 대신 씨앗이 든 칸이다 (접힌 칸에 고른 것의 그림이 있어야 한다).
            int pickedSlot = SlotOf(SeedItemId);
            yield return PlayModeTestHelpers.ClickAt(_mouse, PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(pickedSlot)));
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.SelectedIndex == pickedSlot, "펼친 판의 칸을 눌러 고름");
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsFalse(Hotbar.IsExpanded, "칸을 고른 뒤에 접히지 않았다");
            Assert.AreEqual(pickedSlot, Bag.SelectedIndex, "클릭 한 번에 칸이 한 번만 눌려야 한다");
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
        public IEnumerator Click_OutsideWhileExpanded_Collapses()
        {
            yield return LoadGame();
            Vector2Int start = PlayerCell;
            Vector2Int target = start + _walkOffset;
            ExpandHotbar();

            // 바깥 누름은 펼친 판을 접는다. 월드는 누름을 받지 않는다 (M10d S5. IA_Gameplay/Tap 은 핫바만 쓴다).
            yield return PlayModeTestHelpers.ClickAt(_mouse, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, target));
            yield return PlayModeTestHelpers.WaitUntil(() => !Hotbar.IsExpanded, "바깥을 눌러 접힘");
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "바깥을 눌렀는데 칸이 골라졌다");
        }

        [UnityTest]
        public IEnumerator KeyboardAndGamepad_MoveOrActWhileExpanded_Collapses()
        {
            // 화면 조이스틱·동작 버튼(누름)처럼 키보드·게임패드의 걷기와 동작도 펼친 판을 접는다 (M10d R1).
            yield return LoadGame();

            ExpandHotbar();
            HoldKeys(Key.W);
            yield return PlayModeTestHelpers.WaitUntil(() => !Hotbar.IsExpanded, "W 로 걷기 시작하자 접힘");
            HoldKeys();
            yield return null;

            ExpandHotbar();
            HoldKeys(Key.Space);
            yield return PlayModeTestHelpers.WaitUntil(() => !Hotbar.IsExpanded, "스페이스(동작)로 접힘");
            HoldKeys();
            yield return null;

            ExpandHotbar();
            HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => !Hotbar.IsExpanded, "게임패드 스틱으로 접힘");
            ReleaseStick();
            yield return null;

            ExpandHotbar();
            HoldAct();
            yield return PlayModeTestHelpers.WaitUntil(() => !Hotbar.IsExpanded, "게임패드 동작 버튼으로 접힘");
            ReleaseAct();
            yield return null;
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "접히면서 칸이 골라졌다");
        }

        [UnityTest]
        public IEnumerator Click_OnSoilWhileExpanded_CollapsesAndKeepsSelection()
        {
            yield return LoadGameWithFarm(
                false, FarmRegionId, _besideSoil, PlayModeTestHelpers.FarmJson(NothingHarvested), null);
            // M11 S6: 호미 대신 씨앗을 고른다. 고른 칸이 그대로인지를 보는 것은 같다.
            SelectItem(SeedItemId);
            int selectedSlot = Bag.SelectedIndex;
            ExpandHotbar();

            // 바깥(흙) 누름은 펼친 판을 접고 선택은 그대로다. 월드는 누름을 받지 않는다 (M10d S5).
            yield return PlayModeTestHelpers.ClickAt(_mouse, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _soil));
            yield return PlayModeTestHelpers.WaitUntil(() => !Hotbar.IsExpanded, "바깥(흙)을 눌러 접힘");
            Assert.AreEqual(selectedSlot, Bag.SelectedIndex, "흙을 눌렀는데 선택이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator Click_OnPanelGap_SelectsNeighborAndDoesNotWalk()
        {
            yield return LoadGame();
            Vector3 startPosition = Player.transform.position;
            ExpandHotbar();

            // 이웃한 두 칸의 가운데. M10c R1 부터 칸의 누르는 영역(44 pt)이 칸 사이 틈을 덮어 이웃 칸 하나가 골라진다. 월드로는 새지 않는다.
            Vector2 left = PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(GapLeftSlot));
            Vector2 right = PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(GapRightSlot));
            yield return PlayModeTestHelpers.ClickAt(_mouse, Vector2.Lerp(left, right, GapMidpoint));
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.That(Bag.SelectedIndex, Is.EqualTo(GapLeftSlot).Or.EqualTo(GapRightSlot), "칸 사이의 틈이 이웃 칸을 고르지 않았다");
            Assert.IsFalse(Mover.IsMoving, "칸 사이의 틈을 눌렀는데 고양이가 걷는다");
            AssertAt(startPosition, Player.transform.position);
        }

        [UnityTest]
        public IEnumerator Held_FollowsSelectionIconAndCount()
        {
            yield return LoadGameFrozen();
            Assert.IsNull(Hotbar.HeldIcon, "전제: 새 게임은 든 것이 없어 접힌 칸이 비었다");

            TapSlot(SeedSlotIndex);
            Assert.AreEqual(SeedItemId, Bag.GetItemId(SeedSlotIndex), "전제: 칸 0 에 캣닢 씨앗이 있다");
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
