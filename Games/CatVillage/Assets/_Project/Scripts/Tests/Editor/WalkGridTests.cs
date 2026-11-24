using System;
using CatGames.CatVillage.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace CatGames.CatVillage.Editor.Tests
{
    public sealed class WalkGridTests
    {
        [Test]
        public void IsWalkable_NewGrid_IsFalseEverywhere()
        {
            var grid = new WalkGrid(Vector2Int.zero, 2, 2);

            Assert.IsFalse(grid.IsWalkable(new Vector2Int(0, 0)));
            Assert.IsFalse(grid.IsWalkable(new Vector2Int(1, 1)));
        }

        [Test]
        public void IsWalkable_OutOfBounds_IsFalse()
        {
            var grid = new WalkGrid(Vector2Int.zero, 2, 2);
            grid.SetWalkable(new Vector2Int(1, 1), true);

            Assert.IsFalse(grid.IsWalkable(new Vector2Int(2, 1)));
            Assert.IsFalse(grid.IsWalkable(new Vector2Int(-1, 0)));
            Assert.IsFalse(grid.IsWalkable(new Vector2Int(0, 2)));
        }

        [Test]
        public void SetWalkable_OutOfBounds_Throws()
        {
            var grid = new WalkGrid(Vector2Int.zero, 2, 2);

            Assert.Throws<ArgumentOutOfRangeException>(() => grid.SetWalkable(new Vector2Int(2, 0), true));
        }

        [Test]
        public void FromIndex_AfterToIndex_ReturnsSameCellWithOffsetOrigin()
        {
            var grid = new WalkGrid(new Vector2Int(-5, 3), 4, 6);
            var cell = new Vector2Int(-3, 7);

            Assert.IsTrue(grid.InBounds(cell));
            Assert.AreEqual(cell, grid.FromIndex(grid.ToIndex(cell)));
        }

        [Test]
        public void Constructor_NonPositiveSize_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WalkGrid(Vector2Int.zero, 0, 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WalkGrid(Vector2Int.zero, 3, -1));
        }
    }
}
