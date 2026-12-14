using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using CatGames.CatVillage.UI;
using NUnit.Framework;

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
            PlayModeTestHelpers.QueueTouch(ControlTouch, OtherFingerId, UnityEngine.InputSystem.TouchPhase.Began, point);
            yield return null;
            yield return null;
            Assert.IsTrue(stick.IsHeld, "놓은 뒤 다른 손가락이 잡지 못했다");
            PlayModeTestHelpers.QueueTouch(ControlTouch, OtherFingerId, UnityEngine.InputSystem.TouchPhase.Ended, point);
            ReleaseTouchStick();
            yield return null;
            yield return null;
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

        private IEnumerator LoadFarmAt(Vector2Int cell)
        {
            yield return LoadGameWithFarm(false, FarmRegionId, cell, PlayModeTestHelpers.FarmJson(0), null);
            Assert.AreEqual(cell, PlayerCell, "전제: 심은 칸에서 시작한다");
        }
    }
}
