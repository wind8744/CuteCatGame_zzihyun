using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>지역의 걸을 수 있는 칸을 담은 격자. Unity 오브젝트에 의존하지 않아 테스트하기 쉽다.</summary>
    public sealed class WalkGrid
    {
        private readonly bool[] _walkable;

        public WalkGrid(Vector2Int origin, int width, int height)
        {
            if (width <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            if (height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(height));
            }

            Origin = origin;
            Width = width;
            Height = height;
            _walkable = new bool[width * height];
        }

        /// <summary>격자의 왼쪽 아래 칸 좌표.</summary>
        public Vector2Int Origin { get; }

        public int Width { get; }

        public int Height { get; }

        public int CellCount => _walkable.Length;

        public bool InBounds(Vector2Int cell)
        {
            int x = cell.x - Origin.x;
            int y = cell.y - Origin.y;
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }

        /// <summary>격자 밖의 칸은 걸을 수 없는 칸으로 본다.</summary>
        public bool IsWalkable(Vector2Int cell)
        {
            return InBounds(cell) && _walkable[ToIndex(cell)];
        }

        public void SetWalkable(Vector2Int cell, bool walkable)
        {
            if (!InBounds(cell))
            {
                throw new ArgumentOutOfRangeException(nameof(cell), "격자 밖의 칸이다: " + cell);
            }

            _walkable[ToIndex(cell)] = walkable;
        }

        public int ToIndex(Vector2Int cell)
        {
            return (cell.y - Origin.y) * Width + (cell.x - Origin.x);
        }

        public Vector2Int FromIndex(int index)
        {
            return new Vector2Int(Origin.x + index % Width, Origin.y + index / Width);
        }
    }
}
