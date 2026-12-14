using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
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
