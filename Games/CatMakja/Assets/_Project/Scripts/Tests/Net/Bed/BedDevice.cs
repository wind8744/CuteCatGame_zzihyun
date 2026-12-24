using CatGames.CatMakja.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>판 위의 기기 하나: 채널, 시계, 세션, 손, 기록.</summary>
    internal sealed class BedDevice
    {
        public BedDevice(int index, FakeNetChannel channel, FakeDeviceClock clock, INetSimFactory factory, RollbackTuning tuning, ScriptedHand hand)
        {
            Index = index;
            Channel = channel;
            Clock = clock;
            Factory = factory;
            Tuning = tuning;
            Hand = hand;
            Sink = new Recorder();
            Clocks = new PeerClocks();
            Session = new RollbackSession(channel, factory, tuning, Clocks, Sink);
            Sink.HashNow = () => Session.Confirmed.Hash();
        }

        public int Index { get; }
        public FakeNetChannel Channel { get; }
        public FakeDeviceClock Clock { get; }
        public INetSimFactory Factory { get; }
        public RollbackTuning Tuning { get; }
        public ScriptedHand Hand { get; }
        public Recorder Sink { get; }
        public PeerClocks Clocks { get; }
        public RollbackSession Session { get; }

        /// <summary>프로세스가 죽었다: 더 갱신하지 않는다.</summary>
        public bool IsDead { get; set; }
        public bool HasStarted { get; set; }

        /// <summary>예측 세계의 검산에 쓰는 시뮬.</summary>
        public INetSim Scratch { get; set; }

        // 누름이 사라지지 않는가: 낸 누름, 기록에 찍힌 누름, 아직 찍히지 않은 누름
        public int PressesIssued { get; set; }
        public int PressesStamped { get; set; }
        public bool HasPendingPress { get; set; }
        public int Updates { get; set; }

        // 시계: 방장과의 프레임 차 (손님)
        public int ClockSamples { get; set; }
        public int ClockWithinOne { get; set; }
        public double ClockWorst { get; set; }

        /// <summary>방장과 한 프레임 넘게 어긋나 있던 마지막 가상 시각.</summary>
        public double ClockLastBadAt { get; set; } = -1.0;
    }
}
