using System;
using CatGames.CatGolf.Sim;

namespace CatGames.CatGolf.Bots
{
    /// <summary>칸마다, 방향마다, 빠르기마다 덮쳐 친 공이 어디에서 끝나는가. 계획하는 봇이 덮칠 방향을 고를 때 읽는다.</summary>
    internal sealed class BatTable
    {
        public const int Directions = 36;

        private const int Speeds = 8;
        private const double SpeedStep = 0.85;
        private const int PerCell = Directions * Speeds;

        private readonly Field _field;
        private readonly WalkMap _map;
        private readonly StrokeValue _value;
        private readonly BallEnd[] _ends;
        private readonly double[] _endX;
        private readonly double[] _endY;
        private readonly double[] _left;

        public BatTable(Field field, WalkMap map, StrokeValue value)
        {
            _field = field;
            _map = map;
            _value = value;
            int count = value.Values.Length * PerCell;
            _ends = new BallEnd[count];
            _endX = new double[count];
            _endY = new double[count];
            _left = new double[count];
            BotDesk.ForEach(value.Values.Length, field, map, Fill);
        }

        /// <summary>칸의 값이 바뀐 뒤 표를 다시 셈한다.</summary>
        public void Refresh()
        {
            BotDesk.ForEach(_value.Values.Length, _field, _map, (cell, _) =>
            {
                if (!_value.IsPlace[cell]) return;
                for (int i = cell * PerCell; i < (cell + 1) * PerCell; i++)
                {
                    _left[i] = _ends[i] == BallEnd.Holed ? 0.0 : _value.At(_endX[i], _endY[i]);
                }
            });
        }

        /// <summary>그렇게 치면 몇 타가 남나. 물에 빠진 공은 덮친 자리가 아니라 톡을 친 자리로 돌아가므로 그 자리의 값(fromStart)을 받는다.</summary>
        public double Look(int cell, int direction, double speed, double fromStart)
        {
            double f = Math.Min(Speeds - 1, Math.Max(0.0, speed / SpeedStep - 1.0));
            int slow = (int)f;
            int fast = Math.Min(Speeds - 1, slow + 1);
            double part = f - slow;
            int row = (cell * Directions + (direction % Directions + Directions) % Directions) * Speeds;
            return LeftOf(row + slow, fromStart) * (1.0 - part) + LeftOf(row + fast, fromStart) * part;
        }

        private double LeftOf(int index, double fromStart)
        {
            return _ends[index] == BallEnd.Water ? fromStart : _left[index];
        }

        private void Fill(int cell, BotDesk desk)
        {
            if (!_value.IsPlace[cell]) return;
            for (int d = 0; d < Directions; d++)
            {
                for (int s = 0; s < Speeds; s++)
                {
                    BallState ball = BallState.At(_value.X(cell), _value.Y(cell), (s + 1) * SpeedStep, 0.0);
                    Stroke.Resolve(_field, ball, PounceInput.BatAtAngle(d * 2.0 * Math.PI / Directions), desk.Trial, 0);
                    int i = (cell * Directions + d) * Speeds + s;
                    ref readonly BallState last = ref desk.Trial[desk.Trial.LastTick];
                    _ends[i] = desk.Trial.End;
                    _endX[i] = last.X;
                    _endY[i] = last.Y;
                }
            }
        }
    }
}
