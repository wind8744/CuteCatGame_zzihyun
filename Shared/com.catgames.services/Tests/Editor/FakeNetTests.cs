using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using CatGames.Net;
using CatGames.Net.TestSupport;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.Services.Editor.Tests
{
    /// <summary>
    /// 가짜 채널이 진짜 전송의 사정을 약속대로 흉내 내는지 본다: 별 모양, 지연, 손실, 중복, 순서 바뀜, 방향마다의 끊김, 신뢰 창, 알려진 죽음과 조용한 죽음.
    /// 세션의 시험이 이 약속에 기댄다. 진짜 전송처럼 주인이 돌려야 움직인다: Pump 뒤에야 받고 Flush 때 떠난다 (INetChannel 의 계약).
    /// </summary>
    public sealed class FakeNetTests
    {
        private readonly byte[] _buffer = new byte[2048];

        private static byte[] Message(int value)
        {
            return new[] { (byte)value, (byte)(value >> 8) };
        }

        // 보내고 곧바로 밀어낸다 (주인이 프레임의 끝에서 하는 일)
        private static NetSendResult Send(FakeNetChannel channel, int to, NetDelivery delivery, byte[] payload)
        {
            NetSendResult result = channel.Send(to, delivery, payload);
            channel.Flush();
            return result;
        }

        // 끌어온 뒤에 받는다 (주인이 프레임의 앞에서 하는 일)
        private List<int> Drain(FakeNetChannel channel, NetEventKind kind = NetEventKind.Data)
        {
            var got = new List<int>();
            channel.Pump();
            while (channel.Poll(_buffer, out NetEvent e))
            {
                if (e.Kind != kind) continue;
                got.Add(kind == NetEventKind.Data ? _buffer[0] | (_buffer[1] << 8) : e.Peer);
            }

            return got;
        }

        // 끌어온 것을 차례대로 적는다: "Data <보낸 쪽>:<값>", "PeerLeft <번호> <까닭>", "PeerJoined <번호>"
        private List<string> Hear(FakeNetChannel channel)
        {
            var heard = new List<string>();
            channel.Pump();
            while (channel.Poll(_buffer, out NetEvent e))
            {
                if (e.Kind == NetEventKind.Data) heard.Add("Data " + e.Peer + ":" + (_buffer[0] | (_buffer[1] << 8)));
                else if (e.Kind == NetEventKind.PeerLeft) heard.Add("PeerLeft " + e.Peer + " " + e.Reason);
                else heard.Add(e.Kind + " " + e.Peer);
            }

            return heard;
        }

        [Test]
        public void Peers_AreAStar_HostIsZero_AndEveryoneHearsOfJoins()
        {
            var net = new FakeNet(1);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel a = net.AddPeer();
            FakeNetChannel b = net.AddPeer();

            Assert.IsTrue(host.IsHost);
            Assert.IsFalse(a.IsHost);
            Assert.AreEqual(0, a.HostId);
            Assert.AreEqual(2, b.LocalId);
            CollectionAssert.AreEqual(new[] { 1, 2 }, Drain(host, NetEventKind.PeerJoined));
            CollectionAssert.AreEqual(new[] { 0 }, Drain(a, NetEventKind.PeerJoined));
            Assert.AreEqual(NetSendResult.NotAllowed, Send(a, 2, NetDelivery.Reliable, Message(1)), "손님끼리는 닿지 않는다");
            Assert.AreEqual(NetSendResult.NotConnected, Send(a, 1, NetDelivery.Reliable, Message(1)), "자기에게");
            Assert.AreEqual(NetSendResult.NotConnected, Send(a, 7, NetDelivery.Reliable, Message(1)), "없는 자리");
        }

        [Test]
        public void Message_ArrivesAfterTheDelay_NotBefore()
        {
            var net = new FakeNet(2);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.05, UpDelay = 0.1, DownDelay = 0.02 });
            Drain(host, NetEventKind.PeerJoined);
            Drain(guest, NetEventKind.PeerJoined);

            Send(host, 1, NetDelivery.Unreliable, Message(11));
            Send(guest, 0, NetDelivery.Unreliable, Message(22));

            net.AdvanceTo(0.069);
            Assert.IsEmpty(Drain(guest), "내려가는 길은 DownDelay 만큼 더 걸린다");
            net.AdvanceTo(0.071);
            CollectionAssert.AreEqual(new[] { 11 }, Drain(guest));
            net.AdvanceTo(0.149);
            Assert.IsEmpty(Drain(host), "올라가는 길은 UpDelay 만큼 더 걸린다");
            net.AdvanceTo(0.151);
            CollectionAssert.AreEqual(new[] { 22 }, Drain(host));
        }

        [Test]
        public void Unreliable_LosesDuplicatesAndReorders_AsTheProfileSays()
        {
            var net = new FakeNet(3);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.02, Jitter = 0.02, Loss = 0.2, Duplicate = 0.2, Reorder = 0.2, ReorderDelay = 0.05 });
            const int Count = 2000;
            var got = new List<int>();
            for (int i = 0; i < Count; i++)
            {
                net.AdvanceTo(i * 0.01);
                Send(host, 1, NetDelivery.Unreliable, Message(i));
                got.AddRange(Drain(guest));
            }

            net.AdvanceTo(Count * 0.01 + 1.0);
            got.AddRange(Drain(guest));
            var seen = new HashSet<int>(got);
            int outOfOrder = 0;
            for (int i = 1; i < got.Count; i++)
            {
                if (got[i] < got[i - 1]) outOfOrder++;
            }

            Assert.AreEqual(Count, net.SentUnreliable);
            Assert.That(net.Lost, Is.InRange(Count * 0.15, Count * 0.25), "손실 20 %");
            Assert.AreEqual(Count - net.Lost, seen.Count, "잃지 않은 것은 모두 닿는다");
            Assert.AreEqual(got.Count - seen.Count, net.Duplicated, "두 번 온 것");
            Assert.Greater(net.Duplicated, Count / 20);
            Assert.Greater(outOfOrder, Count / 20, "순서가 바뀌어 닿는다");
        }

        [Test]
        public void Reliable_ArrivesOnceAndInOrder_HoweverBadTheLink()
        {
            var net = new FakeNet(4);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.03, Jitter = 0.05, Loss = 0.4, Duplicate = 0.3, Reorder = 0.3, ReorderDelay = 0.05, Resend = 0.1 });
            const int Count = 300;
            var got = new List<int>();
            int sent = 0;
            for (int step = 0; sent < Count && step < 100000; step++)
            {
                net.AdvanceTo(step * 0.005);
                if (Send(guest, 0, NetDelivery.Reliable, Message(sent)) == NetSendResult.Sent) sent++;
                got.AddRange(Drain(host));
            }

            net.AdvanceTo(net.Now + 30.0);
            got.AddRange(Drain(host));

            Assert.AreEqual(Count, sent);
            Assert.AreEqual(Count, got.Count);
            for (int i = 0; i < Count; i++)
            {
                Assert.AreEqual(i, got[i]);
            }
        }

        [Test]
        public void TotalLoss_UnreliableNeverArrives_ReliableArrivesLate()
        {
            var net = new FakeNet(11);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            Drain(guest, NetEventKind.PeerJoined);
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.01, Loss = 1.0, Resend = 0.05 });

            for (int i = 0; i < 20; i++) Send(host, 1, NetDelivery.Unreliable, Message(i));
            Send(host, 1, NetDelivery.Reliable, Message(99));

            net.AdvanceTo(0.01 + (FakeNet.MaxResends * 0.05) - 0.001);
            CollectionAssert.IsEmpty(Drain(guest));
            net.AdvanceTo(0.01 + (FakeNet.MaxResends * 0.05) + 0.001);
            CollectionAssert.AreEqual(new[] { 99 }, Drain(guest), "신뢰 묶음만, 다시 보낸 만큼 늦게");
        }

        [Test]
        public void ReliableWindow_Full_SaysBusy_UntilSomethingIsDelivered()
        {
            var net = new FakeNet(5) { ReliableWindow = 2 };
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.1 });

            Assert.AreEqual(NetSendResult.Sent, Send(host, 1, NetDelivery.Reliable, Message(1)));
            Assert.AreEqual(NetSendResult.Sent, Send(host, 1, NetDelivery.Reliable, Message(2)));
            Assert.AreEqual(NetSendResult.Busy, Send(host, 1, NetDelivery.Reliable, Message(3)));
            Assert.AreEqual(NetSendResult.Sent, Send(host, 1, NetDelivery.Unreliable, Message(4)), "비신뢰 채널은 창과 상관없다");
            net.AdvanceTo(0.2);
            CollectionAssert.AreEquivalent(new[] { 1, 2, 4 }, Drain(guest));
            Assert.AreEqual(NetSendResult.Sent, Send(host, 1, NetDelivery.Reliable, Message(3)));
        }

        [Test]
        public void TooLargePayload_IsRefused()
        {
            var net = new FakeNet(6) { MaxPayload = 100 };
            FakeNetChannel host = net.AddPeer();
            net.AddPeer();

            Assert.AreEqual(100, host.MaxPayload(NetDelivery.Unreliable));
            Assert.AreEqual(NetSendResult.Sent, Send(host, 1, NetDelivery.Unreliable, new byte[100]));
            Assert.AreEqual(NetSendResult.TooLarge, Send(host, 1, NetDelivery.Unreliable, new byte[101]));
        }

        [Test]
        public void Block_CutsOneDirection_UnreliableIsLost_ReliableArrivesAfter()
        {
            var net = new FakeNet(7);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.01, Resend = 0.1 });
            net.Block(1, 0, 1.0);

            Send(guest, 0, NetDelivery.Unreliable, Message(1));
            Send(guest, 0, NetDelivery.Reliable, Message(2));
            Send(host, 1, NetDelivery.Unreliable, Message(3));
            net.AdvanceTo(0.5);

            Assert.IsEmpty(Drain(host), "끊긴 방향");
            CollectionAssert.AreEqual(new[] { 3 }, Drain(guest), "반대 방향은 그대로다");
            net.AdvanceTo(1.2);
            CollectionAssert.AreEqual(new[] { 2 }, Drain(host), "신뢰 묶음만 풀린 뒤에 닿는다");
            Send(guest, 0, NetDelivery.Unreliable, Message(4));
            net.AdvanceTo(1.3);
            CollectionAssert.AreEqual(new[] { 4 }, Drain(host));
        }

        [Test]
        public void KilledPeer_Notified_OthersHearPeerLeft_AndSendsAreRefused()
        {
            var net = new FakeNet(8);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel a = net.AddPeer();
            FakeNetChannel b = net.AddPeer();
            Drain(host, NetEventKind.PeerJoined);

            net.Kill(1, true);

            CollectionAssert.AreEqual(new[] { 1 }, Drain(host, NetEventKind.PeerLeft));
            Assert.IsEmpty(Drain(b, NetEventKind.PeerLeft), "손님은 다른 손님의 일을 전송에서 듣지 않는다");
            Assert.AreEqual(NetSendResult.NotConnected, Send(host, 1, NetDelivery.Reliable, Message(1)));
            Assert.AreEqual(NetSendResult.NotConnected, Send(a, 0, NetDelivery.Reliable, Message(1)), "죽은 자리는 보내지 못한다");
            a.Pump();
            Assert.IsFalse(a.Poll(_buffer, out NetEvent _), "죽은 자리는 받지 못한다");
        }

        [Test]
        public void KilledPeer_Silently_NobodyIsTold_AndSendsVanish()
        {
            var net = new FakeNet(9);
            FakeNetChannel host = net.AddPeer();
            net.AddPeer();
            Drain(host, NetEventKind.PeerJoined);

            net.Kill(1, false);
            NetSendResult result = Send(host, 1, NetDelivery.Reliable, Message(1));
            net.AdvanceTo(10.0);

            Assert.AreEqual(NetSendResult.Sent, result, "전송은 아직 모른다");
            host.Pump();
            Assert.IsFalse(host.Poll(_buffer, out NetEvent _), "아무 소식도 없다: 게임 규약이 자기 시계로 알아채야 한다");
        }

        [Test]
        public void HostKilled_EveryGuestHearsPeerLeft()
        {
            var net = new FakeNet(10);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel a = net.AddPeer();
            FakeNetChannel b = net.AddPeer();
            Drain(a, NetEventKind.PeerJoined);
            Drain(b, NetEventKind.PeerJoined);

            host.Close();

            CollectionAssert.AreEqual(new[] { 0 }, Drain(a, NetEventKind.PeerLeft));
            CollectionAssert.AreEqual(new[] { 0 }, Drain(b, NetEventKind.PeerLeft));
        }

        [Test]
        public void Poll_SeesOnlyWhatArrivedByTheLastPump()
        {
            var net = new FakeNet(12);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            Drain(guest, NetEventKind.PeerJoined);
            Send(host, 1, NetDelivery.Unreliable, Message(5));

            Assert.IsFalse(guest.Poll(_buffer, out NetEvent _), "끌어오지 않으면 닿은 것도 보이지 않는다");
            Assert.AreEqual(1, net.Pumps(1));
            guest.Pump();
            Assert.IsTrue(guest.Poll(_buffer, out NetEvent e));
            Assert.AreEqual(NetEventKind.Data, e.Kind);
            Assert.AreEqual(2, net.Pumps(1));
        }

        [Test]
        public void Send_LeavesAtFlush_AndWhatWaitedArrivesThatMuchLater()
        {
            var net = new FakeNet(13);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.05 });
            Drain(guest, NetEventKind.PeerJoined);

            host.Send(1, NetDelivery.Reliable, Message(1));
            host.Send(1, NetDelivery.Unreliable, Message(2));
            net.AdvanceTo(1.0);
            Assert.IsEmpty(Drain(guest), "밀어내지 않은 것은 떠나지 않았다");

            // 한 프레임 (1/60 초) 뒤에야 밀어냈다: 홉 하나에 한 프레임이 는 것이다
            net.AdvanceTo(1.0);
            host.Flush();
            net.AdvanceTo(1.049);
            Assert.IsEmpty(Drain(guest), "Send 한 때가 아니라 Flush 한 때부터 지연을 센다");
            net.AdvanceTo(1.051);
            CollectionAssert.AreEquivalent(new[] { 1, 2 }, Drain(guest));
            Assert.AreEqual(1, net.Flushes(0));
        }

        [Test]
        public void Reliable_KeepsItsOrder_WhenOnlySomeWereFlushedLate()
        {
            var net = new FakeNet(14);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.05 });
            Drain(guest, NetEventKind.PeerJoined);

            host.Send(1, NetDelivery.Reliable, Message(1));
            net.AdvanceTo(0.5);
            host.Send(1, NetDelivery.Reliable, Message(2));
            host.Flush();
            Send(host, 1, NetDelivery.Reliable, Message(3));
            net.AdvanceTo(2.0);

            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, Drain(guest));
        }

        [Test]
        public void PeerLeft_SaysWhy_ClosedOrTimedOut()
        {
            var net = new FakeNet(15);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel a = net.AddPeer();
            net.AddPeer();
            Drain(host, NetEventKind.PeerJoined);
            Assert.AreEqual(NetChannelState.Open, a.State);

            a.Close();
            net.Kill(2, true);

            Assert.AreEqual(NetChannelState.Closed, a.State);
            host.Pump();
            Assert.IsTrue(host.Poll(_buffer, out NetEvent first));
            Assert.IsTrue(host.Poll(_buffer, out NetEvent second));
            Assert.AreEqual(NetEventKind.PeerLeft, first.Kind);
            Assert.AreEqual(1, first.Peer);
            Assert.AreEqual(NetLeaveReason.Closed, first.Reason, "스스로 닫았다");
            Assert.AreEqual(2, second.Peer);
            Assert.AreEqual(NetLeaveReason.TimedOut, second.Reason, "전송이 끊김을 알아챘다");
        }

        [Test]
        public void Close_DropsWhatWasNotFlushed_AndDeliversWhatWas()
        {
            var net = new FakeNet(16);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.05 });
            Drain(host, NetEventKind.PeerJoined);

            Send(guest, 0, NetDelivery.Reliable, Message(1));
            guest.Send(0, NetDelivery.Reliable, Message(2));
            guest.Close();
            net.AdvanceTo(1.0);

            CollectionAssert.AreEqual(new[] { 1 }, Drain(host), "밀어내지 않고 닫으면 남은 말은 가지 않는다");
        }

        [Test]
        public void Disconnect_ByTheHost_HostHearsPeerLeftClosed_AndSendsToThatPeerAreRefused()
        {
            var net = new FakeNet(17);
            FakeNetChannel host = net.AddPeer();
            net.AddPeer();
            FakeNetChannel b = net.AddPeer();
            Drain(host, NetEventKind.PeerJoined);
            Drain(b, NetEventKind.PeerJoined);

            host.Disconnect(1);

            Assert.AreEqual(NetSendResult.NotConnected, Send(host, 1, NetDelivery.Reliable, Message(1)), "끊은 순간부터 그 번호로는 보내지 못한다");
            Assert.AreEqual(NetSendResult.NotConnected, Send(host, 1, NetDelivery.Unreliable, Message(1)));
            CollectionAssert.AreEqual(new[] { "PeerLeft 1 Closed" }, Hear(host), "채널이 방장의 줄에 나감을 스스로 넣는다");
            Assert.AreEqual(NetChannelState.Open, host.State);

            // 남은 손님은 그대로다
            Assert.AreEqual(NetChannelState.Open, b.State);
            Assert.IsEmpty(Hear(b), "손님은 다른 손님의 일을 전송에서 듣지 않는다");
            Assert.AreEqual(NetSendResult.Sent, Send(host, 2, NetDelivery.Reliable, Message(7)));
            Assert.AreEqual(NetSendResult.Sent, Send(b, 0, NetDelivery.Reliable, Message(8)));
            CollectionAssert.AreEqual(new[] { "Data 0:7" }, Hear(b));
            CollectionAssert.AreEqual(new[] { "Data 2:8" }, Hear(host));
        }

        [Test]
        public void Disconnect_KickedPeer_HearsHostClosedAfterTheLinkDelay_AndIsClosedFromThen()
        {
            var net = new FakeNet(18);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.05, DownDelay = 0.02 });
            Drain(host, NetEventKind.PeerJoined);
            Drain(guest, NetEventKind.PeerJoined);

            host.Disconnect(1);

            net.AdvanceTo(0.069);
            Assert.IsEmpty(Hear(guest), "끊는다는 알림은 링크의 지연만큼 뒤에 닿는다");
            Assert.AreEqual(NetChannelState.Open, guest.State, "끊긴 쪽은 아직 모른다");
            Assert.AreEqual(NetSendResult.Sent, Send(guest, 0, NetDelivery.Reliable, Message(5)), "모르고 보낸다");
            Assert.AreEqual(NetSendResult.Sent, Send(guest, 0, NetDelivery.Unreliable, Message(6)));
            Assert.AreEqual(2, net.Lost, "그 말은 아무 데도 닿지 않는다");

            net.AdvanceTo(0.071);
            CollectionAssert.AreEqual(new[] { "PeerLeft 0 Closed" }, Hear(guest), "방장이 닫은 때와 같은 모습이다");
            Assert.AreEqual(NetChannelState.Closed, guest.State, "알림을 끌어온 때부터 그 자리는 닫혔다");
            Assert.AreEqual(NetSendResult.NotConnected, Send(guest, 0, NetDelivery.Reliable, Message(7)));
            Assert.IsEmpty(Hear(guest));

            net.AdvanceTo(5.0);
            CollectionAssert.AreEqual(new[] { "PeerLeft 1 Closed" }, Hear(host), "끊긴 쪽이 모르고 보낸 것은 방장에게 올라오지 않는다");
        }

        [Test]
        public void Disconnect_DeliversWhatTheHostFlushed_AndDropsWhatItDidNot()
        {
            var net = new FakeNet(19);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.05 });
            Drain(guest, NetEventKind.PeerJoined);

            Send(host, 1, NetDelivery.Reliable, Message(1));
            host.Send(1, NetDelivery.Reliable, Message(2));
            host.Send(1, NetDelivery.Unreliable, Message(3));
            host.Disconnect(1);

            // 늦은 Flush 가 버린 것을 되살리지 않는다
            host.Flush();
            net.AdvanceTo(1.0);

            CollectionAssert.AreEqual(new[] { "Data 0:1", "PeerLeft 0 Closed" }, Hear(guest), "밀어낸 말만 나감보다 먼저 닿는다: 거절의 까닭은 끊기 전에 보내고 Flush 한다");
            Assert.AreEqual(NetChannelState.Closed, guest.State);
        }

        [Test]
        public void Disconnect_DropsWhatWouldArriveAfterTheNotice()
        {
            var net = new FakeNet(20);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.05, Reorder = 1.0, ReorderDelay = 0.2 });
            Drain(guest, NetEventKind.PeerJoined);

            // 밀어냈지만 뒤로 밀려 0.25 초에 닿을 묶음이다. 알림은 0.05 초에 닿는다.
            Send(host, 1, NetDelivery.Unreliable, Message(1));
            host.Disconnect(1);
            net.AdvanceTo(1.0);

            CollectionAssert.AreEqual(new[] { "PeerLeft 0 Closed" }, Hear(guest), "알림보다 늦게 닿을 것은 사라진다: 쓰는 쪽은 보내고 기다린 뒤에 끊는다");
        }

        [Test]
        public void Disconnect_AfterWaitingASecond_TheFlushedReasonArrivesFirst_EvenOnABadLink()
        {
            var net = new FakeNet(21);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, FakeLinkProfile.Lossy(0.08, 0.04, 0.3));
            Drain(guest, NetEventKind.PeerJoined);

            // 가장 늦어도 0.08 + 0.04 + 다시 보내기 8 번 (0.8 초) 안에 닿는다. 알림은 1.08 초에 닿는다.
            Send(host, 1, NetDelivery.Reliable, Message(42));
            net.AdvanceTo(1.0);
            host.Disconnect(1);
            net.AdvanceTo(2.0);

            CollectionAssert.AreEqual(new[] { "Data 0:42", "PeerLeft 0 Closed" }, Hear(guest));
        }

        [Test]
        public void Disconnect_WhileThatDirectionIsBlocked_TheNoticeArrivesAfterItLifts()
        {
            var net = new FakeNet(22);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.05 });
            Drain(host, NetEventKind.PeerJoined);
            Drain(guest, NetEventKind.PeerJoined);
            net.Block(0, 1, 0.5);

            host.Disconnect(1);

            net.AdvanceTo(0.549);
            Assert.IsEmpty(Hear(guest), "끊긴 방향으로는 알림도 가지 못한다");
            Assert.AreEqual(NetChannelState.Open, guest.State);
            net.AdvanceTo(0.551);
            CollectionAssert.AreEqual(new[] { "PeerLeft 0 Closed" }, Hear(guest));
            CollectionAssert.AreEqual(new[] { "PeerLeft 1 Closed" }, Hear(host), "방장은 링크의 사정과 상관없이 끊은 때에 듣는다");
        }

        [Test]
        public void Disconnect_DropsWhatTheKickedPeerSent_InFlightOrArrivedButNotPolled()
        {
            var net = new FakeNet(23);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel a = net.AddPeer();
            FakeNetChannel b = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.05 });
            Drain(host, NetEventKind.PeerJoined);

            // 닿았지만 방장이 아직 끌어오지 않은 것, 날아가는 것, 밀어내지 않은 것
            Send(a, 0, NetDelivery.Reliable, Message(1));
            net.AdvanceTo(0.1);
            Send(a, 0, NetDelivery.Reliable, Message(2));
            Send(a, 0, NetDelivery.Unreliable, Message(3));
            a.Send(0, NetDelivery.Reliable, Message(4));
            Send(b, 0, NetDelivery.Reliable, Message(9));

            host.Disconnect(1);
            a.Flush();
            net.AdvanceTo(1.0);

            CollectionAssert.AreEqual(
                new[] { "Data 2:9", "PeerLeft 1 Closed" },
                Hear(host),
                "끊은 뒤에는 그 번호의 Data 가 나오지 않는다 (다른 손님의 것은 그대로다)");
        }

        [Test]
        public void Disconnect_FromAGuest_OrOfANumberThatIsNotAGuest_DoesNothing()
        {
            var net = new FakeNet(24);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel a = net.AddPeer();
            FakeNetChannel b = net.AddPeer();
            Drain(host, NetEventKind.PeerJoined);
            Drain(a, NetEventKind.PeerJoined);
            Drain(b, NetEventKind.PeerJoined);

            Assert.DoesNotThrow(() =>
            {
                a.Disconnect(0);
                a.Disconnect(1);
                a.Disconnect(2);
                host.Disconnect(0);
                host.Disconnect(3);
                host.Disconnect(-1);
                host.Disconnect(NetLimits.MaxPeers);
            });
            net.AdvanceTo(1.0);

            Assert.IsEmpty(Hear(host), "손님이 부르거나, 제 번호거나, 없는 번호면 아무 일도 없다");
            Assert.IsEmpty(Hear(a));
            Assert.IsEmpty(Hear(b));
            Assert.AreEqual(NetChannelState.Open, host.State);
            Assert.AreEqual(NetChannelState.Open, a.State);
            Assert.AreEqual(NetChannelState.Open, b.State);
            Assert.AreEqual(NetSendResult.Sent, Send(host, 1, NetDelivery.Reliable, Message(1)));
            Assert.AreEqual(NetSendResult.Sent, Send(a, 0, NetDelivery.Reliable, Message(2)));
            Assert.AreEqual(NetSendResult.Sent, Send(host, 2, NetDelivery.Reliable, Message(3)));
            CollectionAssert.AreEqual(new[] { "Data 0:1" }, Hear(a));
            CollectionAssert.AreEqual(new[] { "Data 1:2" }, Hear(host));
            CollectionAssert.AreEqual(new[] { "Data 0:3" }, Hear(b));
        }

        [Test]
        public void Disconnect_Twice_OrOfAPeerAlreadyKnownGone_SaysPeerLeftOnce()
        {
            var net = new FakeNet(25);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel a = net.AddPeer();
            net.AddPeer();
            Drain(host, NetEventKind.PeerJoined);

            host.Disconnect(1);
            host.Disconnect(1);

            // 끊긴 쪽이 알림을 받기 전에 스스로 닫아도 방장은 한 번만 듣는다
            a.Close();

            // 전송이 이미 나감을 알린 번호는 이어지지 않은 번호다
            net.Kill(2, true);
            host.Disconnect(2);
            net.AdvanceTo(1.0);

            CollectionAssert.AreEqual(new[] { "PeerLeft 1 Closed", "PeerLeft 2 TimedOut" }, Hear(host));
        }

        [Test]
        public void Disconnect_OfAPeerThatDiedSilently_StillSaysPeerLeftClosed()
        {
            var net = new FakeNet(26);
            FakeNetChannel host = net.AddPeer();
            net.AddPeer();
            Drain(host, NetEventKind.PeerJoined);
            net.Kill(1, false);

            host.Disconnect(1);

            CollectionAssert.AreEqual(new[] { "PeerLeft 1 Closed" }, Hear(host), "전송이 죽음을 알아채기를 기다리지 않고 번호가 빈다");
            Assert.AreEqual(NetSendResult.NotConnected, Send(host, 1, NetDelivery.Reliable, Message(1)));
        }

        [Test]
        public void Disconnect_AfterTheHostClosed_DoesNothing()
        {
            var net = new FakeNet(27);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            Drain(guest, NetEventKind.PeerJoined);

            host.Close();
            host.Disconnect(1);
            net.AdvanceTo(1.0);

            CollectionAssert.AreEqual(new[] { "PeerLeft 0 Closed" }, Hear(guest), "닫을 때의 나감 하나뿐이다");
        }

        [Test]
        public void SameSeed_SameWeather()
        {
            Assert.AreEqual(Weather(42), Weather(42));
            Assert.AreNotEqual(Weather(42), Weather(43));
        }

        [Test]
        public void SteadyTraffic_DoesNotAllocate_AfterWarmUp()
        {
            var net = new FakeNet(11);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.03, Jitter = 0.01, Loss = 0.1, Duplicate = 0.1, Resend = 0.1 });
            var payload = new byte[200];
            double now = 0.0;
            TestDelegate traffic = () =>
            {
                for (int i = 0; i < 500; i++)
                {
                    now += 0.008;
                    net.AdvanceTo(now);
                    Send(host, 1, NetDelivery.Unreliable, payload);
                    Send(guest, 0, NetDelivery.Reliable, payload);
                    host.Pump();
                    while (host.Poll(_buffer, out NetEvent _))
                    {
                    }

                    guest.Pump();
                    while (guest.Poll(_buffer, out NetEvent _))
                    {
                    }
                }
            };

            // 예열: 한꺼번에 많이 띄워 묶음 풀과 목록이 꾸준한 흐름의 가장 큰 때보다 넉넉하게 한다
            for (int i = 0; i < 400; i++)
            {
                Send(host, 1, NetDelivery.Unreliable, payload);
                Send(guest, 0, NetDelivery.Unreliable, payload);
            }

            traffic();

            // 가짜 채널이 스스로 할당하면 세션의 할당 0 시험이 그것을 본다
            Assert.That(traffic, Is.Not.AllocatingGCMemory());
        }

        private string Weather(uint seed)
        {
            var net = new FakeNet(seed);
            FakeNetChannel host = net.AddPeer();
            FakeNetChannel guest = net.AddPeer();
            net.SetProfile(1, new FakeLinkProfile { Delay = 0.02, Jitter = 0.03, Loss = 0.3, Duplicate = 0.2, Reorder = 0.2, ReorderDelay = 0.04 });
            var got = new List<int>();
            for (int i = 0; i < 200; i++)
            {
                net.AdvanceTo(i * 0.01);
                Send(host, 1, NetDelivery.Unreliable, Message(i));
                got.AddRange(Drain(guest));
            }

            return string.Join(",", got);
        }
    }
}
