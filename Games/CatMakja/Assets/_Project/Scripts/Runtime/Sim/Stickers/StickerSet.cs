namespace CatGames.CatMakja.Sim.Stickers
{
    /// <summary>스티커의 모음 (한 장이 한 비트). 할당이 없다.</summary>
    public readonly struct StickerSet
    {
        /// <summary>스티커는 모두 몇 장인가.</summary>
        public const int StickerCount = 24;

        private readonly uint _bits;

        private StickerSet(uint bits)
        {
            _bits = bits;
        }

        public bool IsEmpty => _bits == 0u;

        public int Count
        {
            get
            {
                int count = 0;
                for (uint left = _bits; left != 0u; left &= left - 1u) count++;
                return count;
            }
        }

        public bool Has(StickerId id)
        {
            return (_bits & (1u << (int)id)) != 0u;
        }

        public StickerSet With(StickerId id)
        {
            return new StickerSet(_bits | (1u << (int)id));
        }

        public StickerSet Union(StickerSet other)
        {
            return new StickerSet(_bits | other._bits);
        }

        /// <summary>other 에 없는 것만.</summary>
        public StickerSet Except(StickerSet other)
        {
            return new StickerSet(_bits & ~other._bits);
        }
    }
}
