namespace CatGames.CatGolf.Sim
{
    /// <summary>시뮬레이션의 시계. 60 Hz 고정 스텝이다 (허브 §16.3).</summary>
    public static class SimClock
    {
        public const int TicksPerSecond = 60;
        public const double Dt = 1.0 / TicksPerSecond;

        private const double Half = 0.5;

        /// <summary>초를 가장 가까운 틱 수로 바꾼다.</summary>
        public static int ToTicks(double seconds)
        {
            return (int)(seconds * TicksPerSecond + Half);
        }
    }
}
