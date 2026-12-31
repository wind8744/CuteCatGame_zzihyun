using System;
using System.Runtime.CompilerServices;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 공을 굴린다 (M1 §7.1 의 차례). 틱마다 감속을 먼저 주고, 틱 안에서는 가장 이른 사건을 찾아 거기까지 옮기고 푸는 것을 되풀이한다.
    /// 찾는 순서는 공 번호 순으로 쿠션 x, 쿠션 y, 구멍, 앉은 몸, 자는 몸, 번호가 더 큰 공이고, 같은 때면 먼저 찾은 것이 이긴다.
    /// 만든 뒤에는 할당하지 않는다.
    /// </summary>
    internal sealed class Roller
    {
        // 한 틱에 풀 사건의 한도. 맞닿은 공 여럿이 서로 밀며 0초짜리 사건을 되풀이할 때만 닿는다.
        private const int MaxEventsPerTick = 400;
        private const double TimeLeft = 1e-12;

        private readonly PoolTuning _tuning;
        private readonly PoolTable _table;
        private readonly int _maxTicks;
        private readonly double _tick;
        private readonly double[] _vx;
        private readonly double[] _vy;
        private readonly int[] _moving;
        private readonly double _left;
        private readonly double _right;
        private readonly double _bottom;
        private readonly double _top;

        // 벽에 붙은 것이 하나도 닿지 않는 네모 (IsInOpen)
        private readonly double _openLeft;
        private readonly double _openRight;
        private readonly double _openBottom;
        private readonly double _openTop;

        // 막힌 구멍 (고양이가 앉은 자리). 없으면 None
        private int _seat0;
        private int _seat1;

        // FindFirst 가 찾은 사건
        private ShotEventKind _kind;
        private int _ball;
        private int _other;
        private bool _isSide;

        public Roller(MatchSetup setup)
        {
            _tuning = setup.Tuning;
            _table = setup.Table;
            _maxTicks = setup.MaxTicks;
            _tick = setup.TickTime;
            _vx = new double[setup.BallCount];
            _vy = new double[setup.BallCount];
            _moving = new int[setup.BallCount];
            _left = _tuning.BallRadius;
            _right = _table.Width - _tuning.BallRadius;
            _bottom = _tuning.BallRadius;
            _top = _table.Length - _tuning.BallRadius;
            Balls = new BallSet(setup.BallCount);

            _openLeft = _left;
            _openRight = _right;
            _openBottom = _bottom;
            _openTop = _top;
            for (int i = 0; i < _table.PocketCount; i++)
            {
                // 구멍마다 가까운 난간 쪽을 그만큼 잘라 낸다
                ref readonly Pocket pocket = ref _table.PocketAt(i);
                double reach = Math.Max(pocket.Mouth, _tuning.CatRadius + _tuning.BallRadius);
                if (pocket.X <= reach) _openLeft = Math.Max(_openLeft, pocket.X + reach);
                else if (pocket.X >= _table.Width - reach) _openRight = Math.Min(_openRight, pocket.X - reach);
                else if (pocket.Y <= _table.Length * 0.5) _openBottom = Math.Max(_openBottom, pocket.Y + reach);
                else _openTop = Math.Min(_openTop, pocket.Y - reach);
            }
        }

        public BallSet Balls { get; }

        /// <summary>흰 공이 처음 맞힌 공.</summary>
        public int FirstHit { get; private set; }

        /// <summary>바로 들어간 색 공의 수.</summary>
        public int PottedColours { get; private set; }

        /// <summary>마지막 FindFirst 가 찾은 사건.</summary>
        public ShotEventKind FoundKind => _kind;
        public int FoundOther => _other;

        public double SpeedOf(int ball) => Math.Sqrt(_vx[ball] * _vx[ball] + _vy[ball] * _vy[ball]);

        public void VelocityOf(int ball, out double x, out double y)
        {
            x = _vx[ball];
            y = _vy[ball];
        }

        /// <summary>두 구멍을 막고 흰 공에 빠르기를 준다. 나머지 공은 멎어 있다.</summary>
        public void Strike(in Shot shot, int seat0, int seat1)
        {
            Array.Clear(_vx, 0, _vx.Length);
            Array.Clear(_vy, 0, _vy.Length);
            _vx[BallSet.Cue] = shot.DirectionX * shot.Speed;
            _vy[BallSet.Cue] = shot.DirectionY * shot.Speed;
            _seat0 = seat0;
            _seat1 = seat1;
            FirstHit = BallSet.None;
            PottedColours = 0;
        }

        /// <summary>다 멎을 때까지 굴리고 구른 틱의 수를 준다.</summary>
        public int Run(ShotRecord record)
        {
            int ticks = 0;
            record?.Begin(Balls);
            while (ticks < _maxTicks && Step(ticks + 1, record)) ticks++;
            return ticks;
        }

        /// <summary>틱 하나를 굴린다. 이미 다 멎었으면 아무것도 안 하고 false 다.</summary>
        public bool Step(int tick, ShotRecord record)
        {
            if (!SlowDown()) return false;
            Advance(tick, record);
            record?.AddTick(Balls);
            return true;
        }

        /// <summary>지금의 빠르기로 time 안에 처음 일어나는 일까지의 때. 없으면 time 이고 FoundKind 가 None 이다.</summary>
        public double FindFirst(double time)
        {
            double first = time;
            _kind = ShotEventKind.None;
            _ball = BallSet.None;
            _other = BallSet.None;
            double[] xs = Balls.Xs;
            double[] ys = Balls.Ys;
            bool[] ons = Balls.Ons;
            double diameter = 2.0 * _tuning.BallRadius;
            int moving = ListMoving(ons);
            int next = 0;
            for (int i = 0; i < xs.Length && next < moving; i++)
            {
                if (!ons[i]) continue;
                double x = xs[i];
                double y = ys[i];
                double vx = _vx[i];
                double vy = _vy[i];
                if (_moving[next] == i)
                {
                    next++;
                    if (!IsInOpen(x, y) || !IsInOpen(x + vx * first, y + vy * first))
                    {
                        FindCushion(i, x, vx, _left, _right, true, ref first);
                        FindCushion(i, y, vy, _bottom, _top, false, ref first);
                        if (_kind == ShotEventKind.Cushion && _ball == i) FindMouth(i, x + vx * first, y + vy * first);
                        FindPockets(i, x, y, vx, vy, ref first);
                    }

                    FindSleepers(i, x, y, vx, vy, ref first);
                    // 구르는 공 하나가 가는 길의 둘레 밖에 있는 멎은 공은 부르기 전에 거른다
                    double along = Math.Abs(vx) * first + diameter;
                    double across = Math.Abs(vy) * first + diameter;
                    for (int j = i + 1; j < xs.Length; j++)
                    {
                        if (!ons[j]) continue;
                        if (_vx[j] == 0.0 && _vy[j] == 0.0 && (xs[j] - x > along || x - xs[j] > along || ys[j] - y > across || y - ys[j] > across)) continue;
                        FindPair(i, j, x, y, vx, vy, diameter, ref first);
                    }

                    continue;
                }

                // 멎은 공은 뒤 번호의 구르는 공과만 본다. 멎은 짝끼리는 볼 것이 없다.
                for (int m = next; m < moving; m++) FindPair(i, _moving[m], x, y, vx, vy, diameter, ref first);
            }

            return first;
        }

        /// <summary>모든 공을 지금의 빠르기로 time 만큼 곧게 옮긴다.</summary>
        public void Move(double time)
        {
            if (time <= 0.0) return;
            double[] xs = Balls.Xs;
            double[] ys = Balls.Ys;
            bool[] ons = Balls.Ons;
            for (int i = 0; i < xs.Length; i++)
            {
                if (!ons[i]) continue;
                xs[i] += _vx[i] * time;
                ys[i] += _vy[i] * time;
            }
        }

        /// <summary>찾은 사건을 푼다. 부딪힌 정면 빠르기를 준다.</summary>
        public double Resolve()
        {
            switch (_kind)
            {
                case ShotEventKind.Cushion:
                    return BounceOffCushion();
                case ShotEventKind.Cat:
                    ref readonly Pocket seat = ref _table.PocketAt(_other);
                    return BounceOffBody(seat.X, seat.Y);
                case ShotEventKind.Sleeper:
                    ref readonly SoftBody sleeper = ref _table.SleeperAt(_other);
                    return BounceOffBody(sleeper.X, sleeper.Y);
                case ShotEventKind.Pocketed:
                    return Drop();
                default:
                    return Collide();
            }
        }

        /// <summary>
        /// 공 하나만 지금 가던 쪽으로 곧게 갈 때, 쿠션이나 구멍, 몸, 멎은 공에 닿기까지의 거리 (길어야 longest). ignored 공은 없는 셈 친다.
        /// 미리보기의 짧은 선에 쓴다. 부른 뒤에는 모든 빠르기가 사라진다.
        /// </summary>
        public double FreeRun(int ball, int ignored, double longest)
        {
            double speed = SpeedOf(ball);
            if (!Balls.Ons[ball] || speed <= 0.0) return 0.0;
            double x = _vx[ball] / speed;
            double y = _vy[ball] / speed;
            Array.Clear(_vx, 0, _vx.Length);
            Array.Clear(_vy, 0, _vy.Length);
            _vx[ball] = x;
            _vy[ball] = y;
            bool wasOn = ignored != BallSet.None && Balls.Ons[ignored];
            if (wasOn) Balls.Ons[ignored] = false;
            double distance = FindFirst(longest);
            if (wasOn) Balls.Ons[ignored] = true;
            return distance;
        }

        // 감속을 준다. 아직 구르는 공이 있으면 true 다.
        private bool SlowDown()
        {
            double loss = _tuning.RollDecel * _tick;
            bool isRolling = false;
            bool[] ons = Balls.Ons;
            for (int i = 0; i < _vx.Length; i++)
            {
                if (!ons[i]) continue;
                double squared = _vx[i] * _vx[i] + _vy[i] * _vy[i];
                if (squared == 0.0) continue;
                double speed = Math.Sqrt(squared);
                double kept = (speed - loss) / speed;
                if (kept <= 0.0)
                {
                    _vx[i] = 0.0;
                    _vy[i] = 0.0;
                    continue;
                }

                _vx[i] *= kept;
                _vy[i] *= kept;
                isRolling = true;
            }

            return isRolling;
        }

        private void Advance(int tick, ShotRecord record)
        {
            double left = _tick;
            for (int i = 0; i < MaxEventsPerTick && left > TimeLeft; i++)
            {
                double time = FindFirst(left);
                Move(time);
                left -= time;
                if (_kind == ShotEventKind.None) return;
                double speed = Resolve();
                if (_kind == ShotEventKind.Ball && _ball == BallSet.Cue && FirstHit == BallSet.None) FirstHit = _other;
                if (_kind == ShotEventKind.Pocketed && _ball != BallSet.Cue) PottedColours++;
                if (record == null || (_kind == ShotEventKind.Ball && speed < _tuning.DeadSpeed)) continue;
                record.Add(new ShotEvent(_kind, tick * _tick - left, _ball, _other, Balls.Xs[_ball], Balls.Ys[_ball], speed));
            }
        }

        // 구르는 공의 번호를 작은 것부터 적고 그 수를 준다
        private int ListMoving(bool[] ons)
        {
            int count = 0;
            for (int i = 0; i < ons.Length; i++)
            {
                if (ons[i] && (_vx[i] != 0.0 || _vy[i] != 0.0)) _moving[count++] = i;
            }

            return count;
        }

        private void FindPair(int ball, int other, double x, double y, double vx, double vy, double diameter, ref double first)
        {
            double dx = Balls.Xs[other] - x;
            double dy = Balls.Ys[other] - y;
            double wx = _vx[other] - vx;
            double wy = _vy[other] - vy;
            if (IsFar(dx, wx, diameter, first) || IsFar(dy, wy, diameter, first) || (wx == 0.0 && wy == 0.0)) return;
            if (Meets(dx, dy, wx, wy, diameter * diameter, ref first)) Find(ShotEventKind.Ball, ball, other);
        }

        private void FindCushion(int ball, double at, double velocity, double low, double high, bool isSide, ref double first)
        {
            double wall;
            if (velocity < 0.0 && at + velocity * first < low) wall = low;
            else if (velocity > 0.0 && at + velocity * first > high) wall = high;
            else return;
            double time = Math.Max(0.0, (wall - at) / velocity);
            if (time >= first) return;
            first = time;
            _isSide = isSide;
            Find(ShotEventKind.Cushion, ball, BallSet.None);
        }

        // 난간에 닿는 데가 열린 구멍의 어귀면 거기에는 난간이 없다: 튕기는 대신 빠진다 (허브 §6.1)
        private void FindMouth(int ball, double x, double y)
        {
            for (int i = 0; i < _table.PocketCount; i++)
            {
                if (i == _seat0 || i == _seat1) continue;
                ref readonly Pocket pocket = ref _table.PocketAt(i);
                if (!pocket.IsWithin(x, y, pocket.Mouth)) continue;
                Find(ShotEventKind.Pocketed, ball, i);
                return;
            }
        }

        // 쿠션과 구멍, 앉은 몸이 닿지 않는 한가운데. 네모라서 두 끝이 안이면 그 사이도 안이다
        private bool IsInOpen(double x, double y)
        {
            return x > _openLeft && x < _openRight && y > _openBottom && y < _openTop;
        }

        private void FindPockets(int ball, double x, double y, double vx, double vy, ref double first)
        {
            for (int i = 0; i < _table.PocketCount; i++)
            {
                if (i == _seat0 || i == _seat1) continue;
                ref readonly Pocket pocket = ref _table.PocketAt(i);
                double dx = x - pocket.X;
                double dy = y - pocket.Y;
                if (IsFar(dx, vx, pocket.Radius, first) || IsFar(dy, vy, pocket.Radius, first)) continue;
                double squared = pocket.Radius * pocket.Radius;
                if (dx * dx + dy * dy <= squared)
                {
                    // 이미 안에 들었다
                    if (first > 0.0) Find(ShotEventKind.Pocketed, ball, i);
                    first = 0.0;
                    return;
                }

                if (Meets(dx, dy, vx, vy, squared, ref first)) Find(ShotEventKind.Pocketed, ball, i);
            }

            double reach = _tuning.CatRadius + _tuning.BallRadius;
            for (int i = 0; i < _table.PocketCount; i++)
            {
                if (i != _seat0 && i != _seat1) continue;
                ref readonly Pocket pocket = ref _table.PocketAt(i);
                double dx = x - pocket.X;
                double dy = y - pocket.Y;
                if (IsFar(dx, vx, reach, first) || IsFar(dy, vy, reach, first)) continue;
                if (Meets(dx, dy, vx, vy, reach * reach, ref first)) Find(ShotEventKind.Cat, ball, i);
            }
        }

        private void FindSleepers(int ball, double x, double y, double vx, double vy, ref double first)
        {
            for (int i = 0; i < _table.SleeperCount; i++)
            {
                ref readonly SoftBody sleeper = ref _table.SleeperAt(i);
                double far = sleeper.Radius + _tuning.BallRadius;
                if (Meets(x - sleeper.X, y - sleeper.Y, vx, vy, far * far, ref first)) Find(ShotEventKind.Sleeper, ball, i);
            }
        }

        private void Find(ShotEventKind kind, int ball, int other)
        {
            _kind = kind;
            _ball = ball;
            _other = other;
        }

        // 한 축만 보아도 그때까지 닿을 수 없나. 거의 모든 짝이 여기서 걸러진다
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsFar(double apart, double velocity, double touching, double time)
        {
            double end = apart + velocity * time;
            return (apart > touching && end > touching) || (apart < -touching && end < -touching);
        }

        // d 만큼 떨어져 v 로 다가가는 두 중심의 거리 제곱이 first 보다 먼저 squared 가 되나. 그러면 first 를 그때로 당긴다.
        // 이미 겹쳤으면 다가갈 때만 곧바로 닿는다: 겹친 채 앉은 고양이에게서 멀어지는 공은 막지 않는다.
        private static bool Meets(double dx, double dy, double vx, double vy, double squared, ref double first)
        {
            double closing = dx * vx + dy * vy;
            if (closing >= 0.0) return false;
            double apart = dx * dx + dy * dy - squared;
            if (apart + 2.0 * closing * first > 0.0) return false;
            double speed = vx * vx + vy * vy;
            double inside = closing * closing - speed * apart;
            if (inside < 0.0) return false;
            double time = Math.Max(0.0, (-closing - Math.Sqrt(inside)) / speed);
            if (time >= first) return false;
            first = time;
            return true;
        }

        private double BounceOffCushion()
        {
            double[] velocity = _isSide ? _vx : _vy;
            double speed = Math.Abs(velocity[_ball]);
            velocity[_ball] = -velocity[_ball] * _tuning.CushionBounce;
            return speed;
        }

        private double BounceOffBody(double x, double y)
        {
            double nx = Balls.Xs[_ball] - x;
            double ny = Balls.Ys[_ball] - y;
            double length = Math.Sqrt(nx * nx + ny * ny);
            nx /= length;
            ny /= length;
            double normal = _vx[_ball] * nx + _vy[_ball] * ny;
            double slideX = (_vx[_ball] - normal * nx) * _tuning.CatSlide;
            double slideY = (_vy[_ball] - normal * ny) * _tuning.CatSlide;
            _vx[_ball] = slideX - normal * _tuning.CatBounce * nx;
            _vy[_ball] = slideY - normal * _tuning.CatBounce * ny;
            return Math.Abs(normal);
        }

        private double Drop()
        {
            double speed = SpeedOf(_ball);
            Balls.Remove(_ball);
            _vx[_ball] = 0.0;
            _vy[_ball] = 0.0;
            return speed;
        }

        private double Collide()
        {
            double nx = Balls.Xs[_other] - Balls.Xs[_ball];
            double ny = Balls.Ys[_other] - Balls.Ys[_ball];
            double length = Math.Sqrt(nx * nx + ny * ny);
            nx /= length;
            ny /= length;
            double normal = (_vx[_other] - _vx[_ball]) * nx + (_vy[_other] - _vy[_ball]) * ny;
            double bounce = -normal < _tuning.DeadSpeed ? 0.0 : _tuning.BallBounce;
            double push = (1.0 + bounce) * 0.5 * normal;
            _vx[_ball] += push * nx;
            _vy[_ball] += push * ny;
            _vx[_other] -= push * nx;
            _vy[_other] -= push * ny;
            return Math.Abs(normal);
        }
    }
}
