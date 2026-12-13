using System;
using System.Collections.Generic;
using UnityEngine;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;

namespace CatGames.CatVillage.Editor.Tests
{
    public sealed class TapPathPlannerTests
    {
        // 고양이는 (2,1) 에서 (3,1) 로 오른쪽으로 걷는 중이다.
        private static readonly Vector2Int Departed = new Vector2Int(2, 1);
        private static readonly Vector2Int Heading = new Vector2Int(3, 1);

        private readonly List<Vector2Int> _path = new List<Vector2Int>();
        private readonly List<Vector2Int> _spare = new List<Vector2Int>();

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

        private static WalkGrid OpenGrid()
        {
            return CreateGrid(
                ".......",
                ".......",
                ".......");
        }

        [Test]
        public void TryPlan_TapAhead_StartsFromHeadingCell()
        {
            Assert.IsTrue(Plan(OpenGrid(), new Vector2Int(6, 1), TapPathGoal.Walk, out Vector2Int start));

            Assert.AreEqual(Heading, start);
            CollectionAssert.AreEqual(new[] { new Vector2Int(4, 1), new Vector2Int(5, 1), new Vector2Int(6, 1) }, _path);
        }

        [Test]
        public void TryPlan_TapBehind_TurnsBackFromDepartedCell()
        {
            Assert.IsTrue(Plan(OpenGrid(), new Vector2Int(0, 1), TapPathGoal.Walk, out Vector2Int start));

            Assert.AreEqual(Departed, start);
            CollectionAssert.AreEqual(new[] { new Vector2Int(1, 1), new Vector2Int(0, 1) }, _path);
        }

        [Test]
        public void TryPlan_SameLengthFromBothEnds_KeepsHeading()
        {
            // 위 칸은 두 끝에서 모두 한 걸음이다. 돌아서지 않는다.
            Assert.IsTrue(Plan(OpenGrid(), new Vector2Int(3, 2), TapPathGoal.Walk, out Vector2Int start));
            Assert.AreEqual(Heading, start);

            Assert.IsTrue(Plan(OpenGrid(), new Vector2Int(2, 2), TapPathGoal.Walk, out start));
            Assert.AreEqual(Heading, start);
        }

        [Test]
        public void TryPlan_FieldBehind_StopsBesideItFromDepartedCell()
        {
            Assert.IsTrue(Plan(OpenGrid(), new Vector2Int(0, 1), TapPathGoal.Onto, out Vector2Int start));

            Assert.AreEqual(Departed, start);
            CollectionAssert.AreEqual(new[] { new Vector2Int(1, 1) }, _path);
        }

        [Test]
        public void TryPlan_Standing_StartsFromStandingCell()
        {
            Assert.IsTrue(TapPathPlanner.TryPlan(
                OpenGrid(), new GridPathfinder(), Heading, Heading, new Vector2Int(0, 1), TapPathGoal.Walk,
                _path, _spare, out Vector2Int start));

            Assert.AreEqual(Heading, start);
            Assert.AreEqual(new Vector2Int(0, 1), _path[_path.Count - 1]);
        }

        [Test]
        public void TryPlan_NoPathFromHeading_StartsFromDeparted()
        {
            // 향하는 칸이 막힌 칸에 갇혀 있다 (드물지만 지형이 바뀌면 생긴다). 떠난 칸에서 간다.
            WalkGrid grid = CreateGrid(
                "..#.",
                "..#.",
                "..#.");
            Assert.IsTrue(TapPathPlanner.TryPlan(
                grid, new GridPathfinder(), new Vector2Int(3, 1), new Vector2Int(1, 1), new Vector2Int(0, 1),
                TapPathGoal.Walk, _path, _spare, out Vector2Int start));

            Assert.AreEqual(new Vector2Int(1, 1), start);
            CollectionAssert.AreEqual(new[] { new Vector2Int(0, 1) }, _path);
        }

        [Test]
        public void TryPlan_SameList_Throws()
        {
            Assert.Throws<ArgumentException>(() => TapPathPlanner.TryPlan(
                OpenGrid(), new GridPathfinder(), Heading, Departed, Vector2Int.zero, TapPathGoal.Walk,
                _path, _path, out Vector2Int _));
        }

        private bool Plan(WalkGrid grid, Vector2Int tapped, TapPathGoal goal, out Vector2Int start)
        {
            return TapPathPlanner.TryPlan(
                grid, new GridPathfinder(), Heading, Departed, tapped, goal, _path, _spare, out start);
        }
    }
}
