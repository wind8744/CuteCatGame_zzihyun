using UnityEngine;

namespace CatGames.CatVillage.Gameplay
{
    /// <summary>
    /// 자유 이동의 충돌(M10d): 격자 좌표(칸 (x, y) 가 [x, x+1) × [y, y+1) 인 좌표)의 몸을 한 걸음 옮긴다. 물리를 쓰지 않는 순수 계산이고 할당이 없다.
    /// 몸은 반지름 r 의 정사각형이다. 축을 나눠 풀어 벽을 따라 미끄러지고, 막힌 칸(격자 밖 포함)에 몸의 앞쪽 변이 새로 들어서지 못한다.
    /// 앞쪽 변만 보므로 이미 몸이 걸친 막힌 칸(몸 위에 놓인 가구)에서는 빠져나갈 수 있다.
    /// 곧게 가다 모서리에 조금(slip 이하) 걸리면 옆으로 밀어 주고, 가로·세로로 곧게 걸으면 수직 좌표를 칸 가운데 줄 쪽으로 당긴다(align).
    /// </summary>
    public static class GridBody
    {
        // 한 번에 푸는 걸음의 상한 (칸). 몸이 한 칸을 건너뛰어 벽을 뚫지 않게 긴 걸음은 나눠 푼다.
        private const float MaxSubstep = 0.25f;

        // 막힌 칸의 변에서 몸을 띄우는 거리 (칸). 변에 딱 붙으면 바닥 함수가 이웃 칸을 고른다.
        private const float Skin = 0.0001f;

        // 칸 가운데 줄의 위치 (칸 안의 비율).
        private const float CellCenter = 0.5f;

        /// <summary>
        /// position 에서 delta 만큼 옮긴 새 위치. radius 는 몸의 반지름, slip 은 모서리 넘기기의 한도, align 은 걸은 거리에 대한 줄 맞춤의 배율이다 (전부 칸).
        /// 가로나 세로로만 움직일 때만 모서리 넘기기와 줄 맞춤을 한다.
        /// </summary>
        public static Vector2 Move(WalkGrid grid, Vector2 position, Vector2 delta, float radius, float slip, float align)
        {
            float length = delta.magnitude;
            if (length <= 0f)
            {
                return position;
            }

            int steps = Mathf.CeilToInt(length / MaxSubstep);
            Vector2 step = delta / steps;
            for (int i = 0; i < steps; i++)
            {
                position = MoveOnce(grid, position, step, radius, slip, align);
            }

            return position;
        }

        /// <summary>그 위치의 몸이 걸친 칸이 전부 걸을 수 있으면 true. 테스트와 불변식 확인에 쓴다.</summary>
        public static bool Fits(WalkGrid grid, Vector2 position, float radius)
        {
            int minX = Mathf.FloorToInt(position.x - radius + Skin);
            int maxX = Mathf.FloorToInt(position.x + radius - Skin);
            int minY = Mathf.FloorToInt(position.y - radius + Skin);
            int maxY = Mathf.FloorToInt(position.y + radius - Skin);
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    if (!grid.IsWalkable(new Vector2Int(x, y)))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// 몸이 걸친 막힌 이웃 칸(몸 곁에 새로 놓인 가구)에서 몸을 지금 칸 안으로 밀어낸 위치. 걸친 것이 없으면 그대로다.
        /// 몸 가운데의 칸이 막혔으면(그 칸 자체에 놓였다) 밀 곳을 모르므로 그대로 둔다 (앞쪽 변만 보므로 걸어 나갈 수 있다). radius 는 0.5 보다 작아야 한다.
        /// </summary>
        public static Vector2 PushOut(WalkGrid grid, Vector2 position, float radius)
        {
            var cell = new Vector2Int(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y));
            if (!grid.IsWalkable(cell))
            {
                return position;
            }

            float low = radius + Skin;
            float high = 1f - radius - Skin;

            // 옆 칸: 그 축으로 칸 안에 들인다.
            if (!grid.IsWalkable(cell + Vector2Int.left))
            {
                position.x = Mathf.Max(position.x, cell.x + low);
            }

            if (!grid.IsWalkable(cell + Vector2Int.right))
            {
                position.x = Mathf.Min(position.x, cell.x + high);
            }

            if (!grid.IsWalkable(cell + Vector2Int.down))
            {
                position.y = Mathf.Max(position.y, cell.y + low);
            }

            if (!grid.IsWalkable(cell + Vector2Int.up))
            {
                position.y = Mathf.Min(position.y, cell.y + high);
            }

            // 대각선 칸: 덜 걸친 축으로 민다. 반지름이 반 칸보다 작아 밀어도 칸 안이고 옆 칸에 새로 걸치지 않는다.
            for (int dx = -1; dx <= 1; dx += 2)
            {
                for (int dy = -1; dy <= 1; dy += 2)
                {
                    if (grid.IsWalkable(new Vector2Int(cell.x + dx, cell.y + dy)))
                    {
                        continue;
                    }

                    float depthX = dx > 0 ? position.x + radius - (cell.x + 1) : cell.x - (position.x - radius);
                    float depthY = dy > 0 ? position.y + radius - (cell.y + 1) : cell.y - (position.y - radius);
                    if (depthX <= 0f || depthY <= 0f)
                    {
                        continue;
                    }

                    if (depthX <= depthY)
                    {
                        position.x = dx > 0 ? cell.x + high : cell.x + low;
                    }
                    else
                    {
                        position.y = dy > 0 ? cell.y + high : cell.y + low;
                    }
                }
            }

            return position;
        }

        private static Vector2 MoveOnce(WalkGrid grid, Vector2 position, Vector2 step, float radius, float slip, float align)
        {
            bool alongX = step.y == 0f && step.x != 0f;
            bool alongY = step.x == 0f && step.y != 0f;

            if (step.x != 0f)
            {
                float moved = MoveAxis(grid, ref position, step.x, true, radius);
                if (alongX && moved != step.x)
                {
                    Slip(grid, ref position, step.x, true, radius, slip);
                }
            }

            if (step.y != 0f)
            {
                float moved = MoveAxis(grid, ref position, step.y, false, radius);
                if (alongY && moved != step.y)
                {
                    Slip(grid, ref position, step.y, false, radius, slip);
                }
            }

            if (align > 0f && (alongX || alongY))
            {
                Align(ref position, Mathf.Abs(alongX ? step.x : step.y) * align, alongX);
            }

            return position;
        }

        // 한 축으로 amount 만큼 옮긴다. 앞쪽 변이 새 줄(칸의 열이나 행)에 들어서는데 그 줄에서 몸이 걸칠 칸 가운데 막힌 것이 있으면 그 변 앞에서 선다.
        // 실제로 옮긴 거리를 돌려준다.
        private static float MoveAxis(WalkGrid grid, ref Vector2 position, float amount, bool isX, float radius)
        {
            float main = isX ? position.x : position.y;
            float cross = isX ? position.y : position.x;
            float sign = Mathf.Sign(amount);
            float oldEdge = main + sign * radius;
            float newEdge = oldEdge + amount;
            int oldLine = Mathf.FloorToInt(oldEdge - sign * Skin);
            int newLine = Mathf.FloorToInt(newEdge - sign * Skin);
            float target = main + amount;

            if (newLine != oldLine && IsLineBlocked(grid, newLine, cross, isX, radius))
            {
                // 막힌 줄의 변 바로 앞까지만 간다. 이미 변에 붙어 있으면 그대로다.
                float edge = sign > 0f ? newLine : newLine + 1;
                target = edge - sign * (radius + Skin);
                if ((target - main) * sign < 0f)
                {
                    target = main;
                }
            }

            if (isX)
            {
                position.x = target;
            }
            else
            {
                position.y = target;
            }

            return target - main;
        }

        // 그 줄(isX 면 열 line, 아니면 행 line)에서 몸이 cross 축으로 걸칠 칸 가운데 막힌 칸이 있으면 true.
        private static bool IsLineBlocked(WalkGrid grid, int line, float cross, bool isX, float radius)
        {
            int min = Mathf.FloorToInt(cross - radius + Skin);
            int max = Mathf.FloorToInt(cross + radius - Skin);
            for (int i = min; i <= max; i++)
            {
                var cell = isX ? new Vector2Int(line, i) : new Vector2Int(i, line);
                if (!grid.IsWalkable(cell))
                {
                    return true;
                }
            }

            return false;
        }

        // 모서리 넘기기: 앞 줄의 몸 가운데 칸은 열려 있는데 몸이 옆 칸의 모서리에 slip 이하로 걸려 막혔다. 열린 쪽으로 걸음만큼(넘치지 않게) 민다.
        private static void Slip(WalkGrid grid, ref Vector2 position, float amount, bool isX, float radius, float slip)
        {
            if (slip <= 0f)
            {
                return;
            }

            float main = isX ? position.x : position.y;
            float cross = isX ? position.y : position.x;
            float sign = Mathf.Sign(amount);
            int ahead = Mathf.FloorToInt(main + sign * (radius + Skin * 2f));
            int centerLine = Mathf.FloorToInt(cross);
            if (IsBlocked(grid, ahead, centerLine, isX))
            {
                return;
            }

            // 몸이 옆 줄에 걸친 깊이. 그 깊이가 한도 안이면 가운데 줄 쪽으로 민다.
            float low = cross - radius;
            float high = cross + radius;
            float push = 0f;
            if (high > centerLine + 1 && IsBlocked(grid, ahead, centerLine + 1, isX))
            {
                float depth = high - (centerLine + 1);
                if (depth <= slip)
                {
                    push = -Mathf.Min(Mathf.Abs(amount), depth + Skin);
                }
            }
            else if (low < centerLine && IsBlocked(grid, ahead, centerLine - 1, isX))
            {
                float depth = centerLine - low;
                if (depth <= slip)
                {
                    push = Mathf.Min(Mathf.Abs(amount), depth + Skin);
                }
            }

            if (push == 0f)
            {
                return;
            }

            if (isX)
            {
                position.y += push;
            }
            else
            {
                position.x += push;
            }
        }

        // 줄 맞춤: 수직 좌표를 지금 칸 가운데 줄 쪽으로 pull 만큼(넘치지 않게) 당긴다. 가운데 쪽으로만 가므로 새 칸에 들어서지 않는다.
        private static void Align(ref Vector2 position, float pull, bool alongX)
        {
            float cross = alongX ? position.y : position.x;
            float center = Mathf.Floor(cross) + CellCenter;
            float next = Mathf.MoveTowards(cross, center, pull);
            if (alongX)
            {
                position.y = next;
            }
            else
            {
                position.x = next;
            }
        }

        private static bool IsBlocked(WalkGrid grid, int line, int cross, bool isX)
        {
            return !grid.IsWalkable(isX ? new Vector2Int(line, cross) : new Vector2Int(cross, line));
        }
    }
}
