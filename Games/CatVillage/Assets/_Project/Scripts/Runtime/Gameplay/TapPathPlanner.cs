using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 탭한 칸으로 갈 칸 길을 찾는다. 길 모양(TapPathGoal)대로 찾고, 걷는 중이면 새 길을 어느 칸에서 시작할지도 고른다.
    /// 시작 칸은 지금 걷는 선분의 두 끝(향하는 칸, 떠난 칸) 가운데 길이 짧은 쪽이고, 같으면 향하는 칸이다.
    /// 지금 칸의 중심으로 되돌아가지 않으므로 연달아 탭해도 고양이가 앞뒤로 떨지 않는다. 버퍼만 쓰므로 할당이 없다.
    /// </summary>
    public static class TapPathPlanner
    {
        /// <summary>상호작용 대상이나 밭 칸에 닿았다고 보는 거리 (칸, 대각선 포함).</summary>
        public const int InteractRange = 1;

        // 막힌 칸을 탭했을 때 주변에서 걸을 수 있는 칸을 찾는 최대 거리 (칸).
        private const int MaxSnapRadius = 4;

        /// <summary>두 칸의 체비쇼프 거리가 range 이하면 true.</summary>
        public static bool InReach(Vector2Int from, Vector2Int to, int range)
        {
            return Mathf.Max(Mathf.Abs(from.x - to.x), Mathf.Abs(from.y - to.y)) <= range;
        }

        /// <summary>
        /// 걷는 중의 새 길을 path 에 담고 시작 칸을 start 에 담는다. heading 은 지금 향하는 칸, departed 는 떠난 칸이다 (서 있으면 둘 다 선 칸).
        /// 두 칸 모두에서 길이 없으면 false. spare 는 비교에 쓰는 버퍼다. path 와 spare 는 다른 목록이어야 한다.
        /// </summary>
        public static bool TryPlan(
            WalkGrid grid, GridPathfinder pathfinder, Vector2Int heading, Vector2Int departed, Vector2Int tapped,
            TapPathGoal goal, List<Vector2Int> path, List<Vector2Int> spare, out Vector2Int start)
        {
            if (path == null || spare == null || ReferenceEquals(path, spare))
            {
                throw new ArgumentException("path 와 spare 는 서로 다른 목록이어야 한다");
            }

            start = heading;
            bool headingFound = TryFindPath(grid, pathfinder, heading, tapped, goal, path);
            if (departed == heading || !grid.IsWalkable(departed)
                || !TryFindPath(grid, pathfinder, departed, tapped, goal, spare))
            {
                return headingFound;
            }

            // 떠난 칸 쪽이 짧을 때만 돌아선다. 같으면 가던 대로 간다.
            if (headingFound && spare.Count >= path.Count)
            {
                return true;
            }

            start = departed;
            path.Clear();
            path.AddRange(spare);
            return true;
        }

        /// <summary>start 에서 길 모양대로 갈 칸들을 path 에 담는다 (start 다음 칸부터). 길이 없으면 false 이고 path 의 내용은 정하지 않는다.</summary>
        public static bool TryFindPath(
            WalkGrid grid, GridPathfinder pathfinder, Vector2Int start, Vector2Int tapped, TapPathGoal goal, List<Vector2Int> path)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            if (pathfinder == null)
            {
                throw new ArgumentNullException(nameof(pathfinder));
            }

            switch (goal)
            {
                case TapPathGoal.Onto:
                    // 시작 칸은 닿지 않으므로 대상의 이웃 칸에서 반드시 잘린다. 그래서 탭한 칸(밭, 채집 자리) 위에는 올라서지 않는다.
                    if (!pathfinder.TryFindPath(grid, start, tapped, path))
                    {
                        return false;
                    }

                    TrimToReach(path, start, tapped);
                    return true;

                case TapPathGoal.Shore:
                    // 가는 길에 이미 닿아도 물가까지 간다.
                    return GridPathfinder.TryFindNearestWalkable(grid, tapped, start, MaxSnapRadius, out Vector2Int shore)
                           && pathfinder.TryFindPath(grid, start, shore, path);

                case TapPathGoal.Beside:
                    // 놓을 칸이나 애완동물의 칸 위에는 올라서지 않는다.
                    if (!TryFindBesidePath(grid, pathfinder, start, tapped, path))
                    {
                        return false;
                    }

                    TrimToReach(path, start, tapped);
                    return true;

                default:
                    if (!GridPathfinder.TryFindNearestWalkable(grid, tapped, start, MaxSnapRadius, out Vector2Int walkGoal)
                        || !pathfinder.TryFindPath(grid, start, walkGoal, path))
                    {
                        return false;
                    }

                    // 막힌 칸의 대상(침대, 상자, 좌판)은 walkGoal 이 이미 그 옆 칸이라 길을 자르지 않는다.
                    if (goal == TapPathGoal.WalkToTarget && walkGoal == tapped)
                    {
                        TrimToReach(path, start, tapped);
                    }

                    return true;
            }
        }

        // 탭한 칸(막힌 칸이면 그 옆의 가장 가까운 칸)까지의 길. 그 칸이 걸어서 닿지 않는 곳이면(둘러싸인 빈 칸이거나
        // 그런 칸이 가장 가까운 칸으로 골라졌을 때) 탭한 칸의 여덟 이웃을 아래 줄부터, 줄 안에서는 왼쪽부터 돌며 길이 있는 첫 칸으로 간다.
        private static bool TryFindBesidePath(
            WalkGrid grid, GridPathfinder pathfinder, Vector2Int start, Vector2Int tapped, List<Vector2Int> path)
        {
            if (GridPathfinder.TryFindNearestWalkable(grid, tapped, start, MaxSnapRadius, out Vector2Int goal)
                && pathfinder.TryFindPath(grid, start, goal, path))
            {
                return true;
            }

            for (int dy = -InteractRange; dy <= InteractRange; dy++)
            {
                for (int dx = -InteractRange; dx <= InteractRange; dx++)
                {
                    var side = new Vector2Int(tapped.x + dx, tapped.y + dy);
                    if (side != tapped && pathfinder.TryFindPath(grid, start, side, path))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // path 를 target 에 처음 닿는 칸에서 자른다. 이미 닿아 있으면 걷지 않는다 (길을 비운다).
        private static void TrimToReach(List<Vector2Int> path, Vector2Int start, Vector2Int target)
        {
            if (InReach(start, target, InteractRange))
            {
                path.Clear();
                return;
            }

            for (int i = 0; i < path.Count; i++)
            {
                if (InReach(path[i], target, InteractRange))
                {
                    path.RemoveRange(i + 1, path.Count - i - 1);
                    return;
                }
            }
        }
    }
}
