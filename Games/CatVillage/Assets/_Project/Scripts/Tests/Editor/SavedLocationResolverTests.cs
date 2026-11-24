using System;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    /// <summary>불러온 칸을 그대로 쓰는지, 쓸 수 없으면 어디로 물러나는지 문자열 격자로 확인한다.</summary>
    public sealed class SavedLocationResolverTests
    {
        // 맨 윗줄이 y 가 가장 큰 줄이다. '.' 은 걸을 수 있는 칸, '#' 은 막힌 칸. 왼쪽 아래 칸이 (0, 0) 이다.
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

        private static WalkGrid CreateOpenGrid()
        {
            return CreateGrid(
                ".....",
                ".....",
                ".....",
                ".....",
                ".....");
        }

        private static int ChebyshevDistance(Vector2Int a, Vector2Int b)
        {
            return Math.Max(Math.Abs(a.x - b.x), Math.Abs(a.y - b.y));
        }

        [Test]
        public void TryResolve_WalkableCell_ReturnsSameCell()
        {
            WalkGrid grid = CreateOpenGrid();
            var savedCell = new Vector2Int(3, 1);
            var anchor = new Vector2Int(0, 0);

            bool resolved = SavedLocationResolver.TryResolve(
                grid, new GridPathfinder(), savedCell, anchor, out Vector2Int cell);

            Assert.IsTrue(resolved);
            Assert.AreEqual(savedCell, cell);
        }

        [Test]
        public void TryResolve_BlockedCell_ReturnsNearestWalkable()
        {
            WalkGrid grid = CreateGrid(
                ".....",
                "..#..",
                ".....");
            var savedCell = new Vector2Int(2, 1);
            var anchor = new Vector2Int(0, 1);
            Assert.IsFalse(grid.IsWalkable(savedCell), "테스트 지도의 저장 칸은 막혀 있어야 한다");

            bool resolved = SavedLocationResolver.TryResolve(
                grid, new GridPathfinder(), savedCell, anchor, out Vector2Int cell);

            Assert.IsTrue(resolved);
            Assert.IsTrue(grid.IsWalkable(cell), "물러난 칸이 걸을 수 없다: " + cell);
            Assert.AreEqual(1, ChebyshevDistance(savedCell, cell), "바로 옆 칸으로 물러나야 한다: " + cell);

            // 거리가 같은 이웃 가운데 anchor 에 가까운 쪽이다.
            Assert.AreEqual(new Vector2Int(1, 1), cell);
        }

        [Test]
        public void TryResolve_CellOutsideGrid_ReturnsNearestWithinRadius()
        {
            WalkGrid grid = CreateOpenGrid();

            // 오른쪽 가장자리(x = 4)에서 세 칸 벗어났다.
            var savedCell = new Vector2Int(7, 2);
            var anchor = new Vector2Int(0, 0);
            Assert.IsFalse(grid.InBounds(savedCell));

            bool resolved = SavedLocationResolver.TryResolve(
                grid, new GridPathfinder(), savedCell, anchor, out Vector2Int cell);

            Assert.IsTrue(resolved);
            Assert.AreEqual(new Vector2Int(4, 2), cell);
        }

        [Test]
        public void TryResolve_NothingWithinRadius_ReturnsFalse()
        {
            WalkGrid grid = CreateOpenGrid();

            bool resolved = SavedLocationResolver.TryResolve(
                grid, new GridPathfinder(), new Vector2Int(500, 500), new Vector2Int(0, 0), out _);

            Assert.IsFalse(resolved);
        }

        [Test]
        public void TryResolve_CellCutOffFromAnchor_ReturnsFalse()
        {
            WalkGrid grid = CreateGrid(
                "..#..",
                "..#..",
                "..#..");
            var savedCell = new Vector2Int(4, 1);
            var anchor = new Vector2Int(0, 1);
            Assert.IsTrue(grid.IsWalkable(savedCell), "테스트 지도의 저장 칸은 걸을 수 있어야 한다");
            Assert.IsTrue(grid.IsWalkable(anchor), "테스트 지도의 anchor 는 걸을 수 있어야 한다");

            bool resolved = SavedLocationResolver.TryResolve(
                grid, new GridPathfinder(), savedCell, anchor, out _);

            Assert.IsFalse(resolved, "벽 너머의 칸은 걸을 수 있어도 쓸 수 없다");
        }

        [Test]
        public void TryResolve_NullArguments_Throw()
        {
            WalkGrid grid = CreateOpenGrid();
            var pathfinder = new GridPathfinder();
            var savedCell = new Vector2Int(1, 1);
            var anchor = new Vector2Int(0, 0);

            Assert.Throws<ArgumentNullException>(
                () => SavedLocationResolver.TryResolve(null, pathfinder, savedCell, anchor, out _));
            Assert.Throws<ArgumentNullException>(
                () => SavedLocationResolver.TryResolve(grid, null, savedCell, anchor, out _));
        }
    }
}
