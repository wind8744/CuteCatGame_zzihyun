using System;
using CatGames.CatMakja.Sim;
using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    /// <summary>
    /// 링크 위의 소품 고르기 (M2 §3.7 의 대진 카드). 이모트처럼 경기의 규약과 따로 간다: 턴이 열리기 전의 일이라 세션이 없다.
    /// 사람마다 상태 하나 (고른 것, 고르는 중·다 골랐다·나갔다, 판 번호) 를 비신뢰 길로 되풀이해 보낸다. 사건이 아니라 상태라서
    /// 잃어도 다음 것이 채우고, 두 번 와도 같고, 늦게 온 옛것은 판 번호로 버린다. 별 모양이라 방장이 아는 모든 사람의 상태를 손님들에게 되풀이한다
    /// (보낸 이는 방장이 전송이 아는 번호로 정한다). 사람이 셋·넷이어도 같은 규약이다.
    /// 여기서 정해지는 것은 없다: 방장이 이 표를 보고 차림 (TurnSetup) 을 정해 보내고, 그것만이 판의 진실이다.
    /// 다른 경기의 말 (round 가 다르다), 모자란 메시지, 모르는 값, 있을 수 없는 보낸 이는 세고 조용히 버린다. 할당하지 않는다.
    /// </summary>
    public sealed class PickLine
    {
        private const int MaxPeers = NetLimits.MaxPeers;
        private const int NoRound = -1;
        private const int NoOne = -1;
        private const int MaxRound = 255;
        private const ItemKind MaxItem = ItemKind.Vacuum;

        private readonly NetLink _link;
        private readonly LinkTuning _tuning;
        private readonly ItemKind[] _pick = new ItemKind[MaxPeers];
        private readonly PickState[] _state = new PickState[MaxPeers];
        private readonly int[] _version = new int[MaxPeers];
        private int _round = NoRound;
        private double _lastSent = double.NegativeInfinity;

        internal PickLine(NetLink link, LinkTuning tuning)
        {
            _link = link;
            _tuning = tuning;
        }

        /// <summary>다른 기기의 상태가 바뀌었다: (그 기기). 링크의 Pump 안에서 부른다.</summary>
        public event Action<int> Changed;

        /// <summary>고르기가 열려 있는가.</summary>
        public bool IsOpen => _round != NoRound;

        /// <summary>
        /// 고르기를 연다. round 는 경기마다 다른 번호 (0..255: 전반의 턴 번호) 이고, 다른 번호의 말은 버린다. 내 처음 고른 것은 mine 이다.
        /// </summary>
        public void Begin(int round, ItemKind mine)
        {
            if (round < 0 || round > MaxRound) throw new ArgumentOutOfRangeException(nameof(round));
            if (!IsItem(mine)) throw new ArgumentOutOfRangeException(nameof(mine));
            _round = round;
            for (int i = 0; i < MaxPeers; i++)
            {
                _pick[i] = ItemKind.None;
                _state[i] = PickState.None;
                _version[i] = 0;
            }

            int me = _link.LocalId;
            _pick[me] = mine;
            _state[me] = PickState.Choosing;
            _version[me] = 1;
            SendAll();
        }

        /// <summary>고르기를 닫는다. 그 뒤에 온 말은 버리고 더 보내지 않는다. 표는 다음 Begin 까지 읽을 수 있다.</summary>
        public void End()
        {
            _round = NoRound;
        }

        /// <summary>그 기기가 고른 것. 들은 적이 없으면 None 이다.</summary>
        public ItemKind Pick(int peer)
        {
            return peer >= 0 && peer < MaxPeers ? _pick[peer] : ItemKind.None;
        }

        public PickState State(int peer)
        {
            return peer >= 0 && peer < MaxPeers ? _state[peer] : PickState.None;
        }

        /// <summary>내 고른 것을 바꾼다. 닫혔거나, 이미 잠갔거나, 모르는 소품이면 바꾸지 않고 거짓이다.</summary>
        public bool Choose(ItemKind pick)
        {
            int me = _link.LocalId;
            if (!IsOpen || _state[me] != PickState.Choosing || !IsItem(pick)) return false;
            if (_pick[me] == pick) return true;
            _pick[me] = pick;
            Publish();
            return true;
        }

        /// <summary>다 골랐다고 잠근다. 되돌릴 수 없다.</summary>
        public bool Lock()
        {
            return Move(PickState.Locked);
        }

        /// <summary>고르다가 나간다. 한 번 알리고 만다: 닿지 않으면 남은 기기는 침묵과 기한으로 안다.</summary>
        public bool Leave()
        {
            return Move(PickState.Gone);
        }

        /// <summary>프레임마다 한 번 (Pump 뒤). 열려 있는 동안 표를 PickRepeatSeconds 마다 다시 보낸다.</summary>
        public void Update()
        {
            if (IsOpen && _link.Now - _lastSent >= _tuning.PickRepeatSeconds) SendAll();
        }

        internal void OnMessage(int from, ref NetReader r)
        {
            int round = r.Byte();
            int sender = r.Byte();
            int state = r.Byte();
            int pick = r.Byte();
            int version = r.Int();
            if (r.IsBroken || r.Left != 0)
            {
                _link.Stats.Broken++;
                return;
            }

            // 방장에게는 전송이 아는 번호가 보낸 이다. 손님은 방장이 적은 번호를 듣는다 (손님의 링크는 방장의 묶음만 받는다).
            if (_link.IsHost) sender = from;
            bool isKnown = sender < MaxPeers && sender != _link.LocalId && version > 0 && pick >= 1 && pick <= (int)MaxItem
                && state >= (int)PickState.Choosing && state <= (int)PickState.Gone;
            if (!isKnown)
            {
                _link.Stats.PicksDropped++;
                return;
            }

            // 닫힌 뒤의 것, 다른 경기의 것: 되풀이하던 상대가 아직 모르고 보낸 것이라 흔하다
            if (!IsOpen || round != _round)
            {
                _link.Stats.PicksLate++;
                return;
            }

            // 되풀이와 늦게 온 옛 말은 표를 바꾸지 않는다
            if (version <= _version[sender]) return;
            PickState was = _state[sender];
            var now = (PickState)state;

            // 남의 기기를 믿지 않는다: 잠근 것은 풀리지도 바뀌지도 않고, 나간 사람은 돌아오지 않는다
            if (was == PickState.Gone || (was == PickState.Locked && now != PickState.Gone))
            {
                _link.Stats.PicksDropped++;
                return;
            }

            _version[sender] = version;
            _state[sender] = now;

            // 나간 사람의 소품은 마지막으로 들은 것을 둔다. 들은 것이 없으면 (고른다는 말 없이 나갔다) 실려 온 것을 적는다:
            // 소품이 없는 상태는 규약에 없는 모양이라 넘겨도 받는 쪽이 버린다.
            if (now != PickState.Gone || _pick[sender] == ItemKind.None) _pick[sender] = (ItemKind)pick;
            _link.Stats.PicksHeard++;
            if (_link.IsHost) Spread(sender, from);
            Changed?.Invoke(sender);
        }

        private static bool IsItem(ItemKind pick)
        {
            return pick >= ItemKind.Yarn && pick <= MaxItem;
        }

        private bool Move(PickState to)
        {
            int me = _link.LocalId;
            if (!IsOpen || _state[me] >= to) return false;
            _state[me] = to;
            Publish();
            return true;
        }

        private void Publish()
        {
            _version[_link.LocalId]++;
            SendAll();
        }

        // 방장은 아는 모든 사람의 상태를 손님마다 보내고 (그 손님의 것은 뺀다), 손님은 제 것을 방장에게 보낸다
        private void SendAll()
        {
            _lastSent = _link.Now;
            if (!_link.IsHost)
            {
                Write(_link.HostId, _link.LocalId);
                return;
            }

            for (int about = 0; about < MaxPeers; about++)
            {
                if (_version[about] > 0) Spread(about, NoOne);
            }
        }

        // 방장이 한 사람의 상태를 이어진 손님 모두에게 낸다 (그 사람과 except 는 뺀다)
        private void Spread(int about, int except)
        {
            for (int peer = 0; peer < MaxPeers; peer++)
            {
                if (peer == _link.LocalId || peer == about || peer == except || !_link.IsPeer(peer)) continue;
                Write(peer, about);
            }
        }

        private void Write(int to, int about)
        {
            NetWriter w = _link.BeginLinkUnreliable(to, Wire.LinkPick);
            w.Byte(_round);
            w.Byte(about);
            w.Byte((int)_state[about]);
            w.Byte((int)_pick[about]);
            w.Int(_version[about]);
            if (_link.SendUnreliable(to, w) == NetSendResult.Sent) _link.Stats.PicksSent++;
        }
    }
}
