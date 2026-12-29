using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using CatGames.Core.Settings;
using CatGames.Core;
using CatGames.Core.Events;
using NUnit.Framework;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 두 엄지 조작의 시안 (M10d S0): 가상 손가락으로 화면의 떠 있는 조이스틱과 동작 버튼 자체를 누른다 (UI 모듈 → 가상 게임패드 → Move·Act 액션 → 플레이어).
    /// 탭 길과 함께 있는 동안 BindGame 이 끈 조작은 SceneTestBase 의 TouchStick·TouchActionButton 이 켠다.
    /// </summary>
    public sealed class TwoThumbControlsTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";

        // 농장의 흙 아랫줄 첫 칸 (5, 10) 과 그 왼쪽, 그리고 흙 아래 줄의 풀밭.
        private readonly Vector2Int _soil = new Vector2Int(5, 10);
        private readonly Vector2Int _besideSoil = new Vector2Int(4, 10);
        private readonly Vector2Int _belowSoil = new Vector2Int(4, 9);

        private const float HoldSeconds = 0.5f;

        // 0.5 초 동안 4 칸/초면 약 2 칸. 반만 와도 걷는 중이다.
        private const float MinWalkedCells = 1f;
        private const float StopSeconds = 0.2f;

        // 데드존(반지름의 12%) 안과 바로 밖으로 끄는 거리 (반지름의 비율), 다시 잡은 뒤 조금 끄는 거리.
        private const float InsideDeadZoneRatio = 0.1f;
        private const float PastDeadZoneRatio = 0.15f;
        private const float SmallDragRatio = 0.4f;

        // 포커스를 잃은 뒤 새로 대는 손가락과 그 자리 (조이스틱 구역 안, 화면 비율).
        private const int OtherFingerId = 9;
        private static readonly Vector2 OtherFingerRatio = new Vector2(0.15f, 0.3f);

        // 앱을 떠나기 전에 동작 버튼을 누르고 있던 손가락 (조이스틱 1, 동작 버튼 도우미 2 와 다르다).
        private const int HeldActFingerId = 8;

        // 키보드 설정 변경을 흉내 내는 횟수와 그 사이의 프레임. 다시 묶는 일은 다음 프레임에 일어난다.
        private const int ConfigChanges = 4;
        private const int FramesPerConfigChange = 5;

        private const string SettingsPanelPath = "UI_Settings";
        private const string LeftHandButtonName = "HandButton1";
        private const string ActionPictureName = "Picture";

        [UnityTest]
        public IEnumerator Stick_DraggedRight_WalksRightOnWalkableCellsAndStopsOnRelease()
        {
            yield return LoadFarmAt(_belowSoil);
            float startX = Player.transform.position.x;

            yield return TouchStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitForRealSeconds(HoldSeconds);

            Assert.Greater(Player.transform.position.x - startX, MinWalkedCells, "조이스틱을 오른쪽으로 민 동안 오른쪽으로 걷는다");
            Assert.IsTrue(Mover.IsMoving, "미는 동안 걷는 중이다");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(PlayerCell), "걸을 수 있는 칸 위에 있다");

            ReleaseTouchStick();
            yield return PlayModeTestHelpers.WaitForRealSeconds(StopSeconds);
            float stoppedX = Player.transform.position.x;
            yield return PlayModeTestHelpers.WaitForRealSeconds(StopSeconds);

            Assert.IsFalse(Mover.IsMoving, "떼면 선다");
            Assert.AreEqual(stoppedX, Player.transform.position.x, "떼면 그 자리에 선다 (칸 가운데로 끌지 않는다)");
        }

        [UnityTest]
        public IEnumerator Stick_DraggedJustPastOwnDeadZone_Walks_InsideIt_DoesNot()
        {
            // M10d R1: 데드존은 ControlSettings.StickDeadZone(반지름의 12%) 하나만 걸린다. 15% 를 끌면 걷고 10% 면 서 있다.
            // (전에는 가상 게임패드 스틱의 장치 데드존이 한 번 더 걸려 약 23% 까지 서 있었다.)
            yield return LoadFarmAt(_belowSoil);
            float startX = Player.transform.position.x;
            yield return TouchStick(Vector2.right * InsideDeadZoneRatio);
            yield return PlayModeTestHelpers.WaitForRealSeconds(StopSeconds);
            Assert.AreEqual(startX, Player.transform.position.x, "데드존 안(10%)인데 걸었다");
            ReleaseTouchStick();
            yield return PlayModeTestHelpers.WaitForRealSeconds(StopSeconds);

            yield return TouchStick(Vector2.right * PastDeadZoneRatio);
            yield return PlayModeTestHelpers.WaitForRealSeconds(HoldSeconds);
            Assert.Greater(Player.transform.position.x, startX, "데드존 바로 밖(15%)인데 걷지 않았다");
            ReleaseTouchStick();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stick_HeldThroughShop_RegrabsWhereFingerIsAndWalksOnSmallDrag()
        {
            // M10d R1: 창이 열려 놓은 손가락이 닫힌 뒤에도 닿아 있으면 그 자리가 새 중심이다. 값 0 에서 시작해 (창 뒤에서도, 닫힌 직후에도 걷지 않는다) 조금만 끌면 걷는다.
            yield return LoadFarmAt(_belowSoil);
            FloatingStick stick = Object.FindAnyObjectByType<FloatingStick>();
            yield return TouchStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => Mover.IsMoving, "조이스틱으로 걷기 시작");

            yield return OpenShop();
            Assert.IsFalse(stick.IsHeld, "창이 열리면 손가락을 놓는다");
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            yield return CloseShop();
            yield return null;
            Assert.IsTrue(stick.IsHeld, "닫힌 뒤 닿아 있는 손가락을 다시 잡지 않았다");
            Assert.AreEqual(Vector2.zero, stick.Value, "다시 잡은 값은 0 에서 시작한다");

            float closedX = Player.transform.position.x;
            yield return PlayModeTestHelpers.WaitForRealSeconds(StopSeconds);
            Assert.AreEqual(closedX, Player.transform.position.x, "닫힌 뒤 손가락을 끌지 않았는데 걸었다");

            yield return MoveTouchStickBy(Vector2.right * StickRadiusPixels() * SmallDragRatio);
            yield return PlayModeTestHelpers.WaitForRealSeconds(HoldSeconds);
            Assert.Greater(Player.transform.position.x, closedX, "다시 잡은 자리에서 조금 끌었는데 걷지 않았다");
            ReleaseTouchStick();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stick_RegrabbedAfterShop_LetGoAtOnce_IsNotATap()
        {
            // 창이 뜨기 전부터 닿아 있던 손가락을 창이 닫히자마자 떼었다. 월드를 짧게 누른 것이 아니다.
            yield return LoadFarmAt(_belowSoil);
            FloatingStick stick = Object.FindAnyObjectByType<FloatingStick>();
            int taps = 0;
            stick.Tapped += () => taps++;
            yield return TouchStick(Vector2.right);
            yield return OpenShop();
            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            yield return CloseShop();
            yield return null;
            Assert.IsTrue(stick.IsHeld, "전제: 닿아 있던 손가락을 다시 잡았다");
            ReleaseTouchStick();
            yield return null;
            yield return null;
            Assert.IsFalse(stick.IsHeld, "전제: 떼었다");
            Assert.AreEqual(0, taps, "다시 잡힌 손가락을 뗀 것이 짧은 누름으로 세어졌다");
        }

        [UnityTest]
        public IEnumerator Stick_ReleasedOnFocusLoss_NextFingerGrabs()
        {
            // M10d R1: 앱을 떠나는 동안 뗀 손가락의 떼는 이벤트는 오지 않는다. 포커스를 잃으면 놓아 다음 손가락을 받는다.
            yield return LoadFarmAt(_belowSoil);
            FloatingStick stick = Object.FindAnyObjectByType<FloatingStick>();
            yield return TouchStick(Vector2.right);
            Assert.IsTrue(stick.IsHeld, "전제: 쥐었다");

            stick.ReleaseHeld();
            Assert.IsFalse(stick.IsHeld, "놓지 않았다");
            Assert.AreEqual(Vector2.zero, stick.Value, "놓으면 값은 0 이다");

            var point = new Vector2(Screen.width * OtherFingerRatio.x, Screen.height * OtherFingerRatio.y);
            PlayModeTestHelpers.QueueTouch(ControlTouch, OtherFingerId, TouchPhase.Began, point);
            yield return null;
            yield return null;
            Assert.IsTrue(stick.IsHeld, "놓은 뒤 다른 손가락이 잡지 못했다");
            PlayModeTestHelpers.QueueTouch(ControlTouch, OtherFingerId, TouchPhase.Ended, point);
            ReleaseTouchStick();
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Stick_HeldWhileHandednessChanges_IsReleasedNotRegrabbedOnOldSide()
        {
            // M10d R5: 스틱을 쥔 채 설정 창에서 조작 손을 바꾸면 구역이 반대쪽으로 간다. 잠금 때문에 놓아 둔 손가락의 자리는 옛 구역의 것이라
            // 창이 닫혀도 다시 잡지 않는다 (엉뚱한 중심에서 잡혀 걷지 않는다). 뗐다가 새 구역에 대면 잡힌다.
            yield return LoadFarmAt(_belowSoil);
            FloatingStick stick = Object.FindAnyObjectByType<FloatingStick>();
            yield return TouchStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => Mover.IsMoving, "조이스틱으로 걷기 시작");

            Services.Get<EventBus>().Publish(new SettingsRequested());
            Transform panel = GameObject.Find(HudCanvasName).transform.Find(SettingsPanelPath);
            Assert.IsTrue(panel.GetComponent<SettingsPanel>().IsOpen, "설정 창이 열리지 않았다");
            Assert.IsFalse(stick.IsHeld, "창이 열리면 손가락을 놓는다");
            yield return null;

            PlayModeTestHelpers.Click(panel, LeftHandButtonName);
            Assert.IsTrue(Services.Get<DeviceSettings>().IsLeftHanded, "전제: 왼손 조작으로 바뀌었다");
            yield return null;
            PlayModeTestHelpers.Click(panel, CloseButtonName);
            yield return PlayModeTestHelpers.WaitUntil(() => !Cycle.IsBusy, "Close 로 설정 흐름이 끝남");
            yield return null;

            Assert.IsFalse(stick.IsHeld, "조작 손을 바꿨는데 옛 구역의 손가락을 다시 잡았다");
            Assert.AreEqual(Vector2.zero, stick.Value, "놓은 값은 0 이다");

            // 닿아 있던 손가락을 끌어도 걷지 않는다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "놓여서 섬");
            float closedX = Player.transform.position.x;
            yield return MoveTouchStickBy(Vector2.right * StickRadiusPixels() * SmallDragRatio);
            yield return PlayModeTestHelpers.WaitForRealSeconds(StopSeconds);
            Assert.IsFalse(stick.IsHeld, "놓인 손가락의 끌기가 조이스틱을 잡았다");
            Assert.AreEqual(closedX, Player.transform.position.x, "놓인 손가락을 끌었는데 걸었다");
            ReleaseTouchStick();
            yield return null;
            yield return null;

            // 새 손가락은 옮겨 간 구역(오른쪽 아래)에서 잡는다.
            var point = new Vector2(Screen.width * (1f - OtherFingerRatio.x), Screen.height * OtherFingerRatio.y);
            PlayModeTestHelpers.QueueTouch(ControlTouch, OtherFingerId, TouchPhase.Began, point);
            yield return null;
            yield return null;
            Assert.IsTrue(stick.IsHeld, "옮겨 간 구역에서 새 손가락이 잡지 못했다");
            PlayModeTestHelpers.QueueTouch(ControlTouch, OtherFingerId, TouchPhase.Ended, point);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator ActionButton_ReleasedOnFocusLoss_NextFingerPresses()
        {
            // M10d R5: 앱을 떠나는 동안 뗀 손가락의 떼는 이벤트는 오지 않는다. 포커스를 잃으면 놓아(값 0, 그림·고리 되돌림) 버튼이 눌린 채 굳지 않고 다음 손가락을 받는다.
            // 배치 모드에는 포커스 콜백이 없어 그 콜백이 부르는 공개 메서드를 직접 부른다.
            yield return LoadFarmAt(_belowSoil);
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            var rect = (RectTransform)button.transform;
            Transform picture = rect.Find(ActionPictureName);
            Assert.IsNotNull(picture, "동작 버튼에 그림이 없다");
            var control = (ButtonControl)button.control;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));

            yield return PlayModeTestHelpers.WaitForWindowTapGuards();
            PlayModeTestHelpers.QueueTouch(ControlTouch, HeldActFingerId, TouchPhase.Began, point);
            yield return null;
            yield return null;
            Assert.IsTrue(button.IsPressed, "전제: 눌렀다");
            Assert.IsTrue(button.IsRingShown, "전제: 누른 동안 고리가 보인다");
            Assert.Less(picture.localScale.x, 1f, "전제: 누른 동안 그림이 줄어 있다");
            Assert.IsTrue(control.isPressed, "전제: 가상 버튼이 눌려 있다");

            // 떼는 이벤트는 오지 않았다 (손가락은 가상 기기에서 아직 닿아 있다).
            button.ReleaseHeld();
            yield return null;
            yield return null;
            Assert.IsFalse(button.IsPressed, "놓지 않았다");
            Assert.IsFalse(button.IsRingShown, "놓았는데 고리가 남았다");
            Assert.AreEqual(Vector3.one, picture.localScale, "놓았는데 그림이 줄어든 채다");
            Assert.IsFalse(control.isPressed, "놓았는데 가상 버튼이 눌린 채다 (Act 가 굳는다)");

            // 누른 것이 없을 때는 아무 일도 없다 (포커스가 오갈 때마다 불린다).
            button.ReleaseHeld();
            Assert.IsFalse(button.IsPressed);

            PlayModeTestHelpers.QueueTouch(ControlTouch, OtherFingerId, TouchPhase.Began, point);
            yield return null;
            yield return null;
            Assert.IsTrue(button.IsPressed, "놓은 뒤 다른 손가락이 누르지 못했다");
            Assert.IsTrue(control.isPressed, "다른 손가락의 누름이 가상 버튼에 닿지 않았다");

            PlayModeTestHelpers.QueueTouch(ControlTouch, OtherFingerId, TouchPhase.Ended, point);
            PlayModeTestHelpers.QueueTouch(ControlTouch, HeldActFingerId, TouchPhase.Ended, point);
            yield return null;
            yield return null;
            Assert.IsFalse(button.IsPressed, "뗐는데 눌린 채다");
        }

        [UnityTest]
        public IEnumerator ActionButton_Touched_TillsSoilInFront()
        {
            yield return LoadFarmAt(_besideSoil);
            Assert.AreEqual(FarmAction.Till, Farm.GetAction(_soil), "전제: 앞 칸(오른쪽)은 갈 수 있는 맨흙이다");

            yield return TouchActionButton();

            yield return PlayModeTestHelpers.WaitUntil(
                () => Farm.TryGetPlot(FarmRegionId, _soil, out FarmPlot _), "동작 버튼으로 앞 칸을 갈았음");
        }

        [UnityTest]
        public IEnumerator ActionButton_TouchedWhileStickHeld_KeepsWalking()
        {
            yield return LoadFarmAt(_belowSoil);
            yield return TouchStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitForRealSeconds(HoldSeconds * 0.5f);

            yield return TouchActionButton();
            float afterPressX = Player.transform.position.x;
            yield return PlayModeTestHelpers.WaitForRealSeconds(HoldSeconds * 0.5f);

            Assert.Greater(Player.transform.position.x, afterPressX, "다른 손가락으로 동작 버튼을 눌러도 걷기가 끊기지 않는다");
            ReleaseTouchStick();
        }

        [UnityTest]
        public IEnumerator HeldThumbs_KeyboardConfigurationChanged_KeepWalkingAndPressOnce()
        {
            // M11b S15: 입력기 전환·하드웨어 키보드 연결은 키보드의 설정 변경으로 온다. UI 의 액션에 키보드가 섞여 있으면 Input System 이 그것까지 다시 묶으며
            // 닿아 있던 손가락을 뗐다가 다시 댄 것으로 만든다: 조이스틱이 값 0 으로 다시 잡혀 걸음이 서고(엄지를 다시 끌 때까지), 누르고 있던 동작 버튼이 풀린다.
            // ActionButton_TouchedWhileStickHeld_KeepsWalking 이 드물게 실패한 것과 같은 증상이다 (사용 중인 맥에서 배치 시험 한 판에 0–13 번 온다).
            yield return LoadFarmAt(_belowSoil);
            Keyboard keyboard = Keys;
            FloatingStick stick = Object.FindAnyObjectByType<FloatingStick>();
            ActionPadButton button = Object.FindAnyObjectByType<ActionPadButton>();
            var rect = (RectTransform)button.transform;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));

            yield return TouchStick(Vector2.right);
            yield return PlayModeTestHelpers.WaitUntil(() => Mover.IsMoving, "조이스틱으로 걷기 시작");
            int presses = Player.ActCount + Player.RefusedCount;
            PlayModeTestHelpers.QueueTouch(ControlTouch, OtherFingerId, TouchPhase.Began, point);
            yield return PlayModeTestHelpers.WaitUntil(() => Player.ActCount + Player.RefusedCount > presses, "동작 버튼이 눌림");

            for (int i = 0; i < ConfigChanges; i++)
            {
                InputSystem.QueueConfigChangeEvent(keyboard);
                for (int frame = 0; frame < FramesPerConfigChange; frame++)
                {
                    float before = Player.transform.position.x;
                    yield return null;
                    Assert.IsTrue(stick.IsHeld, "키보드 설정 변경이 조이스틱의 손가락을 놓았다");
                    Assert.AreEqual(Vector2.right, stick.Value, "키보드 설정 변경이 조이스틱의 값을 지웠다");
                    Assert.IsTrue(button.IsPressed, "키보드 설정 변경이 동작 버튼의 손가락을 놓았다");
                    Assert.Greater(Player.transform.position.x, before, "키보드 설정 변경 뒤 걸음이 섰다");
                }
            }

            Assert.AreEqual(presses + 1, Player.ActCount + Player.RefusedCount, "키보드 설정 변경이 누름을 하나 더 만들었다");
            PlayModeTestHelpers.QueueTouch(ControlTouch, OtherFingerId, TouchPhase.Ended, point);
            ReleaseTouchStick();
            yield return null;
            yield return null;
            Assert.IsFalse(stick.IsHeld, "뗐는데 쥔 채다");
            Assert.IsFalse(button.IsPressed, "뗐는데 눌린 채다");
        }

        private IEnumerator LoadFarmAt(Vector2Int cell)
        {
            yield return LoadGameWithFarm(false, FarmRegionId, cell, PlayModeTestHelpers.FarmJson(0), null);
            Assert.AreEqual(cell, PlayerCell, "전제: 심은 칸에서 시작한다");
        }
    }
}
