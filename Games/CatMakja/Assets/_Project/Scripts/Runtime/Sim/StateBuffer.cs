using System;

namespace CatGames.CatMakja.Sim
{
    /// <summary>
    /// 상태 한 벌을 쓴 바이트. 한 번 커진 뒤로는 다시 잡지 않아 저장과 복사가 할당하지 않는다.
    /// 바이트 차례는 기기와 상관없이 리틀 엔디언이다 (온라인 복구가 그대로 보낸다).
    /// </summary>
    public sealed class StateBuffer
    {
        private const int DefaultCapacity = 16 * 1024;

        private byte[] _bytes;

        public StateBuffer(int capacity = DefaultCapacity)
        {
            if (capacity < 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            _bytes = new byte[capacity];
        }

        /// <summary>마지막으로 쓴 상태의 바이트 수.</summary>
        public int Length { get; private set; }

        internal byte[] Bytes => _bytes;

        /// <summary>쓴 바이트 (Length 만큼).</summary>
        public ReadOnlySpan<byte> AsSpan()
        {
            return new ReadOnlySpan<byte>(_bytes, 0, Length);
        }

        /// <summary>받은 바이트를 담는다 (온라인 복구). 그 뒤 SimState.Load 로 읽어 들인다.</summary>
        public void CopyFrom(ReadOnlySpan<byte> bytes)
        {
            if (bytes.Length > _bytes.Length) _bytes = new byte[bytes.Length];
            bytes.CopyTo(_bytes);
            Length = bytes.Length;
        }

        /// <summary>두 상태의 바이트가 하나도 다르지 않은가.</summary>
        public bool SameAs(StateBuffer other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            return AsSpan().SequenceEqual(other.AsSpan());
        }

        /// <summary>두 상태가 처음 갈리는 바이트 자리. 같으면 −1 (어긋남을 찾을 때).</summary>
        public int FirstDifference(StateBuffer other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            int n = Length < other.Length ? Length : other.Length;
            for (int i = 0; i < n; i++)
            {
                if (_bytes[i] != other._bytes[i]) return i;
            }

            return Length == other.Length ? -1 : n;
        }

        internal void SetLength(int length)
        {
            Length = length;
        }

        // 모자라면 두 배로 늘린다. 처음 몇 번만 일어난다.
        internal byte[] Grow(int needed)
        {
            int size = _bytes.Length < 1 ? 1 : _bytes.Length;
            while (size < needed) size *= 2;
            var bigger = new byte[size];
            Buffer.BlockCopy(_bytes, 0, bigger, 0, _bytes.Length);
            _bytes = bigger;
            return bigger;
        }
    }
}
