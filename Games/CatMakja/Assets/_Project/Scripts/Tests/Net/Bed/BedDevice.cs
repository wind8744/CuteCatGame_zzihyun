using System.Collections.Generic;
using CatGames.CatMakja.Net;
using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>판 위의 기기 하나: 채널, 시계, 링크 (방이 사는 동안), 손, 그리고 턴마다의 세션과 기록.</summary>
    internal sealed class BedDevice
    {
        public BedDevice(int index, INetChannel channel, FakeDeviceClock clock, INetSimFactory factory, RollbackTuning tuning, LinkTuning linkTuning, ScriptedHand hand)
        {
            Index = index;
            Channel = channel;
            Clock = clock;
            Factory = factory;
            Tuning = tuning;
            Hand = hand;
            Room = new BedRoom();
            Link = new NetLink(channel, linkTuning) { Room = Room };
        }

        public int Index { get; }
        public INetChannel Channel { get; }
        public FakeDeviceClock Clock { get; }
        public INetSimFactory Factory { get; }
        public RollbackTuning Tuning { get; }
        public ScriptedHand Hand { get; }
        public NetLink Link { get; }

        /// <summary>방 층에 닿은 것을 적는다.</summary>
        public BedRoom Room { get; }

        /// <summary>이 기기가 지난 턴들 (지금 턴이 마지막).</summary>
        public List<BedTurn> Turns { get; } = new List<BedTurn>();
        public BedTurn Turn { get; private set; }
        public RollbackSession Session => Turn.Session;
        public Recorder Sink => Turn.Sink;

        /// <summary>프로세스가 죽었다: 더 갱신하지 않는다.</summary>
        public bool IsDead { get; set; }
        public int PressesIssued => Turn.PressesIssued;
        public int PressesStamped => Turn.PressesStamped;
        public int Updates { get; set; }

        // 시계: 방장과의 프레임 차 (손님)
        public int ClockSamples { get; set; }
        public int ClockWithinOne { get; set; }
        public double ClockWorst { get; set; }

        /// <summary>방장과 한 프레임 넘게 어긋나 있던 마지막 가상 시각.</summary>
        public double ClockLastBadAt { get; set; } = -1.0;

        /// <summary>다음 턴의 세션을 만든다. 링크는 그대로다.</summary>
        public BedTurn BeginTurn(int number, TurnSetup setup)
        {
            var sink = new Recorder();
            var session = new RollbackSession(Link, Factory, Tuning, sink);
            sink.HashNow = () => session.Confirmed.Hash();
            Turn = new BedTurn(number, setup, session, sink);
            Turns.Add(Turn);
            return Turn;
        }

        /// <summary>그 번호의 턴 (이 기기가 거기까지 가지 못했으면 null).</summary>
        public BedTurn TurnAt(int number)
        {
            return number < Turns.Count ? Turns[number] : null;
        }
    }
}
