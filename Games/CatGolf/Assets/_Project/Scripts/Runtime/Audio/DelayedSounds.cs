using CatGames.Core.Audio;

namespace CatGames.CatGolf.Audio
{
    /// <summary>조금 뒤에 날 소리 몇 개. 홀이 되돌아가면 함께 버린다. 할당하지 않는다.</summary>
    internal sealed class DelayedSounds
    {
        private const int Capacity = 8;

        private readonly SoundPlayer _player;
        private readonly Item[] _items = new Item[Capacity];
        private int _next;

        public DelayedSounds(SoundPlayer player)
        {
            _player = player;
        }

        /// <summary>자리가 모자라면 가장 먼저 넣은 것이 밀려난다.</summary>
        public void Add(SoundCue cue, float seconds, float volume = 1f, float pan = 0f)
        {
            _items[_next] = new Item { Cue = cue, Left = seconds, Volume = volume, Pan = pan };
            _next = (_next + 1) % Capacity;
        }

        public void Step(float seconds)
        {
            for (int i = 0; i < Capacity; i++)
            {
                ref Item item = ref _items[i];
                if (item.Cue == null) continue;
                item.Left -= seconds;
                if (item.Left > 0f) continue;
                _player.Play(item.Cue, item.Volume, 1f, item.Pan);
                item.Cue = null;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++) _items[i].Cue = null;
        }

        private struct Item
        {
            public SoundCue Cue;
            public float Left;
            public float Volume;
            public float Pan;
        }
    }
}
