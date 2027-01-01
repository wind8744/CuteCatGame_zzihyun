using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>
    /// 옆 당구대의 샷 하나의 기록: 틱마다의 공의 자리와 회전, 일어난 일. 치는 순간 끝까지 채워지고 화면은 이것을 틀기만 한다.
    /// 한 번 만들어 샷마다 다시 쓴다 (채울 때 할당하지 않는다).
    /// </summary>
    public sealed class CaromRecord
    {
        private const int EventRoom = 512;

        // 친 공의 일은 판정과 쿠션 세기에 쓰이므로 끝까지 적을 자리를 남긴다
        private const int OwnRoom = 256;

        private readonly double[] _x;
        private readonly double[] _y;
        private readonly double[] _spinX;
        private readonly double[] _spinY;
        private readonly double[] _spinZ;
        private readonly CaromEvent[] _events = new CaromEvent[EventRoom];
        private readonly int _balls;
        private readonly double _tick;
        private readonly double _deadSpeed;

        public CaromRecord(CaromSetup setup)
        {
            _balls = setup.BallCount;
            _tick = setup.TickTime;
            _deadSpeed = setup.Tuning.DeadSpeed;
            int room = (setup.MaxTicks + 1) * _balls;
            _x = new double[room];
            _y = new double[room];
            _spinX = new double[room];
            _spinY = new double[room];
            _spinZ = new double[room];
        }

        /// <summary>공이 구른 틱의 수.</summary>
        public int Ticks { get; private set; }

        /// <summary>친 때부터 다 멎을 때까지의 초.</summary>
        public double Duration => Ticks * _tick;

        /// <summary>이 샷에서 친 공.</summary>
        public int Cue { get; private set; }
        public int EventCount { get; private set; }

        /// <summary>일어난 차례대로의 일.</summary>
        public ref readonly CaromEvent EventAt(int index) => ref _events[index];

        /// <summary>그때의 자리. 틱 사이는 곧게 잇는다.</summary>
        public void PositionAt(int ball, double time, out double x, out double y)
        {
            double part = Split(time, out int from, out int to);
            x = Between(_x, ball, from, to, part);
            y = Between(_y, ball, from, to, part);
        }

        /// <summary>
        /// 그때의 도는 빠르기 (rad/s). 축은 오른쪽, 위, 화면 밖이고 오른손으로 잰다: z 가 + 면 위에서 보아 반시계로 돈다.
        /// 다 멎은 뒤에는 0 이다.
        /// </summary>
        public void SpinAt(int ball, double time, out double x, out double y, out double z)
        {
            if (time >= Duration)
            {
                x = 0.0;
                y = 0.0;
                z = 0.0;
                return;
            }

            double part = Split(time, out int from, out int to);
            x = Between(_spinX, ball, from, to, part);
            y = Between(_spinY, ball, from, to, part);
            z = Between(_spinZ, ball, from, to, part);
        }

        internal void Begin(SpinRoller roller)
        {
            Ticks = 0;
            EventCount = 0;
            Cue = roller.Cue;
            Keep(roller);
        }

        internal void AddTick(SpinRoller roller)
        {
            Ticks++;
            Keep(roller);
        }

        internal void Add(in CaromEvent happened)
        {
            bool isOwn = happened.Ball == Cue || happened.Other == Cue;

            // 살짝 스친 두 공은 소리 없는 사건이라 적지 않는다. 친 공의 것은 판정이 되므로 적는다
            if (!isOwn && happened.Kind == CaromEventKind.Ball && happened.Speed < _deadSpeed) return;
            if (EventCount >= (isOwn ? EventRoom : EventRoom - OwnRoom)) return;
            _events[EventCount++] = happened;
        }

        private double Split(double time, out int from, out int to)
        {
            double ticks = Math.Max(0.0, Math.Min(Ticks, time / _tick));
            from = (int)Math.Floor(ticks);
            to = Math.Min(Ticks, from + 1);
            return ticks - from;
        }

        private double Between(double[] values, int ball, int from, int to, double part)
        {
            double value = values[from * _balls + ball];
            return value + (values[to * _balls + ball] - value) * part;
        }

        private void Keep(SpinRoller roller)
        {
            int at = Ticks * _balls;
            Array.Copy(roller.Balls.Xs, 0, _x, at, _balls);
            Array.Copy(roller.Balls.Ys, 0, _y, at, _balls);
            Array.Copy(roller.SpinXs, 0, _spinX, at, _balls);
            Array.Copy(roller.SpinYs, 0, _spinY, at, _balls);
            Array.Copy(roller.SpinZs, 0, _spinZ, at, _balls);
        }
    }
}
