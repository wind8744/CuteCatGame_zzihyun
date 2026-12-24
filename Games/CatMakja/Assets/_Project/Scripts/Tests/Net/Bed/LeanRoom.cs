using CatGames.CatMakja.Net;
using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 아무것도 적지 않는 방: 채널, 가짜 기기 시계, 세션, 손만 있다. 꾸준한 상태에서 할당이 없는지, 갱신 하나가 얼마나 걸리는지 잴 때 쓴다
    /// (판은 기록을 쌓느라 스스로 할당한다).
    /// </summary>
    internal sealed class LeanRoom
    {
        private readonly IBedWire _net;
        private readonly FakeDeviceClock[] _clocks;
        private readonly NetLink[] _links;
        private readonly RollbackSession[] _sessions;
        private readonly ScriptedHand[] _hands;

        public LeanRoom(BedOptions options)
            : this(options, new FakeWire(options.Seed * 7919u + 3u))
        {
        }

        public LeanRoom(BedOptions options, IBedWire wire)
        {
            _net = wire;
            Setup = options.BuildSetup();
            _clocks = new FakeDeviceClock[options.Devices];
            _links = new NetLink[options.Devices];
            _sessions = new RollbackSession[options.Devices];
            _hands = new ScriptedHand[options.Devices];
            var guests = new int[options.Devices - 1];
            for (int i = 0; i < options.Devices; i++)
            {
                var tuning = new RollbackTuning();
                options.Tune?.Invoke(tuning, i);
                INetChannel channel = wire.Open(i, options.Links[i]);
                if (i > 0) guests[i - 1] = i;
                _clocks[i] = new FakeDeviceClock(options.Seed * 31u + (uint)i, options.Profiles[i]);
                _hands[i] = new ScriptedHand(options.Seed * 131u + (uint)i, Setup.SeatOf(i) == 0);
                _links[i] = new NetLink(channel);
                _sessions[i] = new RollbackSession(_links[i], options.Factory(i), tuning, null);
            }

            _sessions[0].Host(Setup, guests, guests.Length, _clocks[0].Local(0.0));
            for (int i = 1; i < options.Devices; i++)
            {
                _sessions[i].Join(Setup.Turn, _clocks[i].Local(0.0));
            }
        }

        public TurnSetup Setup { get; }
        public RollbackSession[] Sessions => _sessions;
        public NetLink[] Links => _links;
        public double Now => _net.Now;

        public bool IsEveryoneRunning
        {
            get
            {
                foreach (RollbackSession s in _sessions)
                {
                    if (s.Phase != SessionPhase.Running || s.Confirmed.IsDone) return false;
                }

                return true;
            }
        }

        /// <summary>기기를 count 번 갱신한다 (가장 이른 기기부터).</summary>
        public void Update(int count)
        {
            for (int n = 0; n < count; n++)
            {
                int next = 0;
                for (int i = 1; i < _clocks.Length; i++)
                {
                    if (_clocks[i].NextUpdate < _clocks[next].NextUpdate) next = i;
                }

                _net.AdvanceTo(_clocks[next].NextUpdate);
                double local = _clocks[next].Local(_net.Now);
                _links[next].Pump(local);
                _sessions[next].Update(local, _hands[next].Sample(_net.Now));
                _links[next].Flush();
                _clocks[next].Advance();
            }
        }
    }
}
