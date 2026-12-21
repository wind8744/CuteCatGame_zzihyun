using System;

namespace CatGames.CatMakja.Sim
{
    /// <summary>StateWriter 가 쓴 바이트를 같은 목록으로 읽어 들인다. 모자라거나 남거나 차림이 다르면 멈춘다.</summary>
    internal struct StateReader : IStateVisitor
    {
        private readonly byte[] _bytes;
        private readonly int _length;
        private int _at;

        public StateReader(StateBuffer buffer)
        {
            if (buffer == null) throw new ArgumentNullException(nameof(buffer));
            _bytes = buffer.Bytes;
            _length = buffer.Length;
            _at = 0;
        }

        public int Int(int value)
        {
            return (int)Take();
        }

        public uint UInt(uint value)
        {
            return Take();
        }

        public float Float(float value)
        {
            return BitConverter.Int32BitsToSingle((int)Take());
        }

        public bool Bool(bool value)
        {
            if (_at + 1 > _length) throw Short();
            return _bytes[_at++] != 0;
        }

        public void Check(uint value)
        {
            uint written = Take();
            if (written != value)
            {
                throw new InvalidOperationException("상태의 차림이 다르다 (" + (_at - 4) + " 바이트): 같은 설정과 같은 자리로 Begin 한 턴에만 읽어 들인다");
            }
        }

        /// <summary>다 읽은 뒤에 부른다. 남은 바이트가 있으면 목록이 다르다.</summary>
        public void Finish()
        {
            if (_at != _length) throw new InvalidOperationException("상태를 " + _at + " 바이트만 읽었다 (쓴 것은 " + _length + "). 목록이 다르다");
        }

        private uint Take()
        {
            if (_at + 4 > _length) throw Short();
            uint value = _bytes[_at] | ((uint)_bytes[_at + 1] << 8) | ((uint)_bytes[_at + 2] << 16) | ((uint)_bytes[_at + 3] << 24);
            _at += 4;
            return value;
        }

        private InvalidOperationException Short()
        {
            return new InvalidOperationException("상태가 " + _length + " 바이트에서 끝났다. 목록이 다르다");
        }
    }
}
