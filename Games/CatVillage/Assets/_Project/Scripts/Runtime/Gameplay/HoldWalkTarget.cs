using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 누르고 걷기에서 손가락 쪽으로 갈 칸을 고른다. 손가락이 가리키는 칸에서 고양이 쪽으로 곧은 줄을 거슬러 오며
    /// 걸을 수 있고 길이 있는 첫 칸을 고른다. 나무나 물을 가리키면 고양이 쪽의 그 앞 칸이다. 버퍼만 쓰므로 할당이 없다.
    /// </summary>
    public static class HoldWalkTarget
    {
        /// <summary>
        /// from 에서 toward 쪽으로 갈 칸 goal 과 그 길(from 다음 칸부터 goal 까지)을 path 에 담는다.
        /// 갈 칸이 없으면(from 이 막힌 칸이면) false 를 돌려준다. goal 이 from 이면 빈 길과 함께 true 다.
        /// </summary>
        public static bool TryFindGoal(
            WalkGrid grid, GridPathfinder pathfinder, Vector2Int from, Vector2Int toward,
            List<Vector2Int> path, out Vector2Int goal)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            if (pathfinder == null)
            {
                throw new ArgumentNullException(nameof(pathfinder));
            }

            int dx = toward.x - from.x;
            int dy = toward.y - from.y;
            int steps = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));

            // 손가락 칸(i = steps)에서 고양이 칸(i = 0)까지 체비쇼프 거리 한 칸씩 거슬러 온다.
            for (int i = steps; i >= 0; i--)
            {
                Vector2Int cell = i == steps
                    ? toward
                    : new Vector2Int(
                        from.x + Mathf.RoundToInt((float)dx * i / steps),
                        from.y + Mathf.RoundToInt((float)dy * i / steps));
                if (!grid.IsWalkable(cell))
                {
                    continue;
                }

                if (pathfinder.TryFindPath(grid, from, cell, path))
                {
                    goal = cell;
                    return true;
                }
            }

            path.Clear();
            goal = from;
            return false;
        }
    }
}
