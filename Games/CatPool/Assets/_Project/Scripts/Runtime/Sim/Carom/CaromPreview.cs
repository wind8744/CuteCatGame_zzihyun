using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 옆 당구대의 겨눔선 (M2 §5.5): 첫 공까지의 길(쿠션을 거쳐도), 유령 공, 맞은 공의 화살, 첫 공 뒤 내 공의 짧은 길.
    /// 본게임과 같은 SpinRoller 로 그 세기와 당점 그대로 굴리므로 선의 점은 정말 지나갈 자리다. 한 번 만들어 다시 쓴다. Compute 는 할당하지 않는다.
    /// </summary>
    public sealed class CaromPreview
    {
        private readonly CaromSetup _setup;
        private readonly SpinRoller _roller;
        private readonly CaromRecord _record;
        private readonly double[] _xs;
        private readonly double[] _ys;
        private readonly CaromEvent[] _cushions;
        private double _run;
        private double _longest;
        private int _start;

        public CaromPreview(CaromSetup setup)
        {
            _setup = setup;
            _roller = new SpinRoller(setup);
            _record = new CaromRecord(setup);

            // 점 사이를 띄우므로 틱보다 많아지지 않는다. 쿠션과 공에 닿은 자리만 더 든다
            _cushions = new CaromEvent[(int)setup.Tuning.PreviewCushions + 2];
            int room = setup.MaxTicks + _cushions.Length + 4;
            _xs = new double[room];
            _ys = new double[room];
        }

        /// <summary>선의 점의 수와 자리. 처음이 내 공이고, 첫 공에 닿은 자리(유령 공)가 GhostIndex 다.</summary>
        public int PointCount { get; private set; }

        /// <summary>첫 공에 닿은 점의 번호. 그 뒤의 점이 첫 공 뒤의 길이다. 공에 닿지 않으면 마지막 점이다.</summary>
        public int GhostIndex { get; private set; }

        /// <summary>처음 닿는 공. 사구의 상대 공일 수도 있다. 보이는 데까지 없으면 None 이다.</summary>
        public int Hit { get; private set; }

        /// <summary>보이는 길 안에서 그다음에 닿는 다른 공. 없으면 None 이고, 있으면 선이 거기서 끝난다.</summary>
        public int NextHit { get; private set; }

        /// <summary>맞은 공이 가는 화살의 끝. 시작은 그 공의 자리다.</summary>
        public double ArrowX { get; private set; }
        public double ArrowY { get; private set; }

        /// <summary>선 위에서 내 공이 맞히는 쿠션들 (첫 공의 앞과 뒤 모두).</summary>
        public int CushionCount { get; private set; }

        public double PointX(int index) => _xs[index];

        public double PointY(int index) => _ys[index];

        public ref readonly CaromEvent CushionAt(int index) => ref _cushions[index];

        /// <summary>지금 판에서 Shooter 가 이렇게 칠 때의 선을 셈한다.</summary>
        public void Compute(CaromMatch match, in CaromShot shot)
        {
            int side = match.Shooter;
            _roller.Balls.CopyFrom(match.Balls);
            _roller.Strike(side, shot, match.HeldBy(1 - side), match.SeatOf(side));
            _record.Begin(_roller);
            PointCount = 0;
            CushionCount = 0;
            Hit = CaromBalls.None;
            NextHit = CaromBalls.None;
            ArrowX = 0.0;
            ArrowY = 0.0;
            _run = 0.0;
            _start = 0;
            _longest = double.PositiveInfinity;
            int cue = _roller.Cue;
            AddPoint(_roller.Balls.Xs[cue], _roller.Balls.Ys[cue], true);
            bool isOpen = true;
            int seen = 0;
            for (int tick = 1; isOpen && tick <= _setup.MaxTicks && _roller.Step(tick, _record); tick++)
            {
                for (; isOpen && seen < _record.EventCount; seen++) isOpen = Follow(_record.EventAt(seen));
                if (isOpen) isOpen = AddPoint(_roller.Balls.Xs[cue], _roller.Balls.Ys[cue], false);
            }

            // 멎은 자리까지 잇는다
            if (isOpen) AddPoint(_roller.Balls.Xs[cue], _roller.Balls.Ys[cue], true);
            if (Hit == CaromBalls.None) GhostIndex = PointCount - 1;
        }

        // 일 하나를 선에 더한다. 선이 여기서 끝나면 false 다
        private bool Follow(in CaromEvent happened)
        {
            int cue = _roller.Cue;
            if (happened.Kind == CaromEventKind.Cushion)
            {
                if (happened.Ball != cue) return true;
                if (!AddPoint(happened.X, happened.Y, true)) return false;
                _cushions[CushionCount++] = happened;
                if (Hit == CaromBalls.None) return CushionCount <= _setup.Tuning.PreviewCushions;
                _longest = Math.Min(_longest, _run + _setup.Tuning.PreviewBounce);
                return CushionCount < _cushions.Length;
            }

            if (happened.Ball != cue && happened.Other != cue) return true;
            bool isFirst = happened.Ball == cue;
            int other = isFirst ? happened.Other : happened.Ball;
            if (other == Hit) return true;
            if (!AddPoint(isFirst ? happened.X : happened.OtherX, isFirst ? happened.Y : happened.OtherY, true)) return false;
            if (Hit != CaromBalls.None)
            {
                NextHit = other;
                return false;
            }

            Hit = other;
            GhostIndex = PointCount - 1;
            _run = 0.0;
            _start = PointCount - 1;
            _longest = _setup.Tuning.PreviewAfter;
            _roller.VelocityOf(other, out double velocityX, out double velocityY);
            double speed = Math.Sqrt(velocityX * velocityX + velocityY * velocityY);
            double arrow = speed > 0.0 ? _setup.Tuning.PreviewArrow / speed : 0.0;
            ArrowX = (isFirst ? happened.OtherX : happened.X) + velocityX * arrow;
            ArrowY = (isFirst ? happened.OtherY : happened.Y) + velocityY * arrow;
            return true;
        }

        // 가장 긴 길이를 넘으면 그 길이에서 자르고 false 다
        private bool AddPoint(double x, double y, bool isCorner)
        {
            if (PointCount > 0)
            {
                double dx = x - _xs[PointCount - 1];
                double dy = y - _ys[PointCount - 1];
                double length = Math.Sqrt(dx * dx + dy * dy);
                if (_run + length >= _longest)
                {
                    double part = length > 0.0 ? (_longest - _run) / length : 0.0;
                    x = _xs[PointCount - 1] + dx * part;
                    y = _ys[PointCount - 1] + dy * part;
                    _run = _longest;
                    Keep(x, y);
                    return false;
                }

                if (!isCorner && length < _setup.Tuning.PreviewStep) return true;
                if (length == 0.0 && PointCount - 1 > _start) return true;
                _run += length;
            }

            Keep(x, y);
            return true;
        }

        private void Keep(double x, double y)
        {
            _xs[PointCount] = x;
            _ys[PointCount] = y;
            PointCount++;
        }
    }
}
