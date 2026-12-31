using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 샷 하나의 기록: 틱마다의 공 자리와 일어난 일. 치는 순간 끝까지 채워지고 화면은 이것을 틀기만 한다.
    /// 한 번 만들어 샷마다 다시 쓴다 (채울 때 할당하지 않는다).
    /// </summary>
    public sealed class ShotRecord
    {
        private const int EventRoom = 512;

        private readonly double[] _x;
        private readonly double[] _y;
        private readonly double[] _goneAt;
        private readonly double[] _goneX;
        private readonly double[] _goneY;
        private readonly ShotEvent[] _events = new ShotEvent[EventRoom];
        private readonly int _balls;
        private readonly int _room;
        private readonly double _tick;

        public ShotRecord(MatchSetup setup)
        {
            _balls = setup.BallCount;
            _room = setup.MaxTicks + 1;
            _tick = setup.TickTime;
            _x = new double[_room * _balls];
            _y = new double[_room * _balls];
            _goneAt = new double[_balls];
            _goneX = new double[_balls];
            _goneY = new double[_balls];
        }

        /// <summary>공이 구른 틱의 수.</summary>
        public int Ticks { get; private set; }

        /// <summary>친 때부터 다 멎을 때까지의 초.</summary>
        public double Duration => Ticks * _tick;
        public int EventCount { get; private set; }

        /// <summary>일어난 차례대로의 일. 앞발과 흰 공의 돌아옴이 맨 뒤에 온다.</summary>
        public ref readonly ShotEvent EventAt(int index) => ref _events[index];

        /// <summary>그때 천 위에 있나. 앞발이 떨어뜨리는 것은 멎은 뒤의 일이라 여기서는 아직 천 위다.</summary>
        public bool IsRolling(int ball, double time) => time < _goneAt[ball];

        /// <summary>그때의 자리. 틱 사이는 곧게 잇고, 빠진 공은 빠진 자리에 있다.</summary>
        public void PositionAt(int ball, double time, out double x, out double y)
        {
            if (time >= _goneAt[ball])
            {
                x = _goneX[ball];
                y = _goneY[ball];
                return;
            }

            double ticks = Math.Max(0.0, Math.Min(Ticks, time / _tick));
            int from = (int)Math.Floor(ticks);
            int to = Math.Min(Ticks, from + 1);
            double part = ticks - from;
            x = _x[from * _balls + ball];
            y = _y[from * _balls + ball];
            x += (_x[to * _balls + ball] - x) * part;
            y += (_y[to * _balls + ball] - y) * part;
        }

        internal void Begin(BallSet balls)
        {
            Ticks = 0;
            EventCount = 0;
            for (int i = 0; i < _balls; i++)
            {
                _goneAt[i] = balls.Ons[i] ? double.PositiveInfinity : 0.0;
                _goneX[i] = balls.Xs[i];
                _goneY[i] = balls.Ys[i];
            }

            Keep(balls);
        }

        internal void AddTick(BallSet balls)
        {
            Ticks++;
            Keep(balls);
        }

        internal void Add(in ShotEvent happened)
        {
            if (happened.Kind == ShotEventKind.Pocketed)
            {
                _goneAt[happened.Ball] = happened.Time;
                _goneX[happened.Ball] = happened.X;
                _goneY[happened.Ball] = happened.Y;
            }

            // 뒤쪽 자리는 빠짐과 앞발의 몫으로 남겨 둔다
            bool isResult = happened.Kind >= ShotEventKind.Pocketed;
            if (EventCount >= (isResult ? EventRoom : EventRoom - 2 * _balls)) return;
            _events[EventCount++] = happened;
        }

        private void Keep(BallSet balls)
        {
            Array.Copy(balls.Xs, 0, _x, Ticks * _balls, _balls);
            Array.Copy(balls.Ys, 0, _y, Ticks * _balls, _balls);
        }
    }
}
