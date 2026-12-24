using System;

namespace CatGames.CatMakja.Net
{
    /// <summary>방의 링크마다의 시계 (PeerClock). 방이 쥐고 턴마다의 세션에 넘겨, 잰 값이 턴을 넘어 이어진다.</summary>
    public sealed class PeerClocks
    {
        private const int MaxPeers = 16;

        private readonly PeerClock[] _clocks = new PeerClock[MaxPeers];

        /// <summary>그 기기와의 링크의 시계. 처음 부르면 만든다.</summary>
        public PeerClock For(int peer)
        {
            if (peer < 0 || peer >= MaxPeers) throw new ArgumentOutOfRangeException(nameof(peer));
            return _clocks[peer] ?? (_clocks[peer] = new PeerClock());
        }
    }
}
