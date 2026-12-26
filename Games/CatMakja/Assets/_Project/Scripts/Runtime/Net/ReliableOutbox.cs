using System;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 신뢰 길로 보낼 메시지를 쥐고 있다가 보낸다. 창이 차서 거절되면 (Busy) 다음 갱신에 다시 보낸다: 같은 상대에게는 넣은 차례대로 간다.
    /// 링크가 쥔다: 턴의 세션이 바뀌어도 앞 턴의 말 (끝 기록, 나간다는 말) 이 뒤 턴의 말보다 먼저 간다. 미리 잡은 버퍼를 돌려 쓴다.
    /// 상대마다 한도가 있다 (S7c): 한 상대의 창이 막혀 그 몫이 차도 다른 상대에게 갈 것은 받고 보낸다.
    /// </summary>
    internal sealed class ReliableOutbox
    {
        /// <summary>표가 없는 메시지: 넣은 것이 모두 간다.</summary>
        public const int NoTag = -1;

        private const int MaxPeers = NetLimits.MaxPeers;

        private readonly byte[][] _bytes;
        private readonly int[] _lengths;
        private readonly int[] _peers;
        private readonly int[] _tags;
        private readonly int[] _perPeer = new int[MaxPeers];
        private readonly int _limit;
        private readonly LinkStats _stats;
        private int _count;

        /// <summary>perPeer 는 한 상대의 몫, peers 는 몫을 다 채울 수 있는 상대의 수 (버퍼는 둘의 곱만큼 잡는다).</summary>
        public ReliableOutbox(int maxPayload, int perPeer, int peers, LinkStats stats)
        {
            if (perPeer < 1) throw new ArgumentOutOfRangeException(nameof(perPeer));
            if (peers < 1) throw new ArgumentOutOfRangeException(nameof(peers));
            _stats = stats ?? throw new ArgumentNullException(nameof(stats));
            _limit = perPeer;
            int capacity = perPeer * peers;
            _bytes = new byte[capacity][];
            _lengths = new int[capacity];
            _peers = new int[capacity];
            _tags = new int[capacity];
            for (int i = 0; i < capacity; i++)
            {
                _bytes[i] = new byte[maxPayload];
            }
        }

        public int Count => _count;

        /// <summary>그 상대의 몫이 찼는가: 더 넣지 못한다 (그 상대는 오래 받지 못했다).</summary>
        public bool IsFullFor(int peer)
        {
            return _perPeer[peer] >= _limit;
        }

        /// <summary>
        /// 줄에 넣는다. 그 상대의 몫이나 줄 전체가 찼거나 너무 크면 넣지 않고 거짓이다 (던지지 않는다: 남의 링크 사정으로 갱신이 죽지 않는다).
        /// tag 가 NoTag 가 아니면 그 상대에게 가려던 같은 표의 옛것을 버리고 맨 뒤에 넣는다: 통째로 보내는 상태는 가장 새것 하나만 간다.
        /// </summary>
        public bool Add(int peer, ReadOnlySpan<byte> payload, int tag = NoTag)
        {
            if (payload.Length > _bytes[0].Length)
            {
                _stats.ReliableDropped++;
                return false;
            }

            if (tag != NoTag) Replace(peer, tag);
            if (_perPeer[peer] >= _limit || _count == _bytes.Length)
            {
                _stats.ReliableOverflowed++;
                return false;
            }

            payload.CopyTo(_bytes[_count]);
            _lengths[_count] = payload.Length;
            _peers[_count] = peer;
            _tags[_count] = tag;
            _perPeer[peer]++;
            _count++;
            if (_count > _stats.LongestQueue) _stats.LongestQueue = _count;
            return true;
        }

        /// <summary>그 상대에게 갈 것이 남았는가.</summary>
        public bool HasFor(int peer)
        {
            return _perPeer[peer] > 0;
        }

        /// <summary>그 상대에게 갈 것을 버린다 (나갔다: 같은 번호로 들어올 새 기기가 앞 기기의 말을 듣지 않는다).</summary>
        public void Purge(int peer)
        {
            if (_perPeer[peer] == 0) return;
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
            _perPeer[peer] = 0;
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
                else _perPeer[peer]--;
            }

            _count = kept;
        }

        // 그 상대의 같은 표의 것을 뺀다 (많아야 하나다). 남은 것의 차례는 그대로다.
        private void Replace(int peer, int tag)
        {
            int kept = 0;
            for (int i = 0; i < _count; i++)
            {
                if (_peers[i] == peer && _tags[i] == tag)
                {
                    _perPeer[peer]--;
                    _stats.ReliableReplaced++;
                    continue;
                }

                Keep(i, kept++);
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
            _tags[to] = _tags[from];
        }
    }
}
