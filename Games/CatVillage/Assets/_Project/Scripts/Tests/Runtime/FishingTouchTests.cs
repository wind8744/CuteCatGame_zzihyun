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
    /// 가상 터치스크린으로 낚시의 실제 입력 경로를 검증한다: 물 칸에 손가락을 대면 드리우고, 한 손가락이 닿아 있어도 다른 손가락의 탭으로 잡고,
    /// 핫바를 누른 손가락은 줄을 당기지 않는다. 전부 [정지] 다 (낚시의 초는 테스트가 흘린다). 포인터 기기는 테스트마다 터치스크린 하나만 둔다.
    /// </summary>
    public sealed class FishingTouchTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string SlotNamePrefix = "Slot";
        private const string TouchscreenDeviceName = "TestTouchscreen";

        // 새 게임의 가방에서 호미가 든 칸. 손가락으로 눌러 보는 칸이다.
        private const int HoeSlot = 0;

        // 함께 닿아 있는 두 손가락의 터치 id. 서로 달라야 한다.
        private const int FirstFingerId = 1;
        private const int SecondFingerId = 2;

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

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _waterEdge));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Fishing.Phase == FishingPhase.Waiting, "물 칸을 터치해 드리움");

            Assert.AreEqual(_waterEdge, Fishing.TargetCell, "찌가 놓인 칸");
            Assert.IsTrue(Bobber.activeInHierarchy, "찌가 뜨지 않았다");
            Assert.IsFalse(Mover.IsMoving, "닿는 물을 터치했는데 고양이가 걷는다");
            Assert.AreEqual(_shore, PlayerCell, "닿는 물에는 걷지 않고 그 자리에서 드리운다");
        }

        [UnityTest]
        public IEnumerator Touch_SecondFingerDuringBite_Catches()
        {
            yield return LoadAtShoreWithRod();
            Vector2 waterPoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _waterEdge);
            Vector2 shorePoint = PlayModeTestHelpers.ScreenPointOfCell(World.CurrentRegion, _shore);

            // 첫 손가락이 물을 눌러 드리우고, 떼지 않는다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Began, waterPoint);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Fishing.Phase == FishingPhase.Waiting, "첫 손가락으로 물 칸을 눌러 드리움");
            StartBite();

            // 얹어 둔 손가락이 있어도 다른 손가락의 탭이 당기기로 먹힌다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Began, shorePoint);
            yield return PlayModeTestHelpers.WaitUntil(
                () => Bag.CountOf(PlayModeTestHelpers.CarpItemId) == 1, "첫 손가락이 닿아 있는 동안 둘째 손가락으로 잡음");

            // 떼는 것은 탭이 아니다. 다시 드리우지도 걷지도 않는다.
            PlayModeTestHelpers.QueueTouch(_touchscreen, SecondFingerId, TouchPhase.Ended, shorePoint);
            PlayModeTestHelpers.QueueTouch(_touchscreen, FirstFingerId, TouchPhase.Ended, waterPoint);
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
            Assert.IsTrue(TapCell(_waterEdge), "전제: 드리웠다");
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "전제: 기다리는 중이다");

            yield return PlayModeTestHelpers.TouchAt(
                _touchscreen, PlayModeTestHelpers.ScreenPointOfUi(FindSlot(HoeSlot)));
            yield return PlayModeTestHelpers.WaitUntil(() => Bag.SelectedIndex == HoeSlot, "터치한 칸이 골라짐");

            // 같은 터치가 월드로도 새면 낚시 중의 탭이라 줄이 거둬진다.
            yield return PlayModeTestHelpers.WaitForRealSeconds(NothingHappensSeconds);

            Assert.IsTrue(Player.enabled, "입력이 잠겨 있으면 핫바가 탭을 막았는지 알 수 없다");
            Assert.AreEqual(FishingPhase.Waiting, Fishing.Phase, "핫바를 누른 손가락이 줄을 당겼다");
            Assert.IsTrue(Bobber.activeInHierarchy, "핫바를 눌렀는데 찌가 꺼졌다");
            Assert.AreEqual(HoeSlot, Bag.SelectedIndex, "터치 한 번에 칸이 한 번만 눌려야 한다");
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

        // 핫바의 칸. 칸의 피벗은 가운데라 그 화면 좌표가 칸의 중심이다.
        private Transform FindSlot(int index)
        {
            string slotName = SlotNamePrefix + index.ToString(CultureInfo.InvariantCulture);
            Transform slot = Hotbar.transform.Find(slotName);
            Assert.IsNotNull(slot, "핫바 아래에 칸이 없다: " + slotName);
            return slot;
        }
    }
}
