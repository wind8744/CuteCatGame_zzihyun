namespace CatGames.CatPool.Play
{
    /// <summary>손가락이 낸 값 하나(돈 각도, 당긴 길이)의 짧은 기억. 떼기 직전의 흔들림을 버릴 때 그 앞의 값을 찾는다 (허브 §5).</summary>
    public sealed class SlipGuard
    {
        // 초당 240번 오는 화면에서도 흔들림을 보는 시간보다 훨씬 길다
        private const int Capacity = 64;

        private readonly double[] _values = new double[Capacity];
        private readonly double[] _times = new double[Capacity];
        private int _count;

        public void Clear()
        {
            _count = 0;
        }

        public void Keep(double value, double time)
        {
            _values[_count % Capacity] = value;
            _times[_count % Capacity] = time;
            _count++;
        }

        /// <summary>그때의 값. 기억이 거기까지 없으면 가장 오래된 값이다. 하나는 적어 둔 뒤에 부른다.</summary>
        public double ValueAt(double time)
        {
            int oldest = _count > Capacity ? _count - Capacity : 0;
            for (int i = _count - 1; i > oldest; i--)
            {
                if (_times[i % Capacity] <= time) return _values[i % Capacity];
            }

            return _values[oldest % Capacity];
        }
    }
}
