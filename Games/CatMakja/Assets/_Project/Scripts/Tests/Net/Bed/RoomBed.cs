using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Sim;
using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 방 시험의 판: 가짜 채널 위의 기기 여럿이 저마다 링크와 방을 쥔다 (기기 0 이 방장). 시간은 가상이고 Step 한 번이 1/60 초다.
    /// 프레임마다 손님 → 방장 → 손님의 차례로 돌려 (Pump → Tick → Flush) 같은 프레임에 두 홉을 건넌다. 기기의 시계는 저마다 다른 데서 센다.
    /// 꾸준한 상태의 Step 은 할당하지 않는다.
    /// </summary>
    internal sealed class RoomBed
    {
        public const double Frame = 1.0 / 60.0;
        public const uint SimPrint = 0x51D0CA7u;
        public const uint FloatClass = 0xF10A7u;
        public const int Build = 12;
        public const uint RoomSeed = 77u;
        public const int Host = 0;

        private const double ClockStride = 100.5;

        private readonly byte[] _raw = new byte[256];
        private readonly int _maxPeople;
        private readonly int _maxPerTeam;

        public RoomBed(uint seed, int maxPeople = RoomRules.OpenPeople, int maxPerTeam = 1)
        {
            _maxPeople = maxPeople;
            _maxPerTeam = maxPerTeam;
            Net = new FakeNet(seed);
        }

        public FakeNet Net { get; }
        public List<FakeNetChannel> Channels { get; } = new List<FakeNetChannel>();
        public List<NetLink> Links { get; } = new List<NetLink>();
        public List<Room> Rooms { get; } = new List<Room>();
        public List<RoomLog> Logs { get; } = new List<RoomLog>();
        public List<RawRoom> Raws { get; } = new List<RawRoom>();

        /// <summary>돌지 않는 기기 (멎은 앱, 꺼진 기기).</summary>
        public List<bool> Frozen { get; } = new List<bool>();

        /// <summary>새 손님의 링크 사정. null 이면 완벽한 링크다.</summary>
        public FakeLinkProfile? Profile { get; set; }

        public Room HostRoom => Rooms[Host];
        public double Now => Net.Now;

        /// <summary>방 시험이 쓰는 목록: 고를 코스 넷 (0, 2, 4, 6), 고양이 셋, 털 셋, 수준 셋 (보통 = 1), 사람은 털실을 들고 간다.</summary>
        public static RoomLimits Limits()
        {
            return new RoomLimits(new[] { 0, 2, 4, 6 }, 3, 3, 3, 1, ItemKind.Yarn, ItemKind.None, 0);
        }

        /// <summary>방장과 손님 하나가 들어와 같은 상태를 본 판.</summary>
        public static RoomBed Pair(uint seed = 5u, FakeLinkProfile? profile = null)
        {
            var bed = new RoomBed(seed) { Profile = profile };
            bed.Add();
            bed.Add();
            bed.Sync();
            return bed;
        }

        /// <summary>
        /// 기기 count 대가 한 방에 들어와 같은 상태를 본 판 (사람 수의 한도도 그만큼이다). opensTeams 면 한 팀에 사람이 둘인 모양으로도 시작할 수 있다
        /// (게임에는 아직 없는 모양이다: 사람 셋·넷이 여는 경기의 규약을 본다).
        /// </summary>
        public static RoomBed Crowd(int count, uint seed = 5u, FakeLinkProfile? profile = null, bool opensTeams = false)
        {
            var bed = new RoomBed(seed, count, opensTeams ? RoomState.SeatsPerTeam : 1) { Profile = profile };
            for (int i = 0; i < count; i++)
            {
                bed.Add();
                bed.Sync();
            }

            return bed;
        }

        public RoomSetup Setup(Action<RoomSetup> tune = null, uint simPrint = SimPrint, uint floatClass = FloatClass, int build = Build, RoomLimits limits = null)
        {
            var setup = new RoomSetup(limits ?? Limits(), new RoomIdentity(simPrint, floatClass, build))
            {
                Rules = new RoomRules { MaxPeople = _maxPeople, MaxPerTeam = _maxPerTeam },
                Seed = RoomSeed,
            };
            tune?.Invoke(setup);
            return setup;
        }

        /// <summary>기기를 하나 더한다 (처음이 방장). 채널, 링크, 방을 만들고 그 번호를 돌려준다.</summary>
        public int Add(RoomSetup setup = null)
        {
            int index = AddLink();
            Rooms[index] = new Room(Links[index], setup ?? Setup());
            Logs[index] = new RoomLog(Rooms[index]);
            return index;
        }

        /// <summary>방 없이 링크만 가진 기기 (방 규약을 모르는 기기, 날것을 보내는 기기).</summary>
        public int AddLink()
        {
            FakeNetChannel channel = Net.AddPeer();
            int index = Channels.Count;
            if (index > 0 && Profile.HasValue) Net.SetProfile(index, Profile.Value);
            Channels.Add(channel);
            Links.Add(new NetLink(channel));
            Rooms.Add(null);
            Logs.Add(null);
            Raws.Add(null);
            Frozen.Add(false);
            return index;
        }

        /// <summary>방 규약을 따르지 않는 기기: 링크만 있고, 방 층에서 들은 것을 날것으로 적는다 (Raws). 인사는 Hello 로 직접 보낸다.</summary>
        public int AddRaw()
        {
            int index = AddLink();
            var raw = new RawRoom();
            Raws[index] = raw;
            Links[index].Room = raw;
            return index;
        }

        /// <summary>그 기기가 날것으로 인사를 보낸다. 값을 주지 않으면 방장과 같은 빌드다.</summary>
        public void Hello(int device, int version = RoomWire.Version, uint sim = SimPrint, uint? lists = null, uint floats = FloatClass, int build = Build, int fur = 0)
        {
            NetWriter w = Forged.Room(_raw, RoomWire.Hello);
            w.Byte(version);
            w.Int(build);
            w.UInt(sim);
            w.UInt(lists ?? Limits().Print());
            w.UInt(floats);
            w.Byte(fur);
            SendRaw(device, Host, w);
        }

        /// <summary>그 기기가 날것으로 청을 보낸다 (방의 검사를 거치지 않은 청).</summary>
        public void Ask(int device, int seq, RoomAsk ask, int a = 0, int b = 0)
        {
            SendRaw(device, Host, RoomWire.Ask, (byte)seq, (byte)ask, (byte)a, (byte)b);
        }

        public void SendRaw(int from, int to, in NetWriter message)
        {
            Assert.AreEqual(NetSendResult.Sent, Channels[from].Send(to, NetDelivery.Reliable, message.AsSpan()));
            Channels[from].Flush();
        }

        public double ClockOf(int device)
        {
            return Net.Now + (device * ClockStride);
        }

        public void Step()
        {
            Net.AdvanceTo(Net.Now + Frame);
            for (int i = 1; i < Links.Count; i++) StepDevice(i);
            StepDevice(Host);
            for (int i = 1; i < Links.Count; i++) StepDevice(i);
        }

        public void Run(double seconds)
        {
            int frames = (int)Math.Ceiling(seconds / Frame);
            for (int i = 0; i < frames; i++) Step();
        }

        public bool RunUntil(Func<bool> isDone, double maxSeconds = 20.0)
        {
            int frames = (int)Math.Ceiling(maxSeconds / Frame);
            for (int i = 0; i < frames && !isDone(); i++) Step();
            return isDone();
        }

        /// <summary>방 안의 모든 기기가 방장과 같은 상태를 보고 기다리는 답이 없을 때까지 돌린다. 모이지 않으면 실패다.</summary>
        public void Sync(double maxSeconds = 30.0)
        {
            // 날아가는 것이 다 닿게 조금 더 돌린 뒤에도 같아야 한다
            bool ok = RunUntil(IsSynced, maxSeconds);
            Run(0.25);
            Assert.IsTrue(ok && IsSynced(), "방의 상태가 모이지 않았다\n" + Describe());
        }

        public bool IsSynced()
        {
            for (int i = 1; i < Rooms.Count; i++)
            {
                Room room = Rooms[i];
                if (room == null || Frozen[i] || room.Status == RoomStatus.Closed) continue;
                if (room.Status != RoomStatus.Joined || room.IsPending || !room.State.SameAs(HostRoom.State)) return false;
            }

            return true;
        }

        /// <summary>기기가 꺼진다. notify 면 전송이 알린다 (남은 쪽이 곧 안다), 아니면 말없이 사라진다.</summary>
        public void Kill(int device, bool notify)
        {
            Frozen[device] = true;
            Net.Kill(device, notify);
        }

        /// <summary>그 기기의 채널로 방 층의 날것을 방장에게 (방장이면 to 에게) 보낸다.</summary>
        public void SendRaw(int from, int to, int kind, params byte[] body)
        {
            var bytes = new byte[body.Length + 1];
            bytes[0] = (byte)Wire.Head(Wire.RoomLayer, kind);
            Buffer.BlockCopy(body, 0, bytes, 1, body.Length);
            Assert.AreEqual(NetSendResult.Sent, Channels[from].Send(to, NetDelivery.Reliable, bytes));
            Channels[from].Flush();
        }

        /// <summary>방의 상태가 늘 지켜야 하는 것: 사람은 한 자리에만, AI 의 고양이는 서로 다르고, 방장은 방 안에 있다.</summary>
        public static void AssertSound(RoomState state, string what)
        {
            for (int a = 0; a < RoomState.SeatCount; a++)
            {
                if (state.IsHuman(a)) Assert.AreEqual(RoomState.NoMate, state.Mate(a), what + ": 사람 자리의 고양이");
                else Assert.IsTrue(state.Mate(a) >= 0 && state.Mate(a) < 3, what + ": AI 자리 " + a + " 의 고양이 " + state.Mate(a));
                if (!state.IsHuman(a)) Assert.IsFalse(state.IsReady(a) || state.Vote(a) != RoomVote.None, what + ": AI 의 준비나 뜻");
                for (int b = a + 1; b < RoomState.SeatCount; b++)
                {
                    if (state.IsHuman(a) && state.IsHuman(b)) Assert.AreNotEqual(state.Peer(a), state.Peer(b), what + ": 한 사람이 두 자리");
                    if (!state.IsHuman(a) && !state.IsHuman(b)) Assert.AreNotEqual(state.Mate(a), state.Mate(b), what + ": 같은 고양이가 두 자리");
                }
            }

            Assert.AreNotEqual(RoomState.NoSeat, state.SeatOf(Host), what + ": 방장이 방에 없다");
        }

        public string Describe()
        {
            var t = new StringBuilder();
            for (int i = 0; i < Rooms.Count; i++)
            {
                Room room = Rooms[i];
                if (room == null) continue;
                t.Append("기기 ").Append(i).Append(' ').Append(room.Status).Append(room.End != RoomEnd.None ? " " + room.End : string.Empty);
                t.Append(room.IsPending ? " (답을 기다림) " : " ").Append(Describe(room.State)).Append('\n');
            }

            return t.ToString();
        }

        public static string Describe(RoomState s)
        {
            var t = new StringBuilder();
            t.Append('r').Append(s.Revision).Append(' ').Append(s.Phase).Append(" 도장 ").Append(s.Stamp).Append(" 코스 ").Append(s.Course).Append(" [");
            for (int seat = 0; seat < RoomState.SeatCount; seat++)
            {
                if (seat > 0) t.Append(' ');
                if (s.IsHuman(seat)) t.Append('P').Append(s.Peer(seat)).Append('f').Append(s.Fur(seat)).Append(s.IsReady(seat) ? "!" : string.Empty).Append(s.Vote(seat) != RoomVote.None ? s.Vote(seat).ToString() : string.Empty);
                else t.Append('m').Append(s.Mate(seat));
            }

            t.Append(']');
            if (s.Phase != RoomPhase.Lobby) t.Append(" 경기 ").Append(s.Match.Number).Append(" 씨앗 ").Append(s.Match.Seed).Append(" 턴 ").Append(s.Match.FirstTurn);
            return t.ToString();
        }

        private void StepDevice(int device)
        {
            if (Frozen[device]) return;
            double now = ClockOf(device);
            Links[device].Pump(now);
            Rooms[device]?.Tick(now);
            Links[device].Flush();
        }
    }
}
