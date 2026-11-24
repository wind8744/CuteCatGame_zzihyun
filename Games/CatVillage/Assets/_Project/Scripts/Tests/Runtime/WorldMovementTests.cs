using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using CatGames.CatVillage.Core;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CatGames.CatVillage.Tests
{
    public sealed class WorldMovementTests
    {
        private const float TestTimeScale = 8f;
        private const float ArriveTolerance = 0.01f;
        private const string StartSpawnId = "Start";
        private const string FromFarmSpawnId = "FromFarm";
        private const string CaptureDirectoryVariable = "CATVILLAGE_CAPTURE_DIR";
        private const int CaptureWidth = 1334;
        private const int CaptureHeight = 750;

        private WorldController _world;
        private PlayerController _player;
        private CatMover _mover;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = TestTimeScale;
            yield return LoadGameScene();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator Start_PlacesPlayerOnStartSpawnOfStartRegion()
        {
            Region region = _world.CurrentRegion;

            Assert.IsNotNull(region);
            Assert.IsTrue(region.TryGetSpawnPosition(StartSpawnId, out Vector3 spawn));
            AssertAt(spawn, _player.transform.position);
            Assert.IsTrue(region.WalkGrid.IsWalkable(region.WorldToCell(_player.transform.position)));
            yield break;
        }

        [UnityTest]
        public IEnumerator RequestMoveTo_WalkableCell_ArrivesWithoutEnteringBlockedCells()
        {
            Region region = _world.CurrentRegion;
            Assert.IsTrue(region.TryGetSpawnPosition(FromFarmSpawnId, out Vector3 target));

            Assert.IsTrue(_player.RequestMoveTo(target), "걸을 수 있는 칸인데 길을 찾지 못했다");
            Assert.IsTrue(_mover.IsMoving);

            yield return WalkUntilStopped(region);

            AssertAt(target, _player.transform.position);
            Assert.AreSame(region, _world.CurrentRegion, "포털이 아닌 칸인데 지역이 바뀌었다");
        }

        [UnityTest]
        public IEnumerator RequestMoveTo_BlockedCell_StopsOnNeighbouringWalkableCell()
        {
            Region region = _world.CurrentRegion;
            Vector2Int blocked = FindReachableBlockedCell(region);

            Assert.IsTrue(_player.RequestMoveTo(region.CellToWorld(blocked)));
            yield return WalkUntilStopped(region);

            Vector2Int finalCell = region.WorldToCell(_player.transform.position);
            Assert.IsTrue(region.WalkGrid.IsWalkable(finalCell));
            Assert.AreEqual(
                1,
                Mathf.Max(Mathf.Abs(finalCell.x - blocked.x), Mathf.Abs(finalCell.y - blocked.y)),
                "막힌 칸 바로 옆에서 멈춰야 한다");
        }

        [UnityTest]
        public IEnumerator RequestMoveTo_WhileMoving_ChangesDestination()
        {
            Region region = _world.CurrentRegion;
            Assert.IsTrue(region.TryGetSpawnPosition(FromFarmSpawnId, out Vector3 farTarget));
            Assert.IsTrue(region.TryGetSpawnPosition(StartSpawnId, out Vector3 home));

            Assert.IsTrue(_player.RequestMoveTo(farTarget));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Vector3.Distance(_player.transform.position, home) > 2f, "출발 지점에서 벗어남");

            Assert.IsTrue(_player.RequestMoveTo(home));
            yield return WalkUntilStopped(region);

            AssertAt(home, _player.transform.position);
        }

        [UnityTest]
        public IEnumerator WalkingOntoPortal_MovesPlayerToTargetRegionSpawn()
        {
            Region startRegion = _world.CurrentRegion;
            RegionPortal portal = Object.FindAnyObjectByType<RegionPortal>();
            Assert.IsNotNull(portal, "시작 지역에 포털이 없다");
            string targetRegionId = portal.TargetRegionId;
            string targetSpawnId = portal.TargetSpawnId;
            string startRegionId = startRegion.Id;

            Assert.IsTrue(_player.RequestMoveTo(portal.transform.position));
            yield return PlayModeTestHelpers.WaitUntil(
                () => _world.CurrentRegion != null
                      && _world.CurrentRegion.Id == targetRegionId
                      && !_world.IsTransitioning,
                "지역이 " + targetRegionId + " 로 바뀜");

            Region newRegion = _world.CurrentRegion;
            Assert.AreNotEqual(startRegionId, newRegion.Id);
            Assert.IsTrue(newRegion.TryGetSpawnPosition(targetSpawnId, out Vector3 spawn));
            AssertAt(spawn, _player.transform.position);
            Assert.IsFalse(_mover.IsMoving);

            // 넘어온 지역에서도 다시 걸을 수 있어야 한다.
            Vector2Int nextCell = newRegion.WorldToCell(spawn) + Vector2Int.right;
            Assert.IsTrue(_player.RequestMoveTo(newRegion.CellToWorld(nextCell)));
            yield return WalkUntilStopped(newRegion);
            AssertAt(newRegion.CellToWorld(nextCell), _player.transform.position);
        }

        [UnityTest]
        public IEnumerator Capture_SavesScreenshotsWhenRequested()
        {
            string directory = Environment.GetEnvironmentVariable(CaptureDirectoryVariable);
            if (string.IsNullOrEmpty(directory))
            {
                Assert.Ignore(CaptureDirectoryVariable + " 환경 변수가 없어 화면 캡처를 건너뛴다");
            }

            Directory.CreateDirectory(directory);
            Region village = _world.CurrentRegion;
            yield return null;
            Capture(Path.Combine(directory, "1_village_start.png"));

            Assert.IsTrue(village.TryGetSpawnPosition(FromFarmSpawnId, out Vector3 nearPortal));
            Assert.IsTrue(_player.RequestMoveTo(nearPortal));
            yield return PlayModeTestHelpers.WaitUntil(
                () => Vector3.Distance(_player.transform.position, nearPortal) < 6f, "포털 근처까지 이동");
            Capture(Path.Combine(directory, "2_village_walking.png"));
            yield return WalkUntilStopped(village);

            RegionPortal portal = Object.FindAnyObjectByType<RegionPortal>();
            string targetRegionId = portal.TargetRegionId;
            Assert.IsTrue(_player.RequestMoveTo(portal.transform.position));
            yield return PlayModeTestHelpers.WaitUntil(
                () => _world.CurrentRegion.Id == targetRegionId && !_world.IsTransitioning, "지역 전환");
            yield return null;
            Capture(Path.Combine(directory, "3_farm_arrived.png"));
        }

        private IEnumerator LoadGameScene()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Game, LoadSceneMode.Single);
            yield return null;

            _world = Object.FindAnyObjectByType<WorldController>();
            _player = Object.FindAnyObjectByType<PlayerController>();
            Assert.IsNotNull(_world, "게임 씬에 WorldController 가 없다");
            Assert.IsNotNull(_player, "게임 씬에 PlayerController 가 없다");
            _mover = _player.GetComponent<CatMover>();
        }

        // 멈출 때까지 기다리면서, 걷는 동안 한 번도 막힌 칸에 들어가지 않는지 매 프레임 확인한다.
        private IEnumerator WalkUntilStopped(Region region)
        {
            float deadline = Time.realtimeSinceStartup + PlayModeTestHelpers.TimeoutSeconds;
            while (_mover.IsMoving)
            {
                Vector2Int cell = region.WorldToCell(_player.transform.position);
                Assert.IsTrue(region.WalkGrid.IsWalkable(cell), "걷는 도중 막힌 칸에 들어갔다: " + cell);

                if (Time.realtimeSinceStartup > deadline)
                {
                    Assert.Fail("제한 시간 안에 도착하지 못했다");
                }

                yield return null;
            }
        }

        // 바로 옆에 갈 수 있는 칸이 있는 막힌 칸을 하나 찾는다. 지도 배치가 바뀌어도 테스트가 유지된다.
        private Vector2Int FindReachableBlockedCell(Region region)
        {
            WalkGrid grid = region.WalkGrid;
            Vector2Int start = region.WorldToCell(_player.transform.position);
            var pathfinder = new GridPathfinder();
            var path = new List<Vector2Int>();

            for (int index = 0; index < grid.CellCount; index++)
            {
                Vector2Int cell = grid.FromIndex(index);
                if (grid.IsWalkable(cell))
                {
                    continue;
                }

                Vector2Int neighbour = cell + Vector2Int.down;
                if (neighbour != start && pathfinder.TryFindPath(grid, start, neighbour, path) && path.Count >= 3)
                {
                    return cell;
                }
            }

            Assert.Fail("갈 수 있는 이웃 칸이 있는 막힌 칸을 찾지 못했다");
            return default;
        }

        private static void AssertAt(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, ArriveTolerance, "x 좌표");
            Assert.AreEqual(expected.y, actual.y, ArriveTolerance, "y 좌표");
        }

        private void Capture(string path)
        {
            Camera camera = Camera.main;
            CameraFollow follow = camera.GetComponent<CameraFollow>();
            var renderTexture = new RenderTexture(CaptureWidth, CaptureHeight, 24);
            RenderTexture previousActive = RenderTexture.active;

            camera.targetTexture = renderTexture;
            follow.SnapToTarget();
            camera.Render();

            RenderTexture.active = renderTexture;
            var texture = new Texture2D(CaptureWidth, CaptureHeight, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, CaptureWidth, CaptureHeight), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());

            RenderTexture.active = previousActive;
            camera.targetTexture = null;
            follow.SnapToTarget();
            Object.Destroy(texture);
            renderTexture.Release();
            Object.Destroy(renderTexture);
        }
    }
}
