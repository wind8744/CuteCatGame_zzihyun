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
    /// 가상 터치스크린으로 낚시의 실제 입력 경로를 검증한다: 물을 보고 화면의 동작 버튼을 누르면 드리우고, 조이스틱에 엄지가 닿아 있어도 동작 버튼으로 잡고,
    /// 핫바를 누른 손가락은 줄을 당기지 않는다. 전부 [정지] 다 (낚시의 초는 테스트가 흘린다). 포인터 기기는 테스트마다 터치스크린 하나만 둔다.
    /// </summary>
    public sealed class FishingTouchTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string TouchscreenDeviceName = "TestTouchscreen";

        // 손가락으로 눌러 보는 칸. 빈 칸도 골라지므로 칸에 든 것과 무관하다 (M11 S6: 호미의 칸이라는 이름을 뺐다).
        private const int TouchedSlot = 0;

        // "일어나지 않는다"를 볼 때 기다리는 실제 시간 (초).
        private const float NothingHappensSeconds = 0.3f;

        // Farm 의 물가(풀)와 물의 가장자리. Vector2Int 는 const 가 될 수 없으므로 인스턴스의 readonly 필드로 둔다.
        private readonly Vector2Int _shore = new Vector2Int(19, 10);
        private readonly Vector2Int _waterEdge = new Vector2Int(19, 11);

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
        public IEnumerator Touch_OnWaterWithRod_Casts()
        {
            yield return LoadAtShoreWithRod();

            // M10d S4b (C): 물을 보고 화면의 동작 버튼을 손가락으로 누른다 (시스템마다 하나, 끝에서 끝까지).
            Assert.IsTrue(FaceCell(_waterEdge), "물이 동작 버튼의 대상이 되는 자리가 없다");
            yield return TouchActionButton();
            yield return PlayModeTestHelpers.WaitUntil(
                () => Fishing.Phase == FishingPhase.Waiting, "동작 버튼을 손가락으로 눌러 드리움");

            Assert.AreEqual(_waterEdge, Fishing.TargetCell, "찌가 놓인 칸");
            Assert.IsTrue(Bobber.activeInHierarchy, "찌가 뜨지 않았다");
            Assert.IsFalse(Mover.IsMoving, "닿는 물을 터치했는데 고양이가 걷는다");
            Assert.AreEqual(_shore, PlayerCell, "닿는 물에는 걷지 않고 그 자리에서 드리운다");
        }

        [UnityTest]
        public IEnumerator Touch_SecondFingerDuringBite_Catches()
        {
            yield return LoadAtShoreWithRod();
            Assert.IsTrue(FaceCell(_waterEdge), "물이 동작 버튼의 대상이 되는 자리가 없다");

            // 왼손 엄지를 조이스틱 구역에 얹어 둔 채 (데드존 안, 줄을 거두지 않는다) 동작 버튼으로 드리운다 (M10d S4b: 얹어 둔 손가락의 새 모양).
            yield return TouchStick(Vector2.zero);
            yield return TouchActionButton();
            yield return PlayModeTestHelpers.WaitUntil(
                () => Fishing.Phase == FishingPhase.Waiting, "엄지를 얹어 둔 채 동작 버튼으로 드리움");
            StartBite();

            // 얹어 둔 엄지가 있어도 동작 버튼이 당기기로 먹힌다.
            yield return TouchActionButton();
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.CountOf(PlayModeTestHelpers.CarpItemId) == 1, "엄지가 닿아 있는 동안 동작 버튼으로 잡음");

            // 떼는 것은 누름이 아니다. 다시 드리우지도 걷지도 않는다.
            ReleaseTouchStick();
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "손가락을 뗀 것으로 다시 드리웠다");
            Assert.AreEqual(1, Fishing.CaughtToday);
            Assert.IsFalse(Mover.IsMoving, "손가락을 뗀 것으로 고양이가 걷는다");
            Assert.AreEqual(_shore, PlayerCell);
        }

        [UnityTest]
        public IEnumerator Touch_OnHotbarWhileWaiting_DoesNotReelIn()
        {
            yield return LoadAtShoreWithRod();
            Assert.IsTrue(UseCell(_waterEdge), "전제: 드리웠다");
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 기다리는 중이다");

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfUi(ExpandedSlot(TouchedSlot)));
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.SelectedIndex == TouchedSlot, "터치한 칸이 골라짐");

            // 같은 터치가 동작 버튼으로도 새면 낚시 중의 당기기라 줄이 거둬진다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(Player.enabled, "입력이 잠겨 있으면 핫바가 탭을 막았는지 알 수 없다");
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "핫바를 누른 손가락이 줄을 당겼다");
            Assert.IsTrue(Bobber.activeInHierarchy, "핫바를 눌렀는데 찌가 꺼졌다");
            Assert.AreEqual(TouchedSlot, Bag.SelectedIndex, "터치 한 번에 칸이 한 번만 눌려야 한다");
        }

        // [정지] Farm 의 물가에 서서 낚싯대를 골랐다 (날 1, 분 600). 화면 좌표를 구할 수 있게 카메라를 맞춘다.
        private IEnumerator LoadAtShoreWithRod()
        {
            yield return LoadWild(
                true, FarmRegionId, _shore, SeededDay, SeededMinute,
                PlayModeTestHelpers.StarterInventoryJson(PlayModeTestHelpers.RodSlot));
            StandAt(_shore);
            Assert.AreEqual(_shore, PlayerCell, "전제: 고양이가 물가에 있다");
            Assert.AreEqual(PlayModeTestHelpers.RodSlot, Bag.SelectedIndex, "전제: 낚싯대를 골랐다");
            Assert.AreEqual(FishingPhase.Idle, Fishing.Phase, "전제: 드리우지 않았다");
        }

        // 펼친 핫바의 칸. 칸은 펼친 판에만 보이므로 먼저 펼친다 (M10c S5). 칸의 피벗은 가운데라 그 화면 좌표가 칸의 중심이다.
        private Transform ExpandedSlot(int index)
        {
            ExpandHotbar();
            return HotbarSlot(index);
        }
    }
}
