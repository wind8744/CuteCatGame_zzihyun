using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 격자 위의 A* 길찾기. 8방향으로 움직이되 막힌 칸의 모서리를 대각선으로 가로지르지 않는다.
    /// 버퍼를 재사용하므로 길을 찾을 때마다 새로 할당하지 않는다. 인스턴스 하나를 계속 쓴다.
    /// </summary>
    public sealed class GridPathfinder
    {
        private const int StraightCost = 10;
        private const int DiagonalCost = 14;
        private const int DirectionCount = 8;
        private const int FirstDiagonalDirection = 4;
        private const int InitialHeapCapacity = 64;

        private readonly int[] _directionX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private readonly int[] _directionY = { 0, 0, 1, -1, 1, -1, 1, -1 };

        private int[] _cost = Array.Empty<int>();
        private int[] _cameFrom = Array.Empty<int>();
        private int[] _seenStamp = Array.Empty<int>();
        private int[] _closedStamp = Array.Empty<int>();
        private int[] _heapNodes = new int[InitialHeapCapacity];
        private int[] _heapKeys = new int[InitialHeapCapacity];
        private int _heapCount;
        private int _stamp;

        /// <summary>
        /// start 에서 goal 까지의 길을 찾는다. path 에는 start 다음 칸부터 goal 까지 순서대로 담긴다.
        /// start 와 goal 이 같으면 빈 길과 함께 true 를 돌려준다.
        /// </summary>
        public bool TryFindPath(WalkGrid grid, Vector2Int start, Vector2Int goal, List<Vector2Int> path)
        {
            return TryFindPath(grid, start, goal, path, default(NoBlockedCells));
        }

        /// <summary>
        /// TryFindPath 와 같되 blocked 가 막힌 칸이라 답하는 칸은 지나지 않는다 (걸을 수 있는 칸 판정은 그대로다).
        /// start 와 goal 은 막힌 칸이어도 쓴다: 막힌 칸은 지나는 길에만 덧씌운다. 대각선의 모서리는 걸을 수 있는 칸 판정으로만 본다.
        /// blocked 를 구조체로 넘기면 할당이 없다.
        /// </summary>
        public bool TryFindPath<TBlocked>(
            WalkGrid grid, Vector2Int start, Vector2Int goal, List<Vector2Int> path, TBlocked blocked)
            where TBlocked : IBlockedCells
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            path.Clear();

            if (!grid.IsWalkable(start) || !grid.IsWalkable(goal))
            {
                return false;
            }

            if (start == goal)
            {
                return true;
            }

            BeginSearch(grid.CellCount);

            int startIndex = grid.ToIndex(start);
            int goalIndex = grid.ToIndex(goal);

            _cost[startIndex] = 0;
            _cameFrom[startIndex] = -1;
            _seenStamp[startIndex] = _stamp;
            Push(startIndex, Heuristic(start, goal));

            while (_heapCount > 0)
            {
                int current = Pop();
                if (_closedStamp[current] == _stamp)
                {
                    continue;
                }

                _closedStamp[current] = _stamp;

                if (current == goalIndex)
                {
                    BuildPath(grid, goalIndex, path);
                    return true;
                }

                Vector2Int cell = grid.FromIndex(current);
                for (int direction = 0; direction < DirectionCount; direction++)
                {
                    int dx = _directionX[direction];
                    int dy = _directionY[direction];
                    var next = new Vector2Int(cell.x + dx, cell.y + dy);
                    if (!grid.IsWalkable(next) || (next != goal && blocked.IsBlocked(next)))
                    {
                        continue;
                    }

                    bool isDiagonal = direction >= FirstDiagonalDirection;
                    if (isDiagonal
                        && (!grid.IsWalkable(new Vector2Int(cell.x + dx, cell.y))
                            || !grid.IsWalkable(new Vector2Int(cell.x, cell.y + dy))))
                    {
                        continue;
                    }

                    int nextIndex = grid.ToIndex(next);
                    if (_closedStamp[nextIndex] == _stamp)
                    {
                        continue;
                    }

                    int newCost = _cost[current] + (isDiagonal ? DiagonalCost : StraightCost);
                    if (_seenStamp[nextIndex] == _stamp && newCost >= _cost[nextIndex])
                    {
                        continue;
                    }

                    _seenStamp[nextIndex] = _stamp;
                    _cost[nextIndex] = newCost;
                    _cameFrom[nextIndex] = current;
                    Push(nextIndex, newCost + Heuristic(next, goal));
                }
            }

            return false;
        }

        /// <summary>
        /// target 에서 가장 가까운 걸을 수 있는 칸을 찾는다. 거리가 같으면 reference 에 더 가까운 칸을 고른다.
        /// 저장된 자리가 막혔을 때 그 가까이 세우는 데 쓴다 (SavedLocationResolver).
        /// </summary>
        public static bool TryFindNearestWalkable(
            WalkGrid grid, Vector2Int target, Vector2Int reference, int maxRadius, out Vector2Int result)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }

            if (grid.IsWalkable(target))
            {
                result = target;
                return true;
            }

            bool found = false;
            int bestTargetDistance = int.MaxValue;
            int bestReferenceDistance = int.MaxValue;
            result = target;

            for (int radius = 1; radius <= maxRadius; radius++)
            {
                // 이미 찾은 칸보다 가까운 칸이 이 바깥 고리에는 있을 수 없으면 멈춘다.
                if (found && radius * radius > bestTargetDistance)
                {
                    break;
                }

                for (int dy = -radius; dy <= radius; dy++)
                {
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        if (Math.Abs(dx) != radius && Math.Abs(dy) != radius)
                        {
                            continue;
                        }

                        var cell = new Vector2Int(target.x + dx, target.y + dy);
                        if (!grid.IsWalkable(cell))
                        {
                            continue;
                        }

                        int targetDistance = dx * dx + dy * dy;
                        int referenceDistance = (cell - reference).sqrMagnitude;
                        if (targetDistance < bestTargetDistance
                            || (targetDistance == bestTargetDistance && referenceDistance < bestReferenceDistance))
                        {
                            found = true;
                            bestTargetDistance = targetDistance;
                            bestReferenceDistance = referenceDistance;
                            result = cell;
                        }
                    }
                }
            }

            return found;
        }

        // 덧씌울 막힌 칸이 없다.
        private readonly struct NoBlockedCells : IBlockedCells
        {
            public bool IsBlocked(Vector2Int cell)
            {
                return false;
            }
        }

        private static int Heuristic(Vector2Int from, Vector2Int to)
        {
            int dx = Math.Abs(from.x - to.x);
            int dy = Math.Abs(from.y - to.y);
            int diagonalSteps = Math.Min(dx, dy);
            int straightSteps = Math.Max(dx, dy) - diagonalSteps;
            return DiagonalCost * diagonalSteps + StraightCost * straightSteps;
        }

        private void BeginSearch(int cellCount)
        {
            if (_cost.Length < cellCount)
            {
                _cost = new int[cellCount];
                _cameFrom = new int[cellCount];
                _seenStamp = new int[cellCount];
                _closedStamp = new int[cellCount];
                _stamp = 0;
            }

            if (_stamp == int.MaxValue)
            {
                Array.Clear(_seenStamp, 0, _seenStamp.Length);
                Array.Clear(_closedStamp, 0, _closedStamp.Length);
                _stamp = 0;
            }

            _stamp++;
            _heapCount = 0;
        }

        private void BuildPath(WalkGrid grid, int goalIndex, List<Vector2Int> path)
        {
            int index = goalIndex;
            while (_cameFrom[index] != -1)
            {
                path.Add(grid.FromIndex(index));
                index = _cameFrom[index];
            }

            path.Reverse();
        }

        private void Push(int node, int key)
        {
            if (_heapCount == _heapNodes.Length)
            {
                Array.Resize(ref _heapNodes, _heapCount * 2);
                Array.Resize(ref _heapKeys, _heapCount * 2);
            }

            int index = _heapCount++;
            while (index > 0)
            {
                int parent = (index - 1) / 2;
                if (_heapKeys[parent] <= key)
                {
                    break;
                }

                _heapNodes[index] = _heapNodes[parent];
                _heapKeys[index] = _heapKeys[parent];
                index = parent;
            }

            _heapNodes[index] = node;
            _heapKeys[index] = key;
        }

        private int Pop()
        {
            int top = _heapNodes[0];
            _heapCount--;

            if (_heapCount > 0)
            {
                int node = _heapNodes[_heapCount];
                int key = _heapKeys[_heapCount];
                int index = 0;

                while (true)
                {
                    int child = index * 2 + 1;
                    if (child >= _heapCount)
                    {
                        break;
                    }

                    if (child + 1 < _heapCount && _heapKeys[child + 1] < _heapKeys[child])
                    {
                        child++;
                    }

                    if (_heapKeys[child] >= key)
                    {
                        break;
                    }

                    _heapNodes[index] = _heapNodes[child];
                    _heapKeys[index] = _heapKeys[child];
                    index = child;
                }

                _heapNodes[index] = node;
                _heapKeys[index] = key;
            }

            return top;
        }
    }
}
