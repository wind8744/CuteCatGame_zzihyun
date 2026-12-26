using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace CatGames.Net.Transport.Tests
{
    /// <summary>진짜 드라이버 위의 채널이 INetChannel 의 계약을 지키는가: 첫 인사와 번호, 별 모양, 두 길과 최대 크기, Pump·Flush, 나감과 그 까닭.</summary>
    public sealed class TransportChannelTests
    {
        // 쓰는 쪽이 거절의 까닭을 보내고 끊기까지 기다리는 시간과, 끊은 뒤 그 말이 나가도록 방장을 돌리는 시간 (밀리초)
        private const int ReasonWaitMs = 1000;
        private const int AfterDisconnectMs = 50;

        private TransportRoom _room;

        [TearDown]
        public void TearDown()
        {
            _room?.Dispose();
            _room = null;
            Assert.AreEqual(0, TransportChannel.LiveCount, "닫지 않은 채널이 남았다");
        }

        [Test]
        public void Host_OnOpen_IsNumberZeroAtOnce()
        {
            _room = new TransportRoom();

            Assert.AreEqual(NetChannelState.Open, _room.Host.State);
            Assert.IsTrue(_room.Host.IsHost);
            Assert.AreEqual(0, _room.Host.LocalId);
            Assert.AreEqual(0, _room.Host.HostId);
            Assert.Greater(_room.Host.Port, 0, "빈 포트를 골라 묶었다");
            Assert.AreEqual(TransportChannel.PayloadSize, _room.Host.MaxPayload(NetDelivery.Reliable));
            Assert.AreEqual(TransportChannel.PayloadSize, _room.Host.MaxPayload(NetDelivery.Unreliable));
        }

        [Test]
        public void Guests_OnJoin_GetNumbersInOrder([Values(1, 2, 3)] int guests)
        {
            _room = new TransportRoom();
            var joined = new List<TransportChannel>();
            for (int i = 0; i < guests; i++)
            {
                TransportChannel guest = _room.JoinWithoutWaiting();

                // 열리기 전에는 번호가 없고 보내지 못한다
                Assert.AreEqual(NetChannelState.Connecting, guest.State);
                Assert.AreEqual(-1, guest.LocalId);
                Assert.AreEqual(-1, guest.HostId);
                Assert.AreEqual(NetSendResult.NotConnected, guest.Send(0, NetDelivery.Reliable, new byte[] { 1 }));
                _room.Run(() => guest.State == NetChannelState.Open, "손님이 열린다");
                joined.Add(guest);
            }

            _room.Run(() => _room.SeenBy(_room.Host).Count == guests, "방장이 손님을 모두 듣는다");
            for (int i = 0; i < guests; i++)
            {
                Assert.AreEqual(i + 1, joined[i].LocalId);
                Assert.AreEqual(0, joined[i].HostId);
                Assert.IsFalse(joined[i].IsHost);
                Assert.AreEqual(NetOpenFailure.None, joined[i].OpenFailure);
                TransportRoom.Heard heard = _room.SeenBy(joined[i]).Single();
                Assert.AreEqual(NetEventKind.PeerJoined, heard.Kind);
                Assert.AreEqual(0, heard.Peer);
                Assert.AreEqual(NetEventKind.PeerJoined, _room.SeenBy(_room.Host)[i].Kind);
                Assert.AreEqual(i + 1, _room.SeenBy(_room.Host)[i].Peer);
            }

            Assert.AreEqual(guests, _room.Host.PeerCount);
        }

        [Test]
        public void Send_OutsideTheStar_IsRefused()
        {
            _room = new TransportRoom();
            TransportChannel a = _room.Join();
            TransportChannel b = _room.Join();
            var one = new byte[] { 1 };

            Assert.AreEqual(NetSendResult.NotAllowed, a.Send(b.LocalId, NetDelivery.Reliable, one), "손님은 방장에게만");
            Assert.AreEqual(NetSendResult.NotConnected, a.Send(a.LocalId, NetDelivery.Reliable, one));
            Assert.AreEqual(NetSendResult.NotConnected, _room.Host.Send(0, NetDelivery.Reliable, one));
            Assert.AreEqual(NetSendResult.NotConnected, _room.Host.Send(3, NetDelivery.Reliable, one), "없는 손님");
            Assert.AreEqual(NetSendResult.NotConnected, _room.Host.Send(-1, NetDelivery.Reliable, one));
            Assert.AreEqual(NetSendResult.NotConnected, _room.Host.Send(NetLimits.MaxPeers, NetDelivery.Reliable, one));
            Assert.AreEqual(NetSendResult.Sent, a.Send(0, NetDelivery.Reliable, one));
            Assert.AreEqual(NetSendResult.Sent, _room.Host.Send(b.LocalId, NetDelivery.Unreliable, one));
        }

        [Test]
        public void Data_OnBothPaths_ArrivesWithItsPathAndBytes([Values(1, 64, TransportChannel.PayloadSize)] int length)
        {
            _room = new TransportRoom();
            TransportChannel guest = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 1, "방장이 손님을 안다");
            _room.SeenBy(_room.Host).Clear();
            _room.SeenBy(guest).Clear();
            byte[] up = TransportRoom.Bytes(length, 3);
            byte[] down = TransportRoom.Bytes(length, 5);

            Assert.AreEqual(NetSendResult.Sent, guest.Send(0, NetDelivery.Reliable, up));
            Assert.AreEqual(NetSendResult.Sent, guest.Send(0, NetDelivery.Unreliable, down));
            Assert.AreEqual(NetSendResult.Sent, _room.Host.Send(1, NetDelivery.Reliable, down));
            Assert.AreEqual(NetSendResult.Sent, _room.Host.Send(1, NetDelivery.Unreliable, up));
            _room.Run(() => _room.SeenBy(_room.Host).Count == 2 && _room.SeenBy(guest).Count == 2, "네 메시지가 닿는다");

            TransportRoom.Heard hostReliable = _room.SeenBy(_room.Host).Single(h => h.Event.Delivery == NetDelivery.Reliable);
            TransportRoom.Heard hostUnreliable = _room.SeenBy(_room.Host).Single(h => h.Event.Delivery == NetDelivery.Unreliable);
            TransportRoom.Heard guestReliable = _room.SeenBy(guest).Single(h => h.Event.Delivery == NetDelivery.Reliable);
            TransportRoom.Heard guestUnreliable = _room.SeenBy(guest).Single(h => h.Event.Delivery == NetDelivery.Unreliable);
            CollectionAssert.AreEqual(up, hostReliable.Bytes);
            CollectionAssert.AreEqual(down, hostUnreliable.Bytes);
            CollectionAssert.AreEqual(down, guestReliable.Bytes);
            CollectionAssert.AreEqual(up, guestUnreliable.Bytes);
            Assert.AreEqual(1, hostReliable.Peer);
            Assert.AreEqual(0, guestReliable.Peer);
        }

        [Test]
        public void Send_OverTheMaximum_IsTooLargeOnBothPaths()
        {
            _room = new TransportRoom();
            TransportChannel guest = _room.Join();
            var big = new byte[TransportChannel.PayloadSize + 1];

            Assert.AreEqual(NetSendResult.TooLarge, guest.Send(0, NetDelivery.Reliable, big));
            Assert.AreEqual(NetSendResult.TooLarge, guest.Send(0, NetDelivery.Unreliable, big));
        }

        [Test]
        public void Reliable_ManyOfMixedSizes_ArriveOnceInOrder()
        {
            _room = new TransportRoom();
            TransportChannel guest = _room.Join();
            _room.SeenBy(guest).Clear();
            const int Count = 200;
            int sent = 0;

            // 창이 차면 Busy 다: 같은 것을 다음 갱신에 다시 보낸다 (쓰는 쪽의 줄이 하는 일)
            _room.Run(
                () =>
                {
                    while (sent < Count && _room.Host.Send(1, NetDelivery.Reliable, TransportRoom.Bytes(1 + ((sent * 37) % TransportChannel.PayloadSize), sent)) == NetSendResult.Sent)
                    {
                        sent++;
                    }

                    return sent == Count && _room.SeenBy(guest).Count == Count;
                },
                "신뢰 메시지가 모두 닿는다",
                10000);

            for (int i = 0; i < Count; i++)
            {
                CollectionAssert.AreEqual(TransportRoom.Bytes(1 + ((i * 37) % TransportChannel.PayloadSize), i), _room.SeenBy(guest)[i].Bytes, "차례 " + i);
            }

            Assert.Greater(_room.Host.ReadStats().Busy, 0, "200 개를 한꺼번에 밀면 창 (32) 이 찬다");
        }

        [Test]
        public void Reply_SentInTheSameFrame_LeavesOnThatFlush()
        {
            // 계약 2: 받은 프레임에 보낸 답은 그 프레임의 Flush 로 나간다. 방장을 한 번만 돌리고 (Pump → Poll → Send → Flush) 다시는 돌리지 않아도 답이 닿는다.
            _room = new TransportRoom();
            TransportChannel guest = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 1, "방장이 손님을 안다");
            _room.SeenBy(_room.Host).Clear();
            _room.SeenBy(guest).Clear();
            var buffer = new byte[TransportChannel.PayloadSize];
            guest.Send(0, NetDelivery.Unreliable, new byte[] { 7 });
            guest.Flush();

            // 루프백이라도 커널을 지나는 데 시간이 든다: 닿을 때까지만 방장을 돌린다
            bool replied = false;
            _room.Frozen.Add(_room.Host);
            for (int i = 0; i < 2000 && !replied; i++)
            {
                _room.Host.Pump();
                while (_room.Host.Poll(buffer, out NetEvent e))
                {
                    if (e.Kind != NetEventKind.Data) continue;
                    Assert.AreEqual(NetSendResult.Sent, _room.Host.Send(e.Peer, NetDelivery.Unreliable, new byte[] { 8 }));
                    replied = true;
                }

                _room.Host.Flush();
                if (!replied) System.Threading.Thread.Sleep(1);
            }

            Assert.IsTrue(replied, "방장이 손님의 말을 들었다");
            _room.Run(() => _room.SeenBy(guest).Count == 1, "방장을 더 돌리지 않아도 답이 닿는다");
            Assert.AreEqual(8, _room.SeenBy(guest)[0].Bytes[0]);
        }

        [Test]
        public void Poll_WithoutPump_HasNothingNew()
        {
            _room = new TransportRoom();
            TransportChannel guest = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 1, "방장이 손님을 안다");
            _room.SeenBy(_room.Host).Clear();
            _room.Frozen.Add(_room.Host);
            guest.Send(0, NetDelivery.Unreliable, new byte[] { 7 });
            _room.RunFor(50);

            _room.Drain(_room.Host);
            Assert.AreEqual(0, _room.SeenBy(_room.Host).Count, "Pump 를 부르지 않으면 닿은 것이 보이지 않는다");
            _room.Frozen.Clear();
            _room.Run(() => _room.SeenBy(_room.Host).Count == 1, "Pump 뒤에는 보인다");
        }

        [Test]
        public void Guest_OnClose_HostHearsClosedAndNumberIsReused()
        {
            _room = new TransportRoom();
            TransportChannel a = _room.Join();
            TransportChannel b = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 2, "두 손님");
            _room.SeenBy(_room.Host).Clear();

            a.Close();
            Assert.AreEqual(NetChannelState.Closed, a.State);
            Assert.AreEqual(NetSendResult.NotConnected, a.Send(0, NetDelivery.Reliable, new byte[] { 1 }));
            double ms = _room.Run(() => _room.SeenBy(_room.Host).Count == 1, "방장이 나감을 듣는다");
            TransportRoom.Heard left = _room.SeenBy(_room.Host)[0];
            Assert.AreEqual(NetEventKind.PeerLeft, left.Kind);
            Assert.AreEqual(1, left.Peer);
            Assert.AreEqual(NetLeaveReason.Closed, left.Event.Reason);
            Assert.Less(ms, 500.0, "스스로 닫은 것은 시간 초과를 기다리지 않고 안다");
            Assert.AreEqual(NetSendResult.NotConnected, _room.Host.Send(1, NetDelivery.Reliable, new byte[] { 1 }));
            Assert.AreEqual(NetChannelState.Open, b.State, "남은 손님은 그대로다");

            // 빈 번호를 새 손님이 받는다. 방장에게는 나감이 들어옴보다 먼저다.
            TransportChannel c = _room.Join();
            _room.Run(() => _room.SeenBy(_room.Host).Count == 2, "새 손님");
            Assert.AreEqual(1, c.LocalId);
            Assert.AreEqual(NetEventKind.PeerJoined, _room.SeenBy(_room.Host)[1].Kind);
            Assert.AreEqual(1, _room.SeenBy(_room.Host)[1].Peer);
        }

        [Test]
        public void Host_OnClose_GuestsHearClosedAndCloseThemselves()
        {
            _room = new TransportRoom();
            TransportChannel a = _room.Join();
            TransportChannel b = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 2, "두 손님");
            _room.SeenBy(a).Clear();
            _room.SeenBy(b).Clear();

            _room.Host.Close();
            _room.Run(() => a.State == NetChannelState.Closed && b.State == NetChannelState.Closed, "손님들이 닫힌다");
            foreach (TransportChannel guest in new[] { a, b })
            {
                TransportRoom.Heard left = _room.SeenBy(guest).Single();
                Assert.AreEqual(NetEventKind.PeerLeft, left.Kind);
                Assert.AreEqual(0, left.Peer);
                Assert.AreEqual(NetLeaveReason.Closed, left.Event.Reason);
                Assert.AreEqual(NetOpenFailure.None, guest.OpenFailure, "열렸다가 닫힌 것은 여는 실패가 아니다");
                Assert.AreEqual(NetSendResult.NotConnected, guest.Send(0, NetDelivery.Reliable, new byte[] { 1 }));
            }
        }

        [Test]
        public void Host_OnDisconnect_HearsClosedForThatNumber_AndThatGuestHearsClosedAndCloses()
        {
            _room = new TransportRoom();
            TransportChannel a = _room.Join();
            TransportChannel b = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 2, "두 손님");
            _room.SeenBy(_room.Host).Clear();
            _room.SeenBy(a).Clear();
            _room.SeenBy(b).Clear();

            _room.Host.Disconnect(a.LocalId);

            // 방장 쪽은 전송을 기다리지 않는다: 돌아온 때부터 그 번호는 없다
            Assert.AreEqual(1, _room.Host.PeerCount);
            Assert.AreEqual(NetSendResult.NotConnected, _room.Host.Send(1, NetDelivery.Reliable, new byte[] { 1 }));
            Assert.AreEqual(NetSendResult.NotConnected, _room.Host.Send(1, NetDelivery.Unreliable, new byte[] { 1 }));
            double ms = _room.Run(() => a.State == NetChannelState.Closed, "끊긴 손님이 닫힌다");
            Assert.Less(ms, 500.0, "끊는다는 말은 방장의 다음 Pump 에 나간다: 시간 초과를 기다리지 않는다");

            TransportRoom.Heard hostHeard = _room.SeenBy(_room.Host).Single();
            Assert.AreEqual(NetEventKind.PeerLeft, hostHeard.Kind, "채널이 방장의 줄에 나감을 스스로 넣는다");
            Assert.AreEqual(1, hostHeard.Peer);
            Assert.AreEqual(NetLeaveReason.Closed, hostHeard.Event.Reason);

            // 끊긴 쪽은 방장이 닫은 때와 같은 모습이다
            TransportRoom.Heard guestHeard = _room.SeenBy(a).Single();
            Assert.AreEqual(NetEventKind.PeerLeft, guestHeard.Kind);
            Assert.AreEqual(0, guestHeard.Peer);
            Assert.AreEqual(NetLeaveReason.Closed, guestHeard.Event.Reason);
            Assert.AreEqual(NetOpenFailure.None, a.OpenFailure, "열렸다가 끊긴 것은 여는 실패가 아니다");
            Assert.AreEqual(NetSendResult.NotConnected, a.Send(0, NetDelivery.Reliable, new byte[] { 1 }));

            // 남은 손님은 그대로다
            Assert.AreEqual(NetChannelState.Open, b.State);
            Assert.AreEqual(0, _room.SeenBy(b).Count);
            Assert.AreEqual(NetSendResult.Sent, _room.Host.Send(2, NetDelivery.Reliable, new byte[] { 2 }));
            Assert.AreEqual(NetSendResult.Sent, b.Send(0, NetDelivery.Reliable, new byte[] { 3 }));
            _room.Run(() => _room.SeenBy(b).Count == 1 && _room.SeenBy(_room.Host).Count == 2, "남은 손님과는 말이 오간다");
            Assert.AreEqual(2, _room.SeenBy(_room.Host)[1].Peer);
        }

        [Test]
        public void Disconnect_FromAGuest_OrOfANumberThatIsNotConnected_DoesNothing()
        {
            _room = new TransportRoom();
            TransportChannel a = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 1, "방장이 손님을 안다");
            _room.SeenBy(_room.Host).Clear();
            _room.SeenBy(a).Clear();

            Assert.DoesNotThrow(() =>
            {
                a.Disconnect(0);
                a.Disconnect(1);
                _room.Host.Disconnect(0);
                _room.Host.Disconnect(2);
                _room.Host.Disconnect(-1);
                _room.Host.Disconnect(NetLimits.MaxPeers);
            });
            _room.RunFor(100);

            Assert.AreEqual(1, _room.Host.PeerCount, "손님이 부르거나, 제 번호거나, 이어지지 않은 번호면 아무 일도 없다");
            Assert.AreEqual(NetChannelState.Open, a.State);
            Assert.AreEqual(0, _room.SeenBy(_room.Host).Count);
            Assert.AreEqual(0, _room.SeenBy(a).Count);
            Assert.AreEqual(NetSendResult.Sent, _room.Host.Send(1, NetDelivery.Reliable, new byte[] { 1 }));
            Assert.AreEqual(NetSendResult.Sent, a.Send(0, NetDelivery.Reliable, new byte[] { 2 }));
            _room.Run(() => _room.SeenBy(_room.Host).Count == 1 && _room.SeenBy(a).Count == 1, "말이 그대로 오간다");

            // 닫힌 방장이 불러도 조용하다
            _room.Host.Close();
            Assert.DoesNotThrow(() => _room.Host.Disconnect(1));
        }

        [Test]
        public void Disconnect_DropsThatGuestsDataAlreadyMovedToTheQueue()
        {
            _room = new TransportRoom();
            TransportChannel a = _room.Join();
            TransportChannel b = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 2, "두 손님");
            _room.SeenBy(_room.Host).Clear();
            byte[] fromB = TransportRoom.Bytes(20, 6);

            // 방장이 Pump 만 하고 끌어오지 않는 사이에 두 손님의 말이 줄에 선다
            _room.Deaf.Add(_room.Host);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(NetSendResult.Sent, a.Send(0, NetDelivery.Reliable, TransportRoom.Bytes(20, i)));
                Assert.AreEqual(NetSendResult.Sent, a.Send(0, NetDelivery.Unreliable, TransportRoom.Bytes(20, i)));
            }

            Assert.AreEqual(NetSendResult.Sent, b.Send(0, NetDelivery.Reliable, fromB));
            _room.RunFor(200);

            _room.Host.Disconnect(a.LocalId);
            _room.Drain(_room.Host);

            List<TransportRoom.Heard> heard = _room.SeenBy(_room.Host);
            Assert.AreEqual(0, heard.Count(h => h.Kind == NetEventKind.Data && h.Peer == 1), "끊은 뒤에는 그 번호의 Data 가 나오지 않는다 (줄에 옮겨 둔 것도 버린다)");
            Assert.AreEqual(2, heard.Count, "다른 손님의 말과 끊은 번호의 나감만 남는다");
            Assert.AreEqual(NetEventKind.Data, heard[0].Kind);
            Assert.AreEqual(2, heard[0].Peer);
            CollectionAssert.AreEqual(fromB, heard[0].Bytes, "남긴 말의 바이트는 그대로다");
            Assert.AreEqual(NetEventKind.PeerLeft, heard[1].Kind);
            Assert.AreEqual(1, heard[1].Peer);
            Assert.AreEqual(NetLeaveReason.Closed, heard[1].Event.Reason);
        }

        [Test]
        public void Host_OnDisconnectInAFullRoom_FreesTheNumberAtOnce_AndTheOldGuestIsNotHeardUnderIt()
        {
            _room = new TransportRoom(s => s.MaxPeers = 3);
            TransportChannel a = _room.Join();
            TransportChannel old = _room.Join();
            Assert.AreEqual(2, old.LocalId);
            _room.Run(() => _room.Host.PeerCount == 2, "두 손님");
            Assert.AreEqual(NetOpenFailure.RoomFull, _room.Join().OpenFailure, "방이 꽉 찼다");
            _room.SeenBy(_room.Host).Clear();

            // 옛 손님의 앱은 멈췄다: 끊는다는 말을 듣지 못해 (Pump 하지 않는다) 아직 이어져 있다고 믿는다.
            // 방장이 끊지 않으면 이 번호는 전송의 시간 초과 (30 초) 뒤에야 빈다.
            _room.Frozen.Add(old);
            _room.Host.Disconnect(old.LocalId);
            TransportChannel fresh = _room.JoinWithoutWaiting();
            double ms = _room.Run(() => fresh.State != NetChannelState.Connecting, "새 손님이 열리거나 거절된다");

            Assert.AreEqual(NetChannelState.Open, fresh.State, "끊은 번호가 곧바로 비어 새 손님이 들어온다 (거절의 까닭: " + fresh.OpenFailure + ")");
            Assert.AreEqual(2, fresh.LocalId, "그 번호를 받는다");
            Assert.Less(ms, 2000.0, "전송의 시간 초과 (30 초) 를 기다리지 않는다");

            // 옛 손님이 모르고 보낸다. 방장의 전송은 끊은 연결의 묶음을 버린다: 새 손님의 번호로 올라오면 안 된다.
            byte[] stale = TransportRoom.Bytes(16, 77);
            byte[] word = TransportRoom.Bytes(16, 78);
            Assert.AreEqual(NetChannelState.Open, old.State, "옛 손님은 아직 모른다");
            Assert.AreEqual(NetSendResult.Sent, old.Send(0, NetDelivery.Reliable, stale));
            Assert.AreEqual(NetSendResult.Sent, old.Send(0, NetDelivery.Unreliable, stale));
            old.Flush();
            Assert.AreEqual(NetSendResult.Sent, fresh.Send(0, NetDelivery.Reliable, word));
            _room.Run(() => _room.SeenBy(_room.Host).Any(h => h.Kind == NetEventKind.Data && h.Peer == 2), "새 손님의 말이 닿는다");
            _room.RunFor(200);

            List<TransportRoom.Heard> two = _room.SeenBy(_room.Host).Where(h => h.Peer == 2).ToList();
            string order = string.Join(", ", two.Select(h => h.Kind.ToString()));
            Assert.AreEqual(3, two.Count, "그 번호의 사건은 나감, 들어옴, 새 손님의 말 하나다. 들은 것: " + order);
            Assert.AreEqual(NetEventKind.PeerLeft, two[0].Kind, "나감이 들어옴보다 먼저 줄에 선다. 들은 것: " + order);
            Assert.AreEqual(NetLeaveReason.Closed, two[0].Event.Reason);
            Assert.AreEqual(NetEventKind.PeerJoined, two[1].Kind, order);
            Assert.AreEqual(NetEventKind.Data, two[2].Kind, order);
            CollectionAssert.AreEqual(word, two[2].Bytes, "끊긴 옛 손님의 말이 새 손님의 번호로 올라왔다");
            Assert.AreEqual(NetChannelState.Open, a.State, "다른 손님은 그대로다");
            Assert.AreEqual(2, _room.Host.PeerCount);
        }

        // 쓰는 쪽 (게임의 방) 이 하는 차례: 거절의 까닭을 신뢰 길로 보내고 Flush 한 뒤 1 초쯤 돌리며 기다렸다가 끊는다.
        // 계약은 그 말이 닿는다고 보장하지 않는다 (Close 와 같다). 이 시험은 127.0.0.1 에서 실제로 어떤지를 잰다:
        // 실패하면 고치지 말고 Documentation~/net-channel.md 에 "보장 없음" 의 실측으로 남긴다.
        [Test]
        public void Reason_FlushedASecondBeforeDisconnect_ReachesAGuestThatWasNotPumping_BeforePeerLeft()
        {
            _room = new TransportRoom();
            TransportChannel guest = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 1, "방장이 손님을 안다");
            _room.SeenBy(guest).Clear();
            byte[] reason = TransportRoom.Bytes(24, 9);

            // 손님의 앱이 멈춘 사이의 일이다: 그동안 손님은 Pump 하지 않는다 (받았다는 답도 하지 않는다)
            _room.Frozen.Add(guest);
            Assert.AreEqual(NetSendResult.Sent, _room.Host.Send(1, NetDelivery.Reliable, reason));
            _room.Host.Flush();
            _room.RunFor(ReasonWaitMs);
            _room.Host.Disconnect(1);

            // 끊는다는 말은 방장의 다음 Pump 에 나간다
            _room.RunFor(AfterDisconnectMs);
            _room.Frozen.Clear();
            _room.Run(() => guest.State == NetChannelState.Closed, "손님이 닫힌다");

            List<TransportRoom.Heard> heard = _room.SeenBy(guest);
            string order = "손님이 들은 차례: [" + string.Join(", ", heard.Select(h => h.Kind == NetEventKind.Data ? "Data " + h.Bytes.Length + "B" : h.Kind + " " + h.Event.Reason)) + "]";
            Assert.IsTrue(
                heard.Any(h => h.Kind == NetEventKind.Data),
                "거절의 까닭 (Data) 이 닿지 않았다: 끊는다는 말이 Flush 한 신뢰 메시지를 지웠거나 앞질렀다. " + order);
            Assert.AreEqual(2, heard.Count, "까닭 하나와 나감 하나여야 한다. " + order);
            Assert.AreEqual(NetEventKind.Data, heard[0].Kind, "까닭이 나감보다 먼저 나와야 한다. " + order);
            CollectionAssert.AreEqual(reason, heard[0].Bytes);
            Assert.AreEqual(NetEventKind.PeerLeft, heard[1].Kind, order);
            Assert.AreEqual(0, heard[1].Peer);
            Assert.AreEqual(NetLeaveReason.Closed, heard[1].Event.Reason, order);
        }

        [Test]
        public void Guest_GoneSilent_HostHearsTimedOut()
        {
            _room = new TransportRoom(s => s.DisconnectTimeoutMs = 600);
            TransportChannel guest = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 1, "방장이 손님을 안다");
            _room.SeenBy(_room.Host).Clear();

            // 앱이 멈췄다: 드라이버를 돌리지 않으니 살아 있음도 답하지 않는다
            _room.Frozen.Add(guest);
            double ms = _room.Run(() => _room.SeenBy(_room.Host).Count == 1, "방장이 시간 초과를 듣는다");
            Assert.AreEqual(NetEventKind.PeerLeft, _room.SeenBy(_room.Host)[0].Kind);
            Assert.AreEqual(NetLeaveReason.TimedOut, _room.SeenBy(_room.Host)[0].Event.Reason);
            Assert.GreaterOrEqual(ms, 500.0);
            Assert.AreEqual(0, _room.Host.PeerCount);
        }

        [Test]
        public void Host_GoneSilent_GuestHearsTimedOutAndCloses()
        {
            _room = new TransportRoom(s => s.DisconnectTimeoutMs = 600);
            TransportChannel guest = _room.Join();
            _room.SeenBy(guest).Clear();

            _room.Frozen.Add(_room.Host);
            _room.Run(() => guest.State == NetChannelState.Closed, "손님이 닫힌다");
            Assert.AreEqual(NetLeaveReason.TimedOut, _room.SeenBy(guest).Single().Event.Reason);
        }

        [Test]
        public void SteadyTraffic_DoesNotAllocate()
        {
            _room = new TransportRoom();
            TransportChannel guest = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 1, "방장이 손님을 안다");
            var buffer = new byte[TransportChannel.PayloadSize];
            byte[] input = TransportRoom.Bytes(120, 1);
            byte[] word = TransportRoom.Bytes(40, 2);
            int heard = 0;
            int frame = 0;

            void Frame()
            {
                frame++;
                foreach (TransportChannel channel in _room.All)
                {
                    channel.Pump();
                    while (channel.Poll(buffer, out NetEvent e))
                    {
                        if (e.Kind == NetEventKind.Data) heard++;
                    }

                    int to = channel.IsHost ? 1 : 0;
                    channel.Send(to, NetDelivery.Unreliable, input);
                    if (frame % 4 == 0) channel.Send(to, NetDelivery.Reliable, word);
                    channel.Flush();
                }
            }

            // 첫 호출들에만 생기는 할당 (델리게이트, 버스트로 넘어가기 전의 잡) 을 지난 뒤에 잰다
            for (int i = 0; i < 200; i++)
            {
                Frame();
            }

            Assert.That(
                () =>
                {
                    for (int i = 0; i < 300; i++)
                    {
                        Frame();
                    }
                },
                Is.Not.AllocatingGCMemory());
            Assert.Greater(heard, 300, "재는 동안 실제로 주고받았다");
        }
    }
}
