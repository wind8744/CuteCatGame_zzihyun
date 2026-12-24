using System;

namespace CatGames.Net
{
    /// <summary>
    /// 받은 메시지를 읽는다 (NetWriter 의 짝). 남이 보낸 바이트라 모자라도 던지지 않는다: IsBroken 이 서고 그 뒤로는 0 을 돌려준다.
    /// 읽은 쪽은 끝에 IsBroken 을 보고 그 메시지를 버린다.
    /// </summary>
    public struct NetReader
    {
        private readonly byte[] _bytes;
        private readonly int _length;
        private int _at;

        public NetReader(byte[] buffer, int length)
        {
            _bytes = buffer ?? throw new ArgumentNullException(nameof(buffer));
            if (length < 0 || length > buffer.Length) throw new ArgumentOutOfRangeException(nameof(length));
            _length = length;
            _at = 0;
            IsBroken = false;
        }

        /// <summary>모자라게 온 메시지다.</summary>
        public bool IsBroken { get; private set; }

        /// <summary>아직 읽지 않은 바이트 수.</summary>
        public int Left => _length - _at;

        public int Byte()
        {
            if (!Has(1)) return 0;
            return _bytes[_at++];
        }

        public bool Bool()
        {
            return Byte() != 0;
        }

        public int Int()
        {
            return (int)UInt();
        }

        public uint UInt()
        {
            if (!Has(4)) return 0u;
            uint value = _bytes[_at] | ((uint)_bytes[_at + 1] << 8) | ((uint)_bytes[_at + 2] << 16) | ((uint)_bytes[_at + 3] << 24);
            _at += 4;
            return value;
        }

        public long Long()
        {
            uint low = UInt();
            uint high = UInt();
            return (long)(((ulong)high << 32) | low);
        }

        /// <summary>count 바이트를 건너뛰고 그 자리를 돌려준다 (자리의 바이트를 그대로 옮겨 적을 때). 모자라면 빈 것.</summary>
        public ReadOnlySpan<byte> Bytes(int count)
        {
            if (count < 0) IsBroken = true;
            if (!Has(count)) return ReadOnlySpan<byte>.Empty;
            var span = new ReadOnlySpan<byte>(_bytes, _at, count);
            _at += count;
            return span;
        }

        private bool Has(int count)
        {
            if (!IsBroken && _at + count <= _length) return true;
            IsBroken = true;
            return false;
        }
    }
}
