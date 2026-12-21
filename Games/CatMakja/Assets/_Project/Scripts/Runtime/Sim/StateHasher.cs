using System;

namespace CatGames.CatMakja.Sim
{
    /// <summary>
    /// 상태 한 벌을 32 비트로 접는다 (MurmurHash3 의 몸통과 마무리). 한 걸음이 되돌릴 수 있는 섞기라 필드 하나만 달라도 해시가 반드시 달라진다.
    /// 참거짓은 한 낱말로 섞는다 (쓴 바이트를 해시하는 것과 값은 다르지만, 같은 상태면 늘 같다).
    /// </summary>
    internal struct StateHasher : IStateVisitor
    {
        private const uint C1 = 0xcc9e2d51u;
        private const uint C2 = 0x1b873593u;
        private const uint Step = 0xe6546b64u;
        private const int WordBytes = 4;

        private uint _h;
        private int _words;

        public int Int(int value)
        {
            Mix((uint)value);
            return value;
        }

        public uint UInt(uint value)
        {
            Mix(value);
            return value;
        }

        public float Float(float value)
        {
            Mix((uint)BitConverter.SingleToInt32Bits(value));
            return value;
        }

        public bool Bool(bool value)
        {
            Mix(value ? 1u : 0u);
            return value;
        }

        public void Check(uint value)
        {
            Mix(value);
        }

        /// <summary>섞은 낱말 수를 넣고 마무리한다.</summary>
        public uint Finish()
        {
            uint h = _h ^ (uint)(_words * WordBytes);
            h ^= h >> 16;
            h *= 0x85ebca6bu;
            h ^= h >> 13;
            h *= 0xc2b2ae35u;
            h ^= h >> 16;
            return h;
        }

        private void Mix(uint k)
        {
            k *= C1;
            k = (k << 15) | (k >> 17);
            k *= C2;
            uint h = _h ^ k;
            h = (h << 13) | (h >> 19);
            _h = h * 5u + Step;
            _words++;
        }
    }
}
