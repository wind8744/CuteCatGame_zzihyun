using System;
using System.Collections.Generic;

namespace CatGames.CatGolf.Sim
{
    /// <summary>
    /// 고양이의 가장 짧은 길 표. 0.25 u 격자의 모든 칸에서 모든 칸까지의 거리를 홀을 열 때 한 번 만든다.
    /// 거리는 1/1024 u 의 정수라 어느 실행 환경에서나 같은 표가 나오고, 칸마다 2바이트다. 만든 뒤에는 바뀌지 않는다.
    /// </summary>
    public sealed class WalkMap
    {
        public const double CellSize = 0.25;

        /// <summary>아직 찾지 않은 칸.</summary>
        public const int Unknown = -1;

        private const double DistanceUnit = 1.0 / 1024.0;
        private const ushort Unreachable = ushort.MaxValue;
        private const int NoCell = -1;

        // 격자의 이웃: 곧은 넷, 대각선 넷, 장기의 말처럼 건너는 여덟
        private const int LinkCount = 16;
        private const int StraightCost = 256;
        private const int DiagonalCost = 362;
        private const int KnightCost = 572;

        // 고양이의 몸이 벽과 모찌에서 떨어져 서는 거리
        private const double WallClearance = 0.17;
        private const double MochiClearance = 0.15;

        // 칸 밖의 자리에서 가까운 칸을 고를 때, 곧게 갈 수 없는 칸에 매기는 값 (거리의 제곱에 더한다)
        private const double DetourPenalty = 5.0;
        private const double BlockedPenalty = 100.0;
        private const int SearchRings = 8;

        // 길 표를 따라 앞을 내다보는 칸 수
        private const int LookAhead = 48;

        private const int NodeBits = 12;
        private const int MaxCells = 1 << NodeBits;

        private readonly Field _field;
        private readonly int _columns;
        private readonly int _rows;
        private readonly double _left;
        private readonly int[] _cellAt;
        private readonly double[] _cellX;
        private readonly double[] _cellY;
        private readonly int[] _links;
        private readonly ushort[] _distances;

        public WalkMap(Field field)
        {
            _field = field;
            _columns = (int)(field.Hole.Width / CellSize + 0.5);
            _rows = (int)(field.Hole.Height / CellSize + 0.5);
            _left = -field.Hole.Width / 2.0;
            _cellAt = new int[_columns * _rows];
            List<int> places = FindOpenPlaces();
            places = KeepReachable(places);
            CellCount = places.Count;
            _cellX = new double[CellCount];
            _cellY = new double[CellCount];
            Number(places);
            _links = BuildLinks();
            _distances = BuildDistances();
        }

        /// <summary>고양이가 티에서 (상자를 지나서라도) 갈 수 있는 칸의 수.</summary>
        public int CellCount { get; }

        public double CellX(int cell)
        {
            return _cellX[cell];
        }

        public double CellY(int cell)
        {
            return _cellY[cell];
        }

        /// <summary>그 자리의 칸. 설 수 없는 자리면 곧게 갈 수 있는 가장 가까운 칸이다.</summary>
        public int CellNear(double x, double y)
        {
            int column = Math.Min(_columns - 1, Math.Max(0, (int)Math.Floor((x - _left) / CellSize)));
            int row = Math.Min(_rows - 1, Math.Max(0, (int)Math.Floor(y / CellSize)));
            int here = _cellAt[row * _columns + column];
            if (here != NoCell) return here;

            double best = double.MaxValue;
            int bestCell = 0;
            for (int ring = 1; ring <= SearchRings; ring++)
            {
                // 이 고리의 칸은 아무리 가까워도 (ring - 1) 칸 넘게 떨어져 있다
                double nearest = (ring - 1) * CellSize;
                if (best <= nearest * nearest) break;
                for (int r = row - ring; r <= row + ring; r++)
                {
                    if (r < 0 || r >= _rows) continue;
                    bool isEdgeRow = r == row - ring || r == row + ring;
                    for (int c = column - ring; c <= column + ring; c += isEdgeRow ? 1 : 2 * ring)
                    {
                        if (c < 0 || c >= _columns) continue;
                        int cell = _cellAt[r * _columns + c];
                        if (cell == NoCell) continue;
                        double dx = _cellX[cell] - x;
                        double dy = _cellY[cell] - y;
                        double cost = dx * dx + dy * dy;
                        if (cost >= best) continue;
                        if (!_field.CanWalk(x, y, _cellX[cell], _cellY[cell]))
                        {
                            cost += _field.IsBlockedByHigh(x, y, _cellX[cell], _cellY[cell]) ? BlockedPenalty : DetourPenalty;
                        }

                        if (cost >= best) continue;
                        best = cost;
                        bestCell = cell;
                    }
                }
            }

            return bestCell;
        }

        /// <summary>두 칸 사이의 거리 (u). 걸어서는 못 가면 아주 큰 값이다.</summary>
        public double CellDistance(int from, int to)
        {
            ushort distance = _distances[from * CellCount + to];
            return distance == Unreachable ? double.MaxValue : distance * DistanceUnit;
        }

        /// <summary>고양이가 달려야 하는 거리 (u). 상자는 셈하지 않는다.</summary>
        public double Distance(double ax, double ay, double bx, double by)
        {
            return _field.CanWalk(ax, ay, bx, by) ? Geometry.Distance(ax, ay, bx, by) : CellDistance(CellNear(ax, ay), CellNear(bx, by));
        }

        /// <summary>
        /// 거기로 가려면 지금 곧게 향할 자리. 길 표를 따라 내다보며 곧게 갈 수 있는 가장 먼 칸을 고른다.
        /// goalCell 은 같은 곳으로 가는 동안 이어서 넘긴다 (처음에는 Unknown): 은박지 속의 목적지는 가까운 칸을 찾는 값이 크다.
        /// </summary>
        public void NextPoint(double x, double y, double goalX, double goalY, ref int goalCell, out double nextX, out double nextY)
        {
            nextX = goalX;
            nextY = goalY;
            if (_field.CanWalk(x, y, goalX, goalY)) return;

            if (goalCell == Unknown) goalCell = CellNear(goalX, goalY);
            int target = goalCell;
            int cell = CellNear(x, y);
            nextX = _cellX[cell];
            nextY = _cellY[cell];
            int row = target * CellCount;
            for (int i = 0; i < LookAhead && cell != target; i++)
            {
                int best = NoCell;
                int bestCost = Unreachable;
                for (int link = 0; link < LinkCount; link++)
                {
                    int neighbour = _links[cell * LinkCount + link];
                    if (neighbour == NoCell) continue;
                    int cost = _distances[row + neighbour] + LinkCost(link);
                    if (cost >= bestCost) continue;
                    bestCost = cost;
                    best = neighbour;
                }

                if (best == NoCell || !_field.CanWalk(x, y, _cellX[best], _cellY[best])) return;
                cell = best;
                nextX = _cellX[cell];
                nextY = _cellY[cell];
            }
        }

        private static int LinkCost(int link)
        {
            if (link < 4) return StraightCost;
            return link < 8 ? DiagonalCost : KnightCost;
        }

        private static void GetLinkOffset(int link, out int column, out int row)
        {
            // 0–3 곧은 넷, 4–7 대각선, 8–15 건너는 여덟
            int signA = (link & 1) == 0 ? 1 : -1;
            int signB = (link & 2) == 0 ? 1 : -1;
            if (link < 4)
            {
                column = signB > 0 ? signA : 0;
                row = signB > 0 ? 0 : signA;
            }
            else if (link < 8)
            {
                column = signA;
                row = signB;
            }
            else
            {
                bool isWide = link < 12;
                column = isWide ? 2 * signA : signA;
                row = isWide ? signB : 2 * signB;
            }
        }

        private double PlaceX(int place)
        {
            return _left + (place % _columns + 0.5) * CellSize;
        }

        private double PlaceY(int place)
        {
            return (place / _columns + 0.5) * CellSize;
        }

        private List<int> FindOpenPlaces()
        {
            var open = new List<int>();
            for (int place = 0; place < _cellAt.Length; place++)
            {
                _cellAt[place] = NoCell;
                if (IsOpen(PlaceX(place), PlaceY(place))) open.Add(place);
            }

            return open;
        }

        private bool IsOpen(double x, double y)
        {
            if (_field.IsForbiddenToCat(x, y)) return false;
            foreach (WallSegment wall in _field.Hole.Walls)
            {
                if (wall.IsHigh && Geometry.PointToSegmentSquared(x, y, wall.X1, wall.Y1, wall.X2, wall.Y2) < WallClearance * WallClearance) return false;
            }

            foreach (MochiData mochi in _field.Hole.Mochis)
            {
                if (Geometry.Distance(x, y, mochi.X, mochi.Y) < mochi.Radius + MochiClearance) return false;
            }

            return true;
        }

        // 벽 바깥이나 물에 갇힌 칸은 버린다: 표가 작아지고, "모든 칸에서 모든 칸으로" 가 참이 된다
        private List<int> KeepReachable(List<int> open)
        {
            foreach (int place in open) _cellAt[place] = place;
            var seen = new bool[_cellAt.Length];
            var queue = new Queue<int>();
            Visit(FindPlaceNear(_field.Hole.TeeX, _field.Hole.TeeY), seen, queue);
            while (queue.Count > 0)
            {
                int place = queue.Dequeue();
                for (int link = 0; link < LinkCount; link++)
                {
                    int next = Neighbour(place, link);
                    if (next != NoCell && !seen[next]) Visit(next, seen, queue);
                }

                foreach (BoxData box in _field.Hole.Boxes)
                {
                    if (Geometry.Distance(PlaceX(place), PlaceY(place), box.InX, box.InY) < CellSize) Visit(FindPlaceNear(box.CatOutX, box.CatOutY), seen, queue);
                }
            }

            return open.FindAll(place => seen[place]);
        }

        private static void Visit(int place, bool[] seen, Queue<int> queue)
        {
            if (seen[place]) return;
            seen[place] = true;
            queue.Enqueue(place);
        }

        private int FindPlaceNear(double x, double y)
        {
            int best = NoCell;
            double bestDistance = double.MaxValue;
            for (int place = 0; place < _cellAt.Length; place++)
            {
                if (_cellAt[place] == NoCell) continue;
                double distance = Geometry.Distance(x, y, PlaceX(place), PlaceY(place));
                if (distance >= bestDistance || !_field.CanWalk(x, y, PlaceX(place), PlaceY(place))) continue;
                bestDistance = distance;
                best = place;
            }

            if (best == NoCell) throw new InvalidOperationException("고양이가 설 칸이 없다: " + x + ", " + y);
            return best;
        }

        // 격자의 이웃 자리. 곧게 갈 수 없으면 없다. 아직 번호를 매기기 앞이라 _cellAt 은 자리 번호를 담고 있다.
        private int Neighbour(int place, int link)
        {
            GetLinkOffset(link, out int dc, out int dr);
            int column = place % _columns + dc;
            int row = place / _columns + dr;
            if (column < 0 || row < 0 || column >= _columns || row >= _rows) return NoCell;
            int next = row * _columns + column;
            if (_cellAt[next] == NoCell || !_field.CanWalk(PlaceX(place), PlaceY(place), PlaceX(next), PlaceY(next))) return NoCell;
            return next;
        }

        private void Number(List<int> places)
        {
            if (places.Count > MaxCells) throw new InvalidOperationException("홀이 너무 크다: 칸 " + places.Count);
            for (int place = 0; place < _cellAt.Length; place++) _cellAt[place] = NoCell;
            for (int cell = 0; cell < places.Count; cell++)
            {
                _cellAt[places[cell]] = cell;
                _cellX[cell] = PlaceX(places[cell]);
                _cellY[cell] = PlaceY(places[cell]);
            }
        }

        private int[] BuildLinks()
        {
            var links = new int[CellCount * LinkCount];
            for (int place = 0; place < _cellAt.Length; place++)
            {
                int cell = _cellAt[place];
                if (cell == NoCell) continue;
                for (int link = 0; link < LinkCount; link++)
                {
                    int next = Neighbour(place, link);
                    links[cell * LinkCount + link] = next == NoCell ? NoCell : _cellAt[next];
                }
            }

            return links;
        }

        // 칸마다 다익스트라 한 번. 더미의 값은 (거리 << 12 | 칸) 이라 수 하나로 견준다.
        private ushort[] BuildDistances()
        {
            var distances = new ushort[CellCount * CellCount];
            Array.Fill(distances, Unreachable);
            var heap = new uint[CellCount * LinkCount + 1];
            for (int source = 0; source < CellCount; source++)
            {
                int row = source * CellCount;
                distances[row + source] = 0;
                int count = 0;
                Push(heap, ref count, (uint)source);
                while (count > 0)
                {
                    uint top = Pop(heap, ref count);
                    int cell = (int)(top & (MaxCells - 1));
                    int distance = (int)(top >> NodeBits);
                    if (distance > distances[row + cell]) continue;
                    for (int link = 0; link < LinkCount; link++)
                    {
                        int next = _links[cell * LinkCount + link];
                        if (next == NoCell) continue;
                        int through = distance + LinkCost(link);
                        if (through >= distances[row + next]) continue;
                        distances[row + next] = (ushort)through;
                        Push(heap, ref count, ((uint)through << NodeBits) | (uint)next);
                    }
                }
            }

            return distances;
        }

        private static void Push(uint[] heap, ref int count, uint value)
        {
            int index = count++;
            while (index > 0)
            {
                int parent = (index - 1) >> 1;
                if (heap[parent] <= value) break;
                heap[index] = heap[parent];
                index = parent;
            }

            heap[index] = value;
        }

        private static uint Pop(uint[] heap, ref int count)
        {
            uint top = heap[0];
            uint last = heap[--count];
            int index = 0;
            while (true)
            {
                int child = 2 * index + 1;
                if (child >= count) break;
                if (child + 1 < count && heap[child + 1] < heap[child]) child++;
                if (heap[child] >= last) break;
                heap[index] = heap[child];
                index = child;
            }

            heap[index] = last;
            return top;
        }
    }
}
