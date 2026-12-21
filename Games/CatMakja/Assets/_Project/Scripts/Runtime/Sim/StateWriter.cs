using System;

namespace CatGames.CatMakja.Sim
{
    /// <summary>상태 한 벌을 바이트로 쓴다 (리틀 엔디언, 참거짓은 한 바이트).</summary>
    internal struct StateWriter : IStateVisitor
    {
        private readonly StateBuffer _buffer;
        private byte[] _bytes;
        private int _at;

        public StateWriter(StateBuffer buffer)
        {
            _buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
            _bytes = buffer.Bytes;
            _at = 0;
        }

        public int Int(int value)
        {
            Put((uint)value);
            return value;
        }

        public uint UInt(uint value)
        {
            Put(value);
            return value;
        }

        public float Float(float value)
        {
            Put((uint)BitConverter.SingleToInt32Bits(value));
            return value;
        }

        public bool Bool(bool value)
        {
            if (_at + 1 > _bytes.Length) _bytes = _buffer.Grow(_at + 1);
            _bytes[_at++] = value ? (byte)1 : (byte)0;
            return value;
        }

        public void Check(uint value)
        {
            Put(value);
        }

        /// <summary>다 쓴 뒤에 부른다. 버퍼의 길이를 적는다.</summary>
        public void Finish()
        {
            _buffer.SetLength(_at);
        }

        private void Put(uint value)
        {
            if (_at + 4 > _bytes.Length) _bytes = _buffer.Grow(_at + 4);
            _bytes[_at] = (byte)value;
            _bytes[_at + 1] = (byte)(value >> 8);
            _bytes[_at + 2] = (byte)(value >> 16);
            _bytes[_at + 3] = (byte)(value >> 24);
            _at += 4;
        }
    }
}
