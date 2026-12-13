using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Tests
{
    /// <summary>
    /// 걷는 중의 탭이 고양이를 앞뒤로 떨게 하지 않는지 본다 (M10c S1). 탭은 화면 탭과 같은 경로(RequestTapAt)로 준다.
    /// 탭 사이와 걷기는 실제 시간이다 (timeScale 1).
    /// </summary>
    public sealed class TapWalkTests : SceneTestBase
    {
        // 광클: 0.05초 간격으로 열 번.
        private const int RapidTapCount = 10;
        private const float RapidTapSeconds = 0.05f;

        // 첫 탭은 이만큼(칸) 앞이고, 광클은 그 칸과 바로 앞 칸을 번갈아 누른다 (목적지가 바뀌어 길을 다시 찾게 한다).
        private const int FarTapCells = 6;
        private const int RequiredOpenCells = FarTapCells + 1;
        private const int MaxScanCells = 12;

        // 선분의 가운데쯤에서 탭하려고 기다리는 거리 (칸에 대한 비율).
        private const float MidSegmentMin = 0.25f;
        private const float MidSegmentMax = 0.75f;

        // 먹기 탭을 시험할 때 걸어가는 거리 (칸).
        private const int ShortWalkCells = 3;

        // 뒤로 간 것으로 보지 않는 오차 (월드 단위, 한 프레임).
        private const float BackwardTolerance = 0.0001f;

        // 열 번 탭하는 동안 적어도 이만큼(칸)은 앞으로 간다.
        private const float MinProgressCells = 1f;

        // 선 뒤에 지역이 바뀌지 않는지 더 보는 실제 시간.
        private const float SettleSeconds = 0.5f;

        private const float ArriveTolerance = 0.01f;
        private const int OneDish = 1;

        private static readonly Vector2Int[] s_directions =
        {
            Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down,
        };

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        [UnityTest]
        public IEnumerator TapCell_RapidTapsWhileWalking_NeverReversesDirection()
        {
            yield return LoadGame();
            Time.timeScale = 1f;
            Region region = World.CurrentRegion;
            Vector2Int start = PlayerCell;
            Vector2Int direction = FindOpenDirection(region, start, RequiredOpenCells);
            Vector2 forward = new Vector2(direction.x, direction.y);
            float cellSize = CellSize(region);

            Assert.IsTrue(TapCell(start + direction * FarTapCells), "전제: 첫 탭이 받아들여지지 않았다");
            Vector3 origin = Player.transform.position;
            yield return PlayModeTestHelpers.WaitUntil(
                () => Vector3.Distance(Player.transform.position, origin) > cellSize * MidSegmentMin, "첫 칸 사이로 들어섬");

            Vector3 previous = Player.transform.position;
            Vector3 tapsBegan = previous;
            for (int tap = 0; tap < RapidTapCount; tap++)
            {
                int cells = tap % 2 == 0 ? FarTapCells : FarTapCells - 1;
                Assert.IsTrue(TapCell(start + direction * cells), "광클의 탭이 받아들여지지 않았다: " + tap);

                float until = Time.realtimeSinceStartup + RapidTapSeconds;
                while (Time.realtimeSinceStartup < until)
                {
                    yield return null;
                    Vector3 now = Player.transform.position;
                    float step = Vector2.Dot((Vector2)(now - previous), forward);
                    Assert.GreaterOrEqual(step, -BackwardTolerance, "광클 중에 고양이가 뒤로 걸었다 (탭 " + tap + ")");
                    previous = now;
                }
            }

            float progress = Vector2.Dot((Vector2)(Player.transform.position - tapsBegan), forward);
            Assert.Greater(progress, cellSize * MinProgressCells, "광클 중에 앞으로 가지 않았다");
        }

        [UnityTest]
        public IEnumerator TapSelf_EatWhileWalking_StopsOnHeadingCell()
        {
            yield return LoadKitchen(false, BagWithDish());
            Time.timeScale = 1f;
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            Region region = World.CurrentRegion;
            Vector2Int start = PlayerCell;
            Vector2Int direction = FindOpenDirection(region, start, ShortWalkCells);

            Assert.IsTrue(Player.RequestMoveTo(region.CellToWorld(start + direction * ShortWalkCells)), "전제: 걷지 않는다");
            Vector3 from = default;
            Vector3 to = default;
            yield return PlayModeTestHelpers.WaitUntil(
                () => Mover.TryGetSegment(out from, out to) && IsMidSegment(from, to), "칸 사이에 들어섬");
            Vector2Int heading = region.WorldToCell(to);

            Assert.IsTrue(TapSelf(), "제자리 먹기 탭이 받아들여지지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "선다");

            Assert.AreEqual(OneDish - 1, Bag.CountOf(PlayModeTestHelpers.FishSkewerItemId), "전제: 먹지 않았다");
            AssertAtCellCenter(region, heading, "칸 사이가 아니라 향하던 칸에 서야 한다");
        }

        [UnityTest]
        public IEnumerator TapSelf_EatWhileWalkingIntoPortal_StopsOnDepartedCellWithoutLeaving()
        {
            yield return LoadKitchen(false, BagWithDish());
            Time.timeScale = 1f;
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            Region home = World.CurrentRegion;
            RegionPortal portal = Object.FindAnyObjectByType<RegionPortal>();
            Assert.IsNotNull(portal, "전제: 집에 문이 없다");
            Vector2Int portalCell = home.WorldToCell(portal.transform.position);

            Assert.IsTrue(Player.RequestMoveTo(portal.transform.position), "전제: 문으로 걷지 않는다");
            Vector3 from = default;
            Vector3 to = default;
            yield return PlayModeTestHelpers.WaitUntil(
                () => Mover.TryGetSegment(out from, out to) && home.WorldToCell(to) == portalCell && IsMidSegment(from, to),
                "문 칸으로 가는 칸 사이에 들어섬");
            Vector2Int departed = home.WorldToCell(from);

            Assert.IsTrue(TapSelf(), "제자리 먹기 탭이 받아들여지지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "선다");
            yield return PlayModeTestHelpers.WaitForRealSeconds(SettleSeconds);

            Assert.AreSame(home, World.CurrentRegion, "문 칸에 서서 지역이 바뀌었다");
            Assert.IsFalse(World.IsTransitioning, "문 칸에 서서 전환이 시작됐다");
            AssertAtCellCenter(home, departed, "문 칸이 아니라 떠난 칸으로 돌아가 서야 한다");
        }

        [UnityTest]
        public IEnumerator TapSameDestination_AfterEatCutTheWalk_WalksOnToIt()
        {
            // M10c R1: 먹기(그 자리 일)가 걷던 길을 향하던 칸에서 자른 뒤에도 옛 목적지가 기억에 남아, 같은 곳을 곧바로 다시 탭하면 삼켰다.
            yield return LoadKitchen(false, BagWithDish());
            Time.timeScale = 1f;
            SelectItem(PlayModeTestHelpers.FishSkewerItemId);
            Region region = World.CurrentRegion;
            Vector2Int start = PlayerCell;
            Vector2Int direction = FindOpenDirection(region, start, ShortWalkCells);
            Vector2Int destination = start + direction * ShortWalkCells;

            Assert.IsTrue(Player.RequestMoveTo(region.CellToWorld(destination)), "전제: 걷지 않는다");
            Vector3 from = default;
            Vector3 to = default;
            yield return PlayModeTestHelpers.WaitUntil(
                () => Mover.TryGetSegment(out from, out to) && IsMidSegment(from, to), "칸 사이에 들어섬");
            Assert.IsTrue(TapSelf(), "제자리 먹기 탭이 받아들여지지 않았다");
            Assert.IsTrue(Mover.IsMoving, "전제: 먹은 뒤 향하던 칸까지 걷는 중이다");

            // 걷는 중에 같은 목적지를 다시 탭한다. 잘린 길의 끝(향하던 칸)이 아니라 그 목적지까지 간다.
            Assert.IsTrue(TapCell(destination), "같은 목적지의 탭이 받아들여지지 않았다");
            yield return PlayModeTestHelpers.WaitUntil(() => !Mover.IsMoving, "선다");

            AssertAtCellCenter(region, destination, "다시 탭한 목적지까지 가야 한다");
        }

        private static string BagWithDish()
        {
            return PlayModeTestHelpers.StarterBagJson(
                PlayModeTestHelpers.SlotJson(PlayModeTestHelpers.FishSkewerItemId, OneDish));
        }

        // 고양이가 선분의 가운데쯤에 있으면 true. 선분의 길이에 대한 비율로 본다 (대각선도 같다).
        private bool IsMidSegment(Vector3 from, Vector3 to)
        {
            float length = Vector3.Distance(from, to);
            float walked = Vector3.Distance(from, Player.transform.position);
            return length > 0f && walked > length * MidSegmentMin && walked < length * MidSegmentMax;
        }

        private static float CellSize(Region region)
        {
            return Vector3.Distance(region.CellToWorld(Vector2Int.zero), region.CellToWorld(Vector2Int.right));
        }

        // 막히지 않은 칸이 가장 길게 이어진 방향. 그 길이가 required 보다 짧으면 실패한다.
        private static Vector2Int FindOpenDirection(Region region, Vector2Int start, int required)
        {
            WalkGrid grid = region.WalkGrid;
            Vector2Int best = Vector2Int.zero;
            int bestCount = -1;
            for (int d = 0; d < s_directions.Length; d++)
            {
                int count = 0;
                while (count < MaxScanCells && grid.IsWalkable(start + s_directions[d] * (count + 1))
                       && !region.TryGetPortalAt(start + s_directions[d] * (count + 1), out RegionPortal _))
                {
                    count++;
                }

                if (count > bestCount)
                {
                    bestCount = count;
                    best = s_directions[d];
                }
            }

            Assert.GreaterOrEqual(bestCount, required, "전제: 시작 칸에서 곧게 걸을 수 있는 방향이 없다");
            return best;
        }

        private void AssertAtCellCenter(Region region, Vector2Int cell, string message)
        {
            Vector3 expected = region.CellToWorld(cell);
            Vector3 actual = Player.transform.position;
            Assert.AreEqual(expected.x, actual.x, ArriveTolerance, message + " (x)");
            Assert.AreEqual(expected.y, actual.y, ArriveTolerance, message + " (y)");
        }
    }
}
