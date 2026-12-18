namespace CatGames.CatMakja.Sim
{
    /// <summary>한 틱의 사건을 담는 고정 크기 버퍼. 넘치면 버린다 (틱에서 할당하지 않는다).</summary>
    public sealed class SimEventBuffer
    {
        public const int Capacity = 32;

        private readonly SimEvent[] _items = new SimEvent[Capacity];
        private int _count;

        public int Count => _count;

        public SimEvent this[int index] => _items[index];

        internal void Clear()
        {
            _count = 0;
        }

        internal void Add(SimEventType type, int actor, int target, float x, float y, float value, int flags)
        {
            if (_count >= Capacity) return;
            _items[_count] = new SimEvent
            {
                Type = type, Actor = actor, Target = target, X = x, Y = y, Value = value, Flags = flags,
            };
            _count++;
        }
    }
}
