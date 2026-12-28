using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 넓힌 집(13 × 7)을 Game 씬에서 확인한다: 시설이 같은 칸에서 돌고, 카메라가 방을 위 HUD 띠에 맞춰 두고 (M10g. 세 화면과 두 손은 HomeFrameTests), 나갔다 들어와도 자고 나도 넓은 집이고,
    /// 월드는 넓힌 프리팹이 있는 지역만 받아 다음에 띄울 때부터 쓴다. 넓힌 집은 단계 1 의 저장으로 띄운다 (사는 길은 아직 없다).
    /// </summary>
    public sealed class DecorWorldTests : SceneTestBase
    {
        private const string FarmRegionId = "Farm";
        private const string VillageRegionId = "Village";
        private const string UnknownRegionId = "Nowhere";
        private const string StartSpawnId = "Start";
        private const string FromHomeSpawnId = "FromHome";
        private const string FromFarmSpawnId = "FromFarm";

        private const string FarmPrefabName = "P_Region_Farm";
        private const string HomePrefabName = "P_Region_Home";
        private const string HomeLargePrefabName = "P_Region_HomeLarge";

        // 넓힌 프리팹이 없는 지역을 넓히려 할 때의 오류.
        private const string NoLargePrefabPattern = "넓힌 프리팹이 없는 지역이다: ";

        private const int BaseLevel = 0;
        private const int ExpandedLevel = 1;

        // 집의 높이 (칸)와 넓힌 집의 가운데, 그리고 방의 틀 (M10g, 결정 205) 의 세로 자리: 북쪽 줄의 가장 높은 꺾쇠의 윗변 6.8 이 위 띠 (7.5 × 0.14) 의
        // 아랫변에 온다. 화면 윗변 7.85 - 반 높이 3.75 = 4.1 (가운데 3.5 보다 0.6 높다).
        private const float HomeHeight = 7f;
        private const float HomeLargeCenterX = 6.5f;
        private const float HomeFramedY = 4.1f;
        private const float CameraTolerance = 0.01f;

        private readonly Vector2Int _door = new Vector2Int(4, 0);
        private readonly Vector2Int _entry = new Vector2Int(4, 1);
        private readonly Vector2Int _bedSide = new Vector2Int(1, 4);
        private readonly Vector2Int _bed = new Vector2Int(1, 5);
        private readonly Vector2Int _stove = new Vector2Int(6, 6);
        private readonly Vector2Int _stoveFront = new Vector2Int(6, 5);
        private readonly Vector2Int _villageStart = new Vector2Int(7, 2);

        // 넓힌 집의 새 방의 칸과, 방의 두 구석.
        private readonly Vector2Int _newRoom = new Vector2Int(10, 2);
        private readonly Vector2Int _lowerLeftCorner = new Vector2Int(1, 1);
        private readonly Vector2Int _upperRightCorner = new Vector2Int(11, 5);

        // 처음 집에 심는 조각 둘: 길을 막는 의자와 밟는 깔개. 문에서 침대와 화덕으로 가는 길은 막지 않는다.
        private readonly Vector2Int _chairCell = new Vector2Int(3, 3);
        private readonly Vector2Int _rugCell = new Vector2Int(5, 2);

        [UnityTest]
        public IEnumerator ExpandedHome_Facilities_WorkAtTheSameCells()
        {
            yield return LoadHomeAtLevel(false, _newRoom, ExpandedLevel);
            Time.timeScale = FastTimeScale;
            AssertLargeHome();
            Assert.AreEqual(_newRoom, PlayerCell, "전제: 고양이가 새 방에 있다");

            // 화덕은 처음 집과 같은 칸에 있고 같은 칸에서 열린다.
            Assert.IsTrue(UseCell(_stove), "화덕의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => Kitchen.IsOpen, "새 방에서 화덕 옆까지 걸어가 요리 창이 뜸");
            // M10c S2: 창은 탭한 프레임에 뜨고 고양이는 창 뒤에서 걸어온다. 선 뒤에 칸을 본다.
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "창 뒤에서 대상 옆에 도착함");
            Assert.AreEqual(_stoveFront, PlayerCell, "화덕 바로 아래의 칸에 서야 한다");
            yield return CloseKitchen();

            // 침대도 그렇다.
            Assert.IsTrue(UseCell(_bed), "침대의 동작이 거절됐다");
            yield return PlayModeTestHelpers.WaitUntil(() => SleepConfirm.IsOpen, "침대 옆까지 걸어가 확인 창이 뜸");
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id);
        }

        [UnityTest]
        public IEnumerator ExpandedHome_Camera_FollowsAcrossAndStaysUnderTheTopBand()
        {
            yield return LoadHomeAtLevel(true, _lowerLeftCorner, ExpandedLevel);
            AssertLargeHome();
            Camera camera = Camera.main;
            Assert.IsNotNull(camera, "메인 카메라가 없다");
            float halfWidth = camera.orthographicSize * camera.aspect;
            Assert.Less(
                halfWidth * 2f,
                PlayModeTestHelpers.HomeLargeWidth,
                "전제: 이 화면 비율에서 넓힌 집이 화면보다 넓다 (4:3 에서 화면 폭 10칸, M10b S4e)");
            Assert.GreaterOrEqual(camera.orthographicSize * 2f, HomeHeight, "전제: 집의 높이는 화면에 다 들어간다");
            Bounds bounds = World.CurrentRegion.WorldBounds;
            Assert.AreEqual(PlayModeTestHelpers.HomeLargeWidth, bounds.size.x, CameraTolerance, "넓힌 집의 폭");
            Assert.AreEqual(HomeHeight, bounds.size.y, CameraTolerance, "넓힌 집의 높이");
            Assert.AreEqual(HomeLargeCenterX, bounds.center.x, CameraTolerance, "넓힌 집의 가운데");

            // 가로는 고양이를 따라가되 방의 벽 밖을 보이지 않고, 세로는 방이 화면보다 낮아 위 띠에 맞춘 자리에 고정된다.
            // (두 구석은 조작 뭉치의 구석이 아니다: 뭉치는 오른쪽 아래다.)
            StandAt(_lowerLeftCorner);
            AssertCameraAt(camera, bounds.min.x + halfWidth, HomeFramedY);
            StandAt(_upperRightCorner);
            AssertCameraAt(camera, bounds.max.x - halfWidth, HomeFramedY);

            // 처음 집은 화면보다 좁아 조작 뭉치 (오른쪽) 의 반대쪽으로 붙는다. 4:3 에서는 뭉치를 다 비킬 자리가 없어 방의 서쪽 끝이 화면의 왼변에 닿는 데서 멈춘다.
            yield return LoadHomeAtLevel(true, _lowerLeftCorner, BaseLevel);
            camera = Camera.main;
            Assert.IsNotNull(camera, "메인 카메라가 없다");
            Assert.AreEqual(PlayModeTestHelpers.HomeWidth, World.CurrentRegion.WalkGrid.Width, "전제: 처음 집이다");
            Assert.AreEqual(
                PlayModeTestHelpers.HomeWidth, World.CurrentRegion.WorldBounds.size.x, CameraTolerance, "처음 집의 폭");
            Assert.Greater(halfWidth * 2f, PlayModeTestHelpers.HomeWidth, "전제: 처음 집은 화면보다 좁다");
            StandAt(_lowerLeftCorner);
            AssertCameraAt(camera, World.CurrentRegion.WorldBounds.min.x + halfWidth, HomeFramedY);
        }

        [UnityTest]
        public IEnumerator ExpandedHome_ExitAndReturn_StaysLarge()
        {
            yield return LoadHomeAtLevel(false, _entry, ExpandedLevel);
            Time.timeScale = FastTimeScale;
            AssertLargeHome();

            // 문으로 걸어 나간다.
            yield return WalkToCell(_door);
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id, "문으로 걸어 나가 Farm 에 서지 않았다");

            // 집의 문으로 걸어 들어온다.
            RegionPortal homeDoor = FindPortalTo(PlayModeTestHelpers.HomeRegionId);
            yield return WalkToCell(World.CurrentRegion.WorldToCell(homeDoor.transform.position));
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "집으로 걸어 들어오지 않았다");

            AssertLargeHome();
            Assert.AreEqual(_entry, PlayerCell, "문 앞에 서야 한다");
            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "나갔다 들어왔더니 단계가 바뀌었다");
        }

        [UnityTest]
        public IEnumerator FurnishedHome_ExitAndReturnThroughDoor_RepaintsPiecesAndBlocksCells()
        {
            yield return LoadHome(
                false,
                _entry,
                null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(
                    BaseLevel,
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.ChairItemId, _chairCell.x, _chairCell.y),
                    PlayModeTestHelpers.PieceJson(PlayModeTestHelpers.RugItemId, _rugCell.x, _rugCell.y)));
            Time.timeScale = FastTimeScale;
            AssertFurnishedHome();
            Region before = World.CurrentRegion;

            // 문으로 걸어 나간다.
            yield return WalkToCell(_door);
            Assert.AreEqual(FarmRegionId, World.CurrentRegion.Id, "문으로 걸어 나가 Farm 에 서지 않았다");

            // 집의 문으로 걸어 들어온다. 이 길에서는 집에 들어온 알림이 전환 중에 온다 (WarpTo 와 다르다).
            RegionPortal homeDoor = FindPortalTo(PlayModeTestHelpers.HomeRegionId);
            yield return WalkToCell(World.CurrentRegion.WorldToCell(homeDoor.transform.position));
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "집으로 걸어 들어오지 않았다");

            // 새로 뜬 집에 조각이 다시 그려지고 칸이 다시 막힌다.
            Assert.AreNotSame(before, World.CurrentRegion, "전제: 집이 새로 떴다");
            Assert.AreEqual(_entry, PlayerCell, "문 앞에 서야 한다");
            AssertFurnishedHome();

            // 문으로 드나든 뒤에 껐다 켜도 그대로다 (들어올 때 화면이 가려진 동안 저장됐다).
            // 문을 지날 때 이미 같은 내용이 저장돼 있으면 SaveNow 는 false 를 돌려주므로 반환값은 보지 않는다.
            Saver.SaveNow();
            yield return Relaunch(SceneNames.Game);
            Assert.AreEqual(_entry, PlayerCell, "껐다 켜니 문 앞이 아니다");
            AssertFurnishedHome();
            Assert.AreEqual(0, DecorWarningCount, "문으로 드나들고 다시 켜는 동안 꾸미기의 경고가 났다");
        }

        [UnityTest]
        public IEnumerator ExpandRegion_UnknownRegionOrNoLargePrefab_LogsErrorAndReturnsFalse()
        {
            yield return LoadGame();
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromHomeSpawnId));
            int farmWidth = World.CurrentRegion.WalkGrid.Width;

            LogAssert.Expect(LogType.Error, new Regex(NoLargePrefabPattern + UnknownRegionId));
            Assert.IsFalse(World.ExpandRegion(UnknownRegionId), "월드에 없는 지역이 넓혀졌다");
            LogAssert.Expect(LogType.Error, new Regex(NoLargePrefabPattern + FarmRegionId));
            Assert.IsFalse(World.ExpandRegion(FarmRegionId), "넓힌 프리팹이 없는 지역이 넓혀졌다");

            // 다시 띄워도 그대로다.
            Assert.IsTrue(World.WarpTo(VillageRegionId, StartSpawnId));
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromHomeSpawnId));
            Assert.AreEqual(FarmPrefabName, World.CurrentRegion.name, "거절했는데 다른 프리팹이 떴다");
            Assert.AreEqual(farmWidth, World.CurrentRegion.WalkGrid.Width, "거절했는데 Farm 의 폭이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator ExpandRegion_WhileInsideHome_KeepsInstanceUntilNextEntry()
        {
            yield return LoadHomeAtLevel(true, _entry, BaseLevel);
            Region before = World.CurrentRegion;
            Assert.AreEqual(HomePrefabName, before.name, "전제: 처음 집이 떠 있다");

            Assert.IsTrue(World.ExpandRegion(PlayModeTestHelpers.HomeRegionId), "집이 넓혀지지 않았다");
            Assert.IsTrue(World.ExpandRegion(PlayModeTestHelpers.HomeRegionId), "같은 지역으로 두 번 불러도 된다");

            // 떠 있는 인스턴스는 바꾸지 않는다.
            Assert.AreSame(before, World.CurrentRegion, "떠 있는 집이 갈아 끼워졌다");
            Assert.AreEqual(PlayModeTestHelpers.HomeWidth, World.CurrentRegion.WalkGrid.Width, "떠 있는 집의 폭이 바뀌었다");

            // 다음에 띄울 때부터 넓힌 프리팹이다.
            Assert.IsTrue(World.WarpTo(FarmRegionId, FromHomeSpawnId));
            Assert.IsTrue(World.WarpTo(PlayModeTestHelpers.HomeRegionId, FromFarmSpawnId));
            AssertLargeHome();
            Assert.AreEqual(_entry, PlayerCell, "문 앞에 서야 한다");
        }

        [UnityTest]
        public IEnumerator ForcedSleep_OutsideWithExpandedHome_WakesInLargeHome()
        {
            yield return LoadWild(
                false,
                VillageRegionId,
                _villageStart,
                SeededDay,
                SeededMinute,
                null,
                PlayModeTestHelpers.DecorSectionId,
                PlayModeTestHelpers.DecorJson(ExpandedLevel));
            Assert.AreEqual(VillageRegionId, World.CurrentRegion.Id, "전제: 마을이다");
            Assert.AreEqual(ExpandedLevel, Decor.HomeLevel, "전제: 넓힌 집의 저장이다");

            yield return SleepToSummary();
            yield return DismissSummary();

            AssertLargeHome();
            Assert.AreEqual(_bedSide, PlayerCell, "깨는 자리가 침대 옆이 아니다");
        }

        // 그 단계의 빈 집을 심고 집의 그 칸에서 시작한다. 가방은 진짜 시작 가방이다.
        private IEnumerator LoadHomeAtLevel(bool isFrozen, Vector2Int catCell, int homeLevel)
        {
            return LoadHome(
                isFrozen, catCell, null, PlayModeTestHelpers.DecorSectionId, PlayModeTestHelpers.DecorJson(homeLevel));
        }

        // 지금 지역이 넓힌 집이다: 지역 id 는 Home 그대로고, 넓힌 프리팹의 인스턴스고, 폭이 13 이다.
        private void AssertLargeHome()
        {
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "지역이 집이 아니다");
            Assert.AreEqual(HomeLargePrefabName, World.CurrentRegion.name, "넓힌 프리팹의 인스턴스가 아니다");
            Assert.AreEqual(PlayModeTestHelpers.HomeLargeWidth, World.CurrentRegion.WalkGrid.Width, "넓힌 집의 폭");
        }

        // 지금 지역이 조각 둘이 놓인 처음 집이다: 의자와 깔개가 모델, 그림, 길에 함께 있고, 의자의 칸은 막혔고 깔개의 칸은 걸을 수 있다.
        private void AssertFurnishedHome()
        {
            Assert.AreEqual(PlayModeTestHelpers.HomeRegionId, World.CurrentRegion.Id, "지역이 집이 아니다");
            Assert.AreEqual(PlayModeTestHelpers.HomeWidth, World.CurrentRegion.WalkGrid.Width, "처음 집의 폭");
            Assert.AreEqual(2, Decor.PieceCount, "조각의 수가 다르다");
            AssertPiece(_chairCell, PlayModeTestHelpers.ChairItemId);
            AssertPiece(_rugCell, PlayModeTestHelpers.RugItemId);
            Assert.IsFalse(World.CurrentRegion.WalkGrid.IsWalkable(_chairCell), "의자의 칸을 걸을 수 있다");
            Assert.IsTrue(World.CurrentRegion.WalkGrid.IsWalkable(_rugCell), "깔개의 칸을 걸을 수 없다");
        }

        private static void AssertCameraAt(Camera camera, float x, float y)
        {
            Assert.AreEqual(x, camera.transform.position.x, CameraTolerance, "카메라의 x");
            Assert.AreEqual(y, camera.transform.position.y, CameraTolerance, "카메라의 y");
        }

        // 지금 지역에서 대상 지역으로 이어지는 포털을 고른다 (Farm 에는 포털이 둘이다).
        private RegionPortal FindPortalTo(string targetRegionId)
        {
            RegionPortal[] portals = World.CurrentRegion.GetComponentsInChildren<RegionPortal>();
            for (int i = 0; i < portals.Length; i++)
            {
                if (portals[i].TargetRegionId == targetRegionId)
                {
                    return portals[i];
                }
            }

            Assert.Fail("지역 " + World.CurrentRegion.Id + " 에 " + targetRegionId + " 로 가는 포털이 없다");
            return null;
        }
    }
}
