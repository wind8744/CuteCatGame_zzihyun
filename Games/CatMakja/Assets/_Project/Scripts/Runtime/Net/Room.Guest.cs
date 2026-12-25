using CatGames.Net;

namespace CatGames.CatMakja.Net
{
    // 손님의 방: 인사하고, 청하고, 방장이 보낸 상태를 검사해 쥔다
    public sealed partial class Room
    {
        // 방장이 보낸 상태를 읽어 보는 자리 (검사를 지나야 State 로 옮긴다)
        private readonly RoomState _incoming = new RoomState();
        private bool _helloSent;
        private double _greeting;
        private double _hostHeard = double.NegativeInfinity;
        private double _hostQuiet;
        private int _askSeq;
        private bool _isAsking;
        private int _startedNumber = NoNumber;

        private void Greet()
        {
            Status = RoomStatus.Greeting;
            SendHello();
        }

        private void SendHello()
        {
            RoomIdentity me = _setup.Identity;
            NetWriter w = _link.BeginRoom(RoomWire.Hello);
            w.Byte(RoomWire.Version);
            w.Int(me.Build);
            w.UInt(me.SimPrint);
            w.UInt(_limits.Print());
            w.UInt(me.FloatClass);
            w.Byte(_setup.Fur);
            _helloSent = _link.SendRoom(_link.HostId, w);
        }

        private RoomAnswer SendAsk(RoomAsk ask, int a, int b)
        {
            int seq = (_askSeq + 1) & byte.MaxValue;
            NetWriter w = _link.BeginRoom(RoomWire.Ask);
            w.Byte(seq);
            w.Byte((int)ask);
            w.Byte(a);
            w.Byte(b);
            if (!_link.SendRoom(_link.HostId, w)) return RoomAnswer.Busy;
            _askSeq = seq;
            _isAsking = true;
            return RoomAnswer.Sent;
        }

        private void GuestHears(int kind, ref NetReader r)
        {
            switch (kind)
            {
                case RoomWire.State:
                    HearState(ref r);
                    break;
                case RoomWire.Refuse:
                    HearRefusal(ref r);
                    break;
                default:
                    Stats.Unknown++;
                    break;
            }
        }

        private void HearState(ref NetReader r)
        {
            int ack = r.Byte();
            int answer = r.Byte();

            // 방장의 말도 검사한다: 읽을 수 없거나, 목록을 벗어나거나, 나나 방장이 없는 상태는 받지 않는다
            if (!_incoming.TryRead(ref r, _limits) || answer > (int)RoomAnswer.Invalid
                || _incoming.SeatOf(LocalId) == RoomState.NoSeat || _incoming.SeatOf(_link.HostId) == RoomState.NoSeat)
            {
                Stats.Broken++;
                return;
            }

            int age = Status == RoomStatus.Greeting ? 1 : (int)(_incoming.Revision - State.Revision);
            if (age < 0)
            {
                Stats.Stale++;
                return;
            }

            if (age > 0)
            {
                State.CopyFrom(_incoming);
                Status = RoomStatus.Joined;
                Stats.StatesApplied++;
                _changed = true;
                if (State.Phase == RoomPhase.Match && State.Match.Number != _startedNumber)
                {
                    _startedNumber = State.Match.Number;
                    _started = true;
                }
            }

            // 그 사이 다른 청을 또 보냈으면 마지막 청의 답을 기다린다
            if (!_isAsking || ack != _askSeq) return;
            _isAsking = false;
            _answered = true;
            _answer = (RoomAnswer)answer;
        }

        private void HearRefusal(ref NetReader r)
        {
            int reason = r.Byte();
            int build = r.Int();
            if (r.IsBroken || r.Left != 0 || reason < (int)RoomEnd.Version || reason > (int)RoomEnd.Dropped)
            {
                Stats.Broken++;
                return;
            }

            HostBuild = build;
            Close((RoomEnd)reason);
        }

        private void TickGuest(double step)
        {
            int host = _link.HostId;
            if (!_link.IsConnected(host))
            {
                Close(RoomEnd.HostLeft);
                return;
            }

            if (Status == RoomStatus.Greeting)
            {
                if (!_helloSent) SendHello();
                _greeting += step;
                if (_greeting >= _setup.GreetSeconds)
                {
                    Close(RoomEnd.NoAnswer);
                    return;
                }
            }

            double heard = _link.LastHeard(host);
            if (heard != _hostHeard)
            {
                _hostHeard = heard;
                _hostQuiet = 0.0;
                return;
            }

            _hostQuiet += step;
            if (_hostQuiet >= _setup.SilenceSeconds) Close(RoomEnd.HostSilent);
        }
    }
}
