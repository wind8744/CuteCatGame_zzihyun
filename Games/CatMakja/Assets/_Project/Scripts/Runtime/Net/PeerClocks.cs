using System;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>방의 링크마다의 시계 (PeerClock). 링크 (NetLink) 가 쥐어, 잰 값이 턴을 넘어 이어진다.</summary>
    public sealed class PeerClocks
    {
        private const int MaxPeers = NetLimits.MaxPeers;

        private readonly PeerClock[] _clocks = new PeerClock[MaxPeers];

        /// <summary>그 기기와의 링크의 시계. 처음 부르면 만든다.</summary>
        public PeerClock For(int peer)
        {
            if (peer < 0 || peer >= MaxPeers) throw new ArgumentOutOfRangeException(nameof(peer));
            return _clocks[peer] ?? (_clocks[peer] = new PeerClock());
        }
    }
}
