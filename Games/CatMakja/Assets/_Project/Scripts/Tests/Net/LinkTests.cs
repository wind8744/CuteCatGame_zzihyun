using NUnit.Framework;
using CatGames.CatMakja.Net;
using CatGames.Net;
using CatGames.Net.TestSupport;

namespace CatGames.CatMakja.Tests.Net
{
    /// <summary>
    /// 링크 (M2 §3.6, S3a 리뷰 심각 2, 보통 4): 채널을 끌어오는 주인 하나. 층으로 가르고, 받을 세션이 없는 턴의 신뢰 메시지를 한도 안에서 들고,
    /// 턴 사이에도 살아 있음과 시계를 재고, 신뢰 줄을 세션과 상관없이 넣은 차례대로 보낸다.
    /// </summary>
    public sealed class LinkTests
    {
        private const int Turn = 9;
        private const int Guest = 1;

        private static byte[] Match(MessageKind kind, int turn, int body)
        {
            var bytes = new byte[8];
            NetWriter w = Forged.Reliable(bytes, kind, turn);
            w.Byte(body);
            return w.AsSpan().ToArray();
        }

        private static byte[] Timed(MessageKind kind, int turn, int body, double sentAt)
        {
            var bytes = new byte[64];
            NetWriter w = Forged.Unreliable(bytes, kind, turn, sentAt);
            w.Byte(body);
            return w.AsSpan().ToArray();
        }

        [Test]
        public void Link_RefusesAChannelThatIsNotOpen_OrWhoseNumbersAreOutOfRange()
        {
            Assert.Throws<System.ArgumentException>(() => new NetLink(new StubChannel(0, 0) { State = NetChannelState.Connecting }));
            Assert.Throws<System.ArgumentException>(() => new NetLink(new StubChannel(-1, 0)));
            Assert.Throws<System.ArgumentException>(() => new NetLink(new StubChannel(NetLimits.MaxPeers, 0)));
            Assert.Throws<System.ArgumentException>(() => new NetLink(new StubChannel(1, NetLimits.MaxPeers)));
            Assert.Throws<System.ArgumentException>(() => new NetLink(new StubChannel(0, 0) { Payload = 32 }));
            Assert.DoesNotThrow(() => new NetLink(new StubChannel(NetLimits.MaxPeers - 1, 0)));
        }

        [Test]
        public void MessageForATurnWithNoSession_IsHeld_AndHandedOverInOrder_WhenThatSessionAttaches()
        {
            var channel = new StubChannel(Guest, 0);
            var link = new NetLink(channel);
            var old = new StubMatch(Turn) { Link = link };
            link.Attach(old);

            // 앞 턴의 세션이 아직 붙어 있는데 다음 턴의 메시지 둘이 온다
            channel.Arrive(0, NetDelivery.Reliable, Match(MessageKind.TurnStart, Turn + 1, 11));
            channel.Arrive(0, NetDelivery.Reliable, Match(MessageKind.TurnResult, Turn, 5));
            channel.Arrive(0, NetDelivery.Reliable, Match(MessageKind.SeatToAi, Turn + 1, 12));
            link.Pump(1.0);

            Assert.AreEqual(1, old.Messages.Count, "앞 턴의 세션은 제 턴의 것만 받는다");
            CollectionAssert.AreEqual(new[] { 0, (int)MessageKind.TurnResult, 5 }, old.Messages[0]);
            Assert.AreEqual(2, link.Stats.Held);

            link.Detach(old);
            var next = new StubMatch(Turn + 1) { Link = link };
            link.Attach(next);
            Assert.IsEmpty(next.Messages, "넘기는 것은 다음 Pump 다 (Join 안에서 되부르지 않는다)");
            link.Pump(1.1);

            Assert.AreEqual(2, next.Messages.Count);
            CollectionAssert.AreEqual(new[] { 0, (int)MessageKind.TurnStart, 11 }, next.Messages[0]);
            CollectionAssert.AreEqual(new[] { 0, (int)MessageKind.SeatToAi, 12 }, next.Messages[1]);
            Assert.AreEqual(2, link.Stats.HeldDelivered);
        }

        [Test]
        public void HeldMessages_AreBounded_OldestGoesFirst_AndTheyExpire()
        {
            const int Capacity = 4;
            const double Hold = 5.0;
            var channel = new StubChannel(Guest, 0);
            var link = new NetLink(channel, new LinkTuning { HoldCapacity = Capacity, HoldSeconds = Hold });
            for (int i = 0; i < Capacity + 2; i++)
            {
                channel.Arrive(0, NetDelivery.Reliable, Match(MessageKind.TurnStart, Turn, i));
            }

            link.Pump(1.0);
            Assert.AreEqual(2, link.Stats.HeldEvicted, "한도를 넘으면 가장 오래된 것을 버린다");

            var match = new StubMatch(Turn) { Link = link };
            link.Attach(match);
            link.Pump(1.1);
            Assert.AreEqual(Capacity, match.Messages.Count);
            Assert.AreEqual(2, match.Messages[0][2], "남은 것은 온 차례대로다");
            Assert.AreEqual(Capacity + 1, match.Messages[Capacity - 1][2]);

            channel.Arrive(0, NetDelivery.Reliable, Match(MessageKind.TurnStart, Turn + 1, 7));
            link.Pump(2.0);
            link.Pump(2.0 + Hold + 0.1);
            Assert.AreEqual(1, link.Stats.HeldExpired, "받을 세션이 끝내 오지 않은 것은 기한에 버린다");
            link.Detach(match);
            var late = new StubMatch(Turn + 1) { Link = link };
            link.Attach(late);
            link.Pump(8.0);
            Assert.IsEmpty(late.Messages);
        }

        [Test]
        public void UnreliableForAnotherTurn_AndLateMessagesOfTheTurnJustEnded_AreDropped_NotHeld()
        {
            var channel = new StubChannel(Guest, 0);
            var link = new NetLink(channel);
            var match = new StubMatch(Turn) { Link = link };
            link.Attach(match);
            channel.Arrive(0, NetDelivery.Unreliable, Timed(MessageKind.Input, Turn + 1, 1, 5.0));
            link.Pump(1.0);
            Assert.AreEqual(1, link.Stats.OffTurnDropped, "비신뢰 묶음은 겹쳐 오니 들지 않는다");

            link.Detach(match);
            channel.Arrive(0, NetDelivery.Reliable, Match(MessageKind.SeatToAi, Turn, 2));
            link.Pump(1.1);

            Assert.AreEqual(1, link.Stats.StaleDropped, "방금 끝난 턴의 늦은 메시지는 받을 곳이 없다");
            Assert.AreEqual(0, link.Stats.Held);
            Assert.IsEmpty(match.Messages);
        }

        [Test]
        public void NextSessionAttaching_AfterThePreviousDetached_StillDropsThatTurnsLateMessages()
        {
            var channel = new StubChannel(Guest, 0);
            var link = new NetLink(channel);
            var old = new StubMatch(Turn) { Link = link };
            link.Attach(old);
            link.Detach(old);
            var next = new StubMatch(Turn + 1) { Link = link };
            link.Attach(next);

            // 앞 턴의 신뢰 메시지가 다음 세션이 붙은 뒤에 닿는다 (턴을 잇는 흔한 차례다)
            channel.Arrive(0, NetDelivery.Reliable, Match(MessageKind.SeatToAi, Turn, 2));
            channel.Arrive(0, NetDelivery.Reliable, Match(MessageKind.TurnResult, Turn + 1, 3));
            link.Pump(1.0);

            Assert.AreEqual(1, link.Stats.StaleDropped, "끝난 턴의 늦은 메시지는 버린다");
            Assert.AreEqual(0, link.Stats.Held, "든 자리를 기한까지 차지하지 않는다");
            Assert.AreEqual(1, next.Messages.Count);

            // 같은 턴을 다시 여는 세션 (넘겨받은 방장) 에게는 그 턴이 끝난 턴이 아니다
            link.Detach(next);
            var again = new StubMatch(Turn + 1) { Link = link };
            link.Attach(again);
            channel.Arrive(0, NetDelivery.Reliable, Match(MessageKind.TurnResult, Turn + 1, 4));
            link.Pump(1.1);
            Assert.AreEqual(1, again.Messages.Count);
            Assert.AreEqual(1, link.Stats.StaleDropped);
        }

        [Test]
        public void SessionEndingInsideAMessage_StopsReceivingAtOnce()
        {
            var channel = new StubChannel(Guest, 0);
            var link = new NetLink(channel);
            var match = new StubMatch(Turn) { Link = link, DetachOn = (int)MessageKind.Desync };
            link.Attach(match);
            channel.Arrive(0, NetDelivery.Reliable, Match(MessageKind.Desync, Turn, 1));
            channel.Arrive(0, NetDelivery.Reliable, Match(MessageKind.TurnResult, Turn, 2));
            channel.Arrive(0, NetDelivery.Reliable, Match(MessageKind.TurnStart, Turn + 1, 3));

            link.Pump(1.0);

            Assert.AreEqual(1, match.Messages.Count, "끝난 세션은 같은 Pump 의 뒤 메시지를 받지 않는다");
            Assert.AreEqual(1, link.Stats.StaleDropped);
            Assert.AreEqual(1, link.Stats.Held, "다음 턴의 차림은 남는다");
        }

        [Test]
        public void Guest_HearsOnlyTheHost_AndBrokenHeadsAreCounted()
        {
            const int UnknownLayer = 3;
            var channel = new StubChannel(Guest, 0);
            var link = new NetLink(channel);
            var match = new StubMatch(Turn) { Link = link };
            link.Attach(match);
            channel.Arrive(2, NetDelivery.Reliable, Match(MessageKind.Abort, Turn, 3));
            channel.Arrive(Guest, NetDelivery.Reliable, Match(MessageKind.Abort, Turn, 3));
            channel.Arrive(NetLimits.MaxPeers, NetDelivery.Reliable, Match(MessageKind.Abort, Turn, 3));
            channel.Arrive(0, NetDelivery.Reliable, new byte[0]);
            channel.Arrive(0, NetDelivery.Reliable, new[] { (byte)Wire.Head(UnknownLayer, 1), (byte)Turn });
            channel.Arrive(0, NetDelivery.Unreliable, new[] { (byte)Wire.Head(Wire.MatchLayer, 1), (byte)Turn });

            link.Pump(1.0);

            Assert.IsEmpty(match.Messages);
            Assert.AreEqual(3, link.Stats.Stray, "별 모양: 방장이 아닌 곳, 나 자신, 범위 밖의 번호");
            Assert.AreEqual(3, link.Stats.Broken, "빈 것, 모르는 층, 시각 머리가 모자란 비신뢰 묶음");
        }

        [Test]
        public void BetweenTurns_TheLinkKeepsMeasuringClocksAndLiveness()
        {
            // 세션이 하나도 없다. 링크만 프레임마다 돈다.
            var net = new FakeNet(21);
            var host = new NetLink(net.AddPeer());
            var guest = new NetLink(net.AddPeer());
            net.SetProfile(1, FakeLinkProfile.Lossy(0.04, 0.0, 0.0));
            const double GuestClock = 500.0;
            for (int frame = 0; frame < 300; frame++)
            {
                double now = frame / 60.0;
                net.AdvanceTo(now);
                host.Pump(now);
                host.Flush();
                guest.Pump(GuestClock + now);
                guest.Flush();
            }

            Assert.IsTrue(host.IsConnected(1));
            Assert.Greater(host.Stats.KeepAlives, 10);
            Assert.Less(host.Stats.KeepAlives, 30, "조용한 링크에만, 정한 틈으로 보낸다 (5 초에 20 번)");
            Assert.Greater(net.Now - host.LastHeard(1), -0.001);
            Assert.Less(net.Now - host.LastHeard(1), 0.4, "턴이 없어도 마지막으로 들은 때가 따라온다");
            Assert.GreaterOrEqual(guest.Clock(0).Samples, 8, "다음 턴의 장벽이 시계를 다시 재며 기다리지 않는다");

            // 받는 때는 프레임의 앞 (Pump) 이라 왕복에 프레임 한둘이 얹힌다
            Assert.That(guest.Clock(0).Rtt, Is.InRange(0.08, 0.08 + (2.0 / 60.0) + 0.001));
            Assert.AreEqual(-GuestClock, guest.Clock(0).Offset, 0.03);
        }

        [Test]
        public void PeerJoined_OnAReusedNumber_StartsWithAFreshClock_AndWithoutTheOldPeersMail()
        {
            var channel = new StubChannel(0, 0);
            var link = new NetLink(channel);
            channel.Arrive(NetEventKind.PeerJoined, Guest);
            channel.Arrive(Guest, NetDelivery.Unreliable, Timed(MessageKind.Probe, Turn, 0, 100.0));
            channel.Arrive(Guest, NetDelivery.Reliable, Match(MessageKind.Ready, Turn, 1));
            link.Pump(1.0);
            link.Flush();
            Assert.AreEqual(100000000L, link.Clock(Guest).TheirLatestSend);
            Assert.AreEqual(1, link.Stats.Held);

            // 창이 차서 못 보낸 말이 남아 있는 채로 그 손님이 나가고, 같은 번호로 다른 기기가 들어온다
            channel.ReliableResult = NetSendResult.Busy;
            NetWriter w = link.BeginRoom(1);
            Assert.IsTrue(link.SendRoom(Guest, w));
            link.Flush();
            Assert.AreEqual(1, link.PendingReliable);
            channel.Arrive(NetEventKind.PeerLeft, Guest, NetLeaveReason.TimedOut);
            link.Pump(2.0);
            Assert.IsFalse(link.IsConnected(Guest));
            Assert.AreEqual(0, link.PendingReliable, "나간 기기에게 갈 말은 버린다");
            channel.Arrive(NetEventKind.PeerJoined, Guest);
            link.Pump(3.0);

            Assert.IsTrue(link.IsConnected(Guest));
            Assert.AreEqual(0L, link.Clock(Guest).TheirLatestSend, "앞 기기의 시계를 물려받지 않는다");
            Assert.AreEqual(0, link.Clock(Guest).Samples);
            var match = new StubMatch(Turn) { Link = link };
            link.Attach(match);
            link.Pump(3.1);
            Assert.IsEmpty(match.Messages, "앞 기기가 보낸 메시지는 새 기기의 것이 아니다");
        }

        [Test]
        public void ReliableQueue_IsCountedPerPeer_OneStuckPeerDoesNotTakeTheOthersRoom()
        {
            // 신뢰 줄을 모든 상대가 함께 쓰면 한 상대의 창이 막힌 것만으로 다른 상대에게 갈 말까지 설 자리를 잃는다 (S7c)
            const int Capacity = 4;
            const int Other = 2;
            var channel = new StubChannel(0, 0);
            var link = new NetLink(channel, new LinkTuning { OutboxCapacity = Capacity });
            channel.Arrive(NetEventKind.PeerJoined, Guest);
            channel.Arrive(NetEventKind.PeerJoined, Other);
            link.Pump(1.0);
            channel.ReliableResult = NetSendResult.Busy;
            for (int i = 0; i < Capacity + 2; i++)
            {
                NetWriter w = link.BeginRoom(1);
                w.Byte(i);
                Assert.AreEqual(i < Capacity, link.SendRoom(Guest, w), "손님 1 의 몫은 " + Capacity + " 이다");
            }

            for (int i = 0; i < Capacity; i++)
            {
                NetWriter w = link.BeginRoom(1);
                w.Byte(i);
                Assert.IsTrue(link.SendRoom(Other, w), "다른 상대의 몫은 그대로다");
            }

            Assert.AreEqual(2, link.Stats.ReliableOverflowed);
            Assert.AreEqual(2 * Capacity, link.PendingReliable);
            link.Pump(1.1);
            Assert.IsEmpty(channel.Disconnected, "방의 말은 방이 스스로 다시 보낸다: 줄이 찼다고 끊지 않는다");
        }

        [Test]
        public void LatestOnlyRoomMessage_ReplacesTheUnsentOlderOne_AndKeepsItsPlaceBehindTheRest()
        {
            var channel = new StubChannel(0, 0);
            var link = new NetLink(channel);
            channel.Arrive(NetEventKind.PeerJoined, Guest);
            channel.Arrive(NetEventKind.PeerJoined, 2);
            link.Pump(1.0);
            channel.ReliableResult = NetSendResult.Busy;
            const int StateKind = 3;
            const int OtherKind = 4;
            for (int i = 0; i < 100; i++)
            {
                NetWriter state = link.BeginRoom(StateKind);
                state.Byte(i);
                Assert.IsTrue(link.SendRoomLatest(Guest, state));
                if (i != 50) continue;
                NetWriter other = link.BeginRoom(OtherKind);
                other.Byte(7);
                Assert.IsTrue(link.SendRoom(Guest, other));
                NetWriter theirs = link.BeginRoom(StateKind);
                theirs.Byte(9);
                Assert.IsTrue(link.SendRoomLatest(2, theirs));
            }

            Assert.AreEqual(3, link.PendingReliable, "손님 1 의 상태 하나와 다른 말 하나, 손님 2 의 상태 하나");
            Assert.AreEqual(99, link.Stats.ReliableReplaced);
            channel.ReliableResult = NetSendResult.Sent;
            channel.Outgoing.Clear();
            link.Flush();
            var sent = new System.Collections.Generic.List<int[]>();
            foreach (StubChannel.Sent s in channel.Outgoing)
            {
                if (s.Delivery == NetDelivery.Reliable) sent.Add(new[] { s.To, s.Bytes[0] & Wire.KindMask, s.Bytes[1] });
            }

            Assert.AreEqual(3, sent.Count);
            CollectionAssert.AreEqual(new[] { Guest, OtherKind, 7 }, sent[0], "먼저 넣은 다른 말이 먼저 간다");
            CollectionAssert.AreEqual(new[] { 2, StateKind, 9 }, sent[1], "다른 상대의 상태는 건드리지 않는다");
            CollectionAssert.AreEqual(new[] { Guest, StateKind, 99 }, sent[2], "가장 새 상태 하나만 간다");
        }

        [Test]
        public void MatchMessage_ThatDoesNotFitAPeersShare_CutsThatPeer_InsteadOfVanishing()
        {
            // 경기의 신뢰 메시지 (턴의 시작, 끝 기록, 자리를 넘긴다는 말) 는 하나만 빠져도 그 상대의 판이 선다.
            // 싣지 못했으면 조용히 버리고 이어 가지 않는다: 방장은 그 손님을 끊는다 (나감이 여느 나감처럼 세션과 방에 간다) (S7c).
            const int Capacity = 4;
            const int Other = 2;
            var channel = new StubChannel(0, 0);
            var link = new NetLink(channel, new LinkTuning { OutboxCapacity = Capacity });
            channel.Arrive(NetEventKind.PeerJoined, Guest);
            channel.Arrive(NetEventKind.PeerJoined, Other);
            link.Pump(1.0);
            channel.ReliableResult = NetSendResult.Busy;
            for (int i = 0; i < Capacity; i++) Assert.IsTrue(link.SendMatch(Guest, link.BeginMatch((int)MessageKind.TurnStart, Turn)));
            link.Flush();
            link.Pump(1.1);
            Assert.IsEmpty(channel.Disconnected, "몫 안에서는 기다린다");

            Assert.IsFalse(link.SendMatch(Guest, link.BeginMatch((int)MessageKind.TurnStart, Turn)), "몫이 찼다");
            Assert.IsTrue(link.SendMatch(Other, link.BeginMatch((int)MessageKind.TurnStart, Turn)));
            link.Pump(1.2);

            CollectionAssert.AreEqual(new[] { Guest }, channel.Disconnected);
            Assert.AreEqual(1, link.Stats.Clogged);
            Assert.IsFalse(link.HasPendingFor(Guest), "끊은 상대에게 가려던 것은 버린다");
            Assert.IsTrue(link.HasPendingFor(Other));
        }

        [Test]
        public void MatchMessage_ThatCannotBeQueuedForAnyReason_CutsThatPeer()
        {
            // 빠지면 안 되는 말을 싣지 못한 까닭이 그 상대의 몫이 아니어도 (줄 전체가 찼다: 버퍼가 손님 수보다 적게 잡혔다) 같다 (S7d):
            // 예전에는 그 상대의 몫이 찼을 때만 끊어, 이 길에서는 말이 조용히 사라지고 그 상대의 판이 영영 섰다.
            const int Capacity = 4;
            const int Other = 2;
            var channel = new StubChannel(0, 0);
            var link = new NetLink(channel, new LinkTuning { OutboxCapacity = Capacity, OutboxPeers = 1 });
            channel.Arrive(NetEventKind.PeerJoined, Guest);
            channel.Arrive(NetEventKind.PeerJoined, Other);
            link.Pump(1.0);
            channel.ReliableResult = NetSendResult.Busy;
            for (int i = 0; i < Capacity - 1; i++) Assert.IsTrue(link.SendRoom(Guest, link.BeginRoom(1)));
            Assert.IsTrue(link.SendMatch(Other, link.BeginMatch((int)MessageKind.TurnStart, Turn)));
            link.Flush();
            link.Pump(1.1);
            Assert.IsEmpty(channel.Disconnected);

            Assert.IsFalse(link.SendMatch(Other, link.BeginMatch((int)MessageKind.TurnResult, Turn)), "줄 전체가 찼다 (그 상대의 몫은 남았다)");
            link.Pump(1.2);

            CollectionAssert.AreEqual(new[] { Other }, channel.Disconnected, "싣지 못한 말의 상대를 끊는다");
            Assert.AreEqual(1, link.Stats.Clogged);
            Assert.IsFalse(link.HasPendingFor(Other));
            Assert.IsTrue(link.HasPendingFor(Guest), "다른 상대의 것은 그대로다");
        }

        [Test]
        public void MatchMessages_FromADeviceOutsideTheRoom_AreNeitherHeardNorHeld()
        {
            // 방에 받지 않은 기기 (인사 전, 거절한 뒤) 도 방장의 채널에 잠깐 이어져 있다. 그 기기가 보낸 경기의 말은 세션에 넘기지 않고 들고 있지도 않는다 (S7d):
            // 예전에는 다음 턴의 것인 양 보낸 말이 든 자리 (HoldCapacity) 를 채워 방 사람의 말을 밀어냈다.
            const int Outsider = 2;
            const int Capacity = 4;
            var channel = new StubChannel(0, 0);
            var link = new NetLink(channel, new LinkTuning { HoldCapacity = Capacity });
            link.Room = new BedRoom { Outsiders = 1 << Outsider };
            channel.Arrive(NetEventKind.PeerJoined, Guest);
            channel.Arrive(NetEventKind.PeerJoined, Outsider);
            var match = new StubMatch(Turn) { Link = link };
            link.Attach(match);
            link.Pump(1.0);

            channel.Arrive(Guest, NetDelivery.Reliable, Match(MessageKind.Ready, Turn + 1, 7));
            for (int i = 0; i < Capacity * 2; i++) channel.Arrive(Outsider, NetDelivery.Reliable, Match(MessageKind.Ready, Turn + 1, 100 + i));
            channel.Arrive(Outsider, NetDelivery.Reliable, Match(MessageKind.Leave, Turn, 9));
            channel.Arrive(Outsider, NetDelivery.Unreliable, Timed(MessageKind.Input, Turn, 9, 0.9));
            link.Pump(1.1);

            Assert.IsEmpty(match.Messages, "방 밖의 기기가 보낸 이 턴의 말을 세션에 넘겼다");
            Assert.AreEqual(1, link.Stats.Held, "방 사람의 말만 든다");
            Assert.AreEqual(0, link.Stats.HeldEvicted, "방 밖의 기기가 방 사람의 말을 밀어냈다");
            Assert.AreEqual((Capacity * 2) + 2, link.Stats.Stray);

            var next = new StubMatch(Turn + 1) { Link = link };
            link.Attach(next);
            link.Pump(1.2);
            Assert.AreEqual(1, next.Messages.Count);
            CollectionAssert.AreEqual(new[] { Guest, (int)MessageKind.Ready, 7 }, next.Messages[0]);
        }

        [Test]
        public void MatchMessage_ThatDoesNotFitOnAGuest_CountsTheHostAsLost()
        {
            // 손님에게는 방장뿐이다: 방장이 내 말을 오래 받지 못하면 세션은 방장을 잃은 것으로 보고 (혼자 끝낸다), 방은 IsClogged 를 보고 닫는다
            const int Capacity = 3;
            const int HostId = 0;
            var channel = new StubChannel(Guest, HostId);
            var link = new NetLink(channel, new LinkTuning { OutboxCapacity = Capacity });
            var match = new StubMatch(Turn) { Link = link };
            link.Attach(match);
            link.Pump(1.0);
            channel.ReliableResult = NetSendResult.Busy;
            for (int i = 0; i < Capacity; i++) Assert.IsTrue(link.SendMatch(HostId, link.BeginMatch((int)MessageKind.Ready, Turn)));
            Assert.IsFalse(link.IsClogged(HostId));
            Assert.IsFalse(link.SendMatch(HostId, link.BeginMatch((int)MessageKind.Ready, Turn)));
            link.Pump(1.1);
            link.Pump(1.2);

            Assert.IsTrue(link.IsClogged(HostId));
            CollectionAssert.AreEqual(new[] { HostId }, match.Left, "한 번만 알린다");
            Assert.IsEmpty(channel.Disconnected, "손님은 끊지 못한다");
        }

        [Test]
        public void ReliableQueue_KeepsOrderThroughBusy_AndCountsWhatItCannotSend_InsteadOfThrowing()
        {
            const int Capacity = 5;
            var channel = new StubChannel(0, 0);
            var link = new NetLink(channel, new LinkTuning { OutboxCapacity = Capacity });
            channel.Arrive(NetEventKind.PeerJoined, Guest);
            link.Pump(1.0);
            channel.ReliableResult = NetSendResult.Busy;
            int accepted = 0;
            for (int i = 0; i < Capacity + 3; i++)
            {
                NetWriter w = link.BeginRoom(1);
                w.Byte(i);
                if (link.SendRoom(Guest, w)) accepted++;
            }

            link.Flush();
            Assert.AreEqual(Capacity, accepted);
            Assert.AreEqual(3, link.Stats.ReliableOverflowed, "줄이 차면 받지 않고 센다 (던지지 않는다)");
            Assert.AreEqual(1, link.Stats.ReliableRetries);
            Assert.AreEqual(Capacity, link.PendingReliable);

            channel.ReliableResult = NetSendResult.Sent;
            link.Flush();
            Assert.AreEqual(0, link.PendingReliable);
            int at = 0;
            foreach (StubChannel.Sent sent in channel.Outgoing)
            {
                if (sent.Delivery != NetDelivery.Reliable) continue;
                Assert.AreEqual(at++, sent.Bytes[1], "넣은 차례대로 간다");
            }

            Assert.AreEqual(Capacity, at);

            channel.ReliableResult = NetSendResult.NotConnected;
            Assert.IsTrue(link.SendRoom(Guest, link.BeginRoom(2)));
            link.Flush();
            Assert.AreEqual(1, link.Stats.ReliableDropped, "다시 보내도 소용없는 것은 세고 버린다");
            Assert.AreEqual(0, link.PendingReliable);
        }

        [Test]
        public void EndedSession_LastWordsStillGo_AheadOfTheNextTurns()
        {
            // 앞 턴의 세션이 끝나며 남긴 말 (끝 기록) 이 창에 막혀 있다. 다음 턴의 세션이 붙어 제 말을 넣어도 앞 턴의 말이 먼저 간다.
            var channel = new StubChannel(0, 0);
            var link = new NetLink(channel);
            channel.Arrive(NetEventKind.PeerJoined, Guest);
            link.Pump(1.0);
            channel.ReliableResult = NetSendResult.Busy;
            var old = new StubMatch(Turn) { Link = link };
            link.Attach(old);
            NetWriter last = link.BeginMatch((int)MessageKind.TurnResult, Turn);
            Assert.IsTrue(link.SendMatch(Guest, last));
            link.Detach(old);
            link.Flush();
            link.Attach(new StubMatch(Turn + 1) { Link = link });
            NetWriter first = link.BeginMatch((int)MessageKind.TurnStart, Turn + 1);
            Assert.IsTrue(link.SendMatch(Guest, first));

            channel.ReliableResult = NetSendResult.Sent;
            link.Flush();

            var reliable = channel.Outgoing.FindAll(s => s.Delivery == NetDelivery.Reliable);
            Assert.AreEqual(2, reliable.Count);
            Assert.AreEqual(Turn, reliable[0].Bytes[1]);
            Assert.AreEqual(Turn + 1, reliable[1].Bytes[1]);
        }

        [Test]
        public void Close_PushesTheQueueOnce_FlushesTheChannel_ThenCloses()
        {
            var channel = new StubChannel(Guest, 0);
            var link = new NetLink(channel);
            Assert.IsTrue(link.SendRoom(0, link.BeginRoom(3)));

            link.Close();

            Assert.IsTrue(channel.IsClosed);
            Assert.AreEqual(1, channel.Outgoing.Count, "닫기 전에 줄에 있던 말을 넘긴다");
            Assert.AreEqual(1, channel.Flushes);
            Assert.IsFalse(link.SendRoom(0, link.BeginRoom(3)), "닫은 뒤에는 받지 않는다");
            Assert.DoesNotThrow(() => link.Pump(2.0));
            Assert.DoesNotThrow(link.Flush);
        }

        [Test]
        public void OneFrame_PumpThenFlush_AnswersInTheSameFrame_SoAHopAddsNoFrame()
        {
            // 지연 없는 링크, 같은 순간에 도는 세 기기. 손님 1 의 말이 방장을 거쳐 손님 2 에 닿는 데 방장의 프레임이 하나도 더 들지 않는다:
            // 방장이 프레임의 앞에서 받고 (Pump) 같은 프레임의 뒤에서 내보낸다 (Flush).
            var net = new FakeNet(31);
            var host = new NetLink(net.AddPeer());
            var a = new NetLink(net.AddPeer());
            var b = new NetLink(net.AddPeer());
            var relay = new Relay(host);
            var heard = new BedRoom();
            host.Room = relay;
            b.Room = heard;
            host.Pump(0.0);
            host.Flush();
            net.AdvanceTo(1.0);

            // 프레임 하나: 손님 1 → 방장 → 손님 2 의 차례로 돈다
            a.Pump(1.0);
            NetWriter w = a.BeginRoom(4);
            w.Byte(77);
            a.SendRoom(0, w);
            a.Flush();
            host.Pump(1.0);
            host.Flush();
            b.Pump(1.0);
            b.Flush();

            Assert.AreEqual(1, heard.Messages.Count, "같은 프레임 안에 두 홉을 건넌다");
            CollectionAssert.AreEqual(new[] { 0, 4, 77 }, heard.Messages[0]);
            Assert.AreEqual(2, net.Pumps(0), "방장은 프레임마다 한 번씩만 끌어오고 밀어낸다");
            Assert.AreEqual(2, net.Flushes(0));
        }

        // 방장의 방인 셈: 손님 1 의 말을 손님 2 에게 그대로 넘긴다
        private sealed class Relay : IRoomListener
        {
            private readonly NetLink _link;

            public Relay(NetLink link)
            {
                _link = link;
            }

            public bool IsMember(int peer)
            {
                return true;
            }

            public void OnRoomMessage(int from, int kind, ref NetReader r)
            {
                NetWriter w = _link.BeginRoom(kind);
                w.Byte(r.Byte());
                _link.SendRoom(2, w);
            }

            public void OnPeerJoined(int peer)
            {
            }

            public void OnPeerLeft(int peer, NetLeaveReason reason)
            {
            }
        }
    }
}
