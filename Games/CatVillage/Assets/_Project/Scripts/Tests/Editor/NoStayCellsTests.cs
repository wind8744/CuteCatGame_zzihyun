using System;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    public sealed class NoStayCellsTests
    {
        // 맨 윗줄이 y 가 가장 큰 줄이다. '.' 은 걸을 수 있는 칸, '#' 은 막힌 칸.
        private static WalkGrid CreateGrid(params string[] rows)
        {
            int height = rows.Length;
            int width = rows[0].Length;
            var grid = new WalkGrid(Vector2Int.zero, width, height);
            for (int row = 0; row < height; row++)
            {
                for (int x = 0; x < width; x++)
                {
                    grid.SetWalkable(new Vector2Int(x, height - 1 - row), rows[row][x] == '.');
                }
            }

            return grid;
        }

        [Test]
        public void AddPortal_MiddleCell_MarksItAndEightNeighbors()
        {
            WalkGrid grid = CreateGrid(
                ".....",
                ".....",
                ".....",
                ".....",
                ".....");
            var cells = new NoStayCells(grid);

            cells.AddPortal(new Vector2Int(2, 2));

            Assert.AreEqual(9, cells.Count);
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    Assert.IsTrue(cells.Contains(new Vector2Int(2 + dx, 2 + dy)), "포털 둘레: " + dx + ", " + dy);
                }
            }

            Assert.IsFalse(cells.Contains(new Vector2Int(0, 0)), "두 칸 떨어진 칸");
            Assert.IsFalse(cells.Contains(new Vector2Int(4, 2)), "두 칸 떨어진 칸");
        }

        [Test]
        public void AddPortal_OnEdge_MarksOnlyCellsInsideTheGrid()
        {
            WalkGrid grid = CreateGrid(
                "...",
                "...",
                "...");
            var cells = new NoStayCells(grid);

            cells.AddPortal(new Vector2Int(0, 1));

            Assert.AreEqual(6, cells.Count);
            Assert.IsFalse(cells.Contains(new Vector2Int(-1, 1)), "격자 밖은 언제나 false");
        }

        [Test]
        public void AddTarget_WalkableBelow_MarksOnlyTheCellBelow()
        {
            WalkGrid grid = CreateGrid(
                "...",
                ".#.",
                "...");
            var cells = new NoStayCells(grid);

            cells.AddTarget(new Vector2Int(1, 1));

            Assert.AreEqual(1, cells.Count);
            Assert.IsTrue(cells.Contains(new Vector2Int(1, 0)), "대상 바로 아래 칸이 정면이다");
            Assert.IsFalse(cells.Contains(new Vector2Int(0, 1)), "옆 칸은 정면이 아니다");
        }

        [Test]
        public void AddTarget_BelowBlocked_MarksWalkableUpperAndSideCells()
        {
            WalkGrid grid = CreateGrid(
                "#..",
                ".#.",
                "###");
            var cells = new NoStayCells(grid);

            cells.AddTarget(new Vector2Int(1, 1));

            Assert.AreEqual(3, cells.Count);
            Assert.IsTrue(cells.Contains(new Vector2Int(1, 2)), "위");
            Assert.IsTrue(cells.Contains(new Vector2Int(0, 1)), "왼쪽");
            Assert.IsTrue(cells.Contains(new Vector2Int(2, 1)), "오른쪽");
        }

        [Test]
        public void AddTwice_SameCells_CountsOnce()
        {
            WalkGrid grid = CreateGrid(
                "...",
                "...",
                "...");
            var cells = new NoStayCells(grid);

            cells.AddPortal(new Vector2Int(1, 1));
            cells.AddTarget(new Vector2Int(1, 1));

            Assert.AreEqual(9, cells.Count);
        }

        [Test]
        public void Constructor_NullGrid_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new NoStayCells(null));
        }
    }
}
