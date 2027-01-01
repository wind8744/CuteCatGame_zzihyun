namespace CatGames.CatPool.Audio
{
    /// <summary>조금 뒤에 날 소리들. 자리가 차면 새것을 버린다. 할당이 없다.</summary>
    internal sealed class SoundQueue
    {
        private const int Capacity = 16;

        private readonly SoundSetAsset _set;
        private readonly Item[] _items = new Item[Capacity];
        private int _count;

        public SoundQueue(SoundSetAsset set)
        {
            _set = set;
        }

        /// <param name="pitch">음높이의 배율.</param>
        /// <param name="isShy">정적에 걸리면 나지 않는다.</param>
        public void Add(PoolSoundId id, float seconds, float volume = 1f, float pan = 0f, bool isShy = false, float pitch = 1f)
        {
            if (_count == Capacity) return;
            _items[_count++] = new Item { Id = id, Left = seconds, Volume = volume, Pan = pan, IsShy = isShy, Pitch = pitch };
        }

        public void Clear()
        {
            _count = 0;
        }

        public void Tick(float seconds, bool isHushed)
        {
            int kept = 0;
            for (int i = 0; i < _count; i++)
            {
                Item item = _items[i];
                item.Left -= seconds;
                if (item.Left > 0f) _items[kept++] = item;
                else if (!item.IsShy || !isHushed) _set.Play(item.Id, item.Volume, item.Pitch, item.Pan);
            }

            _count = kept;
        }

        private struct Item
        {
            public PoolSoundId Id;
            public float Left;
            public float Volume;
            public float Pan;
            public bool IsShy;
            public float Pitch;
        }
    }
}
