namespace CatGames.CatGolf.Sim
{
    /// <summary>끝까지 굴려 본 공의 틱마다의 상태. 한 번 만들어 되풀이해 쓴다.</summary>
    public sealed class BallTrack
    {
        /// <summary>한 번 굴리는 가장 긴 시간 (15 s). 넘으면 멈춘 것으로 친다.</summary>
        public const int MaxRollTicks = 15 * SimClock.TicksPerSecond;

        // 톡으로 구르다 마지막 틱에 덮쳐도 다시 끝까지 굴릴 자리가 있다
        internal const int Capacity = 2 * MaxRollTicks + 1;

        private readonly BallState[] _states = new BallState[Capacity];

        /// <summary>마지막 틱. 공이 서거나 빠지거나 들어간 때다.</summary>
        public int LastTick { get; private set; }
        public BallEnd End { get; private set; }

        /// <summary>그 틱의 공. 복사하지 않고 읽는다.</summary>
        public ref readonly BallState this[int tick] => ref _states[tick];

        /// <summary>from 틱부터 끝까지 굴려 담는다. 그 앞의 틱은 그대로 둔다.</summary>
        public void Roll(Field field, in BallState ball, int from = 0, IRollDisturbance disturbance = null)
        {
            BallState current = ball;
            _states[from] = current;
            int tick = from;
            int limit = from + MaxRollTicks;
            BallEnd end = BallEnd.Rolling;
            while (end == BallEnd.Rolling && tick < limit)
            {
                int bounces = current.Bounces;
                end = field.Step(ref current);
                disturbance?.AfterTick(bounces, ref current);
                _states[++tick] = current;
            }

            LastTick = tick;
            End = end == BallEnd.Rolling ? BallEnd.Stopped : end;
        }

        /// <summary>그 틱에 컵으로 들어간 것으로 끝낸다 (덩크).</summary>
        internal void FinishInCup(in BallState ball, int tick)
        {
            _states[tick] = ball;
            LastTick = tick;
            End = BallEnd.Holed;
        }
    }
}
