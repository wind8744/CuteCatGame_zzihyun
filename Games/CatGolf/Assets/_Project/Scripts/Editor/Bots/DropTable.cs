using System;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>덮친 자리(0.25 u) × 방향(5도) × 빠르기마다, 그렇게 친 공이 컵에 들어가는지의 표. 한 수 찾기의 값 대부분이라 오차마다 새로 만들지 않고 함께 쓴다.</summary>
    public sealed class DropTable
    {
        internal const int Directions = 72;

        private const double CellSize = 0.25;
        private const int Speeds = 10;
        private const int SlowestSpeed = 2;
        private const double SpeedStep = 0.75;
        private const double CellClearance = 0.2;

        private readonly Field _field;
        private readonly double _left;
        private readonly int _columns;
        private readonly int _rows;
        private readonly bool[] _drops;

        public DropTable(Field field, WalkMap map)
        {
            _field = field;
            _left = -field.Hole.Width / 2.0;
            _columns = (int)Math.Round(field.Hole.Width / CellSize);
            _rows = (int)Math.Round(field.Hole.Height / CellSize);
            _drops = new bool[_columns * _rows * Directions * Speeds];
            BotDesk.ForEach(_columns * _rows, field, map, Fill);
        }

        internal static double AngleOf(int direction)
        {
            return direction * 2.0 * Math.PI / Directions;
        }

        internal static int SpeedOf(double speed)
        {
            return Math.Min(Speeds - 1, Math.Max(0, (int)Math.Round(speed / SpeedStep - 1.0)));
        }

        /// <summary>그 자리의 칸. 홀 밖이면 -1.</summary>
        internal int CellOf(double x, double y)
        {
            int column = (int)Math.Floor((x - _left) / CellSize);
            int row = (int)Math.Floor(y / CellSize);
            return column < 0 || row < 0 || column >= _columns || row >= _rows ? -1 : row * _columns + column;
        }

        /// <summary>방향은 한 바퀴를 넘어도 된다.</summary>
        internal bool Drops(int cell, int direction, int speed)
        {
            return _drops[(cell * Directions + (direction + Directions) % Directions) * Speeds + speed];
        }

        private void Fill(int cell, BotDesk desk)
        {
            double x = _left + (cell % _columns + 0.5) * CellSize;
            double y = (cell / _columns + 0.5) * CellSize;
            if (!BotMath.IsClearOfWalls(_field, x, y, CellClearance)) return;
            for (int d = 0; d < Directions; d++)
            {
                for (int s = SlowestSpeed; s < Speeds; s++)
                {
                    BallState ball = BallState.At(x, y, (s + 1) * SpeedStep, 0.0);
                    Stroke.Resolve(_field, ball, PounceInput.BatAtAngle(AngleOf(d)), desk.Trial, 0);
                    _drops[(cell * Directions + d) * Speeds + s] = desk.Trial.End == BallEnd.Holed;
                }
            }
        }
    }
}
