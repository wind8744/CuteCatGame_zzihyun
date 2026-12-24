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
