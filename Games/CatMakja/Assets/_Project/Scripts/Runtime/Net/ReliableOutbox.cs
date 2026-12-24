using System;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 신뢰 길로 보낼 메시지를 쥐고 있다가 보낸다. 창이 차서 거절되면 (Busy) 다음 갱신에 다시 보낸다: 같은 상대에게는 넣은 차례대로 간다.
    /// 미리 잡은 버퍼를 돌려 쓴다.
    /// </summary>
    internal sealed class ReliableOutbox
    {
        private const int Capacity = 64;

        private readonly byte[][] _bytes = new byte[Capacity][];
        private readonly int[] _lengths = new int[Capacity];
        private readonly int[] _peers = new int[Capacity];
        private int _count;

        public ReliableOutbox(int maxPayload)
        {
            for (int i = 0; i < Capacity; i++)
            {
                _bytes[i] = new byte[maxPayload];
            }
        }

        public int Count => _count;

        public void Add(int peer, ReadOnlySpan<byte> payload)
        {
            if (_count == Capacity) throw new InvalidOperationException("보내지 못한 신뢰 메시지가 " + Capacity + " 개를 넘었다");
            payload.CopyTo(_bytes[_count]);
            _lengths[_count] = payload.Length;
            _peers[_count] = peer;
            _count++;
        }

        /// <summary>보낼 수 있는 만큼 보낸다. 닿을 수 없는 상대의 것은 버린다.</summary>
        public void Flush(INetChannel channel)
        {
            if (_count == 0) return;
            int busy = 0;
            int kept = 0;
            for (int i = 0; i < _count; i++)
            {
                int peer = _peers[i];
                bool keep = (busy & (1 << peer)) != 0;
                if (!keep && channel.Send(peer, NetDelivery.Reliable, new ReadOnlySpan<byte>(_bytes[i], 0, _lengths[i])) == NetSendResult.Busy)
                {
                    busy |= 1 << peer;
                    keep = true;
                }

                if (!keep) continue;
                if (kept != i)
                {
                    byte[] swap = _bytes[kept];
                    _bytes[kept] = _bytes[i];
                    _bytes[i] = swap;
                    _lengths[kept] = _lengths[i];
                    _peers[kept] = _peers[i];
                }

                kept++;
            }

            _count = kept;
        }
    }
}
