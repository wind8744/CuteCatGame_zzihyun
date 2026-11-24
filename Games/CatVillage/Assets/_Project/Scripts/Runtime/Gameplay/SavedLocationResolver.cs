using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>불러온 칸을 그대로 쓸 수 있는지 판단하고, 쓸 수 없으면 가까운 칸으로 물러난다. Unity 오브젝트에 의존하지 않는다.</summary>
    public static class SavedLocationResolver
    {
        /// <summary>저장된 칸이 막혀 있을 때 걸을 수 있는 칸을 찾는 최대 거리 (칸).</summary>
        public const int SnapRadius = 8;

        /// <summary>
        /// 저장된 칸을 쓸 수 있는 칸으로 바꾼다. 걸을 수 있으면 그 칸, 아니면 SnapRadius 안의 가장 가까운 걸을 수 있는 칸이다.
        /// 고른 칸에서 anchor(지역의 기본 스폰 칸)까지 길이 없으면 false 를 돌려준다.
        /// </summary>
        public static bool TryResolve(
            WalkGrid grid, GridPathfinder pathfinder, Vector2Int savedCell, Vector2Int anchor, out Vector2Int cell)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            if (pathfinder == null)
            {
                throw new ArgumentNullException(nameof(pathfinder));
            }

            if (!GridPathfinder.TryFindNearestWalkable(grid, savedCell, anchor, SnapRadius, out cell))
            {
                cell = savedCell;
                return false;
            }

            // 불러올 때 한 번만 불리므로 길 버퍼를 여기서 만든다.
            var path = new List<Vector2Int>();
            return pathfinder.TryFindPath(grid, cell, anchor, path);
        }
    }
}
