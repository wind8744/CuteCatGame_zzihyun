using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;

namespace CatGames.Net.Transport.Tests
{
    /// <summary>
    /// 신뢰 창 (계약 4): 차면 Busy 이고 그 메시지는 넘어가지 않았다. 진짜 전송의 창은 받는 쪽 드라이버의 ack 로 빈다:
    /// 받는 앱이 드라이버를 돌리지 않는 동안에는 비지 않고, 돌리기만 하면 끌어오지 않아도 빈다. 잰 값은 net-transport-window.txt 에 남긴다.
    /// </summary>
    public sealed class TransportWindowTests
    {
        private const int Window = 32;

        private TransportRoom _room;

        [TearDown]
        public void TearDown()
        {
            _room?.Dispose();
            _room = null;
            Assert.AreEqual(0, TransportChannel.LiveCount, "닫지 않은 채널이 남았다");
        }

        [Test]
        public void Reliable_WhileReceiverIsFrozen_IsBusyAfterTheWindowAndNothingIsLost()
        {
            _room = new TransportRoom();
            TransportChannel guest = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 1, "방장이 손님을 안다");
            _room.RunFor(100);
            _room.SeenBy(guest).Clear();
            var notes = new StringBuilder();

            // 받는 앱이 멈췄다 (드라이버를 돌리지 않는다). 보내는 쪽은 창만큼만 넘길 수 있다.
            _room.Frozen.Add(guest);
            var queue = new Queue<int>();
            for (int i = 0; i < 100; i++)
            {
                queue.Enqueue(i);
            }

            int accepted = Push(queue);
            Assert.AreEqual(Window, accepted, "창이 찰 때까지만 받는다");
            Assert.AreEqual(NetSendResult.Busy, _room.Host.Send(1, NetDelivery.Reliable, new byte[] { 1 }), "찬 창은 거절한다");

            // 멈춘 동안에는 아무리 돌려도 비지 않는다 (ack 가 오지 않는다). 비신뢰 길은 창과 상관없다.
            _room.RunFor(400);
            Assert.AreEqual(0, Push(queue), "받는 앱이 멈춘 동안 창은 비지 않는다");
            Assert.AreEqual(NetSendResult.Sent, _room.Host.Send(1, NetDelivery.Unreliable, new byte[] { 2 }));
            notes.Append("받는 앱이 멈춘 400 ms: 넘긴 신뢰 메시지 ").Append(accepted).Append(" (창 ").Append(Window).Append("), 그 뒤 Busy\n");

            // 깨어나면 ack 가 가고 창이 빈다. 쓰는 쪽은 Busy 였던 것을 차례대로 다시 보낸다.
            _room.Frozen.Clear();
            double all = _room.Run(
                () =>
                {
                    Push(queue);
                    return queue.Count == 0 && CountReliable(guest) == 100;
                },
                "남은 것이 모두 닿는다",
                10000);
            notes.Append("깨어난 뒤 100 개가 모두 닿기까지 ").Append(all.ToString("F0")).Append(" ms, Busy ").Append(_room.Host.ReadStats().Busy).Append(" 번\n");

            int next = 0;
            foreach (TransportRoom.Heard heard in _room.SeenBy(guest))
            {
                if (heard.Event.Delivery != NetDelivery.Reliable) continue;
                Assert.AreEqual(next, heard.Bytes[0] | (heard.Bytes[1] << 8), "빠지거나 차례가 바뀌었다");
                next++;
            }

            Assert.AreEqual(100, next);
            Note("window", notes.ToString());
        }

        [Test]
        public void Reliable_WhenReceiverPumpsButDoesNotPoll_WindowStillFrees()
        {
            // 가짜 채널과 다른 곳: 진짜 창은 받는 앱이 읽었는가와 상관없이, 받는 쪽 드라이버가 돈 것만으로 빈다.
            _room = new TransportRoom();
            TransportChannel guest = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 1, "방장이 손님을 안다");
            _room.SeenBy(guest).Clear();
            _room.Deaf.Add(guest);
            var queue = new Queue<int>();
            for (int i = 0; i < 100; i++)
            {
                queue.Enqueue(i);
            }

            _room.Run(
                () =>
                {
                    Push(queue);
                    return queue.Count == 0;
                },
                "끌어오지 않아도 창이 비어 모두 넘어간다",
                10000);
            Assert.AreEqual(0, _room.SeenBy(guest).Count);

            // 끌어오지 않은 것은 채널이 쥐고 있다 (드라이버는 다음 갱신에 지운다)
            _room.RunFor(100);
            _room.Deaf.Clear();
            _room.Step();
            Assert.AreEqual(100, CountReliable(guest), "끌어오지 않은 동안 닿은 것이 사라지지 않았다");
        }

        [Test]
        public void Reliable_WindowTurnaround_IsAboutOneRoundTrip()
        {
            // 창이 비는 데 걸리는 시간: 보낸 것이 닿고 (받는 쪽 Pump), ack 가 돌아와 (보내는 쪽 Pump) 야 한다. 60 Hz 로 도는 두 기기에서 잰다.
            _room = new TransportRoom();
            TransportChannel guest = _room.Join();
            _room.Run(() => _room.Host.PeerCount == 1, "방장이 손님을 안다");
            _room.RunFor(100);
            var queue = new Queue<int>();
            for (int i = 0; i < Window; i++)
            {
                queue.Enqueue(i);
            }

            Assert.AreEqual(Window, Push(queue));
            _room.Host.Flush();
            Assert.AreEqual(NetSendResult.Busy, _room.Host.Send(1, NetDelivery.Reliable, new byte[] { 1, 0 }));
            double ms = _room.Run(() => _room.Host.Send(1, NetDelivery.Reliable, new byte[] { 1, 0 }) == NetSendResult.Sent, "창이 빈다");

            Note("window-turnaround", "찬 창 (32) 이 다시 받기까지 " + ms.ToString("F1") + " ms (루프백, 1 ms 마다 도는 두 드라이버)\n");
            Assert.Less(ms, 500.0, "루프백에서 ack 는 곧 돌아온다");
        }

        private int Push(Queue<int> queue)
        {
            int accepted = 0;
            var bytes = new byte[8];
            while (queue.Count > 0)
            {
                int n = queue.Peek();
                bytes[0] = (byte)n;
                bytes[1] = (byte)(n >> 8);
                if (_room.Host.Send(1, NetDelivery.Reliable, bytes) != NetSendResult.Sent) break;
                queue.Dequeue();
                accepted++;
            }

            return accepted;
        }

        private int CountReliable(TransportChannel channel)
        {
            int count = 0;
            foreach (TransportRoom.Heard heard in _room.SeenBy(channel))
            {
                if (heard.Kind == NetEventKind.Data && heard.Event.Delivery == NetDelivery.Reliable) count++;
            }

            return count;
        }

        internal static void Note(string name, string text)
        {
            string folder = Environment.GetEnvironmentVariable("CATGAMES_TEST_OUT");
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) folder = Path.GetTempPath();
            File.WriteAllText(Path.Combine(folder, "net-transport-" + name + ".txt"), text);
        }
    }
}
