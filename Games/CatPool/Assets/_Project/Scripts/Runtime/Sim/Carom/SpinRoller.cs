using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 회전이 있는 공을 굴린다 (M2 §3.1). 식은 시험판의 것이다: 공마다 빠르기와 회전을 따로 들고, 미끄러지다가 구르기로 넘어간다.
    /// 틱의 처음에 천의 마찰을 주고, 틱 안에서는 가장 이른 부딪힘을 찾아 거기까지 옮기고 푸는 것을 되풀이한다.
    /// 찾는 순서는 공 번호 순으로 긴 난간, 짧은 난간, 번호가 더 큰 공이고, 같은 때면 먼저 찾은 것이 이긴다. 만든 뒤에는 할당하지 않는다.
    /// </summary>
    internal sealed class SpinRoller
    {
        // 한 틱에 풀 사건의 한도. 맞닿은 공 여럿이 서로 밀며 0초짜리 사건을 되풀이할 때만 닿는다.
        private const int MaxEventsPerTick = 60;
        private const double TimeLeft = 1e-12;

        // 속이 찬 공: 관성 모멘트가 2/5 mR² 이라, 옆으로 민 힘이 회전을 2.5배로, 미끄럼을 3.5배로 바꾼다
        private const double SpinPerPush = 2.5;
        private const double SlipPerPush = 3.5;
        private const double SlipPerPair = 7.0;
        private const double RollShare = 2.0 / 7.0;

        private readonly CaromSetup _setup;
        private readonly CaromTuning _tuning;
        private readonly CaromJudge _judge;
        private readonly double _tick;
        private readonly double _radius;
        private readonly double _right;
        private readonly double _top;
        private readonly double _touching;
        private readonly double _slideLoss;
        private readonly double _slipLoss;
        private readonly double _rollLoss;
        private readonly double _fade;
        private readonly double[] _xs;
        private readonly double[] _ys;
        private readonly double[] _vx;
        private readonly double[] _vy;
        private readonly double[] _spinX;
        private readonly double[] _spinY;
        private readonly double[] _spinZ;

        // FindFirst 가 찾은 사건
        private CaromEventKind _kind;
        private int _ball;
        private int _other;
        private bool _isSide;

        public SpinRoller(CaromSetup setup)
        {
            _setup = setup;
            _tuning = setup.Tuning;
            _judge = new CaromJudge(setup);
            _tick = setup.TickTime;
            _radius = _tuning.BallRadius;
            _right = setup.Table.Width - _radius;
            _top = setup.Table.Length - _radius;
            _touching = 4.0 * _radius * _radius;
            _slideLoss = _tuning.SlideFriction * _tuning.Gravity * _tick;
            _slipLoss = SlipPerPush * _slideLoss;
            _rollLoss = _tuning.RollFriction * _tuning.Gravity * _tick;
            _fade = _tuning.SideFade * _tick;
            Balls = new CaromBalls(setup.BallCount);
            _xs = Balls.Xs;
            _ys = Balls.Ys;
            _vx = new double[setup.BallCount];
            _vy = new double[setup.BallCount];
            _spinX = new double[setup.BallCount];
            _spinY = new double[setup.BallCount];
            _spinZ = new double[setup.BallCount];
        }

        public CaromBalls Balls { get; }
        public CaromJudge Judge => _judge;
        public int Cue { get; private set; }

        /// <summary>판정이 정해진 때까지의 틱. 아직이면 -1 이다.</summary>
        public int DecidedTick { get; private set; }

        internal double[] SpinXs => _spinX;
        internal double[] SpinYs => _spinY;
        internal double[] SpinZs => _spinZ;

        public void VelocityOf(int ball, out double x, out double y)
        {
            x = _vx[ball];
            y = _vy[ball];
        }

        /// <summary>공 하나가 가진 힘 (질량 1). 시험이 늘지 않는지 본다.</summary>
        public double EnergyOf(int ball)
        {
            double spin = _spinX[ball] * _spinX[ball] + _spinY[ball] * _spinY[ball] + _spinZ[ball] * _spinZ[ball];
            return 0.5 * (_vx[ball] * _vx[ball] + _vy[ball] * _vy[ball]) + 0.5 / SpinPerPush * _radius * _radius * spin;
        }

        /// <summary>그 편의 공을 친다. 나머지 공은 멎어 있다.</summary>
        /// <param name="heldBall">기다리는 고양이가 잡은 공.</param>
        /// <param name="seat">치는 쪽 고양이의 자리.</param>
        public void Strike(int side, in CaromShot shot, int heldBall, int seat)
        {
            Array.Clear(_vx, 0, _vx.Length);
            Array.Clear(_vy, 0, _vy.Length);
            Array.Clear(_spinX, 0, _spinX.Length);
            Array.Clear(_spinY, 0, _spinY.Length);
            Array.Clear(_spinZ, 0, _spinZ.Length);
            Cue = CaromBalls.OwnOf(side);
            DecidedTick = -1;
            double speed = _tuning.TopSpeed * Math.Max(_tuning.LeastPower, Math.Min(1.0, shot.Power));
            double turn = SpinPerPush * speed * _tuning.TipReach / _radius;
            _vx[Cue] = shot.DirectionX * speed;
            _vy[Cue] = shot.DirectionY * speed;
            _spinX[Cue] = -shot.DirectionY * turn * shot.TipY;
            _spinY[Cue] = shot.DirectionX * turn * shot.TipY;
            _spinZ[Cue] = turn * shot.TipX;
            _judge.Begin(side, heldBall, seat);
        }

        /// <summary>다 멎을 때까지 굴리고 구른 틱의 수를 준다.</summary>
        public int Run(CaromRecord record)
        {
            int ticks = 0;
            record?.Begin(this);
            while (ticks < _setup.MaxTicks && Step(ticks + 1, record)) ticks++;
            if (DecidedTick < 0) DecidedTick = ticks;
            return ticks;
        }

        /// <summary>
        /// 점수인지만 알면 될 때까지 굴린다. 판정이 정해지거나 친 공이 멎으면 그친다.
        /// 멎은 친 공에 다른 공이 와서 점수가 바뀌는 드문 일은 뺀다: 봇의 생각에만 쓴다.
        /// </summary>
        public bool RunToVerdict()
        {
            for (int tick = 1; tick <= _setup.MaxTicks && DecidedTick < 0; tick++)
            {
                if (!Step(tick, null)) break;
            }

            return _judge.IsPoint;
        }

        /// <summary>틱 하나를 굴린다. 이미 다 멎었으면 아무것도 안 하고 false 다.</summary>
        public bool Step(int tick, CaromRecord record)
        {
            if (!RubCloth()) return false;
            Advance(tick, record);
            record?.AddTick(this);
            MarkVerdict(tick);
            return true;
        }

        // 친 공이 멎어도 다른 공이 와서 밀 수 있다. 그러면 정해진 것이 아니었다.
        private void MarkVerdict(int tick)
        {
            if (_judge.IsDecided)
            {
                if (DecidedTick < 0) DecidedTick = tick;
                return;
            }

            if (!IsStill(Cue)) DecidedTick = -1;
            else if (DecidedTick < 0) DecidedTick = tick;
        }

        private bool IsStill(int ball)
        {
            return _vx[ball] == 0.0 && _vy[ball] == 0.0 && _spinX[ball] == 0.0 && _spinY[ball] == 0.0;
        }

        // 천의 마찰: 미끄러지면 바닥의 미끄럼을 줄이고, 아니면 구른다. 아직 움직이는 공이 있으면 true 다.
        private bool RubCloth()
        {
            bool isMoving = false;
            for (int i = 0; i < _vx.Length; i++)
            {
                if (IsStill(i))
                {
                    _spinZ[i] = 0.0;
                    continue;
                }

                double vx = _vx[i];
                double vy = _vy[i];
                double slipX = vx - _radius * _spinY[i];
                double slipY = vy + _radius * _spinX[i];
                double slip = Math.Sqrt(slipX * slipX + slipY * slipY);
                if (slip > _slipLoss)
                {
                    double pushX = -_slideLoss * slipX / slip;
                    double pushY = -_slideLoss * slipY / slip;
                    _vx[i] = vx + pushX;
                    _vy[i] = vy + pushY;
                    _spinX[i] += SpinPerPush / _radius * pushY;
                    _spinY[i] -= SpinPerPush / _radius * pushX;
                }
                else
                {
                    vx -= slipX * RollShare;
                    vy -= slipY * RollShare;
                    double speed = Math.Sqrt(vx * vx + vy * vy);
                    double left = speed - _rollLoss;
                    if (left < _tuning.StopSpeed)
                    {
                        _vx[i] = 0.0;
                        _vy[i] = 0.0;
                        _spinX[i] = 0.0;
                        _spinY[i] = 0.0;
                        _spinZ[i] = 0.0;
                        continue;
                    }

                    vx *= left / speed;
                    vy *= left / speed;
                    _vx[i] = vx;
                    _vy[i] = vy;
                    _spinX[i] = -vy / _radius;
                    _spinY[i] = vx / _radius;
                }

                double side = _spinZ[i];
                if (Math.Abs(side) <= _fade) _spinZ[i] = 0.0;
                else _spinZ[i] = side > 0.0 ? side - _fade : side + _fade;
                isMoving = true;
            }

            return isMoving;
        }

        private void Advance(int tick, CaromRecord record)
        {
            double left = _tick;
            for (int i = 0; i < MaxEventsPerTick && left > TimeLeft; i++)
            {
                double time = FindFirst(left);
                for (int ball = 0; ball < _xs.Length; ball++)
                {
                    _xs[ball] += _vx[ball] * time;
                    _ys[ball] += _vy[ball] * time;
                }

                left -= time;
                if (_kind == CaromEventKind.None) return;
                int worth = 0;
                double speed;
                if (_kind == CaromEventKind.Cushion)
                {
                    speed = BounceOffCushion();
                    if (_ball == Cue) worth = _judge.TouchCushion(_xs[_ball], _ys[_ball], _isSide);
                }
                else
                {
                    speed = Collide();
                    if (_ball == Cue) _judge.TouchBall(_other);
                    else if (_other == Cue) _judge.TouchBall(_ball);
                }

                if (record == null) continue;
                int other = _other == CaromBalls.None ? _ball : _other;
                record.Add(new CaromEvent(_kind, tick * _tick - left, _ball, _other, _xs[_ball], _ys[_ball], _xs[other], _ys[other], speed, worth, _judge.Cushions));
            }
        }

        // 지금의 빠르기로 time 안에 처음 일어나는 일까지의 때. 없으면 time 이고 _kind 가 None 이다
        private double FindFirst(double time)
        {
            double first = time;
            _kind = CaromEventKind.None;
            for (int i = 0; i < _xs.Length; i++)
            {
                double x = _xs[i];
                double y = _ys[i];
                double vx = _vx[i];
                double vy = _vy[i];
                if (vx != 0.0) FindCushion(i, x, vx, _right, true, ref first);
                if (vy != 0.0) FindCushion(i, y, vy, _top, false, ref first);
                for (int j = i + 1; j < _xs.Length; j++)
                {
                    double wx = _vx[j] - vx;
                    double wy = _vy[j] - vy;
                    if (wx == 0.0 && wy == 0.0) continue;
                    double dx = _xs[j] - x;
                    double dy = _ys[j] - y;
                    double closing = dx * wx + dy * wy;
                    if (closing >= 0.0) continue;
                    double apart = dx * dx + dy * dy - _touching;
                    if (apart + 2.0 * closing * first > 0.0) continue;
                    double speed = wx * wx + wy * wy;
                    double inside = closing * closing - speed * apart;
                    if (inside < 0.0) continue;
                    double at = Math.Max(0.0, (-closing - Math.Sqrt(inside)) / speed);
                    if (at >= first) continue;
                    first = at;
                    _kind = CaromEventKind.Ball;
                    _ball = i;
                    _other = j;
                }
            }

            return first;
        }

        private void FindCushion(int ball, double at, double velocity, double high, bool isSide, ref double first)
        {
            double wall;
            if (velocity > 0.0 && at + velocity * first > high) wall = high;
            else if (velocity < 0.0 && at + velocity * first < _radius) wall = _radius;
            else return;
            double time = Math.Max(0.0, (wall - at) / velocity);
            if (time >= first) return;
            first = time;
            _isSide = isSide;
            _kind = CaromEventKind.Cushion;
            _ball = ball;
            _other = CaromBalls.None;
        }

        // 정면 빠르기는 일부만 되튀고, 난간을 스치는 미끄럼은 마찰만큼 회전과 바뀐다. 난간으로 구르던 회전은 대부분 죽는다.
        private double BounceOffCushion()
        {
            int i = _ball;
            double nx = _isSide ? (_vx[i] > 0.0 ? 1.0 : -1.0) : 0.0;
            double ny = _isSide ? 0.0 : (_vy[i] > 0.0 ? 1.0 : -1.0);
            double tx = -ny;
            double ty = nx;
            double normal = _vx[i] * nx + _vy[i] * ny;
            double back = (1.0 + _tuning.CushionBounce) * normal;
            double most = _tuning.CushionFriction * back;
            double slip = _vx[i] * tx + _vy[i] * ty + _radius * _spinZ[i];
            double rub = Math.Max(-most, Math.Min(most, slip / SlipPerPush));
            _vx[i] += -back * nx - rub * tx;
            _vy[i] += -back * ny - rub * ty;
            _spinZ[i] -= SpinPerPush * rub / _radius;
            double into = _spinY[i] * nx - _spinX[i] * ny;
            double lost = into * (1.0 - _tuning.CushionRollKept);
            _spinY[i] -= lost * nx;
            _spinX[i] += lost * ny;
            return normal;
        }

        private double Collide()
        {
            int p = _ball;
            int q = _other;
            double nx = _xs[q] - _xs[p];
            double ny = _ys[q] - _ys[p];
            double length = Math.Sqrt(nx * nx + ny * ny);
            nx /= length;
            ny /= length;
            double tx = -ny;
            double ty = nx;
            double normal = (_vx[p] - _vx[q]) * nx + (_vy[p] - _vy[q]) * ny;
            double push = (1.0 + (normal < _tuning.DeadSpeed ? 0.0 : _tuning.BallBounce)) * 0.5 * normal;
            double most = _tuning.BallFriction * push;
            double slip = (_vx[p] - _vx[q]) * tx + (_vy[p] - _vy[q]) * ty + _radius * (_spinZ[p] + _spinZ[q]);
            double rub = Math.Max(-most, Math.Min(most, slip / SlipPerPair));
            double changeX = push * nx + rub * tx;
            double changeY = push * ny + rub * ty;
            _vx[p] -= changeX;
            _vy[p] -= changeY;
            _vx[q] += changeX;
            _vy[q] += changeY;
            _spinZ[p] -= SpinPerPush * rub / _radius;
            _spinZ[q] -= SpinPerPush * rub / _radius;
            return normal;
        }
    }
}
