using System;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 링크 위의 이모트 (M2 §3.7). 경기의 규약과 따로 간다: 세션도 턴 번호도 모르고 시뮬의 입력과 해시에 닿지 않는다.
    /// 그래서 턴 사이 (장벽을 기다리는 동안) 와 경기가 끝난 뒤에도 오간다. 비신뢰 길로 한 번 보내고 다시 보내지 않는다: 잃어도 되는 말이
    /// 턴의 신뢰 메시지 (TurnStart, TurnResult) 가 서는 줄을 차지하지 않는다.
    /// 별 모양이라 손님의 것은 방장이 다른 손님들에게 넘긴다. 보낸 이는 방장이 전송이 아는 번호로 다시 적는다 (손님이 적은 번호는 읽고 버린다).
    /// 간격은 보내는 쪽과 받는 쪽이 따로 지킨다: 남의 기기를 믿지 않는다. 모자란 메시지, 모르는 값, 있을 수 없는 보낸 이는 세고 조용히 버린다.
    /// 할당하지 않는다.
    /// </summary>
    public sealed class EmoteLine
    {
        /// <summary>아는 이모트의 수 (0 .. Count−1). 그 밖의 값은 버린다.</summary>
        public const int Count = 4;

        private const int MaxPeers = NetLimits.MaxPeers;
        private const int NoOne = -1;

        private readonly NetLink _link;
        private readonly LinkTuning _tuning;
        private readonly double[] _lastFrom = new double[MaxPeers];
        private double _lastSent = double.NegativeInfinity;

        internal EmoteLine(NetLink link, LinkTuning tuning)
        {
            _link = link;
            _tuning = tuning;
            for (int i = 0; i < MaxPeers; i++) _lastFrom[i] = double.NegativeInfinity;
        }

        /// <summary>다른 기기의 이모트가 닿았다: (보낸 기기, 이모트). 링크의 Pump 안에서 부른다.</summary>
        public event Action<int, int> Heard;

        /// <summary>지금 보내면 나가는가 (앞의 것을 보낸 지 EmoteGapSeconds 가 지났다).</summary>
        public bool IsReady => _link.Now - _lastSent >= _tuning.EmoteGapSeconds;

        /// <summary>이모트 하나를 보낸다. 모르는 값이거나 앞의 것을 보낸 지 얼마 안 됐으면 보내지 않고 거짓이다. 참이어도 닿는다는 보장은 없다.</summary>
        public bool Send(int emote)
        {
            if (emote < 0 || emote >= Count || !IsReady) return false;
            _lastSent = _link.Now;
            _link.Stats.EmotesSent++;
            if (_link.IsHost) Spread(_link.LocalId, emote, NoOne);
            else Write(_link.HostId, _link.LocalId, emote);
            return true;
        }

        internal void OnMessage(int from, ref NetReader r)
        {
            int sender = r.Byte();
            int emote = r.Byte();
            if (r.IsBroken || r.Left != 0)
            {
                _link.Stats.Broken++;
                return;
            }

            // 방장에게는 전송이 아는 번호가 보낸 이다. 손님은 방장이 적은 번호를 듣는다 (손님의 링크는 방장의 묶음만 받는다).
            if (_link.IsHost) sender = from;
            bool isKnown = emote < Count && sender < MaxPeers && sender != _link.LocalId;
            if (!isKnown || _link.Now - _lastFrom[sender] < _tuning.EmoteAcceptSeconds)
            {
                _link.Stats.EmotesDropped++;
                return;
            }

            _lastFrom[sender] = _link.Now;
            if (_link.IsHost) Spread(sender, emote, from);
            _link.Stats.EmotesHeard++;
            Heard?.Invoke(sender, emote);
        }

        // 방장이 이어진 손님 모두에게 낸다 (보낸 손님은 뺀다)
        private void Spread(int sender, int emote, int except)
        {
            for (int peer = 0; peer < MaxPeers; peer++)
            {
                if (peer == _link.LocalId || peer == except || !_link.IsConnected(peer)) continue;
                Write(peer, sender, emote);
                if (except != NoOne) _link.Stats.EmotesRelayed++;
            }
        }

        private void Write(int to, int sender, int emote)
        {
            NetWriter w = _link.BeginLinkUnreliable(to, Wire.LinkEmote);
            w.Byte(sender);
            w.Byte(emote);
            _link.SendUnreliable(to, w);
        }
    }
}
