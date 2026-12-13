using System;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 지나갈 수는 있어도 머물면 안 되는 칸: 포털 칸과 그 여덟 이웃, 그리고 칸을 차지한 대상의 정면 칸(고양이가 서서 쓰는 칸).
    /// 정면은 대상 바로 아래 칸이 걸을 수 있으면 그 칸이고, 아니면 걸을 수 있는 위·왼쪽·오른쪽 이웃 전부다 (고양이가 그쪽에서 쓴다).
    /// 지역을 띄울 때 한 번 칠하고 그 뒤로는 읽기만 한다. 격자 밖의 칸은 칠하지 않고 언제나 false 다. 엔진의 오브젝트나 에셋을 모른다.
    /// </summary>
    public sealed class NoStayCells
    {
        private readonly WalkGrid _grid;
        private readonly bool[] _cells;

        /// <summary>grid 의 걸을 수 있는 칸으로 정면을 정한다 (칠하는 순간의 판정). grid 가 null 이면 ArgumentNullException.</summary>
        public NoStayCells(WalkGrid grid)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _cells = new bool[grid.CellCount];
        }

        /// <summary>칠한 칸의 수 (겹친 칸은 한 번).</summary>
        public int Count { get; private set; }

        /// <summary>포털 칸과 그 여덟 이웃을 칠한다 (걸을 수 없는 칸이어도).</summary>
        public void AddPortal(Vector2Int portal)
        {
            Mark(portal);
            for (int n = 0; n < FollowTrail.NeighborCount; n++)
            {
                Mark(FollowTrail.NeighborOf(portal, n));
            }
        }

        /// <summary>대상이 차지한 칸의 정면을 칠한다. 바로 아래가 걸을 수 있으면 그 칸 하나, 아니면 걸을 수 있는 위·왼쪽·오른쪽 이웃 전부.</summary>
        public void AddTarget(Vector2Int target)
        {
            var below = new Vector2Int(target.x, target.y - 1);
            if (_grid.IsWalkable(below))
            {
                Mark(below);
                return;
            }

            MarkIfWalkable(new Vector2Int(target.x, target.y + 1));
            MarkIfWalkable(new Vector2Int(target.x - 1, target.y));
            MarkIfWalkable(new Vector2Int(target.x + 1, target.y));
        }

        /// <summary>그 칸에 머물면 안 되면 true.</summary>
        public bool Contains(Vector2Int cell)
        {
            return _grid.InBounds(cell) && _cells[_grid.ToIndex(cell)];
        }

        private void MarkIfWalkable(Vector2Int cell)
        {
            if (_grid.IsWalkable(cell))
            {
                Mark(cell);
            }
        }

        private void Mark(Vector2Int cell)
        {
            if (!_grid.InBounds(cell))
            {
                return;
            }

            int index = _grid.ToIndex(cell);
            if (!_cells[index])
            {
                _cells[index] = true;
                Count++;
            }
        }
    }
}
