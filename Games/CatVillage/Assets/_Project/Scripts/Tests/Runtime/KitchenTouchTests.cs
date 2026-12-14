using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 가상 터치스크린으로 부엌의 실제 입력 경로를 검증한다: 화덕의 칸을 누르면 걸어가 창이 뜨고, 창의 Cook 은 손가락을 뗀 순간에 눌리고,
    /// 창이 떠 있는 동안에는 꺼진 버튼도 그 밑의 핫바도 눌리지 않는다. 포인터 기기는 테스트마다 터치스크린 하나만 둔다.
    /// </summary>
    public sealed class KitchenTouchTests : SceneTestBase
    {
        private const string TouchscreenDeviceName = "TestTouchscreen";

        // 요리 창의 첫 줄 (FishSkewer: Minnow 셋) 과 넷째 줄 (Pudding: 먹기 전에 한 번 더 묻는 값이다).
        private const int FishSkewerRow = 0;
        private const int PuddingRow = 3;

        // 비싼 요리의 연타를 막는 시간(0.4 초)을 넘길 때 더 기다리는 실제 시간 (초).
        private const float GapMarginSeconds = 0.05f;
        private const int MinnowForOneDish = 3;

        // 손가락을 뗀 뒤 결과가 없음을 볼 때 넘기는 프레임 수. 떼는 이벤트는 다음 프레임에 처리된다.
        private const int SettleFrames = 3;

        // 새 게임의 가방에서 고른 칸이 없을 때의 번호와, 테스트가 누르는 핫바의 첫 칸.
        private const int NoSelection = -1;
        private const int FirstHotbarSlot = 0;

        // 집의 문 앞(FromFarm), 화덕(막힌 칸), 화덕 앞에 서는 칸.
        // Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _door = new Vector2Int(4, 1);
        private readonly Vector2Int _stove = new Vector2Int(6, 6);
        private readonly Vector2Int _besideStove = new Vector2Int(6, 5);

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
        public IEnumerator Finger_OnStoveCell_WalksAndOpensKitchen()
        {
            yield return LoadWild(false, PlayModeTestHelpers.HomeRegionId, _door, SeededDay, SeededMinute, null);
            Time.timeScale = FastTimeScale;
            StandAt(_door);
            Region region = World.CurrentRegion;
            Assert.IsFalse(Kitchen.IsOpen, "전제: 요리 창이 닫혀 있다");

            // M10d S4b (C): 화덕 앞에 서서 화덕을 보고, 화면의 동작 버튼을 손가락으로 누른다 (시스템마다 하나, 끝에서 끝까지).
            Assert.IsTrue(FaceCell(_stove), "화덕이 동작 버튼의 대상이 되는 자리가 없다");
            Assert.AreEqual(_besideStove, PlayerCell, "화덕 바로 아래의 칸에 서야 한다");
            yield return TouchActionButton();
            yield return PlayModeTestHelpers.WaitUntil(() => Kitchen.IsOpen, "화면의 동작 버튼을 손가락으로 눌러 요리 창이 뜸");

            Assert.IsTrue(Cycle.IsBusy, "요리 창이 떴는데 흐름이 잠기지 않았다");
            Assert.AreEqual(_besideStove, PlayerCell, "동작 버튼인데 고양이가 자리를 옮겼다");

            // 테스트가 연 창은 버튼으로 닫고 끝낸다.
            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Finger_OnCookButton_Cooks()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.MinnowItemId, MinnowForOneDish)));
            yield return OpenKitchen();

            // 창이 켜진 프레임에는 아직 그려지지 않아 레이캐스트에 잡히지 않을 수 있다. 한 프레임 넘긴 뒤 누른다.
            yield return null;

            yield return PlayModeTestHelpers.TouchAt(_touchscreen, PlayModeTestHelpers.ScreenPointOfUi(CookButton(FishSkewerRow)));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId) == 1, "Cook 을 터치해 요리 하나를 만듦");

            Assert.AreEqual(0, Bag.CountOf(PlayModeTestHelpers.MinnowItemId), "재료가 가방에 남아 있다");
            Assert.IsTrue(Kitchen.IsOpen, "Cook 을 눌렀는데 요리 창이 닫혔다");
            Assert.IsTrue(Notice.IsVisible, "조리의 안내가 뜨지 않았다");
            Assert.AreEqual(CookedText, Notice.Text);

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Finger_OnEatButton_Eats()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, 1)));
            yield return OpenKitchen();
            yield return null;

            // Eat 은 Cook 의 바로 옆이다. 손가락이 Eat 에 닿아 요리가 늘지 않고 준다.
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, PlayModeTestHelpers.ScreenPointOfUi(RowButton(FishSkewerRow, EatButtonName)));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId) == 0, "Eat 을 터치해 요리 하나를 먹음");

            Assert.IsTrue(Cooking.IsFed, "Eat 을 눌렀는데 먹은 상태가 아니다");
            Assert.IsTrue(Kitchen.IsOpen, "Eat 을 눌렀는데 요리 창이 닫혔다");
            Assert.IsTrue(Notice.IsVisible, "먹은 안내가 뜨지 않았다");
            Assert.AreEqual(EatenText, Notice.Text);

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Finger_OnExpensiveEatButtonTwice_AsksThenEats()
        {
            yield return LoadKitchen(true, PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.PuddingItemId, 1)));
            yield return OpenKitchen();
            yield return null;
            Vector2 eatPoint = PlayModeTestHelpers.ScreenPointOfUi(RowButton(PuddingRow, EatButtonName));

            yield return PlayModeTestHelpers.TouchAt(_touchscreen, eatPoint);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Notice.IsVisible && Notice.Text == EatConfirmText, "비싼 요리의 Eat 을 터치해 다시 누르라는 안내가 뜸");
            Assert.AreEqual(1, Bag.CountOf(PlayModeTestHelpers.PuddingItemId), "첫 터치가 요리를 먹었다");

            // 안내가 떠 있는 동안의 둘째 터치가 삼켜지지 않는다 (연타를 막는 시간 뒤의 터치).
            yield return PlayModeTestHelpers.WaitForRealSeconds(CookingData.EatConfirmMinGapSeconds + GapMarginSeconds);
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, eatPoint);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.CountOf(PlayModeTestHelpers.PuddingItemId) == 0, "같은 Eat 을 다시 터치해 먹음");

            Assert.IsTrue(Cooking.IsFed, "둘째 터치 뒤에 먹은 상태가 아니다");
            Assert.AreEqual(EatenText, Notice.Text);

            yield return CloseKitchen();
        }

        [UnityTest]
        public IEnumerator Finger_OnDisabledCookButtonOrHotbar_ChangesNothingWhileOpen()
        {
            yield return LoadKitchen(true, null);
            yield return OpenKitchen();
            yield return null;
            Assert.AreEqual(NoSelection, Bag.SelectedIndex, "전제: 고른 칸이 없다");
            string[] snapshot = SnapshotBag();

            // 재료가 없는 줄의 Cook 은 꺼져 있다. 눌러도 아무 일이 없다.
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, PlayModeTestHelpers.ScreenPointOfUi(CookButton(FishSkewerRow)));
            yield return WaitFrames(SettleFrames);

            AssertBagUnchanged(snapshot, "꺼진 Cook 을 누른 터치가 가방을 바꿨다");
            Assert.IsTrue(Kitchen.IsOpen, "꺼진 Cook 을 눌렀는데 요리 창이 닫혔다");

            // 핫바의 칸은 창의 밖이고 가림막의 밑이다. 핫바에는 잠금이 없어 가림막이 막아야 한다. 칸은 펼친 판에만 있다.
            ExpandHotbar();
            Vector2 slotPoint = PlayModeTestHelpers.ScreenPointOfUi(HotbarSlot(FirstHotbarSlot));
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, slotPoint);
            yield return WaitFrames(SettleFrames);

            AssertBagUnchanged(snapshot, "요리 창이 떠 있는데 핫바의 칸이 골라졌다");
            Assert.IsTrue(Kitchen.IsOpen, "핫바를 눌렀는데 요리 창이 닫혔다");

            yield return CloseKitchen();

            // 같은 좌표가 정말 핫바의 칸이다. 창을 닫으면 그 터치가 칸을 고른다 (앞의 단언이 빈 단언이 아니다).
            yield return PlayModeTestHelpers.TouchAt(_touchscreen, slotPoint);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.SelectedIndex == FirstHotbarSlot, "창을 닫은 뒤 같은 좌표의 터치가 핫바의 첫 칸을 고름");
        }

        // 요리 창의 그 줄의 Cook 버튼. 피벗은 가운데라 그 화면 좌표가 버튼의 중심이다.
        private Transform CookButton(int row)
        {
            return RowButton(row, CookButtonName);
        }

        private Transform RowButton(int row, string buttonName)
        {
            Transform button = KitchenRow(row).transform.Find(buttonName);
            Assert.IsTrue(button != null, "줄 아래에 버튼이 없다: " + buttonName);
            return button;
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }
    }
}
