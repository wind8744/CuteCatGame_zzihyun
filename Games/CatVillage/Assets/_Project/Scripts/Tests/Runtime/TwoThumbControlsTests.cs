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
    /// 두 엄지 조작의 시안 (M10d S0): 가상 손가락으로 화면의 떠 있는 조이스틱과 동작 버튼 자체를 누른다 (UI 모듈 → 가상 게임패드 → Move·Act 액션 → 플레이어).
    /// 탭 길과 함께 있으므로 BindGame 이 끈 조작을 이 테스트만 다시 켠다.
    /// </summary>
    public sealed class TwoThumbControlsTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string TouchscreenDeviceName = "TestTwoThumbTouchscreen";
        private const int StickFinger = 1;
        private const int ActionFinger = 2;

        // 농장의 흙 아랫줄 첫 칸 (5, 10) 과 그 왼쪽, 그리고 흙 아래 줄의 풀밭.
        private readonly Vector2Int _soil = new Vector2Int(5, 10);
        private readonly Vector2Int _besideSoil = new Vector2Int(4, 10);
        private readonly Vector2Int _belowSoil = new Vector2Int(4, 9);

        // 조이스틱을 대는 자리 (화면 비율). 왼쪽 아래 구역 안이다.
        private static readonly Vector2 StickPointRatio = new Vector2(0.2f, 0.35f);

        private const float HoldSeconds = 0.5f;

        // 0.5 초 동안 4 칸/초면 약 2 칸. 반만 와도 걷는 중이다.
        private const float MinWalkedCells = 1f;
        private const float StopSeconds = 0.2f;

        private Touchscreen _touchscreen;
        private InputSettings.BackgroundBehavior _previousBackgroundBehavior;
        private InputSettings.EditorInputBehaviorInPlayMode _previousEditorBehavior;

        // 조이스틱 손가락이 지금 있는 화면 좌표 (뗄 때 쓴다).
        private Vector2 _stickPoint;

        [SetUp]
        public void SetUpTouchscreen()
        {
            InputSettings settings = InputSystem.settings;
            _previousBackgroundBehavior = settings.backgroundBehavior;
            _previousEditorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _touchscreen = InputSystem.AddDevice<Touchscreen>(TouchscreenDeviceName);
        }

        [TearDown]
        public void TearDownTouchscreen()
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
        public IEnumerator Stick_DraggedRight_WalksRightOnWalkableCellsAndStopsOnRelease()
        {
            yield return LoadFarmAt(_belowSoil);
            float startX = Player.transform.position.x;

            yield return HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitForRealSeconds(HoldSeconds);

            Assert.Greater(Player.transform.position.x - startX, MinWalkedCells, "조이스틱을 오른쪽으로 민 동안 오른쪽으로 걷는다");
            Assert.IsTrue(Mover.IsMoving, "미는 동안 걷는 중이다");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(PlayerCell), "걸을 수 있는 칸 위에 있다");

            ReleaseStick();
            yield return PlayModeTestHelpers.WaitForRealSeconds(StopSeconds);
            float stoppedX = Player.transform.position.x;
            yield return PlayModeTestHelpers.WaitForRealSeconds(StopSeconds);

            Assert.IsFalse(Mover.IsMoving, "떼면 선다");
            Assert.AreEqual(stoppedX, Player.transform.position.x, "떼면 그 자리에 선다 (칸 가운데로 끌지 않는다)");
        }

        [UnityTest]
        public IEnumerator ActionButton_Touched_TillsSoilInFront()
        {
            yield return LoadFarmAt(_besideSoil);
            Assert.AreEqual(FarmAction.Till, Farm.GetAction(_soil), "전제: 앞 칸(오른쪽)은 갈 수 있는 맨흙이다");

            yield return TapActionButton();

            yield return PlayModeTestHelpers.WaitUntil(
                () => Farm.TryGetPlot(FarmRegionId, _soil, out FarmPlot _), "동작 버튼으로 앞 칸을 갈았음");
        }

        [UnityTest]
        public IEnumerator ActionButton_TouchedWhileStickHeld_KeepsWalking()
        {
            yield return LoadFarmAt(_belowSoil);
            yield return HoldStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitForRealSeconds(HoldSeconds * 0.5f);

            yield return TapActionButton();
            float afterPressX = Player.transform.position.x;
            yield return PlayModeTestHelpers.WaitForRealSeconds(HoldSeconds * 0.5f);

            Assert.Greater(Player.transform.position.x, afterPressX, "다른 손가락으로 동작 버튼을 눌러도 걷기가 끊기지 않는다");
            ReleaseStick();
        }

        private IEnumerator LoadFarmAt(Vector2Int cell)
        {
            yield return LoadGameWithFarm(false, FarmRegionId, cell, PlayModeTestHelpers.FarmJson(0), null);
            Assert.AreEqual(cell, PlayerCell, "전제: 심은 칸에서 시작한다");
            SetTwoThumbControlsActive(true);
            yield return null;
        }

        // 조이스틱 구역에 손가락을 대고 direction 쪽으로 반지름만큼 끈다 (몇 프레임에 나눠).
        private IEnumerator HoldStick(Vector2 direction)
        {
            var origin = new Vector2(Screen.width * StickPointRatio.x, Screen.height * StickPointRatio.y);
            float radiusPixels = PlayModeTestHelpers.FindLoadedAsset<ControlSettings>().StickRadius * HudScale();
            PlayModeTestHelpers.QueueTouch(_touchscreen, StickFinger, TouchPhase.Began, origin);
            yield return null;
            yield return null;
            for (int step = 1; step <= 3; step++)
            {
                PlayModeTestHelpers.QueueTouch(
                    _touchscreen, StickFinger, TouchPhase.Moved, origin + direction * radiusPixels * step / 3f);
                yield return null;
            }

            _stickPoint = origin + direction * radiusPixels;
        }

        private void ReleaseStick()
        {
            PlayModeTestHelpers.QueueTouch(_touchscreen, StickFinger, TouchPhase.Ended, _stickPoint);
        }

        private IEnumerator TapActionButton()
        {
            Transform hud = GameObject.Find(HudCanvasName).transform;
            var button = (RectTransform)hud.Find(ActionButtonName);
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, button.TransformPoint(button.rect.center));
            PlayModeTestHelpers.QueueTouch(_touchscreen, ActionFinger, TouchPhase.Began, point);
            yield return null;
            yield return null;
            PlayModeTestHelpers.QueueTouch(_touchscreen, ActionFinger, TouchPhase.Ended, point);
            yield return null;
            yield return null;
        }

        private static float HudScale()
        {
            return GameObject.Find(HudCanvasName).GetComponent<Canvas>().scaleFactor;
        }
    }
}
