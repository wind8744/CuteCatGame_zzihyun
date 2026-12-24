using System;

namespace CatGames.Net
{
    /// <summary>메시지 하나를 바이트로 쓴다 (리틀 엔디언). 미리 잡은 버퍼에 써서 할당하지 않는다. 넘치면 멈춘다.</summary>
    public struct NetWriter
    {
        private readonly byte[] _bytes;
        private int _at;

        public NetWriter(byte[] buffer)
        {
            _bytes = buffer ?? throw new ArgumentNullException(nameof(buffer));
            _at = 0;
        }

        /// <summary>지금까지 쓴 바이트 수.</summary>
        public int Length => _at;

        /// <summary>남은 자리.</summary>
        public int Room => _bytes.Length - _at;

        /// <summary>쓴 바이트.</summary>
        public ReadOnlySpan<byte> AsSpan()
        {
            return new ReadOnlySpan<byte>(_bytes, 0, _at);
        }

        public void Byte(int value)
        {
            Need(1);
            _bytes[_at++] = (byte)value;
        }

        public void Bool(bool value)
        {
            Byte(value ? 1 : 0);
        }

        public void Int(int value)
        {
            UInt((uint)value);
        }

        public void UInt(uint value)
        {
            Need(4);
            _bytes[_at] = (byte)value;
            _bytes[_at + 1] = (byte)(value >> 8);
            _bytes[_at + 2] = (byte)(value >> 16);
            _bytes[_at + 3] = (byte)(value >> 24);
            _at += 4;
        }

        public void Long(long value)
        {
            UInt((uint)value);
            UInt((uint)(value >> 32));
        }

        public void Bytes(ReadOnlySpan<byte> value)
        {
            Need(value.Length);
            value.CopyTo(new Span<byte>(_bytes, _at, value.Length));
            _at += value.Length;
        }

        /// <summary>앞에서 비워 둔 한 바이트를 나중에 채운다 (묶음의 개수).</summary>
        public void SetByte(int at, int value)
        {
            if (at < 0 || at >= _at) throw new ArgumentOutOfRangeException(nameof(at));
            _bytes[at] = (byte)value;
        }

        private void Need(int count)
        {
            if (_at + count > _bytes.Length) throw new InvalidOperationException("메시지가 버퍼 (" + _bytes.Length + " 바이트) 를 넘는다");
        }
    }
}
