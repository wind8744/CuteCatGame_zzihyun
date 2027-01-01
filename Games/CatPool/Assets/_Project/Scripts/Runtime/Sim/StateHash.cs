using System;

namespace CatGames.CatPool.Sim
{
    /// <summary>상태의 지문 (FNV-1a 를 8바이트씩). 두 판이 마지막 자리까지 같은지 본다.</summary>
    public struct StateHash
    {
        private const ulong Offset = 14695981039346656037UL;
        private const ulong Prime = 1099511628211UL;

        private ulong _value;

        public ulong Value => _value ^ Offset;

        public void Add(long value)
        {
            _value = (_value ^ (ulong)value) * Prime;
            _value ^= _value >> 32;
        }

        public void Add(double value)
        {
            Add(BitConverter.DoubleToInt64Bits(value));
        }

        /// <summary>데이터의 글을 더한다. 주석과 빈칸의 수는 세지 않는다: 설명을 다듬었다고 다시 재지 않는다.</summary>
        public void AddText(string text)
        {
            foreach (string line in DataLines.Read(text))
            {
                foreach (string word in line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
                {
                    foreach (char letter in word) Add((long)letter);
                    Add((long)' ');
                }

                Add((long)'\n');
            }

            Add(0L);
        }
    }
}
