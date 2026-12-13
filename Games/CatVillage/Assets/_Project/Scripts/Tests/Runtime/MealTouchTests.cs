using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 터치스크린으로 먹기의 실제 입력 경로를 검증한다: 요리를 고른 채 자기 고양이를 누르면 먹고,
    /// 핫바의 요리 칸을 누르는 것은 고르기와 풀기일 뿐 먹기가 아니다. 포인터 기기는 테스트마다 터치스크린 하나만 둔다.
    /// </summary>
    public sealed class MealTouchTests : SceneTestBase
    {
        private const string TouchscreenDeviceName = "TestTouchscreen";
        private const string VillageRegionId = "Village";

        // 가방에 넣어 두는 요리의 수와 그것이 놓이는 칸 (시작 물품 다음의 첫 칸).
        private const int TwoDishes = 2;
        private const int DishSlot = 4;

        // 마을의 스폰 Start. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);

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
        public IEnumerator Finger_OnOwnCat_WithDishSelected_Eats()
        {
            yield return LoadWithSkewers();
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            StandAt(_villageStart);
            Region region = World.CurrentRegion;
            Assert.IsFalse(Cooking.IsFed, "전제: 먹지 않았다");

            // 그 칸의 화면 좌표에 탭을 받는 UI 가 있으면 손가락이 월드에 닿지 않아 먹지 못한다.
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, PlayModeTestHelpers.ScreenPointOfCell(region, PlayerCell));
            yield return PlayModeTestHelpers.WaitUntil(() => Cooking.IsFed, "자기 고양이를 터치해 요리를 먹음");

            Assert.AreEqual(TwoDishes - 1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "요리가 하나 줄지 않았다");
            Assert.IsFalse(Mover.IsMoving, "먹었는데 고양이가 걷는다");
        }

        [UnityTest]
        public IEnumerator Finger_OnHotbarDishSlot_SelectsAndDoesNotEat()
        {
            yield return LoadWithSkewers();
            StandAt(_villageStart);
            Assert.AreEqual(Inventory.NoSelection, Bag.SelectedIndex, "전제: 고른 칸이 없다");
            Assert.AreEqual(PlayModeTestHelpers.FishSkewerItemId, Bag.GetItemId(DishSlot), "전제: 그 칸에 요리가 있다");
            ExpandHotbar();
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(DishSlot));

            yield return PlayModeTestHelpers.TouchAt(_touchscreen, slotPoint);
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.SelectedIndex == DishSlot, "핫바의 요리 칸을 터치해 고름");

            Assert.AreEqual(TwoDishes, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "칸을 골랐는데 요리가 줄었다");
            Assert.IsFalse(Cooking.IsFed, "칸을 골랐는데 먹었다");

            // 고른 칸을 다시 누르면 선택이 풀린다. 다시 탭은 먹기가 아니다. 고르면 판이 접히므로 다시 펼친다.
            ExpandHotbar();
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, slotPoint);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.SelectedIndex == Inventory.NoSelection, "고른 요리 칸을 다시 터치해 선택이 풀림");

            Assert.AreEqual(TwoDishes, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "칸을 다시 눌렀는데 요리가 줄었다");
            Assert.IsFalse(Cooking.IsFed, "칸을 다시 눌렀는데 먹었다");
        }

        // [정지] 마을의 스폰에서 FishSkewer 둘을 들고 시작한다 (고르지 않았다).
        private IEnumerator LoadWithSkewers()
        {
            yield return LoadWild(
                true, VillageRegionId, _villageStart, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterBagJson(
                    PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, TwoDishes)));
        }
    }
}
