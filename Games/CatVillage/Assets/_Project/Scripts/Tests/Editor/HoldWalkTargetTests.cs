using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    public sealed class HoldWalkTargetTests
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
        public void TryFindGoal_OpenCell_GoesToFingerCell()
        {
            WalkGrid grid = CreateGrid(
                ".....",
                ".....",
                ".....");
            var path = new List<Vector2Int>();

            Assert.IsTrue(HoldWalkTarget.TryFindGoal(
                grid, new GridPathfinder(), new Vector2Int(0, 1), new Vector2Int(4, 1), path, out Vector2Int goal));

            Assert.AreEqual(new Vector2Int(4, 1), goal);
            Assert.AreEqual(goal, path[path.Count - 1]);
            Assert.AreEqual(4, path.Count);
        }

        [Test]
        public void TryFindGoal_FingerOnWall_StopsInFrontOnCatSide()
        {
            // 손가락이 벽(오른쪽 세 줄)을 가리키면 고양이 쪽의 벽 앞 칸이다.
            WalkGrid grid = CreateGrid(
                "...###",
                "...###",
                "...###");
            var path = new List<Vector2Int>();

            Assert.IsTrue(HoldWalkTarget.TryFindGoal(
                grid, new GridPathfinder(), new Vector2Int(0, 1), new Vector2Int(5, 1), path, out Vector2Int goal));

            Assert.AreEqual(new Vector2Int(2, 1), goal);
        }

        [Test]
        public void TryFindGoal_FingerBehindThinWallWithGap_WalksAroundToFinger()
        {
            WalkGrid grid = CreateGrid(
                ".....",
                "..#..",
                "..#..");
            var path = new List<Vector2Int>();

            Assert.IsTrue(HoldWalkTarget.TryFindGoal(
                grid, new GridPathfinder(), new Vector2Int(0, 0), new Vector2Int(4, 0), path, out Vector2Int goal));

            Assert.AreEqual(new Vector2Int(4, 0), goal);
            for (int i = 0; i < path.Count; i++)
            {
                Assert.IsTrue(grid.IsWalkable(path[i]), "막힌 칸을 지나간다: " + path[i]);
            }
        }

        [Test]
        public void TryFindGoal_FingerInClosedRoom_StopsAtNearestReachableCellOnLine()
        {
            // 오른쪽의 닫힌 방은 걸을 수 있지만 닿지 않는다. 줄을 거슬러 와 닿는 첫 칸에 선다.
            WalkGrid grid = CreateGrid(
                "...#####",
                "...#...#",
                "...#####");
            var path = new List<Vector2Int>();

            Assert.IsTrue(HoldWalkTarget.TryFindGoal(
                grid, new GridPathfinder(), new Vector2Int(0, 1), new Vector2Int(5, 1), path, out Vector2Int goal));

            Assert.AreEqual(new Vector2Int(2, 1), goal);
        }

        [Test]
        public void TryFindGoal_FingerOnCatCell_ReturnsEmptyPath()
        {
            WalkGrid grid = CreateGrid("...");
            var path = new List<Vector2Int> { new Vector2Int(9, 9) };

            Assert.IsTrue(HoldWalkTarget.TryFindGoal(
                grid, new GridPathfinder(), new Vector2Int(1, 0), new Vector2Int(1, 0), path, out Vector2Int goal));

            Assert.AreEqual(new Vector2Int(1, 0), goal);
            Assert.IsEmpty(path);
        }

        [Test]
        public void TryFindGoal_FingerOutsideGrid_StopsAtEdge()
        {
            WalkGrid grid = CreateGrid(
                "....",
                "....");
            var path = new List<Vector2Int>();

            Assert.IsTrue(HoldWalkTarget.TryFindGoal(
                grid, new GridPathfinder(), new Vector2Int(0, 0), new Vector2Int(9, 0), path, out Vector2Int goal));

            Assert.AreEqual(new Vector2Int(3, 0), goal);
        }

        [Test]
        public void TryFindGoal_FromBlockedCell_ReturnsFalse()
        {
            WalkGrid grid = CreateGrid("#..");
            var path = new List<Vector2Int>();

            Assert.IsFalse(HoldWalkTarget.TryFindGoal(
                grid, new GridPathfinder(), new Vector2Int(0, 0), new Vector2Int(2, 0), path, out _));
            Assert.IsEmpty(path);
        }

        [Test]
        public void TryFindGoal_NullGrid_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => HoldWalkTarget.TryFindGoal(
                null, new GridPathfinder(), Vector2Int.zero, Vector2Int.one, new List<Vector2Int>(), out _));
        }
    }
}
