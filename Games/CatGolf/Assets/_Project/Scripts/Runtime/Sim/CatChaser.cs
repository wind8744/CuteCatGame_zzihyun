using System;

namespace CatGames.CatGolf.Sim
{
    /// <summary>
    /// 공을 쫓는 고양이. 공의 지금 자리가 아니라, 공이 지나갈 자리 가운데 가장 빨리 만날 수 있는 곳으로 달린다 (허브 §6.2).
    /// 상자는 따라 들어가고, 볕에 들어서면 눕고, 캣닢을 밟으면 빨라진다.
    /// </summary>
    public sealed class CatChaser
    {
        // 만날 자리를 고를 때 이만큼 모자라도 닿는 것으로 친다 (멈춰 서는 거리쯤)
        private const double MeetSlack = 0.5;

        // 만날 자리를 찾는 틱의 간격: 가까운 앞은 하나씩, 그 뒤는 셋씩
        private const int FineTicks = 9;
        private const int CoarseStride = 3;

        // 겨눈 자리에 이만큼 (거리의 제곱) 다가오면 다시 고른다
        private const double ArrivedSquared = 0.2;

        // 돌아가는 길은 자주 다시 본다. 곧게 보이면 오래 간다.
        private const int DetourRecheckTicks = 4;
        private const int StraightRecheckTicks = SimClock.TicksPerSecond;
        private const double BoxStop = 0.05;

        // 상자를 지나는 데 드는 시간과, 길이로 친 값
        private const int BoxTicks = 6;
        private const double BoxPathCost = 0.8;

        private const int None = -1;

        private readonly Field _field;
        private readonly WalkMap _map;
        private readonly BoxData[] _boxes;
        private readonly double _stepLength;
        private readonly double _catnipBoost;
        private readonly double _stopDistance;

        private CatState _cat;
        private int _startTick;
        private int _meetTick;
        private int _nextLookTick;
        private int _box;
        private int _boxTicksLeft;
        private bool _isLate;
        private int _goalCell;
        private double _goalX;
        private double _goalY;
        private double _wayX;
        private double _wayY;

        public CatChaser(Field field, WalkMap map)
        {
            _field = field;
            _map = map;
            _boxes = field.Hole.Boxes;
            _stepLength = field.Tuning.CatSpeed * SimClock.Dt;
            _catnipBoost = field.Tuning.CatnipBoost;
            _stopDistance = field.Tuning.CatStopDistance;
        }

        public CatState Cat => _cat;

        /// <summary>그 자리에 세운다. startTick 부터 달린다.</summary>
        public void Place(double x, double y, int startTick, bool hasCatnip)
        {
            _cat = new CatState { X = x, Y = y, Mode = CatMode.Waiting, HasCatnip = hasCatnip };
            _startTick = startTick;
            _meetTick = None;
            _nextLookTick = 0;
            _box = None;
            _boxTicksLeft = 0;
            _isLate = false;
        }

        /// <summary>tick 에서 다음 틱까지 움직인다.</summary>
        public void Step(int tick, BallTrack track)
        {
            if (tick < _startTick || _cat.Mode == CatMode.Napping) return;
            if (_boxTicksLeft > 0)
            {
                if (--_boxTicksLeft == 0) _cat.Mode = CatMode.Running;
                return;
            }

            _cat.Mode = CatMode.Running;
            if (NeedsPlan(tick)) Plan(tick, track);
            if (tick >= _nextLookTick) Look(tick);
            if (ReadFloor()) return;
            Run(tick);
            if (_box != None && SquaredTo(_goalX, _goalY) < ArrivedSquared) PassBox();
        }

        private bool NeedsPlan(int tick)
        {
            if (_meetTick == None) return true;

            // 공보다 먼저 닿을 자리가 없다고 한 번 나왔으면 달리는 동안에도 생기지 않는다. 공이 끝나는 자리로 그냥 간다.
            if (_isLate) return false;
            return tick >= _meetTick || (_box == None && SquaredTo(_goalX, _goalY) < ArrivedSquared);
        }

        // 공이 지나갈 자리를 앞에서부터 보며, 공보다 늦지 않게 닿는 첫 자리를 고른다. 없으면 공이 끝나는 자리다.
        private void Plan(int tick, BallTrack track)
        {
            double stepLength = _cat.HasCatnip ? _stepLength * _catnipBoost : _stepLength;
            int last = track.LastTick;
            int cell = None;
            int meet = None;
            int through = None;
            for (int t = tick; t <= last; t += t - tick < FineTicks ? 1 : CoarseStride)
            {
                ref readonly BallState ball = ref track[t];
                double canRun = (t - tick + 1) * stepLength + MeetSlack;
                if (AtLeast(ball.X, ball.Y) > canRun || _field.IsForbiddenToCat(ball.X, ball.Y)) continue;
                if (PathLength(ball.X, ball.Y, ref cell, out through) > canRun) continue;
                meet = t;
                break;
            }

            _isLate = meet == None;
            if (_isLate)
            {
                meet = last;
                PathLength(track[last].X, track[last].Y, ref cell, out through);
            }

            _meetTick = Math.Min(Math.Max(meet, tick + 1), last);
            _box = through;
            _goalX = _box != None ? _boxes[_box].InX : track[_meetTick].X;
            _goalY = _box != None ? _boxes[_box].InY : track[_meetTick].Y;
            _goalCell = WalkMap.Unknown;
            _nextLookTick = tick;
        }

        // 길을 재지 않고도 아는 가장 짧은 거리. 못 닿을 자리를 싸게 거른다.
        private double AtLeast(double x, double y)
        {
            double least = Geometry.Distance(_cat.X, _cat.Y, x, y);
            foreach (ref readonly BoxData box in _boxes.AsSpan())
            {
                double through = Geometry.Distance(_cat.X, _cat.Y, box.InX, box.InY) + BoxPathCost + Geometry.Distance(box.CatOutX, box.CatOutY, x, y);
                if (through < least) least = through;
            }

            return least;
        }

        private double PathLength(double x, double y, ref int cell, out int through)
        {
            through = None;
            double shortest = Walk(x, y, ref cell);
            for (int i = 0; i < _boxes.Length; i++)
            {
                ref readonly BoxData box = ref _boxes[i];
                double length = Walk(box.InX, box.InY, ref cell) + BoxPathCost + _map.Distance(box.CatOutX, box.CatOutY, x, y);
                if (length >= shortest) continue;
                shortest = length;
                through = i;
            }

            return shortest;
        }

        // 고양이가 선 칸은 한 번만 찾는다
        private double Walk(double x, double y, ref int cell)
        {
            if (_field.CanWalk(_cat.X, _cat.Y, x, y)) return Geometry.Distance(_cat.X, _cat.Y, x, y);
            if (cell == None) cell = _map.CellNear(_cat.X, _cat.Y);
            return _map.CellDistance(cell, _map.CellNear(x, y));
        }

        private void Look(int tick)
        {
            _map.NextPoint(_cat.X, _cat.Y, _goalX, _goalY, ref _goalCell, out _wayX, out _wayY);
            _nextLookTick = tick + (IsStraight() ? StraightRecheckTicks : DetourRecheckTicks);
        }

        private bool IsStraight()
        {
            return _wayX == _goalX && _wayY == _goalY;
        }

        // 선 자리의 바닥. 볕이면 눕고 true 다.
        private bool ReadFloor()
        {
            if (!_cat.HasCatnip && _field.IsOn(ZoneKind.Catnip, _cat.X, _cat.Y))
            {
                // 빨라졌으니 만날 자리를 다시 고른다
                _cat.HasCatnip = true;
                _meetTick = None;
            }

            if (!_field.IsOn(ZoneKind.Sun, _cat.X, _cat.Y)) return false;
            _cat.Mode = CatMode.Napping;
            return true;
        }

        private void Run(int tick)
        {
            double dx = _wayX - _cat.X;
            double dy = _wayY - _cat.Y;
            double length = Math.Sqrt(dx * dx + dy * dy);
            double step = _cat.HasCatnip ? _stepLength * _catnipBoost : _stepLength;
            if (!IsStraight() && length <= step)
            {
                // 길목에는 꼭 맞춰 선다. 조금 앞에서 멈추면 다음 길목까지의 선이 은박지 모서리에 걸려 영영 낄 수 있다.
                // 길 표가 보장하는 것은 칸의 가운데에서 이웃 칸까지다.
                _cat.X = _wayX;
                _cat.Y = _wayY;
                _nextLookTick = tick + 1;
                return;
            }

            double stop = !IsStraight() ? 0.0 : _box != None ? BoxStop : _stopDistance;
            if (length <= stop)
            {
                _nextLookTick = tick + 1;
                return;
            }

            step = Math.Min(step, length - stop);
            _cat.X += dx / length * step;
            _cat.Y += dy / length * step;
        }

        private void PassBox()
        {
            _cat.X = _boxes[_box].CatOutX;
            _cat.Y = _boxes[_box].CatOutY;
            _cat.Mode = CatMode.InBox;
            _boxTicksLeft = BoxTicks;
            _meetTick = None;
            _box = None;
        }

        private double SquaredTo(double x, double y)
        {
            double dx = x - _cat.X;
            double dy = y - _cat.Y;
            return dx * dx + dy * dy;
        }
    }
}
