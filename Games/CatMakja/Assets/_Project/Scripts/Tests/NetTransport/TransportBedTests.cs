using System.IO;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using CatGames.CatMakja.Net;
using CatGames.CatMakja.Tests.Net;
using CatGames.Net;
using CatGames.Net.Transport;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.CatMakja.Tests.NetTransport
{
    /// <summary>
    /// S3a 의 판 (기기 여럿, 불변식, 신탁) 을 진짜 전송 위에서 돌린다 (M2 §4 S3b): 한 프로세스의 Unity Transport 드라이버 여럿을 127.0.0.1 로 잇는다.
    /// 실제 시간으로 도는 시험이라 짧게 둔다. 긴 것은 TransportSoakTests 가 환경 변수로 켠다.
    /// </summary>
    public sealed class TransportBedTests
    {
        private const int SilentTimeoutMs = 600;
        private const int LeaveAtFrame = 40;
        private const int Leaver = 2;
        private const float RealSimSeconds = 5f;

        // 할당을 잴 때: 판의 한 초가 실제 0.125 초다
        private const double LeanScale = 8.0;
        private const int WarmUpdates = 600;
        private const int MeasuredUpdates = 300;

        // 받는 앱이 멈춘 때: 전송의 창 (32) 을 넘고 링크의 줄 (64) 에는 드는 만큼
        private const double FrameSeconds = 1.0 / 60.0;
        private const int SettleFrames = 30;
        private const int FrozenFrames = 60;
        private const int WakeFrames = 600;
        private const int QueuedMessages = 60;
        private const int ReliableWindow = 32;
        private const int RoomKind = 5;

        private TransportWire _wire;

        [TearDown]
        public void TearDown()
        {
            _wire?.Dispose();
            _wire = null;
            Assert.AreEqual(0, TransportChannel.LiveCount, "닫지 않은 채널이 남았다");
        }

        private TransportWire Wire(TransportLinkSim sim = default, double scale = TransportBeds.DailyScale, int disconnectTimeoutMs = TransportBeds.DisconnectTimeoutMs)
        {
            _wire = new TransportWire(sim, scale, disconnectTimeoutMs);
            return _wire;
        }

        private static void AssertEveryoneFinished(NetBed bed)
        {
            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(bed.Setups.Length, d.Turns.Count, "기기 " + d.Index + " 가 모든 턴에 있지 않았다\n" + bed.Dump());
                foreach (BedTurn t in d.Turns)
                {
                    Assert.AreEqual(SessionOutcome.Finished, t.Session.Outcome, "기기 " + d.Index + " 턴 " + t.Number + "\n" + bed.Dump());
                }
            }
        }

        private void AssertNothingStrange(NetBed bed)
        {
            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(0, d.Link.Stats.Broken, "기기 " + d.Index + " 가 읽지 못한 것을 받았다");
                Assert.AreEqual(0, d.Link.Stats.Stray, "기기 " + d.Index + " 가 엉뚱한 번호의 것을 받았다");
            }

            TransportStats stats = _wire.ReadStats();
            Assert.AreEqual(0, stats.Oversized);
            Assert.AreEqual(0, stats.EarlyDropped);
            Assert.AreEqual(0, stats.Stray);
            Assert.AreEqual(0, stats.Refused);
        }

        private string Note(string name, NetBed bed)
        {
            var report = new BedReport();
            report.Add(bed);
            string text = TransportBeds.Describe(report, _wire.ReadStats(), bed.Devices.Length, bed.Now, _wire);
            NetNotes.Write("transport-bed-" + name, text);
            return text;
        }

        [Test]
        public void ToyTurn_OnLoopback_EveryoneFinishesAndMatchesTheOracle([Values(2, 3, 4)] int devices)
        {
            NetBed bed = TransportBeds.Play(TransportBeds.ShortToy(600, devices), Wire());

            AssertEveryoneFinished(bed);
            AssertNothingStrange(bed);
            Note("loopback-" + devices, bed);
        }

        [Test]
        public void ThreeTurnsOnOneChannel_EveryoneFinishesEveryTurn()
        {
            // 방장은 곧바로 다음 턴을 열고 손님은 조금 늦게 기다린다: 링크가 다음 턴의 차림을 들고 있다가 넘긴다
            BedOptions o = TransportBeds.ShortToy(610, 3);
            o.Turns = 3;
            o.OpenGaps[1] = 0.3;
            o.OpenGaps[2] = 0.6;

            NetBed bed = TransportBeds.Play(o, Wire());

            AssertEveryoneFinished(bed);
            AssertNothingStrange(bed);
            Assert.Greater(bed.Devices[2].Link.Stats.HeldDelivered, 0, "다음 턴의 차림을 링크가 들고 있다가 넘겼어야 한다");
        }

        [Test]
        public void GuestLeavingMidTurn_ClosingOrGoingSilent_IsTakenOverAndTheRestFinish([Values(true, false)] bool closes)
        {
            BedOptions o = TransportBeds.ShortToy(620, 3);
            var bed = new NetBed(o, Wire(default, TransportBeds.DailyScale, SilentTimeoutMs));
            bool hasLeft = false;
            bed.Updated = (b, d) =>
            {
                if (hasLeft || b.Host.Session.Phase != SessionPhase.Running || b.Host.Session.Frame < LeaveAtFrame) return;
                hasLeft = true;
                b.Kill(Leaver, closes);
            };

            bed.Run();
            bed.Verify();

            // 조용히 사라진 기기는 세션의 유예가 먼저 넘겨받을 수 있다: 전송이 알아챌 때까지 더 돌린다
            bed.RunUntil(() => bed.Host.Room.Left.Contains(Leaver), "방장의 전송이 손님의 나감을 안다");
            int at = bed.Host.Room.Left.IndexOf(Leaver);
            Assert.AreEqual(closes ? NetLeaveReason.Closed : NetLeaveReason.TimedOut, bed.Host.Room.LeftReasons[at]);
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1), bed.Dump());
            int seat = bed.Setup.SeatOf(Leaver);
            Assert.AreNotEqual(InputLog.NoTakeOver, bed.Host.Session.Log.AiFrom(seat), "나간 손님의 자리를 AI 가 넘겨받는다");
            Assert.AreEqual(bed.Host.Session.Log.AiFrom(seat), bed.Devices[1].Session.Log.AiFrom(seat), "남은 손님도 같은 프레임에 넘겨받는다");
        }

        [Test]
        public void HostClosingMidTurn_GuestsHearItAndFinishAlone()
        {
            BedOptions o = TransportBeds.ShortToy(630, 3);
            var bed = new NetBed(o, Wire());
            bool hasLeft = false;
            bed.Updated = (b, d) =>
            {
                if (hasLeft || b.Host.Session.Phase != SessionPhase.Running || b.Host.Session.Frame < LeaveAtFrame) return;
                hasLeft = true;
                b.Kill(0, true);
            };

            bed.Run();
            bed.Verify();

            for (int i = 1; i < bed.Devices.Length; i++)
            {
                BedDevice d = bed.Devices[i];
                Assert.AreEqual(SessionOutcome.FinishedAlone, d.Session.Outcome, bed.Dump());
                CollectionAssert.Contains(d.Room.Left, 0);
                Assert.AreEqual(NetLeaveReason.Closed, d.Room.LeftReasons[d.Room.Left.IndexOf(0)]);
                Assert.AreEqual(NetChannelState.Closed, d.Channel.State, "방장을 잃은 손님의 채널은 닫힌다");
            }
        }

        [Test]
        public void ShakyLink_TwoTurns_NeverDivergeAndEveryoneFinishes([Values(1u, 2u, 3u)] uint seed)
        {
            // 실제 8 ± 4 ms, 손실 5 %, 중복 2 % (보내는 쪽마다): 판에서는 한쪽 32 ± 16 ms 다. 손님끼리는 방장을 거쳐 그 두 배다.
            int devices = 2 + (int)(seed % 3u);
            BedOptions o = TransportBeds.ShortToy(640 + seed, devices, 1);
            o.Turns = 2;
            var sim = new TransportLinkSim { DelayMs = 8, JitterMs = 4, DropPercent = 5, DuplicatePercent = 2, Seed = 77u + seed };

            NetBed bed = TransportBeds.Play(o, Wire(sim));

            Assert.IsNull(TransportBeds.FindDesync(bed), bed.Dump());
            AssertEveryoneFinished(bed);
            AssertNothingStrange(bed);
            var report = new BedReport();
            report.Add(bed);
            Assert.Greater(report.Rollbacks, 10, "되감기가 거의 없다: 이 링크가 예측을 시험하지 못했다\n" + report);
            Note("shaky-" + devices, bed);
        }

        [Test]
        public void RealSim_OnAShakyLink_EveryoneFinishesAndMatchesTheOracle([Values(2, 4)] int devices)
        {
            BedOptions o = TransportBeds.ShortToy(650, devices, 1);
            RealBed.Apply(o, 650, File.ReadAllText(RealBed.StartValuesPath), RealSimSeconds);
            o.CheckPredictionEvery = 4;
            var sim = new TransportLinkSim { DelayMs = 5, JitterMs = 2, DropPercent = 2, Seed = 99u };

            NetBed bed = TransportBeds.Play(o, Wire(sim));

            Assert.IsNull(TransportBeds.FindDesync(bed), bed.Dump());
            AssertEveryoneFinished(bed);
            AssertNothingStrange(bed);
            Note("real-" + devices, bed);
        }

        [Test]
        public void Room_FullOnTheWire_CutsAGuestThatDiedSilently_AndItsNumberTakesANewGuest_LongBeforeTheTransportTimeout()
        {
            // 꽉 찬 방 (채널의 자리가 둘) 에서 손님의 앱이 말없이 죽었다. 전송은 끊김 기한 (여기서는 30 초) 까지 그 번호를 쥐고 있어 그동안 들어오려는
            // 기기는 "방이 찼다" 를 본다. 방이 침묵으로 자리를 비운 뒤 그 연결을 끊어 번호를 비운다 (S7c): 새 손님이 곧 들어온다.
            const int TransportTimeoutMs = 30000;
            const double SilenceSeconds = 1.0;
            const double WaitSeconds = 8.0;
            var settings = new TransportSettings { Protocol = TransportWire.Protocol, MaxPeers = 2, DisconnectTimeoutMs = TransportTimeoutMs };
            TransportChannel hostChannel = TransportChannel.HostLoopback(settings);
            Assert.AreEqual(NetChannelState.Open, hostChannel.State, hostChannel.OpenFailure.ToString());
            settings.Port = hostChannel.Port;
            var bed = new RoomBed(61u);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var hostLink = new NetLink(hostChannel);
            var host = new Room(hostLink, bed.Setup(s => s.SilenceSeconds = SilenceSeconds));
            NetLink guestLink = null;
            Room guest = null;
            bool isGuestAlive = true;

            bool Until(System.Func<bool> isDone)
            {
                double deadline = watch.Elapsed.TotalSeconds + WaitSeconds;
                while (!isDone() && watch.Elapsed.TotalSeconds < deadline)
                {
                    double now = watch.Elapsed.TotalSeconds;
                    hostLink.Pump(now);
                    host.Tick(now);
                    hostLink.Flush();
                    if (guestLink != null && isGuestAlive)
                    {
                        guestLink.Pump(now);
                        guest.Tick(now);
                        guestLink.Flush();
                    }

                    System.Threading.Thread.Sleep(1);
                }

                return isDone();
            }

            TransportChannel Join()
            {
                TransportChannel channel = TransportChannel.JoinLoopback(settings);
                double deadline = watch.Elapsed.TotalSeconds + WaitSeconds;
                while (channel.State == NetChannelState.Connecting && watch.Elapsed.TotalSeconds < deadline)
                {
                    double now = watch.Elapsed.TotalSeconds;
                    hostLink.Pump(now);
                    host.Tick(now);
                    hostLink.Flush();
                    channel.Pump();
                    System.Threading.Thread.Sleep(1);
                }

                return channel;
            }

            // 떨어져도 채널을 남기지 않는다 (이 묶음의 다음 시험이 남은 채널에 걸린다)
            TransportChannel first = null;
            TransportChannel early = null;
            TransportChannel second = null;
            try
            {
                first = Join();
                Assert.AreEqual(NetChannelState.Open, first.State, first.OpenFailure.ToString());
                guestLink = new NetLink(first);
                guest = new Room(guestLink, bed.Setup());
                Assert.IsTrue(Until(() => guest.Status == RoomStatus.Joined && host.State.PeopleCount == 2), "첫 손님이 들어온다");

                // 손님의 앱이 말없이 죽는다: 더 돌지도 닫지도 않는다. 그 사이 들어오려는 기기는 채널에서 막힌다.
                isGuestAlive = false;
                double diedAt = watch.Elapsed.TotalSeconds;
                early = Join();
                Assert.AreEqual(NetOpenFailure.RoomFull, early.OpenFailure, "전제: 죽은 손님이 번호를 쥐고 있는 동안은 방이 찼다");
                early.Close();

                Assert.IsTrue(Until(() => host.Stats.Kicked == 1 && !hostLink.IsConnected(1)), "방장이 죽은 손님의 연결을 끊는다");
                Assert.AreEqual(1, host.State.PeopleCount);
                Assert.AreEqual(1, host.Stats.Dropped);

                second = Join();
                Assert.AreEqual(NetChannelState.Open, second.State, "새 손님이 들어온다: " + second.OpenFailure);
                Assert.AreEqual(1, second.LocalId, "죽은 손님의 번호를 받는다");
                guestLink = new NetLink(second);
                guest = new Room(guestLink, bed.Setup());
                isGuestAlive = true;
                Assert.IsTrue(Until(() => guest.Status == RoomStatus.Joined && host.State.PeopleCount == 2), "새 손님이 방에 앉는다");
                Assert.Less(watch.Elapsed.TotalSeconds - diedAt, TransportTimeoutMs / 1000.0 / 2.0, "전송의 끊김 기한을 기다리지 않았다");
                Assert.AreNotEqual(RoomState.NoSeat, guest.MySeat, "번호를 물려받은 기기가 제 자리를 본다");
                Assert.AreEqual(0, host.Stats.Broken + host.Stats.Unknown);
            }
            finally
            {
                second?.Close();
                early?.Close();
                first?.Close();
                hostChannel.Close();
            }
        }

        [Test]
        public void Link_WhileTheGuestAppIsFrozen_QueuesPastTheWindowAndDeliversInOrder()
        {
            // 받는 앱이 멈추면 (드라이버를 돌리지 않는다) 전송의 신뢰 창이 비지 않는다: 창을 넘는 말은 링크의 줄에서 기다리다 차례대로 간다
            TransportWire wire = Wire();
            var hostRoom = new BedRoom();
            var guestRoom = new BedRoom();
            var host = new NetLink(wire.Open(0, default)) { Room = hostRoom };
            var guest = new NetLink(wire.Open(1, default)) { Room = guestRoom };
            double now = 0.0;
            bool isFrozen = false;
            void Frames(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    now += FrameSeconds;
                    wire.AdvanceTo(now);
                    host.Pump(now);
                    host.Flush();
                    if (isFrozen) continue;
                    guest.Pump(now);
                    guest.Flush();
                }
            }

            Frames(SettleFrames);
            Assert.IsTrue(host.IsConnected(1));
            isFrozen = true;
            for (int i = 0; i < QueuedMessages; i++)
            {
                NetWriter w = host.BeginRoom(RoomKind);
                w.Byte(i);
                Assert.IsTrue(host.SendRoom(1, w), "링크의 줄이 받는다");
            }

            Frames(FrozenFrames);
            Assert.AreEqual(QueuedMessages - ReliableWindow, host.PendingReliable, "창만큼만 전송에 넘어갔다");
            Assert.Greater(host.Stats.ReliableRetries, 0);
            Assert.IsEmpty(guestRoom.Messages);

            isFrozen = false;
            for (int i = 0; i < WakeFrames && guestRoom.Messages.Count < QueuedMessages; i++)
            {
                Frames(1);
            }

            Assert.AreEqual(QueuedMessages, guestRoom.Messages.Count, "깨어난 뒤 모두 닿는다");
            for (int i = 0; i < QueuedMessages; i++)
            {
                CollectionAssert.AreEqual(new[] { 0, RoomKind, i }, guestRoom.Messages[i], "넣은 차례대로 닿는다");
            }

            Assert.AreEqual(0, host.PendingReliable);
            Assert.AreEqual(0, host.Stats.ReliableDropped + host.Stats.ReliableOverflowed);
            Assert.IsEmpty(hostRoom.Left, "그동안 전송도 링크도 손님을 끊지 않았다");
            host.Close();
            guest.Close();
        }

        [Test]
        public void SteadyState_SessionsOverTheTransport_AllocateNothing()
        {
            // 받기, 입력 찍기, 되감아 다시 돌기, 묶음 보내기에 드라이버의 갱신과 밀어내기까지 (불변식 10 을 진짜 전송 위에서)
            BedOptions o = Beds.Toy(5, 2, 8, 1);
            o.Factory = _ => new ToySimFactory { Goal = 1000000, LimitTicks = 100000 };
            var sim = new TransportLinkSim { DelayMs = 5, JitterMs = 2, DropPercent = 3, Seed = 5u };
            var room = new LeanRoom(o, Wire(sim, LeanScale));
            room.Update(WarmUpdates * 2);
            long before = Rollbacks(room);

            TestDelegate run = () => room.Update(MeasuredUpdates * 2);

            Assert.That(run, Is.Not.AllocatingGCMemory());
            Assert.IsTrue(room.IsEveryoneRunning, "재는 동안 턴이 끝났다: 꾸준한 상태를 재지 못했다");
            Assert.Greater(Rollbacks(room) - before, 20, "재는 동안 되감기가 거의 없었다");
        }

        private static long Rollbacks(LeanRoom room)
        {
            long sum = 0;
            foreach (RollbackSession s in room.Sessions)
            {
                sum += s.Stats.Rollbacks;
            }

            return sum;
        }
    }
}
