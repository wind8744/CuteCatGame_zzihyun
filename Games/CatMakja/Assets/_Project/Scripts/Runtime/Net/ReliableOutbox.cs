using System;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 신뢰 길로 보낼 메시지를 쥐고 있다가 보낸다. 창이 차서 거절되면 (Busy) 다음 갱신에 다시 보낸다: 같은 상대에게는 넣은 차례대로 간다.
    /// 링크가 쥔다: 턴의 세션이 바뀌어도 앞 턴의 말 (끝 기록, 나간다는 말) 이 뒤 턴의 말보다 먼저 간다. 미리 잡은 버퍼를 돌려 쓴다.
    /// </summary>
    internal sealed class ReliableOutbox
    {
        private readonly byte[][] _bytes;
        private readonly int[] _lengths;
        private readonly int[] _peers;
        private readonly LinkStats _stats;
        private int _count;

        public ReliableOutbox(int maxPayload, int capacity, LinkStats stats)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            _stats = stats ?? throw new ArgumentNullException(nameof(stats));
            _bytes = new byte[capacity][];
            _lengths = new int[capacity];
            _peers = new int[capacity];
            for (int i = 0; i < capacity; i++)
            {
                _bytes[i] = new byte[maxPayload];
            }
        }

        public int Count => _count;

        /// <summary>줄에 넣는다. 줄이 찼거나 너무 크면 넣지 않고 거짓이다 (던지지 않는다: 남의 링크 사정으로 갱신이 죽지 않는다).</summary>
        public bool Add(int peer, ReadOnlySpan<byte> payload)
        {
            if (_count == _bytes.Length)
            {
                _stats.ReliableOverflowed++;
                return false;
            }

            if (payload.Length > _bytes[_count].Length)
            {
                _stats.ReliableDropped++;
                return false;
            }

            payload.CopyTo(_bytes[_count]);
            _lengths[_count] = payload.Length;
            _peers[_count] = peer;
            _count++;
            if (_count > _stats.LongestQueue) _stats.LongestQueue = _count;
            return true;
        }

        /// <summary>그 상대에게 갈 것이 남았는가.</summary>
        public bool HasFor(int peer)
        {
            for (int i = 0; i < _count; i++)
            {
                if (_peers[i] == peer) return true;
            }

            return false;
        }

        /// <summary>그 상대에게 갈 것을 버린다 (나갔다: 같은 번호로 들어올 새 기기가 앞 기기의 말을 듣지 않는다).</summary>
        public void Purge(int peer)
        {
            int kept = 0;
            for (int i = 0; i < _count; i++)
            {
                if (_peers[i] == peer)
                {
                    _stats.ReliableDropped++;
                    continue;
                }

                Keep(i, kept++);
            }

            _count = kept;
        }

        /// <summary>보낼 수 있는 만큼 보낸다. 다시 보내도 소용없는 것 (받는 쪽 없음, 너무 큼) 은 세고 버린다.</summary>
        public void Flush(INetChannel channel)
        {
            if (_count == 0) return;
            int busy = 0;
            int kept = 0;
            for (int i = 0; i < _count; i++)
            {
                int peer = _peers[i];
                bool keep = (busy & (1 << peer)) != 0;
                if (!keep)
                {
                    NetSendResult result = channel.Send(peer, NetDelivery.Reliable, new ReadOnlySpan<byte>(_bytes[i], 0, _lengths[i]));
                    if (result == NetSendResult.Busy)
                    {
                        busy |= 1 << peer;
                        keep = true;
                        _stats.ReliableRetries++;
                    }
                    else if (result == NetSendResult.Sent)
                    {
                        _stats.PacketsSent++;
                        _stats.BytesSent += _lengths[i];
                    }
                    else
                    {
                        _stats.ReliableDropped++;
                    }
                }

                if (keep) Keep(i, kept++);
            }

            _count = kept;
        }

        private void Keep(int from, int to)
        {
            if (from == to) return;
            byte[] swap = _bytes[to];
            _bytes[to] = _bytes[from];
            _bytes[from] = swap;
            _lengths[to] = _lengths[from];
            _peers[to] = _peers[from];
        }
    }
}
