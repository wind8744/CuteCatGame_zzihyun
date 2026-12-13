using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatVillage.Editor.Tests
{
    public sealed class GridPathfinderTests
    {
        // 맨 윗줄이 y 가 가장 큰 줄이다. '.' 은 걸을 수 있는 칸, '#' 은 막힌 칸.
        private static WalkGrid CreateGrid(params string[] rows)
        {
            int height = rows.Length;
            int width = rows[0].Length;
            var grid = new WalkGrid(Vector2Int.zero, width, height);

            for (int row = 0; row < height; row++)
            {
                Assert.AreEqual(width, rows[row].Length, "테스트 지도의 줄 길이가 다르다");
                for (int x = 0; x < width; x++)
                {
                    grid.SetWalkable(new Vector2Int(x, height - 1 - row), rows[row][x] == '.');
                }
            }

            return grid;
        }

        private static void AssertValidPath(WalkGrid grid, Vector2Int start, Vector2Int goal, List<Vector2Int> path)
        {
            Assert.IsNotEmpty(path);
            Assert.AreEqual(goal, path[path.Count - 1], "길의 끝이 목적지가 아니다");

            Vector2Int previous = start;
            foreach (Vector2Int cell in path)
            {
                Assert.IsTrue(grid.IsWalkable(cell), "막힌 칸을 지나간다: " + cell);

                int dx = Math.Abs(cell.x - previous.x);
                int dy = Math.Abs(cell.y - previous.y);
                Assert.IsTrue(dx <= 1 && dy <= 1 && dx + dy > 0, "이웃하지 않은 칸으로 건너뛴다: " + previous + " -> " + cell);

                if (dx == 1 && dy == 1)
                {
                    Assert.IsTrue(
                        grid.IsWalkable(new Vector2Int(cell.x, previous.y))
                        && grid.IsWalkable(new Vector2Int(previous.x, cell.y)),
                        "막힌 칸의 모서리를 가로지른다: " + previous + " -> " + cell);
                }

                previous = cell;
            }
        }

        [Test]
        public void TryFindPath_OpenGrid_ReturnsShortestDiagonalPath()
        {
            WalkGrid grid = CreateGrid(
                ".....",
                ".....",
                ".....",
                ".....",
                ".....");
            var path = new List<Vector2Int>();

            bool found = new GridPathfinder().TryFindPath(grid, new Vector2Int(0, 0), new Vector2Int(4, 4), path);

            Assert.IsTrue(found);
            Assert.AreEqual(4, path.Count);
            AssertValidPath(grid, new Vector2Int(0, 0), new Vector2Int(4, 4), path);
        }

        [Test]
        public void TryFindPath_StartEqualsGoal_ReturnsTrueWithEmptyPath()
        {
            WalkGrid grid = CreateGrid("...");
            var path = new List<Vector2Int> { new Vector2Int(9, 9) };

            bool found = new GridPathfinder().TryFindPath(grid, new Vector2Int(1, 0), new Vector2Int(1, 0), path);

            Assert.IsTrue(found);
            Assert.IsEmpty(path);
        }

        [Test]
        public void TryFindPath_WallWithGap_GoesThroughGap()
        {
            WalkGrid grid = CreateGrid(
                "..#..",
                "..#..",
                "..#..",
                ".....",
                "..#..");
            var start = new Vector2Int(0, 4);
            var goal = new Vector2Int(4, 4);
            var path = new List<Vector2Int>();

            bool found = new GridPathfinder().TryFindPath(grid, start, goal, path);

            Assert.IsTrue(found);
            AssertValidPath(grid, start, goal, path);
            CollectionAssert.Contains(path, new Vector2Int(2, 1), "벽의 틈을 지나가야 한다");
        }

        [Test]
        public void TryFindPath_GoalEnclosedByWalls_ReturnsFalse()
        {
            WalkGrid grid = CreateGrid(
                ".....",
                ".###.",
                ".#.#.",
                ".###.",
                ".....");
            var path = new List<Vector2Int>();

            bool found = new GridPathfinder().TryFindPath(grid, new Vector2Int(0, 0), new Vector2Int(2, 2), path);

            Assert.IsFalse(found);
            Assert.IsEmpty(path);
        }

        [Test]
        public void TryFindPath_BlockedGoal_ReturnsFalse()
        {
            WalkGrid grid = CreateGrid("..#");
            var path = new List<Vector2Int>();

            Assert.IsFalse(new GridPathfinder().TryFindPath(grid, new Vector2Int(0, 0), new Vector2Int(2, 0), path));
        }

        [Test]
        public void TryFindPath_BlockedStart_ReturnsFalse()
        {
            WalkGrid grid = CreateGrid("#..");
            var path = new List<Vector2Int>();

            Assert.IsFalse(new GridPathfinder().TryFindPath(grid, new Vector2Int(0, 0), new Vector2Int(2, 0), path));
        }

        [Test]
        public void TryFindPath_GoalOutOfBounds_ReturnsFalse()
        {
            WalkGrid grid = CreateGrid("...");
            var path = new List<Vector2Int>();

            Assert.IsFalse(new GridPathfinder().TryFindPath(grid, new Vector2Int(0, 0), new Vector2Int(5, 0), path));
        }

        [Test]
        public void TryFindPath_DiagonalPastBlockedCorner_GoesAroundCorner()
        {
            WalkGrid grid = CreateGrid(
                ".#",
                "..");
            var start = new Vector2Int(1, 0);
            var goal = new Vector2Int(0, 1);
            var path = new List<Vector2Int>();

            bool found = new GridPathfinder().TryFindPath(grid, start, goal, path);

            Assert.IsTrue(found);
            Assert.AreEqual(2, path.Count, "대각선으로 가로지르지 않고 두 걸음에 가야 한다");
            AssertValidPath(grid, start, goal, path);
        }

        [Test]
        public void TryFindPath_ReusedInstance_ReturnsSameResultEachTime()
        {
            WalkGrid grid = CreateGrid(
                "....#....",
                "....#....",
                ".........",
                "....#....");
            var start = new Vector2Int(0, 3);
            var goal = new Vector2Int(8, 3);
            var pathfinder = new GridPathfinder();
            var first = new List<Vector2Int>();
            var second = new List<Vector2Int>();
            var back = new List<Vector2Int>();

            Assert.IsTrue(pathfinder.TryFindPath(grid, start, goal, first));
            Assert.IsTrue(pathfinder.TryFindPath(grid, goal, start, back));
            Assert.IsTrue(pathfinder.TryFindPath(grid, start, goal, second));

            CollectionAssert.AreEqual(first, second);
            AssertValidPath(grid, goal, start, back);
        }

        [Test]
        public void TryFindPath_GridWithOffsetOrigin_FindsPath()
        {
            var grid = new WalkGrid(new Vector2Int(-3, -2), 4, 3);
            for (int y = -2; y < 1; y++)
            {
                for (int x = -3; x < 1; x++)
                {
                    grid.SetWalkable(new Vector2Int(x, y), true);
                }
            }

            var start = new Vector2Int(-3, -2);
            var goal = new Vector2Int(0, 0);
            var path = new List<Vector2Int>();

            Assert.IsTrue(new GridPathfinder().TryFindPath(grid, start, goal, path));
            AssertValidPath(grid, start, goal, path);
        }

        [Test]
        public void TryFindNearestWalkable_WalkableTarget_ReturnsTarget()
        {
            WalkGrid grid = CreateGrid("...");

            bool found = GridPathfinder.TryFindNearestWalkable(
                grid, new Vector2Int(1, 0), new Vector2Int(0, 0), 3, out Vector2Int result);

            Assert.IsTrue(found);
            Assert.AreEqual(new Vector2Int(1, 0), result);
        }

        [Test]
        public void TryFindNearestWalkable_BlockedTarget_ReturnsAdjacentCellNearestToReference()
        {
            WalkGrid grid = CreateGrid(
                ".....",
                "..#..",
                ".....");
            var target = new Vector2Int(2, 1);

            bool fromLeft = GridPathfinder.TryFindNearestWalkable(grid, target, new Vector2Int(0, 1), 3, out Vector2Int left);
            bool fromRight = GridPathfinder.TryFindNearestWalkable(grid, target, new Vector2Int(4, 1), 3, out Vector2Int right);

            Assert.IsTrue(fromLeft);
            Assert.IsTrue(fromRight);
            Assert.AreEqual(new Vector2Int(1, 1), left);
            Assert.AreEqual(new Vector2Int(3, 1), right);
        }

        [Test]
        public void TryFindNearestWalkable_NothingWithinRadius_ReturnsFalse()
        {
            WalkGrid grid = CreateGrid(
                "#####.",
                "#####.",
                "#####.");

            bool found = GridPathfinder.TryFindNearestWalkable(
                grid, new Vector2Int(0, 1), new Vector2Int(0, 0), 2, out _);

            Assert.IsFalse(found);
        }

        [Test]
        public void TryFindPath_BlockedCellsOnStraightPath_GoesAround()
        {
            WalkGrid grid = CreateGrid(
                ".....",
                ".....",
                ".....");
            var occupancy = new CellOccupancy();
            int self = occupancy.Register();
            int other = occupancy.Register();
            occupancy.Set(other, new Vector2Int(2, 1), new Vector2Int(2, 1));
            var path = new List<Vector2Int>();

            bool found = new GridPathfinder().TryFindPath(
                grid, new Vector2Int(0, 1), new Vector2Int(4, 1), path, new OccupiedCells(occupancy, self));

            Assert.IsTrue(found);
            AssertValidPath(grid, new Vector2Int(0, 1), new Vector2Int(4, 1), path);
            CollectionAssert.DoesNotContain(path, new Vector2Int(2, 1), "남이 선 칸을 지나간다");
        }

        [Test]
        public void TryFindPath_OwnCellsAndGoal_AreNotBlocked()
        {
            WalkGrid grid = CreateGrid(".....");
            var occupancy = new CellOccupancy();
            int self = occupancy.Register();
            int other = occupancy.Register();
            occupancy.Set(self, new Vector2Int(1, 0), new Vector2Int(2, 0));
            occupancy.Set(other, new Vector2Int(4, 0), new Vector2Int(4, 0));
            var path = new List<Vector2Int>();

            bool found = new GridPathfinder().TryFindPath(
                grid, new Vector2Int(0, 0), new Vector2Int(4, 0), path, new OccupiedCells(occupancy, self));

            // 제 칸은 막지 않고, 목적지는 남이 서 있어도 길의 끝으로 쓴다.
            Assert.IsTrue(found);
            CollectionAssert.AreEqual(
                new[] { new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0), new Vector2Int(4, 0) }, path);
        }

        [Test]
        public void TryFindPath_CorridorBlockedByOther_ReturnsFalseButPlainPathExists()
        {
            WalkGrid grid = CreateGrid(".....");
            var occupancy = new CellOccupancy();
            int self = occupancy.Register();
            int other = occupancy.Register();
            occupancy.Set(other, new Vector2Int(2, 0), new Vector2Int(2, 0));
            var path = new List<Vector2Int>();
            var pathfinder = new GridPathfinder();

            Assert.IsFalse(pathfinder.TryFindPath(
                grid, new Vector2Int(0, 0), new Vector2Int(4, 0), path, new OccupiedCells(occupancy, self)));
            Assert.IsTrue(pathfinder.TryFindPath(grid, new Vector2Int(0, 0), new Vector2Int(4, 0), path), "덧씌우지 않은 길은 그대로다");
        }

        [Test]
        public void TryFindPath_WithBlockedCells_DoesNotAllocate()
        {
            WalkGrid grid = CreateGrid(
                "........",
                "........",
                "........",
                "........");
            var occupancy = new CellOccupancy();
            int self = occupancy.Register();
            int other = occupancy.Register();
            occupancy.Set(other, new Vector2Int(3, 1), new Vector2Int(3, 2));
            var path = new List<Vector2Int>(grid.CellCount);
            var pathfinder = new GridPathfinder();
            TestDelegate measured = () =>
            {
                pathfinder.TryFindPath(
                    grid, new Vector2Int(0, 1), new Vector2Int(7, 2), path, new OccupiedCells(occupancy, self));
            };
            measured();

            Assert.That(measured, Is.Not.AllocatingGCMemory());
        }
    }
}
