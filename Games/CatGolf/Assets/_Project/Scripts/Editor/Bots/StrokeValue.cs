using System;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>
    /// 공이 거기 서면 몇 타가 남았나. 0.5 u 칸마다 하나씩 두고 되풀이해 셈하며 고친다.
    /// 모찌의 배에 붙어 선 공은 칸이 따로다: 배 쪽으로는 칠 수 없어 반 걸음 옆의 칸보다 한 타가 더 든다. 옆 칸의 값을 빌려 쓰면
    /// "한 타 남았다" 고 믿은 봇이 배에 붙은 채 제자리 톡만 되풀이한다 (모찌의 복도에서 겪었다).
    /// </summary>
    internal sealed class StrokeValue
    {
        public const double CellSize = 0.5;

        private const double Hopeless = 20.0;
        private const double UsualShot = 5.0;
        private const double TapInDistance = 0.9;
        private const double ClearanceScale = 0.9;

        // 모찌마다 배 둘레의 칸 수와, 붙어 있다고 볼 틈 (u)
        private const int BellyCells = 24;
        private const double BellyGap = 0.05;

        private readonly Field _field;
        private readonly double _left;
        private readonly int _floorCells;

        public StrokeValue(Field field, WalkMap map)
        {
            _field = field;
            HoleData hole = field.Hole;
            Columns = (int)Math.Round(hole.Width / CellSize);
            Rows = (int)Math.Round(hole.Height / CellSize);
            _left = -hole.Width / 2.0;
            _floorCells = Columns * Rows;
            IsPlace = new bool[_floorCells + hole.Mochis.Length * BellyCells];
            Values = new double[IsPlace.Length];
            for (int cell = 0; cell < Values.Length; cell++)
            {
                double clearance = field.Tuning.BallRadius * ClearanceScale;
                IsPlace[cell] = BotMath.IsClearOfWalls(field, X(cell), Y(cell), clearance) && (cell >= _floorCells || BotMath.IsClearOfMochis(field, X(cell), Y(cell), clearance));
                double walk = map.CellDistance(map.CellNear(X(cell), Y(cell)), map.CellNear(hole.CupX, hole.CupY));
                Values[cell] = Math.Min(Hopeless, 1.0 + walk / UsualShot);
            }
        }

        public int Columns { get; }
        public int Rows { get; }
        public bool[] IsPlace { get; }
        public double[] Values { get; set; }

        public double X(int cell)
        {
            if (cell >= _floorCells) return BellyOf(cell).X + BellyReach(BellyOf(cell)) * Math.Cos(BellyAngle(cell));
            return _left + (cell % Columns + 0.5) * CellSize;
        }

        public double Y(int cell)
        {
            if (cell >= _floorCells) return BellyOf(cell).Y + BellyReach(BellyOf(cell)) * Math.Sin(BellyAngle(cell));
            return (cell / Columns + 0.5) * CellSize;
        }

        /// <summary>그 자리의 값. 벽 너머의 칸은 섞지 않는다.</summary>
        public double At(double x, double y)
        {
            HoleData hole = _field.Hole;
            double toCup = Geometry.Distance(x, y, hole.CupX, hole.CupY);
            if (toCup < TapInDistance && BotMath.HasClearRoll(_field, x, y, hole.CupX, hole.CupY)) return 1.0 + 0.02 * toCup;

            if (TryGetBellyValue(x, y, out double held)) return held;

            double fx = (x - _left) / CellSize - 0.5;
            double fy = y / CellSize - 0.5;
            int column = (int)Math.Floor(fx);
            int row = (int)Math.Floor(fy);
            double weights = 0.0;
            double sum = 0.0;
            for (int r = row; r <= row + 1; r++)
            {
                for (int c = column; c <= column + 1; c++)
                {
                    if (!TryGetCell(c, r, out int cell)) continue;
                    double weight = (1.0 - Math.Abs(fx - c)) * (1.0 - Math.Abs(fy - r));
                    if (weight <= 1e-6 || !IsOpen(x, y, cell)) continue;
                    weights += weight;
                    sum += weight * Values[cell];
                }
            }

            return weights > 0.05 ? sum / weights : NearestValue(x, y, column, row);
        }

        /// <summary>그 자리에서 가장 가까운 칸. 둘레에 없으면 -1.</summary>
        public int CellNear(double x, double y)
        {
            int column = Math.Min(Columns - 1, Math.Max(0, (int)Math.Floor((x - _left) / CellSize)));
            int row = Math.Min(Rows - 1, Math.Max(0, (int)Math.Floor(y / CellSize)));
            if (IsPlace[row * Columns + column]) return row * Columns + column;
            double best = double.MaxValue;
            int bestCell = -1;
            for (int r = row - 1; r <= row + 1; r++)
            {
                for (int c = column - 1; c <= column + 1; c++)
                {
                    if (!TryGetCell(c, r, out int cell)) continue;
                    double distance = Math.Abs(X(cell) - x) + Math.Abs(Y(cell) - y);
                    if (distance >= best) continue;
                    best = distance;
                    bestCell = cell;
                }
            }

            return bestCell;
        }

        private MochiData BellyOf(int cell)
        {
            return _field.Hole.Mochis[(cell - _floorCells) / BellyCells];
        }

        private double BellyReach(MochiData mochi)
        {
            return mochi.Radius + _field.Tuning.BallRadius;
        }

        private double BellyAngle(int cell)
        {
            return (cell - _floorCells) % BellyCells * 2.0 * Math.PI / BellyCells;
        }

        private bool TryGetBellyValue(double x, double y, out double value)
        {
            value = 0.0;
            for (int i = 0; i < _field.Hole.Mochis.Length; i++)
            {
                MochiData mochi = _field.Hole.Mochis[i];
                if (Geometry.Distance(x, y, mochi.X, mochi.Y) > BellyReach(mochi) + BellyGap) continue;
                double turn = Math.Atan2(y - mochi.Y, x - mochi.X) / (2.0 * Math.PI);
                double at = (turn - Math.Floor(turn)) * BellyCells;
                int first = _floorCells + i * BellyCells + (int)at % BellyCells;
                int second = _floorCells + i * BellyCells + ((int)at + 1) % BellyCells;
                if (!IsPlace[first] && !IsPlace[second]) return false;
                double part = !IsPlace[first] ? 1.0 : !IsPlace[second] ? 0.0 : at - Math.Floor(at);
                value = Values[first] * (1.0 - part) + Values[second] * part;
                return true;
            }

            return false;
        }

        private double NearestValue(double x, double y, int column, int row)
        {
            const double WallPenalty = 3.0;
            const double Unknown = 8.0;
            double best = double.MaxValue;
            double value = Unknown;
            for (int ring = 1; ring <= 3 && best == double.MaxValue; ring++)
            {
                for (int r = row - ring; r <= row + 1 + ring; r++)
                {
                    for (int c = column - ring; c <= column + 1 + ring; c++)
                    {
                        if (!TryGetCell(c, r, out int cell)) continue;
                        double distance = Geometry.Distance(X(cell), Y(cell), x, y) + (IsOpen(x, y, cell) ? 0.0 : WallPenalty);
                        if (distance >= best) continue;
                        best = distance;
                        value = Values[cell];
                    }
                }
            }

            return value;
        }

        private bool TryGetCell(int column, int row, out int cell)
        {
            cell = row * Columns + column;
            return column >= 0 && row >= 0 && column < Columns && row < Rows && IsPlace[cell];
        }

        private bool IsOpen(double x, double y, int cell)
        {
            foreach (WallSegment wall in _field.Hole.Walls)
            {
                if (Geometry.Intersects(x, y, X(cell), Y(cell), wall)) return false;
            }

            return true;
        }
    }
}
