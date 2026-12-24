using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 턴 장벽과 규약의 방어 (M2 §3.1, 검토 1.6): 차림을 주고받고 프레임 0 해시를 견준 뒤에야 걷는다. 다른 턴의 메시지는 링크가 가르고 망가진 메시지는 버린다.
    /// 턴의 끝은 방장의 끝 프레임, 해시, 기록과 견준다.
    /// </summary>
    public sealed class BarrierTests
    {
        private static void AssertNobodyWalked(NetBed bed)
        {
            foreach (BedDevice d in bed.Devices)
            {
                Assert.AreEqual(SessionOutcome.SetupMismatch, d.Session.Outcome, bed.Dump());
                Assert.AreEqual(0, d.Session.Frame, "프레임 0 이 다른데 걸었다");
                Assert.AreEqual(0, d.Sink.Hashes.Count);
            }
        }

        // 아무 바이트나. 종류와 턴의 자리만 맞춰 세션까지 닿게 한다 (모양까지 맞춘 퍼즈는 FuzzTests).
        private static void Garbage(NetBed bed, FakeRandom random, byte[] bytes, int length, int turn, int from, int to)
        {
            const int Layers = 4;
            const int Kinds = 16;
            bool isReliable = random.Chance(0.5);
            bytes[0] = (byte)Wire.Head(random.Chance(0.8) ? Wire.MatchLayer : random.Below(Layers), random.Below(Kinds));
            bytes[isReliable ? 1 : 1 + PeerClock.HeaderBytes] = (byte)turn;
            Forged.Send(bed, from, to, isReliable ? NetDelivery.Reliable : NetDelivery.Unreliable, new System.ReadOnlySpan<byte>(bytes, 0, length));
        }

        [Test]
        public void FrameZeroHashDiffers_TheTurnIsFolded_BeforeAnyoneWalks()
        {
            BedOptions o = Beds.Toy(201, 3);
            o.Factory = i => new ToySimFactory { Salt = i == 2 ? 9u : 0u };

            var bed = new NetBed(o);
            bed.Run();

            AssertNobodyWalked(bed);
            Assert.AreEqual(2, bed.Host.Session.Desync.Peer);
            Assert.AreEqual(0, bed.Host.Session.Desync.Frame);
            Assert.AreNotEqual(bed.Host.Session.Desync.Mine, bed.Host.Session.Desync.Theirs);
        }

        [Test]
        public void GuestCannotBuildTheTurn_TheTurnIsFolded()
        {
            // 손님의 데이터에 그 코스가 없다 (다른 빌드)
            BedOptions o = Beds.Toy(202, 2);
            o.Factory = i => new ToySimFactory { IsBroken = i == 1 };

            var bed = new NetBed(o);
            bed.Run();

            AssertNobodyWalked(bed);
        }

        [Test]
        public void GuestOnAnotherTurn_IsLeftBehind_AndItsSeatStartsAsAi()
        {
            BedOptions o = Beds.Toy(203, 3);
            o.TurnOffsets[2] = 1;

            NetBed bed = Beds.Play(o);

            RollbackSession late = bed.Devices[2].Session;
            Assert.IsNull(late.Setup, "다른 턴의 차림을 받아들였다");
            Assert.Greater(bed.Devices[2].Link.Stats.Held, 0, "다른 턴의 차림은 링크가 들고 있을 뿐 이 세션에 닿지 않는다");
            Assert.AreEqual(SessionOutcome.HostLost, late.Outcome, bed.Dump());
            Assert.AreEqual(o.Delay, bed.Host.Session.Log.AiFrom(2), "제때 차리지 못한 자리는 처음부터 AI 다");
            Assert.AreEqual(o.Delay, bed.Devices[1].Session.Log.AiFrom(2));
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0));
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
        }

        [Test]
        public void GuestThatNeverAnswers_DoesNotHoldTheTurnForever()
        {
            BedOptions o = Beds.Toy(204, 3);
            o.At(0.0, b => b.Net.BlockBoth(1, FakeNet.Forever));

            NetBed bed = Beds.Play(o);

            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 2));
            Assert.AreEqual(SessionOutcome.HostLost, Beds.Outcome(bed, 1));
            Assert.AreEqual(o.Delay, bed.Host.Session.Log.AiFrom(1));
        }

        [Test]
        public void StartMoment_IsShared_DespiteDifferentClocksAndLateStarts()
        {
            // 기기마다 시계가 제멋대로이고 시작이 0–300 ms 어긋난다. 프레임 0 의 순간은 방장이 정해 알리고 손님이 제 시계로 옮긴다.
            BedOptions o = Beds.Toy(205, 4);
            o.Profiles[1] = new FakeDeviceProfile { Hz = 60.0, StartSkew = 0.3 };
            o.Profiles[2] = new FakeDeviceProfile { Hz = 30.0, StartSkew = 0.15 };
            o.Profiles[3] = new FakeDeviceProfile { Hz = 120.0, StartSkew = 0.01 };

            NetBed bed = Beds.Play(o);

            for (int i = 1; i < 4; i++)
            {
                BedDevice d = bed.Devices[i];
                Assert.Greater(d.ClockSamples, 100);
                Assert.LessOrEqual(d.ClockWorst, 1.0, "기기 " + i + " 의 프레임 0 이 방장과 한 프레임 넘게 어긋났다");
                Assert.AreEqual(SessionOutcome.Finished, d.Session.Outcome, bed.Dump());
            }
        }

        [Test]
        public void BundleFromAnotherTurn_IsDropped_WithoutTouchingTheLog()
        {
            BedOptions o = Beds.Toy(206, 2);
            var bed = new NetBed(o);
            bed.RunUntil(() => bed.Host.Session.Frame > 60, "프레임이 흐른다");
            int knownBefore = bed.Host.Session.Log.Known(1);

            // 손님 자리의 입력이라고 주장하는 다음 턴의 묶음: 받은 끝에 딱 이어지는 프레임이라 턴만 맞으면 적힌다
            var bytes = new byte[256];
            NetWriter w = Forged.Unreliable(bytes, MessageKind.Input, o.Turn + 1, bed.Devices[1].Clock.Local(bed.Now));
            w.Long(0L);
            w.Int(0);
            w.Byte(0);
            for (int seat = 0; seat < 2; seat++)
            {
                w.Int(knownBefore);
                w.Int(knownBefore);
                w.Byte(seat == 1 ? 1 : 0);
                if (seat == 1) w.Bytes(new byte[] { 99, 99, 3 });
            }

            int droppedBefore = bed.Host.Link.Stats.OffTurnDropped;
            Forged.Send(bed, 1, 0, NetDelivery.Unreliable, w.AsSpan());
            bed.RunUntil(() => bed.Host.Link.Stats.OffTurnDropped > droppedBefore, "방장의 링크가 다른 턴의 묶음을 센다");
            bed.Run();
            bed.Verify();

            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreNotEqual(new PackedInput(99, 99, 3), bed.Host.Session.Log.Get(1, knownBefore));
        }

        [Test]
        public void TruncatedMessages_AreCountedAndIgnored()
        {
            BedOptions o = Beds.Toy(207, 2);
            var bed = new NetBed(o);
            bed.RunUntil(() => bed.Host.Session.Frame > 60, "프레임이 흐른다");
            const int UnknownKind = 60;
            const int UnknownLayer = 3;
            MessageKind[] kinds =
            {
                MessageKind.Input, MessageKind.SeatToAi, MessageKind.TurnEnd, MessageKind.TurnResult, MessageKind.Desync, MessageKind.Ready,
                MessageKind.StartAt, MessageKind.TurnStart, MessageKind.Abort, MessageKind.HostEnd, MessageKind.Mismatch, (MessageKind)UnknownKind,
            };
            var bytes = new byte[8];
            foreach (MessageKind kind in kinds)
            {
                // 종류와 턴만 있고 몸이 없다
                NetWriter w = Forged.Reliable(bytes, kind, o.Turn);
                Forged.Send(bed, 1, 0, NetDelivery.Reliable, w.AsSpan());
                Forged.Send(bed, 0, 1, NetDelivery.Reliable, w.AsSpan());
            }

            // 턴 번호도 없는 것, 빈 것, 시각 머리가 모자란 비신뢰 묶음, 모르는 층
            Forged.Send(bed, 1, 0, NetDelivery.Reliable, new[] { (byte)Wire.Head(Wire.MatchLayer, (int)MessageKind.Input) });
            Forged.Send(bed, 1, 0, NetDelivery.Reliable, new byte[0]);
            Forged.Send(bed, 1, 0, NetDelivery.Unreliable, new[] { (byte)Wire.Head(Wire.MatchLayer, (int)MessageKind.Input), (byte)o.Turn, (byte)0 });
            Forged.Send(bed, 1, 0, NetDelivery.Reliable, new[] { (byte)Wire.Head(UnknownLayer, 1), (byte)o.Turn });
            Forged.Send(bed, 1, 0, NetDelivery.Reliable, new[] { (byte)Wire.Head(Wire.LinkLayer, UnknownKind) });
            bed.Run();
            bed.Verify();

            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
            Assert.Greater(bed.Host.Session.Stats.Broken, 2);
            Assert.Greater(bed.Devices[1].Session.Stats.Broken, 2);
            Assert.AreEqual(5, bed.Host.Link.Stats.Broken, "링크가 읽을 수 없던 것");
        }

        [Test]
        public void GarbageFromAGuest_NeverThrows_AndEverySessionEnds([Values(1u, 2u, 3u, 4u, 5u, 6u)] uint seed)
        {
            // 손님이 아무 바이트나 보낸다 (망가진 빌드, 장난). 방장은 던지지 않고, 턴은 어떤 식으로든 끝난다.
            BedOptions o = Beds.Toy(210 + seed, 3);
            var random = new FakeRandom(seed);
            var bed = new NetBed(o);
            bed.RunUntil(() => bed.Host.Session.Frame > 30, "프레임이 흐른다");
            var bytes = new byte[300];
            for (int n = 0; n < 120; n++)
            {
                int length = 2 + random.Below(120);
                for (int i = 0; i < length; i++)
                {
                    bytes[i] = (byte)random.Below(256);
                }

                Garbage(bed, random, bytes, length, o.Turn, 1, 0);
                bed.Tick();
            }

            bed.Run();

            Assert.IsTrue(bed.AllEnded, bed.Dump());
        }

        [Test]
        public void GarbageFromTheHost_NeverThrows_AndEverySessionEnds([Values(1u, 2u, 3u, 4u, 5u, 6u)] uint seed)
        {
            BedOptions o = Beds.Toy(230 + seed, 3);
            o.AllowsConflicts = true;
            var random = new FakeRandom(seed);
            var bed = new NetBed(o);
            bed.RunUntil(() => bed.Host.Session.Frame > 30, "프레임이 흐른다");
            var bytes = new byte[300];
            for (int n = 0; n < 120; n++)
            {
                int length = 2 + random.Below(120);
                for (int i = 0; i < length; i++)
                {
                    bytes[i] = (byte)random.Below(256);
                }

                Garbage(bed, random, bytes, length, o.Turn, 0, 1 + random.Below(2));
                bed.Tick();
            }

            bed.Run();

            Assert.IsTrue(bed.AllEnded, bed.Dump());
        }

        [Test]
        public void ReliableWindowFull_MessagesAreRetried_NotLost()
        {
            // 신뢰 창이 하나뿐이라 거의 모든 신뢰 메시지가 한 번은 거절된다 (Busy)
            BedOptions o = Beds.Toy(220, 3);
            o.At(2.5, b => b.Kill(2, true));
            var bed = new NetBed(o);
            bed.Net.ReliableWindow = 1;

            bed.Run();
            bed.Verify();

            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 0), bed.Dump());
            Assert.AreEqual(SessionOutcome.Finished, Beds.Outcome(bed, 1));
            Assert.AreEqual(bed.Host.Session.Log.AiFrom(2), bed.Devices[1].Session.Log.AiFrom(2));
        }

        [Test]
        public void PayloadTooSmallForTheProtocol_IsRefusedUpFront()
        {
            var net = new FakeNet(1) { MaxPayload = 100 };

            var link = new NetLink(net.AddPeer());

            Assert.Throws<System.ArgumentException>(() => new RollbackSession(link, new ToySimFactory(), new RollbackTuning(), null));
        }
    }
}
