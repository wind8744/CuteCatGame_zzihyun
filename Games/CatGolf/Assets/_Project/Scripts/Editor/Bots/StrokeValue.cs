using System;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>공이 거기 서면 몇 타가 남았나. 0.5 u 칸마다 하나씩 두고 되풀이해 셈하며 고친다.</summary>
    internal sealed class StrokeValue
    {
        public const double CellSize = 0.5;

        private const double Hopeless = 20.0;
        private const double UsualShot = 5.0;
        private const double TapInDistance = 0.9;
        private const double ClearanceScale = 0.9;

        private readonly Field _field;
        private readonly double _left;

        public StrokeValue(Field field, WalkMap map)
        {
            _field = field;
            HoleData hole = field.Hole;
            Columns = (int)Math.Round(hole.Width / CellSize);
            Rows = (int)Math.Round(hole.Height / CellSize);
            _left = -hole.Width / 2.0;
            IsPlace = new bool[Columns * Rows];
            Values = new double[Columns * Rows];
            for (int cell = 0; cell < Values.Length; cell++)
            {
                double clearance = field.Tuning.BallRadius * ClearanceScale;
                IsPlace[cell] = BotMath.IsClearOfWalls(field, X(cell), Y(cell), clearance) && BotMath.IsClearOfMochis(field, X(cell), Y(cell), clearance);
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
            return _left + (cell % Columns + 0.5) * CellSize;
        }

        public double Y(int cell)
        {
            return (cell / Columns + 0.5) * CellSize;
        }

        /// <summary>그 자리의 값. 벽 너머의 칸은 섞지 않는다.</summary>
        public double At(double x, double y)
        {
            HoleData hole = _field.Hole;
            double toCup = Geometry.Distance(x, y, hole.CupX, hole.CupY);
            if (toCup < TapInDistance && BotMath.HasClearRoll(_field, x, y, hole.CupX, hole.CupY)) return 1.0 + 0.02 * toCup;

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
